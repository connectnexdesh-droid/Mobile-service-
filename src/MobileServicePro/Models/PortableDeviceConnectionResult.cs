namespace MobileServicePro.Models;

public sealed record PortableDeviceConnectionResult(
    bool Success,
    string DeviceId,
    string Message,
    int? HResult = null);
