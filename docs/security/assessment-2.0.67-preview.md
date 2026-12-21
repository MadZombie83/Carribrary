# Security assessment — Carribrary 2.0.67-preview

- **Version:** 2.0.67-preview (`home-library-native/VERSION`)
- **Commit tested:** `fa67a0030c132b68fce0f846fc83eda545af8765` (default branch `main`, 2026-12-19)
- **Assessment date:** 2026-12-21
- **Assessment ID:** SEC-ASSESS-CAR-2026-12-21-1
- **Data handled:** library catalog, borrower accounts and names, contacts, loans, holds, reading history, private borrower vault, backups, TLS keys, DuckDNS tokens, FCC reader-sync tokens
- **Important:** Automated scanning is **not** an independent third-party security certification. This report records automated tool results, triage and known gaps only.

## 1. Summary

| Item | Result |
| --- | --- |
| Release gate (`node scripts/security/release-gate.mjs`) | **PASS** (no open critical/high findings; medium/low open findings listed below) |
| Tool runs | Gitleaks pass, Semgrep pass (no ERROR-level), OSV-Scanner no findings (NuGet/Gradle not covered — SEC-CAR-014), Trivy pass, Hypothesis fuzz pass |
| Findings (register) | Critical 0, High 0, Medium 0, Low 6 open (incl. 1 coverage gap), False positives 5 (2 Gitleaks allowlisted, 3 Semgrep heuristics) |
| Not executed | OWASP ZAP baseline scan locally (no Docker locally; CI job added), full .NET/native test suite in this setup |

## 2. Tool results

All tools were installed from `docs/security/tool-versions.lock` with checksum verification. Reports were redacted.

| Tool | Version | Command | Result | Notes |
| --- | --- | --- | --- | --- |
| Gitleaks | 8.30.1 | `bash scripts/security/run-gitleaks.sh` | PASS | Initially 3 history + 2 tree hits on test fixtures (SEC-CAR-004) and 1 historical README hit (SEC-CAR-005); both verified false positives and allowlisted by exact line in `.gitleaks.toml`. Re-run: 0 findings |
| Semgrep CE | 1.190.0 | `bash scripts/security/run-semgrep.sh` | PASS (0 ERROR) | Warnings triaged in SEC-CAR-006..013 (GCM/RSA-ECB/SQL heuristics false positives with evidence; build scripts, path combines and regex need review) |
| OSV-Scanner | 2.8.0 | `bash scripts/security/run-osv.sh` | PASS (0 entries) | **Coverage gap SEC-CAR-014:** no NuGet `packages.lock.json` and no Gradle lockfile, so .NET and Android dependencies were not checked |
| Trivy | 0.77.0 | `bash scripts/security/run-trivy.sh` | PASS | Filesystem/config scan: 0 HIGH/CRITICAL, 0 other misconfigurations; no container image in repository |
| Hypothesis fuzz | 6.177.1 | `bash scripts/security/run-fuzz.sh` | PASS | 3 properties: `scripts/release_version.py` parser accepts only the documented version shape, parses every valid version, refuses out-of-range patch numbers |
| OWASP ZAP baseline | 2.17.1 image `sha256:d0fa...` | `run-zap-baseline.sh` / CI job | **NOT RUN locally** | No Docker engine in the audit environment. CI job added: builds `HomeLibrary.Server.csproj` with .NET 10 and starts a loopback server on ports 5081-5084 with a temporary data directory. First CI run verified the start command: the server listened on `http://127.0.0.1:5081/` with `HOME_LIBRARY_DATA=.zap-test-data`; no port or start-command change was needed. The scan step now runs the ZAP container with host networking and a writable report mount |
| AFL++ | — | — | NOT APPLICABLE | No C/C++ code (C#/.NET, Kotlin, Swift, Python, PowerShell, JS) |

## 3. Changes made in this setup

- Added `.github/workflows/security.yml` (Gitleaks, Semgrep, OSV-Scanner, Trivy, .NET native test suite job, loopback ZAP baseline job, release gate job). No CI workflow existed before.
- Added `.github/dependabot.yml` for NuGet (`server`, `tray`, `tests`), Gradle (`android`) and GitHub Actions, with cooldown.
- Added `.gitleaks.toml` with evidence-backed false-positive allowlists (SEC-CAR-004, SEC-CAR-005), `.githooks/pre-commit`, `scripts/security/`, `docs/security/tool-versions.lock`, and `.gitignore` entries.
- Added Hypothesis fuzz target `home-library-native/tests/fuzz/release_version_fuzz.py`.
- Rewrote `SECURITY.md` to add response-time goal, scope, safe harbor and the certification note.
- Existing Python, .NET, UI and security tests were kept as the regression suite; nothing was duplicated.

## 4. Findings and triage

Full fields are in `docs/security/findings-register.md`.

- **SEC-CAR-004/005 (false positives, allowlisted):** Turnstile test fixture values in `RegistrationProtectionTests.cs` and a historical README sentence about saving a Google Books key. Evidence recorded; allowlists match only those exact lines, so real secrets elsewhere still fail.
- **SEC-CAR-006/007 (false positives):** AES-GCM uses a cipher-generated random IV with a 128-bit tag; RSA/ECB names are used only to validate hardware-key RSA signature padding. Evidence recorded.
- **SEC-CAR-011 (false positive, verify on changes):** SQL heuristics on server data stores; flagged lines are constant SQL or parameterized helpers (`SqliteParameter.AddWithValue`), no interpolation found in these files.
- **SEC-CAR-008..010, 012, 013 (low, open):** build-time XML parsing with stdlib; subprocess calls with environment-derived arguments in build/test scripts; dynamic URL in the local regression harness; `Path.Combine` review items; RegExp from non-literal input in `catalog-import.js`. Fixes recommended; none block release.
- **SEC-CAR-014 (low, open):** add NuGet lock files (`RestorePackagesWithLockFile`) and Gradle dependency locking so OSV-Scanner can cover these dependencies.

## 5. Exclusions, tool failures and untested areas

- **Tool failures:** none during the local run.
- **Excluded from Semgrep:** `node_modules`, `.git`, `.security-tools`, `security-reports`, `docs/security`, `dist`, `build`, `release`, `.gradle`, files over 2 MB.
- **Semgrep rules:** community registry rulesets fetched at run time (engine pinned, rule content not content-pinned); no account or paid rules.
- **Untested:** OWASP ZAP baseline scan locally (no Docker; the CI start command was verified in the first CI run); full native test suite, Android/iOS builds, installers and updaters in this setup; NuGet/Gradle dependency vulnerabilities (no lockfiles).
- **No live borrower or household data was used.**

## 6. Regression and verification

- Hypothesis fuzz target: PASS (3/3 tests, 200-300 examples each).
- Existing regression suites (605+ assertions in the historical 2.0.65 run, Python/UI/security tests) are unchanged and wired into CI through the new tests job; they were not re-run in this setup because no application code changed.
- Local pipeline: `bash scripts/security/run-all.sh` → PASS (exit 0).
- Release gate: PASS. Re-run the gate after any new finding or fix.
