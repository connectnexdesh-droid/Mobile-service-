using MobileServicePro.Models;

namespace MobileServicePro.Services;

public sealed record ProtocolRuntimeContext(bool AdbReady, bool FastbootReady);

/// <summary>
/// Extension point for a manufacturer or transport-specific service engine.
/// A future write-capable adapter must perform model/package validation and
/// OEM authorization checks before exposing any firmware-writing operation.
/// </summary>
public interface IServiceProtocolAdapter
{
    string Id { get; }
    ServiceEngineInfo GetStatus(ProtocolRuntimeContext context);
}

public sealed class ServiceProtocolRegistry
{
    private readonly IReadOnlyList<IServiceProtocolAdapter> _adapters;

    public ServiceProtocolRegistry(IEnumerable<IServiceProtocolAdapter> adapters)
    {
        _adapters = adapters.ToArray();
    }

    public IReadOnlyList<ServiceEngineInfo> GetStatus(ProtocolRuntimeContext context) =>
        _adapters.Select(adapter => adapter.GetStatus(context)).ToArray();

    public static ServiceProtocolRegistry CreateDefault() =>
        new ServiceProtocolRegistry(new IServiceProtocolAdapter[]
        {
            new AdbProtocolAdapter(),
            new FastbootProtocolAdapter(),
            new QualcommEdlProtocolAdapter(),
            new MediaTekProtocolAdapter(),
            new SamsungDownloadModeAdapter(),
            new UnisocProtocolAdapter(),
            new HuaweiProtocolAdapter(),
            new FirmwareValidationAdapter()
        });
}

internal sealed class AdbProtocolAdapter : IServiceProtocolAdapter
{
    public string Id => "adb";
    public ServiceEngineInfo GetStatus(ProtocolRuntimeContext context) =>
        new("ADB", context.AdbReady ? "READY" : "NOT FOUND",
            "Android device discovery, authorized diagnostics and supported reboot actions.");
}

internal sealed class FastbootProtocolAdapter : IServiceProtocolAdapter
{
    public string Id => "fastboot";
    public ServiceEngineInfo GetStatus(ProtocolRuntimeContext context) =>
        new("Fastboot", context.FastbootReady ? "READY" : "NOT FOUND",
            "Bootloader device discovery and supported Fastboot queries / reboot actions.");
}

internal sealed class QualcommEdlProtocolAdapter : IServiceProtocolAdapter
{
    public string Id => "qualcomm-edl";
    public ServiceEngineInfo GetStatus(ProtocolRuntimeContext context) =>
        new("Qualcomm EDL", "DETECTION ONLY",
            "USB 9008 identification. No programmer, loader or firmware writing is bundled.");
}

internal sealed class MediaTekProtocolAdapter : IServiceProtocolAdapter
{
    public string Id => "mediatek";
    public ServiceEngineInfo GetStatus(ProtocolRuntimeContext context) =>
        new("MediaTek BROM / Preloader", "DETECTION HINTS",
            "Recognizes MediaTek USB vendor interfaces. No Download Agent or flashing action is enabled.");
}

internal sealed class SamsungDownloadModeAdapter : IServiceProtocolAdapter
{
    public string Id => "samsung-download-mode";
    public ServiceEngineInfo GetStatus(ProtocolRuntimeContext context) =>
        new("Samsung Download Mode", "DETECTION HINTS",
            "Recognizes Samsung USB interfaces. Download Mode and firmware compatibility need a dedicated verified adapter.");
}

internal sealed class UnisocProtocolAdapter : IServiceProtocolAdapter
{
    public string Id => "unisoc";
    public ServiceEngineInfo GetStatus(ProtocolRuntimeContext context) =>
        new("Unisoc / Spreadtrum", "DETECTION HINTS",
            "Recognizes common Unisoc USB interface identifiers. No download or flashing action is enabled.");
}

internal sealed class HuaweiProtocolAdapter : IServiceProtocolAdapter
{
    public string Id => "huawei-hisilicon";
    public ServiceEngineInfo GetStatus(ProtocolRuntimeContext context) =>
        new("Huawei / HiSilicon", "USB IDENTIFICATION",
            "Recognizes Huawei USB interfaces. No proprietary service protocol is implemented.");
}

internal sealed class FirmwareValidationAdapter : IServiceProtocolAdapter
{
    public string Id => "firmware-validation";
    public ServiceEngineInfo GetStatus(ProtocolRuntimeContext context) =>
        new("Firmware / Custom ROM", "VALIDATION REQUIRED",
            "A device-specific module must validate exact model, region, package signature and partition layout before writes.");
}
