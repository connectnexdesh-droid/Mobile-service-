using System.Management;
using MobileServicePro.Models;

namespace MobileServicePro.Services;

public sealed class QualcommEdlDetector
{
    public Task<QualcommEdlScanResult> ScanAsync() =>
        Task.Run(Scan);

    private static QualcommEdlScanResult Scan()
    {
        if (!OperatingSystem.IsWindows())
            return new QualcommEdlScanResult([], "Qualcomm EDL detection is available on Windows only.");

        try
        {
            var devices = new List<string>();
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name, PNPDeviceID FROM Win32_PnPEntity");
            using var results = searcher.Get();

            foreach (ManagementObject item in results)
            {
                var pnpId = item["PNPDeviceID"] as string;
                if (string.IsNullOrWhiteSpace(pnpId) ||
                    !pnpId.Contains("VID_05C6&PID_9008", StringComparison.OrdinalIgnoreCase))
                    continue;

                var name = item["Name"] as string;
                devices.Add(string.IsNullOrWhiteSpace(name)
                    ? "Qualcomm HS-USB QDLoader 9008"
                    : name);
            }

            return new QualcommEdlScanResult(devices.Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
        }
        catch (Exception ex)
        {
            return new QualcommEdlScanResult([], ex.Message);
        }
    }
}
