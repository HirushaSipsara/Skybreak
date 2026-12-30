using System.Collections.Generic;
using UnityEngine;
using Skybreak.AI;
using Skybreak.AI.RiftWarden;
using Skybreak.Player;

namespace Skybreak.Presentation
{
    /// <summary>
    /// Plays every sound of the mission: a pool of voices in the world, a few flat voices for Arc and the interface, and the
    /// music. Walls between a sound and the listener dull it. Created at run time; the scene stores nothing.
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }
        /// <summary>Set to false before a mission loads to hear the earlier sounds instead.</summary>
        public static bool Enabled = true;

        const int WorldVoices = 26, FlatVoices = 10, InterfaceVoices = 8;
        /// <summary>Loudness against distance: 1 = the voice's reach. Falls quickly at first and reaches true silence.</summary>
        static readonly AnimationCurve Falloff = new AnimationCurve(new Keyframe(0, 1, 0, -.6f), new Keyframe(.12f, .82f, -2.1f, -2.1f), new Keyframe(.4f, .33f, -1.05f, -1.05f), new Keyframe(.75f, .07f, -.32f, -.32f), new Keyframe(1, 0, -.12f, 0));

        public sealed class Voice { public AudioSource source; public AudioLowPassFilter dull; public Transform follow; public Vector3 offset; public float began; }
        readonly List<Voice> world = new List<Voice>();
        readonly List<AudioSource> flat = new List<AudioSource>(), face = new List<AudioSource>();
        AudioSource menuMusic, vaultMusic, combatMusic;
        AudioListener ears;
        RiftWardenBrain boss;
        float threatUntil = -1, combat, hush = 1;
        int flatNext, faceNext;
        readonly Dictionary<string, int> played = new Dictionary<string, int>();

        /// <summary>How often each family has played in this mission; used by the checks.</summary>
        public IReadOnlyDictionary<string, int> Played => played;
        public float CombatMusic => combat;

        public static void Install()
        {
            if (!Enabled || Instance != null) return;
            var host = new GameObject("Skybreak sound");
            host.AddComponent<GameAudio>(); host.AddComponent<MissionSound>(); host.AddComponent<WorldSound>();
        }

        /// <summary>The world is moving: not in a menu, the introduction or a pause.</summary>
        public static bool WorldLive
        {
            get { var m = MissionFlowController.Instance; return m == null || m.State == MissionState.Playing || m.State == MissionState.Ending; }
        }
        public static Vector3 Ears => Instance != null && Instance.Listener != null ? Instance.Listener.transform.position : Vector3.zero;
        AudioListener Listener { get { if (ears == null || !ears.isActiveAndEnabled) { ears = FindAnyObjectByType<AudioListener>(); if (ears != null && ears.GetComponent<MixLimiter>() == null) ears.gameObject.AddComponent<MixLimiter>(); } return ears; } }

        void Awake()
        {
            Instance = this;
            for (int i = 0; i < WorldVoices; i++)
            {
                var host = new GameObject("Voice " + i); host.transform.SetParent(transform, false);
                var voice = new Voice { source = host.AddComponent<AudioSource>(), dull = host.AddComponent<AudioLowPassFilter>() };
                Spatial(voice.source, 25); voice.dull.enabled = false; world.Add(voice);
            }
            for (int i = 0; i < FlatVoices; i++) flat.Add(Flat("Arc " + i, 60, false));
            for (int i = 0; i < InterfaceVoices; i++) face.Add(Flat("Interface " + i, 20, true));
            menuMusic = Music("music_menu"); vaultMusic = Music("music_vault"); combatMusic = Music("music_combat");
            menuMusic.Play();
            var cave = new GameObject("Vault acoustics").AddComponent<AudioReverbZone>(); cave.transform.SetParent(transform, false);
            // The recordings carry their own short room; this adds the size of the cavern around them.
            cave.minDistance = 400; cave.maxDistance = 500; cave.reverbPreset = AudioReverbPreset.User;
            cave.room = -1500; cave.roomHF = -900; cave.decayTime = 1.9f; cave.decayHFRatio = .55f; cave.reflections = -1400; cave.reflectionsDelay = .02f; cave.reverb = -500; cave.reverbDelay = .03f; cave.diffusion = 100; cave.density = 100;
        }
        void OnEnable() { Instance = this; CombatAudio.Route = Route; }
        void OnDisable() { if (Instance == this) { Instance = null; CombatAudio.Route = null; } }

        void Start()
        {
            boss = FindAnyObjectByType<RiftWardenBrain>(FindObjectsInactive.Include);
            var old = boss != null ? boss.GetComponent<RiftBossAudio>() : null; if (old == null) return;
            // The boss keeps its own timing code; it only receives new recordings.
            Replace(ref old.introHum, "boss_awaken"); Replace(ref old.introRoar, "boss_roar"); Replace(ref old.slamBoom, "boss_slam"); Replace(ref old.deathShatter, "crystal_shatter");
            var hits = SoundLibrary.All("crystal_hit"); if (hits.Length > 0) old.crystalHits = hits;
            var before = new[] { old.musicStage1, old.musicStage2, old.musicStage3 };
            Replace(ref old.musicStage1, "music_boss_1"); Replace(ref old.musicStage2, "music_boss_2"); Replace(ref old.musicStage3, "music_boss_3");
            var after = new[] { old.musicStage1, old.musicStage2, old.musicStage3 };
            foreach (var source in old.GetComponentsInChildren<AudioSource>(true))
                for (int i = 0; i < 3; i++) if (source.loop && source.clip != null && source.clip == before[i]) { source.clip = after[i]; source.bypassReverbZones = true; break; }
        }
        static void Replace(ref AudioClip slot, string name) { var clip = SoundLibrary.Get(name); if (clip != null) slot = clip; }

        AudioSource Flat(string name, int priority, bool throughPause)
        {
            var host = new GameObject(name); host.transform.SetParent(transform, false); var source = host.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0; source.priority = priority; source.ignoreListenerPause = throughPause; source.bypassReverbZones = throughPause; source.dopplerLevel = 0; return source;
        }
        AudioSource Music(string name)
        {
            var source = Flat("Music / " + name, 0, false); source.bypassReverbZones = true; source.loop = true; source.volume = 0; source.clip = SoundLibrary.Get(name); return source;
        }
        public static void Spatial(AudioSource source, float reach)
        {
            source.playOnAwake = false; source.spatialBlend = 1; source.dopplerLevel = 0; source.spread = 35; source.priority = 128; source.minDistance = 1; source.maxDistance = reach;
            source.rolloffMode = AudioRolloffMode.Custom; source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Falloff);
        }

        void Count(string name) { played.TryGetValue(name, out int n); played[name] = n + 1; }

        /// <summary>A sound somewhere in the world. <paramref name="reach"/> is the distance where it becomes silent.</summary>
        public static Voice At(string name, Vector3 position, float volume = 1, float reach = 25, float wobble = .06f, Transform owner = null, bool attach = false, int priority = 128)
        {
            var audio = Instance; if (audio == null || volume <= .005f) return null;
            var clip = SoundLibrary.Get(name); if (clip == null) return null;
            if ((position - Ears).sqrMagnitude > reach * reach) return null;
            Voice voice = null; float oldest = float.MaxValue;
            foreach (var v in audio.world)
            {
                if (!v.source.isPlaying) { voice = v; break; }
                float worth = v.began + (128 - v.source.priority) * .1f; if (worth < oldest) { oldest = worth; voice = v; }
            }
            voice.source.Stop(); voice.source.transform.position = position; voice.follow = attach ? owner : null; voice.offset = attach && owner != null ? position - owner.position : Vector3.zero;
            bool blocked = Blocked(position, owner); voice.dull.enabled = blocked; voice.dull.cutoffFrequency = 1300;
            voice.source.clip = clip; voice.source.maxDistance = reach; voice.source.priority = priority; voice.source.volume = Mathf.Clamp01(volume * (blocked ? .6f : 1)) * Random.Range(.9f, 1); voice.source.pitch = 1 + Random.Range(-wobble, wobble);
            voice.source.Play(); voice.began = Time.unscaledTime; audio.Count(name); return voice;
        }
        /// <summary>A sound of Arc: close to the ear, but still in the cave.</summary>
        public static AudioSource Near(string name, float volume = 1, float wobble = .04f, float pan = 0)
        {
            var audio = Instance; var clip = audio != null ? SoundLibrary.Get(name) : null; if (clip == null) return null;
            var source = audio.flat[audio.flatNext++ % audio.flat.Count]; Launch(source, clip, volume, wobble, pan); audio.Count(name); return source;
        }
        /// <summary>Interface sound: dry, and it still plays while the game is paused.</summary>
        public static AudioSource Face(string name, float volume = 1, float wobble = 0)
        {
            var audio = Instance; var clip = audio != null ? SoundLibrary.Get(name) : null; if (clip == null) return null;
            var source = audio.face[audio.faceNext++ % audio.face.Count]; Launch(source, clip, volume, wobble, 0); audio.Count(name); return source;
        }
        static void Launch(AudioSource source, AudioClip clip, float volume, float wobble, float pan)
        {
            source.Stop(); source.clip = clip; source.volume = Mathf.Clamp01(volume); source.pitch = 1 + Random.Range(-wobble, wobble); source.panStereo = pan; source.Play();
        }
        /// <summary>Solid scenery between the ears and a sound. Actors (layer 8) never count.</summary>
        public static bool Blocked(Vector3 position, Transform owner)
        {
            Vector3 from = Ears, delta = position - from; float distance = delta.magnitude; if (distance < 1.2f) return false;
            return Physics.Raycast(from, delta / distance, out var hit, distance - .7f, ~(1 << 8), QueryTriggerInteraction.Ignore) && (owner == null || !hit.transform.IsChildOf(owner));
        }

        /// <summary>Something dangerous happened: the drums join for a while.</summary>
        public static void Threat(float seconds) { if (Instance != null) Instance.threatUntil = Mathf.Max(Instance.threatUntil, Time.time + seconds); }
        /// <summary>Lets a big moment breathe by dipping the music.</summary>
        public static void Hush(float to) { if (Instance != null) Instance.hush = Mathf.Min(Instance.hush, to); }

        // Old one-shot calls inside the agents keep their timing and play the new recordings.
        bool Route(CombatAudio from, CombatSound sound, float gain)
        {
            Vector3 position = from.transform.position + Vector3.up * 1.4f;
            if (from.playerForeground)
            {
                switch (sound)
                {
                    case CombatSound.PlayerShot: Near("rifle", .95f, .025f); Hush(.8f); return true;
                    case CombatSound.Hit: Near("arc_hurt", .8f); return true;
                    case CombatSound.Jump: Near("arc_jump", .8f); return true;
                    case CombatSound.DoubleJump: Near("arc_boost", .7f); return true;
                    case CombatSound.Land: return true;   // MissionSound plays this one, scaled by the fall speed
                }
                return false;
            }
            switch (sound)
            {
                case CombatSound.Heal: At("relay_heal", position, 1, 30, .01f, from.transform, true, 60); return true;
                case CombatSound.CannonShot: At("boss_cannon", position + Vector3.up, 1, 60, .04f, from.transform, false, 40); Hush(.6f); return true;
                case CombatSound.Slash: At("boss_slash", position, 1, 45, .05f, from.transform, true, 40); return true;
                case CombatSound.Teleport: At("boss_teleport_2", position, 1, 55, .03f, from.transform, false, 40); return true;
                case CombatSound.ArmBreak: At("boss_armbreak", position, 1, 70, 0, from.transform, false, 20); Hush(.35f); return true;
                case CombatSound.CoreOpen: At("boss_core", position, 1, 70, 0, from.transform, false, 20); return true;
                case CombatSound.Defeat: At("boss_down", position, 1, 80, 0, from.transform, false, 10); Hush(.15f); return true;
                case CombatSound.Hit: At("metal_hurt", position, .7f, 40, .06f, from.transform); return true;
            }
            return false;
        }

        void Update()
        {
            foreach (var v in world) if (v.follow != null && v.source.isPlaying) v.source.transform.position = v.follow.position + v.offset;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f); var mission = MissionFlowController.Instance; var state = mission != null ? mission.State : MissionState.Playing;
            bool menu = state == MissionState.MainMenu || state == MissionState.Introduction || state == MissionState.Initializing || state == MissionState.Controls;
            bool fightsBoss = boss != null && boss.Action != RiftAction.Dormant && !boss.Defeated || mission != null && mission.BossIntroPlaying;
            bool play = state == MissionState.Playing && !fightsBoss;
            hush = Mathf.MoveTowards(hush, 1, dt * .45f);
            combat = Mathf.MoveTowards(combat, play && Time.time < threatUntil ? 1 : 0, dt / (Time.time < threatUntil ? 1.4f : 5));
            if (play && !vaultMusic.isPlaying && !AudioListener.pause)
            {
                // Both layers start on the same sample, so the drums always land on the bed's beat.
                double at = AudioSettings.dspTime + .15; vaultMusic.PlayScheduled(at); combatMusic.PlayScheduled(at);
            }
            Fade(menuMusic, menu ? .75f : 0, dt / 2.5f);
            Fade(vaultMusic, play ? .60f * hush : 0, dt / 2.5f);
            combatMusic.volume = Mathf.Min(combat, vaultMusic.volume > .01f ? 1 : 0) * .55f * hush;
            if (menu && !menuMusic.isPlaying) menuMusic.Play();
            _ = Listener;
        }
        static void Fade(AudioSource source, float to, float step) => source.volume = Mathf.MoveTowards(source.volume, to, step);
    }
}
