using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using MobileServicePro.Models;
using MobileServicePro.Services;

namespace MobileServicePro;

public partial class MainWindow : Window
{
    private readonly AndroidPlatformTools _platformTools = new();
    private readonly UsbHardwareScanner _usbHardwareScanner = new();
    private readonly ObservableCollection<AndroidDevice> _devices = [];
    private readonly ObservableCollection<string> _logEntries = [];
    private readonly DispatcherTimer _scanTimer;
    private readonly object? _overviewContent;
    private bool _isScanning;
    private string? _selectedFirmwarePath;
    private TextBlock? _deviceManagerDetailsText;

    private AndroidDevice? SelectedDevice => DeviceComboBox.SelectedItem as AndroidDevice;

    public MainWindow()
    {
        InitializeComponent();

        _overviewContent = PageHost.Content;
        DeviceComboBox.ItemsSource = _devices;
        DeviceComboBox.DisplayMemberPath = nameof(AndroidDevice.DisplayName);
        LogListBox.ItemsSource = _logEntries;
        ToolStatusText.Text = _platformTools.ToolStatus;
        SetActiveNavigation(OverviewNavButton);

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

    // Sidebar navigation
    private void OverviewNavButton_Click(object sender, RoutedEventArgs e) =>
        NavigateToPage("Overview");

    private void DeviceManagerNavButton_Click(object sender, RoutedEventArgs e) =>
        NavigateToPage("Device Manager");

    private void FirmwareCenterNavButton_Click(object sender, RoutedEventArgs e) =>
        NavigateToPage("Firmware Center");

    private void RecoveryToolsNavButton_Click(object sender, RoutedEventArgs e) =>
        NavigateToPage("Recovery Tools");

    private void AdbFastbootNavButton_Click(object sender, RoutedEventArgs e) =>
        NavigateToPage("ADB / Fastboot");

    private void ServiceLogsNavButton_Click(object sender, RoutedEventArgs e) =>
        NavigateToPage("Service Logs");

    private void NavigateToPage(string page)
    {
        PageTitleText.Text = page switch
        {
            "Overview" => "Universal Android Service Dashboard",
            "Device Manager" => "Device Manager",
            "Firmware Center" => "Firmware Center",
            "Recovery Tools" => "Recovery Tools",
            "ADB / Fastboot" => "ADB / Fastboot Workbench",
            "Service Logs" => "Service Logs",
            _ => "Mobile Service Pro"
        };

        PageSubtitleText.Text = page switch
        {
            "Overview" => "Multi-brand USB detection, diagnostics and protocol-specific servicing.",
            "Device Manager" => "Connected device inventory, automatic model recognition and advanced Android properties.",
            "Firmware Center" => "Inspect firmware files and calculate a local SHA-256 fingerprint before compatibility review.",
            "Recovery Tools" => "Guided, mode-aware reboot and recovery actions for detected Android devices.",
            "ADB / Fastboot" => "Run safe, read-only protocol checks against the selected device.",
            "Service Logs" => "Review and clear the local operation history.",
            _ => "Universal Android device servicing workstation."
        };

        PageHost.Content = page switch
        {
            "Overview" => _overviewContent,
            "Device Manager" => CreateDeviceManagerPage(),
            "Firmware Center" => CreateFirmwareCenterPage(),
            "Recovery Tools" => CreateRecoveryToolsPage(),
            "ADB / Fastboot" => CreateAdbFastbootPage(),
            "Service Logs" => CreateServiceLogsPage(),
            _ => _overviewContent
        };

        SetActiveNavigation(page switch
        {
            "Device Manager" => DeviceManagerNavButton,
            "Firmware Center" => FirmwareCenterNavButton,
            "Recovery Tools" => RecoveryToolsNavButton,
            "ADB / Fastboot" => AdbFastbootNavButton,
            "Service Logs" => ServiceLogsNavButton,
            _ => OverviewNavButton
        });
    }

    private void SetActiveNavigation(Button active)
    {
        var buttons = new[]
        {
            OverviewNavButton, DeviceManagerNavButton, FirmwareCenterNavButton,
            RecoveryToolsNavButton, AdbFastbootNavButton, ServiceLogsNavButton
        };

        foreach (var button in buttons)
        {
            button.Background = Brushes.Transparent;
            button.Foreground = Brush("#B8C6D9");
        }

        active.Background = Brush("#1B3153");
        active.Foreground = Brushes.White;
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

                if (_deviceManagerDetailsText is not null)
                    _deviceManagerDetailsText.Text = "No ADB / Fastboot device selected. Connect a phone and enable USB debugging, or boot into Fastboot mode.";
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
        var details = profile is null
            ? $"{device.Details}\n\n{DeviceProfileCatalog.Describe(device)}"
            : $"{device.Details}\n\n{DeviceProfileCatalog.Describe(device)}\n\n{profile}";

        DeviceDetailsText.Text = details;
        if (_deviceManagerDetailsText is not null)
            _deviceManagerDetailsText.Text = details;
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

    private void ClearLogButton_Click(object sender, RoutedEventArgs e) =>
        _logEntries.Clear();

    private void AppendLog(string message)
    {
        _logEntries.Add($"[{DateTime.Now:HH:mm:ss}] {message}");
        while (_logEntries.Count > 500)
            _logEntries.RemoveAt(0);

        if (LogListBox.Items.Count > 0)
            LogListBox.ScrollIntoView(LogListBox.Items[^1]);
    }

    // Device Manager page
    private UIElement CreateDeviceManagerPage()
    {
        var page = CreatePageStack();
        var refresh = CreateButton("Scan / Refresh Devices", true);
        refresh.Click += async (_, _) => await RefreshDevicesAsync(showLog: true);

        var deviceGrid = new DataGrid
        {
            AutoGenerateColumns = false,
            IsReadOnly = true,
            CanUserAddRows = false,
            SelectionMode = DataGridSelectionMode.Single,
            SelectionUnit = DataGridSelectionUnit.FullRow,
            ItemsSource = _devices,
            MinHeight = 210,
            MaxHeight = 310,
            Background = Brush("#0A1321"),
            Foreground = Brush("#D8E3F2"),
            BorderBrush = Brush("#24344B"),
            RowBackground = Brush("#111D30"),
            AlternatingRowBackground = Brush("#15243A"),
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal
        };

        AddColumn(deviceGrid, "Mode", nameof(AndroidDevice.Mode), 80);
        AddColumn(deviceGrid, "Brand", nameof(AndroidDevice.Manufacturer), 110);
        AddColumn(deviceGrid, "Model", nameof(AndroidDevice.Model), 150);
        AddColumn(deviceGrid, "Product", nameof(AndroidDevice.Product), 120);
        AddColumn(deviceGrid, "Android", nameof(AndroidDevice.AndroidVersion), 75);
        AddColumn(deviceGrid, "Security Patch", nameof(AndroidDevice.SecurityPatch), 115);
        AddColumn(deviceGrid, "State", nameof(AndroidDevice.State), 90);
        AddColumn(deviceGrid, "Serial", nameof(AndroidDevice.Serial), 160);

        _deviceManagerDetailsText = CreateText(
            SelectedDevice is null ? "No ADB / Fastboot device selected." : GetDeviceInformation(SelectedDevice),
            12, "#C5D3E5");
        _deviceManagerDetailsText.TextWrapping = TextWrapping.Wrap;
        _deviceManagerDetailsText.LineHeight = 21;

        deviceGrid.SelectionChanged += (_, _) =>
        {
            if (deviceGrid.SelectedItem is AndroidDevice selected)
            {
                DeviceComboBox.SelectedItem = selected;
                _deviceManagerDetailsText.Text = GetDeviceInformation(selected);
            }
        };

        page.Children.Add(CreateCard("CONNECTED DEVICES", "Device inventory",
            "Select a detected device to inspect its reported model, Android build and hardware properties.",
            refresh, deviceGrid));
        page.Children.Add(CreateCard("ADVANCED DEVICE INFORMATION", "Automatic model recognition",
            "The information below is read from Android device properties. Exact firmware compatibility still requires model and region verification.",
            _deviceManagerDetailsText));

        return CreateScrollPage(page);
    }

    private string GetDeviceInformation(AndroidDevice device)
    {
        var profile = OnePlusNordN10Profile.Describe(device);
        return profile is null
            ? $"{device.Details}\n\n{DeviceProfileCatalog.Describe(device)}"
            : $"{device.Details}\n\n{DeviceProfileCatalog.Describe(device)}\n\n{profile}";
    }

    private static void AddColumn(DataGrid grid, string header, string path, double width)
    {
        grid.Columns.Add(new DataGridTextColumn
        {
            Header = header,
            Binding = new Binding(path),
            Width = new DataGridLength(width)
        });
    }

    // Firmware Center page — inspection only; no flash/write function is exposed.
    private UIElement CreateFirmwareCenterPage()
    {
        var page = CreatePageStack();
        var fileInfoText = CreateText(
            "No firmware package selected. Select a file to calculate its SHA-256 fingerprint.",
            12, "#C5D3E5");
        fileInfoText.TextWrapping = TextWrapping.Wrap;
        fileInfoText.LineHeight = 22;

        var choose = CreateButton("Select Firmware Package", true);
        choose.Click += async (_, _) =>
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select a firmware package",
                Filter = "Firmware packages|*.zip;*.ozip;*.ofp;*.tar;*.tgz;*.img;*.bin;*.pac;*.ops;*.md5;*.tar.md5|All files|*.*",
                CheckFileExists = true,
                Multiselect = false
            };

            if (dialog.ShowDialog(this) != true)
                return;

            _selectedFirmwarePath = dialog.FileName;
            fileInfoText.Text = "Calculating SHA-256...";

            try
            {
                var info = new FileInfo(_selectedFirmwarePath);
                await using var stream = new FileStream(_selectedFirmwarePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream));
                fileInfoText.Text =
                    $"File: {info.Name}\n" +
                    $"Format: {info.Extension}\n" +
                    $"Size: {FormatBytes(info.Length)}\n" +
                    $"SHA-256: {hash}\n\n" +
                    "Integrity fingerprint calculated locally. This does not verify OEM signature, model, region, partition layout or flash compatibility.";
                AppendLog($"Firmware file inspected: {info.Name} ({FormatBytes(info.Length)}). SHA-256 calculated.");
            }
            catch (Exception ex)
            {
                fileInfoText.Text = $"Unable to inspect the selected file: {ex.Message}";
                AppendLog($"Firmware inspection failed: {ex.Message}");
            }
        };

