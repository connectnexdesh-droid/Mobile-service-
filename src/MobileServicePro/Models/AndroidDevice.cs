namespace MobileServicePro.Models;

public sealed class AndroidDevice
{
    public required string Serial { get; init; }
    public required string Mode { get; init; }
    public required string State { get; init; }
    public string? Manufacturer { get; init; }
    public string? Model { get; init; }
    public string? Product { get; init; }

    public string DisplayName =>
        $"{Mode}  |  {Model ?? Product ?? "Android device"}  |  {Serial}";

    public string Details =>
        $"Serial: {Serial}\nMode: {Mode}\nState: {State}\nManufacturer: {Manufacturer ?? "Unknown"}\nModel: {Model ?? "Unknown"}\nProduct: {Product ?? "Unknown"}";
}
