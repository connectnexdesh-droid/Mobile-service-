namespace MobileServicePro.Models;

public sealed record UsbHardwareDevice(
    string Name,
    string PnpDeviceId,
    string Protocol,
    string StatusNote,
    string? Manufacturer,
    string? VendorId,
    string? ProductId)
{
    public string DisplayName => $"{Protocol}  |  {Name}";

    public string Details =>
        $"Interface: {Name}\nProtocol hint: {Protocol}\nManufacturer: {Manufacturer ?? "Unknown"}\nUSB VID/PID: {VendorId ?? "?"}:{ProductId ?? "?"}\nDevice ID: {PnpDeviceId}\nNote: {StatusNote}";
}
