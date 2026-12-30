using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

// Lighting and reflections for SkybreakMain.
//   Main         lantern and pedestal lights become Mixed (live highlights, baked shadows) and every room section gets a reflection probe
//   BakeLight    start the lightmap bake; poll Lightmapping.isRunning       BakeReflections   photograph each room into its probe (after the light bake)
//   Remove       lights back to Baked, probes deleted (then bake again, or restore the lightmaps from git)
public static class InstallLighting
{
    const string Root = "25 / Room reflections", Folder = "Assets/Lighting/RoomReflections";
    static void Check() { if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first."); if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "SkybreakMain") throw new Exception("Open SkybreakMain."); }
    static Transform[] All() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
    static IEnumerable<Light> Lamps() => All().Select(t => t.GetComponent<Light>()).Where(l => l != null && l.type == LightType.Point && l.transform.parent != null && (l.transform.parent.name.StartsWith("Vault wall lantern") || l.transform.parent.name == "CrystalPedestal" || l.transform.parent.name.StartsWith("Guardian statue ")));
    static void Mark(UnityEngine.Object o) { PrefabUtility.RecordPrefabInstancePropertyModifications(o); EditorUtility.SetDirty(o); }

    public static string Main()
    {
        Check(); int n = 0; foreach (var l in Lamps()) { l.lightmapBakeType = LightmapBakeType.Mixed; l.shadows = LightShadows.Soft; l.renderMode = LightRenderMode.Auto; bool statue = l.transform.parent.name.StartsWith("Guardian"); l.name = l.name.StartsWith("Warm") ? "Warm local glow / mixed, baked shadows" : statue ? "Guardian crystal spill / mixed, baked shadows" : "Crystal soft glow / mixed, baked shadows"; if (statue) { l.intensity = 1.6f; l.range = 3.6f; } Mark(l); Mark(l.gameObject); n++; }
        // the statue light sat inside the old crystal; the new one is a little further forward
        foreach (var t in All().Where(t => t.name.StartsWith("Guardian crystal spill"))) { var p = t.localPosition; p.z = .82f; t.localPosition = p; Mark(t); }
        foreach (var t in All().Where(t => t.parent == null && t.name == Root).ToArray()) UnityEngine.Object.DestroyImmediate(t.gameObject); var root = new GameObject(Root).transform; var log = new StringBuilder(n + " lights set to Mixed\n");
        foreach (Transform s in All().First(t => t.parent == null && t.name.StartsWith("01 / STONE FLOOR")))
        {
            var rs = s.GetComponentsInChildren<MeshRenderer>(); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); var c = new Vector3(b.center.x, 2.1f, b.center.z);
            // step aside when the middle of the room is inside a crate, statue or pedestal
            for (int i = 1; i < 60 && Physics.CheckSphere(c, .55f, ~0, QueryTriggerInteraction.Ignore); i++) c = new Vector3(b.center.x, 2.1f, b.center.z) + Quaternion.Euler(0, i * 67, 0) * Vector3.forward * (.12f * i);
            var g = new GameObject("Reflections / " + s.name); g.transform.SetParent(root, false); g.transform.position = c; var p = g.AddComponent<ReflectionProbe>(); p.mode = ReflectionProbeMode.Custom; p.renderDynamicObjects = true; p.resolution = b.size.x * b.size.z > 300 ? 256 : 128; p.hdr = true; p.boxProjection = true; p.importance = 5; p.intensity = 1; p.blendDistance = .8f; p.nearClipPlane = .15f; p.farClipPlane = 90; p.shadowDistance = 40; p.clearFlags = ReflectionProbeClearFlags.Skybox;
            var size = new Vector3(b.size.x + .5f, 9, b.size.z + .5f); p.size = size; p.center = new Vector3(b.center.x, 4.3f, b.center.z) - c; log.AppendLine($"{s.name}: {size:F1} at {c:F1}");
        }
        EditorSceneManager.MarkAllScenesDirty(); return log.ToString();
    }
    public static string BakeLight() { Check(); Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand; return "started " + Lightmapping.BakeAsync(); }
    public static string BakeReflections()
    {
        Check(); Directory.CreateDirectory(Folder); var root = All().First(t => t.parent == null && t.name == Root); var log = new StringBuilder(); var hidden = new List<GameObject>();
        // people and robots move, so they must not be frozen into the room's reflection
        foreach (var t in All()) if (t.gameObject.activeInHierarchy && (t.GetComponent<SkinnedMeshRenderer>() != null || t.GetComponent<UnityEngine.AI.NavMeshAgent>() != null || t.GetComponent<CharacterController>() != null)) { hidden.Add(t.gameObject); }
        foreach (var g in hidden) g.SetActive(false); bool fog = RenderSettings.fog; RenderSettings.fog = false;
        try
        {
            foreach (var p in root.GetComponentsInChildren<ReflectionProbe>())
            {
                string path = $"{Folder}/{string.Concat(p.name.Replace("Reflections / ", "").Select(ch => char.IsLetterOrDigit(ch) ? ch : '_'))}.exr"; bool ok = Lightmapping.BakeReflectionProbe(p, path); AssetDatabase.ImportAsset(path);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter; if (ti != null && ti.textureCompression != TextureImporterCompression.CompressedHQ) { ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport(); }
                p.customBakedTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(path); Mark(p); log.AppendLine($"{p.name}: {ok} {(p.customBakedTexture ? p.customBakedTexture.width + " px" : "NO TEXTURE")}");
            }
        }
        finally { foreach (var g in hidden) g.SetActive(true); RenderSettings.fog = fog; }
        EditorSceneManager.MarkAllScenesDirty(); return log + "hidden while baking: " + hidden.Count;
    }
    public static string Remove()
    {
        Check(); foreach (var l in Lamps()) { l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.None; bool statue = l.transform.parent.name.StartsWith("Guardian"); l.name = l.name.StartsWith("Warm") ? "Warm local glow / baked" : statue ? "Guardian crystal spill / baked" : "Crystal soft glow / baked"; if (statue) { l.intensity = .9f; l.range = 2.8f; l.transform.localPosition = new Vector3(0, 2.09f, .493f); Mark(l.transform); } Mark(l); Mark(l.gameObject); }
        foreach (var t in All().Where(t => t.parent == null && t.name == Root).ToArray()) UnityEngine.Object.DestroyImmediate(t.gameObject); EditorSceneManager.MarkAllScenesDirty(); return "removed; bake again";
    }
}
