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
    private readonly QualcommEdlDetector _edlDetector = new();
    private readonly ObservableCollection<AndroidDevice> _devices = [];
    private readonly DispatcherTimer _scanTimer;

    private AndroidDevice? SelectedDevice => DeviceComboBox.SelectedItem as AndroidDevice;

    public MainWindow()
    {
        InitializeComponent();

        DeviceComboBox.ItemsSource = _devices;
        DeviceComboBox.DisplayMemberPath = nameof(AndroidDevice.DisplayName);
        ToolStatusText.Text = _platformTools.ToolStatus;

        _scanTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _scanTimer.Tick += async (_, _) => await RefreshDevicesAsync(showLog: false);

        Loaded += async (_, _) =>
        {
            AppendLog("Mobile Service Pro started.");
            AppendLog("Preparing Android Platform-Tools...");
            if (!_platformTools.ToolsReady)
            {
                await PlatformToolsInstaller.EnsureInstalledAsync(AppendLog);
                _platformTools.RefreshToolPaths();
            }
            ToolStatusText.Text = _platformTools.ToolStatus;
            AppendLog("ADB / Fastboot integration initialized.");
            await RefreshDevicesAsync(showLog: true);
            _scanTimer.Start();
        };

        Closed += (_, _) => _scanTimer.Stop();
    }

    private async Task RefreshDevicesAsync(bool showLog)
    {
        if (!IsLoaded)
            return;

        RefreshButton.IsEnabled = false;
        ConnectionStatusText.Text = "●  SCANNING USB";
        try
        {
            var previousSerial = SelectedDevice?.Serial;
            var found = await _platformTools.GetConnectedDevicesAsync();
            var edlScan = await _edlDetector.ScanAsync();

            _devices.Clear();
            foreach (var device in found)
                _devices.Add(device);

            if (!string.IsNullOrWhiteSpace(previousSerial))
                DeviceComboBox.SelectedItem = _devices.FirstOrDefault(d => d.Serial == previousSerial);
            if (DeviceComboBox.SelectedItem is null && _devices.Count > 0)
                DeviceComboBox.SelectedIndex = 0;

            DeviceCountText.Text = $"{_devices.Count} ADB/Fastboot device(s)";
            ConnectionStatusText.Text = _devices.Count > 0
                ? "●  DEVICE DETECTED"
                : edlScan.HasDevices ? "●  QUALCOMM EDL DETECTED" : "●  WAITING FOR USB";
            ToolStatusText.Text = _platformTools.ToolStatus;
            EdlStatusText.Text = edlScan.Error is not null
                ? "Qualcomm EDL: Detection unavailable"
                : edlScan.HasDevices
                    ? $"Qualcomm EDL: {edlScan.DeviceNames.Count} device(s) detected — model not verified"
                    : "Qualcomm EDL: Not detected";

            if (_devices.Count == 0)
            {
                DeviceDetailsText.Text = edlScan.HasDevices
                    ? "Qualcomm 9008 device detected:\n" +
                      string.Join("\n", edlScan.DeviceNames) +
                      "\n\nThis is a generic Qualcomm EDL connection. It does not independently identify the handset as a OnePlus Nord N10 5G. No firmware operation is enabled."
                    : "No Android ADB / Fastboot device detected. Check the USB cable, USB mode, drivers, and whether USB debugging or Fastboot mode is enabled.";
            }

            if (showLog)
            {
                AppendLog(_devices.Count == 0
                    ? "No ADB or Fastboot device detected."
                    : $"Detected {_devices.Count} ADB/Fastboot device(s).");

                if (edlScan.HasDevices)
                    AppendLog($"Qualcomm 9008 EDL detected ({edlScan.DeviceNames.Count}). Phone model is not verified by this USB identifier.");
                else if (edlScan.Error is not null)
                    AppendLog($"Qualcomm EDL scan unavailable: {edlScan.Error}");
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
        }
    }

    private void DeviceComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SelectedDevice is { } device)
        {
            var profile = OnePlusNordN10Profile.Describe(device);
            DeviceDetailsText.Text = profile is null
                ? device.Details
                : $"{device.Details}\n\n{profile}";
        }
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) =>
        await RefreshDevicesAsync(showLog: true);

    private async void RebootSystemButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedDevice is not { } device)
        {
            AppendLog("Select a device first.");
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
