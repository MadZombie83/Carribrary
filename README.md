# Carribrary

Developed by **Chezburber Studios**. Support: **chezburbermerch@gmail.com**.

A self-hosted library for physical books. Keep the server on a Windows, Linux or Raspberry Pi computer; librarians and borrowers connect to it.

[Full feature list](FEATURES.md) · [Screenshot gallery — 2.0.68 preview](SCREENSHOTS.md) · [Documentation](docs/README.md)

[![Carribrary librarian dashboard — fictional sample library](docs/screenshots/2.0.68/01-librarian-dashboard.png)](SCREENSHOTS.md)

Screenshots show the **2.0.68-preview** build with fictional Meadow House Library data. The current public source and installers are **2.0.68-preview**.

## Install

Download the free server installer and optional Android preview from the [2.0.68 public preview](https://github.com/MadZombie83/Carribrary/releases/tag/v2.0.68-preview): Windows EXE, Linux x86_64 Flatpak, Raspberry Pi ARM64 DEB, or signed Android preview APK. Each release includes `SHA256SUMS.txt`. This is a testing release; make a complete backup before updating an existing library. The optional Android librarian companion is planned as a one-time US$15 Google Play purchase and is not yet available on Google Play. No Play AAB is distributed here. Borrowers use their free browser/PWA link. iPhone librarians use the hosted Safari companion.

Most users do not need source code or build tools. Follow the [documentation set](docs/README.md) or [installation instructions](home-library-native/INSTALLER-GUIDE.txt), then Help in the app.

## License

Carribrary-owned code is **source-available proprietary software**, not open source. The server is free to run for households, churches, schools and organizational libraries. You may inspect source and build the server for your own permitted use. Redistribution, resale, rebranding and offering a paid hosted service to unrelated customers require separate permission. See [LICENSE.txt](LICENSE.txt). Third-party rights remain separate: [notices](home-library-native/THIRD-PARTY-NOTICES.txt).

## Current preview

Current public preview: **2.0.68-preview**, with owner-built Windows, Flatpak and Raspberry Pi installers and a signed Android preview APK on the release page. See [current Help](Carribrary-Help-2.0.68.md), [release details](home-library-native/distribution/RELEASE-2.0.68.md), [documentation](docs/README.md) and [latest completed runtime validation (2.0.65)](home-library-native/distribution/VALIDATION-2.0.65.md). This is not the final stable launch or a Google Play release. Keep a verified portable complete backup on another device before updating. Each independent library needs its own backup.

The 2.0.68 source limits connected reading to tracker progress: titles marked Reading or Finished, page counts and reading status. After updating, create fresh codes to reconnect Family Command Center readers. Shared HTTPS and the Family Command Center route are Windows-only; the FCC shortcut expects FCC on the same PC at fixed port 8123 and depends on Carribrary's managed Caddy proxy. Complete Backup Recovery restores only the main library; same-computer managed-slot restore needs support, and verified portable backups are the supported path to a replacement computer. See [Network and remote access](docs/NETWORK-AND-REMOTE-ACCESS.md) and [Backup and restore](docs/BACKUP-AND-RESTORE.md). Physical device checks remain ongoing; see validation for completed checks and remaining tests.

## Questions and bug reports

Use [Discussions](https://github.com/MadZombie83/Carribrary/discussions) for setup questions and testing feedback, and [Issues](https://github.com/MadZombie83/Carribrary/issues/new/choose) for reproducible bugs. Start with [Support](SUPPORT.md). Never post library backups, borrower information, passwords, API keys, pairing codes or private sharing links. Report suspected security problems privately using [Security](SECURITY.md).

## Developers and testers

The current source preview is **2.0.68-preview**. The matching **2.0.68-preview** Windows, Flatpak and Pi installers and signed Android preview APK are published.

[Source validation](home-library-native/distribution/VALIDATION-2.0.65.md) records automated results and remaining device/assistive-technology checks. [Build source](home-library-native/BUILD-LOCALLY.md) or follow [Android test instructions](home-library-native/distribution/ANDROID-TESTING.md). Extract source into a new folder; keep keys, library data and private configuration out of Git. Most users should use the installers above.

## Current source: 2.0.68-preview

This source limits connected reading to tracker progress, removes old connected-app grants and stored link responses on update, and ends connected-app access when a borrower account is deleted or blocked. Shared HTTPS and the Family Command Center shortcut are Windows-only with the limits described above. Managed Caddy downloads are verified against a pinned release and the admin API remains off. The 2.0.68-preview packages were built on 27 December 2026.

[Current source Help](Carribrary-Help-2.0.68.md) · [Release notes](home-library-native/distribution/RELEASE-2.0.68.md) · [Documentation](docs/README.md) · [Latest completed validation (2.0.65)](home-library-native/distribution/VALIDATION-2.0.65.md) · [Manual accessibility checklist (2.0.65)](home-library-native/distribution/ACCESSIBILITY-MANUAL-CHECKLIST-2.0.65.md).

The 2.0.65 native suite passed 605 assertions and 22 automated accessibility scans; these results are historical and do not establish full WCAG/ADA conformance or certify subsequent changes. Real screen-reader, installed PWA and native-phone acceptance remain necessary. No 2.0.68 runtime validation record is claimed.

`home-library-native/VERSION` is the release authority; run `scripts/version.py check` before building. The root `scripts/build-packages.py` launcher uses a configured private `.tools` cache and writes to `release/VERSION/`. The 2.0.68-preview server installers, signed Android preview APK, Help and checksums are published at the download link above. The Play AAB remains private for Play Console upload when prepared.
