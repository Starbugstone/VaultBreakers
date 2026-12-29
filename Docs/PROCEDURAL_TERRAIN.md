# Procedural Dock 9 terrain

The user's 2026-10-03 request authorizes procedural terrain as the next extension.
It supersedes the procedural-generation exclusion in the original combat plan. The
implementation uses Dock 9's industrial setting and flat combat contract; progression,
cards, powers, pets, persistence and co-op remain deferred.

## Behavior

- `Dock9_Procedural` is the new playable entry scene. The authored `Dock9_Dungeon`
  remains available as a reference and regression scene.
- Each run generates three connected industrial platforms, with asymmetric room
  widths, stepped corners, wider bridge sections and seeded surface/scenery variation.
  The three-room topology and encounter order stay fixed.
- A clear 24 × 24 metre combat footprint, fixed encounter anchors and continuous
  centre route support the existing direct-steering AI, gates, camera and loot.
- Floors stay at y = 0. Boundaries and solid props have matching collision. No holes,
  slopes, navigation package or randomly placed obstacles obstruct the combat area.
- Retry/death/training preserve the current seed and terrain. New Run/replay selects
  the next seed. `--terrain-seed <signed integer>` locks generation, including replay,
  for reproduction. The active seed appears in the pause screen and player log.
- Setup bakes a seed-9001 preview. Inspector seed/randomization settings control Play;
  runtime meshes are generated once per run, grouped by room/material, and released
  on regeneration or scene unload. Generation does not consume Unity's global RNG.

## Reproduction and validation

`python3 Tools/Unity/validate.py ProceduralTerrain setup EditMode PlayMode build`
regenerates both scenes and the preview meshes, runs regression checks and builds the
Windows development player. No packages or external artwork are required.

The `ProceduralDungeonTerrain` component on `ZoneRoot` exposes `Seed`
and `Randomize New Runs`. Turn randomization off to use the Inspector seed. The command-line
seed takes precedence. `Vaultbreakers > Setup > Rebuild Procedural Dock9 Terrain` refreshes
the procedural preview from the authored scene; the full setup also performs this step.

`python3 Tools/Unity/review.py journey 1920 1080 Terrain9001 600 --poc-policy 0 --poc-loot --terrain-seed 9001 --poc-terrain-overview`
exercises the built player and saves a diagnostic overhead terrain capture as well as the
normal gameplay views. The overhead view temporarily hides the HUD and distance fog;
it is excluded from the performance sampling window.

Deterministic tests cover repeatability, seed variation, full signed seed range,
connected floors, reserved combat areas and sealed boundaries over many seeds.
PlayMode checks cover physical floor/edge collision, seed/retry/replay lifecycle,
enemy spawns, gates, traversal, loot and final reward in the generated scene.
Actual Windows graphics/controller simulation is required in addition to headless tests.
Physical controller feel and human judgement of layout variety remain manual checks.

## Validation — 2026-10-03

Pinned Unity 6000.4.4f1 setup and compilation succeeded. All **203 EditMode + 81 PlayMode**
tests passed, including 16 new deterministic/asset cases and five generated-scene tests.
The layout connectivity test covers 256 seeds; physical floor/boundary checks also exercise
`int.MinValue` and `int.MaxValue`. Retry, death, training, replay mesh disposal, cache reset,
bridge traversal, gates and the final core are covered.

Rendered review found and corrected overlapping foundation/deck faces. Foundations now sit
below the visible deck, and an asset test guards against coplanar upward faces. Generated
meshes also include tangents for the existing normal-mapped materials.

The Windows development build succeeded. Two actual player runs on an NVIDIA RTX 2060
completed all three rooms, broke all six crates and three chests, collected all 134 gems,
claimed the core, and passed combat/loot replay reset. Both exited normally with code 0.
Player logs confirmed the fixed seed was preserved on replay. No gameplay exceptions or
shader errors were found; the pre-existing ComputeBuffer disposal warning remains at shutdown.
Editor logs also retain the existing optional assistant relay/duplicate-assembly warnings.

| Seed / resolution | Controller policy | Damage / deaths | Mean / P95 frame time |
|---|---|---|---|
| 9001 / 1920 × 1080 | Melee approach, then loot | 0 / 0 | 10.38 / 13.90 ms |
| -42 / 1280 × 720 | Alternating melee, fire, guard and dodge, then loot | 35 / 0 | 8.18 / 13.90 ms |

These are short scripted routes with screenshot stalls (maximum 225.88 / 118.31 ms),
not a general stable-60-FPS certification. The second run recorded three guard raises,
one block and two dodges. Neither run fired while guarding. Simulated input does not
establish human enjoyment, discoverability or physical controller feel.

The corrected deck surfaces, both generated outlines, normal gameplay, pause seed display,
and grayscale/bloom-disabled world views were visually inspected at both resolutions.
See the [seed 9001 overview](Images/ProceduralTerrain_9001/terrain-overview.png),
[seed -42 overview](Images/ProceduralTerrain_N42_720p/terrain-overview.png) and
[1080p gameplay](Images/ProceduralTerrain_9001/01-arena.png). These captures predate the
2026-12-29 crate move below.

## Crate move — 2026-12-29

One crate per room overlapped the lamp beside it, a position copied from the authored
scene. It now stands between the lamp and the pillar, and a PlayMode test checks that no
solid props overlap. Setup regenerated the preview scene and meshes, all **203 EditMode +
82 PlayMode** tests passed, and the Windows development build succeeded. The graphics runs
above were not repeated.
