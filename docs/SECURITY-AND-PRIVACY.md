# Security and privacy

Publisher: **Chezburber Studios**  
Support: **chezburbermerch@gmail.com**

Carribrary is self-hosted. The household or organization that runs the server controls the library data. Chezburber Studios does not receive your catalog, borrowers, loans or reading records.

## Where data lives

| Data | Location |
|---|---|
| Catalog, borrowers, loans, requests, settings | The server computer |
| Administrator credentials and recovery codes | The server computer |
| Borrower private reading | Encrypted on the server with the borrower's passphrase |
| Paired device records and keys | The server computer |
| Android cached library | Encrypted on the tablet |
| Complete backups | Where you save them. They contain server identity material. |

Server data folders:

- **Windows:** `ProgramData/HomeLibraryNative`
- **Flatpak:** `~/.var/app/com.household.HomeLibrary/data/home-library`
- **Pi:** `/var/lib/home-library`

Use **Setup & updates** in the app to see the actual path on a customized install.

## What leaves the server

| Feature | Data | Destination | Needed? |
|---|---|---|---|
| Google Books lookup | ISBN or title and author | Google Books API | No |
| Open Library / Internet Archive lookup | ISBN or title and author | Those services | No |
| Cover and book details | Search terms | The chosen provider | No |
| Family Command Center link | Tracker titles marked Reading or Finished, pages and reading status (see [FCC link](FAMILY-COMMAND-CENTER.md)) | The reader's FCC service | No |
| Browser push | Generic notification text | Apple or Google push service | No |
| Email reminders | Message and address | Your email provider | No |
| DuckDNS update | Public IP address and hostname | DuckDNS | Only for that hostname |
| Caddy certificate | Hostname | Certificate authority | Only for public HTTPS |

Carribrary has no ads, no third-party analytics and no telemetry. The optional analytics page is self-hosted. It does not store IP addresses, visitor identity, search phrases, contacts or private reading.

## Barcode scanning

The Android app uses Google ML Kit to read barcodes on the device. Camera images are processed on the tablet. Google ML Kit may collect usage and diagnostic data under Google's ML Kit terms. It does not receive your library records. See [Third-party licenses](THIRD-PARTY-LICENSES.md).

## Access protection

- The administrator signs in to the server. Keep the recovery code off the computer.
- Android pairing uses a private, single-use code that expires after five minutes. The app pins the server certificate.
- Browser companion pairing uses a single-use code that expires after ten minutes. The admin session lasts 30 days.
- Borrower accounts need librarian approval.
- Borrower private reading needs a passphrase. The developer cannot reset it.
- Public sharing gives no administration. Visitors can browse and submit borrow requests for a librarian to review.
- Revoking a device stops future access. It does not erase files already copied to that device.
- Shared HTTPS and the Family Command Center route are Windows-only. Hosted public addresses depend on Carribrary's managed Caddy proxy. Remove routes in Carribrary before changing the other app's HTTPS setting. See [Network and remote access](NETWORK-AND-REMOTE-ACCESS.md).

## Backups

Complete backups are password-encrypted and can contain server keys and pairing material. Keep them private. The backup password and the borrower private-reading secret cannot be recovered by the developer. Store the password separately from the backup.

## Deletion and retention

- A borrower can delete an account and eligible linked data from **Account → Data & privacy**.
- A librarian can delete an account and linked information from **People & Access → Borrower accounts**.
- Account-only deletion keeps operational loan history.
- Full deletion removes eligible linked records. Active loans block it.
- Deleting or blocking a borrower account ends its connected-app access and invalidates unused linking codes.
- Clearing completed reading history disconnects the affected reader from connected apps.
- Older backups, sent emails and other devices can keep older copies. They cannot be recalled remotely.

## Your responsibilities as server owner

- Keep the operating system and Carribrary updated.
- Do not expose ports 4173, 4174 or 7445.
- Use a strong administrator password and a unique recovery code.
- Give borrowers only the shared link, not a pairing code.
- Tell borrowers what the library stores and how to ask for deletion.
- Follow the privacy law that applies to your library.

## Report a security problem

Read [SECURITY.md](../SECURITY.md). Do not post private data, keys or live records in a public report.
