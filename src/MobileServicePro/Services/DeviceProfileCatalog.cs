using MobileServicePro.Models;
namespace MobileServicePro.Services;
public static class DeviceProfileCatalog
{
    public static string Describe(AndroidDevice device)
    {
        if (device.Mode == "Fastboot")
            return "FASTBOOT DEVICE IDENTIFICATION\n" +
                $"Reported product: {device.Product ?? "Not reported"}\n" +
                $"Fastboot serial: {device.Serial}\n" +
                "Recognition method: Optional Fastboot getvar product query.\n" +
                "Note: A product string is an identification hint, not independent hardware attestation or firmware compatibility approval. ADB is not used.";
        return "NATIVE USB DEVICE RECOGNITION\n" +
            $"Connection mode: {device.Mode}\n" +
            $"Windows USB name: {device.UsbName ?? "Not reported"}\n" +
            $"Reported manufacturer: {device.Manufacturer ?? "Not reported"}\n" +
            $"Brand hint: {device.Brand ?? "Not identified"}\n" +
            $"USB VID/PID: {device.UsbVendorId ?? "?"}:{device.UsbProductId ?? "?"}\n" +
            $"PnP class: {device.UsbClass ?? "Not reported"}\n" +
            $"Windows driver status: {device.PnpStatus ?? "Not reported"}\n" +
            "Recognition method: Windows Plug-and-Play USB descriptors. No ADB, USB Debugging or RSA authorization is used.\n" +
            "Model / chipset / Android build: Not guaranteed to be exposed in normal USB or MTP mode.\n" +
            "Note: USB vendor and product identifiers are protocol hints, not proof of exact handset model or firmware compatibility.";
    }
}
