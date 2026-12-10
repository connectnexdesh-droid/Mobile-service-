# Native USB and MTP connection — no ADB (v0.6.0)

## User workflow

1. Keep USB Debugging OFF.
2. Connect the phone using a USB data cable.
3. Unlock the phone and select File Transfer (MTP) if Android asks for a USB mode.
4. Windows enumerates the phone through Windows Portable Devices (WPD).
5. Mobile Service Pro automatically scans and, when one MTP device is exposed, opens a read-only WPD session.
6. If multiple MTP devices are present, select the required phone in Device Manager and click Connect MTP (Read-only).
7. Use Disconnect MTP to close the session.

No ADB daemon, ADB binary, RSA authorization or USB Debugging permission is used.

## What the app does

- Enumerates portable devices through IPortableDeviceManager.
- Reads the Windows-reported friendly name, manufacturer and description.
- Opens a connection through IPortableDevice::Open.
- Requests GENERIC_READ through WPD_CLIENT_DESIRED_ACCESS.
- Holds the WPD session until the user disconnects or the app closes.

The MTP session is a genuine Windows portable-device connection, but it is not an Android service/bootloader session. It does not grant root access, access to private app data, system partitions or firmware write capability.

## Limitations

- A charge-only cable cannot create a data connection.
- If the phone is locked or configured not to expose MTP, Windows may not enumerate it.
- Exact handset model, chipset, Android build and serial are not guaranteed to be exposed by MTP.
- MTP does not replace Qualcomm EDL, MediaTek BROM/Preloader, Samsung Download Mode or Fastboot service protocols.
- Fastboot is optional and only operates if the device has already entered Fastboot mode.
- ADB is not used as a fallback.
- EDL, MediaTek BROM/Preloader and Samsung Download Mode remain detection-only.

Never convert a VID/PID guess into an exact model match. When exact model evidence is unavailable, compatibility must remain UNVERIFIED and firmware writing must remain blocked.
