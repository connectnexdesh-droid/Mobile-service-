using System.Runtime.InteropServices;
using MobileServicePro.Models;

namespace MobileServicePro.Services;

/// <summary>
/// Read-only Windows Portable Devices (WPD/MTP) enumeration and connection.
/// This is a native Windows USB/MTP path and does not use ADB or USB Debugging.
/// </summary>
public sealed class WindowsPortableDeviceService : IDisposable
{
    private static readonly Guid PortableDeviceManagerClsid = new("0AF10CEC-2ECD-4B92-9581-34F6AE0637F3");
    private static readonly Guid PortableDeviceFtmClsid = new("F7C0039A-4762-488A-B4B3-760EF9A1BA9B");
    private static readonly Guid PortableDeviceValuesClsid = new("0C15D503-D017-47CE-9016-7B3F978721CC");
    private static readonly PortableDevicePropertyKey DesiredAccessKey = new()
    {
        FormatId = new Guid("204D9F0C-2292-4080-9F42-40664E70F859"),
        PropertyId = 9
    };

    private const uint GenericRead = 0x80000000;
    private const uint SecurityImpersonation = 2;
    private const int HResultInsufficientBuffer = unchecked((int)0x8007007A);
    private static readonly PortableDevicePropertyKey SecurityQualityOfServiceKey = new()
    {
        FormatId = new Guid("204D9F0C-2292-4080-9F42-40664E70F859"),
        PropertyId = 8
    };
    private readonly object _sync = new();
    private IPortableDeviceNative? _activeDevice;
    private IPortableDeviceValuesNative? _activeClientInfo;
    private string? _connectedDeviceId;

    public bool IsConnected
    {
        get { lock (_sync) return _activeDevice is not null && !string.IsNullOrWhiteSpace(_connectedDeviceId); }
    }

    public string? ConnectedDeviceId
    {
        get { lock (_sync) return _connectedDeviceId; }
    }

    public Task<IReadOnlyList<PortableDeviceInfo>> EnumerateAsync() =>
        Task.Run(Enumerate);

    public Task<PortableDeviceConnectionResult> ConnectReadOnlyAsync(string pnpDeviceId) =>
        Task.Run(() => ConnectReadOnly(pnpDeviceId));

    public Task DisconnectAsync() => Task.Run(DisconnectCore);

