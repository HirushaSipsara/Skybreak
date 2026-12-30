# Skybreak: Prop detail kit

Detailed replacements for the plain props in `SkybreakMain`, and tiling PBR textures for props and characters. AI-assisted (Claude, through Claude Code): generated on 28 December 2026 by Blender and NumPy scripts. Nothing was downloaded. Do not present these as hand modelling.

| Model | Triangles, near | Triangles, far |
|---|---:|---:|
| Crystal pedestal | 12,060 | 3,520 |
| Wall lantern | 7,284 | 2,564 |
| Wall crystal panel | 5,416 | 1,224 |
| Guardian statue | 21,116 | 4,928 |
| Holding gate, moving part | 28,440 | none |
| Holding gate, frame | 10,884 | none |
| Final shrine | 52,176 | none |
| Shrine crystal | 64 | none |
| Floor circle, 5.5 / 7 / 12 m | 12,700 / 14,176 / 16,840 | none |

- `Scripts/build_props.py` builds the models. It reuses the builder in `VaultDetailKit`. Add `-- GuardianStatue` to build one; a full run also saves `Source/SkybreakPropDetail.blend`.
- `Scripts/make_surfaces.py` makes the textures. In a `_Mask` map, red is metallic, green is occlusion and alpha is smoothness.
- `RiftWarden_Normal`, `RiftWarden_Mask` and `VaultHound_Mask` are derived from those characters' own textures. Credit the original authors.

Import and placement: `Docs/GV/LevelDesign/Reports/VisualPass/README.md`.
