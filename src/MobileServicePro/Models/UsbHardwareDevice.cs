namespace MobileServicePro.Models;
public sealed record UsbHardwareDevice(
    string Name, string PnpDeviceId, string Protocol, string StatusNote,
    string? Manufacturer, string? VendorId, string? ProductId,
    string? DeviceClass = null, string? Service = null, string? PnpStatus = null,
    int? ProblemCode = null, string? Brand = null)
{
    public string DisplayName =>
        $"{Protocol}  |  {Brand ?? Manufacturer ?? "USB device"}  |  {Name}  |  {VendorId ?? "----"}:{ProductId ?? "----"}";
    public string Details =>
        $"Windows device name: {Name}\nProtocol hint: {Protocol}\nManufacturer: {Manufacturer ?? "Unknown"}\nBrand hint: {Brand ?? "Not identified"}\nUSB VID/PID: {VendorId ?? "?"}:{ProductId ?? "?"}\nPnP class: {DeviceClass ?? "Unknown"}\nService: {Service ?? "Unknown"}\nWindows status: {PnpStatus ?? "Unknown"}\nDriver problem code: {ProblemCode?.ToString() ?? "Not reported"}\nDevice instance ID: {PnpDeviceId}\nNote: {StatusNote}";
}
