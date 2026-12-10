# Mobile Service Pro — Universal Android Workstation

A Windows desktop application for multi-brand Android device identification, USB protocol discovery, firmware package inspection and conservative model-evidence matching.

## Current release

**0.4.0 — Firmware analysis and compatibility evidence**

### Firmware Center

- Local firmware file selection
- SHA-256 calculation
- ZIP archive entry inspection without extracting files
- Qualcomm EDL package-shape detection (rawprogram / patch XML and Firehose filename hints)
- MediaTek SP Flash package-shape detection (scatter and Download Agent filename hints)
- Samsung Odin archive identification (AP / BL / CP / CSC entry names and TAR.MD5 extension)
- Android OTA payload and metadata identification
- Unisoc PAC package identification
- TECNO / Infinix brand and model recognition from Android-reported properties
- Device selection and exact model / product / codename token evidence matching
- Explicit compatibility warnings for region, signature, partition map, rollback and authorized loaders
- Inspection progress, failure logging and safe blocked state

**Important:** A “potential model match” is only evidence that an identifier appears in the package name or inspected metadata. It is not proof that firmware is compatible or authentic.

### Current protocol capability

| Protocol | Detection / analysis | Firmware writing |
|---|---|---|
| ADB | Device discovery and Android properties | Not a firmware writer |
| Fastboot | Device discovery and read-only queries | No generic partition flashing exposed in this release |
| Qualcomm EDL | USB 9008 detection and ZIP package-shape inspection | Not implemented; requires device-authorized Firehose programmer |
| MediaTek SP Flash | MediaTek USB hint and scatter / DA package-shape inspection | Not implemented; requires chipset-specific authorized Download Agent |
| Samsung Download Mode | Samsung USB interface hint and Odin package identification | Not implemented; requires a verified Samsung-supported flashing workflow |
| TECNO / Infinix | Brand/model hints from Android properties; chipset/package hints | No brand-wide writer; exact model-specific support required |
| Android OTA | payload.bin and OTA metadata identification | Not implemented |

### Firmware validation limits

The application does not extract or decrypt proprietary OZIP / OFP containers, verify OEM cryptographic signatures, authenticate loaders, prove region/carrier compatibility, validate anti-rollback state or guarantee partition mapping. TAR-family packages are identified by extension in this release; their internal contents are not parsed.

A package inspection or candidate model match must never be treated as authorization to flash. Firmware writing remains disabled in v0.4.0.

## Other application pages

- **Overview:** USB / ADB / Fastboot status and service engine catalog.
- **Device Manager:** Connected-device inventory, automatic brand/model hints and advanced Android properties.
- **Recovery Tools:** Mode-aware reboot to system, bootloader and recovery where supported.
- **ADB / Fastboot:** Fixed, read-only protocol checks.
- **Service Logs:** Local session history.

## Safety and authorization

Use the application only on devices you own or are authorized to service. Firmware writes can erase data or permanently damage a device if the model, region, package, partition map or loader is wrong.

Any future write-capable adapter must validate exact model and regional/carrier variant, package provenance and cryptographic signature where applicable, partition mapping, OEM authorization, rollback constraints, connection stability, data-loss consequences and a documented recovery path.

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

## Documentation

- [Android protocol support matrix](docs/SUPPORT-MATRIX.md)
- [Firmware engine status and validation limits](docs/V0.4-FIRMWARE-ENGINE-STATUS.md)
- [OnePlus Nord N10 5G profile](docs/ONEPLUS-NORD-N10-5G.md)
