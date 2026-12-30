# Visual pass: props, PBR, lighting, bloom and grading, 28 December 2026

![Before and after](BeforeAfter.png)

Scene: `Assets/Scenes/GameLevel/SkybreakMain.unity`. Prop sources: `ArtSource/Student1/PropDetailKit/README.md`.

The "before" images were captured in 8-bit range, which hides bloom. The old scene had some bloom in play, so the images overstate that one difference.

## What changed

- **Props:** new models for 8 pedestals, 34 wall lanterns, 34 wall crystal panels, 9 guardian statues, 2 holding gates, 3 floor circles and the final shrine. The last 2 old crates now use the Vault crate. Original colliders, lights and scripts stay.
- **PBR:** 386 renderers use textured copies of their plain materials (colour, normal, metallic, smoothness, occlusion), including Arc, the carbine, Relay and every enemy. The first-person rifle gets its maps at run time through `ArcRifleDetail`. The team's original materials are unchanged.
- **Lighting:** 51 lantern, pedestal and statue lights went from Baked to Mixed, so they give live highlights with baked shadows. Lightmaps were baked again.
- **Reflections:** 18 box-projected probes, one per floor section, in `Assets/Lighting/RoomReflections`. Characters are hidden while they bake.
- **Bloom and grading:** HDR grading, retuned bloom, and separate shadow and highlight tints for the four areas. Only bright emissive parts are meant to bloom.
- **Floor:** smoothness on 7 `Skybreak_StoneAtlas_*Floor*` materials went from 1 to 0.8, to stop white sparkles on the stone edges.
- `FinalTeleportVisual.crystalEmission` was changed in the scene to suit the textured crystal. It is still dim until the Warden is beaten.

## Checks, Editor Play Mode

- No errors logged. The mission starts, and the holding gate opens with its new mesh.
- Photographs from the running game are in `InPlay/`.

Frame time, 1920x1080, RTX 4050 Laptop, game paused. Each figure is the mean of two run medians:

| View | Character pass | This pass |
|---|---:|---:|
| Arc and Relay | 10.92 ms | 11.67 ms |
| Loading court | 14.14 ms | 14.44 ms |
| Rift Disruptor, close | 12.08 ms | 12.61 ms |
| Boss arena | 10.34 ms | 12.21 ms |

The two columns come from different sessions, and repeat runs differed by up to 1.4 ms, so small differences mean little. Switching off the lights or the probes made no clear difference.

Not tested: a standalone build, a slower GPU, a full playthrough, the shrine after the boss is beaten, or other scenes.

## Repeat or undo

Run from the project root with `unity command run_script --file <file> --entry <entry>`, not in Play Mode. Save the scene afterwards.

| Step | File in `Tools/VisualPass/` | Entry |
|---|---|---|
| Import textures and models | `InstallVisualPass.cs` | `InstallVisualPass.Import` |
| Place props, swap materials | `InstallVisualPass.cs` | `InstallVisualPass.Main` |
| Rebuild materials only | `InstallVisualPass.cs` | `InstallVisualPass.Retune` |
| Lights and probes | `InstallLighting.cs` | `InstallLighting.Main`, then `BakeLight`, then `BakeReflections` |
| Bloom and grading | `SetLook.cs` | `SetLook.Main` |
| Undo props and materials | `InstallVisualPass.cs` | `InstallVisualPass.Remove` (needs `originals.json`) |
| Undo lights and probes | `InstallLighting.cs` | `InstallLighting.Remove`, then bake again |

Grading profiles, floor materials, the Vault kit's metal and crystal materials, and the old lightmaps are restored from Git or from an earlier copy. The scene from before this pass is `Tools/SceneSnapshots/SkybreakMain_before_visual_pass_20261228.unity`.

`InstallCharacterDetail.Main` puts the plain character materials back, so run `InstallVisualPass.Main` after it.
