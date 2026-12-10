using System.Text.RegularExpressions;
using MobileServicePro.Models;

namespace MobileServicePro.Services;

public static class FirmwareCompatibilityService
{
    public static FirmwareCompatibilityReport Evaluate(
        AndroidDevice? device,
        FirmwarePackageAnalysis? package)
    {
        if (package is null)
            return new("NOT CHECKED", "No package selected", "Unknown", [], [],
                ["Select and inspect a firmware package first."], false);

        if (device is null)
            return new("NOT CHECKED", "No connected device", "Unknown", [], [],
                ["Connect a device in ADB / Fastboot mode and select it, or supply a verified model profile."], false);

        var deviceIdentity = string.Join(" ",
            new[] { device.Manufacturer, device.Brand, device.Model, device.Product, device.DeviceCodename, device.Board }
                .Where(x => !string.IsNullOrWhiteSpace(x)));

        var identifiers = new[]
        {
            device.Model, device.DeviceCodename, device.Product, device.Board
        }
        .Where(x => !string.IsNullOrWhiteSpace(x))
        .Select(x => x!.Trim())
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();

        var evidenceText = package.FileName + "\n" +
                           string.Join("\n", package.ArchiveEntries) + "\n" +
                           string.Join("\n", package.DeclaredDeviceIds) + "\n" +
                           string.Join("\n", package.Evidence);

        var matched = identifiers
            .Where(identifier => ContainsIdentifier(evidenceText, identifier))
            .ToArray();

        var declared = package.DeclaredDeviceIds;
        var conflicts = declared
            .Where(id => !identifiers.Any(deviceId =>
                string.Equals(Normalize(deviceId), Normalize(id), StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        var checks = new List<string>
        {
            $"Package type: {package.PackageType}",
            $"Protocol candidate: {package.ProtocolCandidate}",
            $"Device mode: {device.Mode} / {device.State}",
            $"Exact model/codename evidence: {(matched.Length > 0 ? "candidate evidence found" : "not found")}",
            "Region / carrier match: NOT VERIFIED",
            "OEM signature / package authenticity: NOT VERIFIED",
            "Partition map / image mapping: NOT VERIFIED",
            "Anti-rollback compatibility: NOT VERIFIED",
            "Authorized programmer / Download Agent: NOT VERIFIED"
        };

        string status;
        string confidence;

        if (declared.Length > 0 && conflicts.Length > 0 && matched.Length == 0)
        {
            status = "POTENTIAL DEVICE MISMATCH";
            confidence = "Conflicting package identifiers";
            checks.Add("The package declares device identifiers that do not match the selected device's reported identifiers.");
        }
        else if (matched.Length > 0)
        {
            status = "POTENTIAL MODEL MATCH";
            confidence = "Identifier evidence only — not a compatibility approval";
            checks.Add("At least one reported device identifier appears in the package name or inspected archive metadata.");
        }
        else
        {
            status = "UNVERIFIED";
            confidence = "Insufficient model evidence";
            checks.Add("No exact model/codename match was found in the inspected package evidence.");
        }

        checks.Add("Firmware writing is blocked in this build until a protocol-specific, OEM-authorized writer and complete validation are implemented.");

        return new FirmwareCompatibilityReport(
            status, confidence, deviceIdentity, matched, conflicts, checks, false);
    }

    private static bool ContainsIdentifier(string text, string identifier)
    {
        var escaped = Regex.Escape(identifier.Trim());
        return Regex.IsMatch(text, $@"(?<![A-Za-z0-9]){escaped}(?![A-Za-z0-9])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static string Normalize(string value) =>
        Regex.Replace(value, "[^A-Za-z0-9]", string.Empty).ToUpperInvariant();
}
