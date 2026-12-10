using MobileServicePro.Models;

namespace MobileServicePro.Services;

public static class DeviceProfileCatalog
{
    public static string Describe(AndroidDevice device)
    {
        var board = device.Board ?? string.Empty;
        var hardware = device.Hardware ?? string.Empty;
        var identity = $"{board} {hardware}".ToLowerInvariant();

        var chipsetHint =
            identity.Contains("qcom") || identity.Contains("qualcomm") || identity.Contains("sm")
                ? "Qualcomm platform hint"
                : identity.Contains("mt") || identity.Contains("mediatek")
                    ? "MediaTek platform hint"
                    : identity.Contains("unisoc") || identity.Contains("sprd") || identity.Contains("ums")
                        ? "Unisoc / Spreadtrum platform hint"
                        : identity.Contains("exynos")
                            ? "Samsung Exynos platform hint"
                            : "Chipset family not identified";

        return
            $"Chipset / board hint: {chipsetHint}\n" +
            $"Board: {device.Board ?? "Not reported"}\n" +
            $"Hardware: {device.Hardware ?? "Not reported"}\n" +
            $"Android version: {device.AndroidVersion ?? "Not reported"}\n" +
            $"Build fingerprint: {device.BuildFingerprint ?? "Not reported"}\n" +
            "Note: Android properties are device-reported identifiers, not independent proof of hardware identity.";
    }
}
