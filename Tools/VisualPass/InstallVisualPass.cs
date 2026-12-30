using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

// Detailed props + PBR materials for SkybreakMain.
//   Import     copy textures and models from ArtSource, build the materials and prop prefabs (safe to repeat)
//   Main       place the props and give every untextured surface its PBR copy      Remove   put everything back
// Original models, materials, colliders, lights and scripts are kept: objects that only draw are switched off, objects that also
// carry a collider or a light just lose their mesh, and each material is replaced by a copy with the same name.
public static class InstallVisualPass
{
    const string Src = "ArtSource/Student1/PropDetailKit/", Tex = "Assets/Textures/VisualPass", Mats = "Assets/Materials/VisualPass", Models = "Assets/Models/Environment/Dungeon/PropDetail",
        Prefabs = "Assets/Prefabs/Environment/Decoration/Custom/PropDetail", Root = "24 / Detailed props", Undo = "Tools/VisualPass/originals.json";
    static Color C(float r, float g, float b) => new Color(r, g, b);
    static Texture2D T(string n) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/{n}.png"); if (t == null) throw new Exception("Missing texture " + n); return t; }

    // ------------------------------------------------------------ materials
    static Material Surface(string folder, string name, string set, Color tint, float tile, float bump = 1, float smooth = 1, Color? glow = null, string glowMap = null, Material from = null, bool baked = true)
    {
        string path = $"{Mats}/{folder}/{name}.mat"; Directory.CreateDirectory($"{Mats}/{folder}"); var m = AssetDatabase.LoadAssetAtPath<Material>(path); bool make = m == null; if (make) m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        if (from != null) { string keep = m.name; m.shader = from.shader; m.CopyPropertiesFromMaterial(from); m.name = keep; }
        m.enableInstancing = true; m.SetColor("_BaseColor", tint); m.SetTextureScale("_BaseMap", Vector2.one * tile);
        if (set != null)
        {
            m.SetTexture("_BaseMap", T(set + "_Base")); m.SetTexture("_BumpMap", T(set + "_Normal")); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_WorkflowMode", 1); m.DisableKeyword("_SPECULAR_SETUP");
            m.SetTexture("_MetallicGlossMap", T(set + "_Mask")); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Metallic", 1); m.SetFloat("_Smoothness", smooth); m.SetFloat("_SmoothnessTextureChannel", 0); m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            m.SetTexture("_OcclusionMap", T(set + "_Mask")); m.SetFloat("_OcclusionStrength", .9f); m.EnableKeyword("_OCCLUSIONMAP");
        }
        if (glow.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow.Value); m.SetTexture("_EmissionMap", glowMap != null ? T(glowMap) : null); m.globalIlluminationFlags = baked ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.RealtimeEmissive; }
        if (make) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m); return m;
    }
    static Material Old(string path) { var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + path + ".mat"); if (m == null) throw new Exception("Missing material " + path); return m; }
    // The glow textures average about a tenth (crystal) to a third (energy) in linear light, so these are bright on purpose: the core of a
    // crystal ends up around 1-2 and blooms, its edges stay below 1 and keep their colour.
    static readonly Color Cyan = C(0, 1.25f, 2.7f), Violet = C(1.15f, .06f, 3.1f), Amber = C(3.6f, 1.0f, .04f), CrystalGlow = C(0, 2.3f, 5.0f);
    static readonly Dictionary<Material, Material> swap = new Dictionary<Material, Material>();

    static void Materials()
    {
        // props
        Surface("Props", "PropStone", "CarvedLimestone", C(.60f, .64f, .66f), 1, 1.1f); Surface("Props", "PropStoneDark", "CarvedLimestone", C(.17f, .20f, .22f), 1); Surface("Props", "PropBronze", "AgedBronze", C(.78f, .47f, .22f), 1, 1.1f, 1.05f); Surface("Props", "PropIron", "ForgedIron", C(.26f, .28f, .31f), 1, 1.2f, 1.05f);
        Surface("Props", "PropCrystal", "Crystal", C(.05f, .32f, .44f), 1, .25f, .82f, CrystalGlow, "Crystal_Glow"); Surface("Props", "PropShrineCrystal", "Crystal", C(.05f, .32f, .44f), 1, .25f, .82f, CrystalGlow, "Crystal_Glow"); Surface("Props", "PropGlow", null, C(.02f, .16f, .20f), 2, 1, .7f, Cyan * 1.1f, "Energy_Glow");
        Surface("Props", "PropLampGlass", "LampGlass", Color.white, 1, .8f, 1, Color.white * 4.2f, "LampGlass_Glow"); Surface("Props", "PropGlowViolet", null, C(.12f, .03f, .20f), 2, 1, .7f, Violet, "Energy_Glow"); Surface("Props", "PropStoneViolet", "CarvedLimestone", C(.46f, .46f, .56f), 1, 1.1f);
        // (with the None flag Unity strips the emission keyword when it saves the material)
        // characters: same names as the originals, because scripts find glowing parts by material name
        swap.Clear(); void Ch(string path, string set, float tile, float bump = 1, float smooth = 1, float lift = 1.16f, Color? glow = null, string glowMap = null)
        {
            var o = Old("Characters/" + path); var c = o.GetColor("_BaseColor") * lift; c.a = 1; swap[o] = Surface("Characters", o.name, set, glow.HasValue ? new Color(c.r * .25f, c.g * .25f, c.b * .25f, 1) : c, tile, bump, smooth, glow, glowMap, o, false);
        }
        const string A = "TeamIntegration/Arc_Arc - ", E = "TeamIntegration/EchoWarden_Warden ", K = "TeamIntegration/Carbine_Carbine ", D = "RiftDisruptor/RD_", R = "Relay/Relay_";
        Ch(A + "blue grey armor", "PaintedMetal", 3); Ch(A + "dark hair", "Hair", 4, 1, 1, 1); Ch(A + "graphite rubber", "Polymer", 5); Ch(A + "orange rescue vest", "Fabric", 4.5f); Ch(A + "reflective ivory", "PaintedMetal", 3, .8f); Ch(A + "teal fabric", "Fabric", 4.5f); Ch(A + "warm skin", "Skin", 5, 1, 1, 1.08f); Ch(A + "cyan illuminated lens", null, 3, 1, .85f, 1, Cyan * .9f, "Energy_Glow");
        Ch(K + "blue steel", "BrushedAlloy", 4); Ch(K + "graphite polymer", "Polymer", 6); foreach (var x in new[] { "rescue orange", "safety ivory", "teal casing" }) Ch(K + x, "PaintedMetal", 4.5f, .9f); Ch(K + "cyan energy", null, 4, 1, .85f, 1, Cyan * .9f, "Energy_Glow");
        Ch(E + "Blue Armour", "PaintedMetal", 2.2f); Ch(E + "Dark Joint", "ForgedIron", 3, 1, 1, 1.5f); Ch(E + "Edge Alloy", "BrushedAlloy", 2.6f); Ch(E + "Graphite", "ForgedIron", 2.4f, 1, 1, 1.4f); Ch(E + "Cyan Energy", null, 3, 1, .85f, 1, Cyan * .6f, "Energy_Glow"); Ch(E + "Amber Accent", null, 3, 1, .8f, 1, Amber * .55f, "Energy_Glow");
        Ch(D + "Bronze", "AgedBronze", 2.4f); Ch(D + "DarkMetal", "ForgedIron", 2.4f, 1, 1, 1.6f); Ch(D + "CreamPlate", "PaintedMetal", 2.2f); Ch(D + "TealPaint", "PaintedMetal", 2.2f); Ch(D + "Glow", null, 3, 1, .8f, 1, Amber * .6f, "Energy_Glow");
        Ch(R + "Cream", "PaintedMetal", 3.4f, .8f, 1.1f, 1.08f); Ch(R + "Teal", "PaintedMetal", 3.4f, .8f, 1.1f, 1.08f); Ch(R + "Orange", "PaintedMetal", 3.4f, .8f, 1.1f, 1.05f); Ch(R + "DarkMetal", "ForgedIron", 4, 1, 1, 1.3f); Ch(R + "CyanGlow", null, 3, 1, .85f, 1, Cyan * .8f, "Energy_Glow");
        foreach (var (path, key, tile, glow) in new[] { ("RiftWarden/RW_WardenV2", "RiftWarden", 28f, C(2.5f, 2.5f, 2.5f)), ("VaultHound/VaultHound", "VaultHound", 28f, C(2.2f, 1.1f, .25f)) })
        {
            var o = Old("Characters/" + path); var m = Surface("Characters", o.name, null, Color.white, 1, 1, 1, null, null, o); m.SetTexture("_MetallicGlossMap", T(key + "_Mask")); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Metallic", 1); m.SetFloat("_Smoothness", key == "RiftWarden" ? .74f : .95f); m.SetTexture("_OcclusionMap", T(key + "_Mask")); m.EnableKeyword("_OCCLUSIONMAP");
            if (key == "RiftWarden") { m.SetTexture("_BumpMap", T(key + "_Normal")); m.SetFloat("_BumpScale", .6f); m.EnableKeyword("_NORMALMAP"); }
            m.SetTexture("_DetailAlbedoMap", T("DetailWear_Base")); m.SetTexture("_DetailNormalMap", T("DetailWear_Normal")); m.SetTextureScale("_DetailAlbedoMap", Vector2.one * tile); m.SetFloat("_DetailAlbedoMapScale", 1); m.SetFloat("_DetailNormalMapScale", key == "RiftWarden" ? .45f : .8f); m.EnableKeyword("_DETAIL_MULX2");
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; EditorUtility.SetDirty(m); swap[o] = m;
        }
        // scenery that keeps its model
        void Env(string path, string set, Color tint, float tile, float bump = 1, Color? glow = null) { var o = Old(path); swap[o] = Surface("Environment", o.name, set, tint, tile, bump, 1, glow, glow.HasValue ? "Energy_Glow" : null, o); }
        const string W = "Environment/Decoration/Custom/";
        Env(W + "DungeonWallDetails/ConduitCopper", "AgedBronze", C(.86f, .45f, .22f), 2.2f, 1.1f); Env(W + "DungeonWallDetails/CarvedShadow", "CarvedLimestone", C(.12f, .16f, .18f), 1.2f); Env(W + "DungeonWallDetails/GuardianCrystal", null, C(.03f, .18f, .22f), 3, 1, Cyan * .75f);
        Env("Environment/Decoration/Quaternius_ModularDungeons/Bone", "Bone", C(.86f, .80f, .68f), 2.5f, 1.2f); Env(W + "Weathering/RecessedStone", "CarvedLimestone", C(.10f, .12f, .13f), 1.2f);
        // the vault kit's own metals and crystals, made for this project earlier, are finished in place
        void Vault(string n, string set, Color tint, float tile, float bump = 1) { var m = Old(W + "VaultDetail/" + n); m.SetColor("_BaseColor", tint); foreach (var (p, s) in new[] { ("_BaseMap", "_Base"), ("_BumpMap", "_Normal"), ("_MetallicGlossMap", "_Mask"), ("_OcclusionMap", "_Mask") }) m.SetTexture(p, T(set + s)); m.SetTextureScale("_BaseMap", Vector2.one * tile); m.SetFloat("_BumpScale", bump); m.SetFloat("_Metallic", 1); m.SetFloat("_Smoothness", 1); foreach (var k in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" }) m.EnableKeyword(k); EditorUtility.SetDirty(m); }
        Vault("VaultBronze", "AgedBronze", C(.78f, .45f, .22f), 1.7f); Vault("VaultIron", "ForgedIron", C(.26f, .28f, .31f), 1.7f);
        foreach (var (n, g, b) in new[] { ("VaultCrystal", C(.05f, 1.15f, 2.1f), C(.04f, .30f, .40f)), ("VaultCrystalViolet", C(1.15f, .22f, 2.4f), C(.22f, .07f, .42f)) }) { var m = Old(W + "VaultDetail/" + n); m.SetColor("_EmissionColor", g); m.SetColor("_BaseColor", b); m.SetFloat("_Smoothness", .94f); EditorUtility.SetDirty(m); }
        AssetDatabase.SaveAssets();
    }

    /// <summary>rebuild only the materials, for tuning</summary>
    public static string Retune() { if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first."); Materials(); return "materials rebuilt"; }

    public static string Import()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first."); foreach (var d in new[] { Tex, Mats, Models, Prefabs }) Directory.CreateDirectory(d); var log = new StringBuilder();
        foreach (var f in Directory.GetFiles(Src + "Textures", "*.png")) File.Copy(f, $"{Tex}/{Path.GetFileName(f)}", true); foreach (var f in Directory.GetFiles(Src + "Exports", "*.fbx")) File.Copy(f, $"{Models}/{Path.GetFileName(f)}", true); AssetDatabase.Refresh();
        foreach (var f in Directory.GetFiles(Tex, "*.png"))
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(f.Replace('\\', '/')); bool n = f.EndsWith("_Normal.png"), mask = f.EndsWith("_Mask.png") || f.Contains("DetailWear_Base"); var type = n ? TextureImporterType.NormalMap : TextureImporterType.Default; if (t.textureType == type && t.sRGBTexture == !(n || mask) && t.anisoLevel == 6) continue;
            t.textureType = type; t.sRGBTexture = !(n || mask); t.alphaIsTransparency = false; t.wrapMode = f.Contains("LampGlass") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.anisoLevel = 6; t.maxTextureSize = 2048; t.textureCompression = n || f.Contains("RiftWarden") ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed; t.SaveAndReimport();
        }
        Materials();
        var props = AssetDatabase.FindAssets("t:Material", new[] { Mats + "/Props" }).Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
        foreach (var f in Directory.GetFiles(Models, "*.fbx"))
        {
            string path = f.Replace('\\', '/'), name = Path.GetFileNameWithoutExtension(f); var mi = (ModelImporter)AssetImporter.GetAtPath(path); mi.importAnimation = mi.importCameras = mi.importLights = mi.importBlendShapes = false; mi.animationType = ModelImporterAnimationType.None; mi.isReadable = name == "ShrineCrystal"; mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.generateSecondaryUV = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; foreach (var m in props) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), m); mi.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path); var root = new GameObject(name);
            try
            {
                foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true).OrderBy(m => m.sharedMesh.name))
                {
                    var o = new GameObject(mf.sharedMesh.name); o.transform.SetParent(root.transform, false); o.transform.localRotation = mf.transform.localRotation; o.transform.localScale = mf.transform.lossyScale; o.transform.localPosition = name.StartsWith("Gate") ? Vector3.zero : mf.transform.position; o.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials; r.lightProbeUsage = LightProbeUsage.BlendProbes; r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                    if (r.sharedMaterials.Any(m => m == null || !AssetDatabase.GetAssetPath(m).StartsWith(Mats))) log.AppendLine("UNMAPPED material on " + o.name + ": " + string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null")));
                }
                var rs = root.GetComponentsInChildren<MeshRenderer>(); if (rs.Length > 1) { var g = root.AddComponent<LODGroup>(); g.SetLODs(rs.Select((r, i) => new LOD(i == 0 ? (name == "GuardianStatue" || name == "CrystalPedestal" ? .16f : .055f) : .006f, new Renderer[] { r })).ToArray()); g.RecalculateBounds(); }
                PrefabUtility.SaveAsPrefabAsset(root, $"{Prefabs}/{name}.prefab"); log.AppendLine($"{name}: bounds {rs[0].bounds.min:F2} {rs[0].bounds.max:F2}, {rs.Length} LOD");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        AssetDatabase.SaveAssets(); return log.ToString();
    }

    // ------------------------------------------------------------ scene
    [Serializable] class Kept { public string kind = null, id = null; public string[] refs = null; }
    static List<Kept> kept;
    static string Id(UnityEngine.Object o) => GlobalObjectId.GetGlobalObjectIdSlow(o).ToString();
    static UnityEngine.Object From(string s) => GlobalObjectId.TryParse(s, out var g) ? GlobalObjectId.GlobalObjectIdentifierToObjectSlow(g) : null;
    static void Mark(UnityEngine.Object o) { PrefabUtility.RecordPrefabInstancePropertyModifications(o); EditorUtility.SetDirty(o); }
    static Transform[] Everything() { if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first."); var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (s.name != "SkybreakMain") throw new Exception("Open SkybreakMain."); return s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray(); }
    static void Hide(Transform t)
    {
        bool plain = t.GetComponentsInChildren<Component>(true).All(c => c is Transform || c is MeshFilter || c is MeshRenderer);
        if (plain) { if (!t.gameObject.activeSelf) return; kept.Add(new Kept { kind = "active", id = Id(t.gameObject) }); t.gameObject.SetActive(false); Mark(t.gameObject); }
        else { var f = t.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) return; kept.Add(new Kept { kind = "mesh", id = Id(f), refs = new[] { Id(f.sharedMesh) } }); f.sharedMesh = null; Mark(f); }
    }
    static Transform root; static readonly Dictionary<string, int> count = new Dictionary<string, int>();
    static GameObject Put(string prefab, Transform parent, Vector3 p, Quaternion q, string dir = Prefabs)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/{prefab}.prefab"); if (src == null) throw new Exception("Missing prefab " + prefab); var g = (GameObject)PrefabUtility.InstantiatePrefab(src, parent); count.TryGetValue(prefab, out int n); count[prefab] = n + 1; g.name = $"{prefab} {n + 1:00}"; g.transform.SetPositionAndRotation(p, q);
        var s = parent.lossyScale; g.transform.localScale = new Vector3(1 / s.x, 1 / s.y, 1 / s.z); return g;
    }
    static Transform Child(Transform t, string name) => t.Cast<Transform>().FirstOrDefault(c => c.name == name);   // Transform.Find would read the slash as a path
    static Transform Group(string name) { var g = new GameObject(name).transform; g.SetParent(root, false); return g; }

    /// <summary>copy of a mesh with fresh box-projected UVs, 1 unit = 1 metre at the given scale</summary>
    static Mesh Reproject(Mesh m, float scale, string name)
    {
        string path = $"{Models}/{name}.asset"; var have = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (have != null) return have; var P = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var subs = new List<int[]>();
        using (var data = MeshUtility.AcquireReadOnlyMeshData(m))
        {
            var d = data[0]; var a = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(a); var v = a.ToArray(); d.GetNormals(a); var nn = a.ToArray(); a.Dispose();
            for (int s = 0; s < d.subMeshCount; s++) { var t = new Unity.Collections.NativeArray<int>(d.GetSubMesh(s).indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(t, s); var ix = new int[t.Length]; for (int i = 0; i < t.Length; i += 3) { var f = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]); f = new Vector3(Mathf.Abs(f.x), Mathf.Abs(f.y), Mathf.Abs(f.z)); for (int k = 0; k < 3; k++) { var q = v[t[i + k]] * scale; ix[i + k] = P.Count; P.Add(v[t[i + k]]); N.Add(nn[t[i + k]]); U.Add(f.x >= f.y && f.x >= f.z ? new Vector2(q.z, q.y) : f.y >= f.z ? new Vector2(q.x, q.z) : new Vector2(q.x, q.y)); } } t.Dispose(); subs.Add(ix); }
        }
        var o = new Mesh { name = m.name, indexFormat = P.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; o.SetVertices(P); o.SetNormals(N); o.SetUVs(0, U); o.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) o.SetTriangles(subs[s], s); o.RecalculateTangents(); o.RecalculateBounds(); MeshUtility.Optimize(o); AssetDatabase.CreateAsset(o, path); return o;
    }

    public static string Main()
    {
        if (File.Exists(Undo)) Remove(); Materials(); var all = Everything(); kept = new List<Kept>(); count.Clear(); var log = new StringBuilder(); root = new GameObject(Root).transform;
        // ---- pedestals
        var g = Group("01 / Crystal pedestals"); foreach (var t in all.Where(t => t.name == "CrystalPedestal" && t.Find("Plinth") != null)) { foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) Hide(r.transform); Put("CrystalPedestal", g, t.position, t.rotation); }
        // ---- wall lanterns
        g = Group("02 / Wall lanterns"); foreach (var t in all.Where(t => t.name.StartsWith("Vault wall lantern") && Child(t, "Model / preserve imported axis conversion") != null)) { Hide(Child(t, "Model / preserve imported axis conversion")); Put("WallLantern", g, t.position, t.rotation); }
        // ---- wall crystal panels and statues: their objects also carry a light or a collider
        g = Group("03 / Wall crystal panels"); foreach (var t in all.Where(t => t.name.StartsWith("Diamond relief panel"))) { Hide(t); Put("CrystalPanel", g, t.position, t.rotation); }
        g = Group("04 / Guardian statues"); foreach (var t in all.Where(t => t.name.StartsWith("Guardian statue ") && t.GetComponent<MeshFilter>() != null)) { Hide(t); Put("GuardianStatue", g, t.position, t.rotation); }
        // ---- holding gates: the moving mesh rides on the moving part
        foreach (var t in all.Where(t => t.name.EndsWith("/ Dungeon gate")))
        {
            var move = t.Cast<Transform>().First(c => c.name.StartsWith("Gate / moving")); foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) Hide(r.transform);
            foreach (var (n, p) in new[] { ("GateMoving", move), ("GateFixed", t) }) { var o = Put(n, p, t.position + (n == "GateMoving" ? move.position - t.position : Vector3.zero), t.rotation); o.name = "Detailed " + n; }
        }
        // ---- final shrine; its crystal keeps its object because a script animates it
        g = Group("05 / Final shrine"); var shrine = all.First(t => t.name == "AuroraReactorShrine"); var shell = Child(shrine, "Model / preserve imported axis conversion");
        foreach (var r in shell.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.name != "Suspended_FacetedCrystal") { Hide(r.transform); continue; }
            var f = r.GetComponent<MeshFilter>(); var c = r.bounds.center; string path = Models + "/ShrineCrystal_Fitted.asset"; var fit = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (fit == null)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/ShrineCrystal.fbx").GetComponentInChildren<MeshFilter>(); var m = r.transform.worldToLocalMatrix * Matrix4x4.TRS(c, shrine.rotation, Vector3.one) * Matrix4x4.TRS(Vector3.zero, src.transform.rotation, src.transform.lossyScale); fit = UnityEngine.Object.Instantiate(src.sharedMesh); fit.name = "ShrineCrystal_Fitted";
                fit.vertices = fit.vertices.Select(m.MultiplyPoint3x4).ToArray(); var nm = m.inverse.transpose; fit.normals = fit.normals.Select(v => nm.MultiplyVector(v).normalized).ToArray(); if (m.determinant < 0) fit.triangles = fit.triangles.Reverse().ToArray(); fit.RecalculateTangents(); fit.RecalculateBounds(); AssetDatabase.CreateAsset(fit, path);
            }
            kept.Add(new Kept { kind = "mesh", id = Id(f), refs = new[] { Id(f.sharedMesh) } }); f.sharedMesh = fit; Mark(f); kept.Add(new Kept { kind = "materials", id = Id(r), refs = r.sharedMaterials.Select(Id).ToArray() }); r.sharedMaterials = new[] { Surface("Props", "PropShrineCrystal", "Crystal", C(.05f, .32f, .44f), 1, .25f, .82f, CrystalGlow, "Crystal_Glow") }; Mark(r);
        }
        // the crystal's glow is set by FinalTeleportVisual (dim until the Warden is beaten); its colour was chosen for a crystal without a glow texture
        foreach (var v in all.SelectMany(t => t.GetComponents<MonoBehaviour>()).Where(c => c != null && c.GetType().Name == "FinalTeleportVisual")) { var so = new SerializedObject(v); so.FindProperty("crystalEmission").colorValue = CrystalGlow; so.ApplyModifiedPropertiesWithoutUndo(); Mark(v); }
        Put("FinalShrine", g, shrine.position, shrine.rotation);
        // ---- encounter floor circles (their mesh colliders keep the original shape)
        g = Group("06 / Encounter floor circles"); foreach (var t in all) { var f = t.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null || f.sharedMesh.name != "AuroraHallPowerDais_Combined") continue; float w = t.GetComponent<MeshRenderer>().bounds.size.x; bool boss = w > 10; Hide(t); var o = Put(boss ? "FloorCircle_120" : w > 6 ? "FloorCircle_70" : "FloorCircle_55", g, t.position, t.rotation); if (boss) foreach (var r in o.GetComponentsInChildren<MeshRenderer>()) { r.sharedMaterials = r.sharedMaterials.Select(m => m.name == "PropGlow" || m.name == "PropStone" ? AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/Props/{m.name}Violet.mat") : m).ToArray(); Mark(r); } }
        // ---- the last two old crates
        g = Group("07 / Bound timber crates"); foreach (var t in all) { var f = t.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null || f.sharedMesh.name != "Crate.003" || !t.gameObject.activeInHierarchy) continue; var b = t.GetComponent<MeshRenderer>().bounds; Hide(t); var o = Put("VaultCrate", g, b.center, Quaternion.Euler(0, t.eulerAngles.y, 0), "Assets/Prefabs/Environment/Decoration/Custom/VaultDetail"); o.transform.localScale = Vector3.one * (b.size.y / 1.2f); }
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) { bool lamp = r.name.StartsWith("WallLantern") || r.name.StartsWith("CrystalPedestal") || r.name.StartsWith("CrystalPanel") || r.name.StartsWith("GuardianStatue"); GameObjectUtility.SetStaticEditorFlags(r.gameObject, lamp || !r.name.EndsWith("LOD0") ? (StaticEditorFlags)0 : StaticEditorFlags.ContributeGI); r.receiveGI = ReceiveGI.LightProbes; Mark(r); }
        // ---- PBR copies
        int swapped = 0; var used = new HashSet<Material>(); foreach (var t in Everything())
        {
            var r = t.GetComponent<Renderer>(); if (r == null || r is ParticleSystemRenderer) continue; var f = t.GetComponent<MeshFilter>(); if (f != null && f.sharedMesh != null && f.sharedMesh.name == "Skull" && !AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Models)) { var n = Reproject(f.sharedMesh, t.lossyScale.x, "Skull_Mapped"); kept.Add(new Kept { kind = "mesh", id = Id(f), refs = new[] { Id(f.sharedMesh) } }); f.sharedMesh = n; Mark(f); }
            var ms = r.sharedMaterials; if (!ms.Any(m => m != null && swap.ContainsKey(m))) continue; kept.Add(new Kept { kind = "materials", id = Id(r), refs = ms.Select(m => m == null ? "" : Id(m)).ToArray() }); foreach (var m in ms) if (m != null && swap.ContainsKey(m)) used.Add(m); r.sharedMaterials = ms.Select(m => m != null && swap.TryGetValue(m, out var n) ? n : m).ToArray(); Mark(r); swapped++;
        }
        var rifle = UnityEngine.Object.FindAnyObjectByType<Skybreak.Player.ArcRifleDetail>(FindObjectsInactive.Include); if (rifle != null) { for (int i = 0; i < rifle.parts.Length; i++) rifle.parts[i].extraMaterials = rifle.parts[i].extraMaterials.Select(m => m != null && swap.TryGetValue(m, out var n) ? n : m).ToArray(); rifle.bodyPaint = T2("PaintedMetal"); EditorUtility.SetDirty(rifle); }
        File.WriteAllText(Undo, Newtonsoft.Json.JsonConvert.SerializeObject(kept)); AssetDatabase.SaveAssets(); EditorSceneManager.MarkAllScenesDirty();
        foreach (var kv in count) log.AppendLine($"{kv.Value} x {kv.Key}"); log.AppendLine($"materials replaced on {swapped} renderers; unused swaps: {string.Join(", ", swap.Keys.Where(k => !used.Contains(k)).Select(k => k.name))}; undo records {kept.Count}"); return log.ToString();
    }
    static Skybreak.Player.ArcRifleDetail.Maps T2(string set) => new Skybreak.Player.ArcRifleDetail.Maps { colour = T(set + "_Base"), normal = T(set + "_Normal"), mask = T(set + "_Mask") };

    public static string Remove()
    {
        var all = Everything(); foreach (var t in all.Where(t => t != null && t.parent == null && t.name == Root).ToArray()) UnityEngine.Object.DestroyImmediate(t.gameObject); foreach (var t in Everything().Where(t => t.name.StartsWith("Detailed Gate")).ToArray()) UnityEngine.Object.DestroyImmediate(t.gameObject);
        if (!File.Exists(Undo)) return "nothing recorded"; int bad = 0; var list = Newtonsoft.Json.JsonConvert.DeserializeObject<List<Kept>>(File.ReadAllText(Undo)); list.Reverse();
        foreach (var k in list) { var o = From(k.id); if (o == null) { bad++; continue; } if (k.kind == "active") ((GameObject)o).SetActive(true); else if (k.kind == "mesh") ((MeshFilter)o).sharedMesh = (Mesh)From(k.refs[0]); else ((Renderer)o).sharedMaterials = k.refs.Select(x => x == "" ? null : (Material)From(x)).ToArray(); Mark(o); }
        Materials(); var back = swap.ToDictionary(kv => kv.Value, kv => kv.Key); var rifle = UnityEngine.Object.FindAnyObjectByType<Skybreak.Player.ArcRifleDetail>(FindObjectsInactive.Include); if (rifle != null) { for (int i = 0; i < rifle.parts.Length; i++) rifle.parts[i].extraMaterials = rifle.parts[i].extraMaterials.Select(m => m != null && back.TryGetValue(m, out var n) ? n : m).ToArray(); rifle.bodyPaint = default; EditorUtility.SetDirty(rifle); }
        foreach (var v in Everything().SelectMany(t => t.GetComponents<MonoBehaviour>()).Where(c => c != null && c.GetType().Name == "FinalTeleportVisual")) { var so = new SerializedObject(v); so.FindProperty("crystalEmission").colorValue = new Color(.12f, .75f, 1) * .6f; so.ApplyModifiedPropertiesWithoutUndo(); Mark(v); }
        File.Delete(Undo); EditorSceneManager.MarkAllScenesDirty(); return $"restored {list.Count - bad}, not found {bad}";
    }
}
