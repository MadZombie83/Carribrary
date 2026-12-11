#!/usr/bin/env python3
"""Check or bump the single Carribrary release version."""
from __future__ import annotations

import argparse
import json
import os
import re
import subprocess
import sys
from pathlib import Path

from release_version import PROJECT, Release, VERSION_FILE, parse, read_release

ROOT = PROJECT.parent

SIMPLE_FILES = [
    "server/SetupStatus.cs",
    "server/HomeLibrary.Server.csproj",
    "tray/HomeLibrary.Tray.csproj",
    "android/app/build.gradle.kts",
    "installer/HomeLibrary.nsi",
    "installer/Install-Managed.ps1",
    "installer/Recover-Previous.ps1",
    "installer/Recovery.Core.ps1",
    "server/RecoveryCompatibility.cs",
    "assets/help.json",
    "BUILD-LOCALLY.md",
    "DEVELOPMENT.md",
    "START-HERE.txt",
    "INSTALLER-GUIDE.txt",
    "ADVANCED-OPERATIONS.md",
    "FEATURE-FREEZE.md",
    "distribution/INSTALLED-README.md",
    "play-store/DATA-SAFETY-DRAFT.md",
    "play-store/STORE-LISTING.md",
    "linux/README.md",
    "ios/README.md",
]

SOURCE_FILES = [
    "Build-Carribrary.py",
    "scripts/sync-help.py",
    "scripts/package-manifest.py",
    "scripts/build-release.py",
    "scripts/package-source.py",
    "scripts/build-quick-start-pdf.py",
    "linux/build-packages.py",
    "tests/flatpak-metadata.py",
    "tests/help-documentation.py",
]


def _text(path: Path) -> str:
    with path.open("r", encoding="utf-8", newline="") as handle:
        return handle.read()


def _write(path: Path, text: str) -> None:
    with path.open("w", encoding="utf-8", newline="") as handle:
        handle.write(text)


def _expect(errors: list[str], relative: str, needle: str, label: str | None = None) -> None:
    path = PROJECT / relative
    if not path.is_file():
        errors.append(f"{relative}: file is missing")
    elif needle not in _text(path):
        errors.append(f"{relative}: expected {label or repr(needle)}")


def _expect_root(errors: list[str], path: Path, needle: str, label: str | None = None) -> None:
    if not path.is_file():
        errors.append(f"{path.name}: file is missing")
    elif needle not in _text(path):
        errors.append(f"{path.name}: expected {label or repr(needle)}")


def _expect_file(errors: list[str], path: Path) -> None:
    if not path.is_file():
        errors.append(f"{path.name}: file is missing")


def _run(errors: list[str], notes: list[str], relative: str, label: str) -> None:
    env = os.environ.copy()
    env["PYTHONUTF8"] = "1"
    result = subprocess.run(
        [sys.executable, str(PROJECT / relative)],
        cwd=PROJECT,
        env=env,
        encoding="utf-8",
        errors="replace",
        capture_output=True,
    )
    if result.returncode:
        detail = (result.stdout + result.stderr).strip()
        errors.append(f"{label} failed:\n{detail}")
    elif result.stdout.strip():
        notes.append(result.stdout.strip())


