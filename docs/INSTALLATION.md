# Installation and setup

Publisher: **Chezburber Studios**  
Support: **chezburbermerch@gmail.com**

Install the server before you install the Android companion. The companion cannot work alone.

## 1. Download the right server package

Get the installer from the [official Carribrary release page](https://github.com/MadZombie83/Carribrary/releases). Choose the release recommended by Chezburber Studios.

| Computer | File |
|---|---|
| Windows 10/11, 64-bit | `Carribrary-Setup-2.0.68-preview.exe` |
| Intel/AMD Linux desktop | `Carribrary-Linux-x86_64-2.0.68-preview.flatpak` |
| Raspberry Pi 4/5, 64-bit Pi OS | `Carribrary-Pi-ARM64-2.0.68-preview.deb` |

Do not use the GitHub source ZIP. It does not install the server.

The repository and [official release page](https://github.com/MadZombie83/Carribrary/releases) are public. Download only from the official release page and compare the files with `SHA256SUMS.txt`.

## 2. Install on Windows

1. Open `Carribrary-Setup-2.0.68-preview.exe`.
2. Approve the Windows administrator prompt and follow the installer.
3. Open Carribrary from the desktop or Start menu.
4. Follow first administrator setup. The page shows the private setup file path. You can also use **Start → Carribrary → Administrator access** to copy the code.
5. Choose a username and password. Save the recovery code away from this computer.
6. Sign in. The dashboard opens at `http://localhost:4173`.

The Windows service starts in the background. Closing the browser or the tray icon does not stop it. Keep the computer awake when phones or borrowers need the library. The local administrator must sign in even when Windows is already signed in.

## 3. Install on Linux or Raspberry Pi

Follow [Linux and Raspberry Pi instructions](../home-library-native/linux/README.md). The Flatpak opens the dashboard after launch. The Pi package starts a service at boot.

A headless Pi has no local browser. Use the SSH tunnel steps in [Advanced operations](../home-library-native/ADVANCED-OPERATIONS.md). Never expose the administrator port to the internet.

## 4. First setup checklist

1. Add one book in **Catalog**.
2. Add one borrower in **Borrowers**.
3. Check the book out and return it.
4. Open **Settings & Tools → Backup** and create a complete backup.
5. Verify the backup. Save the password separately.
6. Copy the backup off the computer.
7. Add public sharing, phone pairing or borrower accounts only when you need them.

## 5. Add the Android companion

1. Install the app from Google Play when the listing is live, or install the signed 2.0.68-preview preview APK from the official release page.
2. Put the tablet and server on the same network for the first test.
3. On the server open **People & Access → Android phone pairing**.
4. Enter the phone server address shown. It normally ends in `:7443`.
5. Select **Create pairing QR**.
6. In the app, enter a tablet name and scan the QR. If scanning fails, use **Pairing code (manual fallback)** and paste the private text.
7. Confirm the app says **Connected to library server**.

The pairing code works once and expires after five minutes. Do not post it. For access away from home, finish the remote setup first and use the public hostname with port 7443.

## 6. Add the iPhone or browser companion

`YOUR-HOST` below means the public hostname you created.

1. Finish public HTTPS setup. See [Network and remote access](NETWORK-AND-REMOTE-ACCESS.md).
2. On the iPhone open `https://YOUR-HOST/companion/` in Safari.
3. Use **Share → Add to Home Screen**. Open the new icon before pairing when possible.
4. On the server open **People & Access → iPhone / browser pairing** and create a private code.
5. Enter the code in the companion and name the device.
6. Pair within ten minutes. The admin session lasts 30 days.

Safari and the Home Screen app can use different storage. Do not assume that pairing in Safari also pairs the installed icon.

## 7. Give borrowers access

1. Finish public HTTPS setup and test the hostname with Wi-Fi off.
2. Open **Quick Actions → Share Library** and enable the library link or QR.
3. Give borrowers that link, not a private pairing code.
4. Borrowers can browse, request books and suggest acquisitions without an account.
5. Optional accounts need librarian approval and add private reading lists.

## 8. Update later

Make a complete backup first. Install the new package over the old one. Do not uninstall or clear data. Update the Android app through its store. See [Upgrading](UPGRADING.md).

## More detail

- In-app **Help** has the full steps and screenshots of each screen.
- `home-library-native/INSTALLER-GUIDE.txt` has the installer text.
- `home-library-native/START-HERE.txt` is the short start card.
