# Mobile Service Pro — Universal Android Workstation

A Windows desktop application for multi-brand Android device identification, USB protocol discovery, ADB / Fastboot diagnostics and future model-specific firmware servicing.

## Current release

**0.3.0 — Functional navigation and advanced device identification**

### Functional sidebar pages

- **Overview:** USB / ADB / Fastboot status, protocol catalog and operation console.
- **Device Manager:** Connected-device table, automatic brand/model hints and advanced Android properties.
- **Firmware Center:** Local firmware-file inspection and SHA-256 calculation. This is not a signature or compatibility verification and does not flash the device.
- **Recovery Tools:** Mode-aware reboot to system, bootloader and recovery where supported.
- **ADB / Fastboot:** Fixed, read-only property checks. No unrestricted shell terminal.
- **Service Logs:** Live session log viewer and clear action.

### Device information

For authorized ADB devices, the application reads reported Android properties including:
- Manufacturer, brand, model and product/codename
- Board and hardware identifiers
- Android release and API level
- Build ID and build fingerprint
- Android security patch level
- CPU ABI, bootloader and baseband strings

Brand recognition includes common identifiers for Samsung, Xiaomi / Redmi / POCO, OnePlus, OPPO, vivo / iQOO, realme, Google Pixel, Motorola, Huawei, HONOR, TECNO, Infinix, itel, Nokia / HMD, ASUS and Sony.

**Recognition uses properties reported by Android. It is not independent hardware attestation and does not establish firmware compatibility.** Fastboot-only devices may report fewer details.

## Universal protocol design

Different manufacturers and chipsets use different service protocols. The application does not claim that every Android device can be flashed using one universal method.

| Protocol / service mode | Current status |
|---|---|
| ADB | Device discovery, advanced properties, supported reboot actions and read-only checks |
| Fastboot | Device discovery, product query, reboot and read-only checks |
| Qualcomm EDL (9008) | Read-only USB detection; no programmer or firmware writer |
| MediaTek BROM / Preloader | USB vendor detection hint only; no Download Agent or firmware writer |
| Samsung Download Mode | Samsung USB interface hint only; no Odin / Heimdall writer |
| Unisoc / Spreadtrum | USB interface hint only; no download writer |
| Huawei / HiSilicon | USB identification hint only; no proprietary service writer |
| Firmware / custom ROM | File inspection and SHA-256 only; no flashing |

## Safety and authorization

Use the application only on devices you own or are authorized to service. Firmware writes can erase data or permanently damage a device if the model, region, package, partition map or loader is wrong.

Before any future firmware writer is enabled, a protocol adapter must validate exact model and region, firmware provenance and integrity, signatures where applicable, partition mapping, OEM authorization, rollback constraints, connection stability, data-loss consequences and a documented recovery path.

This project will not implement FRP, Google-account, activation-lock or screen-lock bypass; IMEI / serial alteration; or unauthorized bootloader / secure-boot circumvention. Official OEM-supported recovery procedures may be documented where appropriate.

## Build

Requirements:
- Windows 10 / 11 x64
- .NET 8 SDK
- Internet connection on first launch to retrieve official Google Android Platform-Tools, or manually installed ADB / Fastboot tools

Build:

```powershell
dotnet publish src/MobileServicePro/MobileServicePro.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o artifacts/win-x64
```

On first launch, the application attempts to download official Google Android SDK Platform-Tools over HTTPS and install them under `%LOCALAPPDATA%\\MobileServicePro\\platform-tools`.

## Documentation

- [Android protocol support matrix](docs/SUPPORT-MATRIX.md)
- [OnePlus Nord N10 5G profile](docs/ONEPLUS-NORD-N10-5G.md)

## License

License and third-party notices will be added before public distribution.
