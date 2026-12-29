# Implementation guide

| Source | Responsibility |
| --- | --- |
| `FieldCritters.cs` | Terrain planning, local seeded population, habitat and time selection, movement, visibility and net dispatch |
| `FieldCritters.Art.cs` | Light critter pictures, pose cache, shadows and world drawing |
| `FieldCritters.Dark.cs` | Six dark habitat IDs (10–15), species selection, special motion, pooled lighting |
| `FieldCritters.DarkArt.cs` | Original dark silhouettes and palettes drawn on a 24×20 canvas |
| `FieldCritters.Catching.cs` | Native net hit-box checks, blocked-path/height checks, catch cooldown, terrain reset, cosmetic follower trail |
| `CritterCare.cs` | `Wildlife.1` persistence, owned counts, reserved pet, recipes, tonic effects and villager gifts |
| `CritterPage.cs` | Inventory UI, controls and confirmation state |

## Species and recipes

| Light variant | Dark counterpart |
| --- | --- |
| Butterfly | Moon moth |
| Dragonfly | Veilwing |
| Firefly | Lantern wisp |
| Beetle | Crystal beetle |
| Wren | Ash swift |
| Owl | Mask owl |
| Rabbit | Briar hare |
| Squirrel | Thorn squirrel |
| Fox | Spectral fox |
| Lizard | Cinder skink |
| Tortoise | Mossback |

| Tonic | One spare critter | Effect |
| --- | --- | --- |
| Dew cordial | Light butterfly, dragonfly or firefly | 64 magic |
| Briar balm | Light beetle, lizard or tortoise | 3 hearts |
| Meadow tea | Light bird or mammal | 2 hearts and 24 magic |
| Dusk nectar | Any dark variant | 1 heart and 48 magic |

These are source constants. Health/magic setters and limits belong to the host. Tonics are not spent when all of their relevant stats are full. Both critter and tonic inventories cap at 99. A pet reserves one owned copy, and switching/returning a pet does not change owned counts.

## Controls

Equip the bug net in Items and swing with the host's Y action near wildlife. On the Critters inventory page, Up/Down selects; Left/Right switches Critters/Tonics; A chooses/swaps/returns a pet or uses a tonic; Y queues brewing; X queues gifting to the named villager you face. A confirms a pending brew/gift and B cancels it. L/R changes inventory pages; Start closes the menu. Action labels refer to game buttons, not fixed keyboard keys.

## Limitations preserved from the original

- Spawn eligibility depends on custom terrain marks, event exclusions and world metadata. Ordinary stock maps are not automatically populated.
- Following is cosmetic: no combat sprite, damage, puzzle pressure, or event-trigger role.
- Pets temporarily hide in unsupported areas, crow form, deep water, airborne states and transition states.
- Gifts record a count for the resident's `Map/Id`; this code does not implement friendship rewards.
- No new multiplayer synchronization layer is included. Multiplayer behavior has not been verified for this snapshot.
- Static state assumes the host's save/open/reset lifecycle. Porting to a different runtime requires reviewing every hook.
- No new gameplay fixes or refactoring were applied during extraction.
