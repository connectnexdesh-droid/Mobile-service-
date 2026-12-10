namespace MobileServicePro.Models;

public sealed record FirmwareProtocolModule(
    string Name,
    string DetectionStatus,
    string PackageStatus,
    string FlashStatus,
    string Requirements);
