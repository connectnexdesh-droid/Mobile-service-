# Android protocol support matrix

Mobile Service Pro uses a multi-protocol design. Android manufacturers do not share one universal firmware flashing protocol. A USB vendor ID or a model name alone is never enough to authorize a firmware write.

## Current protocol status

| Protocol / interface | Current status | What the application does |
|---|---|---|
| ADB | Available | Lists authorized / unauthorized devices, reads basic Android properties and offers supported reboot actions |
| Fastboot | Available | Lists devices, queries product and supports reboot |
| Qualcomm EDL | Read-only detection | Detects USB VID/PID 05C6:9008; does not identify the handset or provide a programmer |
| MediaTek BROM / Preloader | Detection hint | Recognizes MediaTek USB vendor interfaces; does not prove active BROM / Preloader mode and does not include a Download Agent |
| Samsung Download Mode | Detection hint | Recognizes Samsung USB interfaces; does not prove Download Mode and does not include an Odin / Heimdall flashing workflow |
| Unisoc / Spreadtrum | Detection hint | Recognizes common USB vendor / device names; does not implement a download protocol |
| Huawei / HiSilicon | USB identification hint | Recognizes Huawei USB interfaces; no proprietary service protocol is implemented |
| Fastboot firmware packages | Not enabled for writing | Package parsing and exact product / partition compatibility validation are required first |
| Custom ROM / recovery packages | Not enabled for writing | Requires exact model support, bootloader state and package-specific installation instructions |

## Manufacturer profiles

The architecture can host profiles for Samsung, Xiaomi / Redmi / POCO, OnePlus, OPPO, Vivo / iQOO, Realme, Motorola, Google Pixel, Nokia, Tecno, Infinix, itel, Huawei, Honor, ASUS, Sony and other Android manufacturers.

A profile identifies model-specific facts; it does not imply that every servicing operation is supported.

## Current device profile

The OnePlus Nord N10 5G read-only profile recognizes reported identifiers for BE2025, BE2026, BE2028 and BE2029 and the billie8 / billie8t product family. Treat catalogue mappings as hints only. Verify the actual carrier, sales region and installed software.

See [ONEPLUS-NORD-N10-5G.md](ONEPLUS-NORD-N10-5G.md).

## Requirements before enabling any firmware writer

- Exact model number, hardware revision and regional / carrier variant
- Verified firmware source, package integrity and signature status
- Correct firmware branch and anti-rollback compatibility
- Device mode and bootloader / OEM authorization state
- Exact partition layout and image mapping
- Correct OEM-authorized signed programmer / Download Agent when required
- Stable USB connection and sufficient battery
- Clear warning about data erasure and possible device damage
- Documented recovery path and explicit confirmation

Unsupported combinations must be blocked with a clear explanation rather than guessed.

## Out of scope

FRP / account / activation-lock / screen-lock bypass, IMEI or serial alteration, and unauthorized secure-boot or bootloader circumvention are not supported.
