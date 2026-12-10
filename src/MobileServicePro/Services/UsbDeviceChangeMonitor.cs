using System.Management;
namespace MobileServicePro.Services;
public sealed class UsbDeviceChangeMonitor : IDisposable
{
    private ManagementEventWatcher? _watcher;
    public event EventHandler? DeviceChanged;
    public bool Start()
    {
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            _watcher = new ManagementEventWatcher(new WqlEventQuery("SELECT * FROM Win32_DeviceChangeEvent"));
            _watcher.EventArrived += OnEventArrived;
            _watcher.Start();
            return true;
        }
        catch { Dispose(); return false; }
    }
    private void OnEventArrived(object sender, EventArrivedEventArgs e)
    {
        try
        {
            var eventType = Convert.ToInt32(e.NewEvent?["EventType"] ?? 0);
            if (eventType is 2 or 3) DeviceChanged?.Invoke(this, EventArgs.Empty);
        }
        catch { /* Fallback polling remains active. */ }
    }
    public void Dispose()
    {
        if (_watcher is null) return;
        try { _watcher.EventArrived -= OnEventArrived; _watcher.Stop(); }
        catch { /* Cleanup must not interrupt shutdown. */ }
        finally { _watcher.Dispose(); _watcher = null; }
    }
}
