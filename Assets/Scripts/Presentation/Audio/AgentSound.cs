using System;
using UnityEngine;
using Skybreak.AI.Disruptor;
using Skybreak.AI.Relay;
using Skybreak.AI.RiftWarden;
using Skybreak.AI.SawanIS.VaultHound;
using Skybreak.Combat;
using Skybreak.Warden;

namespace Skybreak.Presentation
{
    /// <summary>
    /// The voice of one agent. It reads the agent's public state and events and never writes to them, so perception, planning
    /// and combat behave exactly as before; nothing here emits a noise the wardens could hear.
    /// </summary>
    public sealed class AgentSound : MonoBehaviour
    {
        DisruptorBrain disruptor; VaultHoundBrain hound; RiftWardenBrain boss; RelayBrain relay; WardenBrain warden;
        DamageSink body; AgentMotion motion; HoverMotion hover;
        AudioSource hum; AudioLowPassFilter humDull; float humVolume, humPitch = 1, humClear = 1, checkAt;
        GameAudio.Voice charge;
        float health, talkAt, alertAt = -99, hurtAt = -99, seenAt = -99; bool alive, saw, winding, ready;
        HoundState houndState; RiftAction bossAction; RelayAction relayAction; int relayAttacks; bool wasMoving;

        Vector3 Chest => body != null ? body.AimPoint : transform.position + Vector3.up;

        void Start()
        {
            disruptor = GetComponent<DisruptorBrain>(); hound = GetComponent<VaultHoundBrain>(); boss = GetComponent<RiftWardenBrain>(); relay = GetComponent<RelayBrain>(); warden = GetComponent<WardenBrain>();
            body = GetComponent<DamageSink>(); motion = GetComponent<AgentMotion>(); hover = GetComponent<HoverMotion>();
            if (motion != null) motion.Footfall += Step;
            if (disruptor != null) { disruptor.PulseCharging += Charging; disruptor.PulseReleased += Released; disruptor.PulseStaggered += Staggered; }
            if (warden != null) { warden.Fired += Fired; Hum("warden_hum", .8f, 15); }
            if (relay != null) { relayAttacks = relay.AttacksApplied; relayAction = relay.Action; Hum("relay_hover", .5f, 13); }
            if (hound != null) houndState = hound.CurrentState;
            if (boss != null) bossAction = boss.Action;
            health = body != null ? body.Health : 0; alive = body == null || body.Alive; talkAt = Time.time + UnityEngine.Random.Range(3f, 9f); ready = true;
        }
        void OnDestroy()
        {
            if (motion != null) motion.Footfall -= Step;
            if (disruptor != null) { disruptor.PulseCharging -= Charging; disruptor.PulseReleased -= Released; disruptor.PulseStaggered -= Staggered; }
            if (warden != null) warden.Fired -= Fired;
        }
        void OnDisable() { if (hum != null) hum.Stop(); }
        void OnEnable() { if (ready && hum != null) hum.Play(); }

        void Hum(string name, float volume, float reach)
        {
            var clip = SoundLibrary.Get(name); if (clip == null) return;
            var host = new GameObject("Hum"); host.transform.SetParent(transform, false); host.transform.position = Chest;
            hum = host.AddComponent<AudioSource>(); humDull = host.AddComponent<AudioLowPassFilter>(); GameAudio.Spatial(hum, reach); hum.priority = 150;
            hum.clip = clip; hum.loop = true; hum.volume = 0; humVolume = volume; hum.Play(); hum.time = UnityEngine.Random.Range(0, clip.length * .9f);
        }

        // ------------------------------------------------------------ feet
        void Step(int leg, float strength, Vector3 position)
        {
            if (!GameAudio.WorldLive || !alive) return;
            float speed = motion.Gait != null ? motion.Gait.Speed : 1;
            if (hound != null) GameAudio.At("hound_step", position, Mathf.Lerp(.5f, 1, strength), 20, .1f, transform, false, 160);
            else if (disruptor != null)
            {
                GameAudio.At("disruptor_step", position, Mathf.Lerp(.55f, .95f, strength), 26, .06f, transform, false, 130);
                if (!wasMoving && speed > .4f) GameAudio.At("disruptor_servo", Chest, .8f, 18, .1f, transform, true, 170);
            }
            else if (boss != null) GameAudio.At("boss_step", position, Mathf.Lerp(.6f, 1, strength), 55, .05f, transform, false, 70);
            wasMoving = speed > .4f;
        }

