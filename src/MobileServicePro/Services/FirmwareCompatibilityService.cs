using System.Text.RegularExpressions;
using MobileServicePro.Models;

namespace MobileServicePro.Services;

public static class FirmwareCompatibilityService
{
    public static FirmwareCompatibilityReport Evaluate(AndroidDevice? device, FirmwarePackageAnalysis? package)
    {
        if (package is null)
            return new("NOT CHECKED", "No package selected", "Unknown", [], [],
                ["Select and inspect a firmware package first."], false);
        if (device is null)
            return new("NOT CHECKED", "No connected device", "Unknown", [], [],
                ["Connect a device in a supported USB/service mode first."], false);

        var deviceIdentity = string.Join(" ",
            new[] { device.Manufacturer, device.Brand, device.Model, device.Product, device.DeviceCodename,
                device.Board, device.UsbName, device.UsbVendorId, device.UsbProductId }
            .Where(x => !string.IsNullOrWhiteSpace(x)));

        var identifiers = new[] { device.Model, device.DeviceCodename, device.Product, device.Board }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .SelectMany(value => SplitIdentifiers(value!))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (identifiers.Length == 0)
        {
            var checks = new List<string>
            {
                $"Package type: {package.PackageType}",
                $"Protocol candidate: {package.ProtocolCandidate}",
                $"USB connection: {device.Mode}",
                "USB hardware descriptor: detected",
                "Exact handset model / codename: NOT EXPOSED",
                "Region / carrier match: NOT VERIFIED",
                "OEM signature / package authenticity: NOT VERIFIED",
                "Partition map / anti-rollback / authorized loader: NOT VERIFIED",
                "Firmware writing remains blocked."
            };
            return new FirmwareCompatibilityReport(
                "UNVERIFIED", "USB identity only — exact model information is unavailable",
                deviceIdentity, [], package.DeclaredDeviceIds, checks, false);
        }

        var evidenceText = package.FileName + "\n" +
            string.Join("\n", package.ArchiveEntries) + "\n" +
            string.Join("\n", package.DeclaredDeviceIds) + "\n" +
            string.Join("\n", package.Evidence);
        var matched = identifiers.Where(identifier => ContainsIdentifier(evidenceText, identifier)).ToArray();
        var declared = package.DeclaredDeviceIds.Where(id => id.Length >= 3)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var conflicting = declared.Where(id => !identifiers.Any(deviceId =>
            string.Equals(Normalize(deviceId), Normalize(id), StringComparison.OrdinalIgnoreCase))).ToArray();

        var checksList = new List<string>
        {
            $"Package type: {package.PackageType}",
            $"Protocol candidate: {package.ProtocolCandidate}",
            $"Device mode: {device.Mode} / {device.State}",
            $"Exact model/codename evidence: {(matched.Length > 0 ? "candidate evidence found" : "not found")}",
            $"Package-declared identifiers: {(declared.Length == 0 ? "none" : string.Join(", ", declared))}",
            "Region / carrier match: NOT VERIFIED",
            "OEM signature / package authenticity: NOT VERIFIED",
            "Partition map / image mapping: NOT VERIFIED",
            "Anti-rollback compatibility: NOT VERIFIED",
            "Authorized programmer / Download Agent: NOT VERIFIED"
        };

        string status;
        string confidence;
        if (declared.Length > 0 && conflicting.Length > 0 && matched.Length == 0)
        {
            status = "POTENTIAL DEVICE MISMATCH";
            confidence = "Package identifiers conflict with selected device";
            checksList.Add("Package identifiers do not match the selected device's reported model/product/codename.");
        }
        else if (matched.Length > 0)
        {
            status = "POTENTIAL MODEL MATCH";
            confidence = "Identifier evidence only — not a compatibility approval";
            checksList.Add("At least one reported device identifier appears in the package name or inspected metadata.");
        }
        else
        {
            status = "UNVERIFIED";
            confidence = "Insufficient model evidence";
            checksList.Add("No exact model/codename match was found in inspected package evidence.");
        }
        checksList.Add("Firmware writing is blocked. A protocol-specific, OEM-authorized writer and complete validation are not available.");
        return new FirmwareCompatibilityReport(status, confidence, deviceIdentity, matched, conflicting, checksList, false);
    }

    private static IEnumerable<string> SplitIdentifiers(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Length >= 3) yield return trimmed;
        foreach (Match match in Regex.Matches(trimmed,
            @"\b(BE\d{4}|KI\d{1,3}|X\d{3,}|CPH\d{3,}|RMX\d{3,}|SM-[A-Z0-9-]+|[A-Za-z][A-Za-z0-9_-]{3,})\b",
            RegexOptions.IgnoreCase))
            yield return match.Value;
    }

    private static bool ContainsIdentifier(string text, string identifier) =>
        Regex.IsMatch(text, $@"(?<![A-Za-z0-9]){Regex.Escape(identifier.Trim())}(?![A-Za-z0-9])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static string Normalize(string value) =>
        Regex.Replace(value, "[^A-Za-z0-9]", string.Empty).ToUpperInvariant();
}
