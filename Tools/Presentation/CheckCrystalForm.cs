// Batch checks, fairness duels and preview recorder for the Rift Warden's crystal form (muted). Copy into Assets/Editor, then:
//   Unity.exe -batchmode -projectPath <project> -executeMethod CrystalBatch.Run -crystalOut <folder> -crystalMode stills|duel|checks|rifle|movie|lance|arms
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Skybreak.AI.RiftWarden;
using Skybreak.LocalCombatLab;
using Skybreak.Player;

[InitializeOnLoad]
public static class CrystalBatch
{
    static string Out => SessionState.GetString("crystal.out", ""); static string Mode => SessionState.GetString("crystal.mode", "stills");
    static CrystalBatch() { EditorApplication.playModeStateChanged -= OnState; EditorApplication.playModeStateChanged += OnState; }
    static void Log(string s) { File.AppendAllText(Out + "/log.txt", s + "\n"); }
    static string F(float v) => v.ToString("F2", CultureInfo.InvariantCulture);
    public static void Run()
    {
        var a = Environment.GetCommandLineArgs(); string o = a[Array.IndexOf(a, "-crystalOut") + 1]; SessionState.SetString("crystal.out", o); SessionState.SetString("crystal.mode", a[Array.IndexOf(a, "-crystalMode") + 1]); Directory.CreateDirectory(o); File.WriteAllText(o + "/log.txt", "");
        foreach (var name in new[] { "crystal_charge", "crystal_shot", "crystal_sweep", "crystal_break", "petal_rise", "petal_shot", "rift_crack", "spike_burst" }) foreach (var path in Directory.GetFiles("Assets/Resources/Sound", name + "*.wav"))
        { var i = (AudioImporter)AssetImporter.GetAtPath(path.Replace('\\', '/')); var s = i.defaultSampleSettings; if (s.compressionFormat == AudioCompressionFormat.ADPCM && s.loadType == AudioClipLoadType.DecompressOnLoad && s.preloadAudioData) continue; s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.ADPCM; s.preloadAudioData = true; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; i.defaultSampleSettings = s; i.SaveAndReimport(); }
        EditorSceneManager.OpenScene("Assets/Scenes/GameLevel/SkybreakMain.unity"); AudioListener.volume = 0; SessionState.SetBool("crystal.on", true); EditorApplication.EnterPlaymode();
    }
    static int step, last = -1, errors, failed; static float at; static double began; static IEnumerator<bool> script;
    static MissionFlowController f; static LocalCombatDriver d; static RiftWardenBrain b;
    static void OnState(PlayModeStateChange s)
    {
        if (!SessionState.GetBool("crystal.on", false) || s != PlayModeStateChange.EnteredPlayMode) return;
        AudioListener.volume = 0; began = EditorApplication.timeSinceStartup;
        Application.logMessageReceived += (m, t, k) => { if (k == LogType.Error || k == LogType.Exception || k == LogType.Assert) { errors++; if (errors < 12) Log(k + ": " + m + "\n" + t.Substring(0, Math.Min(700, t.Length))); } };
        EditorApplication.update += Tick;
    }
    static void Quit(int code) { Log("DONE " + code + " errors " + errors + " failed " + failed + " seconds " + (int)(EditorApplication.timeSinceStartup - began)); EditorApplication.update -= Tick; Time.captureDeltaTime = 0; EditorApplication.Exit(code); }
    static void Need(bool ok, string what) { Log((ok ? "PASS " : "FAIL ") + what); if (!ok) failed++; }
    static void Tick()
    {
        if (!recording) AudioListener.volume = 0; Application.runInBackground = true; if (Time.frameCount == last) return; last = Time.frameCount;
        try
        {
            if (script == null) script = (Mode == "duel" ? Duels() : Mode == "checks" ? Checks() : Mode == "movie" || Mode == "rifle" ? Movie() : Mode == "lance" ? Lance() : Mode == "arms" ? Arms() : Stills()).GetEnumerator();
            if (!script.MoveNext()) Quit(errors + failed > 0 ? 3 : 0);
        }
        catch (Exception e) { Log("FAIL " + e); Quit(1); }
        if (Time.frameCount % 15000 == 0) Log($"  .. {(int)(EditorApplication.timeSinceStartup - began)} s, frame {Time.frameCount}, mission {f?.State}, boss {b?.Action} exposed {b?.CoreExposed}, scale {Time.timeScale}, scene {f?.Bloom?.Playing}/{f?.Bloom?.Done} clock {f?.Bloom?.Clock:F1}, hp {d?.vitals.Health}, arms {b?.LeftHealth}");
        if (EditorApplication.timeSinceStartup - began > 900) { Log("TIMEOUT"); Quit(2); }
    }

