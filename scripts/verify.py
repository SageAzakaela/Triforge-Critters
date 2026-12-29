#!/usr/bin/env python3
"""Verify the review package without game files or third-party Python modules."""
from pathlib import Path, PurePosixPath
import hashlib
import json
import re
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
GENERATED = {
    '.gitattributes', '.gitignore', 'README.md', 'LICENSE',
    'docs/INTEGRATION.md', 'docs/ARCHITECTURE.md', 'docs/PROVENANCE.md',
    'docs/LICENSING.md', 'docs/VERIFICATION.md', 'provenance/manifest.json',
    'provenance/host-bases.json', 'verification/historical-sv-n5.txt',
    'verification/historical-sv-re5.txt', 'scripts/verify.py',
    'scripts/check_integration.py', '.github/workflows/verify.yml',
}

def require(condition, message):
    if not condition:
        raise ValueError(message)

def main():
    manifest = json.loads((ROOT / 'provenance/manifest.json').read_text(encoding='utf-8'))
    entries = manifest['files']
    paths = {entry['path'] for entry in entries}
    require(len(paths) == len(entries) == 14, 'Unexpected original artifact inventory')
    for entry in entries:
        relative = PurePosixPath(entry['path'])
        require(not relative.is_absolute() and '..' not in relative.parts, 'Unsafe manifest path')
        data = (ROOT / relative).read_bytes()
        require(len(data) == entry['bytes'], f"Size mismatch: {relative}")
        require(hashlib.sha256(data).hexdigest() == entry['sha256'], f"Original bytes changed: {relative}")
    print(f'PASS original bytes and SHA-256: {len(entries)} artifacts')

    actual = {path.relative_to(ROOT).as_posix() for path in ROOT.rglob('*')
              if path.is_file() and '.git' not in path.relative_to(ROOT).parts}
    require(actual == paths | GENERATED,
            f'Unexpected files: {sorted(actual - paths - GENERATED)}; missing: {sorted((paths | GENERATED) - actual)}')

    # Intentionally report paths/line numbers only, never the matching values.
    patterns = [
        re.compile(r'gh[pousr]_[A-Za-z0-9]{20,}'),
        re.compile(r'github_pat_[A-Za-z0-9_]{20,}'),
        re.compile(r'AKIA[A-Z0-9]{16}'),
        re.compile(r'sk-(?:proj-)?[A-Za-z0-9_-]{30,}'),
        re.compile(r'xox[baprs]-[A-Za-z0-9-]{16,}'),
        re.compile(r'-----BEGIN (?:RSA |EC |OPENSSH |DSA )?PRIVATE KEY-----'),
        re.compile(r'(?i)(?:api[_-]?key|access[_-]?token|password|client[_-]?secret)\s*[:=]\s*[\"\x27][^\"\x27\n]{12,}[\"\x27]'),
        re.compile(r'(?i)https?://[^\s/:]+:[^\s/@]+@'),
        re.compile(r'(?i)[A-Z]:[\\/](?:Users|Triforge-Scratch|Codex)[\\/]'),
    ]
    for name in sorted(actual):
        raw = (ROOT / name).read_bytes()
        require(b'\x00' not in raw, f'Binary content: {name}')
        content = raw.decode('utf-8-sig')
        for number, line in enumerate(content.splitlines(), 1):
            require(not any(pattern.search(line) for pattern in patterns),
                    f'Potential credential or local path: {name}:{number}')
    print(f'PASS allowed inventory, text-only content and credential patterns: {len(actual)} files')

    for patch in sorted((ROOT / 'patches').glob('*.patch')) + sorted((ROOT / 'archive').glob('*.patch')):
        result = subprocess.run(['git', 'apply', '--numstat', str(patch)], cwd=ROOT,
                                capture_output=True, text=True)
        require(result.returncode == 0, f'Invalid patch structure: {patch.name}')
        for line in result.stdout.splitlines():
            fields = line.split('\t')
            require(len(fields) == 3 and fields[0].isdigit() and fields[1].isdigit(),
                    f'Non-text or malformed patch: {patch.name}')
            changed = PurePosixPath(fields[2])
            require(not changed.is_absolute() and '..' not in changed.parts
                    and fields[2].startswith('src/Triforge.Api/') and fields[2].endswith('.cs'),
                    f'Unexpected patch target: {patch.name}')

    full_patch = (ROOT / 'patches/AllCritters.patch').read_text(encoding='utf-8')
    extracted = {}
    for section in full_patch.split('diff --git ')[1:]:
        lines = section.splitlines()
        if '--- /dev/null' not in lines:
            continue
        target = next(line[6:] for line in lines if line.startswith('+++ b/'))
        added = [line[1:] for line in lines if line.startswith('+') and not line.startswith('+++')]
        extracted[target] = added
    sources = {path for path in paths if path.startswith('src/')}
    require(set(extracted) == sources and len(sources) == 7, 'Combined patch/source inventory differs')
    for name, lines in extracted.items():
        require((ROOT / name).read_text(encoding='utf-8').splitlines() == lines,
                f'Patch/source content differs: {name}')
    print('PASS five text patches and all seven combined-patch/source matches')
    print('Package verified. This does not execute TriForge or prove gameplay compatibility.')

if __name__ == '__main__':
    try:
        main()
    except (ValueError, OSError, UnicodeError, KeyError) as exc:
        print(f'FAIL {exc}', file=sys.stderr)
        sys.exit(1)
