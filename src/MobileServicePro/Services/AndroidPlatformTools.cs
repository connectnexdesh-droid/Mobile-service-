using System.IO;
using System.Text.RegularExpressions;
using MobileServicePro.Models;
namespace MobileServicePro.Services;
public sealed class AndroidPlatformTools
{
    private string? _fastbootPath;
    public AndroidPlatformTools() => RefreshToolPaths();
    public bool FastbootReady => _fastbootPath is not null;
    public void RefreshToolPaths() => _fastbootPath = FindTool("fastboot");
    public string ToolStatus =>
        $"Native USB: Windows Plug-and-Play | MTP: Windows Portable Devices API | ADB: Not used | Fastboot: {(FastbootReady ? "Optional client ready" : "Optional client not installed")}";
    public async Task<IReadOnlyList<AndroidDevice>> GetFastbootDevicesAsync()
    {
        var devices = new List<AndroidDevice>();
        if (_fastbootPath is null) return devices;
        var result = await ProcessRunner.RunAsync(_fastbootPath, ["devices"]);
        if (!result.Success) return devices;
        foreach (var line in result.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = Regex.Split(line.Trim(), @"\s+");
            if (parts.Length < 1 || string.IsNullOrWhiteSpace(parts[0])) continue;
            var serial = parts[0];
            var productResult = await ProcessRunner.RunAsync(_fastbootPath, ["-s", serial, "getvar", "product"], TimeSpan.FromSeconds(8));
            var product = Regex.Match(productResult.CombinedOutput, @"product:\s*(.+)", RegexOptions.IgnoreCase).Groups[1].Value.Trim();
            devices.Add(new AndroidDevice
            {
                Serial = serial, Mode = "Fastboot", State = "fastboot",
                Product = string.IsNullOrWhiteSpace(product) ? null : product
            });
        }
        return devices;
    }
    public Task<ProcessResult> RunFastbootAsync(string serial, params string[] arguments)
    {
        if (_fastbootPath is null)
            return Task.FromResult(new ProcessResult(-1, string.Empty, "fastboot.exe was not found. Fastboot is optional; native USB detection does not require it."));
        return ProcessRunner.RunAsync(_fastbootPath, ["-s", serial, .. arguments]);
    }
    private static string? FindTool(string name)
    {
        var executable = OperatingSystem.IsWindows() ? $"{name}.exe" : name;
        var localTools = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MobileServicePro", "platform-tools", executable);
        var candidates = new[] { localTools, Path.Combine(AppContext.BaseDirectory, "platform-tools", executable), Path.Combine(AppContext.BaseDirectory, executable) };
        foreach (var candidate in candidates) if (File.Exists(candidate)) return candidate;
        var pathValue = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var folder in pathValue.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.Combine(folder.Trim(), executable);
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }
}
