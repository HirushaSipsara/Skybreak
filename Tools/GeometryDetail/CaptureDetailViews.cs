using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEditor;

// Fixed player-height views of the main map, for before/after comparison. Leaves the scene unmodified.
// unity command run_script --file Tools/GeometryDetail/CaptureDetailViews.cs --entry CaptureDetailViews.Main --args Before
public static class CaptureDetailViews
{
    static readonly (string name, Vector3 eye, Vector3 look, float fov)[] Shots =
    {
        ("1_Entrance", new Vector3(0, 2.1f, -7), new Vector3(0, 3.2f, 12), 65),
        ("2_LoadingCourt", new Vector3(0, 2.4f, 7), new Vector3(0, 4.2f, 22), 65),
        ("3_CourtCorner", new Vector3(3, 2.1f, 10), new Vector3(-14, 2.8f, 22), 65),
        ("4_WindingPassage", new Vector3(11, 2.1f, 34), new Vector3(11, 3.2f, 46), 65),
        ("5_SecurityHall", new Vector3(31, 2.1f, 46), new Vector3(56, 3.4f, 53), 65),
        ("6_BossApproach", new Vector3(42, 2.1f, 58), new Vector3(42, 3.8f, 88), 60),
        ("7_BossChamber", new Vector3(42, 2.4f, 73), new Vector3(42, 4.4f, 92), 65),
        ("8_CrateCloseup", new Vector3(3.6f, 1.7f, 15.4f), new Vector3(7.5f, 1.1f, 18.5f), 50),
        ("9_Overview", new Vector3(27, 24, -22), new Vector3(29, 0, 45), 60),
    };

    public static string Main(string folder)
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.name != "SkybreakMain") throw new Exception("Open SkybreakMain.");
        string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Docs/GV/LevelDesign/Reports/GeometryDetail", folder);
        Directory.CreateDirectory(dir);
        bool async = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = false;
        bool fog = RenderSettings.fog; var fogColour = RenderSettings.fogColor; float density = RenderSettings.fogDensity;
        var mood = UnityEngine.Object.FindAnyObjectByType<Skybreak.World.MapAtmosphere>();
        var weights = mood.zones.Select(z => z.volume != null ? z.volume.weight : 0).ToArray();
        var go = new GameObject("Temporary detail camera") { hideFlags = HideFlags.HideAndDontSave };
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32); var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            var cam = go.AddComponent<Camera>(); var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.volumeLayerMask = ~0;
            var main = Camera.main; cam.clearFlags = main.clearFlags; cam.backgroundColor = main.backgroundColor;
            cam.nearClipPlane = .1f; cam.farClipPlane = main.farClipPlane; cam.allowHDR = true; cam.targetTexture = rt;
            foreach (var s in Shots)
            {
                go.transform.position = s.eye; go.transform.LookAt(s.look); cam.fieldOfView = s.fov;
                mood.Apply(s.eye, 1); cam.Render(); cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, s.name + ".png"), tex.EncodeToPNG());
            }
            return Shots.Length + " views saved; far clip " + main.farClipPlane + ", clear " + main.clearFlags + " " + main.backgroundColor + ", scene dirty: " + scene.isDirty;
        }
        finally
        {
            RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
            for (int i = 0; i < weights.Length; i++) if (mood.zones[i].volume != null) mood.zones[i].volume.weight = weights[i];
            RenderSettings.fog = fog; RenderSettings.fogColor = fogColour; RenderSettings.fogDensity = density; ShaderUtil.allowAsyncCompilation = async;
        }
    }
}