    // ------------------------------------------------------------------ getting to the last phase
    static IEnumerable<bool> Arrive()
    {
        while (MissionFlowController.Instance == null || MissionFlowController.Instance.State == MissionState.Initializing || MissionFlowController.Instance.State == MissionState.Loading) yield return true;
        f = MissionFlowController.Instance; d = UnityEngine.Object.FindAnyObjectByType<LocalCombatDriver>(FindObjectsInactive.Include); b = d.boss; if (Mode != "movie" && Mode != "rifle") b.crystalArmour = 1; f.StartMission();
        while (f.State != MissionState.Playing) { if (f.State == MissionState.Introduction) f.SkipIntroduction(); yield return true; }
    }
    static IEnumerable<bool> LastPhase(bool relay)
    {
        d.relay.enabled = relay; d.vitals.health = 100; d.GoToArena(); at = Time.unscaledTime; b.decisionsEnabled = false; while (Time.unscaledTime - at < 6.6f) { d.vitals.health = 100; yield return true; }
        if (b.Action == RiftAction.Dormant) b.Activate(); b.DamagePart(RiftPart.LeftArm, 9999); b.DamagePart(RiftPart.RightArm, 9999);
        while (!f.Bloom.Playing) yield return true; while (f.Bloom.Clock < .8f) yield return true;
        typeof(RiftBloomScene).GetMethod("Skip", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(f.Bloom, null); while (f.Bloom.Playing) yield return true;
        while (!b.CoreExposed || b.Action != RiftAction.Pursue) { d.vitals.health = 100; yield return true; }
    }
    static void Do(RiftAction a) => typeof(RiftWardenBrain).GetMethod("Enter", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(b, new object[] { a });
    static void Put(Transform t, Vector3 p) { var c = t.GetComponent<CharacterController>(); if (c != null) c.enabled = false; t.position = p; if (c != null) c.enabled = true; Physics.SyncTransforms(); }

    // ------------------------------------------------------------------ pictures of every attack
    static IEnumerable<bool> Stills()
    {
        foreach (var x in Arrive()) yield return x; foreach (var x in LastPhase(false)) yield return x;
        Time.captureDeltaTime = 1f / 60; d.enabled = false; b.decisionsEnabled = false;
        var plan = new (RiftAction action, float range, float[] marks)[] {
            (RiftAction.CrystalVolley, 8, new[] { .3f, .7f, .88f, 1.0f, 1.2f, 1.5f, 1.9f }), (RiftAction.PetalStorm, 8, new[] { .3f, .6f, .95f, 1.15f, 1.5f, 2.0f, 2.5f }),
            (RiftAction.CrystalRift, 8, new[] { .25f, .5f, .8f, 1.0f, 1.2f, 1.45f, 2.1f }), (RiftAction.CrystalSweep, 2.9f, new[] { .3f, .5f, .62f, .7f, .78f, .9f, 1.2f }) };
        foreach (bool wounded in new[] { false, true })
        {
            if (wounded) b.DamagePart(RiftPart.Core, b.CoreHealth - b.coreMaximum * .4f);
            foreach (var p in plan)
            {
                if (wounded && p.action != RiftAction.CrystalRift) continue;
                b.motor.Agent.Warp(b.arenaCentre + new Vector3(0, 0, 3)); b.transform.rotation = Quaternion.Euler(0, 180, 0); Put(d.transform, b.arenaCentre + new Vector3(0, .1f, 3 - p.range)); d.transform.rotation = Quaternion.identity; d.vitals.health = 100;
                for (int i = 0; i < 40; i++) yield return true; Do(p.action); int k = 0; string n = p.action + (wounded ? "3" : "");
                while (k < p.marks.Length)
                {
                    d.vitals.health = 100; d.MoveCharacter(Vector2.zero, false, false, Time.deltaTime);
                    if (b.Action != p.action && b.Action != RiftAction.Recover && b.Action != RiftAction.Pursue) break;
                    if (Clock(p.action) >= p.marks[k]) { Shot(n + "_" + k + "_player", d.transform.position + new Vector3(0, 2.0f, 0), b.transform.position + Vector3.up * 2.1f, 70); Vector3 mid = Vector3.Lerp(b.transform.position, d.transform.position, .4f); Shot(n + "_" + k + "_side", mid + new Vector3(p.range * .75f + 2.4f, 2.4f, -.5f), mid + Vector3.up * 1.8f, 58); if (k == 2 || k == 3) Shot(n + "_" + k + "_near", b.transform.position + new Vector3(2.4f, 2.6f, -3.6f), b.transform.position + Vector3.up * 2.4f, 60); k++; }
                    yield return true;
                }
                for (int i = 0; i < 70; i++) { d.vitals.health = 100; yield return true; }
            }
        }
    }
    static float started; static RiftAction clocked;
    static float Clock(RiftAction a) { if (b.Action == a) { clocked = a; started = Time.time - b.ActionClock; } return Time.time - started; }
    static void Shot(string name, Vector3 from, Vector3 to, float fov)
    {
        var c = Camera.main.transform; var p = c.position; var r = c.rotation; float old = Camera.main.fieldOfView; c.position = from; c.LookAt(to); Camera.main.fieldOfView = fov; Hide(false); Capture(name); Hide(true); c.SetPositionAndRotation(p, r); Camera.main.fieldOfView = old;
    }
    static readonly List<Renderer> gun = new List<Renderer>();
    static void Hide(bool back) { if (!back) { gun.Clear(); foreach (var r in Camera.main.GetComponentsInChildren<Renderer>()) if (r.enabled) { gun.Add(r); r.enabled = false; } } else foreach (var r in gun) if (r != null) r.enabled = true; }
    static void Capture(string name, int width = 1280, int height = 720, bool jpg = true)
    {
        var camera = Camera.main; var oldTarget = camera.targetTexture; var active = RenderTexture.active; var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.DefaultHDR);
        camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt; var image = new Texture2D(width, height, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply(); File.WriteAllBytes(Out + "/" + name + ".jpg", image.EncodeToJPG(92)); UnityEngine.Object.DestroyImmediate(image);
        camera.targetTexture = oldTarget; RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt);
    }

    // ------------------------------------------------------------------ scripted players against the last phase
    enum Style { Stands, WalksOneWay, RunsOneWay, Dodges, DodgesWell, StaysClose, StandsOutside }
    static IEnumerable<bool> Duels()
    {
        foreach (var x in Arrive()) yield return x; Log("style | form | s | damage/min | player deaths | hits by attack (hits/trials) | attacks V/S/R/W/slam | attack every s | range mean | boss speed | mercy | repeats");
        var arg = Environment.GetCommandLineArgs(); int only = Array.IndexOf(arg, "-crystalOnly"); 
        foreach (bool old in new[] { false, true }) foreach (Style style in Enum.GetValues(typeof(Style)))
        {
            if (only >= 0 && old) continue; if (old && style != Style.Stands && style != Style.WalksOneWay && style != Style.Dodges) continue;
            foreach (var x in LastPhase(false)) yield return x; foreach (var x in Duel(style, old)) yield return x;
        }
    }
    static IEnumerable<bool> Duel(Style style, bool old)
    {
        b.crystalForm = !old; b.decisionsEnabled = true; d.enabled = false; Time.captureDeltaTime = 1f / 60; Do(RiftAction.Pursue); d.vitals.health = 100;
        var random = new System.Random(7 + (int)style); float R(float x, float y) => Mathf.Lerp(x, y, (float)random.NextDouble());
        float from = Time.time, taken = 0, health = 100, turnAt = 0, coreAt = 0, rangeSum = 0, travelled = 0, reactAt = -1, dodgeUntil = 0; int frames = 0, dir = 1, deaths = 0, attacks = 0, repeats = 0; float jumpAt = -1; Vector2 dodge = Vector2.zero; bool sprint = false;
        var counts = new Dictionary<RiftAction, int>(); RiftAction seen = b.Action, previousAttack = RiftAction.Dormant; Vector3 lastBoss = b.transform.position; int slamHits = 0, slams = 0;
        while (Time.time - from < 75 && !b.Defeated && b.Action != RiftAction.Dying)
        {
            float t = Time.time, dt = Time.deltaTime; Vector3 to = b.transform.position - d.transform.position; to.y = 0; d.transform.rotation = Quaternion.LookRotation(to); float range = to.magnitude; rangeSum += range; frames++; travelled += Vector3.Distance(b.transform.position, lastBoss) < 1 ? Vector3.Distance(b.transform.position, lastBoss) : 0; lastBoss = b.transform.position;
            if (b.Action != seen)
            {
                seen = b.Action; if (b.CrystalAttack || seen == RiftAction.CoreTeleport) { attacks++; counts[seen] = counts.TryGetValue(seen, out int c) ? c + 1 : 1; if (seen == previousAttack) repeats++; previousAttack = seen; }
                if (seen == RiftAction.CrystalRift || seen == RiftAction.CrystalSweep || seen == RiftAction.Slam) reactAt = t + R(.22f, .38f) + (seen == RiftAction.CrystalRift ? .35f : 0);
            }
            Vector2 move = Vector2.zero; bool jump = false; sprint = false;
            switch (style)
            {
                case Style.StaysClose: if (t >= turnAt) { dir = -dir; turnAt = t + R(.6f, 1.5f); } move = new Vector2(dir * .8f, range > 2.8f ? 1 : 0); if (reactAt >= 0 && t >= reactAt) { reactAt = -1; if (random.NextDouble() < .6) jump = true; } break;
                case Style.StandsOutside: { Vector3 want = b.arenaCentre + new Vector3(0, 0, -15.5f) - d.transform.position; want.y = 0; if (want.magnitude > .4f) { var l = d.transform.InverseTransformDirection(want.normalized); move = new Vector2(l.x, l.z); } break; }
                case Style.WalksOneWay: move = new Vector2(1, range > 9 ? .5f : range < 5 ? -.5f : 0); break;
                case Style.RunsOneWay: move = new Vector2(1, range > 9 ? .5f : range < 5 ? -.5f : 0); sprint = true; break;
                case Style.Dodges: case Style.DodgesWell:
                    if (t >= turnAt) { dir = random.NextDouble() < .75 ? -dir : dir; turnAt = t + (b.Action == RiftAction.CrystalVolley || b.Action == RiftAction.PetalStorm ? R(.35f, .8f) : R(.7f, 1.7f)); }
                    move = new Vector2(dir, range > 9 ? .6f : range < 5.5f ? -.8f : 0); sprint = style == Style.DodgesWell && b.CrystalAttack;
                    if (reactAt >= 0 && t >= reactAt) { reactAt = -1; dodge = b.Action == RiftAction.CrystalSweep || b.Action == RiftAction.Slam ? new Vector2(0, -1) : new Vector2(dir, 0); dodgeUntil = t + .8f; if (style == Style.DodgesWell && b.Action != RiftAction.CrystalRift) jumpAt = b.Action == RiftAction.CrystalSweep ? t + .12f : t + .8f; }
                    if (t < dodgeUntil) { move = dodge; sprint = true; }
                    if (jumpAt >= 0 && t >= jumpAt) { jump = true; jumpAt = -1; }
                    break;
            }
            d.MoveCharacter(move, jump, sprint, dt);
            // a player who hits with about half of the rifle's fire
            if (t >= coreAt) { coreAt = t + .25f; if (b.CoreHealth > 6) b.DamagePart(RiftPart.Core, 260f / 60 * .25f); }
            float hp = d.vitals.Health; if (hp < health) { taken += health - hp; if (b.Action == RiftAction.Slam) slamHits++; }
            if (hp <= 45) { deaths++; d.vitals.health = 100; hp = 100; } /* a real death would end the mission */ health = d.vitals.Health; yield return true;
        }
        float s = Time.time - from; Log("   ended: " + b.Decision + $" at {(d.transform.position - b.arenaCentre).magnitude:F1} m from the centre"); int N(RiftAction a) => counts.TryGetValue(a, out int c) ? c : 0; string H(RiftAttackKind k) { int trials = 0; foreach (RiftRangeBand band in Enum.GetValues(typeof(RiftRangeBand))) trials += (int)b.Learner.Belief(k, band).Observations; return trials.ToString(); }
        Log($"{style} | {(old ? "old" : "crystal")} | {F(s)} | {F(taken / s * 60)} | {deaths} | flying hits {b.Arts.Hits}/{b.Arts.Launched}, trials rift {H(RiftAttackKind.CrystalRift)} sweep {H(RiftAttackKind.CrystalSweep)} | {N(RiftAction.CrystalVolley)}/{N(RiftAction.PetalStorm)}/{N(RiftAction.CrystalRift)}/{N(RiftAction.CrystalSweep)}/{N(RiftAction.CoreTeleport)} | {F(s / Mathf.Max(1, attacks))} | {F(rangeSum / frames)} | {F(travelled / s)} | {b.Director.MercyWindows} | {repeats}");
        d.enabled = true; b.crystalForm = true; Time.captureDeltaTime = 0;
    }

    // ------------------------------------------------------------------ rules
    static void Stage(float range, float side = 0)
    {
        b.motor.Agent.Warp(b.arenaCentre + new Vector3(0, 0, 3)); b.transform.rotation = Quaternion.Euler(0, 180, 0); Put(d.transform, b.arenaCentre + new Vector3(side, .1f, 3 - range)); d.transform.rotation = Quaternion.identity; d.vitals.health = 100;
    }
    static IEnumerable<bool> Wait(float seconds, Func<Vector2> move = null, Func<bool> jump = null, Action each = null)
    { float t = Time.time; while (Time.time - t < seconds) { d.MoveCharacter(move != null ? move() : Vector2.zero, jump != null && jump(), false, Time.deltaTime); each?.Invoke(); yield return true; } }
    static bool Once(ref bool done, bool now) { if (done || !now) return false; done = true; return true; }
    static IEnumerable<bool> Checks()
    {
        foreach (var x in Arrive()) yield return x; foreach (var x in LastPhase(false)) yield return x; Time.captureDeltaTime = 1f / 60; d.enabled = false; b.decisionsEnabled = false;
        var agent = b.motor.Agent; float speed = 3.2f;
        // daggers
        Stage(8); foreach (var x in Wait(.6f)) yield return x; Do(RiftAction.CrystalVolley); Vector3 stood = b.transform.position; float first = -1; foreach (var x in Wait(3.6f, null, null, () => { if (first < 0 && d.vitals.health < 100) first = Time.time; })) yield return x;
        Need(Mathf.Abs(d.vitals.health - 70) < .5f, $"standing still: five daggers hit for 30, health {d.vitals.health}"); Need(Vector3.Distance(stood, b.transform.position) > 1, $"he walks while he shoots: {Vector3.Distance(stood, b.transform.position):F1} m"); Need(Vector3.Angle(b.transform.forward, Vector3.ProjectOnPlane(d.transform.position - b.transform.position, Vector3.up)) < 25, "and faces the player");
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.localScale = new Vector3(16, 5, .5f); Stage(8); wall.transform.position = d.transform.position + new Vector3(0, 2.5f, 2.2f); Physics.SyncTransforms(); foreach (var x in Wait(.6f)) yield return x; Do(RiftAction.CrystalVolley); foreach (var x in Wait(3.6f)) yield return x; Need(d.vitals.health == 100, $"cover stops daggers, health {d.vitals.health}");
        Stage(8); Do(RiftAction.PetalStorm); foreach (var x in Wait(4.4f)) yield return x; Need(d.vitals.health == 100, $"cover stops petals, health {d.vitals.health}"); wall.SetActive(false); UnityEngine.Object.Destroy(wall);
        // petals can be shot down
        Stage(8); foreach (var x in Wait(.6f)) yield return x; int listed = Skybreak.Combat.DamageSink.Active.Count; Do(RiftAction.PetalStorm); foreach (var x in Wait(.85f)) yield return x; Need(b.Arts.flying.Count == 8 && Skybreak.Combat.DamageSink.Active.Count == listed, "eight petals hover and are not counted as enemies");
        d.Magazine.ResetMagazine(); int shot = 0; var form = typeof(LocalCombatDriver);
        foreach (var c in b.Arts.flying.ToArray()) { if (shot >= 4) break; Vector3 eye = d.transform.position + Vector3.up * 2.08f; Physics.SyncTransforms(); for (int i = 0; i < 12; i++) { d.vitals.health = 100; if (d.Shoot(new Ray(eye, c.position - eye))) break; yield return true; } if (c.target != null && !c.target.Alive || c.over) shot++; }
        d.vitals.health = 100; Need(shot == 4, "four shots break four petals: " + shot + ", last hit " + d.LastHit); int before = b.Arts.Hits; foreach (var x in Wait(4f)) yield return x; Need(b.Arts.Hits - before <= 4 && b.Arts.flying.Count == 0, $"only the others are thrown: {b.Arts.Hits - before} hits");
        // the crack
        Stage(8); foreach (var x in Wait(.6f)) yield return x; Do(RiftAction.CrystalRift); foreach (var x in Wait(2.2f)) yield return x; Need(Mathf.Abs(d.vitals.health - 80) < .5f, $"the crack hits once for 20, health {d.vitals.health}");
        Stage(8); foreach (var x in Wait(.6f)) yield return x; Do(RiftAction.CrystalRift); float t0 = Time.time; foreach (var x in Wait(2.2f, () => Time.time - t0 > .65f && Time.time - t0 < 1.1f ? new Vector2(1, 0) : Vector2.zero)) yield return x; Need(d.vitals.health == 100, $"a walk to the side 0.3 s after the path is fixed avoids it, health {d.vitals.health}");
        Stage(8); foreach (var x in Wait(.6f)) yield return x; Do(RiftAction.CrystalRift); t0 = Time.time; bool jumped = false; foreach (var x in Wait(2.2f, null, () => Once(ref jumped, Time.time - t0 > 1.0f))) yield return x; Need(d.vitals.health == 100, $"a jump avoids it, health {d.vitals.health}");
        // the sweep
        Stage(2.8f); foreach (var x in Wait(.4f)) yield return x; Do(RiftAction.CrystalSweep); foreach (var x in Wait(1.5f)) yield return x; Need(Mathf.Abs(d.vitals.health - 78) < .5f, $"the sweep hits for 22, health {d.vitals.health}");
        Stage(2.8f); foreach (var x in Wait(.4f)) yield return x; Do(RiftAction.CrystalSweep); t0 = Time.time; jumped = false; foreach (var x in Wait(1.5f, null, () => Once(ref jumped, Time.time - t0 > .4f))) yield return x; Need(d.vitals.health == 100, $"a jump avoids the sweep, health {d.vitals.health}");
        Stage(2.8f); foreach (var x in Wait(.4f)) yield return x; Do(RiftAction.CrystalSweep); t0 = Time.time; foreach (var x in Wait(1.5f, () => Time.time - t0 > .3f ? new Vector2(0, -1) : Vector2.zero)) yield return x; Need(d.vitals.health == 100, $"stepping back avoids the sweep, health {d.vitals.health}");
        // pause
        Stage(8); Do(RiftAction.CrystalVolley); foreach (var x in Wait(1.0f)) yield return x; var flying = b.Arts.flying.FirstOrDefault(); f.PauseMission(); yield return true; Vector3 at0 = flying != null ? flying.position : Vector3.zero; for (int i = 0; i < 30; i++) yield return true; Need(flying != null && flying.position == at0, "pause holds the crystals in the air"); f.ResumeMission(); d.vitals.health = 100; foreach (var x in Wait(3)) yield return x;
        // three cracks below half health, and what it costs to draw them
        b.DamagePart(RiftPart.Core, b.CoreHealth - b.coreMaximum * .4f); Stage(8); foreach (var x in Wait(.6f)) yield return x; double calm = Cost(30); Do(RiftAction.CrystalRift); foreach (var x in Wait(.5f)) yield return x; Need(b.Arts.cracks.Count == 3, "three cracks below half health"); foreach (var x in Wait(1.0f)) yield return x; double busy = Cost(30); Log($"render 1600x900: before {calm:F2} ms, three rows of spikes {busy:F2} ms"); foreach (var x in Wait(1f)) yield return x; Need(d.vitals.health >= 79.5f, $"three cracks still hit once, health {d.vitals.health}");
        // the last stand
        Stage(8); Do(RiftAction.CoreTeleport); d.vitals.health = 100; bool slam = false; foreach (var x in Wait(6, null, null, () => { slam |= b.Action == RiftAction.Slam; d.vitals.health = 100; })) yield return x; Need(slam && b.Action == RiftAction.Pursue && !agent.updateRotation, "the last stand still works and he goes back to strafing");
        // reset while petals hover
        Stage(8); Do(RiftAction.PetalStorm); foreach (var x in Wait(.8f)) yield return x; b.ResetEncounter(); yield return true; yield return true; Need(b.Arts.flying.Count == 0 && agent.updateRotation && Mathf.Abs(agent.speed - speed) < .01f && !b.CoreExposed && UnityEngine.Object.FindObjectsByType<CrystalTarget>(FindObjectsInactive.Exclude).Length == 0, $"reset clears the air and his walk: {b.Arts.flying.Count}, speed {agent.speed}"); d.enabled = true; Time.captureDeltaTime = 0;
        // his death with daggers in the air, with Relay in the fight
        foreach (var x in LastPhase(true)) yield return x; Time.captureDeltaTime = 1f / 60; d.enabled = false; b.decisionsEnabled = true; foreach (var x in Wait(20, null, null, () => { if (d.vitals.health < 50) d.vitals.health = 100; })) yield return x; Need(d.relay.Alive, $"Relay lives through twenty seconds of it, health {d.relay.Health:F0}, heals {d.relay.HealsApplied}, attacks seen {b.CrystalAttacks}");
        b.decisionsEnabled = false; Stage(8); Do(RiftAction.CrystalVolley); foreach (var x in Wait(1.0f)) yield return x; d.vitals.health = 100; b.DamagePart(RiftPart.Core, 9999); foreach (var x in Wait(3.4f)) yield return x; Need(d.vitals.health == 100 && b.Defeated, $"his death breaks the daggers in the air, health {d.vitals.health}, {b.Action}"); d.enabled = true; Time.captureDeltaTime = 0; foreach (var x in Real(1)) yield return x;
        // the player's death, then a restart
        f.RestartMission(); foreach (var x in Real(3)) yield return x; while (MissionFlowController.Instance == null || MissionFlowController.Instance.State == MissionState.Loading || MissionFlowController.Instance.State == MissionState.Initializing) yield return true; f = MissionFlowController.Instance; d = UnityEngine.Object.FindAnyObjectByType<LocalCombatDriver>(FindObjectsInactive.Include); b = d.boss; while (f.State != MissionState.Playing) { if (f.State == MissionState.Introduction) f.SkipIntroduction(); yield return true; }
        foreach (var x in LastPhase(false)) yield return x; b.decisionsEnabled = true; float limit = Time.unscaledTime; while (d.vitals.Alive && Time.unscaledTime - limit < 60) yield return true; Need(!d.vitals.Alive, $"standing still in real time is deadly after {Time.unscaledTime - limit:F0} s"); foreach (var x in Real(3)) yield return x; Log("after his death: mission " + f.State + ", crystals in the air " + b.Arts.flying.Count);
        f.RestartMission(); foreach (var x in Real(4)) yield return x; Need(GameObject.Find("Crystal attacks") == null && GameObject.Find("Petal targets") == null, "a restart leaves nothing behind");
    }
    static IEnumerable<bool> Real(float s) { float t = Time.unscaledTime; while (Time.unscaledTime - t < s) yield return true; }
    static double Cost(int n, int W = 1600, int H = 900) { var c = Camera.main; var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.DefaultHDR); var old = c.targetTexture; c.targetTexture = rt; var t = new Texture2D(1, 1, TextureFormat.RGBAHalf, false); var w = new System.Diagnostics.Stopwatch(); for (int i = 0; i < n + 3; i++) { if (i == 3) w.Start(); c.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); } w.Stop(); RenderTexture.active = null; c.targetTexture = old; RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.DestroyImmediate(t); return w.Elapsed.TotalMilliseconds / n; }
    // ------------------------------------------------------------------ shots at his body, and the Sunlance
    // The first two phases against the live AI, with and without the shots at his body counting; and the ways through the room.
    static IEnumerable<bool> Arms()
    {
        for (int fight = 0; fight < 4; fight++)
        {
            foreach (var x in Arrive()) yield return x; d.relay.enabled = false; d.GoToArena(); foreach (var x in Real(6.8f)) { d.vitals.health = 100; yield return x; } if (b.Action == RiftAction.Dormant) b.Activate(); bool old = fight >= 2; if (old) b.armBodyShare = 0;
            if (fight == 0) for (int i = 0; i < 12; i++) { var path = new UnityEngine.AI.NavMeshPath(); var filter = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = b.motor.Agent.agentTypeID, areaMask = -1 }; Vector3 to = b.arenaCentre + Quaternion.Euler(0, i * 30, 0) * Vector3.forward * 14.5f; UnityEngine.AI.NavMesh.CalculatePath(b.transform.position, to, filter, path); if (path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) Need(false, $"his way to {to} is {path.status}"); }
            Time.captureDeltaTime = 1f / 60; d.SetFirstPerson(true); b.decisionsEnabled = true; float from = Time.time, error = fight % 2 == 0 ? 1.2f : 2.2f, yaw = 0, pitch = 0, wobX = 0, wobY = 0, wobAt = 0, turnAt = 0, far = 0, taken = 0; int dir = 1, shots = 0, hits = 0; var random = new System.Random(5); float R(float x, float y) => Mathf.Lerp(x, y, (float)random.NextDouble()); var seen = new Dictionary<string, int>(); var was = b.Action;
            while (Time.time - from < 120 && (b.LeftHealth > 0 || b.RightHealth > 0))
            {
                float t = Time.time, dt = Time.deltaTime; Vector3 eye = d.transform.position + Vector3.up * 2.08f, at = b.LeftHealth > 0 ? b.leftTarget.AimPoint : b.rightTarget.AimPoint; if (t > wobAt) { wobAt = t + R(.15f, .4f); wobX = R(-1, 1) * error * 2; wobY = R(-1, 1) * error * 1.4f; }
                Vector3 e = Quaternion.LookRotation(at - eye).eulerAngles; float k = 1 - Mathf.Exp(-11 * dt); yaw += Mathf.DeltaAngle(yaw, e.y + wobX) * k; pitch += (Mathf.DeltaAngle(0, e.x) + wobY - pitch) * k; Aim(yaw, pitch); if (t > turnAt) { dir = -dir; turnAt = t + R(.7f, 2); } float range = Vector3.Distance(d.transform.position, b.transform.position); far = Mathf.Max(far, range);
                if (MissionFlowController.InputAllowed) d.MoveCharacter(new Vector2(dir, range > 10 ? .5f : range < 6 ? -1 : 0), false, false, dt); float h0 = b.LeftHealth + b.RightHealth; if (d.ShootFromView()) { shots++; if (b.LeftHealth + b.RightHealth < h0) hits++; } if (d.vitals.health < 60) { taken += 100 - d.vitals.health; d.vitals.health = 100; } if (b.Action != was) { was = b.Action; string n = was.ToString(); seen[n] = seen.TryGetValue(n, out int q) ? q + 1 : 1; } yield return true;
            }
            Log($"arms, aim error {error}, {(old ? "only the arms count" : "body counts too")}: both off after {Time.time - from:F1} s, {hits} of {shots} shots hurt him, damage taken {taken:F0}, farthest {far:F0} m, " + string.Join(" ", seen.Select(x => x.Key + " x" + x.Value))); Time.captureDeltaTime = 0; if (fight < 3) { f.RestartMission(); foreach (var x in Real(3)) yield return x; }
        }
    }
    /// The game draws its interface on top of the finished picture. For pictures and films a second camera draws it over the finished frame.
    static Camera uiCamera; static RenderTexture whole;
    static void Over(Canvas canvas)
    {
        var frame = Camera.main.targetTexture; whole = new RenderTexture(1600, 900, 24, RenderTextureFormat.DefaultHDR); uiCamera = new GameObject("Interface camera").AddComponent<Camera>(); uiCamera.enabled = false; uiCamera.cullingMask = 1 << 5; uiCamera.clearFlags = CameraClearFlags.SolidColor; uiCamera.backgroundColor = Color.black; uiCamera.targetTexture = whole; uiCamera.transform.position = new Vector3(0, -500, 0);
        var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(uiCamera); data.renderPostProcessing = false; data.renderShadows = false; Camera.main.cullingMask &= ~(1 << 5);
        var back = new GameObject("Finished frame", typeof(RectTransform)).AddComponent<UnityEngine.UI.RawImage>(); back.transform.SetParent(canvas.transform, false); back.transform.SetAsFirstSibling(); back.texture = frame; back.raycastTarget = false; back.rectTransform.anchorMin = Vector2.zero; back.rectTransform.anchorMax = Vector2.one; back.rectTransform.offsetMin = back.rectTransform.offsetMax = Vector2.zero;
        foreach (var t in canvas.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = uiCamera; canvas.planeDistance = 1;
    }
    static void Both() { Camera.main.Render(); uiCamera.Render(); RenderTexture.active = whole; }
    static RenderTexture shotRT; static Canvas shotCanvas;
    static void Pic(string name)
    {
        if (shotRT == null) { shotRT = new RenderTexture(1600, 900, 24, RenderTextureFormat.DefaultHDR); shotCanvas = UnityEngine.Object.FindAnyObjectByType<MissionInterface>().GetComponentInChildren<Canvas>(); Camera.main.targetTexture = shotRT; Over(shotCanvas); Canvas.ForceUpdateCanvases(); }
        Both(); var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); RenderTexture.active = null; File.WriteAllBytes(Out + "/" + name + ".jpg", t.EncodeToJPG(92)); UnityEngine.Object.DestroyImmediate(t);
    }
    static void LookAt(Vector3 at) { Vector3 e = Quaternion.LookRotation(at - (d.transform.position + Vector3.up * 2.08f)).eulerAngles; Aim(e.y, Mathf.DeltaAngle(0, e.x)); }
    static IEnumerable<bool> Fire(Vector3 at) { LookAt(at); yield return true; LookAt(at); for (int i = 0; i < 40; i++) { if (d.ShootFromView()) break; yield return true; } }
    static IEnumerable<bool> Lance()
    {
        foreach (var x in Arrive()) yield return x; d.relay.enabled = false; d.GoToArena(); foreach (var x in Real(6.8f)) { d.vitals.health = 100; yield return x; } if (b.Action == RiftAction.Dormant) b.Activate(); b.decisionsEnabled = false; Time.captureDeltaTime = 1f / 60; d.SetFirstPerson(true);
        Vector3 Body(float up, float side = 0) => b.transform.position + Vector3.up * up + b.transform.right * side;
        // the first two phases
        Stage(8); foreach (var x in Wait(.3f)) yield return x; float l0 = b.LeftHealth, r0 = b.RightHealth; foreach (var x in Fire(Body(.9f, -.1f))) yield return x; Need(b.LeftHealth + b.RightHealth < l0 + r0 - 8.9f, $"a shot at the legs counts: arms lose {l0 + r0 - b.LeftHealth - b.RightHealth:F1}, {d.LastHit}");
        l0 = b.LeftHealth; r0 = b.RightHealth; foreach (var x in Fire(Body(3.0f))) yield return x; Need(b.LeftHealth + b.RightHealth < l0 + r0 - 8.9f, $"a shot at the head counts: {l0 + r0 - b.LeftHealth - b.RightHealth:F1}, {d.LastHit}");
        l0 = b.LeftHealth; foreach (var x in Fire(b.leftTarget.AimPoint)) yield return x; Need(b.LeftHealth < l0 - 17.9f, $"a shot at the arm still takes it all: {l0 - b.LeftHealth:F1}, {d.LastHit}");
        l0 = b.LeftHealth + b.RightHealth; foreach (var x in Fire(Body(1.8f, 2.4f))) yield return x; Need(b.LeftHealth + b.RightHealth == l0, "a shot well beside him misses, " + d.LastHit);
        // through the change
        b.DamagePart(RiftPart.LeftArm, 9999); b.DamagePart(RiftPart.RightArm, 9999); Time.captureDeltaTime = 0; while (!f.Bloom.Playing) yield return true; while (f.Bloom.Clock < .8f) yield return true;
        typeof(RiftBloomScene).GetMethod("Skip", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(f.Bloom, null); while (f.Bloom.Playing) yield return true; Need(d.Lance.Now == Sunlance.Stage.Absent, "no seed before the change is over"); Time.captureDeltaTime = 1f / 60; foreach (var x in Wait(.1f)) yield return x;
        while (!b.CoreExposed || b.Action != RiftAction.Pursue) { d.vitals.health = 100; yield return true; }
        Need(d.Lance.Now == Sunlance.Stage.Falling, "then the seed falls: " + d.Lance.Now); float c0 = b.CoreHealth; Stage(9); d.Lance.waits = 3; float t0 = Time.time;
        foreach (var x in Wait(.9f, null, null, () => LookAt(Vector3.Lerp(d.Lance.Seed, b.transform.position + Vector3.up * 2.4f, .35f)))) yield return x; Pic("a_fall");
        foreach (var x in Wait(1.6f, null, null, () => LookAt(Vector3.Lerp(d.Lance.Seed, b.transform.position + Vector3.up * 2f, .3f)))) yield return x; Pic("b_waits"); Log($"seed lies {Vector3.Distance(d.Lance.Landing, d.transform.position):F1} m from the player, {Vector3.Distance(d.Lance.Landing, b.transform.position):F1} m from him, objective {f.Objective}");
        // the rifle while the seed waits
        foreach (var x in Fire(b.coreTarget.AimPoint)) yield return x; float core = c0 - b.CoreHealth; c0 = b.CoreHealth; foreach (var x in Fire(Body(1.0f))) yield return x; Need(core > 7.9f && c0 - b.CoreHealth > 4.7f, $"the plain rifle in the last phase: heart {core:F1}, body {c0 - b.CoreHealth:F1}");
        while (d.Lance.Now != Sunlance.Stage.Growing && Time.time - t0 < 14) { d.MoveCharacter(Vector2.zero, false, false, Time.deltaTime); yield return true; } Need(d.Lance.Now == Sunlance.Stage.Growing, $"left alone it comes to him after {Time.time - t0:F1} s");
        foreach (var x in Wait(.55f, null, null, () => LookAt(Body(2.0f)))) yield return x; Pic("c_grows"); foreach (var x in Wait(.7f, null, null, () => LookAt(Body(2.0f)))) yield return x; Need(d.Lance.Equipped && d.Magazine.Rounds == d.Magazine.capacity, "it is in his hands, full"); Pic("d_held");
        // bolts
        c0 = b.CoreHealth; foreach (var x in Fire(b.coreTarget.AimPoint)) yield return x; Pic("e_bolt"); Need(Mathf.Abs(c0 - b.CoreHealth - d.Lance.boltDamage) < .1f, $"a bolt takes {c0 - b.CoreHealth:F1} from the heart, armour {b.crystalArmour}");
        c0 = b.CoreHealth; Vector3 right = d.cameraView.transform.right; foreach (var x in Fire(b.coreTarget.AimPoint + right * .8f)) yield return x; Need(d.Lance.Locked && Mathf.Abs(c0 - b.CoreHealth - d.Lance.boltDamage) < .1f, $"aimed 0.8 m beside it: {c0 - b.CoreHealth:F1}, {d.LastHit}");
        c0 = b.CoreHealth; foreach (var x in Fire(Body(.7f))) yield return x; Need(c0 - b.CoreHealth > 3.5f, $"a bolt at the legs: {c0 - b.CoreHealth:F1}, {d.LastHit}"); c0 = b.CoreHealth; foreach (var x in Fire(Body(2.4f) + right * 3)) yield return x; Need(b.CoreHealth == c0, "3 m beside him is a miss, " + d.LastHit);
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.localScale = new Vector3(16, 6, .5f); wall.transform.position = d.transform.position + new Vector3(0, 3, 3); Physics.SyncTransforms(); c0 = b.CoreHealth; foreach (var x in Fire(b.coreTarget.AimPoint)) yield return x; Need(b.CoreHealth == c0 && !d.Lance.Locked, "a wall stops the bolt and the aim, " + d.LastHit); wall.SetActive(false); UnityEngine.Object.Destroy(wall); Physics.SyncTransforms();
        // the beam
        Need(!d.Lance.LetGo(), "no beam before it is full"); int fired = 0; while (!d.Lance.Ready && fired++ < 30) foreach (var x in Fire(b.coreTarget.AimPoint)) yield return x; Need(d.Lance.Ready, $"full after {fired} more hits"); foreach (var x in Wait(.5f, null, null, () => LookAt(Body(2.0f)))) yield return x; Pic("f_ready");
        if (b.CoreHealth < 120) typeof(RiftWardenBrain).GetProperty("CoreHealth").SetValue(b, 200f);
        Do(RiftAction.PetalStorm); foreach (var x in Wait(.7f, null, null, () => LookAt(Body(2.0f)))) yield return x; c0 = b.CoreHealth; Need(b.Arts.flying.Count > 0 && d.Lance.LetGo(), "the beam during a petal storm"); foreach (var x in Wait(.75f, null, null, () => LookAt(Body(2.0f)))) yield return x; Pic("g_beam"); Need(b.Action == RiftAction.Staggered && b.Arts.flying.Count == 0, $"it breaks off his attack: {b.Action}, crystals {b.Arts.flying.Count}");
        foreach (var x in Wait(.95f, null, null, () => LookAt(Body(2.0f)))) yield return x; Need(Mathf.Abs(c0 - b.CoreHealth - d.Lance.beamDamage) < 3, $"the whole beam takes {c0 - b.CoreHealth:F1}"); Need(d.Lance.Charge == 0 && !d.Lance.Beaming, "and is empty afterwards"); foreach (var x in Wait(1.2f)) yield return x; Need(b.Action == RiftAction.Pursue, "he gets up again: " + b.Action);
        // from outside
        d.SetFirstPerson(false); typeof(Sunlance).GetProperty("Charge").SetValue(d.Lance, 1f); foreach (var x in Wait(.5f, null, null, () => LookAt(Body(2.0f)))) yield return x; Pic("h_third"); d.Lance.LetGo(); foreach (var x in Wait(.8f, null, null, () => LookAt(Body(2.0f)))) yield return x; Pic("i_third_beam");
        d.enabled = false; foreach (var x in Wait(.2f)) yield return x; Vector3 side = b.transform.position + b.transform.forward * 4.2f + b.transform.right * 3f + Vector3.up * 2; Camera.main.transform.SetPositionAndRotation(side, Quaternion.LookRotation(b.transform.position + Vector3.up * 1.9f - side)); Pic("j_stagger"); foreach (var x in Wait(.5f)) yield return x; Camera.main.transform.SetPositionAndRotation(side, Quaternion.LookRotation(b.transform.position + Vector3.up * 1.9f - side)); Pic("k_stagger");
        Vector3 gun = d.Feedback.Weapon.transform.position + d.transform.right * 1.1f + d.transform.forward * .9f + Vector3.up * .45f; Camera.main.transform.SetPositionAndRotation(gun, Quaternion.LookRotation(d.Feedback.Weapon.transform.position + d.transform.forward * .25f - gun)); Pic("l_gun"); d.enabled = true; d.SetFirstPerson(true);
        // the end of it, and a new start
        b.DamagePart(RiftPart.Core, 9999); Need(b.Action == RiftAction.Dying && !b.BodyOnRay(new Ray(d.transform.position + Vector3.up * 2, Vector3.forward), 60, out _), "dead he takes no more shots"); foreach (var x in Wait(4)) yield return x; Log("mission " + f.State); b.ResetEncounter(); foreach (var x in Wait(.1f)) yield return x; Need(d.Lance.Now == Sunlance.Stage.Absent && Mathf.Abs(d.Magazine.reloadDuration - 2.2f) < .01f, "a reset gives the plain rifle back"); Time.captureDeltaTime = 0;
        f.RestartMission(); foreach (var x in Real(4)) yield return x; d = UnityEngine.Object.FindAnyObjectByType<LocalCombatDriver>(FindObjectsInactive.Include); Need(GameObject.Find("Sunlance") == null && d.Lance != null && d.Lance.Now == Sunlance.Stage.Absent, "a restart leaves nothing behind");
    }
    // ------------------------------------------------------------------ a whole last phase against the live AI with the real rifle; "movie" also records it
    static bool recording; static FileStream wav; static long wavSamples; static int wavChannels; static Unity.Collections.NativeArray<float> none;
    static void Aim(float yaw, float pitch) { var B = BindingFlags.NonPublic | BindingFlags.Instance; typeof(LocalCombatDriver).GetField("yaw", B).SetValue(d, yaw); typeof(LocalCombatDriver).GetField("pitch", B).SetValue(d, pitch); d.transform.rotation = Quaternion.Euler(0, yaw, 0); }
    static IEnumerable<bool> Movie()
    {
        bool film = Mode == "movie"; int fights = film ? 1 : Environment.GetCommandLineArgs().Contains("-crystalOnly") ? 1 : 5; foreach (var x in Arrive()) yield return x;
        for (int fight = 0; fight < fights; fight++)
        {
            foreach (var x in LastPhase(true)) yield return x; if (!d.IsFirstPerson) d.SetFirstPerson(true); d.enabled = true; d.vitals.health = 100; d.Magazine.ResetMagazine();
            float error = film ? 1.0f : new[] { 1.2f, 2.2f, 3.5f, 1.2f, 2.2f }[fight]; bool rifleOnly = !film && fight == 3; d.Lance.enabled = !rifleOnly; float readyAt = -1, tookAt = -1; Time.captureDeltaTime = 1f / 60; var random = new System.Random(11 + fight); float R(float x, float y) => Mathf.Lerp(x, y, (float)random.NextDouble());
            RenderTexture rt = null; Texture2D tex = null; int frames = 0;
            if (film)
            {
                var canvas = UnityEngine.Object.FindAnyObjectByType<MissionInterface>().GetComponentInChildren<Canvas>(); rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.DefaultHDR); tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); Camera.main.targetTexture = rt; Over(canvas);
                // While AudioRenderer runs Unity sends nothing to the speakers, so the game's own mix is recorded in silence.
                recording = AudioRenderer.Start(); Log("audio renderer " + recording); wavChannels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2; if (recording) { AudioListener.volume = 1; wav = File.Create(Out + "/sound.f32"); }
            }
            Vector3 look = b.transform.position - d.transform.position; float yaw = Quaternion.LookRotation(look).eulerAngles.y, pitch = 0, turnAt = 0, reactAt = -1, jumpAt = -1, dodgeUntil = 0, wobX = 0, wobY = 0, wobAt = 0, from = Time.time, deadAt = -1, low = 100, taken = 0, was = 100; int dir = 1, shots = 0, hits = 0, topped = 0; Vector2 dodge = Vector2.zero; RiftAction seen = b.Action; var order = new List<string>(); var tally = new Dictionary<string, int>(); int heals = d.relay.HealsApplied;
            b.decisionsEnabled = true;
            while (Time.time - from < 90 && (deadAt < 0 || Time.time - deadAt < (film ? 5.4f : 3)))
            {
                /* the ending runs on the real clock, a recording does not */ if (film && deadAt >= 0) typeof(MissionFlowController).GetField("stateAt", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(f, Time.unscaledTime - (Time.time - deadAt));
                float t = Time.time, dt = Time.deltaTime; if (b.Action != seen) { seen = b.Action; if (b.CrystalAttack || seen == RiftAction.CoreTeleport) order.Add($"{seen}@{t - from:F0}"); if (seen == RiftAction.CrystalRift || seen == RiftAction.CrystalSweep || seen == RiftAction.Slam) reactAt = t + R(.25f, .42f) + (seen == RiftAction.CrystalRift ? .35f : 0); }
                if (deadAt < 0 && (b.Defeated || b.Action == RiftAction.Dying)) deadAt = t;
                Vector3 eye = d.transform.position + Vector3.up * 2.08f, at = b.coreTarget.AimPoint; var petal = b.Action == RiftAction.PetalStorm ? b.Arts.flying.FirstOrDefault(c => !c.over && c.target != null && c.target.Alive && c.target.gameObject.activeInHierarchy) : null; if (petal != null && random.NextDouble() < 2) at = petal.position; bool gather = film && d.Lance.SeedOut; if (gather) at = Vector3.Lerp(d.Lance.Seed, at, .3f);
                if (t > wobAt) { wobAt = t + R(.15f, .4f); wobX = R(-1, 1) * error * 2; wobY = R(-1, 1) * error * 1.4f; }
                Vector3 e = Quaternion.LookRotation(at - eye).eulerAngles; float wantPitch = Mathf.DeltaAngle(0, e.x), k = 1 - Mathf.Exp((film ? -17 : -11) * dt); yaw += Mathf.DeltaAngle(yaw, e.y + wobX) * k; pitch += (wantPitch + wobY - pitch) * k; Aim(yaw, pitch);
                float range = Vector3.ProjectOnPlane(at - eye, Vector3.up).magnitude; if (t >= turnAt) { dir = random.NextDouble() < .75 ? -dir : dir; turnAt = t + R(.6f, 1.6f); }
                Vector2 move = new Vector2(dir, range > (film ? 7.5f : 9.5f) ? .6f : range < 5.5f ? -.8f : 0); bool jump = false, sprint = b.CrystalAttack && b.Action != RiftAction.CrystalSweep; bool near = film && t - from > 11 && t - from < 34 && !order.Any(o => o.StartsWith("CrystalSweep")); if (near) { move = new Vector2(dir * .35f, range > 2.7f ? 1 : 0); sprint = range > 4; }
                if (gather) { Vector3 go = d.transform.InverseTransformDirection(d.Lance.Landing - d.transform.position); go.y = 0; go.Normalize(); move = d.Lance.Now == Sunlance.Stage.Falling ? Vector2.zero : new Vector2(go.x, go.z); sprint = false; }
                if (reactAt >= 0 && t >= reactAt) { reactAt = -1; dodge = b.Action == RiftAction.CrystalRift ? new Vector2(dir, 0) : new Vector2(0, -1); dodgeUntil = t + .8f; if (b.Action != RiftAction.CrystalRift) jumpAt = b.Action == RiftAction.CrystalSweep ? t + .12f : t + .8f; }
                if (film) { Vector3 home = d.transform.InverseTransformDirection(b.arenaCentre - d.transform.position); if (new Vector2(home.x, home.z).magnitude > 7.5f && Mathf.Abs(home.x) > 1) { dir = home.x > 0 ? 1 : -1; if (!near) move.x = dir; } }
                if (t < dodgeUntil) { move = dodge; sprint = true; } if (jumpAt >= 0 && t >= jumpAt) { jump = true; jumpAt = -1; } if (deadAt >= 0) move = Vector2.zero;
                if (MissionFlowController.InputAllowed && d.GetComponent<CharacterController>().enabled) d.MoveCharacter(move, jump, sprint, dt);
                if (deadAt < 0 && !gather && t - from > .6f && Mathf.Abs(Mathf.DeltaAngle(yaw, e.y)) < 7) { float hp0 = b.CoreHealth; if (d.ShootFromView()) { shots++; if (b.CoreHealth < hp0) hits++; string what = (petal != null ? "at petal: " : b.Action + ": ") + d.LastHit + (d.ShotBlocked ? " (blocked)" : ""); what += $" [{(b.CoreHealth < hp0 ? "hurt" : "-")}]"; tally[what] = tally.TryGetValue(what, out int q) ? q + 1 : 1; } }
                if (tookAt < 0 && d.Lance.Equipped) tookAt = t - from; if (d.Lance.Ready) { if (readyAt < 0) readyAt = t; else if (t - readyAt > .8f && b.Action != RiftAction.Dying) { d.Lance.LetGo(); readyAt = -1; } }
                float hp = d.vitals.Health; if (hp < was) taken += was - hp; low = Mathf.Min(low, hp); if (hp <= 30) { d.vitals.health = 65; topped++; } was = d.vitals.Health;
                if (recording) { int n = AudioRenderer.GetSampleCountForCaptureFrame(); var buffer = new Unity.Collections.NativeArray<float>(n * wavChannels, Unity.Collections.Allocator.Temp); if (AudioRenderer.Render(buffer)) { var bytes = new byte[buffer.Length * 4]; Buffer.BlockCopy(buffer.ToArray(), 0, bytes, 0, bytes.Length); wav.Write(bytes, 0, bytes.Length); wavSamples += n; } buffer.Dispose(); }
                if (film && Time.frameCount % 2 == 0) { Both(); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); RenderTexture.active = null; File.WriteAllBytes(Out + "/m" + frames.ToString("0000") + ".jpg", tex.EncodeToJPG(94)); frames++; }
                yield return true;
            }
            if (recording) { AudioListener.volume = 0; AudioRenderer.Stop(); recording = false; wav.Dispose(); Log($"sound {wavSamples} samples, {wavChannels} channels, {AudioSettings.outputSampleRate} Hz"); }
            Log($"fight {fight}: {(rifleOnly ? "rifle only" : $"Sunlance after {tookAt:F1} s, bolts {d.Lance.BoltHits}/{d.Lance.Bolts}, beams {d.Lance.Beams}")}, aim error {error}, {(deadAt < 0 ? "not dead" : "killed in " + (deadAt - from).ToString("F1") + " s")}, shots {shots}, core hits {hits} ({100f * hits / Mathf.Max(1, shots):F0} %), damage taken {taken:F0}, lowest health {low:F0}, would have died {topped}x, relay heals {d.relay.HealsApplied - heals}, frames {frames}"); Log("   " + string.Join(" ", order)); Log("   " + string.Join(", ", tally.OrderByDescending(x => x.Value).Select(x => x.Key + " x" + x.Value))); Time.captureDeltaTime = 0;
            if (fight + 1 < fights) { f.RestartMission(); foreach (var x in Real(3)) yield return x; foreach (var x in Arrive()) yield return x; }
        }
    }
}
