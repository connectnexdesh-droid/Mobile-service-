using System.IO;
using System.Text.RegularExpressions;
using MobileServicePro.Models;

namespace MobileServicePro.Services;

public sealed class AndroidPlatformTools
{
    private string? _adbPath;
    private string? _fastbootPath;

    public AndroidPlatformTools() => RefreshToolPaths();

    public bool AdbReady => _adbPath is not null;
    public bool FastbootReady => _fastbootPath is not null;
    public bool ToolsReady => AdbReady && FastbootReady;

    public void RefreshToolPaths()
    {
        _adbPath = FindTool("adb");
        _fastbootPath = FindTool("fastboot");
    }

    public string ToolStatus =>
        $"ADB: {(_adbPath is null ? "Not found" : "Ready")}    |    Fastboot: {(_fastbootPath is null ? "Not found" : "Ready")}";

    public async Task<IReadOnlyList<AndroidDevice>> GetConnectedDevicesAsync()
    {
        var devices = new List<AndroidDevice>();

        if (_adbPath is not null)
        {
            var result = await ProcessRunner.RunAsync(_adbPath, ["devices", "-l"]);
            if (result.Success)
            {
                foreach (var line in result.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1))
                {
                    var parts = Regex.Split(line.Trim(), @"\s+");
                    if (parts.Length < 2 || parts[0].StartsWith("*", StringComparison.Ordinal))
                        continue;

                    var serial = parts[0];
                    var state = parts[1];
                    var values = ParseKeyValues(parts.Skip(2));
                    string? manufacturer = null;
                    string? brand = null;
                    string? model = values.GetValueOrDefault("model");
                    string? product = values.GetValueOrDefault("product");
                    string? deviceCodename = null;
                    string? board = null;
                    string? hardware = null;
                    string? androidVersion = null;
                    string? apiLevel = null;
                    string? buildId = null;
                    string? securityPatch = null;
                    string? cpuAbi = null;
                    string? bootloader = null;
                    string? baseband = null;
                    string? fingerprint = null;

                    if (state == "device")
                    {
                        var props = await ReadAdbPropertiesAsync(serial);
                        manufacturer = FirstValue(props, "ro.product.manufacturer", "ro.product.vendor.manufacturer");
                        brand = FirstValue(props, "ro.product.brand", "ro.product.vendor.brand");
                        model ??= FirstValue(props, "ro.product.model", "ro.product.vendor.model");
                        product ??= FirstValue(props, "ro.product.name", "ro.product.vendor.name");
                        deviceCodename = FirstValue(props, "ro.product.device", "ro.product.vendor.device", "ro.build.product");
                        board = FirstValue(props, "ro.board.platform");
                        hardware = FirstValue(props, "ro.hardware");
                        androidVersion = FirstValue(props, "ro.build.version.release");
                        apiLevel = FirstValue(props, "ro.build.version.sdk");
                        buildId = FirstValue(props, "ro.build.id");
                        securityPatch = FirstValue(props, "ro.build.version.security_patch");
                        cpuAbi = FirstValue(props, "ro.product.cpu.abi");
                        bootloader = FirstValue(props, "ro.bootloader");
                        baseband = FirstValue(props, "gsm.version.baseband", "ro.boot.baseband");
                        fingerprint = FirstValue(props, "ro.build.fingerprint");
                    }

                    devices.Add(new AndroidDevice
                    {
                        Serial = serial,
                        Mode = "ADB",
                        State = state,
                        Manufacturer = manufacturer,
                        Brand = brand,
                        Model = model,
                        Product = product,
                        DeviceCodename = deviceCodename,
                        Board = board,
                        Hardware = hardware,
                        AndroidVersion = androidVersion,
                        AndroidApiLevel = apiLevel,
                        BuildId = buildId,
                        SecurityPatch = securityPatch,
                        CpuAbi = cpuAbi,
                        Bootloader = bootloader,
                        Baseband = baseband,
                        BuildFingerprint = fingerprint
                    });
                }
            }
        }

        if (_fastbootPath is not null)
        {
            var result = await ProcessRunner.RunAsync(_fastbootPath, ["devices"]);
            if (result.Success)
            {
                foreach (var line in result.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = Regex.Split(line.Trim(), @"\s+");
                    if (parts.Length < 1 || string.IsNullOrWhiteSpace(parts[0]))
                        continue;

                    var serial = parts[0];
                    var productResult = await ProcessRunner.RunAsync(_fastbootPath,
                        ["-s", serial, "getvar", "product"], TimeSpan.FromSeconds(8));
                    var product = Regex.Match(productResult.CombinedOutput, @"product:\s*(.+)", RegexOptions.IgnoreCase)
                        .Groups[1].Value.Trim();

                    devices.Add(new AndroidDevice
                    {
                        Serial = serial,
                        Mode = "Fastboot",
                        State = "fastboot",
                        Product = string.IsNullOrWhiteSpace(product) ? null : product
                    });
                }
            }
        }

        return devices;
    }

    public Task<ProcessResult> RunAdbAsync(string serial, params string[] arguments)
    {
        if (_adbPath is null)
            return Task.FromResult(new ProcessResult(-1, string.Empty, "adb.exe was not found."));
        return ProcessRunner.RunAsync(_adbPath, ["-s", serial, .. arguments]);
    }

    public Task<ProcessResult> RunFastbootAsync(string serial, params string[] arguments)
    {
        if (_fastbootPath is null)
            return Task.FromResult(new ProcessResult(-1, string.Empty, "fastboot.exe was not found."));
        return ProcessRunner.RunAsync(_fastbootPath, ["-s", serial, .. arguments]);
    }

    private async Task<Dictionary<string, string>> ReadAdbPropertiesAsync(string serial)
    {
        var result = await RunAdbAsync(serial, "shell", "getprop");
        var properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!result.Success)
            return properties;

        foreach (Match match in Regex.Matches(result.StandardOutput,
                     @"\[(?<key>[^\]]+)\]:\s*\[(?<value>[^\]]*)\]"))
            properties[match.Groups["key"].Value] = match.Groups["value"].Value;

        return properties;
    }

    private static string? FirstValue(IReadOnlyDictionary<string, string> values, params string[] keys)
    {
        foreach (var key in keys)
            if (values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
                return value.Trim();
        return null;
    }

    private static Dictionary<string, string> ParseKeyValues(IEnumerable<string> tokens)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var token in tokens)
        {
            var pair = token.Split('=', 2);
            if (pair.Length == 2)
                values[pair[0]] = pair[1];
        }
        return values;
    }

    private static string? FindTool(string name)
    {
        var executable = OperatingSystem.IsWindows() ? $"{name}.exe" : name;
        var localTools = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MobileServicePro", "platform-tools", executable);
        var candidates = new[]
        {
            localTools,
            Path.Combine(AppContext.BaseDirectory, "platform-tools", executable),
            Path.Combine(AppContext.BaseDirectory, executable)
        };

        foreach (var candidate in candidates)
            if (File.Exists(candidate))
                return candidate;

        var pathValue = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var folder in pathValue.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.Combine(folder.Trim(), executable);
            if (File.Exists(candidate))
                return candidate;
        }

        return null;
    }
}
