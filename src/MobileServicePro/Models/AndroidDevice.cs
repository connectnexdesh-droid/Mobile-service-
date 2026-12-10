namespace MobileServicePro.Models;

public sealed class AndroidDevice
{
    public required string Serial { get; init; }
    public required string Mode { get; init; }
    public required string State { get; init; }
    public string? Manufacturer { get; init; }
    public string? Model { get; init; }
    public string? Product { get; init; }
    public string? Board { get; init; }
    public string? Hardware { get; init; }
    public string? AndroidVersion { get; init; }
    public string? BuildFingerprint { get; init; }

    public string DisplayName =>
        $"{Mode}  |  {Manufacturer ?? "Android"} {Model ?? Product ?? "device"}  |  {Serial}";

    public string Details =>
        $"Serial: {Serial}\nMode: {Mode}\nState: {State}\nManufacturer: {Manufacturer ?? "Unknown"}\nModel: {Model ?? "Unknown"}\nProduct: {Product ?? "Unknown"}\nBoard: {Board ?? "Unknown"}\nHardware: {Hardware ?? "Unknown"}\nAndroid: {AndroidVersion ?? "Unknown"}";
}