def check_versions() -> list[str]:
    release = read_release()
    errors: list[str] = []
    notes: list[str] = []

    raw = VERSION_FILE.read_text(encoding="utf-8")
    if raw.strip() != release.full or raw.count("\n") > 1:
        errors.append("VERSION: use one version line with no blank lines")

    _expect(errors, "server/SetupStatus.cs", f'public const string Version="{release.full}";')
    _expect(errors, "server/SetupStatus.cs", f"compatible {release.base} format-7 programs")
    _expect(errors, "server/HomeLibrary.Server.csproj", f"<Version>{release.base}</Version>")
    _expect(errors, "tray/HomeLibrary.Tray.csproj", f"<Version>{release.base}</Version>")
    _expect(
        errors,
        "android/app/build.gradle.kts",
        f'versionCode={release.android_code}; versionName="{release.full}"',
    )
    _expect(errors, "installer/HomeLibrary.nsi", f'!define OUTPUT "../../Carribrary-Setup-{release.full}.exe"')
    _expect(errors, "installer/HomeLibrary.nsi", f'VIProductVersion "{release.nsis_version}"')
    _expect(errors, "installer/HomeLibrary.nsi", f'VIAddVersionKey "FileVersion" "{release.full}"')
    _expect(errors, "installer/HomeLibrary.nsi", f'WriteRegStr HKLM "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\HomeLibraryNative" "DisplayVersion" "{release.full}"')
    _expect(errors, "installer/Install-Managed.ps1", f"$Release.version -ne '{release.full}'")
    _expect(errors, "installer/Recover-Previous.ps1", f"Supported program versions: {release.base} only (library format 7)")
    _expect(errors, "installer/Recovery.Core.ps1", f"return $Version -match '^{release.regex_base}(?:[.+-].*)?$'")
    _expect(
        errors,
        "server/RecoveryCompatibility.cs",
        f"7=>patch>=53&&patch<={release.patch},",
        f"7=>patch>=53&&patch<={release.patch},",
    )

    try:
        help_data = json.loads(_text(PROJECT / "assets/help.json"))
    except (OSError, json.JSONDecodeError) as error:
        errors.append(f"assets/help.json: {error}")
    else:
        if help_data.get("release") != release.base:
            errors.append(f"assets/help.json: release must be {release.base}")
        topics = help_data.get("topics", [])
        about = next(
            (topic.get("body", "") for topic in topics if topic.get("title", "").startswith("About Carribrary")),
            "",
        )
        if not about.startswith(f"Carribrary {release.full}\n"):
            errors.append(f"assets/help.json: About must start with Carribrary {release.full}")
        body = "\n".join(topic.get("body", "") for topic in topics)
        for needle in (
            f"These instructions describe {release.base}.",
            f"Carribrary-Setup-{release.full}.exe",
            f"Carribrary-Linux-x86_64-{release.full}.flatpak",
            f"Carribrary-Pi-ARM64-{release.full}.deb",
        ):
            if needle not in body:
                errors.append(f"assets/help.json: expected {needle}")

    _expect(errors, "README.md", f"# Carribrary {release.base}")
    _expect(errors, "README.md", f"[current Help](../Carribrary-Help-{release.base}.md)")
    _expect(errors, "README.md", f"[{release.base} release notes](distribution/RELEASE-{release.base}.md)")
    _expect(errors, "README.md", f"[current release notes](distribution/RELEASE-{release.base}.md)")
    _expect(errors, "README.md", f"No {release.base} validation record is published yet.")
    _expect(errors, "README.md", f"Program-only recovery currently accepts {release.base};")
    _expect(errors, "README.md", f"Use the {release.base} guide above.")
    _expect(errors, "README.md", f"**{release.base}:**")
    _expect(errors, "BUILD-LOCALLY.md", f"# Build Carribrary {release.base} locally")
    _expect(errors, "DEVELOPMENT.md", f"# Feature freeze — current {release.base}")
    _expect(errors, "START-HERE.txt", f"CARRIBRARY {release.base} — START HERE")
    _expect(errors, "START-HERE.txt", f"Carribrary-Setup-{release.full}.exe")
    _expect(errors, "START-HERE.txt", f"Carribrary-Linux-x86_64-{release.full}.flatpak")
    _expect(errors, "START-HERE.txt", f"Carribrary-Pi-ARM64-{release.full}.deb")
    _expect(errors, "INSTALLER-GUIDE.txt", f"CARRIBRARY {release.base} — INSTALL, CONNECT AND UPDATE")
    _expect(errors, "INSTALLER-GUIDE.txt", f"Open Carribrary-Setup-{release.full}.exe")
    _expect(errors, "INSTALLER-GUIDE.txt", f"{release.base} uses library format 7")
    _expect(errors, "INSTALLER-GUIDE.txt", f"(currently {release.base})")
    _expect(errors, "ADVANCED-OPERATIONS.md", f"# Advanced operations — Carribrary {release.base}")
    _expect(errors, "ADVANCED-OPERATIONS.md", f"Program-only rollback currently permits {release.base};")
    _expect(errors, "ADVANCED-OPERATIONS.md", f"format-7 2.0.53–{release.base}")
    _expect(errors, "ADVANCED-OPERATIONS.md", f"Carribrary-Pi-ARM64-{release.full}.deb")
    _expect(errors, "FEATURE-FREEZE.md", f"current {release.base} feature set")
    _expect(errors, "FEATURE-FREEZE.md", f"version {release.base};")
    _expect(errors, "FEATURE-FREEZE.md", f"through {release.base}.")
    _expect(errors, "distribution/INSTALLED-README.md", f"# Carribrary {release.base} — installed server")
    _expect(errors, "linux/README.md", f"# Linux and Raspberry Pi — Carribrary {release.base}")
    _expect(errors, "linux/README.md", f"[current Help](../../Carribrary-Help-{release.base}.md)")
    _expect(errors, "linux/README.md", f"Carribrary-Linux-x86_64-{release.full}.flatpak")
    _expect(errors, "linux/README.md", f"Carribrary-Pi-ARM64-{release.full}.deb")
    _expect(errors, "ios/README.md", f"# iPhone access — Carribrary {release.base}")
    _expect(errors, "ios/README.md", f"[current Help](../../Carribrary-Help-{release.base}.md)")
    _expect(errors, "play-store/DATA-SAFETY-DRAFT.md", f"CURRENT REVIEW TARGET: Carribrary {release.base}.")
    _expect(errors, "play-store/STORE-LISTING.md", f"CURRENT REVIEW TARGET: Carribrary {release.base}.")
    _expect_root(errors, ROOT / f"Carribrary-Help-{release.base}.md", f"# Carribrary help — {release.base}")
    _expect(errors, "linux/build-packages.py", f"Version: {{release.deb_version}}")
    _expect(errors, "linux/build-packages.py", "Carribrary-Pi-ARM64-{version}.deb")
    _expect(errors, "linux/build-packages.py", "Carribrary-Linux-x86_64-{version}.flatpak")
    note_path = PROJECT / "distribution" / f"RELEASE-{release.base}.md"
    _expect_file(errors, note_path)
    readme_text = _text(PROJECT / "README.md")
    note_text = _text(note_path) if note_path.is_file() else ""
    if "Describe this release." in readme_text or "Describe this release." in note_text:
        notes.append("WARNING: release notes still contain the bump placeholder.")

    for relative in SOURCE_FILES:
        _expect(errors, relative, "read_release", "must read the single VERSION source")

    _run(errors, notes, "scripts/sync-help.py", "help synchronization")
    _run(errors, notes, "tests/flatpak-metadata.py", "Flatpak metadata")

    if not errors:
        print(
            f"PASS release {release.full} is consistent across server, installer, Android, "
            "Flatpak, Pi, help and docs."
        )
        for note in notes:
            print(note)
    return errors


