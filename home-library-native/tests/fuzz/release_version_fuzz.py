"""Fuzz target: Carribrary release version parser (Hypothesis).

Synthetic text only. Runs with the local Python fuzz venv:
  SECURITY_TOOLS_DIR=.security-tools .security-tools/python-fuzz-venv/bin/python \
    -m unittest discover -s home-library-native/tests/fuzz -p '*_fuzz.py' -v
or through scripts/security/run-fuzz.sh.
"""
import sys
import unittest
from pathlib import Path

from hypothesis import given, settings, strategies as st

SCRIPTS = Path(__file__).resolve().parents[2] / "scripts"
sys.path.insert(0, str(SCRIPTS))

import release_version  # noqa: E402


class ReleaseVersionFuzz(unittest.TestCase):
    @settings(max_examples=300, deadline=None)
    @given(st.text(max_size=80))
    def test_parse_only_accepts_the_documented_shape(self, text):
        try:
            release = release_version.parse(text)
        except ValueError:
            return
        self.assertRegex(release.full, r"^2\.0\.[1-9][0-9]{0,3}(-preview)?$")
        self.assertEqual(release.base, f"2.0.{release.patch}")
        self.assertEqual(release.android_code, 20000 + release.patch)
        self.assertEqual(release.nsis_version, f"{release.base}.0")
        if release.full.endswith("-preview"):
            self.assertEqual(release.deb_version, f"{release.base}~preview")
        else:
            self.assertEqual(release.deb_version, release.base)

    @settings(max_examples=200, deadline=None)
    @given(st.integers(min_value=1, max_value=9999), st.booleans())
    def test_every_valid_version_parses(self, patch, preview):
        text = f"2.0.{patch}" + ("-preview" if preview else "")
        release = release_version.parse(text)
        self.assertEqual(release.full, text)
        self.assertEqual(release.patch, patch)
        self.assertEqual(release.android_code, 20000 + patch)

    @settings(max_examples=100, deadline=None)
    @given(st.integers(min_value=-5000, max_value=20000), st.booleans())
    def test_out_of_range_patch_numbers_are_refused(self, patch, preview):
        if 1 <= patch <= 9999:
            return
        text = f"2.0.{patch}" + ("-preview" if preview else "")
        with self.assertRaises(ValueError):
            release_version.parse(text)


if __name__ == "__main__":
    unittest.main()
