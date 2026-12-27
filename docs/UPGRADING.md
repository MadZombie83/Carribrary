# Upgrading and migration

Publisher: **Chezburber Studios**  
Support: **chezburbermerch@gmail.com**

Carribrary keeps the library when you install a newer package over the old one. Do not uninstall or clear data to update.

## Before you update

1. Sign in as administrator.
2. Create a **complete server data backup**.
3. Verify the backup.
4. Copy it off the computer. Keep the password separately.
5. Note the current version and library format.

## Update the server

### Windows

1. Close any manually started server that holds port 4173.
2. Run the new `Carribrary-Setup-...exe` over the existing install.
3. Keep the existing data when the installer asks.
4. Open Carribrary and sign in.
5. Check books, borrowers, loans, appearance and paired devices.

### Flatpak

1. Stop the running server with the launcher's **Stop library server** action and confirm.
2. Open the new Flatpak bundle and update.
3. Start Carribrary and sign in.

### Raspberry Pi

1. Install the new ARM64 DEB over the old package.
2. Keep the existing data.
3. Check the service:
   `sudo systemctl status home-library`
4. Sign in and check the library.

Do not install the ARM64 DEB on an Intel/AMD computer.

## Update the companions

- **Android:** update through Google Play when available, or install the signed preview APK from the official release page. Install over the old app. Do not uninstall or clear storage.
- **iPhone/browser:** refresh the page. If an installed Home Screen app keeps an old version, close and reopen it.
- **Server address change:** pair the phone again if the hostname changed.

## After the update

1. Check the dashboard and the current version.
2. Open a book, a borrower and a loan.
3. Check out and return one test copy.
4. Check the library name, icon and colors on a borrower page.
5. Confirm paired phones and browser companions.
6. Confirm the backup schedule and any paused jobs.
7. Test remote access with Wi-Fi off.
8. Reconnect Family Command Center readers with fresh one-time codes; the update removes old connected-app grants.

## Formats and rollback

| Item | Current |
|---|---|
| Library format | 7 |
| Credential format | 2 |
| Portable complete backup | Format 2 |
| Program rollback | 2.0.68 only |

An older program cannot open format-7 data safely. Windows recovery restores only compatible program files and keeps current data. Complete Backup Recovery is a separate tool for historical data.

Do not force an older server to open new data. Do not copy live database files by hand.

## Move to a new computer

1. Install the matching Carribrary on the new computer.
2. Stop the old server before the restored copy goes online.
3. Use **Complete Backup Recovery** with a portable complete archive.
4. Verify, run the recovery test, then restore.
5. Review accounts, paired devices, cards and kiosks locally.
6. Set up the network, HTTPS, certificates and schedules again.
7. Start remote access only after the review.

Additional libraries on the old computer are not included in the main library's backup. For each additional library, create and verify its own portable complete backup, install a fresh independent server on the destination, and restore it there with Complete Backup Recovery. Restoring an additional library into its slot on the same computer needs help from support.

Do not run two live servers with one restored identity. Revocations made after the backup date cannot be inferred; review questionable cards and devices.

## Old release notes

Older release notes and versioned Help files are historical records. They are not instructions for the current version. Use this page and the current in-app Help.
