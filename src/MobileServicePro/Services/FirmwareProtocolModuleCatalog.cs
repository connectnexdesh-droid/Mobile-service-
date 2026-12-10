using MobileServicePro.Models;

namespace MobileServicePro.Services;

public static class FirmwareProtocolModuleCatalog
{
    public static IReadOnlyList<FirmwareProtocolModule> GetModules(
        IReadOnlyList<UsbHardwareDevice> usbDevices,
        AndroidDevice? selectedDevice)
    {
        var hasQualcommEdl = usbDevices.Any(d =>
            d.VendorId == "05C6" && d.ProductId == "9008");
        var hasMediaTek = usbDevices.Any(d => d.VendorId == "0E8D");
        var hasSamsungUsb = usbDevices.Any(d => d.VendorId == "04E8");

        var brand = (selectedDevice?.Manufacturer ?? selectedDevice?.Brand ?? string.Empty).ToLowerInvariant();
        var isTecno = brand.Contains("tecno");
        var isInfinix = brand.Contains("infinix");
        var isTargetBrand = isTecno || isInfinix;

        return
        [
            new(
                "Qualcomm EDL",
                hasQualcommEdl ? "9008 INTERFACE DETECTED" : "NOT DETECTED",
                "Firehose / rawprogram package signature inspection",
                "NOT ENABLED — no device-authorized programmer integration",
                "Exact product variant, signed Firehose programmer, rawprogram/patch XML, OEM authorization and rollback checks are required."),
            new(
                "MediaTek SP Flash",
                hasMediaTek ? "MEDIATEK USB INTERFACE DETECTED" : "NOT DETECTED",
                "Scatter / Download Agent package inspection",
                "NOT ENABLED — no authorized Download Agent integration",
                "Exact chipset and board, signed/authorized DA, scatter layout, secure-boot authorization and region must be verified."),
            new(
                "Samsung Download Mode",
                hasSamsungUsb ? "SAMSUNG USB INTERFACE DETECTED" : "NOT DETECTED",
                "Odin AP/BL/CP/CSC archive identification",
                "NOT ENABLED — no Samsung-authorized flashing integration",
                "Exact model and CSC, official firmware provenance, bootloader binary revision and supported OEM workflow are required."),
            new(
                "TECNO / Infinix",
                isTargetBrand ? (isTecno ? "TECNO DEVICE IDENTIFIED" : "INFINIX DEVICE IDENTIFIED") : "DEVICE NOT IDENTIFIED",
                "Brand/model hints plus MediaTek or Qualcomm package inspection",
                "MODEL PROFILE ONLY — no universal brand-wide writer",
                "TECNO and Infinix models use different chipsets and firmware formats. Exact model, codename, board and signed service files are mandatory.")
        ];
    }
}
