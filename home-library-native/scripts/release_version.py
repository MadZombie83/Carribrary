"""Read the single Carribrary release version from VERSION."""
from dataclasses import dataclass
from pathlib import Path
import re

PROJECT = Path(__file__).resolve().parents[1]
VERSION_FILE = PROJECT / "VERSION"
_PATTERN = re.compile(r"^2\.0\.(\d+)(-preview)?$")


@dataclass(frozen=True)
class Release:
    full: str
    base: str
    patch: int
    android_code: int
    nsis_version: str
    deb_version: str
    regex_base: str


def parse(text: str) -> Release:
    text = text.strip()
    match = _PATTERN.fullmatch(text)
    if not match:
        raise ValueError("VERSION must look like 2.0.67-preview (major 2, minor 0).")
    patch = int(match.group(1))
    if not 1 <= patch <= 9999:
        raise ValueError("VERSION patch must be between 1 and 9999.")
    base = f"2.0.{patch}"
    return Release(
        full=text,
        base=base,
        patch=patch,
        android_code=20000 + patch,
        nsis_version=f"{base}.0",
        deb_version=f"{base}~preview" if text.endswith("-preview") else base,
        regex_base=re.escape(base),
    )


def read_release(version_file: Path = VERSION_FILE) -> Release:
    version_file = Path(version_file)
    try:
        text = version_file.read_text(encoding="utf-8")
    except FileNotFoundError:
        raise SystemExit(f"Missing version file: {version_file}") from None
    if not text.strip():
        raise SystemExit(f"Version file is empty: {version_file}")
    try:
        return parse(text)
    except ValueError as error:
        raise SystemExit(f"{version_file}: {error}") from None

