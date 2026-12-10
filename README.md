# Mobile Service Pro

A Windows desktop service workstation for authorized Android device diagnostics, ADB/Fastboot workflows, firmware servicing, and recovery.

## Project status

**Phase 1 — foundation in progress.** The first build establishes the Windows desktop shell and Android Platform Tools integration. Firmware workflows will be added in staged, device-specific modules after the supported device families and official firmware formats are validated.

## Planned modules

- USB device discovery and device information
- ADB and Fastboot diagnostics and command workflows
- Reboot to system, recovery, and bootloader
- Firmware package inspection and compatibility checks
- Guided stock firmware installation and recovery workflows
- Custom ROM installation for supported, bootloader-unlocked devices
- Operation logs, progress reporting, and service reports
- OEM-specific adapters where official, authorized protocols and signed loaders are available
- Initial device profile: OnePlus Nord N10 5G (read-only ADB/Fastboot identification and Qualcomm 9008 EDL detection)

## Important compatibility note

There is no single universal Android flashing protocol. Google Pixel/AOSP-style Fastboot packages, Samsung Download Mode, Qualcomm EDL, and MediaTek download-agent workflows differ substantially. Each requires a separately validated adapter and compatible firmware. The application will identify unsupported modes rather than pretending that one flashing method works for every phone.

## Safety and authorization

Use this software only on devices you own or are explicitly authorized to service. Flashing can erase user data or permanently damage a device if the firmware or partition layout is wrong. Verify the exact model, regional variant, bootloader state, battery level, and firmware source before proceeding.

This project will not implement FRP, Google-account, activation-lock, screen-lock, or other security-control bypasses; IMEI/serial alteration; or unauthorized bootloader/secure-boot circumvention. Official OEM-supported recovery and unlock procedures may be documented where appropriate.

## Build

Requirements:
- Windows 10/11 x64
- .NET 8 SDK
- Android SDK Platform-Tools (ADB and Fastboot)

Open `src/MobileServicePro/MobileServicePro.csproj` in Visual Studio 2022 or build with:

```powershell
dotnet publish src/MobileServicePro/MobileServicePro.csproj -c Release -r win-x64 --self-contained true
```

On first launch, the application attempts to download the official Google Android SDK Platform-Tools over HTTPS and install them under `%LOCALAPPDATA%\\MobileServicePro\\platform-tools`. If the PC is offline or the download is blocked, place the official `adb.exe`, `fastboot.exe`, and their companion DLLs in a `platform-tools` folder beside the application, or add Platform-Tools to PATH.

## License

License and third-party notices will be added before public distribution.
