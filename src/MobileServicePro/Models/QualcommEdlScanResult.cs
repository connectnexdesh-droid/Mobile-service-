namespace MobileServicePro.Models;

public sealed record QualcommEdlScanResult(
    IReadOnlyList<string> DeviceNames,
    string? Error = null)
{
    public bool IsAvailable => Error is null;
    public bool HasDevices => DeviceNames.Count > 0;
}
