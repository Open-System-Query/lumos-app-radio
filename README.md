# LUMOS-App-Radio

FM radio tuner application for [LUMOS](https://github.com/Open-System-Query/LUMOS).

[![License: GPL-3.0-only](https://img.shields.io/badge/License-GPL--3.0--only-blue.svg)](LICENSE)

<p>
  <img src="docs/media/preview.png" alt="LUMOS Radio" width="280" />
</p>

---

## Features

- Interactive FM tuning dial with station seek, saved favorites, RDS metadata readout, and wired headset antenna detection.
- Routes playback through the active system audio output device (Headphones, Speaker, Bluetooth, or USB).
- Drives the FM Radio live tile on Start.

## Manifest

| Field | Value |
| --- | --- |
| **App ID** | `radio` |
| **Category** | Media |
| **Permissions** | `hardware.fm_radio`, `hardware.audio` |
| **SDK Services** | `FmRadio`, `System` |

## Storage

- `/data/lumos/fm_favorites.cfg`: saved FM station presets

## Building

Built independently against `LUMOS.Sdk` and packaged as a `.lumos` app:

```sh
# Standalone check
dotnet build Source/LUMOS.App.Radio/LUMOS.App.Radio.csproj -c Release

# Package and install over USB
ldb pack . ./radio.lumos
ldb install ./radio.lumos
```

## License

GPL-3.0-only. See [LICENSE](LICENSE).
