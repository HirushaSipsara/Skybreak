using System.Collections.Generic;
using UnityEngine;
using Skybreak.AI.SawanIS.VaultHound;
using Skybreak.Combat;
using Skybreak.LocalCombatLab;
using Skybreak.Player;
using Skybreak.Player.UI;
using Skybreak.Warden;

namespace Skybreak.Presentation
{
    /// <summary>Arc's own sounds, the interface, and the milestones of the mission.</summary>
    public sealed class MissionSound : MonoBehaviour
    {
        LocalPlayerFeedback feedback; LocalCombatDriver driver; ArcImportedPresentation steps; LocalPlayerVitals vitals;
        ChamberReleaseController lockdown; WardenNoiseBus noise; long heard;
        readonly Dictionary<DamageSink, bool> hostiles = new Dictionary<DamageSink, bool>();
        MissionState state; int beat = -1, objective, cleared; bool released, bound;
        float typedAt, stepAt, hitAt = -9, beatAt, hurtSoundAt;

        void OnEnable() { MenuRowButton.Highlighted += Moved; MenuRowButton.Pressed += Chosen; RiftCodeText.Typed += Typed; }
        void OnDisable()
        {
            MenuRowButton.Highlighted -= Moved; MenuRowButton.Pressed -= Chosen; RiftCodeText.Typed -= Typed;
            if (feedback != null) { feedback.Landed -= Landed; feedback.HitConfirmed -= Hit; feedback.ReloadStarted -= ReloadOut; feedback.ReloadFinished -= ReloadIn; feedback.WasHurt -= Hurt; }
            if (steps != null) steps.Footfall -= Step;
        }
        void Moved() => GameAudio.Face("ui_move", .8f, .02f);
        void Chosen() => GameAudio.Face("ui_select", .9f);
        void Typed() { if (Time.unscaledTime - typedAt < .042f) return; typedAt = Time.unscaledTime; GameAudio.Face("ui_type", Random.Range(.4f, .75f), .08f); }

        void Bind()
        {
            driver = FindAnyObjectByType<LocalCombatDriver>(); feedback = driver != null ? driver.GetComponent<LocalPlayerFeedback>() : null; if (feedback == null) return;
            bound = true; vitals = driver.GetComponent<LocalPlayerVitals>(); steps = driver.GetComponentInChildren<ArcImportedPresentation>(true); if (steps == null) steps = FindAnyObjectByType<ArcImportedPresentation>();
            feedback.Landed += Landed; feedback.HitConfirmed += Hit; feedback.ReloadStarted += ReloadOut; feedback.ReloadFinished += ReloadIn; feedback.WasHurt += Hurt;
            if (steps != null) steps.Footfall += Step;
            lockdown = FindAnyObjectByType<ChamberReleaseController>(); noise = FindAnyObjectByType<WardenNoiseBus>(); heard = noise != null ? noise.LatestId : 0;
            if (lockdown != null) { cleared = lockdown.DefeatedEnemies; released = lockdown.Released; }
            var mission = MissionFlowController.Instance; objective = mission != null ? mission.ObjectiveStep : 0;
        }
        void Step(int foot, float strength)
        {
            // In place, in a menu, or a second contact within a tenth of a second: silent.
            if (!GameAudio.WorldLive || Time.time - stepAt < .1f || feedback == null || !feedback.Grounded) return;
            stepAt = Time.time; float speed = driver.PlanarSpeed; bool run = speed > 5.4f;
            GameAudio.Near(run ? "arc_run" : "arc_walk", (run ? .95f : .85f) * Mathf.Lerp(.55f, 1, Mathf.Clamp01(speed / 3.5f)) * Mathf.Lerp(.8f, 1, strength), .06f, foot == 0 ? -.1f : .1f);
        }
        void Landed(float speed) { stepAt = Time.time; GameAudio.Near("arc_land", Mathf.Lerp(.35f, 1, Mathf.InverseLerp(2.5f, 12, speed)), .05f); }
        void ReloadOut() => GameAudio.Near("reload_out", .9f, .02f);
        void ReloadIn() => GameAudio.Near("reload_in", .9f, .02f);
        void Hurt(Transform source) => GameAudio.Threat(9);
        void Hit() { hitAt = Time.unscaledTime; GameAudio.Near("hit_confirm", .75f, .03f); GameAudio.Threat(8); }

        void Update()
        {
            if (!bound) Bind();
            var mission = MissionFlowController.Instance; if (mission != null) Mission(mission);
            if (!GameAudio.WorldLive) return;
            Enemies();
            if (vitals != null && vitals.Alive && vitals.health < 32 && Time.time >= beatAt)
            {
                beatAt = Time.time + Mathf.Lerp(.72f, 1.15f, vitals.health / 32); GameAudio.Near("heartbeat", Mathf.Lerp(1, .55f, vitals.health / 32), .01f);
            }
            if (lockdown != null)
            {
                if (lockdown.DefeatedEnemies > cleared && !lockdown.Released) GameAudio.Face("lock_seal", .9f);
                if (lockdown.Released && !released) { GameAudio.Face("lock_open", 1); GameAudio.Hush(.3f); }
                cleared = lockdown.DefeatedEnemies; released = lockdown.Released;
            }
            if (noise != null && noise.LatestId != heard)
            {
                foreach (var e in noise.Events) if (e.Id > heard && e.Kind == WardenNoiseKind.Decoy) GameAudio.At("relay_alert", e.Origin, 1, 40, .02f);
                heard = noise.LatestId;
            }
        }
        void Enemies()
        {
            foreach (var sink in DamageSink.Active) if (sink != null && sink.Team == Allegiance.Hostile && !hostiles.ContainsKey(sink)) hostiles[sink] = sink.Alive;
            DamageSink changed = null;
            foreach (var pair in hostiles) if (pair.Key != null && pair.Key.Alive != pair.Value) { changed = pair.Key; break; }
            if (changed == null) return;
            hostiles[changed] = changed.Alive; if (!changed.Alive && Time.unscaledTime - hitAt < .6f) GameAudio.Near("kill_confirm", .8f, 0);
        }
        void Mission(MissionFlowController mission)
        {
            if (mission.State != state)
            {
                var old = state; state = mission.State; beat = -1;
                switch (state)
                {
                    case MissionState.Controls: case MissionState.Paused: GameAudio.Face("ui_page", .8f); break;
                    case MissionState.MainMenu: if (old == MissionState.Controls) GameAudio.Face("ui_page", .6f); break;
                    case MissionState.Victory: GameAudio.Face("victory", 1); break;
                    case MissionState.Defeat: GameAudio.Face("defeat", 1); break;
                    case MissionState.Playing: if (old == MissionState.Introduction) { objective = mission.ObjectiveStep; GameAudio.Face("objective", .7f); } break;
                }
            }
            if (state == MissionState.Introduction && mission.IntroBeat != beat) { beat = mission.IntroBeat; GameAudio.Face("ui_page", .7f); }
            if (state == MissionState.Playing && mission.ObjectiveStep != objective) { objective = mission.ObjectiveStep; GameAudio.Face("objective", .9f); }
        }
    }
}
