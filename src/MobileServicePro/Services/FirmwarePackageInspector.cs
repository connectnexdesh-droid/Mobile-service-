using System.IO;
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

        foreach (Match match in Regex.Matches(
            info.Name, @"\b(BE\d{4}|KI\d{1,3}|X\d{3,}|CPH\d{3,}|RMX\d{3,}|SM-[A-Z0-9-]+)\b",
            RegexOptions.IgnoreCase))
            declaredIds.Add(match.Value);

        if (extension == ".zip")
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

                    foreach (Match match in Regex.Matches(
                        name, @"\b(BE\d{4}|KI\d{1,3}|X\d{3,}|CPH\d{3,}|RMX\d{3,}|SM-[A-Z0-9-]+)\b",
                        RegexOptions.IgnoreCase))
                        declaredIds.Add(match.Value);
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
                packageType = "Invalid or unsupported ZIP archive";
                warnings.Add("The selected file could not be opened as a standard ZIP archive.");
            }
            catch (IOException ex)
            {
                warnings.Add($"Archive inspection warning: {ex.Message}");
            }
        }
        else if (extension is ".ozip" or ".ofp")
        {
            packageType = "Vendor-proprietary firmware package";
            protocol = "Vendor-specific decoder required";
            warnings.Add("The proprietary container is not decrypted or unpacked. Its model and contents cannot be verified by this build.");
        }
        else if (extension is ".tar.md5" or ".tar" or ".tgz")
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

        if (declaredIds.Count == 0)
            warnings.Add("No explicit target device identifier was read from the inspected package metadata.");

        if (!archiveOpened && extension == ".zip")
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
        foreach (var line in metadata.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = line.Trim().Split('=', 2);
            if (pair.Length != 2)
                continue;

            var key = pair[0].Trim();
            var value = pair[1].Trim();

            if (key.Equals("pre-device", StringComparison.OrdinalIgnoreCase))
            {
                evidence.Add($"pre-device={value}");
                foreach (var id in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    if (id.Length >= 3)
                        declaredIds.Add(id);
            }
            else if (key.Equals("post-build", StringComparison.OrdinalIgnoreCase))
            {
                evidence.Add($"post-build={value}");
                var fingerprintParts = value.Split('/', StringSplitOptions.RemoveEmptyEntries);
                if (fingerprintParts.Length >= 3)
                {
                    declaredIds.Add(fingerprintParts[1]);
                    var devicePart = fingerprintParts[2].Split(':', 2)[0];
                    if (devicePart.Length >= 3)
                        declaredIds.Add(devicePart);
                }
            }
        }
    }
}
