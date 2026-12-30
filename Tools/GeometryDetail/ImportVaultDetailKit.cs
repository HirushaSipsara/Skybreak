using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

// Copies the Blender kit into Assets, creates its URP materials and builds one LOD prefab per model.
// Safe to run again after rebuilding the kit: existing assets keep their GUIDs.
public static class ImportVaultDetailKit
{
    const string Src = "ArtSource/Student1/VaultDetailKit/";
    public const string Models = "Assets/Models/Environment/Dungeon/VaultDetail", Tex = "Assets/Textures/Environment/Decoration/Custom/VaultDetail",
        Mats = "Assets/Materials/Environment/Decoration/Custom/VaultDetail", Prefabs = "Assets/Prefabs/Environment/Decoration/Custom/VaultDetail";

    static Material Mat(string name, string map, Color tint, float smooth, float metal, Color? glow = null, float bump = 1, float tile = 1, string glowMap = null)
    {
        string path = $"{Mats}/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); bool make = m == null;
        if (make) m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", tint); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); m.enableInstancing = true;
        if (map != null)
        {
            bool colour = metal == 0;                                       // metals only borrow the surface wear
            m.SetTexture("_BaseMap", colour ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/{map}_BaseColor.png") : null);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/{map}_Normal.png")); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_SmoothnessTextureChannel", colour ? 1 : 0); if (colour) m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"); else m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            m.SetTextureScale("_BaseMap", Vector2.one * tile);
        }
        if (glow.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; if (glowMap != null) m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/{glowMap}.png")); }
        if (make) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        return m;
    }

    public static string Main()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first.");
        foreach (var d in new[] { Models, Tex, Mats, Prefabs }) Directory.CreateDirectory(d);
        foreach (var f in Directory.GetFiles(Src + "Textures", "*.png")) File.Copy(f, $"{Tex}/{Path.GetFileName(f)}", true);
        foreach (var f in Directory.GetFiles(Src + "Exports", "*.fbx")) File.Copy(f, $"{Models}/{Path.GetFileName(f)}", true);
        AssetDatabase.Refresh();
        foreach (var f in Directory.GetFiles(Tex, "*.png"))
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(f.Replace('\\', '/')); bool n = f.EndsWith("_Normal.png");
            t.textureType = n ? TextureImporterType.NormalMap : TextureImporterType.Default; t.alphaSource = n ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false;
            t.wrapMode = TextureWrapMode.Repeat; t.anisoLevel = 4; t.maxTextureSize = 2048; t.textureCompression = TextureImporterCompression.Compressed; t.SaveAndReimport();
        }
        var white = Color.white;
        var mats = new Dictionary<string, Material>
        {
            ["VaultRock"] = Mat("VaultRock", "VaultRock", new Color(.66f, .74f, .82f), 1, 0, null, 1.3f),
            ["VaultMasonry"] = Mat("VaultMasonry", "VaultMasonry", new Color(.70f, .75f, .80f), 1, 0),
            ["VaultMasonryDark"] = Mat("VaultMasonryDark", "VaultMasonry", new Color(.42f, .46f, .52f), 1, 0),
            ["VaultWood"] = Mat("VaultWood", "VaultWood", new Color(1f, .97f, .92f), 1, 0),
            ["VaultIron"] = Mat("VaultIron", "VaultMasonry", new Color(.17f, .18f, .20f), .45f, .65f, null, .5f),
            ["VaultBronze"] = Mat("VaultBronze", "VaultMasonry", new Color(.52f, .31f, .17f), .5f, .7f, null, .4f),
            ["VaultCrystal"] = Mat("VaultCrystal", null, new Color(.10f, .55f, .62f), .9f, 0, new Color(.16f, 1.75f, 2.2f), 1, 1, "VaultCrystal_Glow"),
            ["VaultCloth"] = Mat("VaultCloth", "VaultCloth", new Color(.07f, .36f, .40f), 1, 0),
            ["VaultClothTrim"] = Mat("VaultClothTrim", "VaultCloth", new Color(.80f, .56f, .24f), 1, 0),
        };
        Mat("VaultCrystalViolet", null, new Color(.38f, .14f, .62f), .9f, 0, new Color(1.15f, .28f, 2.5f), 1, 1, "VaultCrystal_Glow");
        Mat("VaultClothViolet", "VaultCloth", new Color(.28f, .11f, .38f), 1, 0);
        Mat("VaultCeilingRock", "VaultRock", new Color(.52f, .60f, .70f), 1, 0, new Color(.055f, .075f, .100f), 1.4f, 1, "VaultRock_BaseColor");
        AssetDatabase.SaveAssets();

        var log = new System.Text.StringBuilder();
        foreach (var f in Directory.GetFiles(Models, "*.fbx"))
        {
            string path = f.Replace('\\', '/'), name = Path.GetFileNameWithoutExtension(f); var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            mi.importAnimation = mi.importCameras = mi.importLights = mi.importBlendShapes = false; mi.animationType = ModelImporterAnimationType.None; mi.isReadable = false;
            mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.generateSecondaryUV = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; foreach (var kv in mats) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            mi.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path); var root = new GameObject(name);
            try
            {
                foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true).OrderBy(m => m.sharedMesh.name))
                {
                    var o = new GameObject(mf.sharedMesh.name); o.transform.SetParent(root.transform, false); o.transform.localRotation = mf.transform.localRotation; o.transform.localScale = mf.transform.lossyScale; o.transform.localPosition = mf.transform.position;
                    o.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials;
                    r.lightProbeUsage = LightProbeUsage.BlendProbes; r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
                    bool hung = name.StartsWith("Cavern") || name.StartsWith("Stalactite") || name == "AetherRing" || name == "GiantChain"; r.shadowCastingMode = hung ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    if (name == "CavernCeiling" || name.StartsWith("Stalactite")) { r.lightProbeUsage = LightProbeUsage.Off; r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/VaultCeilingRock.mat"); }
                }
                var rs = root.GetComponentsInChildren<MeshRenderer>();
                if (name != "CavernCeiling")
                {
                    float[] at = rs.Length == 3 ? new[] { .62f, .26f, .004f } : name.StartsWith("Rubble") || name.StartsWith("Crystals") ? new[] { .10f, .012f } : new[] { .22f, .012f };
                    var g = root.AddComponent<LODGroup>(); g.SetLODs(rs.Select((r, i) => new LOD(at[i], new Renderer[] { r })).ToArray()); g.RecalculateBounds();
                }
                PrefabUtility.SaveAsPrefabAsset(root, $"{Prefabs}/{name}.prefab");
                var b = rs[0].bounds; if (name == "CavernCeiling") foreach (var r in rs) b.Encapsulate(r.bounds);
                log.AppendLine($"{name}: {rs.Length} renderers, bounds {b.min:F2} {b.max:F2}, transform scale {rs[0].transform.localScale:F2} rot {rs[0].transform.localEulerAngles:F0}, null mats {rs.Sum(r => r.sharedMaterials.Count(m => m == null))}");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        AssetDatabase.SaveAssets(); return log.ToString();
    }
}
