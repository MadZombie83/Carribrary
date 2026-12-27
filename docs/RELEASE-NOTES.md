# Release notes — Carribrary 2.0.68-preview

**Build date:** 27 December 2026  
**Publisher:** Chezburber Studios

## Changes

- Connected reading shares tracker progress only: titles marked **Reading** or **Finished**, page counts and reading status. To Be Read entries, loans, holds, goals, ratings, notes, quotes and past sessions stay private.
- Updating removes old connected-app grants and stored link responses. Reading progress stays in Carribrary. Create a fresh one-time code in Family Command Center for each reader you reconnect.
- Deleting or blocking a borrower account ends connected-app access and invalidates unused linking codes. Clearing completed reading history disconnects the affected reader. Existing backups keep the data they held.
- Shared HTTPS and the Family Command Center route are Windows-only; the FCC shortcut expects FCC on the same PC at fixed port 8123. Hosted public addresses depend on Carribrary's managed Caddy proxy. Remove routes in Carribrary before changing the other app.
- Clarified that Complete Backup Recovery restores only the main library. Same-computer managed-slot restore needs support; use a verified portable complete backup to move an additional library to a new computer.
- Hardened demo-mode isolation and release checks. Privacy and help text stay synchronized across server, Android and iPhone assets.

## Install or update

Install over 2.0.67-preview. Existing library data, administrator credentials and phone pairing are kept.

1. Make and verify a complete backup.
2. Install the new server package over the old one. Do not uninstall or clear data.
3. Update the Android app through Google Play when live, or install the signed preview APK from the official release page over the old app.
4. Refresh browser pages.
5. Reconnect Family Command Center readers with fresh one-time codes.
6. Check books, borrowers, loans, paired devices and backups.

## Compatibility

| Item | Value |
|---|---|
| Library format | 7 |
| Credential format | 2 |
| Complete backup | Portable format 2 |
| Program rollback | 2.0.68 only |
| Android minimum | Android 10 (API 29) |

Older programs cannot open format-7 data safely. Use Complete Backup Recovery for historical data.

## Validation status

No 2.0.68 runtime validation record is published yet. The 2.0.65 validation is the latest completed record; it does not certify subsequent changes or full accessibility conformance. The 2.0.68-preview server packages, signed Android preview, Help and documentation were built and published on 27 December 2026. Physical-device, screen-reader and installed-PWA checks remain pending.

## Known limits

- The server is preview software. Keep backups.
- The Android app needs a running server. It is not a standalone library.
- The tablet layout uses the phone design. There is no separate tablet layout.
- Fire TV is not supported.
- Fire OS 7 tablets are below the Android 10 minimum.
- Google Play and Amazon Appstore listings are not live. A signed preview APK is on the official GitHub preview release for testing.
- Shared HTTPS and Family Command Center routing are Windows-only and depend on Carribrary's managed Caddy proxy.
- Same-computer managed-slot restore needs support.

## Links

- [Changelog](../CHANGELOG.md)
- [Upgrading](UPGRADING.md)
- [Backup and restore](BACKUP-AND-RESTORE.md)
- [Network and remote access](NETWORK-AND-REMOTE-ACCESS.md)
- [Documentation](README.md)
- [Current Help](../Carribrary-Help-2.0.68.md)
