# External asset credits and provenance

## 11 October 2026 size cleanup

Unused imported assets, duplicate third-party archives/extracted packs and obsolete local editing snapshots were removed after checking the finished main map's dependencies. Current imported dependencies and editable Blender source models remain. The original Stone Floor source files remain because the floor authoring script uses them. Download metadata, hashes, source-page records and attribution are retained; licence files from deleted extracted packs are now in each library's `resources/.../Licences/` folder. References below to removed original archives/packs are historical provenance records. Removed tracked imports remain recoverable from Git history.

## Stone Floor — 4engine

The downloaded Stone Floor kit is credited to **4engine**, as identified in the user's supplied download-page screenshot. Original supplied files are under `resources/Stone Floor/`; the prepared Blender source is in `ArtSource/FloorKit/`. Imported FBX assets are under `Assets/Models/Environment/StoneFloor/`, and the original floor textures are under `Assets/Textures/Environment/StoneKit/StoneFloor/`.

These meshes and their slab-based variations remain externally sourced. Metre conversion, repaired materials, changed UV variations and Unity map assembly do not turn them into Student 3's original models.

**Attribution:** ["Stone Floor"](https://sketchfab.com/3d-models/stone-floor-945d60fd01874c029a1e0cdef1184995) by [4Engine](https://sketchfab.com/4Engine), licensed under [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes made: metre conversion, repaired and recoloured materials, changed UV variations, and assembly into floor tiles. Keep this credit wherever the kit or the game is shared.

**Where the files came from (checked 2026-12-31):**

- The local files were downloaded from [CGTrader, model 1969250](https://www.cgtrader.com/free-3d-models/architectural/floor/stone-floor-880fc0f3-a9f2-4d95-b702-2531392ce3ef), published 2019-05-03. CGTrader offers it under its "Royalty Free License (no AI)". That licence allows use inside a game but does not allow sharing the original files.
- The creator published "Stone Floor" on Sketchfab on 2019-05-09 under CC BY 4.0, which allows sharing with credit. The creator, title, description, texture sizes (4096, 2048 and 1024) and visible slabs, soil and grass match the local files. This repository, which is public, shares the kit on the basis of that licence.
- The Sketchfab download itself was not compared file by file. The separate `.blend` files and lower-detail (LOD) models are listed only on the CGTrader page.
- Do not describe this kit as CC0, and do not use it to train AI models.

## Poly Haven tiled_floor_001

Earlier source metadata is retained in `ArtSource/FloorKit/polyhaven-info.json` and `polyhaven-files.json`. The handbuilt map README records that these ceramic textures are not used in the current stone map.

## Map decoration kit — Kenney and Quaternius

Retrieved 2026-10-04. Kenney Factory Kit 3.0, Space Station Kit and Modular Dungeon Kit 1.0, plus selected Quaternius Ultimate Modular Ruins models, are externally sourced CC0 assets. Official links, creator page snapshots, original Kenney licences and download hashes are under `resources/MapDecorationKit/`; see its `SOURCES.md` for provenance.

42 selected models are imported under `Assets/Models/Environment/Decoration/`, with palette textures under `Assets/Textures/Environment/Decoration/`, URP materials under `Assets/Materials/Environment/Decoration/` and prepared prefabs under `Assets/Prefabs/Environment/Decoration/`. Importing, remapping materials, preparing collision and arranging these assets are World Builder tasks; these downloads do not constitute Student 3's original modelling work. See `Docs/GV/LevelDesign/DECORATION_KIT.md`.

## Additional dungeon assets

KayKit Dungeon Pack Free 1.1 (Kay Lousberg), Quaternius Modular Dungeons, RGSDev Free Modular Low Poly Dungeon and MrScientist Low-Poly Modular Dungeon v0.3 were obtained from the creators' free CC0 distributions on 2026-10-04. Original downloads are local and ignored under `resources/DungeonAssetLibrary/`. Source URLs, exact contents and licence records are described in `Docs/GV/LevelDesign/DUNGEON_ASSET_LIBRARY.md`. Imported derivatives use `KayKit_Dungeon`, `Quaternius_ModularDungeons`, `RGSDev_Dungeon` and `MrScientist_Dungeon` subfolders in the Models/Materials/Textures/Prefabs Environment Decoration trees. These remain externally authored models.

## Original team assets

Student 3's proposed SecurityRobot and AccessConsole have folder scaffolding only at this baseline. Record her authorship, original source files, modelling evidence and any externally sourced references/maps when the models are created.

## Cavern environment kit — AI-assisted world-building

The rock variants, stone entrance arch and seamless mineral colour/normal maps in `ArtSource/Student1/CavernKit/` were generated with Codex assistance in Blender on 2026-10-09. Editable `.blend` source, FBX exports and the generation script are retained. They support Student 1's environment work and should be described as AI-assisted assets. They are not downloaded models or evidence of Student 3's independent from-scratch modelling. Imported derivatives are under the Environment Dungeon Cavern mesh folder and corresponding Environment Decoration Custom Cavern prefab, material and texture folders. See `Docs/GV/LevelDesign/CAVERN_BACKGROUND.md`.

## Vault detail kit — AI-assisted world-building

The 22 models and their textures in `ArtSource/Student1/VaultDetailKit/` were generated with Claude Code assistance using Blender and NumPy scripts on 2026-12-28. The scripts, editable `.blend` and FBX exports are retained. They support Student 1's environment work and should be described as AI-assisted assets. They are not downloaded models or evidence of independent from-scratch modelling. Imported derivatives are in the `VaultDetail` folders of the Environment Models, Materials, Textures and Prefabs trees.

## Character detail kit — AI-assisted derivatives

The meshes in `Assets/Models/Custom/CharacterDetail/` were generated with Claude Code assistance using the Blender scripts in `ArtSource/Student1/CharacterDetailKit/` on 2026-12-28. They add geometry to the team's existing characters: the Crystal Echo Warden (Sachini), the Rift Disruptor (Samith), the Vault Hound (Sawan), the Rift Warden, Relay, and Arc with the rescue carbine (named "Sachini Arc Explorer" in the scene; the repository does not otherwise record the author). Credit the original model to its author and describe the added detail as AI-assisted. The original model files are unchanged. The meshes are not evidence of anyone's independent modelling.

## Prop detail kit and PBR surfaces — AI-assisted

The models and textures in `ArtSource/Student1/PropDetailKit/` were generated with Claude Code assistance using Blender and NumPy scripts on 2026-12-28. Nothing was downloaded. The Rift Warden and Vault Hound surface maps are derived from those characters' own textures; credit the original authors. Imported copies are in the `PropDetail` and `VisualPass` folders under `Assets/`. The character materials in `Assets/Materials/VisualPass/Characters/` are textured copies of the team's originals.

## Unity template/configuration provenance

The project retains assets/configuration from its Unity URP template. `.gitignore` and `.gitattributes` retain their upstream source/license comments. These assets are separate from original student models.

## Interface art, typeface, sounds and music — AI-assisted

The images and the Skybreak Rift typeface in `Assets/Resources/Interface/`, and the 154 sounds and music loops in `Assets/Resources/Sound/`, were generated with Claude Code assistance using Python scripts on 2026-12-28. The scripts are retained in `Tools/Presentation/`. No downloaded fonts, samples or recordings were used for this first set. The 183 sound effects were replaced on 2026-12-30, see "Sound effects, second set"; the six music files are still from the first set. They support Student 1's presentation work and are not another member's assessed asset.

## Jolt Physics — third-party library

**Jolt Physics** by Jorrit Rouwe, https://github.com/jrouwe/JoltPhysics, version 5.7.0 (commit cf16769bb0ede9c45d57d06068ff0689e9702f5c), MIT licence. It is compiled unmodified into `Assets/Plugins/SkybreakJolt/x86_64/SkybreakJolt.dll`; the licence text is in `Assets/Plugins/SkybreakJolt/LICENSE-JoltPhysics.txt` and must ship with the game. The small C wrapper, CMake file and build script in `Tools/Native/SkybreakJolt/` were written with Claude Code assistance.

Jolt simulates only the broken crystal of the Rift Warden's last change. Characters, NavMesh, shots and triggers stay on Unity physics. Windows x64 only; other platforms use Unity rigidbodies for the same pieces.

## Aurora bloom — AI-assisted

The crystal sunflower, the rift, the final-form crystals, and their shaders are generated by code in this repository, written with Claude Code assistance on 2026-12-30. No model or texture was imported. For the `bloom_*` sounds see "Sound effects, second set". The staging idea (light flows through a tunnel into a crystal that bursts to reveal a floating figure) follows an Instagram reel supplied by the student; none of its footage, models or audio is used.

## Crystal attacks — AI-assisted

The Rift Warden's flying crystals, spikes and floor warnings are generated by code in this repository, written with Claude Code assistance on 2026-12-30. No model or texture was imported. For the sounds see "Sound effects, second set".

## Sunlance — AI-assisted

The seed, the crystals and petals on the rifle, the bolts and the dawn beam are generated by code in this repository, written with Claude Code assistance on 2026-12-30. No model or texture was imported. For the sounds see "Sound effects, second set".

## Sound effects, second set — CC0 recordings, earshot and AI-assisted mixing

The 183 sound effects in `Assets/Resources/Sound/` (everything except `music_*`) were rebuilt on 2026-12-30 with Claude Code assistance. Each one is a mix of layers made by `Tools/Presentation/Sound/layers.py`. The layers come from three places:

1. **24 recordings from freesound.org**, found through Openverse, all marked CC0 (public domain dedication). CC0 asks for no credit; it is given here for the record. The freesound preview files were used. They are cut, re-pitched and mixed, and the unedited recordings are not in the repository.
2. **earshot** by Leon Lin, https://github.com/leonxlnx/earshot, commit 613c867, MIT licence: 99 of its designs, rendered as new takes. By its own documentation these are learned from public-domain and CC0 recordings. earshot itself is not in the repository and does not ship with the game.
3. **The first, synthesised set** (`effects.py`), as an accent for crystal and energy sounds.

| Recording | Author | Used in |
|---|---|---|
| [laser_weapon_02.wav](https://freesound.org/people/cormi/sounds/93979) | cormi | `disruptor_charge`, `disruptor_pulse`, `lance_beam` |
| [ClipLoad1.wav](https://freesound.org/people/BMacZero/sounds/94118) | BMacZero | `reload_in`, `rifle` |
| [ClipLoad2.wav](https://freesound.org/people/BMacZero/sounds/94119) | BMacZero | `reload_out` |
| [heavy beam weapon](https://freesound.org/people/deleted_user_1941307/sounds/152322) | deleted_user_1941307 | `boss_teleport`, `lance_beam` |
| [BFG Laser](https://freesound.org/people/deleted_user_2220466/sounds/160880) | deleted_user_2220466 | `boss_cannon`, `boss_teleport`, `disruptor_pulse` |
| [Laser gun Cannon shot.mp3](https://freesound.org/people/soundmatch24/sounds/194312) | soundmatch24 | `boss_cannon` |
| [Laser blast x3](https://freesound.org/people/peridactyloptrix/sounds/214990) | peridactyloptrix | `relay_shot` |
| [Laser Cannon 03.wav](https://freesound.org/people/klangfabrik/sounds/232936) | klangfabrik | `lance_shot` |
| [Civilian Stun Gun 1/10s zap](https://freesound.org/people/AnthonyChan0/sounds/264779) | AnthonyChan0 | `arc_hurt`, `disruptor_charge`, `disruptor_down`, `disruptor_pulse`, `hound_down`, `hound_hurt`, `relay_hurt` |
| [Monster Roar Slow.wav](https://freesound.org/people/quadraslayer/sounds/328538) | quadraslayer | `boss_roar` |
| [Monster Roar Deep.wav](https://freesound.org/people/quadraslayer/sounds/399361) | quadraslayer | `boss_awaken` |
| [SciFi Gun - Plasma Slinger](https://freesound.org/people/dpren/sounds/440146) | dpren | `lance_shot`, `relay_shot` |
| [plasmapistol_shot.wav](https://freesound.org/people/Tycoh/sounds/450768) | Tycoh | `rifle` |
| [blaster shot single 5.wav](https://freesound.org/people/MikeE63/sounds/466867) | MikeE63 | `rifle`, `warden_shot` |
| [Monster Roar](https://freesound.org/people/NicknameLarry/sounds/487513) | NicknameLarry | `boss_roar`, `hound_bark`, `hound_down`, `hound_lunge` |
| [Scary Monster Roar #2](https://freesound.org/people/NicknameLarry/sounds/489901) | NicknameLarry | `boss_roar`, `hound_growl`, `hound_lunge` |
| [HorrorCaveAmbience.mp3](https://freesound.org/people/shelbyshark/sounds/512513) | shelbyshark | `cave_wind` |
| [Dungeon Air](https://freesound.org/people/Flamiffer/sounds/530161) | Flamiffer | `cave_wind` |
| [Weapon_Revolver_Shots_Stereo.wav](https://freesound.org/people/Nox_Sound/sounds/541818) | Nox_Sound | `lance_shot`, `rifle` |
| [Heavy Mounted Assault Plasma Gun](https://freesound.org/people/Kreastricon62/sounds/550379) | Kreastricon62 | `lance_beam` |
| [Monster Roars, Snarls, Grunts & Breaths.wav](https://freesound.org/people/JSilverSound/sounds/620563) | JSilverSound | `boss_armbreak`, `boss_down`, `boss_roar`, `hound_growl` |
| [Footsteps stone + sneaker](https://freesound.org/people/xkeril/sounds/677069) | xkeril | `arc_jump`, `arc_land`, `arc_run`, `arc_walk` |
| [tripod mechanical sound 01](https://freesound.org/people/rubberduck9999/sounds/678455) | rubberduck9999 | `reload_in` |
| [tripod mechanical sound 02](https://freesound.org/people/rubberduck9999/sounds/678456) | rubberduck9999 | `reload_out` |

earshot designs used: `anvil/strike`, `arrow/hit`, `bass_drum/orchestral`, `bear/growl`, `belt/buckle`, `blow/puff`, `book/shut`, `brake_drum/hit`, `brass/low`, `broom/sweep`, `bulb/burst`, `camera/shutter`, `can/drop`, `can/open`, `cap_gun/shot`, `car_door/slam`, `car_trunk/slam`, `chain/rattle`, `clip/snap`, `cloth/flag`, `cloth/rustle`, `crossbow/shot`, `cymbal/orchestral`, `cymbal/reverse`, `dice/throw`, `dog/bark`, `dog/small`, `door/creak`, `drawer/wood`, `drill/electric`, `dumbbell/place`, `explosion/far`, `explosion/near`, `fire/camp`, `fire/whoosh`, `garage_door/open`, `gate/metal`, `glass/break`, `glass/cheers`, `glass/tap`, `gong/hit`, `grinder/angle`, `gun/reload`, `gunshot/rifle`, `hammer/drop`, `hammer/nail`, `hard_drive/spin`, `heart/beat`, `heavy_drop/floor`, `ice/crack`, `ice/cubes`, `keyboard/mechanical`, `keys/bunch`, `knock/hollow`, `knuckles/crack`, `land/concrete`, `land/wood`, `leather/grab`, `lock/key`, `lock/latch`, `metal/drop`, `nail/drop`, `note/harp`, `page/turn`, `pass/jet`, `punch/body`, `rocket/launch`, `roll/timpani`, `saw/wood`, `ship_horn/blast`, `spray_can/spray`, `step/concrete`, `step/pebbles`, `step/tile`, `swell/air`, `swell/cymbal`, `swell/gong`, `swish/fast`, `switch/industrial`, `switch/lamp`, `switch/small`, `sword/cut`, `sword/draw`, `sword/swing`, `tap/fingertip`, `thunder/crack`, `thunder/roll`, `timpani/hit`, `trap/snap`, `tree/fall`, `twigs/snap`, `typewriter/key`, `water/plop`, `whoosh/airy`, `whoosh/heavy`, `whoosh/low`, `whoosh/plank`, `whoosh/spin`, `whoosh/stick`.
