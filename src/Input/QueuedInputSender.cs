using BabeMacro.Core.Models;
using BabeMacro.Core.Services;

namespace BabeMacro.Input;

public sealed class InputActionQueue : IInputActionQueue, IDisposable
{
    private readonly ILogSink _log;
    private readonly object _gate = new();
    private readonly Queue<QueuedAction> _high = [];
    private readonly Queue<QueuedAction> _normal = [];
    private readonly Queue<QueuedAction> _low = [];
    private readonly SemaphoreSlim _signal = new(0);
    private readonly CancellationTokenSource _shutdown = new();
    private readonly Task _worker;

    public InputActionQueue(ILogSink log)
    {
        _log = log;
        _worker = Task.Run(ProcessAsync);
    }

    public async Task EnqueueAsync(string name, InputActionPriority priority, Func<CancellationToken, Task> action, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var item = new QueuedAction(name, priority, action);
        lock (_gate)
        {
            SelectQueue(priority).Enqueue(item);
        }

        _signal.Release();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _shutdown.Token);
        await item.Completion.Task.WaitAsync(linked.Token).ConfigureAwait(false);
    }

    public void Dispose()
    {
        _shutdown.Cancel();
        _signal.Release();
        try
        {
            _worker.GetAwaiter().GetResult();
        }
        catch
        {
        }
        finally
        {
            _signal.Dispose();
            _shutdown.Dispose();
        }
    }

    private async Task ProcessAsync()
    {
        while (!_shutdown.IsCancellationRequested)
        {
            try
            {
                await _signal.WaitAsync(_shutdown.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            QueuedAction? next;
            lock (_gate)
            {
                next = TryDequeue();
            }

            if (next is null)
            {
                continue;
            }

            try
            {
                await next.Action(_shutdown.Token).ConfigureAwait(false);
                next.Completion.TrySetResult(true);
            }
            catch (OperationCanceledException ex)
            {
                next.Completion.TrySetCanceled(ex.CancellationToken);
            }
            catch (Exception ex)
            {
                _log.Error("GirisKuyrugu", $"Islem basarisiz: {next.Name}", ex);
                next.Completion.TrySetException(ex);
            }
        }
    }

    private Queue<QueuedAction> SelectQueue(InputActionPriority priority)
    {
        return priority switch
        {
            InputActionPriority.High => _high,
            InputActionPriority.Low => _low,
            _ => _normal
        };
    }

    private QueuedAction? TryDequeue()
    {
        if (_high.Count > 0)
        {
            return _high.Dequeue();
        }

        if (_normal.Count > 0)
        {
            return _normal.Dequeue();
        }

        return _low.Count > 0 ? _low.Dequeue() : null;
    }

    private sealed class QueuedAction
    {
        public QueuedAction(string name, InputActionPriority priority, Func<CancellationToken, Task> action)
        {
            Name = name;
            Priority = priority;
            Action = action;
        }

        public string Name { get; }
        public InputActionPriority Priority { get; }
        public Func<CancellationToken, Task> Action { get; }
        public TaskCompletionSource<bool> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}

public sealed class QueuedInputSender : IInputSender
{
    private readonly IInputRouter _input;
    private readonly IInputActionQueue _queue;

    public QueuedInputSender(IInputRouter input, IInputActionQueue queue)
    {
        _input = input;
        _queue = queue;
    }

    public Task SendKeyAsync(WindowTarget target, string key, InputActionPriority priority, CancellationToken cancellationToken)
    {
        return _queue.EnqueueAsync($"Tus:{key}", priority, ct => _input.SendKeyAsync(target, key, ct), cancellationToken);
    }

    public Task ClickAsync(WindowTarget target, ClientPoint point, InputActionPriority priority, CancellationToken cancellationToken)
    {
        return _queue.EnqueueAsync($"Tikla:{point.X},{point.Y}", priority, ct => _input.ClickAsync(target, point, ct), cancellationToken);
    }
}
