#!/usr/bin/env python3
"""Read-only preflight for an independently obtained customized TriForge tree."""
from pathlib import Path
import argparse
import hashlib
import json
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
REQUIRED = [
    'src/Triforge.Api/Triforge.Api.csproj',
    'src/Triforge.Api/Runtime/FieldTerrain.cs',
    'src/Triforge.Api/Runtime/FieldInk.cs',
    'src/Triforge.Api/Runtime/DarkForms.cs',
    'src/Triforge.Api/Runtime/FormDens.cs',
    'src/Triforge.Api/Runtime/SceneryAudio.cs',
    'src/Triforge.Api/Runtime/Sunlight.cs',
    'src/Triforge.Api/Runtime/WorldBook.cs',
    'src/Triforge.Api/Runtime/RoomBook.cs',
    'src/Triforge.Api/Runtime/MapEvents/MapEventRunner.cs',
    'src/Triforge.Api/Runtime/ModHooks.cs',
    'src/Triforge.Api/Services/Inventory.cs',
    'src/Triforge.Game/Triforge.Game.csproj',
    'src/Triforge.Engine/Triforge.Engine.csproj',
    'src/Triforge.Presentation/Triforge.Presentation.csproj',
]

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--host', required=True, type=Path)
    parser.add_argument('--patch', required=True, choices=['all', 'care'])
    args = parser.parse_args()
    host = args.host.resolve(strict=True)
    if host == ROOT or ROOT in host.parents or host in ROOT.parents:
        parser.error('Use a separate host tree, not this review repository or its parents.')
    required = list(REQUIRED)
    if args.patch == 'care':
        required.extend('src/Triforge.Api/Runtime/' + name for name in
                        ['FieldCritters.cs', 'FieldCritters.Art.cs', 'FieldCritters.Dark.cs', 'FieldCritters.DarkArt.cs'])
    missing = [name for name in required if not (host / name).is_file()]
    if missing:
        print('Missing required custom-host files:\n' + '\n'.join(missing), file=sys.stderr)
        return 1
    name = 'AllCritters' if args.patch == 'all' else 'CritterCare'
    bases = json.loads((ROOT / 'provenance/host-bases.json').read_text(encoding='utf-8'))[name]
    mismatches = []
    for entry in bases:
        same = hashlib.sha256((host / entry['path']).read_bytes()).hexdigest() == entry['sha256']
        print(('MATCH ' if same else 'REVIEW ') + entry['path'])
        if not same:
            mismatches.append(entry['path'])
    result = subprocess.run(['git', 'apply', '--check', str(ROOT / 'patches' / (name + '.patch'))],
                            cwd=host, capture_output=True, text=True)
    if result.returncode:
        print(result.stderr, file=sys.stderr)
        print('FAIL patch does not apply cleanly; host was not modified.', file=sys.stderr)
        return 1
    if mismatches:
        print('Patch checks cleanly, but original base hashes differ. Review before applying. Host was not modified.')
        return 2
    print('PASS required files, original base hashes and patch application check. Host was not modified.')
    print('Build and gameplay verification remain separate steps.')
    return 0

if __name__ == '__main__':
    try:
        sys.exit(main())
    except (OSError, ValueError) as exc:
        print(f'FAIL {exc}', file=sys.stderr)
        sys.exit(1)
