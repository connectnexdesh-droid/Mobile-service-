# Mobile Service Pro — ADB-Free Native USB Workstation

**0.5.0 — Native USB connection (ADB-free; Windows PnP)**

Mobile Service Pro detects Android phone USB interfaces directly through Windows Plug-and-Play. USB Debugging can remain OFF. No ADB installation, daemon, RSA authorization or ADB command is used.

## Native USB connection

- Detect USB VID/PID, Windows device name, manufacturer string, device instance ID, PnP class and driver status where Windows exposes them.
- Detect MTP / Windows Portable Device interfaces when available.
- Windows device arrival/removal notifications trigger automatic rescans; periodic scanning remains as fallback.
- A USB data cable and a Windows-visible data interface are required. A charge-only cable or a phone exposing no data interface cannot be detected.
- Fastboot is optional and is used only when a phone is already in Fastboot mode.

Normal USB / MTP enumeration does not guarantee exact phone model, codename, chipset, Android version or build fingerprint. USB VID/PID is a hardware-interface hint, not proof of exact model or firmware compatibility.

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

| Protocol | Detection / analysis | Firmware writing |
|---|---|---|
| Native Windows USB / PnP | Available; no ADB required | Not a firmware writer |
| MTP / Portable Device | Available when Windows exposes it | Not a firmware writer |
| Fastboot | Optional read-only product queries and reboot when already in Fastboot mode | No generic partition flashing |
| Qualcomm EDL | USB 9008 and package-shape inspection | Not implemented; authorized Firehose required |
| MediaTek BROM / Preloader | USB hint and scatter / DA inspection | Not implemented; authorized Download Agent required |
| Samsung USB / Download Mode | USB interface and Odin package identification | Not implemented; OEM workflow required |
| TECNO / Infinix | Windows manufacturer / USB identity hints | No brand-wide writer |
| Android OTA | payload.bin / metadata identification | Not implemented |

Firmware writing remains disabled in v0.5.0. Proprietary OZIP/OFP decryption, OEM signature verification, loader authentication, region/carrier verification, anti-rollback and partition-map validation are not implemented.

## Application pages

- Overview: Native USB status and service engine catalog.
- Device Manager: USB inventory, VID/PID, manufacturer and PnP status.
- Firmware Center: Package inspection and compatibility evidence.
- Recovery Tools: Fastboot reboot only when already in Fastboot mode.
- USB Protocols: USB descriptor inspection and optional Fastboot read-only queries.
- Service Logs: Local session history.

## Safety

Use only on devices you own or are authorized to service. Firmware writes can erase data or damage devices. Future write-capable adapters must validate exact model/region, package provenance, signatures, partition mapping, OEM authorization, rollback constraints and recovery path.

The project does not implement FRP, account/activation-lock or screen-lock bypass; IMEI/serial alteration; or unauthorized bootloader/secure-boot circumvention.

## Build

Requirements: Windows 10/11 x64, .NET 8 SDK, and optional Fastboot executable.

\`\`\`powershell
dotnet publish src/MobileServicePro/MobileServicePro.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o artifacts/win-x64
\`\`\`
