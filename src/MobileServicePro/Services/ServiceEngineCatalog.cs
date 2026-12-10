using MobileServicePro.Models;

namespace MobileServicePro.Services;

public static class ServiceEngineCatalog
{
    public static IReadOnlyList<ServiceEngineInfo> GetEngines(bool adbReady, bool fastbootReady) =>
    [
        new("ADB", adbReady ? "READY" : "NOT FOUND",
            "Android device discovery, authorized diagnostics and supported reboot actions."),
        new("Fastboot", fastbootReady ? "READY" : "NOT FOUND",
            "Bootloader device discovery and supported Fastboot queries / reboot actions."),
        new("Qualcomm EDL", "DETECTION ONLY",
            "USB 9008 identification. No programmer, loader or firmware writing is bundled."),
        new("MediaTek BROM / Preloader", "DETECTION HINTS",
            "Recognizes MediaTek USB vendor interfaces. No Download Agent or flashing action is enabled."),
        new("Samsung Download Mode", "DETECTION HINTS",
            "Recognizes Samsung USB interfaces. Download Mode and firmware compatibility need a dedicated verified adapter."),
        new("Unisoc / Spreadtrum", "DETECTION HINTS",
            "Recognizes common Unisoc USB interface identifiers. No download or flashing action is enabled."),
        new("Huawei / HiSilicon", "USB IDENTIFICATION",
            "Recognizes Huawei USB interfaces. No proprietary service protocol is implemented."),
        new("Firmware / Custom ROM", "VALIDATION REQUIRED",
            "A future device-specific module must validate exact model, region, package signature and partition layout before writes.")
    ];
}
