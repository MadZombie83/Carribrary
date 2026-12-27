# Carribrary 2.0.68

Developed by **Chezburber Studios**. Support: **chezburbermerch@gmail.com**.

Carribrary is a self-hosted library for physical books. One Windows, Linux or Raspberry Pi computer keeps the library. Librarians can use its browser dashboard, the Android companion or the iPhone/browser companion. Borrowers can use a shared link without an account. Optional accounts add private reading lists.

## Install Carribrary

Download the free server installer from [official GitHub Releases](https://github.com/MadZombie83/Carribrary/releases). Choose Windows EXE, Linux Flatpak, or Raspberry Pi ARM64 DEB. The optional Android librarian companion is planned as a one-time US$15 Google Play purchase. A signed 2.0.68-preview preview APK is published on the official release page for direct testing; check Google Play for availability and local pricing. Borrowers use the browser free. Most users do not need source code or build tools.

Carribrary-owned code is [source-available proprietary software](LICENSE.txt). The server is free to run, including for your household, church or organization. Source viewing/private builds do not grant resale or redistribution rights. Third-party licenses remain separate; see [notices](THIRD-PARTY-NOTICES.txt).

## Choose your next step

- **Installing a package:** [START-HERE.txt](START-HERE.txt), then [INSTALLER-GUIDE.txt](INSTALLER-GUIDE.txt).
- **Everyday use:** [current Help](../Carribrary-Help-2.0.68.md). Inside Carribrary, use Help in the top banner.
- **Linux or Pi:** [linux/README.md](linux/README.md).
- **iPhone:** use the hosted browser companion; see [ios/README.md](ios/README.md).
- **Building source:** [BUILD-LOCALLY.md](BUILD-LOCALLY.md). Source ZIPs do not install the app.
- **Advanced hosting/recovery:** [ADVANCED-OPERATIONS.md](ADVANCED-OPERATIONS.md).
- **Testing this preview:** [2.0.68 release notes](distribution/RELEASE-2.0.68.md), [2.0.65 validation](distribution/VALIDATION-2.0.65.md) (latest completed), [manual accessibility checklist](distribution/ACCESSIBILITY-MANUAL-CHECKLIST-2.0.65.md), and [implementation report](distribution/SELF-SERVICE-IMPLEMENTATION-REPORT.md). No 2.0.68 validation record is published yet.

## Start with the basics

1. Install the matching server package on the computer that will keep the library.
2. Open Carribrary on that computer and create the first administrator login using its private setup code.
3. Save the recovery code away from the computer.
4. In Catalog add one book. In Borrowers add a lending contact if needed.
5. Check out and return that book, then create and verify a complete backup.
6. Add optional phone companions, public sharing or self-service only when you need them.

The local dashboard is `http://localhost:4173` on the server computer. Localhost on a phone means the phone itself. Keep the server running and awake when others need it. You do not need ChatGPT hosting, Tailscale, Node.js, a Google API key or a separate .NET runtime for installed server packages.

## Current release boundaries

Library format is **7**; administrator credentials are format **2**. Make a complete portable backup before upgrading. Earlier server programs cannot preserve the new data. Program-only recovery currently accepts 2.0.68; guided complete data recovery is separate.

Self-checkout, self-return reports and kiosks default OFF independently. A borrower return report leaves the book on loan until a librarian confirms physical receipt. Physical library cards do not require online accounts. Encrypted borrower personal reading is separate from librarian circulation data.

Update Android through Google Play and refresh browser apps after updating the server.

Older release notes and older versioned Help files are historical records, not current instructions. Use the 2.0.68 guide above.

## Developer records

Developer/tester work follows [FEATURE-FREEZE.md](FEATURE-FREEZE.md), the help synchronization check (`python3 scripts/sync-help.py --check`), the version consistency check (`python3 scripts/version.py check`) and the current release validation/checklist. These records are separate from everyday installation and Help.

## Recent source changes

- **2.0.68:** Limits connected reading to tracker progress and ends connected-app access when an account is deleted. Reconnect existing Family Command Center links after updating.
- **2.0.67:** Household readers can share current reading with Family Command Center from Reading tracker → Share with FCC. Borrower accounts use Account → Connected reading. Notes and full history stay in Carribrary.
- **2.0.65:** Baseline security headers, shared keyboard/forced-color styling, skip navigation and modal drawer focus isolation. See the validation notes for scope and remaining assistive-technology testing.
- **2.0.64:** Android batch camera controls keep Close outside the preview; an optional automatic ISBN lookup switch remembers the phone's preference. Keyboard/HID scanners can submit a batch ISBN with Enter. Physical device tests are still needed.
- **2.0.63:** Generic, reciprocal Windows Shared HTTPS setup lets the app already running Caddy host another app. Existing pairings and hosting roles are preserved.
- **Earlier previews:** Shared browser API handling, guided independent-library setup and household reader PWA installation remain included.

See the [current release notes](distribution/RELEASE-2.0.68.md) and
[2.0.65 validation](distribution/VALIDATION-2.0.65.md), the latest completed
validation record, for completed checks and remaining acceptance tests. Source
downloads do not install or update a running server.
