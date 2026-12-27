# Changelog

All dates are release build dates where known. Carribrary uses preview version names. Library format 7 and credential format 2 are current.

## 2.0.68-preview — 2026-12-27

- Connected reading shares tracker progress only: titles marked Reading or Finished, page counts and reading status. To Be Read entries, loans, holds, goals, ratings, notes, quotes and past sessions stay private.
- Updating removes old connected-app grants and stored link responses; reading progress is preserved. Reconnect Family Command Center readers with fresh one-time codes.
- Deleting or blocking a borrower account ends connected-app access and invalidates unused linking codes. Clearing completed reading history disconnects the affected reader; existing backups keep their data.
- Shared HTTPS and the Family Command Center route are Windows-only; the FCC shortcut requires FCC on the same PC at fixed port 8123 and depends on Carribrary's managed Caddy proxy.
- Documented that same-computer managed-slot recovery needs support; verified portable complete backups are the supported path to a replacement computer.
- Hardened demo-mode isolation and release checks. Automated checks passed; no 2.0.68 runtime validation record is published. Latest completed validation remains 2.0.65.

## 2.0.67-preview — 2026-12-11

- Corrected the Android "Share with Family Command Center" text. FCC shows titles, pages and finished state only.
- Synchronized Help, privacy text and Connected reading text with the 2.0.66 progress-only FCC link.
- No feature or data-format change.
- No 2.0.67 validation record is published. The 2.0.65 validation is the latest completed record.

## 2.0.66-preview

- Family Command Center link shares current titles, pages and finished state only. Ratings, goal, loans, holds, notes and full history stay in Carribrary.
- Added the one-time code link and revoke control.

## 2.0.65-preview

- Added baseline security headers.
- Added shared keyboard and forced-color styling.
- Added skip navigation and modal drawer focus isolation.
- Remaining assistive-technology testing is recorded in the accessibility checklist.

## 2.0.64-preview

- Android batch camera controls keep Close outside the preview.
- Optional automatic ISBN lookup switch remembers the tablet preference.
- Keyboard and HID scanners can submit a batch ISBN with Enter.
- Physical device tests remain required.

## 2.0.63-preview

- Generic, reciprocal Windows Shared HTTPS setup lets the app that already runs Caddy host another app.
- Existing pairings and hosting roles are preserved.

## Earlier previews

Shared browser API handling, guided independent-library setup and household reader PWA installation remain included. Older release notes in `home-library-native/distribution/` are historical records.

## Formats

| Item | Current |
|---|---|
| Library format | 7 |
| Administrator credential format | 2 |
| Complete backup archive | Portable format 2 |
| Program rollback | 2.0.68 only |
| Guided recovery sources | format 4 (2.0.43/44), 5 (2.0.45/46), 6 (2.0.47–52), 7 (2.0.53–2.0.68) |
