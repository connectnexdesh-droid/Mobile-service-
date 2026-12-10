# Android protocol and firmware support matrix — v0.4.0

## Firmware Center

| Feature | Status | Notes |
|---|---|---|
| Local package selection | Available | Selects local firmware files |
| SHA-256 | Available | Identifies the selected file; does not verify authenticity |
| ZIP archive inspection | Available | Lists up to 500 entry names; does not extract files |
| Qualcomm package detection | Candidate detection | Looks for rawprogram XML, patch XML and Firehose filename hints |
| MediaTek package detection | Candidate detection | Looks for scatter and Download Agent filename hints |
| Samsung package identification | Candidate detection | Recognizes AP/BL/CP/CSC-style names and TAR.MD5 extension |
| Android OTA | Candidate detection | Recognizes payload.bin and selected OTA metadata |
| Unisoc | Extension hint | Recognizes PAC package extension |
| OZIP / OFP | Proprietary identification | Does not decrypt or unpack |
| Model matching | Evidence-only | Exact model/product/codename tokens in filename or inspected metadata |
| Region / carrier check | Not implemented | Must be verified against authoritative model-specific firmware data |
| Signature verification | Not implemented | No OEM cryptographic verification |
| Partition mapping validation | Not implemented | No write authorization |
| Flash progress | Not available | No flash writer is enabled |
| Error handling | Available for inspection | Failures are logged; no automatic flash retry |

## Protocol modules

### Qualcomm EDL
- USB 05C6:9008 interface detection.
- ZIP package-shape detection for rawprogram XML, patch XML and Firehose programmer filename.
- No programmer is bundled or loaded.
- No EDL write command is issued.

### MediaTek SP Flash
- USB 0E8D vendor interface hint.
- ZIP package-shape detection for scatter and Download Agent filename.
- No Download Agent is bundled or loaded.
- No BROM / Preloader write command is issued.

### Samsung Download Mode
- Samsung USB vendor interface hint (VID 04E8); this alone does not prove Download Mode.
- Odin-style AP / BL / CP / CSC package name identification and TAR.MD5 extension hint.
- No Odin / Heimdall integration is enabled.
- No Download Mode write command is issued.

### TECNO / Infinix
- Manufacturer / brand / model identification from Android-reported properties.
- Chipset and package hints may identify a MediaTek or Qualcomm workflow candidate.
- TECNO / Infinix are brands, not one chipset or one universal flash protocol.
- No brand-wide writer is enabled.

## Compatibility result semantics

- **POTENTIAL MODEL MATCH:** one or more exact identifiers appear in package filename or inspected metadata. This is not a compatibility approval.
- **POTENTIAL DEVICE MISMATCH:** package-declared identifiers do not match identifiers reported by the selected device.
- **UNVERIFIED:** insufficient exact model evidence.
- **NOT CHECKED:** package or device is missing.

All results keep firmware writing disabled. Region, carrier, OEM signature, partition map, anti-rollback and authorized loader are not verified in this release.
