using System;
using System.Collections.Generic;
using Skybreak.LocalCombatLab;
using Skybreak.Player;
using Skybreak.Presentation;
using Skybreak.Shards;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Skybreak.AI.RiftWarden
{
    /// <summary>
    /// The Rift Warden's last change. A crystal sunflower sleeps above his arena. When both arms are gone his light leaves him,
    /// races through the rift, wakes the flower and pours back; the petals close around him, the bud breaks, and he comes down
    /// in crystal. Runs on real time while the world is held still, starts when the brain enters CoreOpen and never writes to
    /// the brain, so the fight continues exactly where it stopped. Space skips.
    /// Every frame is a function of <see cref="Clock"/>; only the falling shards are simulated.
    /// </summary>
    [DefaultExecutionOrder(9001)]    // after the player camera rig and RiftBossIntro, before CameraShake
    [DisallowMultipleComponent]
    public sealed class RiftBloomScene : MonoBehaviour
    {
        // The beats, in seconds.
        public const float Climb = 1.9f, Enter = 2.95f, Exit = 5.15f, Shut = 7.2f, Burst = 8.8f, Drop = 10.75f, Land = 11.2f, Return = 13.3f, Length = 14.1f;
        const int Ribbons = 7, RibbonPoints = 56;
        const float HeldWorld = .01f, SleepSize = .74f, BudHeight = 3.3f, GateHeight = 15.5f;

        public RiftWardenBrain brain;
        public bool Playing { get; private set; }
        public bool Done { get; private set; }
        public float Clock { get; private set; }
        public CrystalBloom Bloom => bloom;
        public WardenRebirth Form => form;
        public ShardWorld Shards => shards;
        /// <summary>For the mission interface.</summary>
        public float Bars => !Playing ? 0 : Mathf.SmoothStep(0, 1, Clock / .5f) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Return - .1f, Length - .2f, Clock)));
        public string Title => Clock > Land + .35f ? "RIFT WARDEN" : "";
        public string Subtitle => Clock > Land + .35f ? "REBORN IN THE AURORA BLOOM" : Clock > .6f && Clock < Enter ? "HIS LIGHT RETURNS TO THE BLOOM" : "";
        public float TitleAlpha => Clock > Land ? 1 - Mathf.InverseLerp(Return - .3f, Return + .2f, Clock) : 1 - Mathf.InverseLerp(Enter - .5f, Enter - .1f, Clock);

        CrystalBloom bloom; WardenRebirth form; ShardWorld shards;
        Material crystal, glow, tunnelRock, ribbonLight, gateLight, ringLight;
        Transform body, effects, tunnel, gate, farGate, landingRing; Mesh tunnelMesh; readonly List<Mesh> spikes = new List<Mesh>();
        readonly LineRenderer[] ribbons = new LineRenderer[Ribbons]; readonly Vector3[] points = new Vector3[RibbonPoints];
        ParticleSystem sparks, dust;
        Volume volume; VolumeProfile profile; ColorAdjustments grade; Bloom shine; ChromaticAberration split; LensDistortion lens; float restExposure, restShine;
        Light revealLight;
        Camera view; Vector3 fromPosition, centre, stand, heading; Quaternion fromRotation; float fromField;
        LocalCombatDriver driver; bool wasFirstPerson, viewRestored, ownsTime, burst, landed; string pose = "";
        AgentMotion motion; RiftAttackFx attacks; RiftBossAudio music; float musicLevel;
        RiftAction lastAction; float actionAt, deathAt = -1; bool ready, broke; float bloomClock, coolAt = -1, lastTinkle;
        AudioSource score, hum;

        public static RiftBloomScene Install(RiftWardenBrain boss)
        {
            var scene = boss.GetComponent<RiftBloomScene>(); if (scene != null) return scene;
            scene = boss.gameObject.AddComponent<RiftBloomScene>(); scene.brain = boss; return scene;
        }

        void Start()
        {
            crystal = Resources.Load<Material>("Bloom/BloomCrystal"); glow = Resources.Load<Material>("Bloom/BloomLight"); tunnelRock = Resources.Load<Material>("Bloom/BloomTunnel");
            if (brain == null || crystal == null || glow == null || tunnelRock == null) { Debug.LogWarning("The bloom scene is missing its materials; the fight continues without it.", this); enabled = false; return; }
            centre = brain.arenaCentre; body = brain.presenter != null && brain.presenter.animator != null ? VisualRoot(brain.presenter.animator.transform) : null;
            if (body == null) { enabled = false; return; }
            motion = brain.GetComponent<AgentMotion>(); attacks = brain.GetComponent<RiftAttackFx>(); music = brain.GetComponent<RiftBossAudio>();
            lastAction = brain.Action; ready = true; Sleep(); StartCoroutine(PrepareEarly());
        }

        // Everything that can be cut before the scene is cut one piece a frame, while the player is still far away.
        struct RiftCrystal { public CrystalPiece piece; public Vector3 root, inward, lean; }
        Ahead<RiftCrystal> riftCuts; Ahead<WardenRebirth.Cut> formCuts;
        Ahead<RiftCrystal> RiftCuts() => riftCuts ??= new Ahead<RiftCrystal>(CutRift());
        Ahead<WardenRebirth.Cut> FormCuts() => formCuts ??= new Ahead<WardenRebirth.Cut>(WardenRebirth.Cuts());
        System.Collections.IEnumerator PrepareEarly()
        {
            yield return null; if (tunnelMesh == null) tunnelMesh = BloomShapes.Tunnel();
            yield return null; while (!Playing && !Done && RiftCuts().Step()) yield return null;
            while (!burst && FormCuts().Step()) yield return null;
        }
        const int RiftCrystals = 54;
        static IEnumerable<RiftCrystal> CutRift()
        {
            var random = new System.Random(233); float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (int i = 0; i < RiftCrystals; i++)
            {
                float z = R(12, BloomShapes.TunnelLength - 10), a = R(0, Mathf.PI * 2), wall = BloomShapes.Wall(z, a); Vector3 root = BloomShapes.Around(z, a, wall + .3f), inward = (BloomShapes.Path(z) - root).normalized;
                for (int k = 0; k < 2; k++) { var piece = CrystalShape.Prism(random, R(.9f, 2.5f), R(.14f, .34f), .1f); yield return new RiftCrystal { piece = piece, root = root, inward = inward, lean = new Vector3(R(-1, 1), R(-1, 1), R(-1, 1)) }; }
            }
        }
        Transform VisualRoot(Transform t) { while (t.parent != null && t.parent != brain.transform) t = t.parent; return t; }

        // ------------------------------------------------------------------ the flower asleep
        // Behind and above the arena, facing the entrance, so it is the first thing seen on the way in.
        static readonly Vector3 Entrance = Vector3.back;
        static Quaternion Asleep => Quaternion.LookRotation(Entrance + Vector3.down * .28f);
        Vector3 SleepAt => centre + new Vector3(0, 7.7f, 5.5f);
        void Sleep()
        {
            bloom = CrystalBloom.Create(crystal); bloom.transform.SetPositionAndRotation(SleepAt, Asleep); bloom.transform.localScale = Vector3.one * SleepSize;
            var clip = SoundLibrary.Get("bloom_hum");
            if (clip != null) { hum = bloom.gameObject.AddComponent<AudioSource>(); GameAudio.Spatial(hum, 30); hum.clip = clip; hum.loop = true; hum.volume = .5f; hum.Play(); }
        }

        void Update()
        {
            if (!ready) return;
            var mission = MissionFlowController.Instance; bool live = mission == null || mission.State == MissionState.Playing || mission.State == MissionState.Ending;
            var action = brain.Action;
            // The brain can wake again in the same frame it was reset, so the regrown arm is the sign, not the action.
            if ((Playing || Done) && brain.LeftHealth > 0) StartOver();
            if (action != lastAction)
            {
                if (action == RiftAction.CoreOpen && !Done && !Playing && (mission == null || mission.State == MissionState.Playing)) Begin();
                if (action == RiftAction.Dying) { deathAt = Time.time; broke = false; }
                lastAction = action;
            }
            if (!live) return;
            if (Playing)
            {
                var keys = Keyboard.current;
                if (Clock > .5f && Clock < Return && keys != null && keys.spaceKey.wasPressedThisFrame) Skip();
                Clock += Mathf.Min(Time.unscaledDeltaTime, .1f);
                if (score != null && score.isPlaying && Clock < Return && Mathf.Abs(score.time - Clock) > .1f) score.time = Mathf.Min(Clock, score.clip.length - .1f);    // a slow frame never separates sound and picture
                if (Clock >= Length) End(); else { Time.timeScale = HeldWorld; ownsTime = true; }
            }
            else if (bloom != null && !bloom.Shattered)
            {
                // Only worth drawing from the arena and its approach.
                bloomClock += Time.deltaTime; float near = brain.player != null ? Vector3.Distance(brain.player.position, centre) : 0;
                bool visible = near < 62; bloom.SetVisible(visible);
                if (visible)
                {
                    float notice = Mathf.InverseLerp(26, 14, near) * .22f; bloom.Pose(1, .10f + notice + .03f * Mathf.Sin(bloomClock * .8f), 0, bloomClock);
                    bloom.transform.SetPositionAndRotation(SleepAt + Vector3.up * Mathf.Sin(bloomClock * .5f) * .18f, Asleep * Quaternion.Euler(0, 0, bloomClock * 3.5f));
                }
            }
            if (coolAt >= 0 && bloom != null) bloom.Cool(Mathf.InverseLerp(0, 5, Time.time - coolAt));
            // The death clip's impact, the same moment RiftAttackFx breaks him.
            if (action == RiftAction.Dying && !broke && deathAt >= 0 && Time.time - deathAt >= 59f / 30)
            {
                broke = true; if (form != null) { shards.Pace = 1; shards.Unscaled = false; form.Break(Need(), body.position + Vector3.up * 1.6f); GameAudio.At("crystal_shatter", body.position + Vector3.up * 2, .7f, 70, .05f); }
            }
        }

        /// <summary>Broken crystal, ready for more pieces: the crystals he throws end here too.</summary>
        public ShardWorld Debris => Need();
        ShardWorld Need()
        {
            if (shards != null) return shards;
            shards = ShardWorld.Create("Broken crystal", centre, brain.arenaRadius + 6, brain.arenaCentre.y); shards.Struck += Tinkle;
            if (brain.player != null) shards.AddPusher(brain.player, 1.8f, .42f); shards.AddPusher(brain.transform, 3, .8f);
            if (driver != null && driver.relay != null) shards.AddPusher(driver.relay.transform, 1.6f, .5f);
            return shards;
        }
        void Tinkle(Vector3 at, float speed)
        {
            float now = Time.unscaledTime; if (now - lastTinkle < .035f) return; lastTinkle = now;
            GameAudio.At("bloom_tinkle", at, Mathf.InverseLerp(.8f, 11, speed) * .75f + .08f, 32, .14f, null, false, 170);
        }

        // ------------------------------------------------------------------ start and end
        void Begin()
        {
            view = Camera.main; if (view == null) { Done = true; return; }
            driver = brain.player != null ? brain.player.GetComponent<LocalCombatDriver>() : null; Need();
            Playing = true; Clock = 0; burst = landed = viewRestored = false; actionAt = Time.time;
            fromPosition = view.transform.position; fromRotation = view.transform.rotation; fromField = view.fieldOfView;
            wasFirstPerson = driver != null && driver.IsFirstPerson; if (wasFirstPerson) driver.SetFirstPerson(false);
            stand = brain.transform.position; heading = Vector3.ProjectOnPlane((brain.player != null ? brain.player.position : centre + Entrance * 6) - centre, Vector3.up);
            heading = heading.sqrMagnitude > 1 ? heading.normalized : Entrance;
            if (motion != null) motion.enabled = false; if (attacks != null) attacks.enabled = false; if (hum != null) hum.volume = 0;
            if (music != null) { musicLevel = music.musicVolume; music.musicVolume = musicLevel * .45f; }
            bloom.SetVisible(true); BuildEffects();
            var clip = SoundLibrary.Get("bloom_scene");
            if (clip != null) { score = gameObject.AddComponent<AudioSource>(); score.spatialBlend = 0; score.priority = 0; score.bypassReverbZones = true; score.clip = clip; score.volume = .95f; score.Play(); }
        }
        void Skip()
        {
            if (!burst) { Stage(Burst - .02f); Break(); shards.Pace = 1; }
            landed = true; Clock = Return; if (score != null) StartCoroutine(FadeOut(score));
        }
        static System.Collections.IEnumerator FadeOut(AudioSource source) { while (source != null && source.volume > 0) { source.volume -= Time.unscaledDeltaTime * 2.5f; yield return null; } if (source != null) source.Stop(); }

        void End(bool handBack = true)
        {
            Playing = false; Done = true; Clock = Length;
            if (!burst && handBack) { Stage(Burst); Break(); }
            if (ownsTime) { Time.timeScale = 1; ownsTime = false; }
            body.localPosition = Vector3.zero; body.localRotation = Quaternion.identity; pose = "";
            // Hand the body back to the brain's own clip at the moment the brain has reached.
            if (handBack) { brain.presenter.Play("RW_CoreOpen"); brain.presenter.Seek(Time.time - actionAt); }
            if (form != null) { form.Show(true); form.Unfold(1); }
            if (motion != null) motion.enabled = true; if (attacks != null) attacks.enabled = true; if (music != null) music.musicVolume = musicLevel;
            shards.Pace = 1; shards.Unscaled = false; coolAt = Time.time; RestoreView();
            if (score != null) Destroy(score, 3); ClearEffects(true);
        }
        void RestoreView() { Cast(true); if (viewRestored) return; viewRestored = true; if (wasFirstPerson && driver != null) driver.SetFirstPerson(true); }

        void StartOver()
        {
            if (Playing) End(false); Done = false; deathAt = coolAt = -1;
            if (form != null) Destroy(form.gameObject); form = null; if (shards != null) shards.Clear();
            if (bloom == null || bloom.Shattered) { if (bloom != null) Destroy(bloom.gameObject); Sleep(); }
            burst = false; StartCoroutine(PrepareEarly());
        }

        // ------------------------------------------------------------------ the scene
        static float Ease(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        Vector3 Gate => centre + Vector3.up * GateHeight;
        Vector3 BudBase => centre + Vector3.up * BudHeight;

        void LateUpdate()
        {
            if (!ready) return;
            if (Playing)
            {
                var mission = MissionFlowController.Instance; if (mission != null && mission.State != MissionState.Playing) return;
                float t = Clock, dt = Time.unscaledDeltaTime;
                if (t >= Burst && !burst) { Stage(Burst); Break(); }
                Stage(t);
                if (t >= Land && !landed) Touchdown();
                Film(t);
                if (form != null) form.Follow(dt, t < Land + .1f);
            }
            else if (form != null) form.Follow(Time.deltaTime, false);
        }

        /// <summary>Puts everything except the camera and the loose shards where it belongs at time t.</summary>
        void Stage(float t)
        {
            // the flower
            if (!bloom.Shattered)
            {
                var asleep = Asleep; bloom.transform.localScale = Vector3.one * Mathf.Lerp(SleepSize, 1, Ease(Exit + .1f, Exit + 1.4f, t)); var upright = Quaternion.LookRotation(Vector3.up, -heading);
                float settle = Ease(Exit - .3f, Exit + 1.5f, t), shut = Mathf.InverseLerp(Shut, Burst - .35f, t);
                float turn = bloomClock * 3.5f + 26 * settle + 90 * shut * shut, tremble = Ease(Burst - .9f, Burst, t);
                Vector3 at = Vector3.Lerp(SleepAt, BudBase, settle) + new Vector3(Mathf.Sin(t * 71), Mathf.Sin(t * 57 + 1), Mathf.Sin(t * 63 + 2)) * .045f * tremble;
                bloom.transform.SetPositionAndRotation(at, Quaternion.Slerp(asleep, upright, settle) * Quaternion.Euler(0, 0, turn));
                bloom.Pose(1 - shut, Mathf.Lerp(.16f, 1, Mathf.InverseLerp(Exit + .1f, Exit + 1.9f, t)), Mathf.InverseLerp(Burst - 1.05f, Burst, t), bloomClock + t);
            }
            // the Warden
            Vector3 hover = BudBase + Vector3.up * .25f; Quaternion own = brain.transform.rotation, facing = Quaternion.LookRotation(heading);
            if (t < Exit) { Act("RW_CoreOpen", Mathf.Lerp(0, .75f, Ease(.1f, 1.3f, t))); body.SetPositionAndRotation(stand, own); }
            else if (t < Burst)
            {
                float rise = Ease(Exit + .25f, Shut - .15f, t); Act("RW_CoreTeleportOut", Mathf.Lerp(0, .45f, rise));
                body.SetPositionAndRotation(Vector3.Lerp(stand, hover, rise) + Vector3.up * Mathf.Sin(rise * Mathf.PI) * 1.4f, Quaternion.Slerp(own, facing, rise));
            }
            else if (t < Land)
            {
                float fall = Mathf.InverseLerp(Drop, Land, t); fall *= fall; float drift = Mathf.Sin((t - Burst) * 1.4f) * .16f;
                if (t < Drop - .35f) Act("RW_CoreIdle", (t - Burst) * .8f); else Act("RW_CoreSlam", Mathf.Lerp(.75f, 1.5f, Mathf.InverseLerp(Drop - .35f, Land, t)));
                Vector3 high = hover + Vector3.up * (.5f * Ease(Burst, Drop, t) + drift);
                body.SetPositionAndRotation(Vector3.Lerp(high, stand, fall) + Vector3.up * Mathf.Sin(fall * Mathf.PI) * .8f, Quaternion.Slerp(facing, own, Ease(Drop - .3f, Land, t)));
            }
            else { Act("RW_CoreSlam", Mathf.Lerp(1.5f, 3, Mathf.InverseLerp(Land + .12f, Land + 1.5f, t))); body.SetPositionAndRotation(stand, own); }
            if (form != null) form.Unfold(Ease(Burst + .15f, Burst + 1.2f, t));

            // light, picture and pace
            float Pulse(float at, float strength, float fade) => t < at ? 0 : strength * Mathf.Exp(-(t - at) / fade);
            float exposure = Mathf.InverseLerp(Enter - .16f, Enter, t) * (t < Enter ? 1.5f : 0) + Pulse(Enter, 1.5f, .16f) + Mathf.InverseLerp(Exit - .3f, Exit, t) * (t < Exit ? 2.4f : 0) + Pulse(Exit, 2.0f, .22f)
                - .7f * Ease(Burst - .4f, Burst - .12f, t) * (t < Burst ? 1 : 0) + Pulse(Burst, 3.1f, .20f) + Pulse(Land, .8f, .16f);
            if (grade != null)
            {
                bool rift = t >= Enter && t < Exit; volume.weight = Ease(0, .6f, t) * (1 - Ease(Return, Length, t));
                grade.postExposure.value = restExposure + exposure; shine.intensity.value = restShine + .08f + exposure * .25f; split.intensity.value = (rift ? .32f : .08f) + Pulse(Burst, .6f, .5f) + Pulse(Land, .4f, .3f); lens.intensity.value = rift ? -.28f : -.05f - Pulse(Burst, .3f, .35f);
                revealLight.intensity = t < Enter ? 16 * Ease(0, .7f, t) : t < Burst ? 0 : Mathf.Lerp(30, 9, Ease(Burst, Burst + 1.6f, t)) * (1 - Ease(Return, Length, t)); revealLight.transform.position = t < Enter ? stand + Vector3.up * 3 + Flat(brain.transform.forward) * 2.6f : body.position + Vector3.up * 3.4f + heading * 2.4f;
            }
            if (shards != null) { shards.Unscaled = true; shards.Pace = t < Burst + .30f ? 1 : Mathf.Lerp(.17f, 1, Ease(Drop - .5f, Land - .1f, t)); }
            Lights(t);
        }

        void Act(string clip, float at)
        {
            if (pose != clip) { brain.presenter.Play(clip); pose = clip; }
            brain.presenter.Seek(at);
        }

        void Break()
        {
            if (burst) return; burst = true;
            Act("RW_CoreIdle", 0); form = WardenRebirth.Grow(brain, body, crystal, glow, FormCuts()); formCuts = null; form.Follow(0, true);
            Vector3 heart = BudBase + Vector3.up * 1.9f; bloom.Shatter(shards, heart, 9.5f);
            if (sparks != null) { sparks.transform.position = heart; sparks.Emit(260); }
            Shake(.95f, heart);
        }
        void Touchdown()
        {
            landed = true; Vector3 at = stand + Vector3.up * .2f; shards.Blast(at, 8.5f, 10, 5);
            if (sparks != null) { sparks.transform.position = at; sparks.Emit(90); }
            if (dust != null) { dust.transform.position = stand + Vector3.up * .15f; dust.Emit(46); }
            Shake(1, at);
        }
        void Shake(float amount, Vector3 at) { var shake = CameraShake.ForMainCamera(); if (shake != null) shake.Add(amount, view.transform.position); }

        // ------------------------------------------------------------------ ribbons, gates and rings
        /// <summary>A point on ribbon i at distance s (0..1) along the leg it is flying.</summary>
        Vector3 Leg(int leg, int i, float s)
        {
            float own = i * Mathf.PI * 2 / Ribbons, wave = Mathf.Sin(s * 9 + i * 1.7f);
            if (leg == 0)
            {
                Vector3 from = stand + Vector3.up * 1.5f; float a = own + s * 11, r = Mathf.Lerp(.25f, 2.3f, Mathf.Sin(Mathf.Min(1, s * 1.35f) * Mathf.PI * .5f)) * (1 - s * s * .72f);
                Vector3 axis = Vector3.Lerp(from, new Vector3(Mathf.Lerp(from.x, Gate.x, s), Gate.y, Mathf.Lerp(from.z, Gate.z, s)), s * s * .8f + s * .2f); return axis + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r + Vector3.up * wave * .12f;
            }
            if (leg == 1) { float z = s * BloomShapes.TunnelLength; return tunnel.position + BloomShapes.Around(z, own + z * .075f + wave * .3f, .55f + 1.15f * Mathf.Abs(Mathf.Sin(z * .05f + i * 2.1f))); }
            Vector3 heart = bloom.transform.position; float b = own + s * 8.5f, width = Mathf.Lerp(.5f, 4.6f, Mathf.Sin(s * Mathf.PI) ) * (1 - s * .55f);
            return Vector3.Lerp(Gate, heart + bloom.transform.forward * .3f, s) + new Vector3(Mathf.Cos(b), wave * .15f, Mathf.Sin(b)) * width;
        }
        void Lights(float t)
        {
            int leg = t < Enter ? 0 : t < Exit ? 1 : 2; float head, tail;
            if (leg == 0) { head = Mathf.Pow(Mathf.InverseLerp(.15f, Enter - .1f, t), 1.5f) * 1.05f; tail = Mathf.Max(0, head - .55f); }
            else if (leg == 1) { head = (RiftDepth(t) + 20) / BloomShapes.TunnelLength; tail = head - 34 / BloomShapes.TunnelLength; }
            else { head = Mathf.InverseLerp(Exit, Exit + 1.0f, t); tail = Mathf.InverseLerp(Exit + .95f, Shut + .3f, t); }
            bool alive = t < Shut + .3f && head > tail;
            for (int i = 0; i < Ribbons; i++)
            {
                var line = ribbons[i]; if (line == null) continue; line.enabled = alive; if (!alive) continue;
                float offset = (i * .37f % 1) * .06f; for (int p = 0; p < RibbonPoints; p++) points[p] = Leg(leg, i, Mathf.Clamp(Mathf.Lerp(tail, head - offset, p / (RibbonPoints - 1f)), 0, leg == 1 ? 1.2f : 1));
                line.SetPositions(points); line.widthMultiplier = (leg == 1 ? .30f : .24f) * (i == 0 ? 1.5f : 1);
            }
            ribbonLight.SetFloat("_Now", t); gateLight.SetFloat("_Now", t * 1.6f);
            if (tunnel != null)
            {
                bool rift = t > Enter - .4f && t < Exit + .1f; tunnel.gameObject.SetActive(rift);
                if (rift) { float z = RiftDepth(t); Vector3 a = tunnel.position + BloomShapes.Path(z + 19), b = tunnel.position + BloomShapes.Path(z + 6); rock.SetVector("_Head", a); rock.SetVector("_Tail", b); }
            }
            float open = Ease(.7f, 1.7f, t) * (1 - Ease(Exit + .9f, Exit + 1.5f, t)); gate.gameObject.SetActive(open > .001f && (t < Enter || t >= Exit)); gate.localScale = Vector3.one * 3.9f * Mathf.Max(.001f, open);
            float ring = Mathf.InverseLerp(Land, Land + .85f, t); landingRing.gameObject.SetActive(t >= Land && ring < 1); landingRing.localScale = Vector3.one * Mathf.Lerp(.6f, 11, 1 - Mathf.Pow(1 - ring, 3)); ringLight.SetFloat("_Strength", 1.4f * (1 - ring));
        }
        static float RiftDepth(float t) { float k = Mathf.InverseLerp(Enter, Exit, t); return Mathf.Lerp(3, BloomShapes.TunnelLength - 22, k * k * .35f + k * .65f); }

        // ------------------------------------------------------------------ the camera
        // Arc and Relay stand where the camera flies; they step out of the picture while the rift tells its story.
        void Cast(bool visible)
        {
            if (visible) { foreach (var r in hiddenCast) if (r != null) r.forceRenderingOff = false; hiddenCast.Clear(); return; }
            if (hiddenCast.Count > 0) return;
            foreach (var actor in new[] { brain.player, driver != null && driver.relay != null ? driver.relay.transform : null })
                if (actor != null) foreach (var r in actor.GetComponentsInChildren<Renderer>()) if (!r.forceRenderingOff) { r.forceRenderingOff = true; hiddenCast.Add(r); }
        }
        readonly List<Renderer> hiddenCast = new List<Renderer>();

        void Film(float t)
        {
            Cast(t < Enter - .8f || t >= Return);
            if (t >= Return) RestoreView(); shards.Lens(t >= Land && t < Return ? view.transform : null);    // not during the fast drop, or it would bat them across the vault
            Shot(t, out var at, out var look, out float field, out float roll); var turn = Quaternion.LookRotation(look - at) * Quaternion.Euler(0, 0, roll);
            if (t < .5f) { float k = Mathf.SmoothStep(0, 1, t / .5f); at = Vector3.Lerp(fromPosition, at, k); turn = Quaternion.Slerp(fromRotation, turn, k); field = Mathf.Lerp(fromField, field, k); }
            // The player's rig has already placed the camera this frame, so the last beat blends back onto it.
            if (t > Return) { float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Return, Length, t)); at = Vector3.Lerp(at, view.transform.position, k); turn = Quaternion.Slerp(turn, view.transform.rotation, k); field = Mathf.Lerp(field, view.fieldOfView, k); }
            view.transform.SetPositionAndRotation(at, turn); view.fieldOfView = field;
        }
        /// <summary>Position, focus, field of view and roll of the scene camera at time t.</summary>
        public void Shot(float t, out Vector3 at, out Vector3 look, out float field, out float roll)
        {
            roll = 0; Vector3 ahead = Flat(brain.transform.forward), right = Vector3.Cross(Vector3.up, ahead), chest = stand + Vector3.up * 1.9f;
            Vector3 side = Vector3.Cross(Vector3.up, heading);
            if (t < Enter)
            {
                float k = Ease(0, Climb, t); at = Clear(chest, stand + ahead * Mathf.Lerp(5.6f, 4.9f, k) + right * Mathf.Lerp(2.3f, 1.2f, k) + Vector3.up * Mathf.Lerp(.8f, 1.2f, k)); look = chest + Vector3.up * .3f * k; field = 50;
                float up = Mathf.InverseLerp(Climb - .35f, Enter, t); if (up <= 0) return;
                float rise = up * up * (3 - 2 * up), dive = up * up * up; at = Vector3.Lerp(at, Gate - Vector3.up * .6f, Mathf.Lerp(rise * .35f, 1, dive)); look = Vector3.Lerp(look, Gate + Vector3.up * 3, Mathf.SmoothStep(0, 1, Mathf.Min(1, up * 1.7f))) + ahead * .05f; field = Mathf.Lerp(50, 82, dive); roll = 28 * dive;
                // Around the sleeping flower, not through it.
                at += Flat(Vector3.Cross(Vector3.up, stand - centre) + right * .01f) * 7.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(up * 1.02f)) * (1 - dive * .3f); return;
            }
            if (t < Exit)
            {
                float z = RiftDepth(t), k = Mathf.InverseLerp(Enter, Exit, t); at = tunnel.position + BloomShapes.Path(z) - Vector3.up * .5f; look = tunnel.position + BloomShapes.Path(z + 13); field = Mathf.Lerp(84, 72, Mathf.Sin(k * Mathf.PI)); roll = Mathf.Sin(k * 5.5f) * 15; return;
            }
            Vector3 bud = BudBase + Vector3.up * 1.7f;
            if (t < Burst)
            {
                float k = 1 - Mathf.Pow(1 - Mathf.InverseLerp(Exit, Shut, t), 3), push = Ease(Shut, Burst, t);
                Vector3 high = centre + Vector3.up * 12.5f + heading * 5, wide = Clear(bud, centre + heading * 11.2f + side * 3.4f + Vector3.up * 2.3f), close = Clear(bud, centre + heading * 8.0f + side * 1.6f + Vector3.up * 2.9f);
                at = Vector3.Lerp(Vector3.Lerp(high, wide, k), close, push); look = Vector3.Lerp(centre + new Vector3(0, 7.6f, 3), bud, Ease(Exit + .2f, Shut, t)); field = Mathf.Lerp(Mathf.Lerp(80, 62, k), 54, push); return;
            }
            Vector3 ahead2 = ahead; float open = Free(stand + Vector3.up * 1.4f, ahead2); if (open < 4.5f) ahead2 = Flat(centre - stand);
            Vector3 landing = Clear(chest, stand + ahead2 * 6.0f + Vector3.Cross(Vector3.up, ahead2) * 1.9f + Vector3.up * .75f), hero = Clear(chest, stand + ahead2 * 4.7f - Vector3.Cross(Vector3.up, ahead2) * .9f + Vector3.up * .95f);
            if (t < Drop)
            {
                float k = Mathf.InverseLerp(Burst, Drop, t); at = Clear(bud, centre + heading * Mathf.Lerp(7.4f, 8.8f, k) - side * Mathf.Lerp(1.2f, 2.4f, k) + Vector3.up * Mathf.Lerp(1.7f, 1.3f, k)); look = bud + Vector3.up * Mathf.Lerp(.1f, .6f, k); field = Mathf.Lerp(66, 56, 1 - Mathf.Pow(1 - k, 3)); roll = -3; return;
            }
            float cut = Ease(Drop, Land, t), slow = Mathf.InverseLerp(Land, Return, t); slow = 1 - (1 - slow) * (1 - slow);
            Vector3 before = Clear(bud, centre + heading * 8.8f - side * 2.4f + Vector3.up * 1.3f);
            at = Vector3.Lerp(Vector3.Lerp(before, landing, cut), hero, slow); look = Vector3.Lerp(body.position + Vector3.up * 1.9f, chest + Vector3.up * .15f, slow); field = Mathf.Lerp(56, 47, slow); roll = Mathf.Lerp(-3, 0, cut);
        }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; }
        static float Free(Vector3 from, Vector3 way) => Physics.SphereCast(from, .3f, way, out var hit, 7, ~(1 << 8), QueryTriggerInteraction.Ignore) ? hit.distance : 7;
        /// <summary>Pulls the camera in front of scenery that would stand between it and its subject.</summary>
        static Vector3 Clear(Vector3 focus, Vector3 at)
        {
            Vector3 way = at - focus; float distance = way.magnitude; if (distance < .1f) return at; way /= distance;
            return Physics.SphereCast(focus, .22f, way, out var hit, distance, ~(1 << 8), QueryTriggerInteraction.Ignore) ? focus + way * Mathf.Max(2, hit.distance - .25f) : at;
        }

        // ------------------------------------------------------------------ building
        Material rock;
        Transform Sheet(string name, Transform parent, Material material) { var go = new GameObject(name); go.transform.SetParent(parent, false); CrystalBloom.Dress(go, BloomShapes.Quad, material); return go.transform; }
        Material Glow(float mode, Color core, Color halo) { var m = new Material(glow) { hideFlags = HideFlags.DontSave }; m.SetFloat("_Mode", mode); m.SetColor("_Core", core); m.SetColor("_Halo", halo); return m; }
        void BuildEffects()
        {
            effects = new GameObject("Bloom scene effects").transform; effects.position = centre;
            ribbonLight = Glow(0, new Color(4.6f, 2.7f, .95f), new Color(1.5f, .6f, .75f)); gateLight = Glow(1, new Color(3.2f, 2.3f, 1.6f), new Color(.75f, .25f, 1.7f)); ringLight = Glow(2, new Color(3.6f, 2.6f, 1.5f), new Color(1.1f, .5f, 1.3f));
            for (int i = 0; i < Ribbons; i++)
            {
                var line = new GameObject("Ribbon " + i).AddComponent<LineRenderer>(); line.transform.SetParent(effects, false); line.useWorldSpace = true; line.positionCount = RibbonPoints; line.sharedMaterial = ribbonLight; line.textureMode = LineTextureMode.Stretch; line.alignment = LineAlignment.View; line.numCapVertices = 2;
                line.widthCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(.35f, .55f), new Keyframe(.93f, 1), new Keyframe(1, .25f)); line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
                var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(.75f, .45f, 1), 0), new GradientColorKey(Color.white, .7f), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.8f, .4f), new GradientAlphaKey(1, 1) }); line.colorGradient = g; ribbons[i] = line; line.enabled = false;
            }
            gate = Sheet("Rift gate", effects, gateLight); gate.position = Gate; gate.rotation = Quaternion.LookRotation(Vector3.up);
            landingRing = Sheet("Landing ring", effects, ringLight); landingRing.position = stand + Vector3.up * .07f; landingRing.rotation = Quaternion.LookRotation(Vector3.up);

            // The rift lies far below the level, where nothing else is drawn.
            tunnel = new GameObject("Rift").transform; tunnel.SetParent(effects, false); tunnel.position = centre + Vector3.down * 700; if (tunnelMesh == null) tunnelMesh = BloomShapes.Tunnel(); rock = new Material(tunnelRock) { hideFlags = HideFlags.DontSave };
            var shell = new GameObject("Rift rock"); shell.transform.SetParent(tunnel, false); CrystalBloom.Dress(shell, tunnelMesh, rock);
            spikeMaterial = new Material(crystal) { hideFlags = HideFlags.DontSave }; spikeMaterial.SetFloat("_Wake", .5f); spikeMaterial.SetFloat("_Clear", .1f); spikeMaterial.SetColor("_Glow", new Color(1.1f, .35f, 1.9f));
            var cuts = RiftCuts();
            for (int i = 0; i < RiftCrystals * 2; i++)
            {
                var c = cuts.Next(); spikes.Add(c.piece.mesh); var go = new GameObject("Rift crystal"); go.transform.SetParent(tunnel, false); go.transform.localPosition = c.root;
                go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (c.inward + c.lean * .55f).normalized); CrystalBloom.Dress(go, c.piece.mesh, spikeMaterial);
            }
            riftCuts = null;
            farGate = Sheet("Far gate", tunnel, gateLight); farGate.localPosition = BloomShapes.Path(BloomShapes.TunnelLength - 4); farGate.localRotation = Quaternion.LookRotation(BloomShapes.Along(BloomShapes.TunnelLength - 4)); farGate.localScale = Vector3.one * 8.5f; tunnel.gameObject.SetActive(false);

            if (attacks != null && attacks.sparkMaterial != null) sparks = Spray("Bloom sparks", attacks.sparkMaterial, ParticleSystemRenderMode.Stretch, new Vector2(.5f, 1.5f), new Vector2(3, 17), new Vector2(.03f, .10f), new Color(1, .82f, .55f), .35f, .9f);
            if (attacks != null && attacks.smokeMaterial != null) dust = Spray("Landing dust", attacks.smokeMaterial, ParticleSystemRenderMode.Billboard, new Vector2(.9f, 1.9f), new Vector2(1.5f, 6.5f), new Vector2(.7f, 1.7f), new Color(.42f, .36f, .5f, .34f), -.02f, .35f);
            var lamp = new GameObject("Reveal light"); lamp.transform.SetParent(effects, false); revealLight = lamp.AddComponent<Light>(); revealLight.type = LightType.Point; revealLight.range = 11; revealLight.color = new Color(1, .84f, .64f); revealLight.shadows = LightShadows.None; revealLight.intensity = 0;

            var stack = VolumeManager.instance.stack; restExposure = stack != null ? stack.GetComponent<ColorAdjustments>().postExposure.value : 0; restShine = stack != null ? stack.GetComponent<Bloom>().intensity.value : 1;
            profile = ScriptableObject.CreateInstance<VolumeProfile>(); profile.hideFlags = HideFlags.DontSave; grade = profile.Add<ColorAdjustments>(); grade.postExposure.Override(restExposure); grade.colorFilter.Override(new Color(1, .97f, .93f)); shine = profile.Add<Bloom>(); shine.intensity.Override(restShine); split = profile.Add<ChromaticAberration>(); split.intensity.Override(0); lens = profile.Add<LensDistortion>(); lens.intensity.Override(0);
            volume = effects.gameObject.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 60; volume.sharedProfile = profile;
        }
        Material spikeMaterial;
        ParticleSystem Spray(string name, Material material, ParticleSystemRenderMode mode, Vector2 life, Vector2 speed, Vector2 size, Color colour, float gravity, float radius)
        {
            var go = new GameObject(name); go.transform.SetParent(effects, false); var p = go.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main; main.useUnscaledTime = true; main.loop = false; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 500; main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y); main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y); main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y); main.startColor = colour; main.gravityModifier = gravity; main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            var emission = p.emission; emission.enabled = false; var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = radius;
            var fade = p.colorOverLifetime; fade.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); fade.color = g;
            var drag = p.limitVelocityOverLifetime; drag.enabled = true; drag.dampen = .10f; drag.limit = 1.2f;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.renderMode = mode; r.sharedMaterial = material; if (mode == ParticleSystemRenderMode.Stretch) { r.velocityScale = .05f; r.lengthScale = 1.4f; }
            p.Play(); return p;
        }
        void ClearEffects(bool slowly = false)
        {
            var meshes = new List<Mesh>(spikes) { tunnelMesh }; spikes.Clear(); tunnelMesh = null;
            if (slowly && effects != null) SlowRemoval.Of(effects.gameObject, meshes);
            else { if (effects != null) Destroy(effects.gameObject); foreach (var m in meshes) if (m != null) Destroy(m); }
            effects = null;
            foreach (var m in new[] { ribbonLight, gateLight, ringLight, rock, spikeMaterial }) if (m != null) Destroy(m); if (profile != null) Destroy(profile); grade = null;
        }

        void OnDisable() { Cast(true); if (ownsTime) { Time.timeScale = 1; ownsTime = false; } Playing = false; }
        void OnDestroy()
        {
            if (riftCuts != null) riftCuts.Drop(c => Destroy(c.piece.mesh)); if (formCuts != null) formCuts.Drop(c => Destroy(c.piece.mesh));
            ClearEffects(); if (bloom != null) Destroy(bloom.gameObject); if (form != null) Destroy(form.gameObject); if (shards != null) Destroy(shards.gameObject);
        }
    }
}
