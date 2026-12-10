using System.Text.RegularExpressions;
using MobileServicePro.Models;

namespace MobileServicePro.Services;

public static class DeviceProfileCatalog
{
    public static string Describe(AndroidDevice device)
    {
        var board = device.Board ?? string.Empty;
        var hardware = device.Hardware ?? string.Empty;
        var identity = $"{board} {hardware}".ToLowerInvariant();

        var isQualcomm = identity.Contains("qcom")
                         || identity.Contains("qualcomm")
                         || identity.Contains("msm")
                         || identity.Contains("sdm")
                         || Regex.IsMatch(identity, @"\bsm\d{3,4}\b");

        var isMediaTek = identity.Contains("mediatek")
                         || Regex.IsMatch(identity, @"\bmt\d{3,4}\b");

        var isUnisoc = identity.Contains("unisoc")
                       || identity.Contains("sprd")
                       || Regex.IsMatch(identity, @"\bums\d{3,4}\b");

        var chipsetHint = isQualcomm
            ? "Qualcomm platform hint"
            : isMediaTek
                ? "MediaTek platform hint"
                : isUnisoc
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
