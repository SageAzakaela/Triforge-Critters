# Licensing and publication review

## Findings

The recovered TriForge checkout has an MIT license, copyright 2026 Lejiww. Its license was checked against the upstream file at commit `9f215f3b7c00760070d196a108600cbb7b269040`. Exact local copies of that license and the upstream third-party notices are retained in `licenses/`.

The Critters additions were local files without their own explicit license grant. This extraction therefore does not attach MIT or another new license to those additions. [LICENSE](../LICENSE) records that scope; a future license choice belongs to the repository owner. The preserved upstream MIT grant continues to apply to its covered code/context.

The original artwork is encoded in the two C# picture files as palettes and pixel patterns, not loaded from an extracted sprite sheet. It is preserved as part of the original source. No standalone art pack, third-party illustration, or generated preview is published.

## Exclusions

Only reviewed source files, original text patches, notices, selected test-result lines and new documentation/verification scripts were copied. The publication omits:

- ROMs and derived data, including `zelda3_assets.dat` and fixtures.
- Runtime/game DLLs, executables, native libraries, build caches and debug symbols.
- Music, voices, ambience and other audio, including unrelated Goddess content.
- Screenshots or raw frame captures that may contain host/game artwork.
- Save files, profiles, logs containing machine paths, environment files and credentials.
- The complete custom host, unrelated features, and original repository history.

The package verifier checks an explicit allowed-file list, original hashes, UTF-8 content, patch/source consistency, and common credential/private-key patterns. A clean pattern scan is evidence about the included files, not a guarantee about every possible secret format or a legal opinion about external materials. Host dependencies must be obtained and used under their own terms.
