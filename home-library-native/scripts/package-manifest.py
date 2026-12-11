"""Hash the published Windows programs before NSIS packaging; contains no runtime data."""
from pathlib import Path
import hashlib,json
from release_version import read_release
from version import check_versions
root=Path(__file__).resolve().parents[1]
errors=check_versions()
if errors:raise SystemExit('Version check failed:\n'+'\n'.join(' - '+error for error in errors))
files=[]
for folder in ['server','tray']:
 for p in sorted((root/'release'/folder).rglob('*')):
  if p.is_symlink():raise ValueError('Release payload must not contain links')
  if p.is_file():files.append({'path':p.relative_to(root/'release').as_posix(),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()})
assert any(f['path']=='server/HomeLibrary.Server.dll' for f in files)
assert any(f['path']=='tray/HomeLibrary.Tray.dll' for f in files)
(root/'release/release-files.json').write_text(json.dumps({'version':read_release().full,'files':files},indent=2)+'\n')
print(f'Hashed {len(files)} Windows program files for setup verification')
