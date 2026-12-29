# Verification

## Extraction checks — December 29, 2026

The following checks were performed for this repository:

| Check | Result |
| --- | --- |
| Seven final source files versus original working copy, final handoff and later shared checkout | All seven match byte for byte |
| Original source, five patches and two upstream notices | SHA-256 and byte counts recorded for 14 preserved artifacts |
| Final combined patch versus the seven published source files | Identical source lines; original source bytes remain separately preserved |
| Final patches against reconstructed original custom-host bases | Both preflight and application tested in disposable source copies; results match original content after newline normalization |
| Isolated original custom-host compilation | Release build of `Triforge.Api` targeting `net9.0`, using SDK 10.0.403: 0 errors, 39 host warnings |
| Publication contents | Explicit file allowlist; text-only files; common credential/private-key and local-path scan |

The build used a source-only copy of the recovered custom host, without ROM data, screenshots, audio, saves or injected gameplay-test hooks. Build dependencies were restored from the host projects. Dependency security auditing was disabled for this compile-only check; this is not a vulnerability scan. The host warnings were not fixed during preservation.

Repeat the portable package checks with:

```sh
python scripts/verify.py
```

GitHub Actions runs this same check. It does not download or build the external custom host. Use `scripts/check_integration.py` for read-only checks against a separately supplied compatible host.

## Historical gameplay evidence

`verification/historical-sv-n5.txt` and `historical-sv-re5.txt` contain only PASS/COMPLETE lines selected from retained original test logs. They cover native catching, one catch per swing, reserved pet protection, interior transitions, gift/brew confirmation and cancellation, tonic effects, all 22 variants, overflow, save-slot isolation and restart restoration.

These are archived results, not newly executed gameplay tests. The original test driver, runtime, fixture data, saves and frame captures are not published. No live game/editor session, fresh graphics test or multiplayer test was run during this extraction. Installed-build behavior is not asserted by this repository.
