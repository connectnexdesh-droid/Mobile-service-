# Android protocol and firmware support matrix — v0.6.0

## Native USB and MTP (ADB-free)

| Feature | Status | Notes |
|---|---|---|
| Windows USB Plug-and-Play scan | Available | No ADB or USB Debugging required |
| USB VID/PID | Available where exposed | Identifies interface, not exact handset model |
| Manufacturer / friendly name | Available where exposed | Windows/OEM descriptor data |
| WPD/MTP device enumeration | Available | Uses Windows Portable Devices API |
| WPD/MTP connection | Available | Opens a real IPortableDevice session |
| MTP access level | Read-only | Requests GENERIC_READ; no device writes |
| Automatic MTP connection | Available | Auto-connects one exposed MTP device; manual selection for multiple |
| Arrival / removal notification | Available | Windows device-change events trigger a rescan |
| Fallback scan | Available | Periodic scan remains active |
| Exact handset model in normal USB/MTP mode | Not guaranteed | Standard descriptors may not expose it |
| Android properties / build fingerprint | Not available without a supported protocol | No ADB property queries are made |
| Fastboot | Optional | Used only when already in Fastboot mode |
| ADB | Disabled / not used | No binary download, daemon, command or RSA authorization |

A USB data cable is required. Unlock the phone and select File Transfer (MTP) if the device prompts for a USB mode. If Windows does not expose a WPD device, the application cannot open an MTP session.

MTP provides portable-device access. It does not provide Android root access, private application data, bootloader access, system partitions or firmware writing.

## Protocol modules

### Qualcomm EDL
- USB 05C6:9008 interface detection.
- ZIP package-shape detection for rawprogram XML, patch XML and Firehose programmer filename.
- No programmer is bundled; no EDL write command is issued.

### MediaTek BROM / Preloader
- USB 0E8D vendor interface hint.
- Scatter and Download Agent filename inspection.
- VID/PID alone does not prove BROM vs Preloader mode.
- No Download Agent or write command is enabled.

### Samsung USB / Download Mode
- Samsung USB VID 04E8 hint; this alone does not prove Download Mode.
- Odin-style AP / BL / CP / CSC package identification.
- No Odin / Heimdall writer is enabled.

### TECNO / Infinix
- Manufacturer / brand hints from Windows descriptors where supplied.
- USB chipset and package hints may identify a MediaTek or Qualcomm workflow candidate.
- No brand-wide writer is enabled.

## Compatibility result semantics

- **POTENTIAL MODEL MATCH:** exact identifier evidence appears in package metadata and a device product/model identifier is available. Not a compatibility approval.
- **POTENTIAL DEVICE MISMATCH:** package identifiers conflict with identifiers reported by the selected device.
- **UNVERIFIED:** normal USB descriptors do not expose an exact model/codename or evidence is insufficient.
- **NOT CHECKED:** package or device is missing.

Region, carrier, OEM signature, partition map, anti-rollback and authorized loader are not verified. Firmware writing remains disabled.
