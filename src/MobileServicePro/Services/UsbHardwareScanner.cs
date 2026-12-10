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
        if (!OperatingSystem.IsWindows()) return [];
        try
        {
            using var searcher = new ManagementObjectSearcher(
                @"SELECT Name, PNPDeviceID, Manufacturer, PNPClass, Service, Status, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE PNPDeviceID LIKE 'USB%' OR PNPDeviceID LIKE 'SWD%'");
            using var results = searcher.Get();
            var devices = new List<UsbHardwareDevice>();
            foreach (ManagementObject item in results)
            {
                var pnpId = item["PNPDeviceID"] as string;
                if (string.IsNullOrWhiteSpace(pnpId)) continue;
                var isUsb = pnpId.StartsWith(@"USB\", StringComparison.OrdinalIgnoreCase);
                var isWpd = pnpId.StartsWith(@"SWD\WPDBUSENUM", StringComparison.OrdinalIgnoreCase);
                if (!isUsb && !isWpd) continue;
                var name = item["Name"] as string ?? "Unknown USB device";
                var manufacturer = item["Manufacturer"] as string;
                var deviceClass = item["PNPClass"] as string;
                var service = item["Service"] as string;
                var pnpStatus = item["Status"] as string;
                int? problemCode = null;
                try { if (item["ConfigManagerErrorCode"] is { } rawCode) problemCode = Convert.ToInt32(rawCode); } catch { }
                var match = UsbIdPattern.Match(pnpId);
                var vid = match.Success ? match.Groups["vid"].Value.ToUpperInvariant() : null;
                var pid = match.Success ? match.Groups["pid"].Value.ToUpperInvariant() : null;
                var brand = IdentifyBrand(manufacturer, name, vid);
                var identified = Identify(name, pnpId, vid, pid, deviceClass, brand, isWpd);
                if (identified is null) continue;
                var note = identified.Value.Note;
                if (problemCode is > 0) note += $" Windows reports driver/device problem code {problemCode}; check the OEM USB driver and Device Manager.";
                devices.Add(new UsbHardwareDevice(name, pnpId, identified.Value.Protocol, note,
                    manufacturer, vid, pid, deviceClass, service, pnpStatus, problemCode, brand));
            }
            return devices.GroupBy(d => d.PnpDeviceId, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First()).OrderBy(d => d.Protocol).ThenBy(d => d.Name).ToArray();
        }
        catch { return []; }
    }
    private static (string Protocol, string Note)? Identify(
        string name, string pnpId, string? vid, string? pid, string? deviceClass, string? brand, bool isWpd)
    {
        var text = $"{name} {pnpId} {deviceClass}";
        if (vid == "05C6" && pid == "9008")
            return ("Qualcomm EDL (9008)", "Qualcomm 9008 emergency-download interface detected from its USB VID/PID. Exact handset model and programmer compatibility are not verified.");
        if (vid == "0E8D")
        {
            var bootRom = text.Contains("Preloader", StringComparison.OrdinalIgnoreCase) || text.Contains("BROM", StringComparison.OrdinalIgnoreCase);
            return (bootRom ? "MediaTek BROM / Preloader candidate" : "MediaTek USB interface",
                "MediaTek USB vendor interface detected. BROM/Preloader mode, exact chipset and Download Agent authorization require separate verification.");
        }
        if (vid == "1782" || text.Contains("Spreadtrum", StringComparison.OrdinalIgnoreCase) || text.Contains("Unisoc", StringComparison.OrdinalIgnoreCase))
            return ("Unisoc / Spreadtrum USB candidate", "Unisoc/Spreadtrum USB interface candidate detected. Download mode and exact model are not confirmed by VID/PID alone.");
        if (vid == "04E8") return ("Samsung USB interface", "Samsung USB device detected. Download Mode is not confirmed by vendor ID alone.");
        if (vid == "12D1") return ("Huawei USB interface", "Huawei USB device detected. Exact service mode and handset model are not confirmed.");
        if (vid == "05C6") return ("Qualcomm USB interface", "Qualcomm USB interface detected. EDL is confirmed only when the exact 05C6:9008 interface is present.");
        if (text.Contains("Fastboot", StringComparison.OrdinalIgnoreCase) || text.Contains("Bootloader Interface", StringComparison.OrdinalIgnoreCase))
            return ("Android Fastboot USB interface", "A bootloader/Fastboot USB interface name was detected. Fastboot protocol availability is confirmed separately by the optional Fastboot client.");
        if (isWpd || string.Equals(deviceClass, "WPD", StringComparison.OrdinalIgnoreCase) || text.Contains("MTP", StringComparison.OrdinalIgnoreCase) || text.Contains("Portable Device", StringComparison.OrdinalIgnoreCase))
            return ("MTP / Portable USB device", "Windows exposed a portable-device interface. USB Debugging is not required for this detection; exact handset model may not be exposed.");
        if (!string.IsNullOrWhiteSpace(brand))
            return ($"{brand} USB interface", "A manufacturer USB interface was detected. Exact model and service mode require additional device-specific identification.");
        if (text.Contains("Android", StringComparison.OrdinalIgnoreCase))
            return ("Android USB interface", "Windows exposed an Android-labelled USB interface. Exact model and protocol require additional identification.");
        return null;
    }
    private static string? IdentifyBrand(string? manufacturer, string name, string? vid)
    {
        var source = $"{manufacturer} {name}";
        if (source.Contains("TECNO", StringComparison.OrdinalIgnoreCase)) return "TECNO";
        if (source.Contains("Infinix", StringComparison.OrdinalIgnoreCase)) return "Infinix";
        if (source.Contains("Samsung", StringComparison.OrdinalIgnoreCase)) return "Samsung";
        if (source.Contains("Xiaomi", StringComparison.OrdinalIgnoreCase) || source.Contains("Redmi", StringComparison.OrdinalIgnoreCase) || source.Contains("POCO", StringComparison.OrdinalIgnoreCase)) return "Xiaomi / Redmi / POCO";
        if (source.Contains("OnePlus", StringComparison.OrdinalIgnoreCase)) return "OnePlus";
        if (source.Contains("OPPO", StringComparison.OrdinalIgnoreCase)) return "OPPO";
        if (source.Contains("realme", StringComparison.OrdinalIgnoreCase)) return "realme";
        if (source.Contains("vivo", StringComparison.OrdinalIgnoreCase) || source.Contains("iQOO", StringComparison.OrdinalIgnoreCase)) return "vivo / iQOO";
        if (source.Contains("Google", StringComparison.OrdinalIgnoreCase) || source.Contains("Pixel", StringComparison.OrdinalIgnoreCase)) return "Google";
        if (source.Contains("Motorola", StringComparison.OrdinalIgnoreCase)) return "Motorola";
        if (source.Contains("Huawei", StringComparison.OrdinalIgnoreCase)) return "Huawei";
        if (source.Contains("HONOR", StringComparison.OrdinalIgnoreCase)) return "HONOR";
        if (source.Contains("Sony", StringComparison.OrdinalIgnoreCase)) return "Sony";
        return vid switch
        {
            "04E8" => "Samsung", "18D1" => "Google", "2717" => "Xiaomi", "2A70" => "OnePlus",
            "22D9" => "OPPO", "22B8" => "Motorola", "12D1" => "Huawei", "0FCE" => "Sony",
            "2D95" => "vivo", _ => null
        };
    }
}
