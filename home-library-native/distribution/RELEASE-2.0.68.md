# Carribrary 2.0.68-preview — release notes

**Build date:** 27 December 2026

## Connected reading

Connected reading now shares tracker progress only: titles marked **Reading** or **Finished**, page counts and reading status. Loans, holds, goals, ratings, To Be Read entries, notes, quotes and past reading sessions stay private.

After updating, create a fresh one-time code for each reader you want to reconnect in Family Command Center. Carribrary preserves the progress already saved in its Reading Tracker. The update removes old connected-app grants and stored link responses.

Deleting or blocking a borrower account ends its connected-app access and invalidates unused linking codes. Clearing completed reading history disconnects the affected reader in Carribrary. Existing backup files retain the data they held when you made them.

## Shared HTTPS and Family Command Center limits

- **Shared HTTPS** is available only on the main Windows Carribrary server. It is not available on Linux, Flatpak, Raspberry Pi or an additional library.
- The **Family Command Center shortcut** requires Family Command Center on the same Windows PC at its fixed local port **8123**. Linux and Pi hosts need their own HTTPS proxy.
- Hosted apps' public HTTPS addresses depend on Carribrary and its managed Caddy proxy staying running. If Carribrary's proxy stops, restarts or updates, those public addresses also stop.
- Remove a hosted app's route in Carribrary before you change that app's own HTTPS setting.
- Carribrary's managed Caddy download is verified against the pinned release, and the Caddy admin API remains off.

## Backup and recovery

- **Complete Backup Recovery** from the Start or application menu restores only the **main** library.
- Restoring an additional library into its managed slot on the same computer needs help from support. Do not restore an additional library's archive over the main library.
- To move an additional library to another computer, create its own verified portable complete backup, install a fresh independent server there and restore that archive with Complete Backup Recovery.
- Make a complete portable backup before updating and keep it off the computer.

## Security and privacy maintenance

- Hardened demo-mode access checks and kept demo access codes out of hosted child pages. These changes affect only hosted demonstration builds, not normal household libraries.
- Added automated checks for connected-reading permissions, account-deletion cleanup, shared hosting limits and demo isolation.
- Privacy and support text remains synchronized across the server, Android and iPhone companion assets.

## Install or update

Install over **2.0.67-preview**. Existing library data, administrator credentials and phone pairings are kept.

1. Make a complete backup, verify it and copy it off the computer.
2. Install the new server package over the old one. Do not uninstall or clear data.
3. Update the Android app through Google Play when available, or install the signed 2.0.68-preview preview APK over the old app. Do not uninstall or clear app storage.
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

No 2.0.68 runtime validation record is published yet. The latest completed runtime/accessibility validation remains **2.0.65**; it is historical evidence and does not certify subsequent changes or full WCAG/ADA compliance. The 2.0.68-preview Windows, Linux, Pi and signed Android packages were built on 27 December 2026. Physical-device, real screen-reader and installed-PWA checks remain pending.

## Known limits

- The server is preview software. Keep backups.
- The Android app needs a running server. It is not a standalone library.
- The tablet layout uses the phone design. There is no separate tablet layout.
- Fire TV is not supported. Fire OS 7 tablets are below the Android 10 minimum.
- Google Play and Amazon Appstore listings are not live. A signed preview APK is published on the GitHub preview release for direct testing.
- Shared HTTPS/Family Command Center routing is Windows-only and depends on Carribrary's managed Caddy proxy.
- Same-computer managed-slot restore needs support; use a verified portable backup for a replacement computer.

## Links

- [Current Help](../../Carribrary-Help-2.0.68.md)
- [Documentation](../../docs/README.md)
- [Changelog](../../CHANGELOG.md)
- [Upgrading](../../docs/UPGRADING.md)
- [Backup and restore](../../docs/BACKUP-AND-RESTORE.md)
- [Network and remote access](../../docs/NETWORK-AND-REMOTE-ACCESS.md)
