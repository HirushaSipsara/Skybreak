# Geometry detail pass, 28 December 2026

![Before and after](BeforeAfter.png)

Scene: `Assets/Scenes/GameLevel/SkybreakMain.unity`, group `23 / Vault geometry detail`.

## What changed

- 53 crates, 12 columns and 84 cliffs/shelves show detailed models. The original objects and their colliders remain; only the old mesh child is inactive.
- Added: 6 arches, 70 wall shafts, 19 banners, 78 rubble pieces, 78 crystal clusters, 70 stalactites, a cavern roof, and a broken ring with 8 chain lengths over the boss arena.
- The boss arena's NavMeshSurface pointed at a deleted asset. It now uses `NavMesh-Rift Warden arena navigation _ wider capsule.asset`.

Hiding the originals by disabling the MeshRenderer did not work: with the GPU Resident Drawer on they were still drawn. The mesh objects are deactivated instead.

## Checks

- The new group has 0 colliders. Both NavMeshSurfaces build from colliders, so it does not affect navigation.
- Play Mode: Relay, both Vault Hounds and the Rift Warden were all on a NavMesh. No errors were logged in about 70 seconds.
- Paths from the start to the court, passages, security hall, antechamber and arena are complete for the medium robot agent. Paths to the two holding rooms are partial. This pass did not alter that NavMesh or any collider; the cause was not investigated.

Frame time, Editor Play Mode, 1920x1080, RTX 4050 Laptop. Each figure is the mean of two run medians:

| View | Before | After | Triangles before | Triangles after |
|---|---:|---:|---:|---:|
| Loading court | 8.24 ms | 8.64 ms | 1.52 M | 2.60 M |
| Security hall | 7.94 ms | 8.02 ms | 1.01 M | 1.84 M |
| Boss arena | 7.03 ms | 7.13 ms | 0.61 M | 1.36 M |

Boss-arena p95 went from 7.7 / 9.5 ms to 10.7 / 10.1 ms.

Not tested: a standalone build, a slower GPU, or a full fight with the boss. Lightmaps were not rebaked; the new pieces are lit by the existing light probes.
