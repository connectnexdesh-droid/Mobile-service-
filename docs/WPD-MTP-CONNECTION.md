# Windows Portable Devices (WPD/MTP) connection

Mobile Service Pro v0.6.0 uses the Windows Portable Devices API for an actual MTP session when an Android phone exposes File Transfer mode.

## Windows API flow

1. Create IPortableDeviceManager.
2. Refresh and enumerate connected portable-device PnP identifiers.
3. Retrieve friendly name, manufacturer and description.
4. Create PortableDeviceValues client information.
5. Set WPD_CLIENT_DESIRED_ACCESS to GENERIC_READ and WPD_CLIENT_SECURITY_QUALITY_OF_SERVICE to SECURITY_IMPERSONATION.
6. Create the free-threaded PortableDevice COM object.
7. Call IPortableDevice::Open with the selected PnP identifier.
8. Keep the session open until Disconnect, device removal or application shutdown.

This is a Windows MTP/WPD session. It is not ADB, does not require USB Debugging and does not provide privileged Android system or bootloader access.

## User requirements

- Windows 10 or Windows 11.
- A USB data cable.
- Phone unlocked where required.
- File Transfer (MTP) selected on the phone.
- Windows must enumerate the phone as a portable device.

## Scope and safety

The session requests read-only access. No MTP object writes or deletes are implemented. No firmware write, root, bootloader unlock, FRP or screen-lock bypass is performed.

MTP may expose shared user storage and portable-device metadata, but it does not expose private app data, Android system partitions or all hardware identity fields. Exact model identification remains unverified unless a supported protocol provides exact identifiers.

## Microsoft API references

- IPortableDeviceManager enumerates connected portable devices and provides installation information.
- IPortableDevice::Open establishes the application-to-device connection.
- Microsoft recommends requesting GENERIC_READ for applications that do not perform write operations.
