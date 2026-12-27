# Network and remote access

Publisher: **Chezburber Studios**  
Support: **chezburbermerch@gmail.com**

The server works on the local network without public access. Public HTTPS is optional. It is needed for borrower sharing, the iPhone companion and access away from home.

## Local access

| Use | Address |
|---|---|
| Server dashboard on the server computer | `http://localhost:4173` |
| Dashboard from another computer on the same network | `http://SERVER-LAN-ADDRESS:4173` |
| Android companion | `https://SERVER-LAN-ADDRESS:7443` |
| Public browser pages | `https://YOUR-HOST` |

`localhost` on a phone means the phone itself, not the server. In these examples, `YOUR-HOST` means the public hostname you created.

Guest Wi-Fi can block devices from reaching each other. Use the main home network for the first test.

## Ports

| Port | Use | Expose to the internet? |
|---|---|---|
| 4173 | Local administrator dashboard | Never |
| 4174 | Shared HTTPS local route | No |
| 7443 | Native Android phone connection | Yes, for access away from home |
| 7445 | Local helper | Never |
| 80 and 443 | Public browser HTTPS | Yes, when public sharing is enabled |

On Windows, the managed setup normally uses TCP 7443 for Android and TCP 80/443 for public HTTPS. On Linux, Flatpak and Pi, the managed proxy uses **TCP 80 → server 8080** and **TCP 443 → server 8443**. These rules are different. Do not mix them.

## Set up public HTTPS (Windows)

1. Create a hostname at [DuckDNS](https://www.duckdns.org/) if you do not have one.
2. Open **Settings & Tools → System & Advanced → Public sharing setup**.
3. Enter the full hostname and the optional private DuckDNS token.
4. Enable managed public HTTPS. Allow the verified Caddy download.
5. Save, then follow the router rules shown.
6. Test `https://YOUR-HOST` from a phone with Wi-Fi **OFF**.

## Set up public HTTPS (Linux, Flatpak, Pi)

1. Create a hostname at DuckDNS.
2. Open **Settings & Tools → System & Advanced → Public sharing setup**.
3. Enter the hostname without `https://` and the optional token.
4. Enable managed public HTTPS and allow the verified Caddy download.
5. Restart the Flatpak or the Pi service.
6. Reserve the server's local address in the router.
7. Forward **TCP 80 → 8080** and **TCP 443 → 8443**.
8. Check the saved HTTPS address and test from a phone with Wi-Fi off.

## Shared HTTPS with Family Command Center (Windows only)

Shared HTTPS lets the main Windows Carribrary server use one Caddy proxy for more than one app. Open it from **Settings & Tools → System & Advanced → Public sharing setup → Shared HTTPS**. It is not available on Linux, Flatpak, Raspberry Pi or an additional library. Do not use this shortcut on those hosts.

- **Family Command Center route:** the Family Command Center shortcut runs only on the main Windows Carribrary server. It expects Family Command Center on the same PC at its fixed local port **8123**. Linux and Pi hosts need their own HTTPS proxy.
- **Coupling:** Family Command Center's public HTTPS address depends on Carribrary running. If Carribrary or its managed Caddy proxy stops, restarts or updates, Family Command Center's public address also stops until Carribrary runs again. Carribrary's own public address uses a separate hostname on the same proxy and also depends on Carribrary running.
- **Disconnect order:** remove the Family Command Center route in Carribrary first, then change Family Command Center's own HTTPS setting. Removing the route stops that public address.
- **Other hosted apps:** any app added under **Host another app** also depends on Carribrary and its Caddy proxy running. Remove its route in Carribrary first, then change the app's own HTTPS setting.
- **Joining another host:** when Carribrary joins another app's HTTPS host, Carribrary's public address depends on that host app running. To leave, remove Carribrary's route in the host app first, then choose **Leave shared HTTPS** in Carribrary.

## Android away from home

1. Finish public HTTPS or use a public hostname that points to the server.
2. Pair the app with the public hostname and port 7443.
3. Test with Wi-Fi off. If it fails, check DNS, the router rule, the firewall and the provider.

Changing the hostname does not update a saved phone address. Pair again or update the server address.

## Certificates

- The Android app trusts its server through the pairing code. It is not the browser certificate.
- Browser pages need a valid public certificate. Do not bypass certificate warnings.
- A server identity change requires a new pairing. This protects against a fake server.
- If you use another proxy or Caddy setup, read [Advanced operations](../home-library-native/ADVANCED-OPERATIONS.md). Do not run two proxies on the same ports.

## Multiple libraries

Carribrary supports joining libraries through **Settings & Tools → System & Advanced → Libraries & network**. Follow its host or join steps. Do not enable a second independent proxy on the same ports. Two servers must not use one restored identity at the same time.

## Test checklist

1. Local dashboard opens.
2. Android shows **Connected** on home Wi-Fi.
3. Phone with Wi-Fi off reaches the public hostname.
4. A borrower link opens in a private browser window.
5. A wrong or expired link shows a clear message.
6. Ports 4173, 4174 and 7445 are closed from outside.

## If access fails

See [Troubleshooting](TROUBLESHOOTING.md). Record the exact error. Do not disable HTTPS checks, forward the administrator port or post a pairing code to get help.