        var selectedDeviceText = CreateText(
            SelectedDevice is null ? "Connected device: none selected" :
            $"Connected device: {SelectedDevice.Manufacturer ?? SelectedDevice.Brand ?? "Android"} {SelectedDevice.Model ?? SelectedDevice.Product ?? "device"}",
            12, "#C5D3E5");

        page.Children.Add(CreateCard("PACKAGE INSPECTOR", "Firmware package inspection",
            "Choose a local firmware file. Mobile Service Pro will calculate its file size and SHA-256 fingerprint.",
            choose, fileInfoText));
        page.Children.Add(CreateCard("COMPATIBILITY GATE", "Device-specific validation required",
            "Before a future firmware write operation is enabled, the app must verify the exact model, region/carrier variant, package provenance, signature where applicable, partition map and authorized loader.",
            selectedDeviceText,
            CreateText("Firmware flashing is not available in this build. A SHA-256 value identifies the selected file; it does not establish that the package is safe or compatible.", 11, "#E3C28B")));

        return CreateScrollPage(page);
    }

    // Recovery Tools page
    private UIElement CreateRecoveryToolsPage()
    {
        var page = CreatePageStack();
        var selected = CreateText(
            SelectedDevice is null ? "No ADB / Fastboot device selected." : SelectedDevice.DisplayName,
            13, "#C5D3E5");
        selected.TextWrapping = TextWrapping.Wrap;

        var reboot = CreateButton("Reboot System", true);
        reboot.Click += RebootSystemButton_Click;
        var bootloader = CreateButton("Reboot to Bootloader", false);
        bootloader.Click += BootloaderButton_Click;
        var recovery = CreateButton("Reboot to Recovery", false);
        recovery.Click += RecoveryButton_Click;
        var fastbootReboot = CreateButton("Fastboot Reboot", false);
        fastbootReboot.Click += FastbootRebootButton_Click;
        var scan = CreateButton("Scan Devices", false);
        scan.Click += async (_, _) => await RefreshDevicesAsync(showLog: true);

        page.Children.Add(CreateCard("CURRENT CONNECTION", "Selected Android device",
            "These actions require a detected device and the appropriate ADB or Fastboot mode.",
            selected, scan));
        page.Children.Add(CreateCard("SUPPORTED REBOOT ACTIONS", "Guided recovery controls",
            "Reboot commands do not flash firmware or erase user data by themselves. A device may still be unavailable while in an unsupported mode.",
            reboot, bootloader, recovery, fastbootReboot));
        page.Children.Add(CreateCard("RECOVERY SAFETY", "Before continuing",
            "If the phone is not detected, install the correct OEM USB driver, check the cable and confirm its current mode. Do not select firmware from another model or regional variant.",
            CreateText("No EDL, BROM, Download Mode or firmware-writing operation is enabled here.", 11, "#E3C28B")));

        return CreateScrollPage(page);
    }

    // ADB / Fastboot workbench
    private UIElement CreateAdbFastbootPage()
    {
        var page = CreatePageStack();
        var selectedText = CreateText(
            SelectedDevice is null ? "No ADB / Fastboot device selected." : SelectedDevice.DisplayName,
            13, "#C5D3E5");
        selectedText.TextWrapping = TextWrapping.Wrap;

        var output = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            MinHeight = 240,
            MaxHeight = 360,
            Background = Brush("#0A1321"),
            Foreground = Brush("#B9C9DD"),
            BorderBrush = Brush("#24344B"),
            FontFamily = new FontFamily("Consolas"),
            FontSize = 11,
            Padding = new Thickness(12),
            Text = "Read-only protocol test output will appear here."
        };

        var refresh = CreateButton("Refresh Device Information", true);
        refresh.Click += async (_, _) =>
        {
            await RefreshDevicesAsync(showLog: true);
            selectedText.Text = SelectedDevice?.DisplayName ?? "No ADB / Fastboot device selected.";
            output.Text = SelectedDevice is null
                ? "No ADB / Fastboot device detected."
                : GetDeviceInformation(SelectedDevice);
        };

        var diagnostics = CreateButton("Run Read-only Protocol Check", false);
        diagnostics.Click += async (_, _) =>
        {
            var device = SelectedDevice;
            if (device is null)
            {
                output.Text = "Select a detected device first.";
                AppendLog("Protocol check skipped: no selected device.");
                return;
            }

            output.Text = "Running read-only protocol checks...";
            var lines = new List<string> { $"Device: {device.DisplayName}", $"Mode: {device.Mode}", string.Empty };

            if (device.Mode == "ADB" && device.State == "device")
            {
                var properties = new[]
                {
                    "ro.product.manufacturer", "ro.product.brand", "ro.product.model",
                    "ro.product.device", "ro.board.platform", "ro.hardware",
                    "ro.build.version.release", "ro.build.version.sdk",
                    "ro.build.version.security_patch", "ro.build.fingerprint"
                };

                foreach (var property in properties)
                {
                    var result = await _platformTools.RunAdbAsync(device.Serial, "shell", "getprop", property);
                    lines.Add($"{property}: {(result.Success ? result.StandardOutput.Trim() : result.CombinedOutput.Trim())}");
                }
            }
            else if (device.Mode == "Fastboot")
            {
                foreach (var variable in new[] { "product", "current-slot", "is-userspace" })
                {
                    var result = await _platformTools.RunFastbootAsync(device.Serial, "getvar", variable);
                    lines.Add($"{variable}: {result.CombinedOutput.Trim()}");
                }
            }
            else
            {
                lines.Add("ADB debugging is not authorized or the selected device is not in a supported mode.");
            }

            output.Text = string.Join(Environment.NewLine, lines);
            AppendLog($"Read-only {device.Mode} protocol check completed for {device.Serial}.");
        };

        page.Children.Add(CreateCard("DEVICE CONNECTION", "ADB / Fastboot device",
            "Choose a connected device from Device Manager or the Overview page, then refresh its reported properties.",
            selectedText, refresh));
        page.Children.Add(CreateCard("READ-ONLY DIAGNOSTICS", "Protocol information",
            "Only fixed, read-only property queries are issued. This page does not provide an unrestricted command terminal.",
            diagnostics, output));

        return CreateScrollPage(page);
    }

    // Service Logs page
    private UIElement CreateServiceLogsPage()
    {
        var page = CreatePageStack();
        var logs = new ListBox
        {
            ItemsSource = _logEntries,
            Background = Brush("#0A1321"),
            Foreground = Brush("#B9C9DD"),
            BorderBrush = Brush("#24344B"),
            FontFamily = new FontFamily("Consolas"),
            FontSize = 11,
            MinHeight = 360,
            MaxHeight = 520,
            Padding = new Thickness(8)
        };
        ScrollViewer.SetVerticalScrollBarVisibility(logs, ScrollBarVisibility.Auto);

        var clear = CreateButton("Clear Service Logs", false);
        clear.Click += (_, _) => _logEntries.Clear();

        page.Children.Add(CreateCard("LOCAL OPERATION HISTORY", "Service logs",
            "Logs are stored in memory for this application session. They are not uploaded.",
            clear, logs));

        return CreateScrollPage(page);
    }

    // Reusable dark UI components for secondary pages.
    private static StackPanel CreatePageStack() =>
        new() { Margin = new Thickness(0, 0, 8, 12) };

    private static ScrollViewer CreateScrollPage(UIElement content)
    {
        var viewer = new ScrollViewer { Content = content };
        ScrollViewer.SetVerticalScrollBarVisibility(viewer, ScrollBarVisibility.Auto);
        ScrollViewer.SetHorizontalScrollBarVisibility(viewer, ScrollBarVisibility.Disabled);
        return viewer;
    }

    private static Border CreateCard(string kicker, string title, string description, params UIElement[] children)
    {
        var stack = new StackPanel();
        stack.Children.Add(CreateText(kicker, 10, "#77A8FF", true));
        stack.Children.Add(CreateText(title, 19, "#E8EEF8", true, new Thickness(0, 8, 0, 5)));
        var desc = CreateText(description, 12, "#91A3BB");
        desc.TextWrapping = TextWrapping.Wrap;
        desc.Margin = new Thickness(0, 0, 0, 14);
        stack.Children.Add(desc);

        foreach (var child in children)
        {
            if (child is FrameworkElement element)
                element.Margin = new Thickness(0, 4, 0, 8);
            stack.Children.Add(child);
        }

        return new Border
        {
            Background = Brush("#111D30"),
            BorderBrush = Brush("#24344B"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(22),
            Margin = new Thickness(0, 0, 0, 16),
            Child = stack
        };
    }

    private static TextBlock CreateText(
        string text, double size, string color, bool bold = false, Thickness? margin = null) =>
        new()
        {
            Text = text,
            FontSize = size,
            Foreground = Brush(color),
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            TextWrapping = TextWrapping.Wrap,
            Margin = margin ?? new Thickness(0)
        };

    private static Button CreateButton(string text, bool primary)
    {
        return new Button
        {
            Content = text,
            Background = Brush(primary ? "#2459B8" : "#1B2B43"),
            Foreground = primary ? Brushes.White : Brush("#D8E3F2"),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(16, 11, 16, 11),
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 8, 8),
            Cursor = System.Windows.Input.Cursors.Hand
        };
    }

    private static SolidColorBrush Brush(string hex) =>
        new((Color)ColorConverter.ConvertFromString(hex));

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double size = bytes;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }
        return $"{size:0.##} {units[unit]}";
    }
}
