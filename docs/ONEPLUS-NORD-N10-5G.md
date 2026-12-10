# OnePlus Nord N10 5G — servicing profile

## Target platform

- Device: OnePlus Nord N10 5G
- Qualcomm platform: Snapdragon 690 5G
- Device family / codename: `billie8`; carrier-specific T-Mobile family is commonly catalogued as `billie8t`
- Known model identifiers: `BE2025`, `BE2026`, `BE2028`, `BE2029`

The model identifiers are used to distinguish hardware/market variants. Public device catalogues commonly associate BE2025 with Metro, BE2026 with North America, BE2028 with T-Mobile, and BE2029 with Europe/Global. Treat these associations as a lookup hint only; confirm the actual carrier, sales region, and installed software before selecting firmware.

## Supported workflow in Mobile Service Pro

### Phase 1 — read-only identification

- Detect an authorized ADB device.
- Read Android manufacturer, model and product properties.
- Detect Fastboot enumeration and query the reported product.
- Recognize known Nord N10 identifiers and show a model-specific service warning.
- Detect the generic Qualcomm EDL USB identifier `VID_05C6&PID_9008` on Windows.
- Clearly label EDL as **Qualcomm 9008 detected — phone model not independently verified**.

### Phase 2 — package validation (planned)

Before any write operation, require:
- Exact BE model identifier and carrier / sales region
- Verified firmware provenance and archive integrity
- Correct OxygenOS branch and package format
- Compatible signed programmer / loader for the exact target
- Explicit data-loss warning and user confirmation
- Stable USB / power conditions and a documented recovery path

### Phase 3 — firmware recovery (not yet enabled)

The Nord N10 has Qualcomm EDL-based recovery paths documented by third-party servicing guides. EDL is distinct from ADB and Fastboot. A matching package and compatible authorized loader are required; an EDL USB connection by itself does not identify the handset or authorize flashing.

No firmware write action is enabled in the current build. The app must not select or flash a package based only on the product family name.

## Safety

- Never cross-flash BE2025 / BE2026 / BE2028 / BE2029 firmware based on guesswork.
- Do not treat a generic Qualcomm 9008 device as proof that it is a Nord N10.
- Do not use an unverified loader, modified MSM executable, or random firmware mirror.
- A full restore may erase all user data.
- If the exact variant cannot be established, stop before any write operation.

## References

- Device variant catalogue: https://khwang9883.github.io/MobileModels/brands/oneplus_en.html
- OnePlus Nord N10 5G EDL / MSM background: https://droidwin.com/unbrick-oneplus-nord-n10-5g-msm-download-tool/
