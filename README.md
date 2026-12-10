# Mobile Service Pro — ADB-Free Native USB / MTP Workstation

**0.6.0 — Direct Windows Portable Devices (MTP) connection**

Mobile Service Pro detects Android phone USB interfaces through Windows Plug-and-Play and can open a real, read-only Windows Portable Devices (WPD/MTP) session when the phone exposes File Transfer mode. USB Debugging can remain OFF. No ADB installation, daemon, RSA authorization or ADB command is used.

## Native USB and MTP connection

- Windows Plug-and-Play detects USB VID/PID, device name, manufacturer, device instance ID, PnP class and driver status where Windows exposes them.
- Windows Portable Devices API enumerates portable devices and retrieves friendly name, manufacturer and description.
- A selected or single detected MTP device can be opened through IPortableDevice::Open.
- MTP client access is explicitly requested as read-only (GENERIC_READ).
- A single detected MTP device is automatically connected when available; multiple devices can be selected and connected manually in Device Manager.
- Windows device arrival/removal notifications trigger automatic rescans; periodic scanning remains as fallback.
- A USB data cable is required. Unlock the phone and select File Transfer (MTP) when prompted.
- Fastboot is optional and is used only when a phone is already in Fastboot mode.

The WPD/MTP session provides portable-device access, not Android system/bootloader access. It does not expose root files, private app data, system partitions or firmware flashing. Normal USB/MTP enumeration does not guarantee exact model, codename, chipset, Android version or build fingerprint. USB VID/PID is an interface hint, not proof of exact handset model or firmware compatibility.

## Firmware Center

- SHA-256 and standard ZIP package inspection without extracting files.
- Qualcomm EDL package-shape detection (rawprogram / patch XML and Firehose filename hints).
- MediaTek scatter / Download Agent package-shape detection.
- Samsung Odin AP / BL / CP / CSC archive identification.
- Android OTA payload metadata and Unisoc PAC extension identification.
- Evidence-based model matching only when exact product/model information is exposed.
- Region, signature, partition map, rollback and authorized-loader checks remain unverified.

A potential model match is not proof of compatibility or authenticity. If USB descriptors do not expose an exact model/product identifier, compatibility remains **UNVERIFIED**.

## Protocol capability

| Protocol | Detection / analysis | Connection / actions |
|---|---|---|
| Native Windows USB / PnP | Available; no ADB required | Hardware enumeration |
| MTP / Windows Portable Devices | Available when Windows exposes MTP | Real read-only WPD session |
| Fastboot | Optional read-only product queries | Reboot when already in Fastboot mode |
| Qualcomm EDL | USB 9008 and package-shape inspection | Detection only; no Firehose writer |
| MediaTek BROM / Preloader | USB hint and scatter / DA inspection | Detection only; no authorized DA |
| Samsung USB / Download Mode | USB interface and Odin package identification | Detection only; no Samsung writer |
| TECNO / Infinix | Windows manufacturer / USB identity hints | No brand-wide writer |
| Android OTA | payload.bin / metadata identification | Package inspection only |

Firmware writing remains disabled in v0.6.0. Proprietary OZIP/OFP decryption, OEM signature verification, loader authentication, region/carrier verification, anti-rollback and partition-map validation are not implemented.

## Application pages

- Overview: Native USB status, MTP connection status and service engine catalog.
- Device Manager: USB inventory, VID/PID, manufacturer and PnP status; Connect/Disconnect MTP controls.
- Firmware Center: Package inspection and compatibility evidence.
- Recovery Tools: Fastboot reboot only when already in Fastboot mode.
- USB Protocols: USB descriptor inspection and optional Fastboot read-only queries.
- Service Logs: Local session history.

## Safety

Use only on devices you own or are authorized to service. MTP connection is read-only. Firmware writes can erase data or damage devices. Future write-capable adapters must validate exact model/region, package provenance, signatures, partition mapping, OEM authorization, rollback constraints and recovery path.

The project does not implement FRP, account/activation-lock or screen-lock bypass; IMEI/serial alteration; or unauthorized bootloader/secure-boot circumvention.

## Build

Requirements: Windows 10/11 x64, .NET 8 SDK, and optional Fastboot executable.

\`\`\`powershell
dotnet publish src/MobileServicePro/MobileServicePro.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o artifacts/win-x64
\`\`\`
