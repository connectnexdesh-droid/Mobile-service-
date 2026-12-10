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

    public string DisplayName =>
        $"{Mode}  |  {Manufacturer ?? Brand ?? "Android"} {Model ?? Product ?? "device"}  |  {Serial}";

    public string Details =>
        $"Serial: {Serial}\nMode: {Mode}\nState: {State}\nManufacturer: {Manufacturer ?? "Unknown"}\nBrand: {Brand ?? "Unknown"}\nModel: {Model ?? "Unknown"}\nProduct: {Product ?? "Unknown"}\nDevice codename: {DeviceCodename ?? "Unknown"}\nBoard: {Board ?? "Unknown"}\nHardware: {Hardware ?? "Unknown"}\nAndroid: {AndroidVersion ?? "Unknown"}\nAndroid API: {AndroidApiLevel ?? "Unknown"}\nBuild ID: {BuildId ?? "Unknown"}\nSecurity patch: {SecurityPatch ?? "Unknown"}\nCPU ABI: {CpuAbi ?? "Unknown"}\nBootloader: {Bootloader ?? "Unknown"}\nBaseband: {Baseband ?? "Unknown"}";
}
