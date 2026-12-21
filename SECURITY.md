# Security policy

Carribrary is a self-hosted library server for physical books. It stores a
household or organization library catalog, borrower accounts, loans, holds,
reading history, private borrower vault entries and backups. Treat all of that
data as private.

## Report a vulnerability privately

Email **chezburbermerch@gmail.com** with the subject **Carribrary security report**.
Do not open a public issue for a suspected vulnerability. Please do not post
exploit details, live credentials, private library links, borrower data,
backups or household details.

If a credential was exposed, revoke or rotate it with the relevant service and
remove the public post. Deleting a post does not invalidate a credential or
erase copies that others may have made.

## What to include

- The affected version (`home-library-native/VERSION`) or commit.
- The affected part: server, installer, PWA, Android librarian app, iOS
  companion, FCC reading sync, or build/release scripts.
- Safe steps to reproduce using **fictional data** only (for example the demo
  library or a new test library).
- The impact you expect, and any proof-of-concept you can share safely.
- Your preferred contact name and whether you want credit.

Never send passwords, private signing keys, real borrower names, personal
records, library backups, enrollment codes, DuckDNS tokens or TLS private keys.

## Response time goal

Chezburber Studios is a small independent studio. We aim to:

- acknowledge a private report within **3 business days**;
- give an initial assessment (scope, severity, next step) within **10 business days**;
- tell you when a fix or mitigation is planned or released.

These are goals, not guarantees. There is no paid bounty program.

## Scope

In scope: source in this repository, server and installer packages built from
it, borrower and administrator authentication, the private vault, backup and
recovery flows, network hosting and reverse-proxy setup, Android and iOS
companions, and FCC reading integration.

Out of scope: vulnerabilities in third-party dependencies (report them
upstream; tell us so we can update), attacks that need physical access to an
unlocked device, denial of service against a library you do not own, social
engineering, and issues in the source-available license terms.

## Safe harbor

We support good-faith security research. If you test only on your own test
install with fictional data, do not access other people's servers or records,
do not destroy or change data that is not yours, and give us a reasonable time
to fix the issue before public disclosure, Chezburber Studios will not pursue
legal action against you for that research. This safe harbor does not protect
actions that break the law, violate privacy or harm other users.

## Automated scanning is not a security certification

This repository uses automated tools (Gitleaks, Semgrep Community Edition,
OSV-Scanner, Trivy, OWASP ZAP and Hypothesis fuzzing) in CI, in local scripts
and in a pre-commit hook. Automated scan results help find issues, but they are
**not** an independent third-party security audit, penetration test or
certification. A clean scan does not prove that the software is secure.

See [docs/security/assessment-2.0.67-preview.md](docs/security/assessment-2.0.67-preview.md)
for the current security assessment and [docs/security/findings-register.md](docs/security/findings-register.md)
for open findings. Run the local pipeline with `bash scripts/security/run-all.sh`.
