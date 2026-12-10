using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using MobileServicePro.Models;

namespace MobileServicePro.Services;

public sealed class FirmwarePackageInspector
{
    private const int MaxEntriesToInspect = 500;
    private const int MaxMetadataBytes = 128 * 1024;

    public async Task<FirmwarePackageAnalysis> AnalyzeAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        var info = new FileInfo(filePath);
        if (!info.Exists)
            throw new FileNotFoundException("Firmware package not found.", filePath);

        await using var stream = new FileStream(
            filePath, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 1024 * 1024, useAsync: true);
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));

        var entries = new List<string>();
        var declaredIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var evidence = new List<string>();
        var warnings = new List<string>();
        var archiveOpened = false;
        var packageType = "Unknown / proprietary package";
        var protocol = "Not identified from package structure";

        var extension = info.Name.EndsWith(".tar.md5", StringComparison.OrdinalIgnoreCase)
            ? ".tar.md5"
            : info.Extension.ToLowerInvariant();

        if (extension is ".zip" or ".ozip" or ".ofp")
        {
            try
            {
                using var archive = ZipFile.OpenRead(filePath);
                archiveOpened = true;

                foreach (var entry in archive.Entries.Take(MaxEntriesToInspect))
                {
                    entries.Add(entry.FullName);
                    var name = entry.FullName.Replace('\\', '/');

                    if (name.EndsWith("META-INF/com/android/metadata", StringComparison.OrdinalIgnoreCase))
                    {
                        var metadata = await ReadEntryTextAsync(entry, cancellationToken);
                        ParseOtaMetadata(metadata, declaredIds, evidence);
                    }

                    var pathTokens = Regex.Split(name, @"[^A-Za-z0-9]+")
                        .Where(token => token.Length >= 4);
                    foreach (var token in pathTokens)
                    {
                        if (Regex.IsMatch(token, @"^(BE\d{4}|KI\d{2,}|X\d{3,}|CPH\d{3,}|RMX\d{3,})$", RegexOptions.IgnoreCase))
                            declaredIds.Add(token);
                    }
                }

                if (archive.Entries.Count > MaxEntriesToInspect)
                    warnings.Add($"Only the first {MaxEntriesToInspect} archive entries were inspected.");

                var names = string.Join("\n", entries);
                var hasRawprogram = Regex.IsMatch(names, @"rawprogram\d*\.xml", RegexOptions.IgnoreCase);
                var hasPatch = Regex.IsMatch(names, @"patch\d*\.xml", RegexOptions.IgnoreCase);
                var hasFirehose = Regex.IsMatch(names, @"prog_firehose.*\.(mbn|elf)", RegexOptions.IgnoreCase);

                var hasScatter = Regex.IsMatch(names, @"(^|/)MT[0-9A-Za-z_-]*_Android_scatter\.txt$|scatter\.txt$", RegexOptions.IgnoreCase);
                var hasDownloadAgent = Regex.IsMatch(names, @"(^|/)(DA|MTK_AllInOne_DA|download.?agent).*\.(bin|da|auth)$", RegexOptions.IgnoreCase);

                var hasSamsungParts = Regex.IsMatch(names, @"(^|/)(AP|BL|CP|CSC|HOME_CSC)_[^/]+", RegexOptions.IgnoreCase);
                var hasPayload = entries.Any(e => e.EndsWith("payload.bin", StringComparison.OrdinalIgnoreCase));

                if (hasRawprogram && hasPatch)
                {
                    packageType = "Qualcomm EDL firmware package candidate";
                    protocol = "Qualcomm EDL";
                    evidence.Add("rawprogram XML and patch XML entries found.");
                    evidence.Add(hasFirehose
                        ? "Firehose programmer file name found; signature and device authorization are not verified."
                        : "No obvious Firehose programmer file found in inspected archive entries.");
                }
                else if (hasScatter)
                {
                    packageType = "MediaTek scatter firmware package candidate";
                    protocol = "MediaTek SP Flash";
                    evidence.Add("MediaTek scatter file found.");
                    evidence.Add(hasDownloadAgent
                        ? "Download Agent-like file name found; authenticity and chipset authorization are not verified."
                        : "No obvious Download Agent file found in inspected archive entries.");
                }
                else if (hasSamsungParts)
                {
                    packageType = "Samsung Odin firmware package candidate";
                    protocol = "Samsung Download Mode";
                    evidence.Add("AP/BL/CP/CSC-style package entry found.");
                }
                else if (hasPayload)
                {
                    packageType = "Android OTA / payload package candidate";
                    protocol = "Android OTA / Recovery";
                    evidence.Add("payload.bin found in archive.");
                }
                else
                {
                    packageType = "ZIP-based firmware or ROM archive";
                    evidence.Add("ZIP structure opened; no recognized protocol manifest was found.");
                }
            }
            catch (InvalidDataException)
            {
                packageType = "Encrypted, proprietary or invalid archive";
                warnings.Add("The selected file could not be opened as a standard ZIP archive.");
            }
            catch (IOException ex)
            {
                warnings.Add($"Archive inspection warning: {ex.Message}");
            }
        }
        else if (extension == ".tar.md5" || extension == ".tar" || extension == ".tgz")
        {
            packageType = "TAR-based OEM firmware archive candidate";
            protocol = extension == ".tar.md5" ? "Samsung Download Mode candidate" : "OEM TAR archive";
            evidence.Add("TAR-family extension detected; archive contents and signature were not parsed in this build.");
        }
        else if (extension == ".pac")
        {
            packageType = "Unisoc PAC package candidate";
            protocol = "Unisoc";
            evidence.Add("PAC extension detected; package signature and target hardware were not inspected.");
        }
        else if (extension is ".img" or ".bin" or ".mbn" or ".elf")
        {
            packageType = "Raw partition / programmer image";
            protocol = "Requires device-specific mapping";
            evidence.Add("Raw image detected. Partition purpose cannot be inferred safely from extension alone.");
        }
        else if (extension == ".ofp" || extension == ".ozip")
        {
            packageType = "Vendor-proprietary encrypted package";
            warnings.Add("Proprietary package contents are not decrypted or extracted.");
        }

        if (declaredIds.Count == 0)
            warnings.Add("No explicit target device identifier was read from the inspected package metadata.");

        if (!archiveOpened && (extension is ".zip" or ".ozip" or ".ofp"))
            warnings.Add("Package internals remain unverified.");

        return new FirmwarePackageAnalysis(
            info.FullName,
            info.Name,
            info.Length,
            hash,
            packageType,
            protocol,
            entries,
            declaredIds.OrderBy(x => x).ToArray(),
            evidence,
            warnings,
            archiveOpened);
    }

    private static async Task<string> ReadEntryTextAsync(
        ZipArchiveEntry entry, CancellationToken cancellationToken)
    {
        if (entry.Length <= 0 || entry.Length > MaxMetadataBytes)
            return string.Empty;

        await using var input = entry.Open();
        using var output = new MemoryStream();
        var buffer = new byte[8192];
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (output.Length + read > MaxMetadataBytes)
                break;
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }
        return Encoding.UTF8.GetString(output.ToArray());
    }

    private static void ParseOtaMetadata(
        string metadata, ISet<string> declaredIds, ICollection<string> evidence)
    {
        foreach (Match match in Regex.Matches(metadata,
                     @"^(?:pre-device|post-build|post-build-incremental)=(.+)$",
                     RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            var value = match.Groups[1].Value.Trim();
            evidence.Add($"{match.Groups[0].Value.Trim()}");
            foreach (var token in Regex.Split(value, @"[^A-Za-z0-9_-]+"))
                if (token.Length >= 4)
                    declaredIds.Add(token);
        }
    }
}
