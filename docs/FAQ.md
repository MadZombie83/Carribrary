# Frequently asked questions

Publisher: **Chezburber Studios**  
Support: **chezburbermerch@gmail.com**

## What is Carribrary?

A self-hosted library for physical books. One computer keeps the library. Librarians use a browser dashboard or the Android companion. Borrowers use a shared link.

## Is it a cloud service?

No. There is no hosted Carribrary library and no Carribrary account. Your server keeps the records. You can use a public hostname for remote access, but the data stays on your computer.

## Is the server free?

Yes. The server is free to install and run for a household, church, school or organization. The optional Android companion is a one-time paid app when a store listing is live. A signed 2.0.68-preview preview APK is available on the official release page for testing. Borrowers pay nothing.

## Do I need the Android app?

No. The browser dashboard has the full librarian interface. The Android app is an optional companion for a phone or tablet.

## Does the Android app work without the server?

No. It can show an encrypted cached library while offline, but changes need the server. Install the server first.

## Does it work on a phone or tablet?

Yes, on Android 10 or newer. On a tablet the app uses the phone layout with a bottom navigation bar. It fills the screen but is not a special tablet layout.

## Does it work on an Amazon Fire tablet?

Yes, on Fire OS 8 tablets (2022 and newer, Android 11). Fire OS 7 tablets (2019–2021) are below the Android 10 minimum. Fire TV is not supported.

## Why not Fire TV?

The app needs a touchscreen and a camera, and it has no TV launcher, banner or remote-control interface. Amazon filters it off TV devices.

## Does it need Google Play services?

No. The barcode scanner runs on the device with a model inside the app.

## Does it need internet access?

Local use works on your home network. Book details and covers need internet access. Remote access and public sharing need HTTPS setup.

## Can I use it without public access?

Yes. Keep the server on the local network. Public HTTPS is optional. Borrowers then need to be on that network.

## How many books can it hold?

The practical limit is disk space, backup size and device memory. Batch add accepts up to 1,000 rows at a time.

## Can I run more than one library?

Yes. Use **Settings & Tools → System & Advanced → Libraries & network**. Do not run two servers with one restored identity at the same time.

## Where is my data?

On your server. Windows uses `ProgramData/HomeLibraryNative`, Flatpak uses `~/.var/app/com.household.HomeLibrary/data/home-library`, and Pi uses `/var/lib/home-library`.

## Does Carribrary collect analytics?

No. There are no ads, no third-party analytics and no telemetry. The optional analytics page is self-hosted and anonymous.

## Does Google receive my library?

No. Google Books receives an ISBN or search terms only when a librarian looks up book details. Barcode images are processed on the device by ML Kit. Google may collect ML Kit diagnostic data under its terms.

## Can borrowers see each other's reading?

No. Borrower private reading is encrypted with each person's passphrase. Librarians cannot read it.

## How do I delete a borrower's data?

A borrower can use **Account → Data & privacy**. A librarian can use **People & Access → Borrower accounts**. Account-only deletion keeps loan history. Full deletion removes eligible linked records. Backups and other devices can keep older copies.

## How do I back up?

Use **Settings & Tools → Backup → Complete server data backup**. Verify it and copy it off the computer. A JSON or CSV export is not a complete backup.

## I forgot my backup password. Can you reset it?

No. The developer cannot reset backup passwords or borrower private-reading secrets.

## How do I move to a new computer?

Make a portable complete backup, install Carribrary on the new computer, and use Complete Backup Recovery. Stop the old server first. Additional libraries need their own verified portable backups and fresh independent servers. Restoring an additional library into its slot on the same computer needs help from support. See [Upgrading](UPGRADING.md) and [Backup and restore](BACKUP-AND-RESTORE.md).

## How do I update?

Make a backup, install the new package over the old one, and keep the data. Update the Android app through its store, or install the signed preview APK from the official release page. Reconnect Family Command Center readers with fresh codes after updating. See [Upgrading](UPGRADING.md).

## How do I reconnect Family Command Center?

After updating to 2.0.68-preview, open **Reading tracker → Share with FCC** for a household reader, or **Account → Connected reading** for a borrower account. Create a fresh one-time code and reconnect in Family Command Center. Updating removes old grants; Carribrary keeps saved reading progress. Only titles marked **Reading** or **Finished**, page counts and reading status are shared. On Windows, the managed FCC route requires FCC on the same PC at fixed port 8123 and Carribrary's Caddy proxy running; see [Network and remote access](NETWORK-AND-REMOTE-ACCESS.md).

## Can I get a refund?

Refunds follow the store where you bought the app. Contact Amazon or Google Play support. The publisher cannot change a store purchase.

## Where do I get help?

Email **chezburbermerch@gmail.com**. See [Customer support](CUSTOMER-SUPPORT.md) for what to include.
