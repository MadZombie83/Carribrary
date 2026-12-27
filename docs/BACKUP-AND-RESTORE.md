# Backup and restore

Publisher: **Chezburber Studios**  
Support: **chezburbermerch@gmail.com**

Make a complete backup before every update and before a big change. A catalog export is not a complete backup.

## Backup types

| Type | Contains | Use |
|---|---|---|
| Complete backup (`.carribrary-backup`) | Catalog, borrowers, loans, accounts, encrypted reading, pairing keys, settings | Full recovery and moving to a new computer |
| Automatic snapshots | Recent library state, retention of 16 scheduled and seven daily files | Quick local rollback |
| Weekly portable archives | Four verified complete copies | Off-device protection |
| Library JSON | Library records, not accounts, vaults, cards or all settings | Data interchange only |
| CSV | Catalog list only | Spreadsheet work only |

## Create a complete backup

1. Sign in as administrator.
2. Open **Settings & Tools → Backup**.
3. Choose **Complete server data backup**.
4. Enter a password of 12 to 128 characters. Use a different password from the administrator login.
5. Save the file.
6. Copy it to another drive or computer. A copy on the same drive does not protect against drive loss.
7. Keep the password separately. The developer cannot reset it.

## Verify a backup

Use **Verify** in the backup tool. Verification checks the archive before you depend on it. Do this after every important backup.

## Test a recovery

1. Open **Complete Backup Recovery** from the Start menu or the Linux/Pi application menu.
2. Choose the archive and enter its password.
3. Choose **Start recovery test**.
4. Open the separate **RECOVERY TEST** copy in a private window.
5. Check books, borrowers, loans, accounts and appearance.
6. Stop the test when finished.

A test does not replace the live library.

## Restore on this computer or a replacement

1. Install the matching compatible Carribrary on the destination.
2. Stop the old server before you bring a restored copy online. Do not run two servers with one identity.
3. Open **Complete Backup Recovery**.
4. Choose the archive, enter the password and verify it.
5. Run the recovery test.
6. Choose **Restore library** and confirm.
7. Review restored accounts, paired devices, cards and kiosks locally.
8. Check networking, HTTPS helpers and paused schedules before remote access resumes.

## Additional libraries (managed slots)

Complete Backup Recovery from the Start or application menu restores only the **main** library. Do not restore an additional library's archive over the main library.

- **Same computer:** restoring an additional library into its slot on this same computer needs help from support. Contact support before changing its data folders.
- **Move to another computer:** create a complete backup from the additional library's own dashboard, verify it, and keep the archive and password off the computer. On the new computer, install a fresh independent Carribrary server and use Complete Backup Recovery to rehearse and restore that library's portable archive. Review restored access before remote use.
- **Backups are separate:** the main library's complete backup does not include additional libraries. Create and verify a complete backup for each library from its own dashboard.

The verified portable backup is the supported path to move an additional library to another computer. It does not restore an additional library into its existing slot on the same computer.

## What a backup does not include

- External HTTPS proxy programs and certificates. Reinstall or re-download Caddy.
- Environment-only secrets and custom service settings.
- The original computer's operating system, drives or other files.
- Copies already sent by email or downloaded to other devices.

Legacy format-1 Windows archives are tied to the original Windows computer. New portable format-2 archives work on a replacement.

## Data formats

| Item | Current |
|---|---|
| Library format | 7 |
| Administrator credential format | 2 |
| Complete archive | Portable format 2 |
| Program rollback | 2.0.68 only |

Guided recovery accepts supported format-4, 5, 6 and 7 sources from the versions listed in [Advanced operations](../home-library-native/ADVANCED-OPERATIONS.md).

## Errors

If recovery reports an error, stop. Keep the archive and the recovery folder. Do not edit databases by hand. Contact support with the exact error text, the archive format and the app version. Do not send the archive or its password.

## Related pages

- [Upgrading](UPGRADING.md)
- [Troubleshooting](TROUBLESHOOTING.md)
- [Security and privacy](SECURITY-AND-PRIVACY.md)
