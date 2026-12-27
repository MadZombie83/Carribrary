#!/usr/bin/env python3
"""Workspace shortcut for home-library-native/scripts/version.py."""
from pathlib import Path
import subprocess
import sys

target = Path(__file__).resolve().parents[1] / "home-library-native" / "scripts" / "version.py"
raise SystemExit(subprocess.call([sys.executable, str(target), *sys.argv[1:]]))
