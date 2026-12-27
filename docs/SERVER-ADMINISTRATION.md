# Server administration

Publisher: **Chezburber Studios**  
Support: **chezburbermerch@gmail.com**

This page covers the owner and librarian work on the server. Everyday steps are also in **Help** in the top banner.

## Sign in and open the dashboard

Use `http://localhost:4173` on the server computer. The administrator signs in with the local account. The recovery code is separate and must be stored off the computer.

## Main work areas

| Area | Work |
|---|---|
| Dashboard | Quick actions: add book, holds, batch checkout, share library, books to buy, backup. |
| Catalog | Add, edit, search, filter, sort and remove books. Each physical copy has its own number. |
| Borrowers | Add lending contacts. Review active loans and history. |
| Loans | Check out, set a due date, return and review history. |
| Requests | Review holds, borrow requests and handovers. |
| People & Access | Borrower accounts, cards, kiosks, paired phones and browser companions. |
| Settings & Tools | Library identity, themes, Google Books, backup, restore, diagnostics and updates. |
| Data & History | Analytics, completed history and exports. |

## Accounts and access

- Borrower accounts always need librarian approval. Approval does not grant access to another person's private reading.
- Borrower private reading is encrypted with that person's passphrase. The librarian cannot read it.
- Administrator recovery codes are shown once. Save them privately.
- Paired phones and browser companions grant administration. Revoke a lost device on the server.
- Cards, self-checkout, self-return reports and kiosks start OFF. Enable each one deliberately and read its Help steps.
- A borrower self-return report does not finish the loan. A librarian must confirm the physical book.

## Library identity and themes

- **Settings & Tools → Library & Appearance → Library identity** changes the library name, subtitle, saying and icon.
- Icons are fitted to 192 and 512 pixel PNGs. Maximum upload is 10 MB.
- Themes change colors and sidebar artwork. You can publish a saved theme to the shared library.
- Public branding fields are visible to borrowers. Do not put private information in them.

## Devices

- **People & Access → Android phone pairing** creates a private, single-use code that expires after five minutes.
- **People & Access → iPhone / browser pairing** creates a single-use code that expires after ten minutes. The session lasts 30 days.
- Revoking a device stops future access. It does not erase files already downloaded to that device.
- Do not clear an Android app's storage to fix an icon. It can remove pairing and pending work.

## Notifications

- Browser and phone alerts are generic. They do not contain book titles, contacts or reading notes.
- Browser checks run about each minute while the server runs. Android checks about every 15 minutes and can be delayed by power settings.
- Push delivery uses Apple or Google services. Timing is visible to that service.
- Email reminders are separate and need their own settings.

## Updates

1. Make and verify a complete backup.
2. Install the new server package over the old one.
3. Keep existing data. Do not uninstall or delete the data folder.
4. Update the Android app through its store, or install the signed preview APK from the official release page for testing.
5. Refresh open browser pages and check books, loans, appearance and paired devices.
6. Reconnect Family Command Center readers with fresh one-time codes; updating removes old connected-app grants.

The current library format is 7. Older programs cannot open new data safely. See [Upgrading](UPGRADING.md).

## Diagnostics and support

Use the installed diagnostics in Help or Settings. Review the text before you share it. Never send passwords, pairing codes, API keys, DuckDNS tokens, signing files or complete backups to support. The developer does not operate your server and cannot reset backup or private-reading secrets.

## Related pages

- [Backup and restore](BACKUP-AND-RESTORE.md)
- [Network and remote access](NETWORK-AND-REMOTE-ACCESS.md)
- [Security and privacy](SECURITY-AND-PRIVACY.md)
- [Advanced operations](../home-library-native/ADVANCED-OPERATIONS.md)
