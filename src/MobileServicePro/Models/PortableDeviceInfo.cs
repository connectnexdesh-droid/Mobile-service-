namespace MobileServicePro.Models;

public sealed record PortableDeviceInfo(
    string PnpDeviceId,
    string FriendlyName,
    string? Manufacturer,
    string? Description);
