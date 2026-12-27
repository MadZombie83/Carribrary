# Android companion app

Publisher: **Chezburber Studios**  
Support: **chezburbermerch@gmail.com**

The Android app is the optional librarian companion. It is not the library server and it does not work alone. Install Carribrary Server first.

## Release status

- Current build: **2.0.68-preview**, version code 20068.
- Signed preview APK and Play AAB are built. The signed preview APK is published on the official 2.0.68-preview release page for direct testing.
- Google Play and Amazon Appstore listings are not live.
- The app is planned as a one-time paid download. The server and borrower access stay free.
- Invited testers use a signed test APK or the store test invitation. See `home-library-native/distribution/ANDROID-TESTING.md`.

## What the app does

- Search the catalog and view covers, titles, authors and copy numbers.
- Add books by ISBN scan or manual entry.
- Check out a copy, set a due date and record a return.
- Review borrowers, loans, requests and history.
- Prepare borrowing receipts for your text or email app.
- Share a read-only book list when the server has public sharing.
- Manage paired devices, backups, library colors and library identity.
- Show an encrypted cached library while offline. Changes need a connection.
- Optional background request alerts, about every 15 minutes.

## Install

1. Install Carribrary Server on Windows, Linux or Raspberry Pi.
2. On the tablet, install Carribrary from the store when the listing is live, or open the signed preview APK from the official release page.
3. If Android asks, allow installs from that source for this one file. Turn the permission off afterward.
4. Do not install source archives or files from unofficial mirrors.

## Pair

1. Connect the tablet and server to the same network for the first test.
2. On the server open **People & Access → Android phone pairing**.
3. Keep the address that ends in `:7443` and select **Create pairing QR**.
4. In the app enter a tablet name. Scan the QR.
5. If scanning fails, select **Pairing code (manual fallback)**, paste the full private text and select **Pair phone**.
6. Confirm **Connected to library server**.

The code works once and expires after five minutes. The app pins the server certificate during pairing. If the server identity changes, pair again from the server.

## Offline behavior

The app can show a cached library when the server is unreachable. The cache is encrypted on the device. Availability and new changes need a live connection. A pending change can be retried after reconnection. Check the record before you repeat an action, so you do not create a duplicate loan.

## Permissions

| Permission | Why | Required? |
|---|---|---|
| Camera | Scan ISBN, copy labels and pairing QR codes | No. Manual entry works. |
| Internet and network state | Connect to the server and metadata providers | Yes |
| Notifications | Optional request alerts | No |
| Receive boot completed | Restore the optional 15-minute check | No |

## Update and remove

- Update through Google Play when it is available, or install the signed preview APK from the [official release page](https://github.com/MadZombie83/Carribrary/releases) over the old app. Install over the old app. Do not uninstall or clear storage to update.
- If the signature does not match, stop and contact support. Do not erase the working app to force an update.
- **Forget connection** removes the pairing and disables alerts. The server keeps its records.
- Uninstalling removes the local cache and pending changes. The server keeps master records.
- Encrypted borrower private reading stays on the server and needs the borrower's passphrase.

## Fire tablets

The app works on Fire OS 8 tablets (Android 11). Fire OS 7 tablets (2019–2021) are below the Android 10 minimum. Fire TV is not supported, because it has no touchscreen or camera and the app has no TV interface.

The tablet layout uses the phone design with a bottom bar. If a dialog hides a control, rotate the tablet or close the keyboard.

## Related pages

- [Installation](INSTALLATION.md)
- [Network and remote access](NETWORK-AND-REMOTE-ACCESS.md)
- [Troubleshooting](TROUBLESHOOTING.md)
