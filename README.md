# Mobile Service Pro — Universal Android Workstation

A modular Windows desktop workstation for Android device identification, USB protocol discovery, ADB / Fastboot diagnostics and future model-specific firmware servicing.

## Current release

**0.2.0 — Universal detection foundation**

The application is designed to cover multiple Android manufacturers through separate protocol adapters. It does not claim that every phone can be flashed with one universal method. ADB, Fastboot, Qualcomm EDL, MediaTek BROM / Preloader, Samsung Download Mode and Unisoc download interfaces use different protocols, firmware formats and authorization requirements.

## Current capabilities

- Windows 10 / 11 x64 desktop application
- Automatic official Google Android Platform-Tools setup on first launch
- ADB device discovery and basic Android property reading
- Fastboot device discovery and product query
- Reboot to system, bootloader and recovery where the connected mode permits
- Windows USB hardware interface scan
- Qualcomm 9008 EDL candidate detection
- MediaTek USB, Samsung USB, Unisoc / Spreadtrum and Huawei USB interface hints
- Protocol engine status catalog
- OnePlus Nord N10 5G read-only device profile
- Operation console and periodic device scan

## Manufacturer coverage

The universal design can add device profiles and protocol adapters for Samsung, Xiaomi / Redmi / POCO, OnePlus, OPPO, Vivo / iQOO, Realme, Motorola, Google Pixel, Nokia, Tecno, Infinix, itel, Huawei, Honor, ASUS, Sony and other Android manufacturers.

**Brand recognition is not the same as firmware support.** A manufacturer may use multiple chipsets and service protocols across different models. Each firmware-writing workflow must be validated against the exact model, regional / carrier variant, partition map and authorized loader.

## Protocol roadmap

| Protocol / service mode | Current status |
|---|---|
| ADB | Available: discovery, properties, supported reboot actions |
| Fastboot | Available: discovery, product query, reboot |
| Qualcomm EDL (9008) | Read-only USB detection; no firmware writer |
| MediaTek BROM / Preloader | USB vendor hint only; no Download Agent or writer |
| Samsung Download Mode | Samsung USB interface hint only; no Odin/Heimdall writer |
| Unisoc / Spreadtrum | USB interface hint only; no download writer |
| Huawei / HiSilicon | USB interface hint only; no proprietary service writer |
| Stock firmware / custom ROM | Not enabled globally; future device-specific validation modules |

## Safety and authorization

Use the software only on devices you own or are explicitly authorized to service. Firmware writes can erase data or permanently damage a device if the model, package, partition map or loader is wrong.

Before enabling a firmware writer, a protocol adapter must validate:
- Exact model and regional / carrier variant
- Firmware provenance, package integrity and signatures where applicable
- Device mode, bootloader state and rollback constraints
- Partition map and image-to-partition mapping
- Required OEM-authorized signed loader / Download Agent
- Battery, cable and connection stability
- Data-loss consequences and a documented recovery path
- Explicit user confirmation

This project will not implement FRP, Google-account, activation-lock, screen-lock or other security-control bypasses; IMEI / serial alteration; or unauthorized bootloader / secure-boot circumvention. Official OEM-supported recovery and unlock procedures may be documented where appropriate.

## Build

Requirements:
- Windows 10 / 11 x64
- .NET 8 SDK
- Internet connection on first launch to retrieve official Google Android Platform-Tools, or manually installed ADB / Fastboot tools

Open `src/MobileServicePro/MobileServicePro.csproj` in Visual Studio 2022 or build with:

```powershell
dotnet publish src/MobileServicePro/MobileServicePro.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o artifacts/win-x64
```

On first launch, the application attempts to download the official Google Android SDK Platform-Tools over HTTPS and install them under `%LOCALAPPDATA%\\MobileServicePro\\platform-tools`.

## Documentation

- [Android protocol support matrix](docs/SUPPORT-MATRIX.md)
- [OnePlus Nord N10 5G profile](docs/ONEPLUS-NORD-N10-5G.md)

## License

License and third-party notices will be added before public distribution.
