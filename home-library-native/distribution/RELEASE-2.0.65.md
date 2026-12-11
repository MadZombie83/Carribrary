# Carribrary 2.0.65-preview — security and accessibility

- Baseline anti-framing, content-type, referrer and permission headers now cover rejected requests and public entry points as well as authenticated pages. Existing stricter content-security policies remain in place. Same-origin camera use is preserved.
- A shared accessibility stylesheet adds visible keyboard focus, minimum control sizing, reduced-motion and forced-color support.
- Sign-in, borrower, welcome, kiosk and recovery pages gain skip navigation. Existing skip links remain.
- The mobile navigation drawer exposes its modal state and makes background page controls inert while open. Closing restores prior inert state and keyboard focus.
- Dashboard grids adapt to enlarged text using content-based breakpoints; the sidebar scales with text.
- The public library title remains keyboard-scrollable when necessary.
- The complete-recovery regression test now checks every supported format-7 release through the current version and rejects future versions.

Library/credential formats remain 7/2. Authentication, paired-device protocols and circulation permissions are unchanged. Create and verify a complete portable backup before upgrading. Earlier program-only rollback remains blocked; complete-data recovery is separate.

This is source work. No release installer was produced or published by this audit. Rebuild server packages and Android to receive the updated version and synchronized Help. Browser/PWA changes arrive from the updated server.

See [security and accessibility validation](VALIDATION-2.0.65.md). WCAG 2.2 AA is the target, not a claim of complete conformance or legal ADA certification. Native Android and real assistive-technology acceptance remain required.
