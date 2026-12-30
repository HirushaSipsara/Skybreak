using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;

// Bloom and colour grading for the four areas of SkybreakMain. Main can be run again after changing a number.  Previous values: git.
public static class SetLook
{
    const string A = "Assets/Lighting/Atmosphere/";
    static VolumeProfile P(string path) => AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) ?? throw new Exception("Missing " + path);
    static T Get<T>(VolumeProfile p) where T : VolumeComponent { if (!p.TryGet<T>(out var c)) { c = p.Add<T>(false); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); } c.active = true; EditorUtility.SetDirty(c); EditorUtility.SetDirty(p); return c; }
    static Vector4 V(float r, float g, float b, float w = 0) => new Vector4(r, g, b, w);

    static void Zone(string file, float exposure, float contrast, float saturation, Color filter, float temperature, float tint, Vector4 shadows, Vector4 mids, Vector4 highs, float bloom, Color bloomTint, float vignette)
    {
        var p = P(A + file); var c = Get<ColorAdjustments>(p); c.postExposure.Override(exposure); c.contrast.Override(contrast); c.saturation.Override(saturation); c.colorFilter.Override(filter); var w = Get<WhiteBalance>(p); w.temperature.Override(temperature); w.tint.Override(tint);
        var s = Get<ShadowsMidtonesHighlights>(p); s.shadows.Override(shadows); s.midtones.Override(mids); s.highlights.Override(highs); s.shadowsStart.Override(0); s.shadowsEnd.Override(.28f); s.highlightsStart.Override(.5f); s.highlightsEnd.Override(1);
        var b = Get<Bloom>(p); b.intensity.Override(bloom); b.tint.Override(bloomTint); Get<Vignette>(p).intensity.Override(vignette);
    }
    public static string Main()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first.");
        // HDR grading: colours are graded before they are squeezed into the screen's range, so glows keep their hue
        var rp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; rp.colorGradingMode = ColorGradingMode.HighDynamicRange; EditorUtility.SetDirty(rp); AssetDatabase.SaveAssetIfDirty(rp);
        var b = Get<Bloom>(P(A + "Atmosphere_Base.asset")); b.threshold.Override(.85f); b.intensity.Override(1.2f); b.scatter.Override(.70f); b.clamp.Override(12); b.highQualityFiltering.Override(true);
        var f = Get<ColorAdjustments>(P("Assets/Lighting/StoneKit/FloorWorkshopVolume.asset")); f.postExposure.Override(.35f); f.contrast.Override(8); f.saturation.Override(2);
        // warm torchlit stone, teal shadows
        Zone("Zone_Entranceandloadingcourt.asset", .55f, 13, 12, C(1, .975f, .93f), 9, 0, V(.90f, 1.00f, 1.10f), V(1.01f, 1.00f, .98f), V(1.07f, 1.00f, .92f), 1.5f, C(1, .95f, .88f), .24f);
        // cold blue passage, lanterns stay warm
        Zone("Zone_Windingpassage.asset", .70f, 12, 2, C(.96f, .99f, 1), -6, 2, V(.90f, .98f, 1.10f), V(1.00f, 1.00f, 1.01f), V(1.07f, 1.00f, .94f), 1.6f, C(.88f, .96f, 1), .28f);
        // clean steel and cyan
        Zone("Zone_Securitywing.asset", .75f, 13, 3, C(.98f, .99f, 1), -4, 0, V(.90f, 1.00f, 1.09f), V(1.00f, 1.00f, 1.01f), V(1.05f, 1.00f, .96f), 1.5f, C(.90f, .97f, 1), .28f);
        // violet rift light
        Zone("Zone_Finalchamberapproach.asset", .60f, 14, 6, C(.98f, .94f, 1), -3, 9, V(.98f, .91f, 1.13f), V(1.01f, .99f, 1.02f), V(1.06f, 1.00f, .98f), 1.6f, C(.94f, .84f, 1), .33f);
        // the floor stones' chamfered edges were glossy enough to throw hard white sparkles, which bloom made worse
        int floors = 0; foreach (var g in AssetDatabase.FindAssets("Skybreak_StoneAtlas t:Material", new[] { "Assets/Materials/Environment/StoneKit" })) { var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); if (!m.name.Contains("Floor")) continue; m.SetFloat("_Smoothness", .8f); EditorUtility.SetDirty(m); floors++; }
        AssetDatabase.SaveAssets(); return "look applied, floor materials " + floors;
    }
    static Color C(float r, float g, float b) => new Color(r, g, b);
}
