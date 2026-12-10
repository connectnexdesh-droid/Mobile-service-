using System.Management;
using System.Text.RegularExpressions;
using MobileServicePro.Models;

namespace MobileServicePro.Services;

public sealed class UsbHardwareScanner
{
    private static readonly Regex UsbIdPattern = new(
        @"VID_(?<vid>[0-9A-F]{4})&PID_(?<pid>[0-9A-F]{4})",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public Task<IReadOnlyList<UsbHardwareDevice>> ScanAsync() => Task.Run(Scan);

    private static IReadOnlyList<UsbHardwareDevice> Scan()
    {
        if (!OperatingSystem.IsWindows())
            return [];

        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name, PNPDeviceID, Manufacturer FROM Win32_PnPEntity WHERE PNPDeviceID LIKE 'USB%'");
            using var results = searcher.Get();

            var devices = new List<UsbHardwareDevice>();
            foreach (ManagementObject item in results)
            {
                var pnpId = item["PNPDeviceID"] as string;
                if (string.IsNullOrWhiteSpace(pnpId))
                    continue;

                var name = item["Name"] as string ?? "Unknown USB device";
                var manufacturer = item["Manufacturer"] as string;
                var match = UsbIdPattern.Match(pnpId);
                var vid = match.Success ? match.Groups["vid"].Value.ToUpperInvariant() : null;
                var pid = match.Success ? match.Groups["pid"].Value.ToUpperInvariant() : null;
                var identified = Identify(name, pnpId, vid, pid);

                if (identified is null)
                    continue;

                devices.Add(new UsbHardwareDevice(
                    name,
                    pnpId,
                    identified.Value.Protocol,
                    identified.Value.Note,
                    manufacturer,
                    vid,
                    pid));
            }

            return devices
                .GroupBy(d => d.PnpDeviceId, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(d => d.Protocol)
                .ThenBy(d => d.Name)
                .ToArray();
        }
        catch
        {
            // USB discovery is best-effort; a WMI failure must not break ADB/Fastboot scanning.
            return [];
        }
    }

    private static (string Protocol, string Note)? Identify(
        string name, string pnpId, string? vid, string? pid)
    {
        var text = $"{name} {pnpId}";

        if (vid == "05C6" && pid == "9008")
            return ("Qualcomm EDL (9008)",
                "Qualcomm emergency-download USB interface detected. The handset model and loader compatibility are not verified.");

        if (vid == "0E8D")
            return ("MediaTek USB (BROM / Preloader candidate)",
                "MediaTek USB vendor interface detected. The active boot mode and exact chipset are not proven by VID/PID alone.");

        if (vid == "1782" || text.Contains("Spreadtrum", StringComparison.OrdinalIgnoreCase)
                           || text.Contains("Unisoc", StringComparison.OrdinalIgnoreCase))
            return ("Unisoc / Spreadtrum USB candidate",
                "Unisoc/Spreadtrum interface candidate detected. Download mode and model require further verification.");

        if (vid == "04E8")
            return ("Samsung USB interface",
                "Samsung USB device detected. Download Mode is not confirmed by vendor ID alone.");

        if (vid == "12D1")
            return ("Huawei USB interface",
                "Huawei USB device detected. HiSilicon service mode and model are not confirmed.");

        if (text.Contains("Android", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Fastboot", StringComparison.OrdinalIgnoreCase)
            || text.Contains("ADB", StringComparison.OrdinalIgnoreCase))
            return ("Android USB interface",
                "Generic Android USB interface detected. Use the ADB/Fastboot device list for protocol-level confirmation.");

        if (text.Contains("Qualcomm", StringComparison.OrdinalIgnoreCase))
            return ("Qualcomm USB interface",
                "Qualcomm USB interface candidate detected. EDL mode is not confirmed unless VID_05C6&PID_9008 is present.");

        return null;
    }
}
