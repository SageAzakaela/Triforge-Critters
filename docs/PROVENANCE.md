# Provenance

The December 29, 2026 extraction recovered actual local development artifacts, not a reconstruction from a feature description.

The original work proceeded through three retained stages: `wildkit/woodlife` (Light wildlife), `wildkit/nightlife` (Dark wildlife), and `critters` (catching, pets, tonics, gifts and inventory handling). The final seven files match the `AllCritters/b` handoff snapshot and the later shared TriForge checkout byte for byte.

`provenance/manifest.json` records the original bytes, SHA-256, logical origin, and upstream foundation for every preserved source, patch, and upstream notice. Machine-specific paths and private chat transcripts are omitted. `.gitattributes` prevents Git from changing line endings in the preserved files.

| Artifact | Role |
| --- | --- |
| `src/Triforge.Api/Runtime/*.cs` | Final original implementation, seven unmodified files |
| `patches/AllCritters.patch` | Full final addition for the custom terrain host without wildlife |
| `patches/CritterCare.patch` | Incremental care/catching addition for the original wildlife host |
| `archive/FieldCritters.patch` | Original Light World wildlife stage |
| `archive/DarkWildlife.patch` | Dark wildlife increment |
| `archive/AllWildlife.patch` | Combined Light/Dark wildlife stage before care |
| `provenance/host-bases.json` | Hashes of the original files modified by each final patch |
| `verification/historical-*.txt` | Selected PASS/COMPLETE lines from original local test logs, not new test executions |

The original files were uncommitted additions in the shared host, so this new repository starts its own honest extraction history. It does not invent earlier Git commits or copy unrelated host history. The broader custom host is not redistributed.
