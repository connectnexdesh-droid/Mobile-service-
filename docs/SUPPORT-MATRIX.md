# Android support matrix

The application uses separate protocol adapters. A device appearing over USB does not automatically mean that its firmware can be flashed safely.

| Mode / platform | Initial support | Notes |
|---|---|---|
| Android ADB | Phase 1 | Device discovery, authorization state, basic device properties, reboot actions |
| Android Fastboot | Phase 1 | Device discovery, product query, reboot action |
| AOSP / Pixel-style Fastboot packages | Planned | Package metadata and device compatibility checks before flashing |
| Custom ROM via Fastboot / recovery | Planned | Only for explicitly supported models and unlocked bootloaders |
| Samsung Download Mode | Not in Phase 1 | Requires a separately validated Samsung/OEM workflow and compatible official packages |
| Qualcomm EDL | Not in Phase 1 | Requires the correct OEM-authorized, signed programmer and device-specific package |
| MediaTek Download Mode | Not in Phase 1 | Requires a compatible, authorized Download Agent and verified firmware |
| FRP / account / activation-lock bypass | Not supported | Security-control bypasses are out of scope |

## Before a firmware operation is enabled

A future flashing module must verify at least:
- Exact model and regional / carrier variant
- Firmware package identity and integrity
- Required device mode and bootloader state
- Partition map and image-to-partition mapping
- Battery and connection stability
- Whether the operation erases user data
- Recovery path and explicit user confirmation

Unsupported combinations must be blocked with a clear explanation rather than guessed.
