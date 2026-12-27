# Carribrary privacy policy

**Effective date:** 27 December 2026  
**Publisher:** Chezburber Studios  
**Contact:** chezburbermerch@gmail.com

This policy explains how Carribrary handles information. Carribrary is self-hosted software. The person or organization that runs the server controls the library data. Chezburber Studios publishes the software and does not receive your library records.

## Who is responsible

- **The library operator** (the household, church, school or organization that runs the server) decides what data the library keeps and who can access it.
- **Chezburber Studios** is the software publisher. It does not operate a Carribrary cloud, does not host your library and does not have access to your server.
- **The app store** (Amazon or Google) handles the download, payment and store account under its own privacy policy.

If you are a borrower, ask the library operator about your data. If you are the operator, this policy describes the data the software can store and send.

## Data the server stores

The server can store:

- Catalog records: titles, authors, ISBNs, copy numbers, covers, descriptions and collections.
- Borrower contacts: names and optional phone numbers or email addresses.
- Loans, holds, requests, history and reading progress.
- Optional borrower accounts: usernames, password hashes and approval state.
- Encrypted borrower private reading: lists, notes, quotes, ratings, goals and progress. The encryption key comes from the borrower's passphrase.
- Library settings: name, colors, icon and sharing settings.
- Paired device records and public keys.
- Optional email reminder settings.
- Optional self-hosted analytics: anonymous book and page counts. No IP address, visitor identity or search phrase is stored.
- Backups you create.

The server does not need a Carribrary account, and it does not send the catalog to Chezburber Studios.

## Data on the Android app

The app stores:

- The paired server address and a device key in the Android Keystore.
- An encrypted cache of library data for offline viewing. Borrower-linked private reading is filtered out when the cache is read.
- Your app preferences, such as theme, sort order and page size.
- Optional notification settings.
- Pending changes until the server confirms them.

The cache is encrypted on the device. Uninstalling the app removes its local data. The server keeps the master records.

## Data sent to other services

These features are optional or depend on your use:

| Feature | Information sent | Recipient |
|---|---|---|
| Book lookup | ISBN, or title and author | Google Books, Open Library or Internet Archive |
| Cover lookup | Search terms | The chosen provider |
| Family Command Center link | Tracker titles marked Reading or Finished, page counts and reading status | The reader's FCC service |
| Browser push | Generic notification text and delivery token | Apple or Google push service |
| Email reminders | Message content and email address | Your email provider |
| Public hostname update | Public IP address and hostname | DuckDNS |
| Public HTTPS certificate | Hostname | A certificate authority through Caddy |

Chezburber Studios does not receive these requests. Each provider has its own privacy policy and terms.

## Barcode scanning

The Android app uses Google ML Kit to read barcodes. Camera images are processed on the device. The app does not upload camera images to Chezburber Studios. Google ML Kit may collect usage and diagnostic data under the [Google ML Kit terms](https://developers.google.com/ml-kit/terms) and its data disclosure page.

## No advertising or analytics SDKs

The app has no ads, no third-party analytics and no telemetry SDK. The optional analytics page is part of your self-hosted server.

## Why the data is used

The library operator uses the data to:

- Run the library and lend books.
- Contact borrowers about loans, holds and requests.
- Protect accounts and devices.
- Create backups and recover from loss.
- Show optional reading progress to the borrower or a linked FCC profile.

Where law requires a legal basis, the operator normally relies on its legitimate interest in running the library, the borrower's consent for optional features, or the need to perform the lending service. The operator is responsible for its own legal basis and notices.

## Sharing

The library operator decides who can access the library. The software provides:

- A private administrator login.
- Paired phone and browser companions.
- Optional borrower accounts with librarian approval.
- An optional public link. Visitors can browse and submit borrow requests; they get no administration.
- An optional FCC link that the reader can revoke. Deleting or blocking a borrower account ends its connected-app access and invalidates unused linking codes. Clearing completed reading history disconnects the affected reader in Carribrary.

Do not publish a private pairing code or a complete backup.

## Retention

The library operator controls retention. The software keeps records until an administrator deletes them or restores an older backup. Automatic snapshots and backups can keep older copies after a record is deleted. Deleted data cannot be recalled from copies already exported, emailed or saved on another device.

## Security

- Administrator passwords are hashed.
- Android pairing uses a short-lived, single-use code and a pinned server certificate.
- Borrower private reading is encrypted with a passphrase that the developer cannot reset.
- Complete backups are password-encrypted.
- Public browser access uses HTTPS.

No system is perfectly secure. Keep the server updated, use a strong password and do not expose the administrator ports.

## Your choices and rights

Depending on your law, you may have the right to access, correct, export, delete or object to the use of your data.

- **Borrowers:** use **Account → Data & privacy** to export or delete your account and eligible linked data, or ask the library operator.
- **Library operators:** use the server tools to review, export and delete records. The operator is responsible for answering requests from its borrowers.
- **App store purchases:** contact Amazon or Google for store account and payment data.

You can also complain to your local data protection authority. Chezburber Studios can explain the software but cannot access or change a library it does not operate.

## Children

Carribrary is a household and organizational library tool. It is not directed to children. A parent, guardian or librarian must approve any account for a child and must not enter a child's personal data without proper consent.

## International transfers

Your server is where you install it. Optional providers such as Google, Apple, DuckDNS and certificate authorities may process data in other countries under their own terms.

## Changes

This policy can change with a new release. The effective date at the top shows the current version. A material change will be noted in the release notes.

## Contact

**Chezburber Studios**  
Email: **chezburbermerch@gmail.com**

For a security report, follow [SECURITY.md](../SECURITY.md).
