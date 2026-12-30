// Batch checks and preview recorder for the bloom scene (muted). Copy into Assets/Editor together with Tools/CheckMissionFlow.cs, then:
//   Unity.exe -batchmode -projectPath <project> -executeMethod BloomBatch.Run -bloomOut <folder> -bloomMode checks|film|movie|fallback|flow
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Skybreak.Player;
using Skybreak.LocalCombatLab;
using Skybreak.AI.RiftWarden;

[InitializeOnLoad]
public static class BloomBatch
{
    static string Out => SessionState.GetString("bloom.out", "");
    static BloomBatch() { EditorApplication.playModeStateChanged -= OnState; EditorApplication.playModeStateChanged += OnState; }
    static void Log(string s) { File.AppendAllText(Out + "/log.txt", s + "\n"); }

    public static void Assets_()
    {
        Directory.CreateDirectory("Assets/Resources/Bloom");
        void Make(string name, string shader) { var path = "Assets/Resources/Bloom/" + name + ".mat"; var s = Shader.Find(shader); if (s == null) throw new Exception("no shader " + shader); var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); } }
        Make("BloomCrystal", "Skybreak/Crystal Bloom"); Make("BloomDepth", "Skybreak/Crystal Depth"); Make("BloomLight", "Skybreak/Rift Light"); Make("BloomTunnel", "Skybreak/Rift Tunnel");
        var p = (PluginImporter)AssetImporter.GetAtPath("Assets/Plugins/SkybreakJolt/x86_64/SkybreakJolt.dll");
        p.SetCompatibleWithAnyPlatform(false); p.SetCompatibleWithEditor(true); p.SetEditorData("OS", "Windows"); p.SetEditorData("CPU", "x86_64"); p.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, true); p.SetPlatformData(BuildTarget.StandaloneWindows64, "CPU", "x86_64"); p.SaveAndReimport();
        foreach (var path in Directory.GetFiles("Assets/Resources/Sound", "bloom_*.wav"))
        { var i = (AudioImporter)AssetImporter.GetAtPath(path.Replace('\\', '/')); var s = i.defaultSampleSettings; s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.ADPCM; s.preloadAudioData = true; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; i.defaultSampleSettings = s; i.forceToMono = false; i.SaveAndReimport(); }
        AssetDatabase.SaveAssets();
    }
    public static void Run()
    {
        var a = Environment.GetCommandLineArgs(); string o = a[Array.IndexOf(a, "-bloomOut") + 1]; SessionState.SetString("bloom.out", o); SessionState.SetString("bloom.mode", a[Array.IndexOf(a, "-bloomMode") + 1]); Directory.CreateDirectory(o); File.WriteAllText(o + "/log.txt", "");
        Assets_(); foreach (var s in new[] { "Skybreak/Crystal Bloom", "Skybreak/Rift Light", "Skybreak/Rift Tunnel" }) foreach (var m in ShaderUtil.GetShaderMessages(Shader.Find(s))) Log("SHADER " + s + ": " + m.severity + " " + m.message + " line " + m.line);
        EditorSceneManager.OpenScene("Assets/Scenes/GameLevel/SkybreakMain.unity"); AudioListener.volume = 0; SessionState.SetBool("bloom.on", true); EditorApplication.EnterPlaymode();
    }
    static int step; static float at; static readonly Dictionary<string, int> errors = new Dictionary<string, int>(); static float next; static int shot; static List<float> marks; static double began; static List<float> joltMs = new List<float>();
    static void OnState(PlayModeStateChange s)
    {
        if (!SessionState.GetBool("bloom.on", false) || s != PlayModeStateChange.EnteredPlayMode) return;
        AudioListener.volume = 0; step = 0; began = EditorApplication.timeSinceStartup; Application.logMessageReceived += (m, t, k) => { if (k == LogType.Error || k == LogType.Exception || k == LogType.Assert || k == LogType.Warning && m.Contains("loom")) { errors.TryGetValue(m, out int n); errors[m] = n + 1; if (n == 0) Log(k + ": " + m + "\n" + t.Substring(0, Math.Min(500, t.Length))); } };
        EditorApplication.update += Tick;
    }
    static void Quit(int code) { Log("DONE " + code + " errors " + errors.Count); EditorApplication.update -= Tick; Time.captureDeltaTime = 0; EditorApplication.Exit(code); }
    static void Tick()
    {
        try { Step(); } catch (Exception e) { Log("FAIL " + e); Quit(1); }
        if (EditorApplication.timeSinceStartup - began > 560) { Log("TIMEOUT step " + step); Quit(2); }
    }
    static string Mode => SessionState.GetString("bloom.mode", "film");
    static int lastFrame = -1;
    static void Step()
    {
        AudioListener.volume = 0; Application.runInBackground = true; if (Time.frameCount == lastFrame) return; lastFrame = Time.frameCount;
        var f = MissionFlowController.Instance; if (f == null || f.State == MissionState.Initializing || f.State == MissionState.Loading) return;
        var d = UnityEngine.Object.FindAnyObjectByType<LocalCombatDriver>(FindObjectsInactive.Include); var boss = d.boss; var scene = f.Bloom; if (Mode != "death") d.vitals.health = 100;
        if (Mode == "fallback") typeof(Skybreak.Shards.ShardWorld).GetField("available", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, (bool?)false);
        if (Mode == "flow") { if (step == 0) { Log(CheckMissionFlow.Main()); step = 1; } var r = File.ReadAllText("Docs/GameFlow/Verification/Results.txt"); if (r.Contains("FAIL") || r.Contains("return to main menu")) { Log(r); Quit(r.Contains("FAIL") ? 1 : 0); } return; }
        if (Mode == "checks") { Checks(f, d, boss, scene); return; }
        if (Mode == "movie") { Movie(f, d, boss, scene); return; }
        if (step == 0) { Time.captureDeltaTime = 1f / 30; f.StartMission(); step = 1; return; }
        if (step == 1) { if (f.State == MissionState.Introduction) { f.SkipIntroduction(); return; } if (f.State != MissionState.Playing) return; d.relay.enabled = false; d.GoToArena(); at = Time.unscaledTime; step = 2; return; }
        if (step == 2)
        {
            if (Time.unscaledTime - at < 6.5f) return; boss.decisionsEnabled = false; Capture("00_asleep_play");
            var c = Camera.main; var p0 = c.transform.position; var r0 = c.transform.rotation; float fv = c.fieldOfView;
            c.transform.position = boss.arenaCentre + new Vector3(-1.5f, 1.7f, -11.5f); c.transform.LookAt(boss.arenaCentre + Vector3.up * 7f); c.fieldOfView = 62; Capture("00_asleep");
            c.transform.position = boss.arenaCentre + new Vector3(0, 5f, -7f); c.transform.LookAt(boss.arenaCentre + Vector3.up * 8.6f); Capture("00_asleep_near"); c.fieldOfView = fv; foreach (var z in new[] { -19f, -15f, -11f }) { c.transform.position = boss.arenaCentre + new Vector3(0, 1.7f, z); c.transform.rotation = Quaternion.identity; Capture("00_walk" + -z); } c.transform.SetPositionAndRotation(p0, r0); c.fieldOfView = fv;
            Log("asleep pieces " + scene.Bloom.PieceCount + " jolt " + Skybreak.Shards.ShardWorld.Available + " action " + boss.Action);
            if (boss.Action == RiftAction.Dormant) boss.Activate(); boss.DamagePart(RiftPart.LeftArm, 9999); boss.DamagePart(RiftPart.RightArm, 9999); at = Time.unscaledTime; step = 3;
            var a = Environment.GetCommandLineArgs(); int mi = Array.IndexOf(a, "-bloomMarks"); marks = (mi >= 0 ? a[mi + 1] : "0.3,0.9,1.5,2.1,2.5,2.8,3.05,3.5,4.0,4.5,5.0,5.2,5.6,6.2,6.8,7.2,7.6,8.0,8.4,8.7,8.8,8.86,8.95,9.1,9.4,9.8,10.3,10.7,10.95,11.1,11.23,11.35,11.6,12,12.6,13.2,13.6,14.0").Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToList(); return;
        }
        if (step == 3)
        {
            if (!scene.Playing) { if (Time.unscaledTime - at > 8) throw new Exception("scene did not start; action " + boss.Action); return; }
            Log("started, action " + boss.Action + " game time " + Time.time); at = Time.time; step = 4; shot = 0;
        }
        if (step == 4)
        {
            if (Time.frameCount % 60 == 0) Log($"  clock {scene.Clock:F2} scale {Time.timeScale} dt {Time.deltaTime:F5} udt {Time.unscaledDeltaTime:F4} time {Time.time:F3}"); if (scene.Shards != null) { joltMs.Add(scene.Shards.LastStepMilliseconds); }
            if (scene.Playing)
            {
                if (shot < marks.Count && scene.Clock >= marks[shot]) { while (shot < marks.Count && scene.Clock >= marks[shot]) shot++; Capture("t" + (scene.Clock * 100).ToString("0000")); }
                if (boss.Action != RiftAction.CoreOpen) throw new Exception("brain moved on during the scene: " + boss.Action);
                return;
            }
            Log($"ended: game seconds spent {Time.time - at:F2}, timescale {Time.timeScale}, action {boss.Action}, exposed {boss.CoreExposed}, shards {scene.Shards.Count}, jolt max ms {joltMs.Max():F2} mean {joltMs.Average():F3}, pos {scene.Shards.UsesJolt}"); boss.decisionsEnabled = true; at = Time.unscaledTime; step = 5; next = .3f; shot = 0; return;
        }
        if (step == 5)
        {
            float t = Time.unscaledTime - at; if (t > next) { Capture("u" + shot++); next += 1.1f; } d.vitals.enabled = true;
            if (t < 7) return; Log($"fight: action {boss.Action} exposed {boss.CoreExposed} hp {d.vitals.Health}, shards {scene.Shards.Count}, awake {scene.Shards.Awake_}");
            var c = Camera.main; Vector3 cp = boss.transform.position + boss.transform.forward * 4.6f + Vector3.up * 1.8f; c.transform.position = cp; c.transform.LookAt(boss.transform.position + Vector3.up * 1.9f); c.fieldOfView = 50; Capture("v_form_front"); c.transform.position = boss.transform.position - boss.transform.forward * 4.6f + Vector3.up * 2.6f + boss.transform.right * 2; c.transform.LookAt(boss.transform.position + Vector3.up * 1.9f); Capture("v_form_back");
            boss.DamagePart(RiftPart.Core, 99999); at = Time.unscaledTime; next = 1.7f; shot = 0; step = 6; Log("core hit, action " + boss.Action); return;
        }
        if (step == 6) { float t = Time.unscaledTime - at; if (t > next && shot < 6) { Capture("w" + shot++); next += .5f; } if (t < 14) return; Log("after death: state " + f.State + " boss " + boss.Action + " shards " + (scene.Shards != null ? scene.Shards.Count : -1)); Quit(errors.Count > 0 ? 3 : 0); }
    }
    static StringBuilder_ list; sealed class StringBuilder_ { public System.Text.StringBuilder b = new System.Text.StringBuilder(); } static RenderTexture movieRt; static Texture2D movieTex; static int frames; static float startReal, sceneReal = -1; 
    static void Movie(MissionFlowController f, LocalCombatDriver d, RiftWardenBrain b, RiftBloomScene s)
    {
        float t = Time.unscaledTime - at; Application.targetFrameRate = 30; QualitySettings.vSyncCount = 0;
        if (step == 0) { f.StartMission(); step = 1; list = new StringBuilder_(); return; }
        if (step == 1) { if (f.State == MissionState.Introduction) { f.SkipIntroduction(); return; } if (f.State != MissionState.Playing) return; d.relay.enabled = false; d.GoToArena(); at = Time.unscaledTime; step = 2; return; }
        if (step == 2)
        {
            b.decisionsEnabled = false; if (t < 6.8f) return; var canvas = UnityEngine.Object.FindAnyObjectByType<MissionInterface>().GetComponentInChildren<Canvas>(); movieRt = new RenderTexture(1280, 720, 24, RenderTextureFormat.DefaultHDR); movieTex = new Texture2D(1280, 720, TextureFormat.RGB24, false); Camera.main.targetTexture = movieRt; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = Camera.main; canvas.planeDistance = 1; startReal = Time.unscaledTime; at = Time.unscaledTime; step = 3;
            return;
        }
        if (step == 3 && t > 1.2f) { d.GetComponent<LocalCombatDriver>(); BreakArms(b); step = 4; }
        if (step == 4 && s.Playing) { sceneReal = Time.unscaledTime - s.Clock - startReal; step = 5; }
        if (step == 5 && !s.Playing) { b.decisionsEnabled = true; at = Time.unscaledTime; step = 6; }
        else if (step == 6 && t > 5) { b.DamagePart(RiftPart.Core, 99999); at = Time.unscaledTime; step = 7; }
        Camera.main.Render(); RenderTexture.active = movieRt; movieTex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = null; File.WriteAllBytes(Out + "/m" + frames.ToString("0000") + ".jpg", movieTex.EncodeToJPG(93)); list.b.Append(frames).Append(' ').Append((Time.unscaledTime - startReal).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\n'); frames++;
        if (step == 7 && t > 4) { File.WriteAllText(Out + "/times.txt", sceneReal.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\n" + list.b); Log("frames " + frames + " scene at " + sceneReal); Quit(errors.Count > 0 ? 3 : 0); }
    }
    static float held, heldClock; static int hiddenAtStart; static float worst; static Vector3 shardAt;
    static void Need(bool ok, string what) { Log((ok ? "PASS " : "FAIL ") + what); if (!ok) failed++; }
    static int failed;
    static int Hidden(LocalCombatDriver d) => d.GetComponentsInChildren<Renderer>().Concat(d.relay.GetComponentsInChildren<Renderer>()).Count(r => r.forceRenderingOff);
    static void BreakArms(RiftWardenBrain b) { b.decisionsEnabled = false; if (b.Action == RiftAction.Dormant) b.Activate(); b.DamagePart(RiftPart.LeftArm, 9999); b.DamagePart(RiftPart.RightArm, 9999); at = Time.unscaledTime; }
    static double Cost(int n, int W = 1600, int H = 900) { var c = Camera.main; var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.DefaultHDR); var old = c.targetTexture; c.targetTexture = rt; var t = new Texture2D(1, 1, TextureFormat.RGBAHalf, false); var w = new System.Diagnostics.Stopwatch(); for (int i = 0; i < n + 3; i++) { if (i == 3) w.Start(); c.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); } w.Stop(); RenderTexture.active = null; c.targetTexture = old; RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.DestroyImmediate(t); return w.Elapsed.TotalMilliseconds / n; }
    static void Checks(MissionFlowController f, LocalCombatDriver d, RiftWardenBrain b, RiftBloomScene s)
    {
        float t = Time.unscaledTime - at; Application.targetFrameRate = 60;
        switch (step)
        {
            case 0: f.StartMission(); step = 1; break;
            case 1: if (f.State == MissionState.Introduction) { f.SkipIntroduction(); break; } if (f.State != MissionState.Playing) break; d.relay.enabled = false; d.GoToArena(); at = Time.unscaledTime; step = 2; break;
            case 2:
                b.decisionsEnabled = false; if (t < 6.5f) break;
                { var c = Camera.main.transform; var p = c.position; var r = c.rotation; c.position = b.arenaCentre + new Vector3(0, 1.7f, -11.5f); c.LookAt(b.arenaCentre + Vector3.up * 7); double with = Cost(40); s.Bloom.gameObject.SetActive(false); double without = Cost(40); s.Bloom.gameObject.SetActive(true); Log($"render 1600x900: sleeping flower in view {with:F2} ms, without {without:F2} ms"); c.SetPositionAndRotation(p, r); }
                hiddenAtStart = Hidden(d); BreakArms(b); held = Time.time; step = 3; break;
            case 3: if (!s.Playing) { if (t > 9) throw new Exception("no start"); break; } held = Time.time; worst = 0; step = 4; break;
            case 4: if (s.Clock < 4) break; heldClock = s.Clock; f.PauseMission(); at = Time.unscaledTime; step = 5; break;
            case 5: if (t < 1) break; Need(s.Clock == heldClock && Time.timeScale == 0, "pause stops the scene"); f.ResumeMission(); step = 6; break;
            case 6: if (s.Clock < 10) break; worst = Mathf.Max(worst, Time.unscaledDeltaTime); Log($"render at the shatter {Cost(30):F2} ms"); heldClock = s.Clock; f.PauseMission(); shardAt = s.Shards.transform.GetChild(5).position; at = Time.unscaledTime; step = 7; break;
            case 7: if (t < 1) break; Need(s.Shards.transform.GetChild(5).position == shardAt, "pause stops the falling shards"); f.ResumeMission(); joltMs.Clear(); step = 8; break;
            case 8:
                if (s.Playing) { joltMs.Add(s.Shards.LastStepMilliseconds); break; }
                Log($"jolt per frame, real time: mean {joltMs.Average():F3} ms max {joltMs.Max():F2} ms, frames {joltMs.Count}");
                Need(Time.time - held < .4f, $"the world stood still: {Time.time - held:F2} s of game time"); Need(Time.timeScale == 1 && b.Action == RiftAction.CoreOpen && !b.CoreExposed, "fight resumes inside CoreOpen before the core is exposed"); Need(Hidden(d) == hiddenAtStart, "Arc and Relay are visible again"); Need(d.IsFirstPerson, "first person is back"); at = Time.unscaledTime; step = 9; break;
            case 9: { float low = 9; for (int i = 0; i < s.Shards.transform.childCount; i++) low = Mathf.Min(low, s.Shards.transform.GetChild(i).position.y); if (t < 2.4f) break; int lost = 206 - s.Shards.Count; Need(lost == 0, "every shard is still in the room, lost " + lost); Need(b.CoreExposed && b.Action == RiftAction.Pursue, "core exposed afterwards, action " + b.Action); Need(low > -.4f, $"no shard fell through the floor, lowest {low:F2}"); Log("shard clock " + typeof(Skybreak.Shards.ShardWorld).GetField("clock", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(s.Shards) + " (pieces fade from 7) shards left " + s.Shards.Count + " awake " + s.Shards.Awake_); at = Time.unscaledTime; step = 10; } break;
            case 10: if (t < 12) break; Need(s.Shards.Count == 0, "all shards gone after a while"); d.GoToArena(); at = Time.unscaledTime; step = 11; break;
            case 11: if (t < .5f) break; Need(!s.Done && s.Form == null && s.Bloom != null && !s.Bloom.Shattered && b.leftArm.enabled, "encounter reset brings the flower back and removes the final form"); step = 12; break;
            case 12: b.decisionsEnabled = false; if (t < 6.5f) break; BreakArms(b); step = 13; break;
            case 13: if (s.Clock < 1 || !s.Playing) break; typeof(RiftBloomScene).GetMethod("Skip", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(s, null); at = Time.unscaledTime; step = 14; break;
            case 14: if (s.Playing) { if (t > 3) throw new Exception("skip stuck"); break; } Need(t < 1.3f && s.Form != null && s.Bloom.Shattered && Time.timeScale == 1, $"skip ends in {t:F2} s with the final form"); d.GoToArena(); at = Time.unscaledTime; step = 15; break;
            case 15: b.decisionsEnabled = false; if (t < 6.5f) break; BreakArms(b); step = 16; break;
            case 16: if (!s.Playing || s.Clock < 6) break; d.GoToArena(); at = Time.unscaledTime; step = 17; break;
            case 17: if (t < .3f) break; Need(!s.Playing && Hidden(d) == hiddenAtStart && s.Form == null && !s.Bloom.Shattered, "reset in the middle of the scene cleans up"); step = 18; break;
            case 18: b.decisionsEnabled = false; if (t < 6.8f) break; BreakArms(b); step = 19; break;
            case 19: if (!s.Playing || s.Clock < 7) break; f.RestartMission(); at = Time.unscaledTime; step = 20; break;
            case 20: if (t < 3 || f.State == MissionState.Loading) break; Need(UnityEngine.Object.FindObjectsByType<CrystalBloom>().Length == 1 && UnityEngine.Object.FindObjectsByType<Skybreak.Shards.ShardWorld>().Length == 0 && !f.BossIntroPlaying, "restart during the scene leaves one sleeping flower and nothing else"); Quit(failed > 0 || errors.Count > 0 ? 3 : 0); break;
        }
    }
    static void Capture(string name, int width = 1280, int height = 720)
    {
        var canvas = UnityEngine.Object.FindAnyObjectByType<MissionInterface>().GetComponentInChildren<Canvas>(); var camera = Camera.main; var m = canvas.renderMode; var oc = canvas.worldCamera; var op = canvas.planeDistance; var oldTarget = camera.targetTexture; var active = RenderTexture.active;
        var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.DefaultHDR);
        camera.targetTexture = rt; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = rt; var image = new Texture2D(width, height, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply(); File.WriteAllBytes(Out + "/" + name + ".png", image.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(image);
        camera.targetTexture = oldTarget; canvas.renderMode = m; canvas.worldCamera = oc; canvas.planeDistance = op; RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt);
    }
}
