<div align="center">
  <img src="docs/icon.png" width="64" alt="">
  <h1>Tracker Battery Monitor</h1>
  <p>Lightweight battery monitor for SteamVR trackers and controllers, in VR or while charging.</p>
  <img src="docs/screenshot.png" width="612" alt="Main window showing battery, time left and time to full for four trackers and two controllers">
</div>

## Features

- Battery level, remaining playtime and time to full for every device
- Works with SteamVR closed: reads trackers directly over USB while they charge
- Measures real playtime and charging time per device
- Battery condition, type and capacity, manufacturer date, firmware and charging limits
- Optional notification when all trackers are charged
- Portable: a single `.exe`, no installer, no network access

## Requirements

- Windows 10 or 11 (64-bit)
- SteamVR installed (it doesn't need to be running)

## Installation

1. Download `TrackerBatteryMonitor.exe` from the [latest release](../../releases/latest).
2. Put it in its own folder and run it.

Settings are stored in `TrackerBatteryMonitor.json` next to the executable. To update, replace the `.exe` and keep the `.json`.

> [!NOTE]
> The executable isn't signed, so Windows SmartScreen may show a warning on first launch.

## Usage

- Plug your trackers into the PC or start SteamVR. Devices are added to the list once they've been detected.
- Click a device for its details, its name to rename it, or its icon to change it. For unrecognised devices, the icon also sets the expected battery life.
- Keep the app open before and after playing, and while charging, to let it measure real times.
- Values marked with `~` are estimates.

## Supported devices

| Device | Status |
| --- | --- |
| VIVE Tracker 3.0 | Supported |
| Valve Index controllers | Supported, estimated while SteamVR is closed |
| VIVE Tracker 1.0 / 2.0, VIVE Ultimate Tracker, Tundra Tracker | Untested |
| SlimeVR, HaritoraX, PICO Motion Tracker | Untested |
| VIVE Wand, Steam Frame, Quest Touch controllers | Untested |

Untested devices only show up if they report their battery to SteamVR. If you have one, feel free to [open an issue](../../issues) and say how it went.

## How it works

With SteamVR closed, the app queries plugged-in trackers through the `lighthouse_console` tool that ships with SteamVR. While SteamVR is running, it reads battery levels through the OpenVR API. It only reads and never writes to your devices.

## Acknowledgements

- [Geist](https://github.com/vercel/geist-font) by Vercel, licensed under the SIL Open Font License 1.1

Not affiliated with Valve, HTC or any other manufacturer mentioned here.
