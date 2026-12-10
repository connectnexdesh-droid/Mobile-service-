namespace MobileServicePro.Models;

public sealed record FirmwareCompatibilityReport(
    string Status,
    string Confidence,
    string DeviceIdentity,
    IReadOnlyList<string> MatchedIdentifiers,
    IReadOnlyList<string> ConflictingIdentifiers,
    IReadOnlyList<string> Checks,
    bool FlashPermitted)
{
    public string Summary =>
        $"{Status} — {Confidence}\n" +
        $"Device: {DeviceIdentity}\n" +
        $"Matched identifiers: {(MatchedIdentifiers.Count == 0 ? "None" : string.Join(", ", MatchedIdentifiers))}\n" +
        $"Conflicting identifiers: {(ConflictingIdentifiers.Count == 0 ? "None" : string.Join(", ", ConflictingIdentifiers))}\n" +
        string.Join("\n", Checks) +
        "\n\nFlash permitted by this build: NO";
}
