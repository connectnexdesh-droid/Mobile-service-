using System.IO;
using System.IO.Compression;
using System.Net.Http;

namespace MobileServicePro.Services;

public static class PlatformToolsInstaller
{
    private const string DownloadUrl = "https://dl.google.com/android/repository/platform-tools-latest-windows.zip";

    public static async Task<bool> EnsureInstalledAsync(Action<string>? report = null)
    {
        var installDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MobileServicePro", "platform-tools");

        var adbPath = Path.Combine(installDirectory, "adb.exe");
        var fastbootPath = Path.Combine(installDirectory, "fastboot.exe");

        if (File.Exists(adbPath) && File.Exists(fastbootPath))
            return true;

        var zipPath = Path.Combine(Path.GetTempPath(), $"msp-platform-tools-{Guid.NewGuid():N}.zip");

        try
        {
            report?.Invoke("Downloading official Google Android Platform-Tools...");
            Directory.CreateDirectory(installDirectory);

            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
            using var response = await http.GetAsync(DownloadUrl, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();

            await using (var output = new FileStream(zipPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await response.Content.CopyToAsync(output);

            report?.Invoke("Installing ADB and Fastboot components...");
            using var archive = ZipFile.OpenRead(zipPath);
            var root = Path.GetFullPath(installDirectory) + Path.DirectorySeparatorChar;
            const string prefix = "platform-tools/";

            foreach (var entry in archive.Entries)
            {
                var entryName = entry.FullName.Replace('\\', '/');
                if (!entryName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    continue;

                var relativeName = entryName[prefix.Length..];
                if (string.IsNullOrWhiteSpace(relativeName))
                    continue;

                var destination = Path.GetFullPath(Path.Combine(
                    installDirectory, relativeName.Replace('/', Path.DirectorySeparatorChar)));

                // Reject archive entries that attempt to escape the install directory.
                if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (entryName.EndsWith("/", StringComparison.Ordinal))
                {
                    Directory.CreateDirectory(destination);
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                using var input = entry.Open();
                using var file = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None);
                await input.CopyToAsync(file);
            }

            var ready = File.Exists(adbPath) && File.Exists(fastbootPath);
            report?.Invoke(ready
                ? "Official Android Platform-Tools installed successfully."
                : "Platform-Tools download completed, but ADB or Fastboot was not found in the package.");
            return ready;
        }
        catch (Exception ex)
        {
            report?.Invoke($"Automatic Platform-Tools setup failed: {ex.Message}");
            report?.Invoke("You can install Google's Platform-Tools manually and place them in the app's platform-tools folder or add them to PATH.");
            return false;
        }
        finally
        {
            try
            {
                if (File.Exists(zipPath))
                    File.Delete(zipPath);
            }
            catch
            {
                // Temporary-file cleanup should not interrupt application startup.
            }
        }
    }
}