    private static IReadOnlyList<PortableDeviceInfo> Enumerate()
    {
        if (!OperatingSystem.IsWindows())
            return [];

        IPortableDeviceManagerNative? manager = null;
        IntPtr deviceArray = IntPtr.Zero;
        var allocatedStrings = new List<IntPtr>();

        try
        {
            var managerType = Type.GetTypeFromCLSID(PortableDeviceManagerClsid, throwOnError: true)!;
            manager = (IPortableDeviceManagerNative)Activator.CreateInstance(managerType)!;

            Marshal.ThrowExceptionForHR(manager.RefreshDeviceList());

            uint count = 0;
            var countResult = manager.GetDevices(IntPtr.Zero, ref count);
            if (countResult < 0 && countResult != HResultInsufficientBuffer)
                Marshal.ThrowExceptionForHR(countResult);
            if (count == 0)
                return [];

            var capacity = count;
            deviceArray = Marshal.AllocCoTaskMem(checked(IntPtr.Size * (int)capacity));
            for (var i = 0; i < capacity; i++)
                Marshal.WriteIntPtr(deviceArray, checked((int)i * IntPtr.Size), IntPtr.Zero);

            var hr = manager.GetDevices(deviceArray, ref count);
            if (hr < 0)
                Marshal.ThrowExceptionForHR(hr);

            var results = new List<PortableDeviceInfo>();
            var returned = Math.Min(count, capacity);

            for (var i = 0; i < returned; i++)
            {
                var pnpPointer = Marshal.ReadIntPtr(deviceArray, checked((int)i * IntPtr.Size));
                if (pnpPointer == IntPtr.Zero)
                    continue;

                allocatedStrings.Add(pnpPointer);
                var pnpId = Marshal.PtrToStringUni(pnpPointer);
                if (string.IsNullOrWhiteSpace(pnpId))
                    continue;

                var friendlyName = ReadDeviceString(manager, pnpId, DeviceStringKind.FriendlyName);
                var manufacturer = ReadDeviceString(manager, pnpId, DeviceStringKind.Manufacturer);
                var description = ReadDeviceString(manager, pnpId, DeviceStringKind.Description);

                results.Add(new PortableDeviceInfo(
                    pnpId,
                    string.IsNullOrWhiteSpace(friendlyName) ? "Portable Android device" : friendlyName,
                    manufacturer,
                    description));
            }

            return results
                .GroupBy(d => d.PnpDeviceId, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToArray();
        }
        catch
        {
            // WPD is optional: USB Plug-and-Play scanning remains available if
            // the Windows portable-device service is unavailable or a driver is missing.
            return [];
        }
        finally
        {
            foreach (var pointer in allocatedStrings)
            {
                try { Marshal.FreeCoTaskMem(pointer); } catch { }
            }

            if (deviceArray != IntPtr.Zero)
            {
                try { Marshal.FreeCoTaskMem(deviceArray); } catch { }
            }

            if (manager is not null && Marshal.IsComObject(manager))
            {
                try { Marshal.FinalReleaseComObject(manager); } catch { }
            }
        }
    }

    private static string? ReadDeviceString(
        IPortableDeviceManagerNative manager,
        string pnpDeviceId,
        DeviceStringKind kind)
    {
        uint characterCount = 0;
        var firstResult = kind switch
        {
            DeviceStringKind.FriendlyName => manager.GetDeviceFriendlyName(pnpDeviceId, IntPtr.Zero, ref characterCount),
            DeviceStringKind.Manufacturer => manager.GetDeviceManufacturer(pnpDeviceId, IntPtr.Zero, ref characterCount),
            _ => manager.GetDeviceDescription(pnpDeviceId, IntPtr.Zero, ref characterCount)
        };

        if ((firstResult < 0 && firstResult != HResultInsufficientBuffer) || characterCount == 0 || characterCount > 32768)
            return null;

        var buffer = Marshal.AllocHGlobal(checked((int)characterCount * sizeof(char)));
        try
        {
            var result = kind switch
            {
                DeviceStringKind.FriendlyName => manager.GetDeviceFriendlyName(pnpDeviceId, buffer, ref characterCount),
                DeviceStringKind.Manufacturer => manager.GetDeviceManufacturer(pnpDeviceId, buffer, ref characterCount),
                _ => manager.GetDeviceDescription(pnpDeviceId, buffer, ref characterCount)
            };

            return result < 0 ? null : Marshal.PtrToStringUni(buffer);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private PortableDeviceConnectionResult ConnectReadOnly(string pnpDeviceId)
    {
        if (!OperatingSystem.IsWindows())
            return new(false, pnpDeviceId, "Windows Portable Devices is available only on Windows.");

        if (string.IsNullOrWhiteSpace(pnpDeviceId))
            return new(false, pnpDeviceId, "The selected device has no Windows Portable Devices identifier.");

        lock (_sync)
        {
            if (_activeDevice is not null &&
                string.Equals(_connectedDeviceId, pnpDeviceId, StringComparison.OrdinalIgnoreCase))
            {
                return new(true, pnpDeviceId, "MTP read-only session is already connected.");
            }

            DisconnectCoreLocked();

            object? valuesObject = null;
            object? deviceObject = null;

            try
            {
                var valuesType = Type.GetTypeFromCLSID(PortableDeviceValuesClsid, throwOnError: true)!;
                valuesObject = Activator.CreateInstance(valuesType)!;
                var clientInfo = (IPortableDeviceValuesNative)valuesObject;

                var propertyKey = DesiredAccessKey;
                var propertyResult = clientInfo.SetUnsignedIntegerValue(ref propertyKey, GenericRead);
                if (propertyResult < 0)
                    Marshal.ThrowExceptionForHR(propertyResult);

                var securityKey = SecurityQualityOfServiceKey;
                var securityResult = clientInfo.SetUnsignedIntegerValue(ref securityKey, SecurityImpersonation);
                if (securityResult < 0)
                    Marshal.ThrowExceptionForHR(securityResult);

                var deviceType = Type.GetTypeFromCLSID(PortableDeviceFtmClsid, throwOnError: true)!;
                deviceObject = Activator.CreateInstance(deviceType)!;
                var device = (IPortableDeviceNative)deviceObject;

                var openResult = device.Open(pnpDeviceId, clientInfo);
                if (openResult < 0)
                    Marshal.ThrowExceptionForHR(openResult);

                _activeDevice = device;
                _activeClientInfo = clientInfo;
                _connectedDeviceId = pnpDeviceId;

                return new(true, pnpDeviceId,
                    "Connected to the phone through Windows Portable Devices (MTP). Session access is read-only; ADB and USB Debugging are not used.");
            }
            catch (Exception ex)
            {
                ReleaseComObject(deviceObject);
                ReleaseComObject(valuesObject);
                return new(false, pnpDeviceId,
                    $"MTP connection could not be opened: {ex.Message}",
                    Marshal.GetHRForException(ex));
            }
        }
    }

    private void DisconnectCore()
    {
        lock (_sync)
            DisconnectCoreLocked();
    }

    private void DisconnectCoreLocked()
    {
        if (_activeDevice is not null)
        {
            try { _activeDevice.Close(); } catch { }
            ReleaseComObject(_activeDevice);
            _activeDevice = null;
        }

        ReleaseComObject(_activeClientInfo);
        _activeClientInfo = null;
        _connectedDeviceId = null;
    }

    private static void ReleaseComObject(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
        {
            try { Marshal.FinalReleaseComObject(value); } catch { }
        }
    }

    public void Dispose() => DisconnectCore();

    private enum DeviceStringKind
    {
        FriendlyName,
        Manufacturer,
        Description
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PortableDevicePropertyKey
    {
        public Guid FormatId;
        public uint PropertyId;
    }

    [ComImport]
    [Guid("A1567595-4C2F-4574-A6FA-ECEF917B9A40")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPortableDeviceManagerNative
    {
        [PreserveSig]
        int GetDevices(IntPtr pPnPDeviceIds, ref uint deviceCount);

        [PreserveSig]
        int RefreshDeviceList();

        [PreserveSig]
        int GetDeviceFriendlyName(
            [MarshalAs(UnmanagedType.LPWStr)] string pnpDeviceId,
            IntPtr friendlyName,
            ref uint characterCount);

        [PreserveSig]
        int GetDeviceDescription(
            [MarshalAs(UnmanagedType.LPWStr)] string pnpDeviceId,
            IntPtr description,
            ref uint characterCount);

        [PreserveSig]
        int GetDeviceManufacturer(
            [MarshalAs(UnmanagedType.LPWStr)] string pnpDeviceId,
            IntPtr manufacturer,
            ref uint characterCount);

        [PreserveSig]
        int GetDeviceProperty(
            [MarshalAs(UnmanagedType.LPWStr)] string pnpDeviceId,
            [MarshalAs(UnmanagedType.LPWStr)] string propertyName,
            IntPtr data,
            IntPtr dataSize,
            IntPtr dataType);

        [PreserveSig]
        int GetPrivateDevices(IntPtr pPnPDeviceIds, ref uint deviceCount);
    }

    [ComImport]
    [Guid("625E2DF8-6392-4CF0-9AD1-3CFA5F17775C")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPortableDeviceNative
    {
        [PreserveSig]
        int Open(
            [MarshalAs(UnmanagedType.LPWStr)] string pnpDeviceId,
            IPortableDeviceValuesNative clientInfo);

        [PreserveSig]
        int SendCommand(uint flags, IntPtr parameters, out IntPtr results);

        [PreserveSig]
        int Content(out IntPtr content);

        [PreserveSig]
        int Capabilities(out IntPtr capabilities);

        [PreserveSig]
        int Cancel();

        [PreserveSig]
        int Close();

        [PreserveSig]
        int Advise(uint flags, IntPtr callback, IntPtr parameters, out IntPtr cookie);

        [PreserveSig]
        int Unadvise([MarshalAs(UnmanagedType.LPWStr)] string cookie);

        [PreserveSig]
        int GetPnPDeviceID(out IntPtr pnpDeviceId);
    }

    [ComImport]
    [Guid("6848F6F2-3155-4F86-B6F5-263EEEAB3143")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPortableDeviceValuesNative
    {
        [PreserveSig]
        int GetCount(out uint count);

        [PreserveSig]
        int GetAt(uint index, IntPtr key, IntPtr value);

        [PreserveSig]
        int SetValue(ref PortableDevicePropertyKey key, IntPtr value);

        [PreserveSig]
        int GetValue(ref PortableDevicePropertyKey key, IntPtr value);

        [PreserveSig]
        int SetStringValue(
            ref PortableDevicePropertyKey key,
            [MarshalAs(UnmanagedType.LPWStr)] string value);

        [PreserveSig]
        int GetStringValue(ref PortableDevicePropertyKey key, out IntPtr value);

        [PreserveSig]
        int SetUnsignedIntegerValue(ref PortableDevicePropertyKey key, uint value);
    }
}
