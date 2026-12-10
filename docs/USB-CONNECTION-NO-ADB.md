# Native USB connection — no ADB (v0.5.0)

1. Keep USB Debugging OFF.
2. Connect the phone using a USB data cable.
3. Windows enumerates a USB or MTP/Portable Device interface.
4. Mobile Service Pro listens for Windows device arrival/removal events and automatically rescans.
5. Device Manager shows the Windows-reported name, manufacturer, VID/PID, PnP class, device instance ID and driver status where available.

No ADB daemon, ADB binary, RSA authorization or USB Debugging permission is used.

## What can be identified

Windows Plug-and-Play may expose USB VID/PID, interface names, manufacturer strings, device instance IDs, PnP classes and driver status. Known service-mode identifiers can provide protocol hints, such as Qualcomm 05C6:9008 or MediaTek 0E8D.

These identifiers do not independently prove exact handset model, chipset variant, region or firmware compatibility.

## Limitations

- A charge-only cable cannot create a data connection.
- If the phone is in charge-only mode and Windows exposes no USB data interface, the app cannot identify it.
- Normal MTP mode often does not expose exact model or Android properties.
- Exact model identification requires a model/product descriptor or an additional supported service protocol.
- Fastboot is optional and only operates if the device has already entered Fastboot mode.
- ADB is not used as a fallback.
- EDL, MediaTek BROM/Preloader and Samsung Download Mode are detection-only in this release.

Never convert a VID/PID guess into an exact model match. When exact model evidence is unavailable, compatibility must remain **UNVERIFIED** and firmware writing must remain blocked.
