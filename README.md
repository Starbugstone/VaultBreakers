# Vaultbreakers in the Shatterbelt

A controller-first science-fiction arcade brawler in Unity **6000.4.4f1** and URP.
The playable **Dock 9** POC has three connected combat zones, rebuilt original Blender
characters and scenery, melee/fire/directional guard/dodge, sealed gates, checkpoints,
a final vault core and replay. **Alpha 0.0.1** adds enemy gem bursts, proximity collection,
and breakable gold-marked crates/chests. See [alpha scope and validation](Docs/ALPHA_0_0_1.md).
It draws on Minecraft Dungeons for readability and pacing,
while keeping the Shatterbelt lore and modular Breaker Rig combat.

The current workspace adds [procedural Dock9 terrain](Docs/PROCEDURAL_TERRAIN.md): seeded
room outlines, bridges and industrial scenery. New Run generates another layout; retry
keeps it. The downloadable Alpha 0.0.1 release predates this extension.

![Alpha 0.0.1 chest debris and gem burst in the Windows build](Docs/Images/Alpha001_Final_1080p/chest-1-burst.png)

Local Windows demo: `Builds/Vaultbreakers_POC/Vaultbreakers.exe`. Keep its folder intact.
Download the [Alpha 0.0.1 Windows prerelease](https://github.com/Starbugstone/VaultBreakers/releases/tag/v0.0.1-alpha).
The current distributable is `Builds/Vaultbreakers_Alpha_0.0.1_Windows.zip`; extract it before
playing. Walk near gems to collect them, and break gold-marked crates/chests with melee
or fire. Their debris tumbles, shrinks and fades away within one second.

The user authorized simulated controller acceptance for this delivery. Human playtest findings
remain unmeasured. See [polish passes](Docs/POLISH_PASSES.md) and [results](Docs/POC_RESULTS.md).

## Open the project

Install Git LFS before cloning so the Blender source, FBX model, and image assets
are restored as real files:

```sh
git lfs install
git clone https://github.com/Starbugstone/VaultBreakers.git
cd VaultBreakers
git lfs pull
git lfs fsck
```

Open the project with the pinned Unity version, allow Package Manager to restore
`Packages/manifest.json` and `Packages/packages-lock.json`, then open
`Assets/Vaultbreakers/Scenes/Prototype/Dock9_Procedural.unity` and press Play.
The pause screen shows the terrain seed. Launch the Windows player with
`--terrain-seed 9001` for a repeatable layout. `Dock9_Dungeon.unity` retains the authored route.
The modular equipment showcase is in
`Assets/Vaultbreakers/Scenes/Test/Avatar_Showcase.unity`.

## Project documentation

- [Project intent and architecture](Docs/PROJECT.md)
- [Current dungeon POC scope](Docs/DUNGEON_POC.md)
- [Combat POC phases and exit gates](Docs/COMBAT_POC_PLAN.md)
- [Implementation status and validation limits](Docs/PROJECT_STATUS.md)
- [Modular avatar contract](Docs/MODULAR_AVATAR_PIPELINE.md)
- [Implementation decisions](Docs/IMPLEMENTATION_NOTES.md)

Run EditMode and PlayMode tests using Unity's Test Runner. Generated project
assets can be rebuilt through **Vaultbreakers > Setup > Build 3D Foundation and
Modular Avatar**; this rewrites the generated scenes and prefab, so preserve any
manual edits before running it. The Blender generation script is
`Tools/Blender/generate_modular_vaultbreaker.py`.

Git tracks the source, project settings, package manifests, Unity assets and
metadata, Blender source, and documentation. Local caches, raw logs, generated
IDE files, and build output are excluded by `.gitignore`; Unity can regenerate
them. Validation summaries belong in `Docs/`.

## License

Copyright (c) 2026 StarbugStone. All rights reserved.

The original project materials are proprietary. See [LICENSE](LICENSE) for the
terms and [the asset and dependency register](LICENSES/THIRD_PARTY_ASSETS.md) for
third-party exceptions. Public repository access does not grant an open-source
license. Contact the repository owner for written permission to reuse materials.
