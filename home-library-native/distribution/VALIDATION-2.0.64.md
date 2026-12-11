# Carribrary 2.0.64-preview validation

Completed:
- Android compileReleaseKotlin with the existing JDK 17/Android SDK and offline Gradle cache passed.
- Camera preview uses CameraX COMPATIBLE rendering and a clipped, bounded preview slot.
- Close is placed in a separate fixed top row. Landscape puts scrollable controls beside the preview.
- The current scan callback is read through rememberUpdatedState so the automatic-lookup switch affects subsequent scans.
- Help and privacy synchronization checks passed.

The camera-overlay fix still needs reproduction and verification on the owner's Android phone, including multiple scans, portrait/landscape rotation and Close.
No Android emulator or physical Bluetooth scanner was used to verify this change.
Test keyboard-scanner Enter suffix, repeated identical ISBN copies, automatic lookup on/off during scanning, and manual missing-details retry before distribution.
The toggle affects new queued rows. Already pending lookups can finish.

On November 29, 2026, the owner-built Windows EXE, Linux Flatpak and Pi ARM64 DEB were extracted and audited. Payload versions, Help, license and critical web assets matched the 2.0.64 source. Both Flatpak AppStream metadata copies reported 2.0.64-preview. The scan found no known owner personal email or common credential patterns. The three server files and SHA256SUMS.txt were published as v2.0.64-preview. Physical-device acceptance is still pending.

The December 8 owner rebuild was published on December 9 with updated checksums after extraction checks against the owner's then-current local source. The original 2.0.64 tag was retained. The 2.0.65 source now includes those intervening local changes; use its validation notes for the subsequent security/accessibility audit.
