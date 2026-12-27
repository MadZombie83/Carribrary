#!/usr/bin/env python3
"""Check version failures and a real bump in a temporary copy."""
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest

root = Path(__file__).resolve().parents[1]

ignored = shutil.ignore_patterns(
    "release",
    ".build-cache",
    "bin",
    "obj",
    "build",
    ".gradle",
    "__pycache__",
    "local.properties",
    "*.apk",
    "*.aab",
    "*.exe",
    "*.flatpak",
    "*.deb",
)

CORE_FILES = [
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
    "README.md",
]


def copy_project(temp):
    copy = Path(temp) / "source"
    shutil.copytree(root, copy, ignore=ignored)
    version = (copy / "VERSION").read_text(encoding="utf-8").strip()
    base = version.split("-")[0]
    shutil.copy2(
        root.parent / f"Carribrary-Help-{base}.md",
        copy.parent / f"Carribrary-Help-{base}.md",
    )
    return copy, version, base


def run(copy, *args):
    return subprocess.run(
        [sys.executable, str(copy / "scripts/version.py"), *args],
        cwd=copy,
        encoding="utf-8",
        capture_output=True,
    )


def check(copy):
    return run(copy, "check")


def snapshot(copy):
    return {
        relative: (copy / relative).read_text(encoding="utf-8")
        for relative in CORE_FILES
    }


def snapshot_project(root):
    return {
        str(path.relative_to(root)): path.read_bytes()
        for path in root.rglob("*")
        if path.is_file() and "__pycache__" not in path.parts and path.suffix != ".pyc"
    }


class VersionCheckTests(unittest.TestCase):
    def test_deliberate_mismatch_fails(self):
        with tempfile.TemporaryDirectory(prefix="carribrary-version-test-") as temp:
            copy, version, base = copy_project(temp)
            passed = check(copy)
            self.assertEqual(passed.returncode, 0, passed.stdout + passed.stderr)

            major, minor, patch = base.split(".")
            wrong = f"{major}.{minor}.{int(patch) + 1}-preview"
            setup = copy / "server/SetupStatus.cs"
            text = setup.read_text(encoding="utf-8")
            pattern = f'Version="{version}"'
            self.assertEqual(text.count(pattern), 1)
            setup.write_text(text.replace(pattern, f'Version="{wrong}"', 1), encoding="utf-8")

            failed = check(copy)
            self.assertNotEqual(failed.returncode, 0)
            self.assertIn("server/SetupStatus.cs", failed.stdout + failed.stderr)

    def test_missing_readme_reports_error(self):
        with tempfile.TemporaryDirectory(prefix="carribrary-version-test-") as temp:
            copy, _, _ = copy_project(temp)
            (copy / "README.md").unlink()

            failed = check(copy)
            output = failed.stdout + failed.stderr
            self.assertNotEqual(failed.returncode, 0)
            self.assertIn("README.md", output)
            self.assertNotIn("Traceback", output)


class VersionBumpTests(unittest.TestCase):
    def test_real_bump_updates_all_core_files_and_note(self):
        with tempfile.TemporaryDirectory(prefix="carribrary-version-bump-") as temp:
            copy, _, base = copy_project(temp)
            major, minor, patch = base.split(".")
            new_patch = int(patch) + 1
            new_base = f"{major}.{minor}.{new_patch}"
            new_full = f"{new_base}-preview"
            note = copy / "distribution" / f"RELEASE-{new_base}.md"
            self.assertEqual(len(CORE_FILES), 22)
            self.assertFalse(note.exists())
            before = snapshot(copy)

            bumped = run(copy, "bump", new_full)
            self.assertEqual(bumped.returncode, 0, bumped.stdout + bumped.stderr)
            self.assertIn(f"Changed 23 core files to {new_full}", bumped.stdout)
            self.assertIn("Review the new release note:", bumped.stdout)
            self.assertEqual((copy / "VERSION").read_text(encoding="utf-8"), new_full + "\n")

            for relative in CORE_FILES:
                after = (copy / relative).read_text(encoding="utf-8")
                self.assertNotEqual(after, before[relative], relative)

            self.assertTrue(note.is_file())
            note_text = note.read_text(encoding="utf-8")
            self.assertIn(f"# Carribrary {new_full} — release notes", note_text)
            self.assertIn("- Describe this release.", note_text)
            self.assertIn(f"Validation: no {new_base} validation record is published yet.", note_text)

            help_file = copy.parent / f"Carribrary-Help-{new_base}.md"
            self.assertTrue(help_file.is_file())
            self.assertTrue(
                help_file.read_text(encoding="utf-8").startswith(
                    f"# Carribrary help — {new_base}\n"
                )
            )

            passed = check(copy)
            self.assertEqual(passed.returncode, 0, passed.stdout + passed.stderr)
            self.assertIn(f"PASS release {new_full} is consistent", passed.stdout)


class VersionBumpRefusalTests(unittest.TestCase):
    def assert_refused_quietly(self, result, copy, before):
        self.assertNotIn("Changed", result.stdout)
        self.assertEqual(snapshot_project(copy.parent), before)

    def test_same_version_is_refused(self):
        with tempfile.TemporaryDirectory(prefix="carribrary-version-refuse-") as temp:
            copy, version, _ = copy_project(temp)
            before = snapshot_project(copy.parent)

            result = run(copy, "bump", version)
            self.assertEqual(result.returncode, 2)
            self.assertIn(f"Version is already {version}.", result.stderr)
            self.assert_refused_quietly(result, copy, before)

    def test_lower_patch_is_refused(self):
        with tempfile.TemporaryDirectory(prefix="carribrary-version-refuse-") as temp:
            copy, _, base = copy_project(temp)
            major, minor, patch = base.split(".")
            lower_patch = int(patch) - 1
            if lower_patch < 0:
                self.skipTest("A patch 0 release has no lower patch.")
            lower = f"{major}.{minor}.{lower_patch}-preview"
            before = snapshot_project(copy.parent)

            result = run(copy, "bump", lower)
            self.assertEqual(result.returncode, 2)
            self.assertIn(
                "New patch number must be greater than the current patch number.",
                result.stderr,
            )
            self.assert_refused_quietly(result, copy, before)

    def test_core_file_without_old_version_is_refused(self):
        with tempfile.TemporaryDirectory(prefix="carribrary-version-refuse-") as temp:
            copy, _, base = copy_project(temp)
            major, minor, patch = base.split(".")
            new_full = f"{major}.{minor}.{int(patch) + 1}-preview"
            new_base = f"{major}.{minor}.{int(patch) + 1}"
            note = copy / "distribution" / f"RELEASE-{new_base}.md"
            self.assertFalse(note.exists())

            setup = copy / "server/SetupStatus.cs"
            setup.write_text(
                "namespace HomeLibrary;\n\n"
                "public static class SetupStatus\n"
                "{\n"
                '    public const string Version = "0.0.0-preview";\n'
                "}\n",
                encoding="utf-8",
            )
            before = snapshot_project(copy.parent)

            result = run(copy, "bump", new_full)
            self.assertEqual(result.returncode, 1)
            self.assertIn(
                "These files do not contain the old version. Fix drift before bumping:",
                result.stderr,
            )
            self.assertIn("server/SetupStatus.cs", result.stderr)
            self.assert_refused_quietly(result, copy, before)


if __name__ == "__main__":
    unittest.main()
