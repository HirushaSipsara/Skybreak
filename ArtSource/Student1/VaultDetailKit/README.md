# Skybreak: Vault detail kit

22 modular models that raise the geometric detail of `SkybreakMain`. AI-assisted (Claude, through Claude Code): generated on 28 December 2026 by Blender Python scripts and NumPy textures in this folder. Nothing was downloaded.

| Models | Triangles (closest LOD) | Use |
|---|---:|---|
| VaultCrate | 6,248 | replaces the visible part of 53 crates |
| VaultColumn | 6,664 | replaces the visible part of 12 columns |
| Cliff_1 to Cliff_4 | 8,000 | replace 84 low-detail cliffs and shelves |
| Arch_5m / 8m / 10m | 3,428 to 4,660 | corridor arches |
| WallShaft | 2,120 | wall columns with crystal pinnacles |
| Banner_A / B | 2,028 | wall banners |
| Crystals_A / B / C | 1,200 to 1,350 | corners, cliffs and roof |
| Rubble_A / B | 2,104 / 1,592 | low debris at the wall base |
| Stalactite_A / B, CavernCeiling | 3,000 / 7,888 in all | cavern roof |
| AetherRing, GiantChain | 10,024 / 3,120 | broken ring above the boss arena |

Every model except the ceiling has two or three LODs.

## Rebuild

Run from the project root, with the Unity Editor open on `SkybreakMain`:

1. `python ArtSource/Student1/VaultDetailKit/Scripts/make_textures.py`
2. `blender --background --factory-startup --python ArtSource/Student1/VaultDetailKit/Scripts/build_kit.py` (add `-- VaultCrate` for one model)
3. `unity command run_script --file Tools/GeometryDetail/ImportVaultDetailKit.cs`
4. `unity command run_script --file Tools/GeometryDetail/InstallVaultDetail.cs --entry InstallVaultDetail.Main`, then save the scene.

Step 4 rebuilds the scene group from scratch, so **hand edits inside `23 / Vault geometry detail` are lost if it is run again**. `InstallVaultDetail.Remove` deletes the group and shows the originals again.

Blender height is Z and wall pieces face -Y. They become +Y and +Z in Unity.
