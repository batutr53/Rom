using System.Text.Json;
using MacroLicense.Contracts.RequestResponseContracts;

namespace MacroLicense.Api.Services;

public sealed class AdminOperationsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _path;

    public AdminOperationsStore(IWebHostEnvironment environment)
    {
        _path = Path.Combine(environment.ContentRootPath, "App_Data", "admin-operations.json");
    }

    public async Task<IReadOnlyList<AdminSalesRecordListItem>> ListSalesRecordsAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var state = await LoadAsync(cancellationToken).ConfigureAwait(false);
            return state.SalesRecords
                .OrderByDescending(item => item.CreatedAtUtc)
                .Take(500)
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<AdminSalesRecordListItem> CreateSalesRecordAsync(CreateAdminSalesRecordRequest request, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var state = await LoadAsync(cancellationToken).ConfigureAwait(false);
            var item = new AdminSalesRecordListItem(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                Clean(request.CustomerEmail, "unknown@local"),
                Clean(request.Plan, "Paid30Days"),
                Math.Max(0, request.Amount),
                Clean(request.Currency, "TRY").ToUpperInvariant(),
                Clean(request.Channel, "Manual"),
                Clean(request.Status, "Paid"),
                CleanOptional(request.LicenseKeyId),
                request.LicenseId,
                Clean(request.PaymentReference, string.Empty),
                ResolveDeliveryStatus(request.Status, request.DeliveryStatus, request.LicenseKeyId, request.LicenseId),
                string.Equals(request.DeliveryStatus, "Delivered", StringComparison.OrdinalIgnoreCase) ? DateTimeOffset.UtcNow : null,
                Clean(request.Notes, string.Empty));
            state.SalesRecords.Add(item);
            await SaveAsync(state, cancellationToken).ConfigureAwait(false);
            return item;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<AdminSalesRecordListItem?> UpdateSalesRecordAsync(Guid id, UpdateAdminSalesRecordRequest request, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var state = await LoadAsync(cancellationToken).ConfigureAwait(false);
            var index = state.SalesRecords.FindIndex(item => item.Id == id);
            if (index < 0)
            {
                return null;
            }

            var current = state.SalesRecords[index];
            var updated = current with
            {
                Status = string.IsNullOrWhiteSpace(request.Status) ? current.Status : request.Status.Trim(),
                PaymentReference = request.PaymentReference is null ? current.PaymentReference : request.PaymentReference.Trim(),
                DeliveryStatus = ResolveDeliveryStatus(
                    string.IsNullOrWhiteSpace(request.Status) ? current.Status : request.Status,
                    request.DeliveryStatus,
                    current.LicenseKeyId,
                    current.LicenseId),
                DeliveredAtUtc = string.Equals(request.DeliveryStatus, "Delivered", StringComparison.OrdinalIgnoreCase) && current.DeliveredAtUtc is null
                    ? DateTimeOffset.UtcNow
                    : current.DeliveredAtUtc,
                Notes = request.Notes is null ? current.Notes : request.Notes.Trim()
            };
            state.SalesRecords[index] = updated;
            await SaveAsync(state, cancellationToken).ConfigureAwait(false);
            return updated;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<AdminSupportCaseListItem>> ListSupportCasesAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var state = await LoadAsync(cancellationToken).ConfigureAwait(false);
            return state.SupportCases
                .OrderByDescending(item => item.CreatedAtUtc)
                .Take(500)
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<AdminSupportCaseListItem> CreateSupportCaseAsync(CreateAdminSupportCaseRequest request, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var state = await LoadAsync(cancellationToken).ConfigureAwait(false);
            var item = new AdminSupportCaseListItem(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                Clean(request.CustomerEmail, "unknown@local"),
                Clean(request.Subject, "Destek talebi"),
                Clean(request.Status, "Open"),
                Clean(request.Priority, "Normal"),
                CleanOptional(request.DiagnosticsFileName),
                request.UserId,
                request.LicenseId,
                Clean(request.Notes, string.Empty));
            state.SupportCases.Add(item);
            await SaveAsync(state, cancellationToken).ConfigureAwait(false);
            return item;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<AdminSupportCaseListItem?> UpdateSupportCaseAsync(Guid id, UpdateAdminSupportCaseRequest request, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var state = await LoadAsync(cancellationToken).ConfigureAwait(false);
            var index = state.SupportCases.FindIndex(item => item.Id == id);
            if (index < 0)
            {
                return null;
            }

            var current = state.SupportCases[index];
            var updated = current with
            {
                Status = string.IsNullOrWhiteSpace(request.Status) ? current.Status : request.Status.Trim(),
                Priority = string.IsNullOrWhiteSpace(request.Priority) ? current.Priority : request.Priority.Trim(),
                DiagnosticsFileName = request.DiagnosticsFileName is null ? current.DiagnosticsFileName : CleanOptional(request.DiagnosticsFileName),
                Notes = request.Notes is null ? current.Notes : request.Notes.Trim()
            };
            state.SupportCases[index] = updated;
            await SaveAsync(state, cancellationToken).ConfigureAwait(false);
            return updated;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<AdminOperationsState> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_path))
        {
            return new AdminOperationsState();
        }

        await using var stream = File.OpenRead(_path);
            var state = await JsonSerializer.DeserializeAsync<AdminOperationsState>(stream, SerializerOptions, cancellationToken).ConfigureAwait(false)
                ?? new AdminOperationsState();
            state.SalesRecords = state.SalesRecords.Select(NormalizeSalesRecord).ToList();
            return state;
    }

    private async Task SaveAsync(AdminOperationsState state, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = $"{_path}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, state, SerializerOptions, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            File.Move(tempPath, _path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static string Clean(string? value, string fallback)
    {
        var text = value?.Trim();
        return string.IsNullOrWhiteSpace(text) ? fallback : text;
    }

    private static string? CleanOptional(string? value)
    {
        var text = value?.Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static string ResolveDeliveryStatus(string? status, string? requestedStatus, string? licenseKeyId, Guid? licenseId)
    {
        if (!string.IsNullOrWhiteSpace(requestedStatus))
        {
            return requestedStatus.Trim();
        }

        if (!string.Equals(status?.Trim(), "Paid", StringComparison.OrdinalIgnoreCase))
        {
            return "PaymentPending";
        }

        return !string.IsNullOrWhiteSpace(licenseKeyId) || licenseId.HasValue
            ? "Ready"
            : "NeedsKey";
    }

    private static AdminSalesRecordListItem NormalizeSalesRecord(AdminSalesRecordListItem item)
    {
        var deliveryStatus = string.IsNullOrWhiteSpace(item.DeliveryStatus)
            ? ResolveDeliveryStatus(item.Status, null, item.LicenseKeyId, item.LicenseId)
            : item.DeliveryStatus;
        return item with
        {
            CustomerEmail = Clean(item.CustomerEmail, "unknown@local"),
            Plan = Clean(item.Plan, "Paid30Days"),
            Currency = Clean(item.Currency, "TRY").ToUpperInvariant(),
            Channel = Clean(item.Channel, "Manual"),
            Status = Clean(item.Status, "Paid"),
            PaymentReference = item.PaymentReference ?? string.Empty,
            DeliveryStatus = deliveryStatus,
            Notes = item.Notes ?? string.Empty
        };
    }

    private sealed class AdminOperationsState
    {
        public List<AdminSalesRecordListItem> SalesRecords { get; set; } = [];
        public List<AdminSupportCaseListItem> SupportCases { get; set; } = [];
    }
}
