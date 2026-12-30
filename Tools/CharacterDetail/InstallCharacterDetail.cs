using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

// Step 3. Builds Unity meshes from Library/CharacterDetail/Out with the original bones and bind poses, then shows them on
// the characters in SkybreakMain. Models, rigs, clips, prefabs, colliders and AI are not modified.
//   Main     build the meshes and install       Remove     put the original meshes and materials back
public static class InstallCharacterDetail
{
    const string In = "Library/CharacterDetail/In", Out = "Library/CharacterDetail/Out", Models = "Assets/Models/Custom/CharacterDetail";
    class Source { public string character = null, file = null, renderer = null, mesh = null, path = null; public bool skinned = false; public float[] matrix = null; public string[] materials = null; }
    class Built { public string character = null, file = null, renderer = null, mesh = null, path = null; public int triangles = 0; public string[] added = null; public float[] position = null, size = null; }
    static T[] Read<T>(string p) => Newtonsoft.Json.JsonConvert.DeserializeObject<T[]>(File.ReadAllText(p));
    static string Safe(string s) => string.Concat(s.Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_'));
    static string AssetPath(Built b) => $"{Models}/{b.character}/{Safe(b.renderer)}.asset";
    static Dictionary<string, Material> library;
    static Material Find(string name) { library ??= AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials/Characters" }).Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).GroupBy(m => m.name).ToDictionary(g => g.Key, g => g.First()); return library.TryGetValue(name, out var m) ? m : throw new Exception("Material not found: " + name); }
    static Mesh Original(Built b) => AssetDatabase.LoadAllAssetsAtPath(b.path).OfType<Mesh>().FirstOrDefault(m => m.name == b.mesh);
    static Mesh AnyOriginal(Built b) => Original(b) ?? AssetDatabase.FindAssets(b.mesh + " t:Mesh", new[] { "Assets/Models/Custom" }).Select(g => AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(m => m != null && m.name == b.mesh && !AssetDatabase.GetAssetPath(m).StartsWith(Models));
    static Transform[] Everything()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first."); var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (s.name != "SkybreakMain") throw new Exception("Open SkybreakMain.");
        return s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
    }
    static void Mark(UnityEngine.Object o) { PrefabUtility.RecordPrefabInstancePropertyModifications(o); EditorUtility.SetDirty(o); }

    static Mesh Build(Built b, Source src)
    {
        Vector3[] p, n; Vector2[] uv; int[] bone; int[][] subs;
        using (var r = new BinaryReader(File.OpenRead($"{Out}/{b.file}")))
        {
            int c = r.ReadInt32(); p = new Vector3[c]; n = new Vector3[c]; uv = new Vector2[c]; bone = new int[c]; for (int i = 0; i < c; i++) p[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < c; i++) n[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < c; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < c; i++) bone[i] = r.ReadInt32(); subs = new int[r.ReadInt32()][]; for (int s = 0; s < subs.Length; s++) { subs[s] = new int[r.ReadInt32()]; for (int i = 0; i < subs[s].Length; i++) subs[s][i] = r.ReadInt32(); }
        }
        var m = Matrix4x4.identity; bool flip = false;
        if (src != null) { for (int i = 0; i < 16; i++) m[i / 4, i % 4] = src.matrix[i]; flip = m.determinant < 0; }
        else m = Matrix4x4.TRS(new Vector3(b.position[0], b.position[1], b.position[2]), Quaternion.identity, new Vector3(b.size[0], b.size[1], b.size[2]));
        var back = m.inverse; var normal = m.transpose; for (int i = 0; i < p.Length; i++) { p[i] = back.MultiplyPoint3x4(p[i]); n[i] = normal.MultiplyVector(n[i]).normalized; }
        var mesh = new Mesh { name = b.mesh, indexFormat = p.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(p); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.subMeshCount = subs.Length;
        for (int s = 0; s < subs.Length; s++) { if (flip) for (int i = 0; i < subs[s].Length; i += 3) (subs[s][i], subs[s][i + 1]) = (subs[s][i + 1], subs[s][i]); mesh.SetTriangles(subs[s], s); }
        if (src != null && src.skinned) { mesh.boneWeights = bone.Select(k => new BoneWeight { boneIndex0 = k, weight0 = 1 }).ToArray(); mesh.bindposes = Original(b).bindposes; }
        mesh.RecalculateTangents(); mesh.RecalculateBounds(); MeshUtility.Optimize(mesh); return mesh;
    }

    public static string Main()
    {
        // overwriting a mesh that is on screen leaves stale data on the graphics card, so always start from new assets
        if (AssetDatabase.IsValidFolder(Models)) { Remove(); AssetDatabase.DeleteAsset(Models); }
        var all = Everything(); library = null; var log = new StringBuilder(); var built = Read<Built>(Out + "/index.json"); var source = Read<Source>(In + "/index.json").ToDictionary(s => s.file); var ready = new Dictionary<Built, Mesh>();
        foreach (var c in built.Select(b => b.character).Distinct()) Directory.CreateDirectory(Models + "/" + c); AssetDatabase.Refresh();
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var b in built)
            {
                source.TryGetValue(b.file, out var src); var mesh = Build(b, src); string path = AssetPath(b); if (!AssetDatabase.IsValidFolder(Path.GetDirectoryName(path).Replace('\\', '/'))) throw new Exception("Missing folder for " + path);
                AssetDatabase.CreateAsset(mesh, path); ready[b] = mesh;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.SaveAssets();

        foreach (var group in built.Where(b => b.character != "Rifle").GroupBy(b => b.character))
        {
            int swapped = 0; foreach (var b in group)
            {
                var original = AnyOriginal(b);
                int slots = source[b.file].materials.Length; int hits = 0;
                foreach (var t in all)
                {
                    var skin = t.GetComponent<SkinnedMeshRenderer>(); var filter = t.GetComponent<MeshFilter>(); var now = skin != null ? skin.sharedMesh : filter != null ? filter.sharedMesh : null; if (now == null || now != original && now != ready[b]) continue;
                    if (skin != null) { var local = skin.localBounds; if (now == original) { local.Expand(local.size * .2f); skin.localBounds = local; } skin.sharedMesh = ready[b]; Mark(skin); } else { filter.sharedMesh = ready[b]; Mark(filter); }
                    var r = t.GetComponent<Renderer>(); r.sharedMaterials = r.sharedMaterials.Take(slots).Concat((b.added ?? new string[0]).Select(Find)).ToArray(); Mark(r); hits++;
                }
                if (hits == 0) log.AppendLine($"NOT PLACED {b.character}/{b.renderer} original {(original == null ? "missing" : "ok")}"); swapped += hits;
            }
            log.AppendLine($"{group.Key}: {group.Sum(b => b.triangles)} tris, {group.Sum(b => ready[b].vertexCount)} verts, {swapped} renderers");
        }
        var arc = all.First(t => t.GetComponent<Skybreak.Player.ArcImportedPresentation>() != null).gameObject; var rifle = arc.GetComponent<Skybreak.Player.ArcRifleDetail>(); if (rifle == null) rifle = arc.AddComponent<Skybreak.Player.ArcRifleDetail>();
        rifle.parts = built.Where(b => b.character == "Rifle").Select(b => new Skybreak.Player.ArcRifleDetail.Part { objectName = b.renderer, mesh = ready[b], extraMaterials = b.added.Select(Find).ToArray() }).ToArray(); EditorUtility.SetDirty(rifle); log.AppendLine("Rifle parts " + rifle.parts.Length);
        EditorSceneManager.MarkAllScenesDirty(); return log.ToString();
    }

    public static string Remove()
    {
        var all = Everything(); int n = 0; var slots = Read<Source>(In + "/index.json").ToDictionary(x => x.file, x => x.materials.Length);
        foreach (var b in Read<Built>(Out + "/index.json").Where(b => b.character != "Rifle"))
        {
            var mine = AssetDatabase.LoadAssetAtPath<Mesh>(AssetPath(b)); var original = AnyOriginal(b); if (mine == null || original == null) continue;
            foreach (var t in all)
            {
                var skin = t.GetComponent<SkinnedMeshRenderer>(); var filter = t.GetComponent<MeshFilter>();
                if (skin != null && skin.sharedMesh == mine) { skin.sharedMesh = original; var local = skin.localBounds; local.size /= 1.2f; skin.localBounds = local; Mark(skin); } else if (filter != null && filter.sharedMesh == mine) { filter.sharedMesh = original; Mark(filter); } else continue;
                var r = t.GetComponent<Renderer>(); r.sharedMaterials = r.sharedMaterials.Take(slots[b.file]).ToArray(); Mark(r); n++;
            }
        }
        foreach (var x in all.Select(t => t.GetComponent<Skybreak.Player.ArcRifleDetail>()).Where(x => x != null)) UnityEngine.Object.DestroyImmediate(x);
        EditorSceneManager.MarkAllScenesDirty(); return n + " renderers restored. Save the scene to keep this.";
    }
}
