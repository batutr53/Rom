using System.Collections.Concurrent;
using System.Diagnostics;
using MacroApp.Licensing.Client.LicenseGate;
using BabeMacro.Core.Models;
using BabeMacro.Core.Services;
using BabeMacro.UI.Services;

namespace BabeMacro.Macro.Tests;

internal static class PerformanceHarness
{
    public static async Task<int> RunAsync()
    {
        Console.WriteLine(await RunScenarioAsync("MacroOnly", fullLoad: false).ConfigureAwait(false));
        Console.WriteLine();
        Console.WriteLine(await RunScenarioAsync("FullSynthetic", fullLoad: true).ConfigureAwait(false));
        return 0;
    }

    private static async Task<string> RunScenarioAsync(string name, bool fullLoad)
    {
        const int clientCount = 8;
        var duration = TimeSpan.FromSeconds(6);
        var log = new PerfLogSink();
        var targeting = new PerfWindowTargetingService();
        var capture = new PerfCaptureService(fullLoad);
        var ocr = new PerfOcrService(fullLoad);
        var input = new PerfInputSender();
        var licenseGate = new PerfLicenseGate();
        var statsBag = new ConcurrentDictionary<string, ClientRuntimeStats>();
        var process = Process.GetCurrentProcess();
        var cpuStart = process.TotalProcessorTime;
        var wsStart = process.WorkingSet64;
        var privateStart = process.PrivateMemorySize64;
        var timeStart = DateTimeOffset.UtcNow;

        var workers = Enumerable.Range(1, clientCount)
            .Select(index => new
            {
                Profile = CreateProfile(index, fullLoad),
                Worker = new ClientAutomationWorker(targeting, capture, ocr, input, log, licenseGate)
            })
            .ToList();

        foreach (var entry in workers)
        {
            entry.Worker.Start(entry.Profile, stats => statsBag[entry.Profile.Name] = CloneStats(stats));
        }

        await Task.Delay(duration).ConfigureAwait(false);

        foreach (var entry in workers)
        {
            await entry.Worker.StopAsync().ConfigureAwait(false);
        }

        process.Refresh();
        var elapsed = DateTimeOffset.UtcNow - timeStart;
        var cpuUsed = process.TotalProcessorTime - cpuStart;
        var cpuPercent = cpuUsed.TotalMilliseconds / (elapsed.TotalMilliseconds * Environment.ProcessorCount) * 100.0;
        var wsDeltaMb = (process.WorkingSet64 - wsStart) / 1024d / 1024d;
        var privateDeltaMb = (process.PrivateMemorySize64 - privateStart) / 1024d / 1024d;

        return input.BuildReport(name, workers.Select(item => item.Profile).ToList(), duration, cpuPercent, wsDeltaMb, privateDeltaMb);
    }

    private static ClientProfile CreateProfile(int index, bool fullLoad)
    {
        var profile = ClientProfile.CreateDefault(index);
        profile.Name = $"Client {index}";
        profile.IsEnabled = true;
        profile.Hp.IsEnabled = fullLoad;
        profile.Hp.Area = new ClientRect(10, 10, 180, 12);
        profile.Hp.ThresholdPercent = 35;
        profile.Mp.IsEnabled = fullLoad;
        profile.Mp.Area = new ClientRect(10, 30, 180, 12);
        profile.Mp.ThresholdPercent = 25;
        profile.AutoAttack.IsEnabled = fullLoad;
        profile.AutoAttack.IsTargetAcquireEnabled = fullLoad;
        profile.AutoAttack.IsOcrEnabled = fullLoad;
        profile.AutoAttack.TargetNameArea = new ClientRect(250, 20, 180, 24);
        profile.AutoAttack.TargetMobs =
        [
            new TargetMobSettings { Name = "TEST", IsEnabled = true }
        ];
        profile.ClickSlots.ForEach(slot => slot.IsEnabled = fullLoad);

        profile.MacroSlots =
        [
            new MacroSlotSettings { Order = 1, IsEnabled = true, Key = "1", IntervalSeconds = 0.10 },
            new MacroSlotSettings { Order = 2, IsEnabled = true, Key = "2", IntervalSeconds = 0.25 },
            new MacroSlotSettings { Order = 3, IsEnabled = true, Key = "3", IntervalSeconds = 0.50 }
        ];

        profile.Target.Update(new WindowTarget(
            (nint)index,
            (nint)(100 + index),
            $"Perf-{index}",
            "perf",
            index,
            new ClientSize(1280, 720),
            new ClientRect(0, 0, 1280, 720)));

        return profile;
    }

