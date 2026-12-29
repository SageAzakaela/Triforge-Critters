# Setup and integration

## Compatibility boundary

The recovered host identifies itself as TriForge **1.0.5**, Mod API **14.4**, targeting **net9.0**. Its upstream Git HEAD was `9f215f3b7c00760070d196a108600cbb7b269040`. That commit identifies the upstream foundation, **not** a complete compatible base: the host also contained substantial local terrain, campaign, forms, lighting, and village changes.

Critters uses internal/partial runtime classes in `Triforge.Api`. Referencing a stock `Triforge.Api.dll` from a separate project is insufficient. Compile the seven files into the host API project, with the supporting systems present.

| Required host system | Used by Critters |
| --- | --- |
| `FieldTerrain`, `BookMap`, `WorldBook`, `ModWorldRegistry` | Terrain metadata, eligible cells, world membership, collision, draw offsets |
| `EventBook`, `ScriptEvent`, `MapEventRunner`, village resident identity | Exclusion zones and confirmed gifts to the same resident at home or outside |
| `DarkForms`, `FormDens`, `RoomBook` | Human/net restrictions, wolf reactions, pet visibility and supported interiors |
| `FieldInk` | Procedural artwork and menu drawing |
| `SceneryAudio`, `VillageSky`, `Game.Time` | Scene hour and weather only; no audio is bundled here |
| `Sunlight` partial class and its light pool | Dark critter glows |
| `Inventory`, `InventoryPage`, `ModLoader.EventsFileData`, `ModHooks` | Menu integration, save-scoped storage, reset and frame lifecycle |
| `Triforge.Game`, `Triforge.Engine`, `Triforge.Presentation`, native RAM/action hit box | Runtime types, rendering, player state and native bug-net hit detection |

Host package references include LiteNetLib 2.1.5 and MonoGame.Framework.DesktopGL 3.8.*, plus the host's existing audio-decoder dependencies. Use the host project's package definitions. This repository adds no package references and vendors no dependencies.

## Choose exactly one integration route

Work in a disposable copy or a clean branch of your compatible host. Keep player profiles and saves separate. The supplied scripts inspect only; they never apply patches or modify the host.

### Host has terrain support but no wildlife

Use `patches/AllCritters.patch`. It creates all seven Critters files and changes `FieldTerrain.cs`, `ModHooks.cs`, and `Services/Inventory.cs`.

```sh
python scripts/check_integration.py --host /path/to/compatible/Triforge --patch all
git -C /path/to/compatible/Triforge apply --check /absolute/path/to/Triforge-Critters/patches/AllCritters.patch
git -C /path/to/compatible/Triforge apply /absolute/path/to/Triforge-Critters/patches/AllCritters.patch
```

### Host already has the original Light and Dark wildlife

Use `patches/CritterCare.patch`. It adds care, inventory, and catching files and changes `FieldCritters.cs`, `ModHooks.cs`, and `Services/Inventory.cs`. Existing `FieldCritters.Art.cs`, `.Dark.cs`, and `.DarkArt.cs` must be the original compatible wildlife implementation.

```sh
python scripts/check_integration.py --host /path/to/compatible/Triforge --patch care
git -C /path/to/compatible/Triforge apply --check /absolute/path/to/Triforge-Critters/patches/CritterCare.patch
git -C /path/to/compatible/Triforge apply /absolute/path/to/Triforge-Critters/patches/CritterCare.patch
```

Do not copy `src/` into the host before applying a patch that creates those same files. Do not apply both patches. `archive/` contains historical alternatives, not additional required steps. Stop on a failed check; compare hooks manually instead of forcing a patch or overwriting concurrent changes.

The preflight reports matches against the exact original pre-patch files from `provenance/host-bases.json`. A mismatch may be a later compatible edit, but needs review. Successful patch application alone does not prove the complete host can compile or run.

## Hooks to inspect when merging manually

| File | Required change |
| --- | --- |
| `Runtime/FieldTerrain.cs` | Keep one `_critters` field per terrain; call `FieldCritters.Plan(...)` after terrain construction with world pairs; draw with `Draw(dx,dy)` before standing props |
| `Runtime/ModHooks.cs` | Call `CritterCare.Reset()` after state load and save-slot open; call `CritterCare.Frame()` after `WorldBook.AfterFrame()` |
| `Services/Inventory.cs` | Reset Critters selection when opening; cancel pending craft/gift on page switch; allow latched native Start input through for menu close |
| Seven `src/` files | Compile together, including partial extensions of `FieldTerrain`, `Sunlight`, and `MapEventRunner` |

Registration is triggered by a populated field's `FieldCritters.Plan`; do not register a second page. The original patches are the authoritative exact changes.

## Build and manual verification

From the integrated host root, with a .NET SDK supporting `net9.0`:

```sh
dotnet restore src/Triforge.Api/Triforge.Api.csproj
dotnet build src/Triforge.Api/Triforge.Api.csproj -c Release --no-restore
```

Build/package the game and editor using that host's documented process. This repository intentionally supplies no prebuilt DLL or game data. To play, provide your own authorized runtime data through the host's normal setup.

Use a disposable game profile and check: eligible field wildlife; day/night and weather changes; one catch per real net swing; no menu/preview catches; pet follow across field/interior transitions; protected pet copies; gift/craft confirm and cancel; all four tonics and full-stat behavior; Start menu close; save/restart and independent save slots. Current packaging checks do not replace this gameplay review.
