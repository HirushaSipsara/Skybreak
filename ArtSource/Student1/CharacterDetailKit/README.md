# Skybreak: Character detail kit

Higher-detail versions of the player and every agent in `SkybreakMain`. AI-assisted (Claude, through Claude Code): made on 28 December 2026 by Blender Python scripts that add geometry to the team's existing models. Nothing was downloaded.

**These are derivatives, not new characters.** The original designs, rigs, animations and textures belong to their authors, and their files were not changed. Do not present the added geometry as anyone's own hand modelling.

| Character | Based on | Triangles before | Triangles after |
|---|---|---:|---:|
| Arc (player) | `ArcExplorer`, named "Sachini Arc Explorer" in the scene | 10,020 | 39,750 |
| Arc Rescue Carbine (third person) | `ArcRescueCarbine` | 2,720 | 15,945 |
| First-person rifle | blocks built in `LocalPlayerFeedback` | 224 | 19,676 |
| Rift Warden | `RiftWarden_Animated_Upgraded_v2` | 13,210 | 80,902 |
| Relay | `Relay` | 5,520 | 33,356 |
| Crystal Echo Warden | `CrystalEchoWarden`, Sachini | 3,140 | 27,612 |
| Rift Disruptor | `RiftDisruptor`, Samith | 7,508 | 68,016 |
| Vault Hound | `VaultHound_Animated`, Sawan | 6,192 | 64,790 |

Added: bevelled edges, panel lines, vents, ports and bolts; softened cloth, hair and skin on Arc; hoses, pistons, exhausts, straps, claws and seams placed by hand in `extras.py`.

## How it fits the rigs

Unity exports each mesh in its rest pose. Blender adds detail, and every new vertex follows one original bone. Unity then builds meshes with the original bone order and bind poses, so the existing clips, avatars and colliders keep working. Only the mesh and extra material slots on the scene's renderers change.

## Rebuild

Run from the project root, with the Unity Editor open on `SkybreakMain` and not playing:

1. `unity command run_script --file Tools/CharacterDetail/ExportCharacterMeshes.cs --entry ExportCharacterMeshes.Main`
2. `blender --background --factory-startup --python ArtSource/Student1/CharacterDetailKit/Scripts/build_characters.py` (add `-- Relay` for one character)
3. `unity command run_script --file Tools/CharacterDetail/InstallCharacterDetail.cs --entry InstallCharacterDetail.Main`, then save the scene.

`InstallCharacterDetail.Remove` puts the original meshes and materials back. It needs the files from steps 1 and 2, which are in `Library/` and not in Git.

Swapping Unity's Y and Z for Blender mirrors a model. `common.py` and `detail.py` therefore reverse each triangle on the way in and out; without that, grooves are cut the wrong way and surfaces turn inside out.