        // ------------------------------------------------------------ Disruptor
        void Charging(DisruptorBrain b)
        {
            GameAudio.Threat(8); charge = GameAudio.At("disruptor_charge", Chest, 1, 32, 0, transform, true, 60);
            // Stretch the rise so that it peaks exactly at the release the learner has chosen.
            if (charge != null) charge.source.pitch = Mathf.Clamp(charge.source.clip.length / Mathf.Max(.2f, b.ChargeSeconds), .6f, 2.2f);
        }
        void StopCharge() { if (charge != null && charge.follow == transform && charge.source.isPlaying && charge.source.clip != null && charge.source.clip.name.StartsWith("disruptor_charge")) charge.source.Stop(); charge = null; }
        void Released(DisruptorBrain b) { StopCharge(); GameAudio.At("disruptor_pulse", Chest, 1, 42, .04f, transform, false, 40); GameAudio.Hush(.6f); }
        void Staggered(DisruptorBrain b) { StopCharge(); GameAudio.At("relay_hurt", Chest, 1, 25, .05f, transform); GameAudio.At("metal_hurt", Chest, 1, 28, .05f, transform); }

        // ------------------------------------------------------------ Crystal warden
        void Fired(Vector3 from, Vector3 to) { StopWarden(); GameAudio.Threat(8); GameAudio.At("warden_shot", from, 1, 40, .04f, transform, false, 60); }
        void StopWarden() { if (charge != null && charge.source.isPlaying && charge.follow == transform) charge.source.Stop(); charge = null; }

        void Update()
        {
            if (!ready) return;
            if (hum != null) UpdateHum();
            if (!GameAudio.WorldLive || Time.timeScale <= 0) return;
            float now = Time.time; bool nowAlive = body == null || body.Alive;
            if (body != null)
            {
                float current = body.Health;
                if (current < health - .01f && nowAlive && now - hurtAt > .16f) { hurtAt = now; Pain(); }
                if (alive && !nowAlive) Fall();
                health = current;
            }
            alive = nowAlive; if (!alive) return;
            if (disruptor != null) Notice(disruptor.Senses != null && disruptor.Senses.Visible, "disruptor_alert", 7);
            else if (warden != null)
            {
                Notice(warden.Senses != null && warden.Senses.Visible, "warden_alert", 7);
                if (warden.WindingUp && !winding) charge = GameAudio.At("warden_charge", Chest, .9f, 30, .02f, transform, true, 70);
                winding = warden.WindingUp;
            }
            else if (hound != null) Hound(now);
            else if (relay != null) Relay(now);
            else if (boss != null) Boss();
        }
        void Notice(bool sees, string call, float again)
        {
            float now = Time.time;
            if (sees) { if (!saw && now - seenAt > again) { GameAudio.At(call, Chest, .9f, 34, .03f, transform, true, 80); GameAudio.Threat(6); } seenAt = now; }
            saw = sees;
        }
        void Pain()
        {
            if (hound != null) GameAudio.At("hound_hurt", Chest, .9f, 28, .08f, transform, true, 100);
            else if (disruptor != null) GameAudio.At("metal_hurt", Chest, .9f, 30, .06f, transform, false, 100);
            else if (warden != null) GameAudio.At("crystal_hit", Chest, 1, 32, .06f, transform, false, 100);
            else if (relay != null) GameAudio.At("relay_hurt", Chest, .9f, 30, .04f, transform, true, 90);
        }
        void Fall()
        {
            StopCharge();
            if (hound != null) GameAudio.At("hound_down", Chest, 1, 36, .04f, transform, false, 50);
            else if (disruptor != null) GameAudio.At("disruptor_down", Chest, 1, 40, .03f, transform, false, 50);
            else if (warden != null) GameAudio.At("crystal_shatter", Chest, .85f, 40, .05f, transform, false, 50);
            else if (relay != null) GameAudio.At("disruptor_down", Chest, .7f, 34, .02f, transform, false, 50);
        }

