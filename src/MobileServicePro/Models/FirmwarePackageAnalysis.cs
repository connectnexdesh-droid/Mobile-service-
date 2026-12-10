namespace MobileServicePro.Models;

public sealed record FirmwarePackageAnalysis(
    string FilePath,
    string FileName,
    long FileSize,
    string Sha256,
    string PackageType,
    string ProtocolCandidate,
    IReadOnlyList<string> ArchiveEntries,
    IReadOnlyList<string> DeclaredDeviceIds,
    IReadOnlyList<string> Evidence,
    IReadOnlyList<string> Warnings,
    bool ArchiveOpened);
