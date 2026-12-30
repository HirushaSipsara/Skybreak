using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEditor;

// Front and back view of every character in the main map, for before/after comparison. Leaves the scene unmodified.
// unity command run_script --file Tools/CharacterDetail/CaptureCharacterViews.cs --entry CaptureCharacterViews.Main --args Before
public static class CaptureCharacterViews
{
    // scene object, height of the subject's middle, camera distance
    static readonly (string name, string host, float mid, float distance)[] Subjects =
    {
        ("1_Arc", "ARC / Walk around the map", 1.22f, 3.5f), ("2_RiftWarden", "Rift Warden / owned boss", 1.85f, 5.2f), ("3_Relay", "Relay / owned support companion", 1.35f, 1.7f),
        ("4_EchoWarden", "Crystal Echo Warden / crystal 1", .62f, 2.6f), ("5_RiftDisruptor", "Rift Disruptor A / security hall north-west", 1.25f, 3.7f), ("6_VaultHound", "Vault Hound / west chamber / pursuer", .65f, 2.7f),
    };

    public static string Main(string folder)
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.name != "SkybreakMain") throw new Exception("Open SkybreakMain.");
        string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Docs/GV/LevelDesign/Reports/CharacterDetail", folder);
        Directory.CreateDirectory(dir);
        bool async = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = false;
        bool fog = RenderSettings.fog; var fogColour = RenderSettings.fogColor; float density = RenderSettings.fogDensity;
        var mood = UnityEngine.Object.FindAnyObjectByType<Skybreak.World.MapAtmosphere>();
        var weights = mood.zones.Select(z => z.volume != null ? z.volume.weight : 0).ToArray(); var own = mood.zones.Select(z => z.weight).ToArray();
        var go = new GameObject("Temporary character camera") { hideFlags = HideFlags.HideAndDontSave };
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32); var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            var cam = go.AddComponent<Camera>(); var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.volumeLayerMask = ~0;
            var main = Camera.main; cam.clearFlags = main.clearFlags; cam.backgroundColor = main.backgroundColor;
            cam.nearClipPlane = .1f; cam.farClipPlane = main.farClipPlane; cam.allowHDR = true; cam.targetTexture = rt;
            // one soft neutral key light, identical in every set, so the shapes can be compared
            var key = new GameObject("Temporary key") { hideFlags = HideFlags.HideAndDontSave }; key.transform.SetParent(go.transform, false); key.transform.localPosition = new Vector3(-1.4f, 1.3f, .2f); var light = key.AddComponent<Light>(); light.type = LightType.Point; light.range = 14; light.color = new Color(1, .95f, .88f);
            var roots = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray(); int saved = 0;
            // the Editor may not tick in the background: re-register the characters so animated meshes are skinned for these renders
            foreach (var skin in roots.Select(t => t.GetComponent<SkinnedMeshRenderer>()).Where(k => k != null && k.enabled && k.gameObject.activeInHierarchy)) { skin.forceMatrixRecalculationPerRender = true; skin.enabled = false; skin.enabled = true; }
            foreach (var s in Subjects)
            {
                var host = roots.First(t => t.name.EndsWith(s.host)); Vector3 mid = host.position + Vector3.up * s.mid;
                // Relay hovers: aim at its real body
                var body = host.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == "Relay_Body"); if (body != null) mid = body.bounds.center;
                foreach (var (tag, yaw) in new[] { ("front", 28f), ("back", 205f) })
                {
                    Vector3 facing = Quaternion.Euler(0, yaw, 0) * host.forward; Vector3 eye = mid + facing * s.distance + Vector3.up * s.distance * .10f;
                    go.transform.position = eye; go.transform.LookAt(mid); cam.fieldOfView = 42; light.intensity = 2.2f * s.distance * s.distance / 6;
                    mood.Apply(host.position, 1); cam.Render(); cam.Render();
                    RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); File.WriteAllBytes(Path.Combine(dir, s.name + "_" + tag + ".png"), tex.EncodeToPNG()); saved++;
                }
            }
            return saved + " views saved, scene dirty: " + scene.isDirty;
        }
        finally
        {
            RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
            for (int i = 0; i < weights.Length; i++) { var z = mood.zones[i]; z.weight = own[i]; mood.zones[i] = z; }
            for (int i = 0; i < weights.Length; i++) if (mood.zones[i].volume != null) mood.zones[i].volume.weight = weights[i];
            RenderSettings.fog = fog; RenderSettings.fogColor = fogColour; RenderSettings.fogDensity = density; ShaderUtil.allowAsyncCompilation = async;
        }
    }
}
