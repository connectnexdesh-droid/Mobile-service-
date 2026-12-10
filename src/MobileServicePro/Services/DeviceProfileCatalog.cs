using System.Text.RegularExpressions;
using MobileServicePro.Models;

namespace MobileServicePro.Services;

public static class DeviceProfileCatalog
{
    public static string Describe(AndroidDevice device)
    {
        var manufacturer = device.Manufacturer ?? device.Brand ?? "Not reported";
        var model = device.Model ?? "Not reported";
        var product = device.Product ?? device.DeviceCodename ?? "Not reported";
        var identity = $"{manufacturer} {model} {product} {device.BuildFingerprint}".ToLowerInvariant();
        var boardIdentity = $"{device.Board} {device.Hardware}".ToLowerInvariant();

        var brand = IdentifyBrand(identity, manufacturer);
        var chipsetHint = IdentifyChipset(boardIdentity);
        var modelCode = Regex.Match($"{device.Model} {device.Product}",
            @"\b[A-Z]{2,}[0-9]{2,}[A-Z0-9-]*\b",
            RegexOptions.IgnoreCase).Value;

        var recognition = !string.IsNullOrWhiteSpace(device.Model)
            ? "ADB property-based model identification"
            : !string.IsNullOrWhiteSpace(device.Product)
                ? "ADB product/codename identification"
                : "Partial identification — model properties unavailable";

        return
            "AUTOMATIC DEVICE RECOGNITION\n" +
            $"Recognized brand: {brand}\n" +
            $"Reported manufacturer: {manufacturer}\n" +
            $"Reported model: {model}\n" +
            $"Product / codename: {product}\n" +
            $"Possible model code: {(string.IsNullOrWhiteSpace(modelCode) ? "Not identified" : modelCode)}\n" +
            $"Recognition method: {recognition}\n\n" +
            "ADVANCED HARDWARE & SOFTWARE INFORMATION\n" +
            $"Chipset family hint: {chipsetHint}\n" +
            $"Board: {device.Board ?? "Not reported"}\n" +
            $"Hardware: {device.Hardware ?? "Not reported"}\n" +
            $"Android version: {device.AndroidVersion ?? "Not reported"}\n" +
            $"Android API level: {device.AndroidApiLevel ?? "Not reported"}\n" +
            $"Build ID: {device.BuildId ?? "Not reported"}\n" +
            $"Security patch: {device.SecurityPatch ?? "Not reported"}\n" +
            $"CPU ABI: {device.CpuAbi ?? "Not reported"}\n" +
            $"Bootloader: {device.Bootloader ?? "Not reported"}\n" +
            $"Baseband: {device.Baseband ?? "Not reported"}\n" +
            $"Build fingerprint: {device.BuildFingerprint ?? "Not reported"}\n\n" +
            "Note: Recognition uses properties reported by Android. It is a useful identification hint, not independent hardware attestation or firmware compatibility approval.";
    }

    private static string IdentifyBrand(string identity, string reportedManufacturer)
    {
        if (identity.Contains("oneplus")) return "OnePlus";
        if (identity.Contains("samsung")) return "Samsung";
        if (identity.Contains("xiaomi") || identity.Contains("redmi") || identity.Contains("poco")) return "Xiaomi / Redmi / POCO";
        if (identity.Contains("oppo")) return "OPPO";
        if (identity.Contains("realme")) return "realme";
        if (identity.Contains("vivo") || identity.Contains("iqoo")) return "vivo / iQOO";
        if (identity.Contains("google") || identity.Contains("pixel")) return "Google Pixel";
        if (identity.Contains("motorola") || identity.Contains("moto")) return "Motorola";
        if (identity.Contains("huawei")) return "Huawei";
        if (identity.Contains("honor")) return "HONOR";
        if (identity.Contains("tecno")) return "TECNO";
        if (identity.Contains("infinix")) return "Infinix";
        if (identity.Contains("itel")) return "itel";
        if (identity.Contains("nokia") || identity.Contains("hmd")) return "Nokia / HMD";
        if (identity.Contains("asus")) return "ASUS";
        if (identity.Contains("sony")) return "Sony";
        return string.IsNullOrWhiteSpace(reportedManufacturer) ? "Unknown Android brand" : reportedManufacturer;
    }

    private static string IdentifyChipset(string identity)
    {
        if (identity.Contains("qcom") || identity.Contains("qualcomm") || identity.Contains("msm")
            || identity.Contains("sdm") || Regex.IsMatch(identity, @"\bsm\d{3,4}\b"))
            return "Qualcomm platform hint";
        if (identity.Contains("mediatek") || Regex.IsMatch(identity, @"\bmt\d{3,4}\b"))
            return "MediaTek platform hint";
        if (identity.Contains("unisoc") || identity.Contains("sprd") || Regex.IsMatch(identity, @"\bums\d{3,4}\b"))
            return "Unisoc / Spreadtrum platform hint";
        if (identity.Contains("exynos"))
            return "Samsung Exynos platform hint";
        if (identity.Contains("tensor"))
            return "Google Tensor platform hint";
        return "Not identified from reported board properties";
    }
}
