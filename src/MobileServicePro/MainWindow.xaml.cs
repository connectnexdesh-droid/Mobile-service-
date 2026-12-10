using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using MobileServicePro.Models;
using MobileServicePro.Services;

namespace MobileServicePro;

public partial class MainWindow : Window
{
    private readonly AndroidPlatformTools _platformTools = new();
    private readonly UsbHardwareScanner _usbHardwareScanner = new();
    private readonly ObservableCollection<AndroidDevice> _devices = [];
    private readonly DispatcherTimer _scanTimer;
    private bool _isScanning;

    private AndroidDevice? SelectedDevice => DeviceComboBox.SelectedItem as AndroidDevice;

    public MainWindow()
    {
        InitializeComponent();

        DeviceComboBox.ItemsSource = _devices;
        DeviceComboBox.DisplayMemberPath = nameof(AndroidDevice.DisplayName);
        ToolStatusText.Text = _platformTools.ToolStatus;

        _scanTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _scanTimer.Tick += async (_, _) => await RefreshDevicesAsync(showLog: false);

        Loaded += async (_, _) =>
        {
            AppendLog("Mobile Service Pro Universal Workstation started.");
            AppendLog("Preparing official Android Platform-Tools...");
            if (!_platformTools.ToolsReady)
            {
                await PlatformToolsInstaller.EnsureInstalledAsync(AppendLog);
                _platformTools.RefreshToolPaths();
            }

            ToolStatusText.Text = _platformTools.ToolStatus;
            RefreshEngineCatalog();
            AppendLog("Universal USB / ADB / Fastboot discovery initialized.");
            await RefreshDevicesAsync(showLog: true);
            _scanTimer.Start();
        };

        Closed += (_, _) => _scanTimer.Stop();
    }

    private void RefreshEngineCatalog()
    {
        EngineListBox.Items.Clear();
        foreach (var engine in ServiceEngineCatalog.GetEngines(
                     _platformTools.AdbReady, _platformTools.FastbootReady))
        {
            EngineListBox.Items.Add($"{engine.Name}  |  {engine.Status} — {engine.Description}");
        }
    }

    private async Task RefreshDevicesAsync(bool showLog)
    {
        if (!IsLoaded || _isScanning)
            return;

        _isScanning = true;
        RefreshButton.IsEnabled = false;
        ConnectionStatusText.Text = "●  SCANNING USB";

        try
        {
            var previousSerial = SelectedDevice?.Serial;
            var found = await _platformTools.GetConnectedDevicesAsync();
            var usbInterfaces = await _usbHardwareScanner.ScanAsync();

            _devices.Clear();
            foreach (var device in found)
                _devices.Add(device);

            if (!string.IsNullOrWhiteSpace(previousSerial))
                DeviceComboBox.SelectedItem = _devices.FirstOrDefault(d => d.Serial == previousSerial);
            if (DeviceComboBox.SelectedItem is null && _devices.Count > 0)
                DeviceComboBox.SelectedIndex = 0;

            UsbDeviceListBox.Items.Clear();
            foreach (var usbDevice in usbInterfaces)
                UsbDeviceListBox.Items.Add(usbDevice.DisplayName);

            if (usbInterfaces.Count == 0)
                UsbDeviceListBox.Items.Add("No known vendor-specific USB service interface detected.");

            var hasQualcommEdl = usbInterfaces.Any(d =>
                d.Protocol.StartsWith("Qualcomm EDL", StringComparison.OrdinalIgnoreCase));
            var hasMtk = usbInterfaces.Any(d =>
                d.Protocol.StartsWith("MediaTek", StringComparison.OrdinalIgnoreCase));
            var hasSamsung = usbInterfaces.Any(d =>
                d.Protocol.StartsWith("Samsung", StringComparison.OrdinalIgnoreCase));
            var hasUnisoc = usbInterfaces.Any(d =>
                d.Protocol.StartsWith("Unisoc", StringComparison.OrdinalIgnoreCase));

            DeviceCountText.Text = $"{_devices.Count} ADB/Fastboot device(s)";
            ConnectionStatusText.Text = _devices.Count > 0
                ? "●  ANDROID DEVICE DETECTED"
                : usbInterfaces.Count > 0 ? "●  USB INTERFACE DETECTED" : "●  WAITING FOR USB";

            ToolStatusText.Text = _platformTools.ToolStatus;
            EdlStatusText.Text = hasQualcommEdl
                ? "Qualcomm EDL: 9008 interface detected — model not verified"
                : "Qualcomm EDL: Not detected";

            if (SelectedDevice is { } selected)
            {
                UpdateDeviceDetails(selected);
            }
            else if (_devices.Count == 0)
            {
                var hints = new List<string>();
                if (hasQualcommEdl) hints.Add("Qualcomm 9008 EDL candidate");
                if (hasMtk) hints.Add("MediaTek USB candidate");
                if (hasSamsung) hints.Add("Samsung USB interface");
                if (hasUnisoc) hints.Add("Unisoc / Spreadtrum USB candidate");

                DeviceDetailsText.Text = hints.Count > 0
                    ? "Detected USB service interface(s):\n• " + string.Join("\n• ", hints) +
                      "\n\nThese are protocol hints only. They do not confirm the exact phone model or firmware compatibility."
                    : "No Android ADB / Fastboot device detected. Check the USB cable, drivers and phone USB mode. Other service modes may appear in the USB interface list.";
            }

            RefreshEngineCatalog();

            if (showLog)
            {
                AppendLog(_devices.Count == 0
                    ? "No ADB or Fastboot device detected."
                    : $"Detected {_devices.Count} ADB/Fastboot device(s).");

                foreach (var usbDevice in usbInterfaces)
                    AppendLog($"{usbDevice.Protocol}: {usbDevice.Name} — {usbDevice.StatusNote}");
            }
        }
        catch (Exception ex)
        {
            ConnectionStatusText.Text = "●  SCAN ERROR";
            AppendLog($"Device scan error: {ex.Message}");
        }
        finally
        {
            RefreshButton.IsEnabled = true;
            _isScanning = false;
        }
    }

