// Opens up the Rift Warden's chamber: every wall moves 4 m outwards with everything mounted on it, new wall and floor pieces fill the
// gaps, the crate cover is switched off and the navigation meshes are baked again. Runs once on SkybreakMain in Edit Mode; a second run refuses.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Skybreak.AI.RiftWarden;
using Skybreak.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class WidenBossRoom
{
    const float Push = 4, Radius = 16; const string Mark = "Boss chamber / widened by 4 m";
    static readonly Vector3 C = new Vector3(42, 0, 84.5f);
    static readonly StringBuilder report = new StringBuilder(); static readonly HashSet<Transform> done = new HashSet<Transform>();
    static GameObject Root(string start) => UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name.StartsWith(start));

    public static string Main()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != "Assets/Scenes/GameLevel/SkybreakMain.unity") throw new Exception("Open SkybreakMain in Edit Mode");
        if (Resources.FindObjectsOfTypeAll<Transform>().Any(t => t.name == Mark && t.gameObject.scene == scene)) throw new Exception("The room is already widened");
        report.Clear(); done.Clear(); var world = Probe();
        Crates(); Floor(); Walls(); Bands(); Props(); Named();
        foreach (var b in UnityEngine.Object.FindObjectsByType<RiftWardenBrain>(FindObjectsInactive.Include)) { b.arenaRadius = Radius; EditorUtility.SetDirty(b); }
        foreach (var i in UnityEngine.Object.FindObjectsByType<RiftCombatImpact>(FindObjectsInactive.Include)) { i.arenaReach = Mathf.Max(i.arenaReach, Radius + 6); EditorUtility.SetDirty(i); }
        foreach (var p in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include)) if (p.name.EndsWith("/ boss")) { p.size += new Vector3(Push * 2, 0, Push * 2); EditorUtility.SetDirty(p); }
        Lights();
        new GameObject(Mark).transform.SetParent(Root("07 /").transform, false);
        Physics.SyncTransforms(); Navigation(); Compare(world);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        return report.ToString();
    }

    // ------------------------------------------------------------------ how far things move
    static bool South(float dz) => dz < -8;
    static float X(float dx, float dz, float from = .4f) { float a = Mathf.Abs(dx); return South(dz) ? (a > 6 ? Mathf.Sign(dx) * Push : 0) : a > from ? Mathf.Sign(dx) * Push : 0; }
    static float Z(float dz, float from = .6f) => dz > from ? Push : dz < -from ? -Push : 0;
    static bool Corridor(Vector3 d) => Mathf.Abs(d.x) < 6 && d.z < -14.6f;
    static bool Around(Vector3 d) => Mathf.Abs(d.x) < 23 && d.z > -22.6f && d.z < 24;

    static void Move(Transform t, Vector3 by) { Undo.RecordObject(t, "Widen boss room"); t.position += by; done.Add(t); }
    static GameObject Copy(GameObject source, Vector3 by, string name = null)
    {
        var go = UnityEngine.Object.Instantiate(source, source.transform.parent); go.name = name ?? source.name; go.transform.SetPositionAndRotation(source.transform.position + by, source.transform.rotation); go.transform.localScale = source.transform.localScale;
        var from = source.GetComponentsInChildren<Renderer>(true); var to = go.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < to.Length; i++)
        {
            // Batched meshes carry their lightmap coordinates in the vertices, so the copies stay out of static batching.
            GameObjectUtility.SetStaticEditorFlags(to[i].gameObject, GameObjectUtility.GetStaticEditorFlags(to[i].gameObject) & ~StaticEditorFlags.BatchingStatic);
            var twin = to[i].GetComponent<LightmapTwin>(); if (twin == null) twin = to[i].gameObject.AddComponent<LightmapTwin>(); var origin = from[i].GetComponent<LightmapTwin>(); twin.source = origin != null ? origin.source : from[i]; twin.enabled = false; twin.enabled = true;
        }
        done.Add(go.transform); return go;
    }

    // ------------------------------------------------------------------ pieces
    static void Crates()
    {
        int n = 0;
        foreach (var t in Root("09 /").GetComponentsInChildren<Transform>()) if (t.name.StartsWith("COVER C") && Around(t.GetComponentInChildren<Collider>().bounds.center - C)) { t.gameObject.SetActive(false); n++; }
        foreach (var t in Root("23 /").GetComponentsInChildren<Transform>()) if (t.name.StartsWith("VaultCrate ") && Vector3.ProjectOnPlane(t.position - C, Vector3.up).magnitude < 13) { t.gameObject.SetActive(false); n++; }
        report.AppendLine("crate stacks and crates switched off: " + n);
    }
    static void Floor()
    {
        var tiles = new Dictionary<Vector2Int, Transform>();
        foreach (var t in Root("01 /").GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Tile [")) { var p = t.name.Substring(6, t.name.IndexOf(']') - 6).Split(','); tiles[new Vector2Int(int.Parse(p[0]), int.Parse(p[1]))] = t; }
        int n = 0; var rows = new Dictionary<int, Transform>(); foreach (var t in tiles.Values) if (t.parent.parent != null && t.parent.parent.name == "boss") rows[int.Parse(t.name.Substring(6, t.name.IndexOf(']') - 6).Split(',')[1])] = t.parent;
        var any = rows.Values.First().parent;
        for (int z = 66; z <= 107; z++) for (int x = 18; x <= 65; x++)
        {
            var cell = new Vector2Int(x, z); if (tiles.ContainsKey(cell)) continue;
            float dx = x - 41.5f, dz = z - 84, a = Mathf.Abs(dx), side = Mathf.Sign(dx);
            float oz = Mathf.Abs(dz) <= Push ? 0 : dz - Mathf.Sign(dz) * Push; bool south = oz < -8;
            float ox = south ? (a < 6 ? a : a < 10 ? 5.5f : a - Push) : a < Push ? .5f : a - Push; ox *= side;
            if (!tiles.TryGetValue(new Vector2Int(Mathf.RoundToInt(ox + 41.5f), Mathf.RoundToInt(oz + 84)), out var source) || source.name.Contains("widened")) continue;
            if (!rows.TryGetValue(z, out var row)) { row = new GameObject("Row Z=" + z).transform; row.SetParent(any, false); row.position = rows.Values.First().position; rows[z] = row; }
            var go = Copy(source.gameObject, new Vector3(dx - ox, 0, dz - oz), $"Tile [{x}, {z}] / widened"); go.transform.SetParent(row, true); n++;
        }
        report.AppendLine("floor tiles added: " + n);
    }
    static void Walls()
    {
        int moved = 0, added = 0, removed = 0;
        foreach (var t in Root("07 /").GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Wall [")).ToArray())
        {
            var r = t.GetComponent<Renderer>(); if (r == null) continue; var d = r.bounds.center - C; if (!Around(d) || d.z < -19.5f) continue; bool facesNorthSouth = r.bounds.size.x > r.bounds.size.z;
            if (Mathf.Abs(d.x) < 5 && d.z < -14.6f && !facesNorthSouth) { t.gameObject.SetActive(false); removed++; done.Add(t); continue; }
            if (d.z < -18.7f) continue;
            // cells of a straight wall that lie next to a cut are repeated across the gap
            if (facesNorthSouth && d.z > 0 && Mathf.Abs(d.x) < 1) { for (int i = 1; i <= Push; i++) { if (i == Push) continue; Copy(t.gameObject, new Vector3(Mathf.Sign(d.x) * i, 0, Push)); added++; } Copy(t.gameObject, new Vector3(0, 0, Push)); added++; }
            else if (facesNorthSouth && South(d.z) && Mathf.Abs(d.x) > 5 && Mathf.Abs(d.x) < 6) for (int i = 1; i <= Push; i++) { Copy(t.gameObject, new Vector3(Mathf.Sign(d.x) * i, 0, -Push)); added++; }
            else if (!facesNorthSouth && Mathf.Abs(d.z) < .4f) for (int i = 1; i <= Push; i++) { Copy(t.gameObject, new Vector3(Mathf.Sign(d.x) * Push, 0, i)); Copy(t.gameObject, new Vector3(Mathf.Sign(d.x) * Push, 0, -i)); added += 2; }
            Move(t, new Vector3(X(d.x, d.z), 0, Z(d.z))); moved++;
        }
        report.AppendLine($"walls moved {moved}, added {added}, corridor pieces switched off {removed}");
    }
    static void Bands()
    {
        var bands = Root("11 /").GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Stone band") && t.GetComponent<Renderer>() != null).ToArray(); int moved = 0, added = 0;
        var metre = bands.Where(t => t.name.EndsWith("/ 1m")).ToArray();
        foreach (var t in bands)
        {
            var b = t.GetComponent<Renderer>().bounds; var d = b.center - C; if (!Around(d)) continue; bool along = b.size.x > b.size.z; done.Add(t);
            if (Mathf.Abs(d.x) < 5 && d.z < -14.6f && !along) { var s = t.localScale; int axis = Mathf.Abs(Vector3.Dot(t.right, Vector3.forward)) > .7f ? 0 : Mathf.Abs(Vector3.Dot(t.up, Vector3.forward)) > .7f ? 1 : 2; s[axis] *= .5f; t.localScale = s; var now = t.GetComponent<Renderer>().bounds.center; t.position += new Vector3(0, 0, C.z + Squeeze(d.z) - now.z); moved++; continue; }
            float half = (along ? b.size.x : b.size.z) * .5f, mid = along ? d.x : d.z, lo = mid - half + .02f, hi = mid + half - .02f;
            float Shift(float v) => along ? X(v, d.z, 0) : Z(v, 0); float a = Shift(lo), c = Shift(hi); Vector3 across = along ? new Vector3(0, 0, Z(d.z)) : new Vector3(X(d.x, d.z), 0, 0), axisOf = along ? Vector3.right : Vector3.forward;
            int gap = Mathf.RoundToInt(c - a);
            if (gap > 0)
            {
                float length = half * 2;
                if (Mathf.Abs(length - gap) < .3f) { Copy(t.gameObject, across + axisOf * c); added++; }
                else
                {
                    var one = metre.Where(m => Quaternion.Angle(m.rotation, t.rotation) < 2).OrderBy(m => Vector3.Distance(m.position, t.position)).FirstOrDefault();
                    if (one == null) report.AppendLine("no 1 m band turned like " + t.name + " at " + d); else { var o = one.GetComponent<Renderer>().bounds.center; var level = b.center + across; for (int i = 0; i < gap; i++) { var at = level; if (along) at.x = C.x + hi + a + .5f + i; else at.z = C.z + hi + a + .5f + i; Copy(one.gameObject, at - o); added++; } }
                }
                Move(t, across + axisOf * a);
            }
            else Move(t, across + axisOf * a);
            moved++;
        }
        report.AppendLine($"carved bands moved {moved}, added {added}");
    }
    static float Squeeze(float dz) => -22.5f + (dz + 22.5f) * .5f;

    // Everything else moves as a whole: lanterns, conduits, panels, statues, columns, banners, shafts, crystals, rubble, cliffs.
    static void Props()
    {
        int n = 0; var moved = new SortedDictionary<string, int>();
        foreach (var start in new[] { "09 /", "11 /", "14 /", "15 /", "16 /", "23 /", "24 /" }) { var root = Root(start); if (root != null) for (int i = 0; i < root.transform.childCount; i++) Visit(root.transform.GetChild(i)); }
        void Visit(Transform t)
        {
            if (done.Contains(t) || !t.gameObject.activeInHierarchy) return;
            var parts = t.GetComponentsInChildren<Renderer>(true).Where(r => r is MeshRenderer).ToArray(); var lights = t.GetComponentsInChildren<Light>(true); if (parts.Length == 0 && lights.Length == 0) return;
            Bounds b; if (parts.Length > 0) { b = parts[0].bounds; foreach (var r in parts) if (r.bounds.size.sqrMagnitude > .0001f) b.Encapsulate(r.bounds); } else b = new Bounds(lights[0].transform.position, Vector3.one * .1f);
            if (parts.Length > 0 && parts.All(r => r.bounds.size.sqrMagnitude < .0001f)) b = new Bounds(t.position, Vector3.one * .1f);
            bool whole = t.GetComponent<LODGroup>() != null || t.GetComponent<Renderer>() != null || Mathf.Max(b.size.x, b.size.z) < 7 && t.parent != null && t.parent.parent != null;
            if (!whole) { for (int i = 0; i < t.childCount; i++) Visit(t.GetChild(i)); return; }
            var d = (t.GetComponent<LODGroup>() != null || t.name.Contains("statue") ? t.position : b.center) - C; if (!Around(d) || b.center.y > 12) return;
            Vector3 by; if (Corridor(d)) by = new Vector3(0, 0, Squeeze(d.z) - d.z); else by = new Vector3(X(d.x, d.z, 3.2f), 0, Z(d.z, 2.5f));
            if (by == Vector3.zero) return; Move(t, by); n++; string key = System.Text.RegularExpressions.Regex.Replace(t.name, @"\d+", "#"); moved[key] = moved.TryGetValue(key, out int q) ? q + 1 : 1;
        }
        report.AppendLine("props moved " + n + ": " + string.Join(", ", moved.Select(p => p.Key + " x" + p.Value)));
    }
    // The few pieces that would still stand inside the wider fighting circle go back to the walls.
    static void Named()
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid() && t.gameObject.activeInHierarchy).ToArray())
        {
            var d = t.position - C; if (!Around(d)) continue;
            if ((t.name == "Column2" || t.name.StartsWith("VaultColumn ") && !t.name.Contains("LOD")) && Mathf.Abs(d.x) > 12 && Mathf.Abs(d.z) < 3) t.position += new Vector3(Mathf.Sign(d.x) * 1.9f, 0, 0);
            if ((t.name == "CrystalPedestal" || t.name.StartsWith("CrystalPedestal ") ) && Mathf.Abs(d.z) < 4) t.position += new Vector3(Mathf.Sign(d.x) * 3.4f, 0, -1.6f);
            if (t.name == "AuroraReactorShrine" || t.name.StartsWith("FinalShrine ") && !t.name.Contains("LOD")) t.position += new Vector3(0, 0, 2.2f);
        }
    }

    // The lamps moved out with the walls, so the middle gets four dim lights of its own.
    static void Lights()
    {
        var hold = new GameObject("Boss chamber / soft fill lights").transform; var root = Root("17 /"); if (root != null) hold.SetParent(root.transform, false);
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? -1 : 1, z = i < 2 ? -1 : 1; var l = new GameObject("Soft fill " + (i + 1)).AddComponent<Light>(); l.transform.SetParent(hold, false); l.transform.position = C + new Vector3(x * 9.5f, 6.2f, z * 8.5f);
            l.type = LightType.Point; l.lightmapBakeType = LightmapBakeType.Realtime; l.shadows = LightShadows.None; l.range = 17; l.intensity = 42; l.color = i == 0 || i == 3 ? new Color(.62f, .70f, 1f) : new Color(1f, .78f, .58f);
        }
    }

    // ------------------------------------------------------------------ navigation
    static List<(Vector3 p, bool on)> Probe()
    {
        var list = new List<(Vector3, bool)>(); var types = Enumerable.Range(0, NavMesh.GetSettingsCount()).Select(i => NavMesh.GetSettingsByIndex(i).agentTypeID).ToArray();
        for (float x = -20; x <= 90; x += 1) for (float z = -40; z <= 61; z += 1) foreach (int type in types) { var p = new Vector3(x, 0, z); list.Add((new Vector3(x, type, z), NavMesh.SamplePosition(p, out _, .4f, new NavMeshQueryFilter { agentTypeID = type, areaMask = -1 }))); }
        return list;
    }
    static void Compare(List<(Vector3 p, bool on)> before) { var after = Probe(); int changed = 0, on = 0; for (int i = 0; i < before.Count; i++) { if (before[i].on) on++; if (before[i].on != after[i].on) changed++; } report.AppendLine($"walkable samples outside the room: {on}, changed by the new bake: {changed}"); }
    static void Navigation()
    {
        foreach (var s in UnityEngine.Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Exclude))
        {
            var b = new Bounds(s.transform.TransformPoint(s.center), s.size); string path = AssetDatabase.GetAssetPath(s.navMeshData); report.AppendLine($"surface '{s.name}' collects {s.collectObjects} {s.useGeometry}, volume {b.min} to {b.max}, data {path}");
            if (s.collectObjects == CollectObjects.Volume && !(b.min.x < 21 && b.max.x > 63 && b.max.z > 105 && b.max.z > 60)) { if (b.max.z < 70) continue; b.Encapsulate(new Vector3(20.5f, b.center.y, Mathf.Min(b.min.z, 64))); b.Encapsulate(new Vector3(63.5f, b.center.y, 106)); s.center = s.transform.InverseTransformPoint(b.center); s.size = b.size; EditorUtility.SetDirty(s); }
            var old = AssetDatabase.LoadAssetAtPath<NavMeshData>(path); s.BuildNavMesh();
            if (old != null && s.navMeshData != old) { var fresh = s.navMeshData; s.RemoveData(); string name = old.name; EditorUtility.CopySerialized(fresh, old); old.name = name; s.navMeshData = old; s.AddData(); EditorUtility.SetDirty(old); }
            EditorUtility.SetDirty(s);
        }
    }
}
