# Character detail pass, 28 December 2026

![Before and after](BeforeAfter.png)

Scene: `Assets/Scenes/GameLevel/SkybreakMain.unity`. Sources and triangle counts: `ArtSource/Student1/CharacterDetailKit/README.md`.

## What changed

- 236 renderers show detailed meshes: Arc and the carbine, Rift Warden, Relay, 4 Crystal Echo Wardens, 4 Rift Disruptors and 2 Vault Hounds.
- `ArcRifleDetail` (new, on the player) puts detailed meshes on the first-person rifle after `LocalPlayerFeedback` builds it.
- `ArcImportedPresentation` now collects the old suit after the combat rig exists. It used to run too early, so the old block helmet, scarf and plates stayed visible over Arc's model in play, in both views.

![Player in play](InPlay/Player.png)

## Checks, Editor Play Mode

- No errors logged in the final runs.
- The first Vault Hound, Echo Warden and Rift Disruptor tested all broke apart into detailed pieces (18, 30 and 18).
- The Rift Warden's cannon arm comes off.
- First person shows only the rifle and sight. Third person shows only Arc's model, the carbine and the sight.

Frame time, 1920x1080, RTX 4050 Laptop, game paused, order old-new-new-old. Each figure is the mean of two run medians:

| View | Before | After |
|---|---:|---:|
| Arc and Relay | 10.86 ms | 10.92 ms |
| Loading court | 13.73 ms | 14.14 ms |
| Rift Disruptor, close | 11.38 ms | 12.08 ms |
| Boss arena | 9.72 ms | 10.34 ms |

There are no LODs, so distant characters cost the same as near ones.

## Known issue, not caused by this pass

The Rift Warden's detached cannon spawns 100 times too large (about 236 m tall), with a collider to match. It does the same with the original meshes. `RiftWardenBrain.Detach` bakes the mesh at world scale and then applies the renderer's scale of 100 again.

Not tested: a standalone build, a slower GPU, a full playthrough, reloading in first person, or other scenes. Other scenes and the character prefabs still use the original meshes.
