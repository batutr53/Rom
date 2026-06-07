using System.Management;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace MacroApp.Licensing.Client.DeviceFingerprint;

public sealed class WindowsDeviceFingerprintService : IDeviceFingerprintService
{
    private readonly Task<DeviceFingerprintResult> _fingerprintTask;

    public WindowsDeviceFingerprintService()
    {
        _fingerprintTask = Task.Run(ComputeFingerprint);
    }

    public async Task<DeviceFingerprintResult> GetFingerprintAsync(CancellationToken cancellationToken)
    {
        var completed = await Task.WhenAny(_fingerprintTask, Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken)).ConfigureAwait(false);
        if (completed != _fingerprintTask)
        {
            cancellationToken.ThrowIfCancellationRequested();
        }

        return await _fingerprintTask.ConfigureAwait(false);
    }

    private static DeviceFingerprintResult ComputeFingerprint()
    {
        var parts = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        Add(parts, "MachineGuid", ReadMachineGuid());
        Add(parts, "UserName", Environment.UserName);
        Add(parts, "ComputerName", Environment.MachineName);
        Add(parts, "OS", Environment.OSVersion.VersionString);
        Add(parts, "Processor", QueryWmi("Win32_Processor", "ProcessorId"));
        Add(parts, "BiosSerial", QueryWmi("Win32_BIOS", "SerialNumber"));
        Add(parts, "BaseboardSerial", QueryWmi("Win32_BaseBoard", "SerialNumber"));
        Add(parts, "DiskSerial", QueryWmi("Win32_DiskDrive", "SerialNumber"));
        Add(parts, "Macs", string.Join(',', NetworkInterface.GetAllNetworkInterfaces()
            .Where(x => x.OperationalStatus == OperationalStatus.Up)
            .Select(x => x.GetPhysicalAddress().ToString())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)));

        var payload = string.Join('\n', parts.Select(x => $"{x.Key}={x.Value}"));
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
        return new DeviceFingerprintResult(hash, payload);
    }

    private static void Add(IDictionary<string, string> parts, string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        parts[key] = value.Trim().ToUpperInvariant();
    }

    private static string? ReadMachineGuid()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
        return key?.GetValue("MachineGuid")?.ToString();
    }

    private static string? QueryWmi(string className, string propertyName)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher($"SELECT {propertyName} FROM {className}");
            foreach (var item in searcher.Get())
            {
                var value = item[propertyName]?.ToString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }
        catch (ManagementException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }

        return null;
    }
}
