# Family Command Center link (optional)

Publisher: **Chezburber Studios**  
Support: **chezburbermerch@gmail.com**

The Family Command Center (FCC) link is optional. Carribrary works without it.

## What it does

A reader can show tracker progress on a private FCC profile. The link sends:

- Titles marked **Reading** or **Finished** in the connected Carribrary tracker.
- Current page progress.
- Reading status and finished state.

The link does **not** send:

- To Be Read entries.
- Ratings, reviews or annual reading goals.
- Loans or holds.
- Past reading sessions.
- Notes or quotes.
- Full reading history.
- Borrower contact details.

## How to link

**Household reader managed on the server:**

1. Open **Settings & Tools → Reading tracker** on the server, or **Reading** in the Android companion.
2. Choose the household reader.
3. Choose **Share with Family Command Center**.
4. Create a one-time code and enter it in FCC under **Settings → Connections → Carribrary reading**.
5. Confirm the reader and open **My Reading** in FCC.

**Borrower account:**

1. Open **Account → Connected reading**.
2. Create a one-time code and enter it in FCC under **Settings → Connections → Carribrary reading**.
3. Confirm the reader and open **My Reading** in FCC.

The link is per reader. It does not give FCC access to the library catalog or to other readers.

## After updating to 2.0.68

Create a fresh one-time code for each reader you want to reconnect in FCC. Updating removes old connected-app grants and stored link responses. Carribrary keeps the reading progress already saved in its Reading Tracker.

Deleting or blocking a borrower account ends its connected-app access and invalidates unused linking codes. Clearing completed reading history disconnects the affected reader in Carribrary. Existing backup files keep the data they held when you made them.

## Revoke the link

Open the same screen and choose **Revoke**. FCC stops receiving new progress. Data already shown in FCC follows the FCC account's own retention.

## Hosting limits

On Windows, Carribrary's **Shared HTTPS** shortcut can add a Family Command Center route only on the main Carribrary server, with Family Command Center on the same PC at its fixed local port **8123**. It is not available on Linux, Flatpak, Raspberry Pi or an additional library.

The FCC public address depends on Carribrary and its managed Caddy proxy running. If Carribrary's proxy stops, restarts or updates, the FCC public address also stops. Remove the Family Command Center route in Carribrary before you change FCC's own HTTPS setting. See [Network and remote access](NETWORK-AND-REMOTE-ACCESS.md).

## Privacy

- FCC is a separate service. Its operator and privacy policy apply.
- Carribrary sends only current tracker progress: titles marked Reading or Finished, page counts and reading status.
- No private notes, To Be Read entries, ratings, goals, loans, holds or full history leave the server through this link.
- The link does not make the FCC profile public.

## Related pages

- [Security and privacy](SECURITY-AND-PRIVACY.md)
- [Privacy policy](PRIVACY-POLICY.md)
- [Network and remote access](NETWORK-AND-REMOTE-ACCESS.md)
- [Release notes](RELEASE-NOTES.md)