def _replace_version(text: str, old: Release, new: Release) -> str:
    text = text.replace(old.full, new.full)
    text = text.replace(old.regex_base, new.regex_base)
    text = re.sub(rf"(?<![\d.]){re.escape(old.nsis_version)}(?![\d.])", new.nsis_version, text)
    text = re.sub(rf"(?<![\d.\\]){re.escape(old.base)}(?![\d\-])", new.base, text)
    text = re.sub(rf"(?<!\d){old.android_code}(?!\d)", str(new.android_code), text)
    text = re.sub(rf"7=>patch>=53&&patch<={old.patch},", f"7=>patch>=53&&patch<={new.patch},", text)
    return text


def _bump_readme(text: str, old: Release, new: Release) -> str:
    replacements = [
        (f"# Carribrary {old.base}", f"# Carribrary {new.base}"),
        (f"Carribrary-Help-{old.base}.md", f"Carribrary-Help-{new.base}.md"),
        (
            f"[{old.base} release notes](distribution/RELEASE-{old.base}.md)",
            f"[{new.base} release notes](distribution/RELEASE-{new.base}.md)",
        ),
        (
            f"[current release notes](distribution/RELEASE-{old.base}.md)",
            f"[current release notes](distribution/RELEASE-{new.base}.md)",
        ),
        (
            f"No {old.base} validation record",
            f"No {new.base} validation record",
        ),
        (
            f"Program-only recovery currently accepts {old.base}",
            f"Program-only recovery currently accepts {new.base}",
        ),
        (f"Use the {old.base} guide above", f"Use the {new.base} guide above"),
    ]
    for old_text, new_text in replacements:
        text = text.replace(old_text, new_text)
    marker = "## Recent source changes\n\n"
    if f"**{new.base}:**" not in text:
        if marker not in text:
            raise ValueError("README.md is missing the Recent source changes section")
        text = text.replace(marker, marker + f"- **{new.base}:** Describe this release.\n", 1)
    return text