    private static ClientRuntimeStats CloneStats(ClientRuntimeStats stats)
    {
        return new ClientRuntimeStats
        {
            IsRunning = stats.IsRunning,
            LastHpPercent = stats.LastHpPercent,
            LastMpPercent = stats.LastMpPercent,
            LastSampleColor = stats.LastSampleColor,
            LastTargetName = stats.LastTargetName,
            LastInputAt = stats.LastInputAt,
            LastMessage = stats.LastMessage
        };
    }

    private sealed class PerfWindowTargetingService : IWindowTargetingService
    {
        public IReadOnlyList<WindowCandidate> EnumerateTopLevelWindows() => [];

        public WindowTarget ResolveTarget(nint rootHwnd)
        {
            return new WindowTarget(rootHwnd, rootHwnd, $"Perf-{rootHwnd}", "perf", rootHwnd.ToInt32(), new ClientSize(1280, 720), new ClientRect(0, 0, 1280, 720));
        }

        public WindowTarget ResolveTargetAtScreenPoint(int screenX, int screenY) => ResolveTarget((nint)1);

        public bool TryGetTargetFromSnapshot(WindowTargetSnapshot snapshot, out WindowTarget target)
        {
            target = new WindowTarget((nint)snapshot.RootHwnd, (nint)snapshot.RenderHwnd, snapshot.Title, snapshot.ProcessName, snapshot.ProcessId, new ClientSize(1280, 720), new ClientRect(0, 0, 1280, 720));
            return snapshot.HasTarget;
        }
    }

    private sealed class PerfCaptureService : IWindowCaptureService
    {
        private readonly bool _fullLoad;
        private readonly byte[] _pixels = new byte[1280 * 720 * 4];

        public PerfCaptureService(bool fullLoad)
        {
            _fullLoad = fullLoad;
        }

        public CapturedFrame Capture(WindowTarget target)
        {
            if (_fullLoad)
            {
                var copy = new byte[_pixels.Length];
                Array.Copy(_pixels, copy, _pixels.Length);
                PaintBars(copy);
                return new CapturedFrame(1280, 720, 1280 * 4, copy);
            }

            return new CapturedFrame(1280, 720, 1280 * 4, _pixels);
        }

        private static void PaintBars(byte[] pixels)
        {
            FillRect(pixels, 1280, 10, 10, 120, 12, 20, 20, 220);
            FillRect(pixels, 1280, 10, 30, 90, 12, 220, 70, 20);
            FillRect(pixels, 1280, 250, 20, 140, 20, 240, 240, 240);
        }

        private static void FillRect(byte[] pixels, int width, int x, int y, int rectWidth, int rectHeight, byte r, byte g, byte b)
        {
            for (var yy = y; yy < y + rectHeight; yy++)
            {
                for (var xx = x; xx < x + rectWidth; xx++)
                {
                    var offset = ((yy * width) + xx) * 4;
                    pixels[offset] = b;
                    pixels[offset + 1] = g;
                    pixels[offset + 2] = r;
                    pixels[offset + 3] = 255;
                }
            }
        }
    }

    private sealed class PerfOcrService : ITextOcrService
    {
        private readonly bool _fullLoad;

        public PerfOcrService(bool fullLoad)
        {
            _fullLoad = fullLoad;
        }

        public bool IsAvailable => true;

        public Task<string> ReadTextAsync(CapturedFrame frame, ClientRect area, CancellationToken cancellationToken)
        {
            if (_fullLoad)
            {
                var text = new string(Enumerable.Repeat('T', 200).ToArray());
                _ = text.ToLowerInvariant().Contains("test", StringComparison.Ordinal);
            }

            return Task.FromResult("TEST");
        }
    }

    private sealed class PerfInputSender : IInputSender
    {
        private readonly ConcurrentDictionary<string, List<DateTimeOffset>> _events = new();

