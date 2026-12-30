using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

// Step 1. Writes every original character mesh (rest pose, metres, character space) to Library/CharacterDetail/In
// so Blender can add detail to it. Reads assets only; nothing in the project or scene is changed.
public static class ExportCharacterMeshes
{
    public const string Dir = "Library/CharacterDetail/In";
    static readonly (string key, string path)[] Models =
    {
        ("Arc", "Assets/Models/Custom/ArcExplorer/ArcExplorer.fbx"), ("RiftWarden", "Assets/Models/Custom/RiftWarden/RiftWarden_Animated_Upgraded_v2.fbx"),
        ("Relay", "Assets/Models/Custom/Relay/Relay.fbx"), ("EchoWarden", "Assets/Resources/CrystalEchoWarden/CrystalEchoWarden.fbx"),
        ("Disruptor", "Assets/Models/Custom/RiftDisruptor/RiftDisruptor.fbx"), ("VaultHound", "Assets/Models/Custom/VaultHound/VaultHound_Animated.fbx"), ("Carbine", "Assets/Prefabs/Player/ArcRescueCarbine.prefab"),
    };
    static string Esc(string s) => "\"" + s.Replace("\\", "/").Replace("\"", "'") + "\"";
    static string Mat(Matrix4x4 m) => "[" + string.Join(",", Enumerable.Range(0, 16).Select(i => m[i / 4, i % 4].ToString("R", System.Globalization.CultureInfo.InvariantCulture))) + "]";

    public static string Main()
    {
        if (Directory.Exists(Dir)) Directory.Delete(Dir, true); Directory.CreateDirectory(Dir); var log = new StringBuilder(); var json = new List<string>();
        foreach (var (key, path) in Models)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (model == null) { log.AppendLine("MISSING " + path); continue; }
            int tris = 0, n = 0; float worst = 0; var box = new Bounds(); bool first = true;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var skin = r as SkinnedMeshRenderer; var mesh = skin ? skin.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh; if (mesh == null) continue;
                var toRoot = Matrix4x4.identity; /* the FBX root's own rotation and scale belong to the rest pose */ Matrix4x4 m; string[] bones = new string[0]; BoneWeight[] w = null;
                if (skin)
                {
                    var bind = mesh.bindposes; w = mesh.boneWeights; bones = skin.bones.Select(b => b != null ? b.name : "null").ToArray(); int main = w.Length > 0 ? w[0].boneIndex0 : 0; m = toRoot * skin.bones[main].localToWorldMatrix * bind[main];
                    foreach (int b in w.Select(x => x.boneIndex0).Distinct()) { var o = toRoot * skin.bones[b].localToWorldMatrix * bind[b]; for (int i = 0; i < 16; i++) worst = Mathf.Max(worst, Mathf.Abs(o[i] - m[i])); }
                }
                else m = toRoot * r.transform.localToWorldMatrix;
                Vector3[] v, nor; Vector2[] uv; int subs; var submeshes = new List<int[]>();
                using (var data = MeshUtility.AcquireReadOnlyMeshData(mesh))
                {
                    var d = data[0]; var a = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(a); v = a.ToArray(); if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)) d.GetNormals(a); nor = a.ToArray(); a.Dispose();
                    var u = new Unity.Collections.NativeArray<Vector2>(d.vertexCount, Unity.Collections.Allocator.Temp); if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)) d.GetUVs(0, u); uv = u.ToArray(); u.Dispose(); subs = d.subMeshCount;
                    for (int s = 0; s < subs; s++) { var t = new Unity.Collections.NativeArray<int>(d.GetSubMesh(s).indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(t, s); submeshes.Add(t.ToArray()); t.Dispose(); }
                }
                string file = $"{key}__{n:00}.bin"; n++;
                using (var o = new BinaryWriter(File.Create(Dir + "/" + file)))
                {
                    o.Write(v.Length); foreach (var x in v) { var p = m.MultiplyPoint3x4(x); o.Write(p.x); o.Write(p.y); o.Write(p.z); if (first) { box = new Bounds(p, Vector3.zero); first = false; } box.Encapsulate(p); }
                    foreach (var x in uv) { o.Write(x.x); o.Write(x.y); }
                    foreach (var x in v.Select((_, i) => w != null && w.Length > 0 ? w[i].boneIndex0 : 0)) o.Write(x);
                    o.Write(subs); foreach (var s in submeshes) { o.Write(s.Length); foreach (int i in s) o.Write(i); tris += s.Length / 3; }
                }
                int blended = w == null ? 0 : w.Count(x => x.weight0 < .999f);
                json.Add($"{{\"character\":{Esc(key)},\"file\":{Esc(file)},\"renderer\":{Esc(r.name)},\"mesh\":{Esc(mesh.name)},\"path\":{Esc(path)},\"skinned\":{(skin ? "true" : "false")},\"flip\":{(m.determinant < 0 ? "true" : "false")},\"blended\":{blended},\"matrix\":{Mat(m)},\"bones\":[{string.Join(",", bones.Select(Esc))}],\"materials\":[{string.Join(",", r.sharedMaterials.Select(x => Esc(x != null ? x.name : "null")))}]}}");
            }
            log.AppendLine($"{key}: {n} meshes, {tris} tris, bounds {box.min:F2} {box.max:F2}, bind spread {worst:E1}, blended {json.Where(j => j.Contains("\"character\":\"" + key + "\"")).Count(j => !j.Contains("\"blended\":0,"))}");
        }
        File.WriteAllText(Dir + "/index.json", "[\n" + string.Join(",\n", json) + "\n]"); return log.ToString();
    }
}