def bump(version_text: str, dry_run: bool = False) -> int:
    old = read_release()
    try:
        new = parse(version_text)
    except ValueError as error:
        print(str(error), file=sys.stderr)
        return 2
    if new.full == old.full:
        print(f"Version is already {new.full}.", file=sys.stderr)
        return 2
    if new.patch <= old.patch:
        print("New patch number must be greater than the current patch number.", file=sys.stderr)
        return 2

    required = SIMPLE_FILES + ["README.md"]
    missing = [relative for relative in required if not (PROJECT / relative).is_file()]
    if missing:
        print("Missing versioned files: " + ", ".join(missing), file=sys.stderr)
        return 1

    changes: list[tuple[Path, str]] = []
    unchanged: list[str] = []
    for relative in SIMPLE_FILES:
        path = PROJECT / relative
        before = _text(path)
        after = _replace_version(before, old, new)
        if after == before:
            unchanged.append(relative)
        else:
            changes.append((path, after))

    readme_path = PROJECT / "README.md"
    readme_before = _text(readme_path)
    try:
        readme_after = _bump_readme(readme_before, old, new)
    except ValueError as error:
        print(str(error), file=sys.stderr)
        return 1
    if readme_after == readme_before:
        unchanged.append("README.md")
    else:
        changes.append((readme_path, readme_after))

    if unchanged:
        print("These files do not contain the old version. Fix drift before bumping:", file=sys.stderr)
        for relative in unchanged:
            print(" - " + relative, file=sys.stderr)
        return 1

    note = PROJECT / "distribution" / f"RELEASE-{new.base}.md"
    note_created = not note.exists()
    if dry_run:
        print(f"Would change {len(changes)} files and write VERSION {new.full}.")
        for path, _ in changes:
            print(" - " + str(path.relative_to(ROOT)))
        if not note.exists():
            print(" - would create " + str(note.relative_to(ROOT)))
        print("Dry run: no files changed.")
        return 0

    for path, text in changes:
        _write(path, text)
    _write(VERSION_FILE, new.full + "\n")
    if note_created:
        _write(
            note,
            f"# Carribrary {new.full} — release notes\n\n"
            "- Describe this release.\n\n"
            f"Validation: no {new.base} validation record is published yet.\n",
        )

    env = os.environ.copy()
    env["PYTHONUTF8"] = "1"
    sync = subprocess.run(
        [sys.executable, str(PROJECT / "scripts/sync-help.py")],
        cwd=PROJECT,
        env=env,
    )
    if sync.returncode:
        print("Version files changed, but help synchronization failed.", file=sys.stderr)
        return 1

    errors = check_versions()
    if errors:
        print(f"Version files changed to {new.full}, but the check failed:", file=sys.stderr)
        for error in errors:
            print(" - " + error, file=sys.stderr)
        return 1
    print(f"Changed {len(changes) + 1} core files to {new.full}; help copies and HTML footers were synchronized.")
    if note_created:
        print("Review the new release note: " + str(note.relative_to(ROOT)))
    print("Run the same check before every package: python3 scripts/version.py check")
    return 0


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("check", help="Check every version reference.")
    bump_parser = commands.add_parser("bump", help="Update every version reference.")
    bump_parser.add_argument("version", help="New version, for example 2.0.68-preview")
    bump_parser.add_argument("--dry-run", action="store_true", help="Show changes without writing.")
    args = parser.parse_args()

    if args.command == "check":
        errors = check_versions()
        if errors:
            print("Version check failed:", file=sys.stderr)
            for error in errors:
                print(" - " + error, file=sys.stderr)
            return 1
        return 0
    return bump(args.version, args.dry_run)


if __name__ == "__main__":
    raise SystemExit(main())
