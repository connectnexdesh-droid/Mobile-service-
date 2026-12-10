# Android protocol support matrix

## Version 0.3.0

| Area | Current status |
|---|---|
| Sidebar navigation | Functional: Overview, Device Manager, Firmware Center, Recovery Tools, ADB / Fastboot, Service Logs |
| Device Manager | Live ADB / Fastboot list, model/brand hints, advanced reported Android properties |
| Firmware Center | Local file selection, file size and SHA-256 fingerprint; no signature or compatibility verification |
| Recovery Tools | ADB / Fastboot reboot actions where supported |
| ADB / Fastboot | Fixed read-only property and product checks |
| Service Logs | Live in-memory session log and clear |
| Qualcomm EDL | Read-only USB 9008 detection |
| MediaTek | USB VID hint only |
| Samsung | USB vendor interface hint only |
| Unisoc | USB interface hint only |
| Huawei | USB interface hint only |

## Automatic recognition

ADB-authorized devices may report manufacturer, brand, model, product/codename, board, hardware, Android release, API level, build ID, security patch, CPU ABI, bootloader, baseband and build fingerprint.

Brand recognition is property-based. Properties can be absent, vendor-modified or spoofed. A model recognition result is not independent proof of hardware identity.

Fastboot-only devices generally expose fewer properties. The app does not attempt to unlock the bootloader or bypass OEM authorization.

## Firmware writing

No firmware-writing workflow is enabled in this release. Before a write operation can be implemented, the corresponding protocol adapter must verify the exact model and regional/carrier variant, package source and integrity, signature status where applicable, partition layout, OEM-authorized loader, anti-rollback state, data-loss implications and recovery path.

Unsupported device/package combinations must be blocked rather than guessed.
