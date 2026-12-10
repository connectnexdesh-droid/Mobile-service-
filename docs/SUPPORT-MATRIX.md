# Android support matrix

The application uses separate protocol adapters. A device appearing over USB does not automatically mean that its firmware can be flashed safely.

| Mode / platform | Initial support | Notes |
|---|---|---|
| Android ADB | Phase 1 | Device discovery, authorization state, basic device properties, reboot actions |
| Android Fastboot | Phase 1 | Device discovery, product query, reboot action |
| AOSP / Pixel-style Fastboot packages | Planned | Package metadata and device compatibility checks before flashing |
| Custom ROM via Fastboot / recovery | Planned | Only for explicitly supported models and unlocked bootloaders |
| Samsung Download Mode | Not in Phase 1 | Requires a separately validated Samsung/OEM workflow and compatible official packages |
| Qualcomm EDL | Read-only detection in Phase 1 | Detects generic USB VID/PID 05C6:9008 on Windows; this does not identify the phone model. Firmware writing is not enabled and requires a separately validated OEM-authorized, signed programmer and exact package |
| MediaTek Download Mode | Not in Phase 1 | Requires a compatible, authorized Download Agent and verified firmware |
| FRP / account / activation-lock bypass | Not supported | Security-control bypasses are out of scope |

## Initial device target: OnePlus Nord N10 5G

The project now includes a read-only profile for the OnePlus Nord N10 5G (BE2025, BE2026, BE2028, BE2029; product family `billie8` / `billie8t`). The app can display the model profile when its ADB / Fastboot properties identify it. Qualcomm 9008 detection is generic and must never be treated as proof that the connected device is a Nord N10.

See [ONEPLUS-NORD-N10-5G.md](ONEPLUS-NORD-N10-5G.md) for the model-specific validation requirements. Flashing is not enabled yet.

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
