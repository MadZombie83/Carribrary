# Carribrary publication plan — current 2.0.68-preview preparation

Developer: **Chezburber Studios**. Owner GitHub account: **MadZombie83**.
Repository: **MadZombie83/Carribrary**, public.
Approved public support: **chezburbermerch@gmail.com**.

## Distribution and price

Owner-confirmed Android base price: **US$15.00, one-time paid download** through Google Play. This supersedes earlier US$5 drafts. Review regional prices/taxes and current service fees in Play Console. No subscription or additional in-app purchase is required for the current model. Editing source or this plan does not set a Play Console price or publish a listing.

The self-hosted server is free, source-available and proprietary under LICENSE.txt. Normal server downloads are the Windows EXE, Linux Flatpak and Pi ARM64 DEB on official GitHub Releases. Borrower browser/PWA access remains free. The paid Android app is an optional librarian interface; the server's browser dashboard functions without it. Explain the requirement for a running server before purchase. No new paid PWA or licensing enforcement feature is authorized by this pricing decision.

Keep the Play AAB and private signing material out of public GitHub Releases. The signed 2.0.68-preview preview APK is published on the GitHub preview release for direct testing; the Play AAB is uploaded privately to Play Console. Invited testers use the developer's Play testing invitation or separate ANDROID-TESTING.md instructions. Keep source-build instructions separate from normal installation.

## Identity, privacy and licensing

- Use Chezburber Studios and the dedicated public support address. Do not infer a personal address or copy the computer's Git email into public materials.
- Use the verified GitHub noreply identity for commits. Audit staged source and final release assets for private keys, credentials, live records and personal contact information.
- Review the actual Play Console public developer/profile disclosures before publication. Supply real required legal/payment details through the owner's account; source edits do not complete that process.
- Current proprietary terms, dependency attribution inventory and remaining legal/final-artifact checks are in PUBLISHING-AND-LICENSE-REVIEW.md. Preserve third-party notices and MPL-covered source rights.

## Current state and release gates

Source and documentation are published in the public Carribrary repository. The 2.0.68-preview server installers and signed Android preview APK are public preview downloads. The Google Play listing is not published, and no live price has been changed by this update.

Before publication: complete account/payment setup and identity review; verify the final signed artifacts and upgrade path; finish owner device/package acceptance; prepare reviewer access, actual screenshots and public download/privacy/account-deletion URLs; complete required Play testing and submission. Features remain frozen.

Current public documentation is in `../../docs/`. Reviewer access is still a blocker: the demo library server and its public address do not exist yet.

The intended store listing uses US$15.00 as its base price; customer-facing Help refers to Google Play for actual availability and local pricing so it does not become a stale price label. See play-store/START-HERE.md and STORE-LISTING.md for the owner submission workflow and draft copy.

## Official references

- Paid-app pricing: https://support.google.com/googleplay/android-developer/answer/6334373
- Developer information: https://support.google.com/googleplay/android-developer/answer/13628312
- Service fees: https://support.google.com/googleplay/android-developer/answer/112622
- Git email privacy: https://docs.github.com/en/account-and-profile/how-tos/email-preferences/setting-your-commit-email-address
