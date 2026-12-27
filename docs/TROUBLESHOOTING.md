# Troubleshooting

Publisher: **Chezburber Studios**  
Support: **chezburbermerch@gmail.com**

Record the exact error and the version before you change anything. Do not delete databases, keys or app data to fix a message.

## The dashboard will not open

1. Confirm the server is running.
2. Open `http://localhost:4173` on the server computer.
3. If the port is busy, stop the old server. Do not start a second copy.
4. Check the service:
   - Windows: Services → Carribrary
   - Pi: `sudo systemctl status home-library`
5. Review the error text. Do not delete the data folder.

## The Android app says Offline

1. Confirm the server is running and awake.
2. Confirm the tablet and server are on the same network for the first test.
3. Check the phone server address. It normally ends in `:7443`.
4. Check the router and firewall for TCP 7443.
5. Refresh in the app.
6. For remote access, test with Wi-Fi off. If it fails, check DNS, the router rule and the provider.
7. Guest Wi-Fi can block device-to-device traffic. Use the main network.

Do not clear app storage to fix pairing. It can remove pending work.

## Pairing fails or expires

- A phone pairing code works once and expires after five minutes. Create a new code.
- A browser pairing code expires after ten minutes. Create a new code.
- If the server identity changed, pair again from the server. This is expected and protects the connection.
- If Android says the signatures do not match on update, stop and contact support. Do not erase the working app.

## Public link says Not found

1. Confirm public HTTPS is enabled and the address test passes with Wi-Fi off.
2. Create or copy the current sharing link from **Quick Actions → Share Library**.
3. An old or revoked link shows an error. Give the current link.
4. Check that ports 80 and 443 reach the server. Do not forward 4173, 4174 or 7445.
5. Do not bypass a certificate warning.

## HTTPS setup fails

- DuckDNS names your internet address. It does not provide HTTPS or a router rule.
- Check the router rule for your platform:
  - Windows: TCP 80/443 to the Windows helper.
  - Linux/Pi: TCP 80 → 8080, TCP 443 → 8443.
- Allow the verified Caddy download.
- Do not run two proxies on the same ports.
- Some internet providers block incoming ports. Test from mobile data.

## Family Command Center does not update

- After updating to 2.0.68-preview, create a fresh one-time code in **Reading tracker → Share with FCC** (household reader) or **Account → Connected reading** (borrower account) and reconnect in FCC. Updating removes old grants.
- Only entries marked **Reading** or **Finished**, page counts and reading status are shared. To Be Read entries, ratings, goals, loans, holds, notes and past sessions stay in Carribrary.
- On Windows, the managed Family Command Center route requires FCC on the same PC at fixed port **8123** and the main Carribrary server's Caddy proxy running. It is not available on Linux, Flatpak, Raspberry Pi or additional libraries. Remove the route in Carribrary before changing FCC's own HTTPS setting.
- Deleting or blocking a borrower account ends its connected-app access. Clearing completed reading history disconnects the affected reader.

## Covers are missing

- A missing cover can be normal. Search again or enter a cover URL.
- Google Books needs the server owner's own API key and the correct API project.
- Open Library errors do not mean the catalog is lost.
- Do not delete a book to fix its cover.

## Notifications do not arrive

- Check the device permission and Focus or battery settings.
- Check that the server is running and reachable.
- Browser checks run about each minute while the server runs.
- Android checks about every 15 minutes. Power saving and force-stop can delay them.
- Push is not guaranteed. Check the bell and My loans even without an alert.
- No alert contains book titles, contacts or reading notes.

## Backup or recovery fails

- Confirm the password is correct. It cannot be reset.
- Verify the archive before restoring.
- Run the recovery test first.
- Stop the old server before the restored copy goes online.
- Keep the archive and recovery folder. Do not edit databases by hand.
- Contact support with the exact error, version and archive format. Do not send the archive or password.

## The app shows an old version after update

- Android: update through the store, then close and reopen the app.
- Flatpak: use **Stop library server**, sign in and confirm, then relaunch.
- Browser: refresh with Ctrl+Shift+R or close and reopen the installed app.
- Do not uninstall or clear data to change a version label.

## Getting help safely

Send the app version, platform, exact steps and exact error to **chezburbermerch@gmail.com**.

Do not send:

- Passwords or recovery codes.
- Pairing codes or QR images.
- API keys, DuckDNS tokens or private addresses.
- Complete backups or borrower records.
- Signing files.

Use fictional examples. Read diagnostic text before you share it.
