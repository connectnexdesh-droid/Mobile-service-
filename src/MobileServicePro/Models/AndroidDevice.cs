namespace MobileServicePro.Models;
public sealed class AndroidDevice
{
    public required string Serial { get; init; }
    public required string Mode { get; init; }
    public required string State { get; init; }
    public string? Manufacturer { get; init; }
    public string? Brand { get; init; }
    public string? Model { get; init; }
    public string? Product { get; init; }
    public string? DeviceCodename { get; init; }
    public string? Board { get; init; }
    public string? Hardware { get; init; }
    public string? AndroidVersion { get; init; }
    public string? AndroidApiLevel { get; init; }
    public string? BuildId { get; init; }
    public string? SecurityPatch { get; init; }
    public string? CpuAbi { get; init; }
    public string? Bootloader { get; init; }
    public string? Baseband { get; init; }
    public string? BuildFingerprint { get; init; }
    public string? UsbName { get; init; }
    public string? UsbVendorId { get; init; }
    public string? UsbProductId { get; init; }
    public string? PnpDeviceId { get; init; }
    public string? UsbProtocolHint { get; init; }
    public string? UsbStatusNote { get; init; }
    public string? UsbClass { get; init; }
    public string? UsbService { get; init; }
    public string? PnpStatus { get; init; }
    public int? UsbProblemCode { get; init; }
    public string DisplayName => Mode == "Fastboot"
        ? $"Fastboot  |  {Product ?? "Android device"}  |  {Serial}"
        : $"{Mode}  |  {Brand ?? Manufacturer ?? "USB device"}  |  {UsbName ?? "USB interface"}  |  {UsbVendorId ?? "----"}:{UsbProductId ?? "----"}";
    public string Details => Mode == "Fastboot"
        ? $"Connection: USB Fastboot\nSerial: {Serial}\nMode: {Mode}\nState: {State}\nProduct: {Product ?? "Not reported"}\nADB: Not used."
        : $"NATIVE USB CONNECTION\nConnection: Windows Plug-and-Play USB — no ADB / USB Debugging\nProtocol hint: {UsbProtocolHint ?? Mode}\nWindows device name: {UsbName ?? "Not reported"}\nManufacturer: {Manufacturer ?? "Not reported"}\nBrand hint: {Brand ?? "Not identified"}\nUSB VID/PID: {UsbVendorId ?? "?"}:{UsbProductId ?? "?"}\nPnP class: {UsbClass ?? "Not reported"}\nWindows status: {PnpStatus ?? State}\nDriver problem code: {UsbProblemCode?.ToString() ?? "Not reported"}\nDevice instance ID: {PnpDeviceId ?? Serial}\nDetection note: {UsbStatusNote ?? "USB hardware enumerated."}\n\nExact handset model, Android version and build properties are not guaranteed to be exposed by normal USB / MTP mode.";
}