    private void UpdateDeviceDetails(AndroidDevice device)
    {
        var profile = OnePlusNordN10Profile.Describe(device);
        DeviceDetailsText.Text = profile is null
            ? $"{device.Details}\n\n{DeviceProfileCatalog.Describe(device)}"
            : $"{device.Details}\n\n{profile}";
    }

    private void DeviceComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SelectedDevice is { } device)
            UpdateDeviceDetails(device);
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) =>
        await RefreshDevicesAsync(showLog: true);

    private async void RebootSystemButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedDevice is not { } device)
        {
            AppendLog("Select a detected ADB or Fastboot device first.");
            return;
        }

        var result = device.Mode == "Fastboot"
            ? await _platformTools.RunFastbootAsync(device.Serial, "reboot")
            : await _platformTools.RunAdbAsync(device.Serial, "reboot");

        ReportCommand("Reboot system", result);
    }

    private async void BootloaderButton_Click(object sender, RoutedEventArgs e)
    {
        if (!RequireAdbDevice(out var device))
            return;

        var result = await _platformTools.RunAdbAsync(device!.Serial, "reboot", "bootloader");
        ReportCommand("ADB reboot bootloader", result);
    }

    private async void RecoveryButton_Click(object sender, RoutedEventArgs e)
    {
        if (!RequireAdbDevice(out var device))
            return;

        var result = await _platformTools.RunAdbAsync(device!.Serial, "reboot", "recovery");
        ReportCommand("ADB reboot recovery", result);
    }

    private async void FastbootRebootButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedDevice is not { Mode: "Fastboot" } device)
        {
            AppendLog("Select a device detected in Fastboot mode first.");
            return;
        }

        var result = await _platformTools.RunFastbootAsync(device.Serial, "reboot");
        ReportCommand("Fastboot reboot", result);
    }

    private bool RequireAdbDevice(out AndroidDevice? device)
    {
        device = SelectedDevice;
        if (device is null)
        {
            AppendLog("Select a device first.");
            return false;
        }

        if (device.Mode != "ADB" || device.State != "device")
        {
            AppendLog("This action requires an authorized device in ADB mode. Check the phone screen for the USB debugging authorization prompt.");
            return false;
        }

        return true;
    }

    private void ReportCommand(string name, ProcessResult result)
    {
        AppendLog($"{name}: {(result.Success ? "completed" : "failed")}");
        if (!string.IsNullOrWhiteSpace(result.CombinedOutput))
            AppendLog(result.CombinedOutput.Replace("\r", string.Empty).Trim());
        if (result.TimedOut)
            AppendLog("The command exceeded its time limit.");
    }

    private void ClearLogButton_Click(object sender, RoutedEventArgs e) => LogListBox.Items.Clear();

    private void AppendLog(string message)
    {
        LogListBox.Items.Add($"[{DateTime.Now:HH:mm:ss}] {message}");
        if (LogListBox.Items.Count > 500)
            LogListBox.Items.RemoveAt(0);
        LogListBox.ScrollIntoView(LogListBox.Items[^1]);
    }
}
