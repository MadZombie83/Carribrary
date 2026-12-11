# Security and accessibility validation — 2.0.65-preview

Audit date: December 10, 2026. Work uses a disposable copy of the current local source, temporary databases/accounts, isolated loopback ports and a test HTTPS proxy. The installed library is not used.

## Security scope

Reviewed local authentication and origin checks, public administrative API boundaries, paired-token validation, account/session tests, encrypted backups, recovery compatibility, borrower privacy and reader-link endpoint authorization. Added baseline browser protections to responses lacking a route-specific policy; stricter route policies remain unchanged. No changes to cryptography or pairing protocols.

The direct/transitive NuGet server dependency scan against the NuGet vulnerability feed reported no known vulnerable packages. This is a point-in-time advisory lookup, not proof that dependencies are vulnerability-free. An earlier sandbox restore could not reach the feed; the separate network-enabled audit completed successfully. Android manifest inspection confirms disabled cleartext traffic and app backups, a private FileProvider and a permission-protected job service. This is not an Android binary penetration test.

## Automated accessibility scope

The browser regression uses axe-core 4.11.0 with WCAG A/AA tags through 2.2. It checks local login, public welcome, borrower sign-in, companion pairing, kiosk entry, administrator Dashboard, Settings & Tools, shared catalog, signed-in borrower catalog/reading/loans/account, responsive widths, and mobile drawer focus/background isolation. Native browser keyboard controls are preserved.

Automated results cannot establish full WCAG conformance. In particular, screen-reader announcements and reading order, meaningful artwork alternatives, custom image/text contrast, voice input, switch access and full end-to-end recovery need human checks. User-selected themes and uploaded artwork can affect readability independently of the default pages.

## Before claiming conformance

- Test NVDA/Firefox or Chrome on Windows, VoiceOver/Safari on iPhone, and TalkBack/Chrome and the native Android app on a real phone.
- Complete login, catalog search, borrowing, renewal, private-list unlock, return reporting, account deletion, backup and recovery using only the keyboard/screen reader.
- Verify all built-in and representative custom themes, uploaded artwork, 200% text enlargement, 400% browser zoom/reflow, text spacing and forced colors.
- Verify labels, error associations, changing status announcements, touch targets and focus restoration after every dialog and route change.
- Retest installed PWAs in portrait/landscape and native Android with large fonts.
- Record remaining defects and retest fixes. Do not label Carribrary “ADA certified” or fully WCAG-conformant on the strength of this automated pass.

## Reproducing the browser test

Install Playwright, Chrome and axe-core as developer test tools. Set `PLAYWRIGHT_MODULE` if needed, `AXE_SOURCE` to axe-core's `axe.min.js`, `HOME_LIBRARY_DATA` to a disposable `hl-circulation-ui-*` directory, and `LIBRARY_TEST_URL` / `PUBLIC_TEST_URL` to its local admin and test HTTPS origins. Seed fictional approved accounts with the existing `--prepare-reader-link-live` test helper. Run `node tests/security-accessibility-ui.mjs`. Never use production accounts/data. The default detailed report is `/tmp/carribrary-axe-report.json`.

## Recorded results

- Full native server regression suite: **605 PASS assertions**, followed by ALL NATIVE SERVER TESTS PASSED. Includes account privacy/deletion, session revocation, circulation races, backup encryption and complete-recovery safety tests.
- Android `compileReleaseKotlin --offline`: BUILD SUCCESSFUL (3m 49s); no signed APK/AAB or physical phone test.
- Server/test compilation: zero errors. The restore recorded a sandbox feed-access warning; the separate network-enabled NuGet advisory scan completed with no reported vulnerable dependencies.
- Help, privacy, product identification, licensing and installed-guide checks passed. Canonical Help contains 100 topics and is synchronized to server, Android, iPhone and the standalone guide.
- Automated accessibility: 22 scans across entry pages, signed-in borrower views, five responsive widths and five built-in themes. Detailed node findings and incomplete/manual-review rules are retained in the audit report. Zero automated violations does not resolve rules requiring human judgment.
- Visual review caught poor enlarged-text columns despite the initial automated pass. Content-based Dashboard breakpoints and scalable sidebar width were added; final acceptance verifies the single-column layout with doubled text and no page-level horizontal overflow.
- Mobile drawer checks include its separate bottom navigation, Tab containment, Escape, modal semantics and focus restoration.

Remaining: real NVDA/VoiceOver/TalkBack testing, installed PWA/Android device acceptance, custom artwork/theme combinations, exhaustive form error announcements, and independent security review. No claim of full WCAG conformance, ADA certification or completed penetration testing is made.
