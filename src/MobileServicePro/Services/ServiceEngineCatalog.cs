using MobileServicePro.Models;
namespace MobileServicePro.Services;
public static class ServiceEngineCatalog
{
    public static IReadOnlyList<ServiceEngineInfo> GetEngines(bool fastbootReady) =>
    [
        new("Native USB / Windows PnP", "READY", "Direct USB hardware enumeration; no ADB, USB Debugging or RSA authorization required."),
        new("MTP / Windows Portable Devices", "READ-ONLY CONNECT", "Enumerates and opens a real Windows Portable Devices session when Android exposes File Transfer (MTP). USB Debugging and ADB are not required."),
        new("Qualcomm EDL", "DETECTION ONLY", "Recognizes the 05C6:9008 emergency-download USB interface. No Firehose writer is enabled."),
        new("MediaTek BROM / Preloader", "DETECTION ONLY", "Recognizes MediaTek USB interfaces. Exact BROM mode and authorized Download Agent are not verified."),
        new("Samsung USB / Download Mode", "DETECTION ONLY", "Recognizes Samsung USB interfaces. Download Mode and OEM flashing authorization are not confirmed."),
        new("TECNO / Infinix", "USB IDENTITY HINT", "Uses Windows manufacturer strings and USB identifiers; exact model may require a model-specific service mode."),
        new("Fastboot", fastbootReady ? "OPTIONAL CLIENT READY" : "OPTIONAL CLIENT NOT INSTALLED", "Used only when the device is already in Fastboot mode. Normal USB detection does not depend on Fastboot.")
    ];
}
