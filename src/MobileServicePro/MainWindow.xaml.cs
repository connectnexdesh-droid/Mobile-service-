using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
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
    private readonly UsbDeviceChangeMonitor _usbChangeMonitor = new();
    private readonly WindowsPortableDeviceService _portableDeviceService = new();
    private readonly FirmwarePackageInspector _firmwarePackageInspector = new();
    private IReadOnlyList<UsbHardwareDevice> _lastUsbInterfaces = [];
    private FirmwarePackageAnalysis? _lastFirmwareAnalysis;
    private readonly ObservableCollection<AndroidDevice> _devices = [];
    private readonly ObservableCollection<string> _logEntries = [];
    private readonly DispatcherTimer _scanTimer;
    private readonly object? _overviewContent;
    private bool _isScanning;
    private string? _selectedFirmwarePath;
    private TextBlock? _deviceManagerDetailsText;
    private Button? _connectMtpButton;
    private Button? _disconnectMtpButton;
    private string? _lastAutoConnectAttemptId;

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
        _usbChangeMonitor.DeviceChanged += (_, _) =>
        {
            Dispatcher.BeginInvoke(new Action(async () => await RefreshDevicesAsync(showLog: false)));
        };

        Loaded += async (_, _) =>
        {
            AppendLog("Mobile Service Pro Universal Workstation started.");
            _platformTools.RefreshToolPaths();
            ToolStatusText.Text = _platformTools.ToolStatus;
            RefreshEngineCatalog();
            var eventMonitorReady = _usbChangeMonitor.Start();
            AppendLog(eventMonitorReady
                ? "Native Windows USB arrival/removal notifications are active."
                : "USB event notifications are unavailable; automatic USB polling remains active.");
            AppendLog("ADB is not installed, launched or used. USB Debugging and RSA authorization are not required for hardware detection.");
            await RefreshDevicesAsync(showLog: true);
            _scanTimer.Start();
        };

        Closed += async (_, _) =>
        {
            _scanTimer.Stop();
            _usbChangeMonitor.Dispose();
            await _portableDeviceService.DisconnectAsync();
            _portableDeviceService.Dispose();
        };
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
        NavigateToPage("USB Protocols");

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
            "USB Protocols" => "USB Protocol Diagnostics",
            "Service Logs" => "Service Logs",
            _ => "Mobile Service Pro"
        };

        PageSubtitleText.Text = page switch
        {
            "Overview" => "Multi-brand USB detection, diagnostics and protocol-specific servicing.",
            "Device Manager" => "Connected device inventory, automatic model recognition and advanced Android properties.",
            "Firmware Center" => "Inspect firmware files and calculate a local SHA-256 fingerprint before compatibility review.",
            "Recovery Tools" => "Guided, mode-aware reboot and recovery actions for detected Android devices.",
            "USB Protocols" => "Inspect native USB descriptors and optional Fastboot information.",
            "Service Logs" => "Review and clear the local operation history.",
            _ => "Universal Android device servicing workstation."
        };

        PageHost.Content = page switch
        {
            "Overview" => _overviewContent,
            "Device Manager" => CreateDeviceManagerPage(),
            "Firmware Center" => CreateFirmwareCenterPage(),
            "Recovery Tools" => CreateRecoveryToolsPage(),
            "USB Protocols" => CreateUsbProtocolsPage(),
            "Service Logs" => CreateServiceLogsPage(),
            _ => _overviewContent
        };

        SetActiveNavigation(page switch
        {
            "Device Manager" => DeviceManagerNavButton,
            "Firmware Center" => FirmwareCenterNavButton,
            "Recovery Tools" => RecoveryToolsNavButton,
            "USB Protocols" => AdbFastbootNavButton,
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
        foreach (var engine in ServiceEngineCatalog.GetEngines(_platformTools.FastbootReady))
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
            var hardwareInterfaces = await _usbHardwareScanner.ScanAsync();
            var portableDevices = await _portableDeviceService.EnumerateAsync();
            var usbInterfaces = hardwareInterfaces
                .Concat(portableDevices.Select(CreatePortableDeviceUsbDevice))
                .GroupBy(d => d.PnpDeviceId, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.Last())
                .ToArray();
            _lastUsbInterfaces = usbInterfaces;

            if (_portableDeviceService.IsConnected &&
                !portableDevices.Any(d => string.Equals(
                    d.PnpDeviceId, _portableDeviceService.ConnectedDeviceId,
                    StringComparison.OrdinalIgnoreCase)))
            {
                await _portableDeviceService.DisconnectAsync();
                AppendLog("MTP session closed because its portable device is no longer enumerated.");
            }

            if (portableDevices.Count == 0)
                _lastAutoConnectAttemptId = null;

            if (portableDevices.Count == 1 && !_portableDeviceService.IsConnected)
            {
                var candidate = portableDevices[0];
                if (!string.Equals(_lastAutoConnectAttemptId, candidate.PnpDeviceId, StringComparison.OrdinalIgnoreCase))
                {
                    _lastAutoConnectAttemptId = candidate.PnpDeviceId;
                    var autoConnect = await _portableDeviceService.ConnectReadOnlyAsync(candidate.PnpDeviceId);
                    AppendLog(autoConnect.Success
                        ? $"Automatic MTP connection: {autoConnect.Message}"
                        : $"MTP device detected, but automatic connection was not completed: {autoConnect.Message}");
                }
            }

            var fastbootDevices = await _platformTools.GetFastbootDevicesAsync();

            _devices.Clear();
            foreach (var usbDevice in usbInterfaces)
            {
                if (usbDevice.Protocol.Contains("Fastboot", StringComparison.OrdinalIgnoreCase)
                    && fastbootDevices.Count > 0)
                    continue;
                _devices.Add(CreateUsbDevice(usbDevice));
            }
            foreach (var fastbootDevice in fastbootDevices)
                _devices.Add(fastbootDevice);

            if (!string.IsNullOrWhiteSpace(previousSerial))
                DeviceComboBox.SelectedItem = _devices.FirstOrDefault(d => d.Serial == previousSerial);
            if (DeviceComboBox.SelectedItem is null && _devices.Count > 0)
                DeviceComboBox.SelectedIndex = 0;

            UsbDeviceListBox.Items.Clear();
            foreach (var usbDevice in usbInterfaces)
                UsbDeviceListBox.Items.Add(usbDevice.DisplayName);
            if (usbInterfaces.Length == 0)
                UsbDeviceListBox.Items.Add("No recognized phone/service USB interface. Use a USB data cable, not a charge-only cable.");

            var hasQualcommEdl = usbInterfaces.Any(d => d.Protocol.StartsWith("Qualcomm EDL", StringComparison.OrdinalIgnoreCase));
            var hasMtk = usbInterfaces.Any(d => d.Protocol.StartsWith("MediaTek", StringComparison.OrdinalIgnoreCase));
            var hasSamsung = usbInterfaces.Any(d => d.Protocol.StartsWith("Samsung", StringComparison.OrdinalIgnoreCase));
            var hasUnisoc = usbInterfaces.Any(d => d.Protocol.StartsWith("Unisoc", StringComparison.OrdinalIgnoreCase));
            var hasMtp = portableDevices.Count > 0;

            DeviceCountText.Text = $"{_devices.Count} USB connection(s)";
            ConnectionStatusText.Text = _portableDeviceService.IsConnected
                ? "●  MTP SESSION CONNECTED"
                : _devices.Count > 0 ? "●  USB DEVICE CONNECTED" : "●  WAITING FOR USB";
            ToolStatusText.Text = _platformTools.ToolStatus;
            EdlStatusText.Text = hasQualcommEdl
                ? "Qualcomm EDL: 9008 interface detected — exact model not verified"
                : "Qualcomm EDL: Not detected";

            if (SelectedDevice is { } selected)
                UpdateDeviceDetails(selected);
            else
            {
                var hints = new List<string>();
                if (hasMtp) hints.Add($"Windows MTP/WPD device(s): {portableDevices.Count}");
                if (hasQualcommEdl) hints.Add("Qualcomm 9008 EDL candidate");
                if (hasMtk) hints.Add("MediaTek USB candidate");
                if (hasSamsung) hints.Add("Samsung USB interface");
                if (hasUnisoc) hints.Add("Unisoc / Spreadtrum USB candidate");

                DeviceDetailsText.Text = hints.Count > 0
                    ? "Detected native USB interface(s):\n• " + string.Join("\n• ", hints) + "\n\nMTP can establish a read-only Windows Portable Devices session. No ADB protocol is used."
                    : _devices.Count > 0
                        ? "USB device detected. Select it to inspect the Windows Plug-and-Play identifiers."
                        : "Connect a phone using a USB data cable. Keep USB Debugging OFF and select File Transfer (MTP) on the phone when available.";

                if (_deviceManagerDetailsText is not null)
                    _deviceManagerDetailsText.Text = _devices.Count > 0
                        ? "Select a device to inspect its USB descriptors and MTP connection status."
                        : "No USB phone or supported portable-device interface detected.";
            }

            UpdateMtpActionButtons();
            RefreshEngineCatalog();
            if (showLog)
            {
                AppendLog(_devices.Count == 0 ? "No supported USB phone/service interface detected." : $"Detected {_devices.Count} USB interface(s).");
                foreach (var usbDevice in usbInterfaces)
                    AppendLog($"{usbDevice.Protocol}: {usbDevice.Name} — VID/PID {usbDevice.VendorId ?? "?"}:{usbDevice.ProductId ?? "?"} — {usbDevice.StatusNote}");
                foreach (var portableDevice in portableDevices)
                    AppendLog($"Windows Portable Devices: {portableDevice.FriendlyName} — {portableDevice.Manufacturer ?? "Manufacturer not reported"}.");
                foreach (var fastbootDevice in fastbootDevices)
                    AppendLog($"Fastboot client detected product {fastbootDevice.Product ?? "unknown"}.");
            }
        }
        catch (Exception ex)
        {
            ConnectionStatusText.Text = "●  SCAN ERROR";
            AppendLog($"USB scan error: {ex.Message}");
        }
        finally
        {
            RefreshButton.IsEnabled = true;
            _isScanning = false;
        }
    }

    private static UsbHardwareDevice CreatePortableDeviceUsbDevice(PortableDeviceInfo device)
    {
        var usbId = Regex.Match(device.PnpDeviceId,
            @"VID_(?<vid>[0-9A-F]{4})&PID_(?<pid>[0-9A-F]{4})",
            RegexOptions.IgnoreCase);
        var vendorId = usbId.Success ? usbId.Groups["vid"].Value.ToUpperInvariant() : null;
        var productId = usbId.Success ? usbId.Groups["pid"].Value.ToUpperInvariant() : null;

        return new UsbHardwareDevice(
            device.FriendlyName,
            device.PnpDeviceId,
            "MTP / WPD",
            $"Enumerated by Windows Portable Devices. {device.Description ?? "Portable-device interface available."} Read-only MTP session is supported; ADB is not used.",
            device.Manufacturer,
            vendorId,
            productId,
            "WPD",
            "WPD",
            "Connected",
            0,
            device.Manufacturer);
    }

    private static AndroidDevice CreateUsbDevice(UsbHardwareDevice usbDevice) => new()
    {
        Serial = usbDevice.PnpDeviceId,
        Mode = usbDevice.Protocol,
        State = usbDevice.ProblemCode is > 0 ? "Driver warning" : "USB connected",
        Manufacturer = usbDevice.Manufacturer,
        Brand = usbDevice.Brand,
        UsbName = usbDevice.Name,
        UsbVendorId = usbDevice.VendorId,
        UsbProductId = usbDevice.ProductId,
        PnpDeviceId = usbDevice.PnpDeviceId,
        UsbProtocolHint = usbDevice.Protocol,
        UsbStatusNote = usbDevice.StatusNote,
        UsbClass = usbDevice.DeviceClass,
        UsbService = usbDevice.Service,
        PnpStatus = usbDevice.PnpStatus,
        UsbProblemCode = usbDevice.ProblemCode
    };

    private void UpdateDeviceDetails(AndroidDevice device)
    {
        var profile = OnePlusNordN10Profile.Describe(device);
        var details = profile is null
            ? $"{device.Details}\n\n{DeviceProfileCatalog.Describe(device)}"
            : $"{device.Details}\n\n{DeviceProfileCatalog.Describe(device)}\n\n{profile}";

        var devicePnpId = device.PnpDeviceId ?? device.Serial;
        if (device.Mode == "MTP / WPD")
        {
            details += _portableDeviceService.IsConnected &&
                       string.Equals(_portableDeviceService.ConnectedDeviceId, devicePnpId, StringComparison.OrdinalIgnoreCase)
                ? "\n\nMTP SESSION: CONNECTED — READ-ONLY"
                : "\n\nMTP SESSION: AVAILABLE — select Connect MTP to open a read-only session.";
        }
        DeviceDetailsText.Text = details;
        if (_deviceManagerDetailsText is not null)
            _deviceManagerDetailsText.Text = details;
        UpdateMtpActionButtons();
    }

    private void DeviceComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SelectedDevice is { } device)
            UpdateDeviceDetails(device);
        UpdateMtpActionButtons();
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) =>
        await RefreshDevicesAsync(showLog: true);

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

        AddColumn(deviceGrid, "Connection", nameof(AndroidDevice.Mode), 170);
        AddColumn(deviceGrid, "Brand hint", nameof(AndroidDevice.Brand), 105);
        AddColumn(deviceGrid, "Manufacturer", nameof(AndroidDevice.Manufacturer), 110);
        AddColumn(deviceGrid, "USB name", nameof(AndroidDevice.UsbName), 160);
        AddColumn(deviceGrid, "VID", nameof(AndroidDevice.UsbVendorId), 55);
        AddColumn(deviceGrid, "PID", nameof(AndroidDevice.UsbProductId), 55);
        AddColumn(deviceGrid, "State", nameof(AndroidDevice.State), 100);
        AddColumn(deviceGrid, "Device ID", nameof(AndroidDevice.Serial), 180);

        _deviceManagerDetailsText = CreateText(
            SelectedDevice is null ? "No USB device selected." : GetDeviceInformation(SelectedDevice),
            12, "#C5D3E5");
        _deviceManagerDetailsText.TextWrapping = TextWrapping.Wrap;
        _deviceManagerDetailsText.LineHeight = 21;

        _connectMtpButton = CreateButton("Connect MTP (Read-only)", true);
        _connectMtpButton.Click += async (_, _) => await ConnectSelectedMtpAsync();
        _disconnectMtpButton = CreateButton("Disconnect MTP", false);
        _disconnectMtpButton.Click += async (_, _) => await DisconnectMtpAsync();

        deviceGrid.SelectionChanged += (_, _) =>
        {
            if (deviceGrid.SelectedItem is AndroidDevice selected)
            {
                DeviceComboBox.SelectedItem = selected;
                UpdateDeviceDetails(selected);
                UpdateMtpActionButtons();
            }
        };

        page.Children.Add(CreateCard("CONNECTED USB DEVICES", "Native USB inventory",
            "Select a detected device to inspect its Windows Plug-and-Play name, manufacturer, USB VID/PID and driver status. USB Debugging is not required.",
            refresh, deviceGrid));
        page.Children.Add(CreateCard("MTP DEVICE SESSION", "Direct Windows USB connection",
            "When the phone exposes File Transfer (MTP), the app can open a read-only Windows Portable Devices session. Keep USB Debugging OFF; unlock the phone and select File Transfer (MTP) if required.",
            _deviceManagerDetailsText, _connectMtpButton, _disconnectMtpButton));
        UpdateMtpActionButtons();

        return CreateScrollPage(page);
    }

    private void UpdateMtpActionButtons()
    {
        if (_connectMtpButton is null || _disconnectMtpButton is null)
            return;

        var selectedIsMtp = SelectedDevice?.Mode == "MTP / WPD";
        var selectedId = SelectedDevice?.PnpDeviceId ?? SelectedDevice?.Serial;
        var sameDeviceConnected = _portableDeviceService.IsConnected &&
            string.Equals(selectedId, _portableDeviceService.ConnectedDeviceId, StringComparison.OrdinalIgnoreCase);

        _connectMtpButton.IsEnabled = selectedIsMtp && !sameDeviceConnected;
        _disconnectMtpButton.IsEnabled = _portableDeviceService.IsConnected;
    }

    private async Task ConnectSelectedMtpAsync()
    {
        if (SelectedDevice is not { Mode: "MTP / WPD" } device)
        {
            AppendLog("Select a device listed as MTP / WPD before opening an MTP session.");
            return;
        }

        var deviceId = device.PnpDeviceId ?? device.Serial;
        var result = await _portableDeviceService.ConnectReadOnlyAsync(deviceId);
        AppendLog(result.Message);
        UpdateDeviceDetails(device);
        UpdateMtpActionButtons();
    }

    private async Task DisconnectMtpAsync()
    {
        await _portableDeviceService.DisconnectAsync();
        AppendLog("MTP read-only session disconnected.");
        if (SelectedDevice is { } device)
            UpdateDeviceDetails(device);
        UpdateMtpActionButtons();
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

    // Firmware Center page — package inspection, evidence matching and protocol module status.
    private UIElement CreateFirmwareCenterPage()
    {
        var page = CreatePageStack();

        var packageInfoText = CreateText(
            "No firmware package selected. Select a package to inspect its structure and calculate SHA-256.",
            12, "#C5D3E5");
        packageInfoText.TextWrapping = TextWrapping.Wrap;
        packageInfoText.LineHeight = 21;

        var compatibilityText = CreateText(
            "Compatibility has not been checked. Select a package and a connected device.",
            12, "#C5D3E5");
        compatibilityText.TextWrapping = TextWrapping.Wrap;
        compatibilityText.LineHeight = 21;

        var selectedDevice = new ComboBox
        {
            ItemsSource = _devices,
            DisplayMemberPath = nameof(AndroidDevice.DisplayName),
            SelectedItem = SelectedDevice,
            Height = 38,
            Background = Brush("#192A42"),
            Foreground = Brush("#E8EEF8"),
            FontSize = 12,
            Padding = new Thickness(8)
        };

        var moduleList = new ListBox
        {
            Background = Brush("#0A1321"),
            Foreground = Brush("#B9C9DD"),
            BorderBrush = Brush("#24344B"),
            FontSize = 11,
            MinHeight = 150,
            MaxHeight = 230,
            Padding = new Thickness(8)
        };

        var inspectionProgress = new ProgressBar
        {
            Minimum = 0,
            Maximum = 100,
            Height = 8,
            IsIndeterminate = false,
            Visibility = Visibility.Collapsed
        };

        var operationStatus = CreateText(
            "Inspection idle. Firmware writing is disabled until a validated, authorized protocol writer is available.",
            11, "#E3C28B");
        operationStatus.TextWrapping = TextWrapping.Wrap;

        void RefreshProtocolModules()
        {
            moduleList.Items.Clear();
            foreach (var module in FirmwareProtocolModuleCatalog.GetModules(
                         _lastUsbInterfaces, selectedDevice.SelectedItem as AndroidDevice))
            {
                moduleList.Items.Add(
                    $"{module.Name}\nDetection: {module.DetectionStatus}\n" +
                    $"Package: {module.PackageStatus}\nFlash: {module.FlashStatus}\n" +
                    $"Requirements: {module.Requirements}");
            }
        }

        selectedDevice.SelectionChanged += (_, _) =>
        {
            if (selectedDevice.SelectedItem is AndroidDevice device)
                DeviceComboBox.SelectedItem = device;

            RefreshProtocolModules();
            if (_lastFirmwareAnalysis is not null)
                compatibilityText.Text = FirmwareCompatibilityService
                    .Evaluate(selectedDevice.SelectedItem as AndroidDevice, _lastFirmwareAnalysis).Summary;
        };

        var choose = CreateButton("Select Firmware Package", true);
        choose.Click += async (_, _) =>
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select an Android firmware package",
                Filter = "Firmware packages|*.zip;*.ozip;*.ofp;*.tar;*.tgz;*.img;*.bin;*.pac;*.ops;*.md5;*.tar.md5;*.mbn;*.elf|All files|*.*",
                CheckFileExists = true,
                Multiselect = false
            };

            if (dialog.ShowDialog(this) != true)
                return;

            _selectedFirmwarePath = dialog.FileName;
            _lastFirmwareAnalysis = null;
            packageInfoText.Text = "Inspecting package structure and calculating SHA-256...";
            compatibilityText.Text = "Waiting for package inspection to complete.";
            operationStatus.Text = "PACKAGE INSPECTION RUNNING — no device writes are being performed.";
            inspectionProgress.Visibility = Visibility.Visible;
            inspectionProgress.IsIndeterminate = true;
            choose.IsEnabled = false;

            try
            {
                var analysis = await _firmwarePackageInspector.AnalyzeAsync(_selectedFirmwarePath);
                _lastFirmwareAnalysis = analysis;

                var lines = new List<string>
                {
                    $"File: {analysis.FileName}",
                    $"Size: {FormatBytes(analysis.FileSize)}",
                    $"SHA-256: {analysis.Sha256}",
                    $"Package type: {analysis.PackageType}",
                    $"Protocol candidate: {analysis.ProtocolCandidate}",
                    $"Standard ZIP opened: {(analysis.ArchiveOpened ? "Yes" : "No / not applicable")}",
                    $"Declared device identifiers: {(analysis.DeclaredDeviceIds.Count == 0 ? "None found" : string.Join(", ", analysis.DeclaredDeviceIds))}"
                };

                if (analysis.Evidence.Count > 0)
                {
                    lines.Add("");
                    lines.Add("PACKAGE EVIDENCE:");
                    lines.AddRange(analysis.Evidence.Select(x => "• " + x));
                }

                if (analysis.Warnings.Count > 0)
                {
                    lines.Add("");
                    lines.Add("WARNINGS:");
                    lines.AddRange(analysis.Warnings.Select(x => "• " + x));
                }

                if (analysis.ArchiveEntries.Count > 0)
                {
                    lines.Add("");
                    lines.Add("ARCHIVE CONTENTS (first 25 entries):");
                    lines.AddRange(analysis.ArchiveEntries.Take(25).Select(x => "• " + x));
                }

                packageInfoText.Text = string.Join(Environment.NewLine, lines);
                compatibilityText.Text = FirmwareCompatibilityService
                    .Evaluate(selectedDevice.SelectedItem as AndroidDevice, analysis).Summary;

                operationStatus.Text = "PACKAGE INSPECTION COMPLETED — file hash and visible structure recorded. This is not a signature or safety verification.";
                AppendLog($"Firmware package inspected: {analysis.FileName}; type={analysis.PackageType}; protocol={analysis.ProtocolCandidate}; SHA-256 calculated.");
                RefreshProtocolModules();
            }
            catch (Exception ex)
            {
                packageInfoText.Text = $"Package inspection failed: {ex.Message}";
                compatibilityText.Text = "Compatibility check unavailable because package inspection failed.";
                operationStatus.Text = "INSPECTION FAILED — see Service Logs. No device write was attempted.";
                AppendLog($"Firmware inspection failed: {ex}");
            }
            finally
            {
                inspectionProgress.IsIndeterminate = false;
                inspectionProgress.Visibility = Visibility.Collapsed;
                choose.IsEnabled = true;
            }
        };

        var check = CreateButton("Run Compatibility Check", false);
        check.Click += (_, _) =>
        {
            compatibilityText.Text = FirmwareCompatibilityService
                .Evaluate(selectedDevice.SelectedItem as AndroidDevice, _lastFirmwareAnalysis).Summary;
            AppendLog("Firmware compatibility evidence check completed. Flash authorization remains blocked.");
        };

        var blockedFlash = CreateButton("Flash Firmware — Not Available", false);
        blockedFlash.IsEnabled = false;
        blockedFlash.ToolTip = "No verified protocol-specific writer is included in this release.";

        page.Children.Add(CreateCard("PACKAGE INSPECTOR", "Firmware package analysis",
            "Inspect standard ZIP-based Qualcomm, MediaTek and Android OTA package structures. Proprietary containers are identified but not unpacked.",
            choose, inspectionProgress, packageInfoText));

        page.Children.Add(CreateCard("DEVICE MATCHING", "Automatic firmware model matching",
            "Choose a connected ADB / Fastboot device. Matching uses exact model, product, codename and package metadata evidence where available. A candidate match is not a compatibility guarantee.",
            selectedDevice, check, compatibilityText));

        page.Children.Add(CreateCard("PROTOCOL MODULES", "Qualcomm · MediaTek · Samsung · TECNO / Infinix",
            "Module detection and package-shape recognition are separate from actual flashing capability.",
            moduleList));

        page.Children.Add(CreateCard("FLASH CONTROL & ERROR RECOVERY", "Write protection",
            "The current build has no EDL Firehose writer, MediaTek authorized Download Agent, or Samsung Download Mode writer. A progress indicator is shown only for package inspection; it will never simulate flash progress.",
            operationStatus, blockedFlash,
            CreateText("If inspection fails, the error is recorded in Service Logs. No partial firmware write or automatic retry is attempted.", 11, "#91A3BB")));

        RefreshProtocolModules();
        return CreateScrollPage(page);
    }

    // Recovery Tools page
    private UIElement CreateRecoveryToolsPage()
    {
        var page = CreatePageStack();
        var selected = CreateText(
            SelectedDevice is null ? "No USB device selected." : SelectedDevice.DisplayName,
            13, "#C5D3E5");
        selected.TextWrapping = TextWrapping.Wrap;

        var fastbootReboot = CreateButton("Fastboot Reboot", true);
        fastbootReboot.IsEnabled = SelectedDevice?.Mode == "Fastboot";
        fastbootReboot.Click += FastbootRebootButton_Click;
        DeviceComboBox.SelectionChanged += (_, _) =>
            fastbootReboot.IsEnabled = SelectedDevice?.Mode == "Fastboot";

        var scan = CreateButton("Scan USB Devices", false);
        scan.Click += async (_, _) =>
        {
            await RefreshDevicesAsync(showLog: true);
            selected.Text = SelectedDevice?.DisplayName ?? "No USB device selected.";
        };

        page.Children.Add(CreateCard("CURRENT USB CONNECTION", "Selected device/interface",
            "Connect with a USB data cable. USB Debugging and ADB authorization are not required for Windows USB hardware detection.",
            selected, scan));
        page.Children.Add(CreateCard("SUPPORTED ACTION", "Fastboot reboot only",
            "Remote reboot is available only when the phone is already in Fastboot mode and the optional Fastboot client is installed. Normal USB/MTP, EDL, BROM and Samsung USB detection do not provide a generic reboot command.",
            fastbootReboot));
        page.Children.Add(CreateCard("RECOVERY SAFETY", "Mode-specific service",
            "For normal Android USB/MTP mode, use the phone's hardware key combination to enter Recovery, Fastboot or an OEM service mode. EDL, MediaTek BROM/Preloader and Samsung Download Mode are detection-only in this release.",
            CreateText("No ADB commands are issued. No USB Debugging prompt is required. Firmware writing remains disabled unless an exact, authorized protocol engine is implemented.", 11, "#E3C28B")));

        return CreateScrollPage(page);
    }

    private UIElement CreateUsbProtocolsPage()
    {
        var page = CreatePageStack();
        var selectedText = CreateText(
            SelectedDevice is null ? "No USB device selected." : SelectedDevice.DisplayName,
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
            Text = "Native USB device inspection output will appear here."
        };

        var refresh = CreateButton("Refresh USB Information", true);
        refresh.Click += async (_, _) =>
        {
            await RefreshDevicesAsync(showLog: true);
            selectedText.Text = SelectedDevice?.DisplayName ?? "No USB device selected.";
            output.Text = SelectedDevice is null
                ? "No USB device detected. Check the data cable, Windows driver and phone USB mode."
                : GetDeviceInformation(SelectedDevice);
        };

        var diagnostics = CreateButton("Run Fastboot Read-only Check", false);
        diagnostics.Click += async (_, _) =>
        {
            var device = SelectedDevice;
            if (device is null)
            {
                output.Text = "Select a USB device first.";
                AppendLog("USB protocol check skipped: no selected device.");
                return;
            }

            if (device.Mode != "Fastboot")
            {
                output.Text = GetDeviceInformation(device) +
                    "\n\nThis device is connected through native Windows USB detection. No ADB protocol is used. Fastboot read-only queries are available only when the phone is already in Fastboot mode.";
                AppendLog($"Native USB descriptor inspection completed for {device.Serial}.");
                return;
            }

            output.Text = "Running fixed, read-only Fastboot queries...";
            var lines = new List<string>
            {
                $"Device: {device.DisplayName}",
                "Mode: Fastboot",
                $"Product hint: {device.Product ?? "Not reported"}",
                string.Empty
            };

            foreach (var variable in new[] { "product", "current-slot", "is-userspace" })
            {
                var result = await _platformTools.RunFastbootAsync(device.Serial, "getvar", variable);
                lines.Add($"{variable}: {result.CombinedOutput.Trim()}");
            }

            output.Text = string.Join(Environment.NewLine, lines);
            AppendLog($"Read-only Fastboot protocol check completed for {device.Serial}.");
        };

        page.Children.Add(CreateCard("DEVICE CONNECTION", "Native USB / Plug-and-Play",
            "USB hardware is discovered directly through Windows Plug-and-Play. ADB, USB Debugging and RSA authorization are not used.",
            selectedText, refresh));
        page.Children.Add(CreateCard("USB PROTOCOL DIAGNOSTICS", "Read-only hardware inspection",
            "Inspect the selected USB interface. Optional Fastboot queries run only if the device is already in Fastboot mode.",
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
