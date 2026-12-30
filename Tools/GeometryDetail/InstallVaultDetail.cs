using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Random = System.Random;

// Places the Vault detail kit in SkybreakMain under one root. Re-running rebuilds that root from scratch.
//   Main    install            Remove    delete the root and show every original again
// Replaced originals keep their objects and colliders; only the mesh child is switched off. No new piece has a
// collider and nothing solid-looking is added at agent height, so navigation, cover and shots behave as before.
public static class InstallVaultDetail
{
    public const string RootName = "23 / Vault geometry detail";
    const string P = "Assets/Prefabs/Environment/Decoration/Custom/VaultDetail/", M = "Assets/Materials/Environment/Decoration/Custom/VaultDetail/";
    static readonly Regex Cell = new Regex(@"^Wall \[(-?\d+), (-?\d+)\] / \((-?\d+), (-?\d+)\)");
    static Transform root; static Random rnd; static readonly Dictionary<string, int> count = new Dictionary<string, int>();
    static readonly List<Bounds> taken = new List<Bounds>();

    static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
    static GameObject Put(string prefab, Transform group, Vector3 p, Quaternion q, Vector3 s, string material = null, string cloth = null)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(P + prefab + ".prefab"); if (src == null) throw new Exception("Missing prefab " + prefab);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(src, group); count.TryGetValue(prefab, out int n); count[prefab] = n + 1; g.name = $"{prefab} {n + 1:00}";
        g.transform.SetPositionAndRotation(p, q); g.transform.localScale = s;
        foreach (var (from, to) in new[] { ("VaultCrystal", material), ("VaultCloth", cloth) })
        {
            if (to == null) continue; var m = AssetDatabase.LoadAssetAtPath<Material>(M + to + ".mat");
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(x => x.name == from ? m : x).ToArray();
        }
        return g;
    }
    static Transform Group(string name) { var g = new GameObject(name).transform; g.SetParent(root, false); return g; }
    static string Glow(Vector3 p) => p.z > 67 ? "VaultCrystalViolet" : null;
    static Bounds Box(Vector3 centre, Vector3 along, Vector3 into, float w, float y0, float y1, float depth)
    {
        var b = new Bounds(new Vector3(centre.x, (y0 + y1) / 2, centre.z) + into * depth / 2, Vector3.zero);
        b.size = new Vector3(Mathf.Abs(along.x) * w + Mathf.Abs(into.x) * depth, y1 - y0, Mathf.Abs(along.z) * w + Mathf.Abs(into.z) * depth); return b;
    }
    static bool Free(Bounds b) => !taken.Any(t => t.Intersects(b));

    sealed class Run { public Vector3 a, along, into; public int length; }

    static Transform[] Everything() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
    static bool Replaced(string mesh) => mesh.StartsWith("CavernCliff_") || mesh.StartsWith("Crate ") || mesh == "Column2";
    // The GPU Resident Drawer keeps drawing renderers that are merely disabled, so the visual object itself is switched off.
    static void Show(MeshRenderer r, bool show)
    {
        if (!show && r.GetComponentsInChildren<Component>(true).Any(c => !(c is Transform || c is MeshFilter || c is MeshRenderer))) throw new Exception("Original carries more than visuals: " + r.name);
        r.enabled = true; r.gameObject.SetActive(show); PrefabUtility.RecordPrefabInstancePropertyModifications(r); PrefabUtility.RecordPrefabInstancePropertyModifications(r.gameObject);
    }
    static void ShowOriginals(bool show)
    {
        foreach (var t in Everything()) { var f = t.GetComponent<MeshFilter>(); if (f != null && f.sharedMesh != null && Replaced(f.sharedMesh.name)) Show(t.GetComponent<MeshRenderer>(), show); }
    }
    static void Clear()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first.");
        var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (s.name != "SkybreakMain") throw new Exception("Open SkybreakMain.");
        foreach (var g in s.GetRootGameObjects().Where(g => g.name == RootName)) UnityEngine.Object.DestroyImmediate(g);
    }
    public static string Remove() { Clear(); ShowOriginals(true); EditorSceneManager.MarkAllScenesDirty(); return "Detail root removed; originals visible. Save the scene to keep this."; }

    public static string Main()
    {
        Clear(); ShowOriginals(true); count.Clear(); taken.Clear(); rnd = new Random(20261228); root = new GameObject(RootName).transform; var log = new StringBuilder();
        var all = Everything().Where(t => !t.IsChildOf(root)).ToArray();

        // ---- 1. one-for-one upgrades of existing props
        Transform cliffs = Group("01 / Sculpted cavern cliffs"), crates = Group("02 / Bound timber crates"), columns = Group("03 / Fluted columns"); var hidden = new List<MeshRenderer>(); var towers = new List<GameObject>();
        foreach (var t in all)
        {
            var f = t.GetComponent<MeshFilter>(); var r = t.GetComponent<MeshRenderer>(); if (f == null || r == null || f.sharedMesh == null || !Replaced(f.sharedMesh.name)) continue; string mesh = f.sharedMesh.name;
            if (mesh.StartsWith("CavernCliff_"))
            {
                var g = Put("Cliff_" + mesh.Substring(12, 1), cliffs, t.position, t.rotation * Quaternion.Euler(0, rnd.Next(2) * 180, 0), t.lossyScale); if (t.name.StartsWith("Cliff ")) towers.Add(g);
            }
            else if (mesh.StartsWith("Crate ")) Put("VaultCrate", crates, r.bounds.center, Quaternion.Euler(0, t.eulerAngles.y + 90 * rnd.Next(4), 0), Vector3.one * (f.sharedMesh.bounds.size.x * t.lossyScale.x / 1.2f));
            else { var b = r.bounds; Put("VaultColumn", columns, new Vector3(b.center.x, b.min.y, b.center.z), t.parent != null ? Quaternion.Euler(0, t.parent.eulerAngles.y, 0) : Quaternion.identity, new Vector3(b.size.x / 1.56f, b.size.y / 5.6f, b.size.z / 1.56f)); }
            hidden.Add(r);
        }
        foreach (var r in hidden) Show(r, false);

        // ---- 2. wall runs from the modular wall names: tile cell and outward direction
        var floor = new HashSet<(int, int)>(); foreach (var t in all) { var m = Regex.Match(t.name, @"^Tile \[(-?\d+), (-?\d+)\]"); if (m.Success) floor.Add((int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value))); }
        var cells = new Dictionary<(int, int, int, int), Transform>(); foreach (var t in all) { var m = Cell.Match(t.name); if (m.Success) cells[(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value))] = t; }
        var runs = new List<Run>(); var corners = new List<(Vector3 p, float yaw)>();
        foreach (var c in cells.Keys.OrderBy(k => k.Item1).ThenBy(k => k.Item2))
        {
            var (x, z, dx, dz) = c; int ax = dz != 0 ? 1 : 0, az = dx != 0 ? 1 : 0; if (cells.ContainsKey((x - ax, z - az, dx, dz))) continue;
            int n = 1; while (cells.ContainsKey((x + ax * n, z + az * n, dx, dz))) n++;
            runs.Add(new Run { a = new Vector3(x + .5f + dx * .5f - ax * .5f, 0, z + .5f + dz * .5f - az * .5f), along = new Vector3(ax, 0, az), into = new Vector3(-dx, 0, -dz), length = n });
        }
        foreach (var c in floor) foreach (var dx in new[] { -1, 1 }) foreach (var dz in new[] { -1, 1 })
            if (cells.ContainsKey((c.Item1, c.Item2, dx, 0)) && cells.ContainsKey((c.Item1, c.Item2, 0, dz))) corners.Add((new Vector3(c.Item1 + .5f + dx * .5f, 0, c.Item2 + .5f + dz * .5f) - new Vector3(dx, 0, dz) * .30f, Mathf.Atan2(-dx, -dz) * Mathf.Rad2Deg));
        log.AppendLine($"walls {cells.Count}, runs {runs.Count}, corners {corners.Count}");

        // everything already mounted on or standing near a wall is an obstacle; long trim bands are deliberately ignored
        foreach (var r in all.Select(t => t.GetComponent<MeshRenderer>()).Where(r => r != null))
        {
            string top = r.transform.root.name, path = r.transform.parent != null ? r.transform.parent.name + "/" + r.name : r.name; if (r.transform.parent != null && r.transform.parent.parent != null) path = r.transform.parent.parent.name + "/" + path;
            bool mounted = top.StartsWith("09 /") || top.StartsWith("10 /") || top.StartsWith("14 /") || top.StartsWith("16 /") && path.Contains("crack") || top.StartsWith("11 /") && !r.name.Contains("Trim") && !path.Contains("carved stone bands") || path.Contains("Entrance stone arch") || path.Contains("doorway");
            if (mounted) { var b = r.bounds; b.Expand(.14f); taken.Add(b); }
        }

        // ---- 3. arches across the corridors
        var arches = Group("04 / Gothic corridor arches"); Physics.SyncTransforms();
        void Arches(bool alongZ, float centre, float from, float to, int want, float spacing)
        {
            Vector3 travel = alongZ ? Vector3.forward : Vector3.right, side = alongZ ? Vector3.right : Vector3.forward; float last = -999; int made = 0;
            for (float s = from; s <= to && made < want; s += .1f)
            {
                if (s - last < spacing) continue; Vector3 o = travel * s + side * centre;
                bool wall = true; float lo = -99, hi = 99;
                foreach (float e in new[] { -.55f, 0, .55f }) foreach (int d in new[] { -1, 1 })
                    { if (!Physics.Raycast(o + travel * e + Vector3.up * 4.2f, side * d, out var h, 7, ~0, QueryTriggerInteraction.Ignore) || !h.collider.name.StartsWith("Wall")) { wall = false; continue; } if (d < 0) { if (lo > -90 && Mathf.Abs(lo + h.distance) > .05f) wall = false; lo = -h.distance; } else { if (hi < 90 && Mathf.Abs(hi - h.distance) > .05f) wall = false; hi = h.distance; } }
                if (!wall) continue; float span = hi - lo; string kind = span < 6 ? "Arch_5m" : span < 8.8f ? "Arch_8m" : "Arch_10m"; float half = kind == "Arch_5m" ? 4.6f : kind == "Arch_8m" ? 7.6f : 9.6f; if (span / half < .8f || span / half > 1.25f) continue;
                Vector3 c = o + side * (lo + hi) / 2; Bounds A = Box(c + side * span / 2, travel, -side, 1.2f, 3.1f, 5.6f, .95f), B = Box(c - side * span / 2, travel, side, 1.2f, 3.1f, 5.6f, .95f); if (!Free(A) || !Free(B)) continue;
                Put(kind, arches, c, Quaternion.LookRotation(travel), new Vector3(span / half, 1, 1), Glow(c)); A.Expand(.5f); B.Expand(.5f); taken.Add(A); taken.Add(B); last = s; made++;
            }
        }
        Arches(true, 0, -7.6f, -4.6f, 1, 4); Arches(true, 0, 2.4f, 4.6f, 1, 4); Arches(false, 20.5f, 13.7f, 18.4f, 1, 4); Arches(true, 21.5f, 23.6f, 32.4f, 2, 4.2f); Arches(false, 35.5f, 12.6f, 18.4f, 2, 3.8f);
        Arches(true, 9.5f, 38.6f, 43.4f, 1, 4); Arches(false, 46.5f, 12.6f, 27.4f, 3, 4.6f); Arches(true, 42, 62.7f, 71.3f, 2, 4.4f);

        // ---- 4. banners on the long walls, then shafts at a steady rhythm
        var banners = Group("05 / Aurora order banners"); var shafts = Group("06 / Wall shafts and pinnacles"); var hung = new List<Vector3>();
        foreach (var r in runs.Where(r => r.length >= 6).OrderByDescending(r => r.length))
        {
            int want = Mathf.Clamp(r.length / 7, 1, 3);
            for (float s = 1.4f; s < r.length - 1.4f && want > 0; s += .25f)
            {
                Vector3 p = r.a + r.along * s; bool passage = p.x < 27.5f && p.z > 27.5f; if (passage || hung.Any(h => (h - p).magnitude < 6.2f)) continue; var b = Box(p, r.along, r.into, 1.95f, 3.65f, 6.35f, .4f); if (!Free(b)) continue;
                bool big = rnd.Next(3) > 0; Put(big ? "Banner_A" : "Banner_B", banners, p, Quaternion.LookRotation(r.into), new Vector3(1, 1, 1), null, p.z > 67 ? "VaultClothViolet" : null); taken.Add(b); hung.Add(p); want--;
            }
        }
        foreach (var r in runs.Where(r => r.length >= 3))
        {
            float last = -99;
            for (float s = .75f; s <= r.length - .75f; s += .25f)
            {
                if (s - last < 3.9f) continue; Vector3 p = r.a + r.along * s; var b = Box(p, r.along, r.into, 1.12f, 2.72f, 6.4f, .55f); if (!Free(b)) continue;
                float top = 6.5f; if (Physics.Raycast(p - r.into * .36f + Vector3.up * 9.5f, Vector3.down, out var h, 6, ~0, QueryTriggerInteraction.Ignore) && h.collider.name.StartsWith("Wall")) top = h.point.y;
                Put("WallShaft", shafts, p + Vector3.up * Mathf.Clamp(top - 6.5f, -.12f, .5f), Quaternion.LookRotation(r.into), Vector3.one, Glow(p)); taken.Add(b); last = s;
            }
        }

        // ---- 5. low rubble against walls and crystals in dead corners (all below knee height or out of the walkable margin)
        var debris = Group("07 / Rubble along the walls"); var growth = Group("08 / Crystal growth");
        foreach (var r in runs.Where(r => r.length >= 3))
            for (float s = R(1, 3); s < r.length - .9f; s += R(3.2f, 7.5f)) { Vector3 p = r.a + r.along * s; var b = Box(p, r.along, r.into, 1.7f, .02f, .5f, .5f); if (!Free(b)) continue; Put(rnd.Next(2) == 0 ? "Rubble_A" : "Rubble_B", debris, p, Quaternion.LookRotation(r.into), Vector3.one * R(.8f, 1.15f)); taken.Add(b); }
        foreach (var (p, yaw) in corners) { var b = new Bounds(p + Vector3.up * .4f, new Vector3(.6f, .8f, .6f)); if (!Free(b) || rnd.Next(100) < 30) continue; Put("Crystals_" + "ABC"[rnd.Next(3)], growth, p, Quaternion.Euler(R(-6, 6), yaw + R(-30, 30), 0), Vector3.one * R(.5f, .85f), Glow(p)); taken.Add(b); }

        // big clusters embedded in the cliff faces that show above the walls
        var centre2 = new Vector3(29, 0, 45); int big2 = 0;
        for (int i = 0; i < towers.Count; i++)
        {
            if (i % 2 == 1) continue; var g = towers[i]; var mf = g.GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("LOD1")); var col = mf.gameObject.AddComponent<MeshCollider>();
            try
            {
                Vector3 near = floor.Select(c => new Vector3(c.Item1 + .5f, 0, c.Item2 + .5f)).OrderBy(c => (c - g.transform.position).sqrMagnitude).First(); Vector3 dir = g.transform.position - near; dir.y = 0; dir.Normalize(); Vector3 o = g.transform.position - dir * 7 + Vector3.up * R(8.2f, 12f) + Vector3.Cross(dir, Vector3.up) * R(-1.4f, 1.4f);
                if (!col.Raycast(new Ray(o, dir), out var h, 14)) continue; Vector3 up = (h.normal + Vector3.up * .75f - dir * .5f).normalized; float k = R(2.0f, 3.6f);
                Put("Crystals_" + "ABC"[rnd.Next(3)], growth, h.point - h.normal * .25f, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, R(0, 360), 0), Vector3.one * k, Glow(h.point)); big2++;
            }
            finally { UnityEngine.Object.DestroyImmediate(col); }
        }

        // ---- 6. cavern roof, stalactites and the broken ring over the arena
        var roof = Group("09 / Cavern roof and stalactites"); Put("CavernCeiling", roof, Vector3.zero, Quaternion.identity, Vector3.one); var ring = new Vector3(42, 11.2f, 84.5f);
        var pts = Regex.Matches(File.ReadAllText("ArtSource/Student1/VaultDetailKit/Exports/CeilingPoints.json"), @"\[(-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\]").Cast<Match>().Select(m => new Vector3(F(m, 1), F(m, 2), F(m, 3))).Where(p => p.y > 19 && p.x > -34 && p.x < 92 && p.z > -28 && p.z < 118).OrderBy(_ => rnd.Next()).ToList();
        var used = new List<Vector3>();
        foreach (var p in pts)
        {
            if (used.Count >= 84) break; if (used.Any(u => (u - p).sqrMagnitude < 72) || new Vector2(p.x - ring.x, p.z - ring.z).magnitude < 12) continue; used.Add(p); float k = R(.8f, 1.7f);
            if (used.Count % 6 == 0) Put("Crystals_" + "ABC"[rnd.Next(3)], roof, p + Vector3.up * .3f, Quaternion.Euler(180 + R(-14, 14), R(0, 360), R(-14, 14)), Vector3.one * R(3.2f, 5.2f), Glow(p));
            else Put(rnd.Next(2) == 0 ? "Stalactite_A" : "Stalactite_B", roof, p + Vector3.up * .8f, Quaternion.Euler(0, R(0, 360), 0), new Vector3(k, k * R(.9f, 1.35f), k));
        }
        var halo = Group("10 / Shattered Aether ring"); var tilt = Quaternion.Euler(5, 0, 3); Put("AetherRing", halo, ring, tilt, Vector3.one, "VaultCrystalViolet");
        for (int i = 0; i < 4; i++) { float a = (45 + 90 * i) * Mathf.Deg2Rad; Vector3 at = ring + tilt * new Vector3(Mathf.Cos(a) * 7.5f, .5f, Mathf.Sin(a) * 7.5f); for (int k = 0; k < 2; k++) Put("GiantChain", halo, at + Vector3.up * (16.0f * (k + 1)), Quaternion.identity, Vector3.one); }

        foreach (var g in new[] { shafts, banners, arches }) foreach (Transform t in g)
        {
            var anchor = new GameObject("Light sample").transform; anchor.SetParent(t, false); anchor.position = new Vector3(t.position.x, 0, t.position.z) + (g == arches ? Vector3.zero : t.forward * 2.4f) + Vector3.up * 5;
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.probeAnchor = anchor;
        }

        // decorative roots take part in occlusion but not in physics, baking or navigation
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        if (root.GetComponentsInChildren<Collider>(true).Length > 0) throw new Exception("Decoration must not contain colliders.");
        EditorSceneManager.MarkAllScenesDirty();
        foreach (var kv in count) log.Append(kv.Key + " x" + kv.Value + ", "); log.AppendLine($"\nhidden originals {hidden.Count}, cliff crystals {big2}, banners {hung.Count}"); return log.ToString();
    }
    static float F(Match m, int g) => float.Parse(m.Groups[g].Value, System.Globalization.CultureInfo.InvariantCulture);
}
