# System requirements

Publisher: **Chezburber Studios**  
Support: **chezburbermerch@gmail.com**

## Server computer

Carribrary Server runs on one computer that stays on and awake while people use the library.

| Platform | Package | Notes |
|---|---|---|
| Windows 10 or 11, 64-bit | `Carribrary-Setup-2.0.68-preview.exe` | Primary package. Package built; installed acceptance is outstanding. Installs its own .NET runtime. |
| Intel/AMD Linux desktop | `Carribrary-Linux-x86_64-2.0.68-preview.flatpak` | Needs Flatpak support and a desktop session. |
| Raspberry Pi 4 or 5 | `Carribrary-Pi-ARM64-2.0.68-preview.deb` | Needs 64-bit Raspberry Pi OS. Do not install on an Intel/AMD computer. |

The server needs:

- A 64-bit operating system.
- Disk space for the library, automatic snapshots and complete backups. Keep several backups off the computer.
- A local network connection for phones and tablets.
- A router you can configure for access away from home. This is optional.

You do not need Node.js, a separate database server, a .NET runtime, ChatGPT hosting, Tailscale or a Google API key for a normal install.

## Browsers

Use a current version of Chrome, Edge, Firefox or Safari. The librarian dashboard and borrower pages are served by your server. Browser apps need a reachable server and do not keep a full offline library.

## Android companion

| Item | Requirement |
|---|---|
| Android version | Android 10 (API 29) or newer |
| Download size | About 50 MB. Installed size is larger. |
| Network | A reachable Carribrary Server |
| Camera | Optional. Needed for barcode and QR scanning. Manual entry always works. |
| Google Play services | The scanner model is inside the app. The app is built to work without Google Play services. A Fire tablet test is still required. |

The app is one APK for arm64, armv7, x86 and x86_64 devices. On a tablet the app uses the phone layout with a bottom navigation bar. It fills the screen but has no separate tablet layout.

## Amazon Fire tablets

| Item | Requirement |
|---|---|
| Fire OS | Fire OS 8 (Android 11 / API 30) or newer |
| Fire OS 7 tablets (2019–2021) | Not supported. They use API 28, below the app minimum. |
| Fire TV and Fire TV Stick | Not supported |

The APK declares a rear camera and a touchscreen as required. All Fire tablets have both. Fire TV devices have neither, so Amazon filters the app off those devices.

## iPhone and browser companion

The iPhone librarian app is the server's `/companion/` page installed to the Home Screen from Safari. It needs a public HTTPS address. The separate native Swift project is not verified without a Mac and Xcode and is not the normal install path.

## What has been tested

| Area | Status |
|---|---|
| Windows server package build | 2.0.68-preview package built 27 December 2026. Installed acceptance is outstanding. |
| Android companion | 2.0.68-preview signed preview APK built (version code 20068). Device checks are recorded for 2.0.67-preview on a Samsung SM-S947U only; no 2.0.68 device check is recorded. |
| Android on a Fire tablet | Not tested. |
| Fire TV | Not tested and not targeted. |
| Physical Raspberry Pi | 2.0.68-preview package built. Physical acceptance is still outstanding. |
| Linux desktop Flatpak | 2.0.68-preview package built. Physical acceptance is still outstanding. |
| iPhone PWA | Served by the server. Not part of the 2.0.65 validation record. |
| 2.0.68 validation | No 2.0.68 runtime validation record is published yet. The 2.0.65 record is the latest completed one. |

Test results are device and version specific. A build passing is not the same as a device test.
