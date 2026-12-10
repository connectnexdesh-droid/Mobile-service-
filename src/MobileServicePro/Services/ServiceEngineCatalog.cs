using MobileServicePro.Models;

namespace MobileServicePro.Services;

public static class ServiceEngineCatalog
{
    private static readonly ServiceProtocolRegistry Registry = ServiceProtocolRegistry.CreateDefault();

    public static IReadOnlyList<ServiceEngineInfo> GetEngines(bool adbReady, bool fastbootReady) =>
        Registry.GetStatus(new ProtocolRuntimeContext(adbReady, fastbootReady));
}
