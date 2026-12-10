using MobileServicePro.Models;

namespace MobileServicePro.Services;

public static class OnePlusNordN10Profile
{
    private static readonly Dictionary<string, string> Variants = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BE2025"] = "Metro variant (catalogue mapping; verify carrier)",
        ["BE2026"] = "North American variant",
        ["BE2028"] = "T-Mobile variant",
        ["BE2029"] = "Europe / Global variant"
    };

    public static string? Describe(AndroidDevice device)
    {
        var model = device.Model?.Trim() ?? string.Empty;
        var product = device.Product?.Trim() ?? string.Empty;
        var codenameValue = device.DeviceCodename?.Trim() ?? string.Empty;
        var identity = $"{model} {product} {codenameValue}";

        var modelCode = Variants.Keys.FirstOrDefault(code =>
            identity.Contains(code, StringComparison.OrdinalIgnoreCase));

        var codename = identity.Contains("billie8t", StringComparison.OrdinalIgnoreCase)
            ? "billie8t"
            : identity.Contains("billie8", StringComparison.OrdinalIgnoreCase)
                ? "billie8"
                : null;

        var isOnePlus = (device.Manufacturer?.Contains("OnePlus", StringComparison.OrdinalIgnoreCase) ?? false)
                        || model.Contains("OnePlus Nord N10", StringComparison.OrdinalIgnoreCase)
                        || codename is not null
                        || modelCode is not null;

        if (!isOnePlus || (modelCode is null && codename is null &&
            !identity.Contains("Nord N10", StringComparison.OrdinalIgnoreCase)))
            return null;

        var variant = modelCode is not null
            ? $"{modelCode} — {Variants[modelCode]}"
            : "Exact BE model number not identified";

        return
            "SUPPORTED DEVICE PROFILE: OnePlus Nord N10 5G\n" +
            $"Model variant: {variant}\n" +
            $"Device codename: {codename ?? "Not identified"}\n" +
            "Platform: Qualcomm Snapdragon 690 5G\n" +
            "Service status: Fastboot product-hint identification supported. Normal USB detection does not require ADB. Firmware flashing remains locked until exact model, region, package integrity and loader compatibility are verified.\n" +
            "Important: A Qualcomm 9008 / EDL connection alone does not prove the phone model.";
    }
}