        public Task SendKeyAsync(WindowTarget target, string key, InputActionPriority priority, CancellationToken cancellationToken)
        {
            var name = $"{target.RootHwnd}:{key}";
            var list = _events.GetOrAdd(name, _ => []);
            lock (list)
            {
                list.Add(DateTimeOffset.UtcNow);
            }

            return Task.CompletedTask;
        }

        public Task ClickAsync(WindowTarget target, ClientPoint point, InputActionPriority priority, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public string BuildReport(string scenarioName, IReadOnlyList<ClientProfile> profiles, TimeSpan duration, double cpuPercent, double wsDeltaMb, double privateDeltaMb)
        {
            var lines = new List<string>
            {
                $"Performance test [{scenarioName}]: {profiles.Count} client, sure {duration.TotalSeconds:F1}s"
            };

            var allDriftMs = new List<double>();
            var allCounts = 0;

            foreach (var profile in profiles.OrderBy(item => item.Index))
            {
                foreach (var slot in profile.MacroSlots.Where(slot => slot.IsEnabled).OrderBy(slot => slot.Order))
                {
                    var name = $"{profile.Target.RootHwnd}:{slot.Key}";
                    if (!_events.TryGetValue(name, out var list))
                    {
                        lines.Add($"{profile.Name} slot {slot.Order}: veri yok");
                        continue;
                    }

                    List<DateTimeOffset> times;
                    lock (list)
                    {
                        times = list.OrderBy(t => t).ToList();
                    }

                    var expectedIntervalMs = slot.IntervalSeconds * 1000.0;
                    var expectedCount = Math.Max(1, (int)Math.Floor(duration.TotalMilliseconds / expectedIntervalMs));
                    var jitters = new List<double>();
                    for (var i = 1; i < times.Count; i++)
                    {
                        jitters.Add(Math.Abs((times[i] - times[i - 1]).TotalMilliseconds - expectedIntervalMs));
                    }

                    var avgJitter = jitters.Count == 0 ? 0 : jitters.Average();
                    var maxJitter = jitters.Count == 0 ? 0 : jitters.Max();
                    allDriftMs.AddRange(jitters);
                    allCounts += times.Count;
                    lines.Add($"{profile.Name} slot {slot.Order} key {slot.Key}: beklenen {expectedCount}, gercek {times.Count}, ort sapma {avgJitter:F1}ms, maks sapma {maxJitter:F1}ms");
                }
            }

            var overallAvg = allDriftMs.Count == 0 ? 0 : allDriftMs.Average();
            var overallMax = allDriftMs.Count == 0 ? 0 : allDriftMs.Max();
            lines.Add($"Toplam input: {allCounts}");
            lines.Add($"Genel ort sapma: {overallAvg:F1}ms");
            lines.Add($"Genel maks sapma: {overallMax:F1}ms");
            lines.Add($"CPU ort: {cpuPercent:F1}%");
            lines.Add($"WorkingSet delta: {wsDeltaMb:F1} MB");
            lines.Add($"PrivateMemory delta: {privateDeltaMb:F1} MB");
            lines.Add(overallMax < 40 ? "Sonuc: 8 client makro dongusu simule testte stabil." : "Sonuc: 8 client senaryosunda hissedilir sapma var.");
            return string.Join(Environment.NewLine, lines);
        }
    }

    private sealed class PerfLogSink : ILogSink
    {
        public void Info(string source, string message) { }
        public void Warn(string source, string message) { }
        public void Error(string source, string message, Exception exception) { }
    }

    private sealed class PerfLicenseGate : ILicenseGate
    {
        public event EventHandler<LicenseGateInvalidatedEventArgs>? LicenseInvalidated
        {
            add { }
            remove { }
        }

        public Task<LicenseGateResult> EnsureCanRunAsync(string featureName, CancellationToken cancellationToken)
        {
            return Task.FromResult(new LicenseGateResult(
                true,
                "OK",
                MacroLicense.Contracts.SharedEnums.LicensePlan.Paid30Days,
                DateTimeOffset.UtcNow.AddDays(30),
                null,
                true,
                DateTimeOffset.UtcNow.AddDays(30),
                ["Macro.Start", "AutoHpMp", "AutoAttack", "PartyHeal", "PartyBuff"]));
        }

        public bool HasValidSession() => true;
    }
}
