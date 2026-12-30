using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEditor;

// Fixed views of props, characters and rooms for before/after comparison. Leaves the scene unmodified.
// unity command run_script --file Tools/VisualPass/CaptureVisualViews.cs --entry CaptureVisualViews.Main --args '["Before",""]'   (second argument: only views containing this text)
public static class CaptureVisualViews
{
    static readonly (string name, Vector3 eye, Vector3 look, float fov)[] Shots =
    {
        ("P1_Pedestal", new Vector3(-1.5f, 2.1f, -2.0f), new Vector3(-3.4f, 1.5f, -4f), 48),
        ("P2_Statue", new Vector3(1.6f, 2.0f, -3.2f), new Vector3(0, 2.0f, -7.6f), 52),
        ("P3_Lantern", new Vector3(-5.2f, 3.1f, 24.6f), new Vector3(-6.5f, 3.4f, 26.6f), 34),
        ("P4_Panel", new Vector3(-15.6f, 3.6f, 11.6f), new Vector3(-17.9f, 4.2f, 12.5f), 36),
        ("P5_Gate", new Vector3(26.2f, 1.9f, 51.8f), new Vector3(22, 1.6f, 54), 52),
        ("P6_Shrine", new Vector3(38.6f, 2.3f, 84.5f), new Vector3(42, 2.9f, 92), 58),
        ("P7_FloorCircle", new Vector3(3, 3.4f, 9), new Vector3(0, 0, 15.5f), 60),
        ("P8_Vines", new Vector3(-2, 2.2f, 21), new Vector3(-10, 3.0f, 27), 55),
        ("R1_Entrance", new Vector3(0, 2.1f, 3), new Vector3(0, 2.2f, -8), 62),
        ("R2_Court", new Vector3(0, 2.4f, 7), new Vector3(0, 4.2f, 22), 65),
        ("R3_CourtCorner", new Vector3(3, 2.1f, 10), new Vector3(-14, 2.8f, 22), 65),
        ("R4_Passage", new Vector3(11, 2.1f, 34), new Vector3(11, 3.2f, 46), 65),
        ("R5_Security", new Vector3(31, 2.1f, 46), new Vector3(56, 3.4f, 53), 65),
        ("R6_BossApproach", new Vector3(42, 2.1f, 58), new Vector3(42, 3.8f, 88), 60),
        ("R7_BossChamber", new Vector3(42, 2.4f, 73), new Vector3(42, 4.4f, 92), 65),
        ("R8_Overview", new Vector3(27, 24, -22), new Vector3(29, 0, 45), 60),
    };

    public static string Main(string folder, string only)
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (scene.name != "SkybreakMain") throw new Exception("Open SkybreakMain.");
        string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Docs/GV/LevelDesign/Reports/VisualPass", folder); Directory.CreateDirectory(dir);
        bool async = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = false;
        bool fog = RenderSettings.fog; var fogColour = RenderSettings.fogColor; float density = RenderSettings.fogDensity;
        var mood = UnityEngine.Object.FindAnyObjectByType<Skybreak.World.MapAtmosphere>(); var weights = mood.zones.Select(z => z.volume != null ? z.volume.weight : 0).ToArray();
        var go = new GameObject("Temporary visual camera") { hideFlags = HideFlags.HideAndDontSave };
        // the target decides the range URP renders in: an 8-bit one would clamp every glow and hide the bloom
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGBHalf); var flat = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); int n = 0;
        try
        {
            var cam = go.AddComponent<Camera>(); var data = go.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.volumeLayerMask = ~0;
            var main = Camera.main; cam.clearFlags = main.clearFlags; cam.backgroundColor = main.backgroundColor; cam.nearClipPlane = .1f; cam.farClipPlane = main.farClipPlane; cam.allowHDR = true; cam.targetTexture = rt;
            foreach (var s in Shots.Where(s => string.IsNullOrEmpty(only) || only.Split(',').Any(s.name.Contains)))
            {
                go.transform.position = s.eye; go.transform.LookAt(s.look); cam.fieldOfView = s.fov; mood.Apply(s.eye, 1); cam.Render(); cam.Render(); n++;
                Graphics.Blit(rt, flat); RenderTexture.active = flat; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); File.WriteAllBytes(Path.Combine(dir, s.name + ".png"), tex.EncodeToPNG());
            }
            return n + " views saved, scene dirty: " + scene.isDirty;
        }
        finally
        {
            RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(flat); UnityEngine.Object.DestroyImmediate(tex);
            for (int i = 0; i < weights.Length; i++) if (mood.zones[i].volume != null) mood.zones[i].volume.weight = weights[i];
            RenderSettings.fog = fog; RenderSettings.fogColor = fogColour; RenderSettings.fogDensity = density; ShaderUtil.allowAsyncCompilation = async;
        }
    }
}