        // ------------------------------------------------------------ Vault hound
        void Hound(float now)
        {
            var state = hound.CurrentState;
            if (state != houndState)
            {
                bool hunts = state == HoundState.DirectPursue || state == HoundState.FlankPursue, hunted = houndState == HoundState.DirectPursue || houndState == HoundState.FlankPursue;
                if (state == HoundState.Attack) { GameAudio.At("hound_lunge", Chest, 1, 32, .05f, transform, true, 60); talkAt = now + UnityEngine.Random.Range(2f, 4f); }
                else if ((hunts && !hunted || state == HoundState.Deploying) && now - alertAt > 2.5f) { alertAt = now; GameAudio.At("hound_bark", Chest, 1, 38, .08f, transform, true, 80); talkAt = now + UnityEngine.Random.Range(1.6f, 4f); }
                houndState = state;
            }
            if (state != HoundState.Chambered && state != HoundState.Dead) GameAudio.Threat(3);
            if (now < talkAt) return;
            // Locked up, they are only a rumble behind the gate.
            bool locked = state == HoundState.Chambered; talkAt = now + (locked ? UnityEngine.Random.Range(9f, 18f) : UnityEngine.Random.Range(2.6f, 5.5f));
            GameAudio.At(!locked && UnityEngine.Random.value < .35f ? "hound_bark" : "hound_growl", Chest, locked ? .7f : .95f, 24, .08f, transform, true, 120);
        }

        // ------------------------------------------------------------ Relay
        void Relay(float now)
        {
            if (relay.AttacksApplied > relayAttacks) GameAudio.At("relay_shot", Chest, 1, 32, .05f, transform, true, 80);
            relayAttacks = relay.AttacksApplied;
            if (relay.Action != relayAction)
            {
                relayAction = relay.Action;
                if (relayAction == RelayAction.Defend && now - alertAt > 6) { alertAt = now; talkAt = now + 6; GameAudio.At("relay_alert", Chest, .9f, 26, .02f, transform, true, 90); }
            }
            if (now < talkAt) return;
            talkAt = now + UnityEngine.Random.Range(11f, 24f); GameAudio.At("relay_chirp", Chest, .8f, 18, .03f, transform, true, 140);
        }

        // ------------------------------------------------------------ Rift Warden (its own code times the rest)
        void Boss()
        {
            if (boss.Action == bossAction) return;
            bossAction = boss.Action;
            if (bossAction == RiftAction.DoubleTeleport || bossAction == RiftAction.CoreTeleport) GameAudio.At("boss_teleport_1", Chest, .9f, 50, .02f, transform, true, 50);
        }

        void UpdateHum()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            if (Time.unscaledTime >= checkAt)
            {
                checkAt = Time.unscaledTime + .3f; bool near = (hum.transform.position - GameAudio.Ears).sqrMagnitude < hum.maxDistance * hum.maxDistance;
                humClear = near && GameAudio.Blocked(hum.transform.position, transform) ? 0 : 1;
            }
            float effort = hover != null ? Mathf.Clamp01(hover.Speed / 5 + hover.LocalAcceleration.magnitude * .02f) : 0, power = warden != null && warden.WindingUp ? .35f : 0;
            humPitch = Mathf.Lerp(humPitch, 1 + effort * .16f + power, 1 - Mathf.Exp(-5 * dt)); hum.pitch = humPitch;
            bool on = body == null || body.Alive;
            hum.volume = Mathf.MoveTowards(hum.volume, on ? humVolume * (.75f + .25f * effort + power) * (humClear > .5f ? 1 : .55f) : 0, dt * 1.5f);
            humDull.cutoffFrequency = Mathf.Lerp(humDull.cutoffFrequency, humClear > .5f ? 15000 : 900, 1 - Mathf.Exp(-6 * dt));
        }

        public static void Install()
        {
            Add<DisruptorBrain>(); Add<VaultHoundBrain>(); Add<RiftWardenBrain>(); Add<RelayBrain>(); Add<WardenBrain>();
        }
        static void Add<T>() where T : MonoBehaviour
        {
            foreach (var brain in FindObjectsByType<T>(FindObjectsInactive.Include)) if (brain.GetComponent<AgentSound>() == null) brain.gameObject.AddComponent<AgentSound>();
        }
    }
}
