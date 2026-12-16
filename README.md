<p align="center">
  <img src="docs/logo.png" width="128" alt="Ördek Dock logo">
</p>

<h1 align="center">Ördek Dock</h1>

<p align="center">
  A macOS-style dock and dynamic island for Windows 10/11
</p>

<p align="center">
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?logo=windows&logoColor=white" alt="Platform">
  <img src="https://img.shields.io/badge/.NET%20Framework-4.8-512BD4" alt=".NET Framework 4.8">
  <img src="https://img.shields.io/badge/license-MIT-2ea44f" alt="MIT license">
  <img src="https://img.shields.io/badge/languages-T%C3%BCrk%C3%A7e%20%7C%20English-orange" alt="Türkçe | English">
</p>

<p align="center">
  <b>English</b> · <a href="README.tr.md">🇹🇷 Türkçe</a>
</p>

---

## Screenshots

<p align="center">
  <img src="docs/dock-autohide.gif" width="880" alt="A maximized window covers the dock: the dock slides away, a thin line stays, and the mouse at the bottom edge brings it back"><br>
  <sub>Maximized windows reach the bottom of the screen; the dock steps aside and leaves a thin line</sub>
</p>

<table>
  <tr>
    <td align="center"><img src="docs/island-music.png" alt="Music panel"><br><sub>Island – now playing</sub></td>
    <td align="center"><img src="docs/island-control.png" alt="Control Center panel"><br><sub>Island – Control Center</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/island-calendar.png" alt="Calendar panel"><br><sub>Island – calendar</sub></td>
    <td align="center"><img src="docs/dock.png" alt="Dock"><br><sub>The dock</sub></td>
  </tr>
  <tr>
    <td align="center" colspan="2"><img src="docs/volume-bar.png" alt="Volume bar"><br><sub>Volume bar in the dock's theme</sub></td>
  </tr>
</table>

<p align="center">
  <img src="docs/settings.png" width="720" alt="Settings window"><br>
  <sub>Settings</sub>
</p>

## Features

**🧲 Dock**
- Pinned apps and open windows, including CMD, File Explorer and separate Chrome windows
- Icon magnification on hover with spring animations, drag to reorder
- Live window previews (DWM thumbnails)
- Auto-hide; always hidden in full-screen games
- Maximized windows reach the bottom of the screen: the dock slides away and leaves a thin line; move the mouse to the bottom edge to bring it back
- Color, opacity, size, corner radius and border settings, plus a full-width "taskbar" mode
- Optionally hides the Windows taskbar, which comes back automatically when the dock closes

**🕒 Right side**
- Clock and date (12/24 h, optional seconds)
- Weather from Open-Meteo with city search, optional CPU/GPU temperature
- Volume and brightness buttons
- A "^" panel with hidden tray icons, Wi-Fi, Bluetooth, battery and a sound output picker (speakers, headphones…)

**🏝️ Dynamic island**
- Sits at the top center of the screen in a notch style: the small state shows weather, clock and battery
- Expands on hover; switch panels with the mouse wheel or the page dots:
  - **Music**: now playing, cover art, progress, play/pause/next/previous through Windows media controls
  - **Control Center**: Wi-Fi and Bluetooth toggles, volume and brightness sliders
  - **Calendar**: Monday-first month view
  - **Info**: large clock and date, weather, temperatures, battery state
- Short notifications for song changes, charger plugged/unplugged, low battery and audio output changes
- Can shrink to a thin line over maximized windows

**🔊 On-screen bars**
- Volume and brightness bar in the dock's theme; can hide Windows' own flyout

**📱 Works with Ördek Live Wallpaper and PhoneBox**
- When the wallpaper of [Ördek Live Wallpaper](https://github.com/furkan2kilic-debug/ordek-live-wallpaper) changes, the dock sends it to the **PhoneBox** phone screen (Settings → PhoneBox), so the phone matches the desktop. Details are in that repo's [PhoneBox section](https://github.com/furkan2kilic-debug/ordek-live-wallpaper#phonebox-sync).

## Install

1. Download **`OrdekDock-v2.0.2-win-x64.zip`** from the [latest release](https://github.com/furkan2kilic-debug/ordek-dock/releases/latest).
2. Extract it to a folder of your choice (for example `Documents\Ordek Dock`). Settings are saved in that folder.
3. Run `OrdekDock.exe`. On first run the dock pins the browsers it finds; add more apps by dragging shortcuts onto it.

Requires Windows 10 or 11 (.NET Framework 4.8 is already part of Windows). The exe isn't code-signed, so Windows SmartScreen may warn on first run: click **More info → Run anyway**.

To start with Windows, right-click the dock and tick **Start when the computer starts**.

## Build from source

Ördek Dock is written in C# 5 (WPF, .NET Framework 4.8) and is built with the compiler that ships with Windows (`csc.exe`). No Visual Studio or SDK is needed.

```powershell
git clone https://github.com/furkan2kilic-debug/ordek-dock.git
cd ordek-dock
powershell -ExecutionPolicy Bypass -File derle.ps1
.\OrdekDock.exe
```

The build script also generates `Dil.cs` from `sozluk.tsv`.

## Usage

- **Settings**: click the gear on the right side of the dock, or right-click the dock → **Dock settings…**
- **Add an app**: drag a shortcut onto the dock, or right-click → **Add app…**
- **Self-test**: `OrdekDock.exe --test-ada <prefix>` opens a separate test instance, walks through the island states and writes a report plus screenshots.

## Language

Turkish and English are built in. Change it under **Settings → System → Language**; **Automatic** follows the Windows display language. The change applies after a restart (there is a button for that).

All UI text is written in Turkish in the source and wrapped in `L.T("...")`. Translations live in `sozluk.tsv`, one `Turkish<TAB>English` line per text: adding a line is all it takes to translate a new string.

## Privacy

- No telemetry, no account, no ads.
- The only network requests go to [Open-Meteo](https://open-meteo.com) for the weather and city search.
- Settings stay in `ayarlar.json` and `dock.json` next to the exe.

## Acknowledgements

The look of the dynamic island is inspired by [Nectar](https://github.com/kua8/Nectar). No Nectar code is used; Ördek Dock was written from scratch.

Weather data by [Open-Meteo](https://open-meteo.com).

Thanks to **PhoneBox** for the phone screen the wallpaper is synced to. This project is not affiliated with PhoneBox or Nectar.

## License

[MIT](LICENSE)
