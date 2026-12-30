using System.Collections.Generic;
using UnityEngine;
using Skybreak.PhysicsInteraction;

namespace Skybreak.Presentation
{
    /// <summary>The vault itself: wind, drips and shifting rock, lanterns, singing crystals, the gates and the crates.</summary>
    public sealed class WorldSound : MonoBehaviour
    {
        sealed class Spot { public AudioSource source; public AudioLowPassFilter dull; public float volume; public bool clear = true; }
        sealed class Gate { public DungeonHoldingDoor door; public bool moving; public float again; }
        readonly List<Spot> spots = new List<Spot>(); readonly List<Gate> gates = new List<Gate>();
        AudioSource wind; float dripAt = 3, shiftAt = 25; int next;

        void Start()
        {
            AgentSound.Install();
            wind = gameObject.AddComponent<AudioSource>(); wind.clip = SoundLibrary.Get("cave_wind"); wind.loop = true; wind.spatialBlend = 0; wind.volume = 0; wind.bypassReverbZones = true; wind.priority = 10; wind.Play();
            foreach (var t in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (t.name.StartsWith("Warm local glow")) Place("torch", t.transform.position, .9f, 8);
                else if (t.name.StartsWith("Crystal soft glow")) Place("crystal_sing", t.transform.position, .85f, 11);
            }
            foreach (var door in FindObjectsByType<DungeonHoldingDoor>()) gates.Add(new Gate { door = door });
            foreach (var prop in FindObjectsByType<PhysicsProp>()) if (prop.GetComponent<CrateSound>() == null) prop.gameObject.AddComponent<CrateSound>();
            foreach (var wall in FindObjectsByType<PhysicsBarricade>()) if (wall.GetComponent<CrateSound>() == null) wall.gameObject.AddComponent<CrateSound>();
        }
        void Place(string name, Vector3 position, float volume, float reach)
        {
            var clip = SoundLibrary.Get(name); if (clip == null) return;
            var host = new GameObject(name); host.transform.SetParent(transform, false); host.transform.position = position;
            var source = host.AddComponent<AudioSource>(); GameAudio.Spatial(source, reach); source.clip = clip; source.loop = true; source.priority = 200; source.volume = volume; source.pitch = Random.Range(.93f, 1.07f);
            var dull = host.AddComponent<AudioLowPassFilter>(); dull.cutoffFrequency = 16000; spots.Add(new Spot { source = source, dull = dull, volume = volume });
        }
        void Update()
        {
            float now = Time.unscaledTime, dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            wind.volume = Mathf.MoveTowards(wind.volume, 1, dt * .4f);
            // A few spots per frame are enough: only the ones in reach play, and walls dull them.
            for (int i = 0; i < 4 && spots.Count > 0; i++)
            {
                var spot = spots[next++ % spots.Count]; float reach = spot.source.maxDistance + 1; bool near = (spot.source.transform.position - GameAudio.Ears).sqrMagnitude < reach * reach;
                if (near && !spot.source.isPlaying && !AudioListener.pause) { spot.source.Play(); spot.source.time = Random.Range(0, spot.source.clip.length * .9f); }
                else if (!near && spot.source.isPlaying) spot.source.Stop();
                if (near) spot.clear = !GameAudio.Blocked(spot.source.transform.position, spot.source.transform);
            }
            foreach (var spot in spots) if (spot.source.isPlaying)
            {
                spot.source.volume = Mathf.MoveTowards(spot.source.volume, spot.volume * (spot.clear ? 1 : .5f), dt * 2);
                spot.dull.cutoffFrequency = Mathf.Lerp(spot.dull.cutoffFrequency, spot.clear ? 16000 : 900, 1 - Mathf.Exp(-6 * dt));
            }
            if (AudioListener.pause) return;
            if ((dripAt -= dt) < 0) { dripAt = Random.Range(2.2f, 7.5f); GameAudio.At("drip", Around(4, 13), Random.Range(.5f, 1), 24, .12f, null, false, 220); }
            if ((shiftAt -= dt) < 0) { shiftAt = Random.Range(38f, 85f); GameAudio.At("cave_shift", Around(12, 22) + Vector3.up * 6, .9f, 48, .1f, null, false, 210); }
            foreach (var gate in gates)
            {
                if (gate.door == null) continue; bool moving = gate.door.IsMoving && Time.timeScale > 0 && GameAudio.WorldLive; Vector3 at = gate.door.transform.position + Vector3.up * 1.6f;
                if (moving && now >= gate.again) { gate.again = now + 1.35f; GameAudio.At("gate_move", at, 1, 75, .03f, gate.door.transform, false, 90); }
                if (!moving && gate.moving && GameAudio.WorldLive && Time.timeScale > 0) { gate.again = 0; GameAudio.At("gate_stop", at, 1, 80, .03f, gate.door.transform, false, 80); }
                gate.moving = moving || gate.moving && Time.timeScale <= 0;
            }
        }
        static Vector3 Around(float nearest, float farthest) { float a = Random.value * Mathf.PI * 2, r = Random.Range(nearest, farthest); return GameAudio.Ears + new Vector3(Mathf.Cos(a) * r, Random.Range(-1f, 2.5f), Mathf.Sin(a) * r); }
    }

    /// <summary>Knocks and scrapes of one wooden crate.</summary>
    public sealed class CrateSound : MonoBehaviour
    {
        Rigidbody body; PhysicsProp prop; PropState state; float quietUntil, dragAt; int touching;
        void Start() { body = GetComponent<Rigidbody>(); prop = GetComponent<PhysicsProp>(); quietUntil = Time.time + 1; }
        void OnCollisionEnter(Collision hit)
        {
            float speed = hit.relativeVelocity.magnitude; if (Time.time < quietUntil || speed < 1 || !GameAudio.WorldLive) return;
            quietUntil = Time.time + .09f; GameAudio.At("crate_hit", hit.contactCount > 0 ? hit.GetContact(0).point + Vector3.up * .1f : transform.position, Mathf.Lerp(.25f, 1, Mathf.InverseLerp(1, 9, speed)), 28, .12f, transform, false, 110);
        }
        void OnCollisionStay(Collision hit) => touching = Time.frameCount;
        void Update()
        {
            if (body == null || !GameAudio.WorldLive) return;
            if (prop != null && prop.State != state)
            {
                state = prop.State; if (state == PropState.Carried) GameAudio.At("crate_pick", transform.position, 1, 18, .05f, transform); else if (state == PropState.Thrown) GameAudio.At("crate_throw", transform.position, 1, 20, .05f, transform);
            }
            if (body.isKinematic || body.IsSleeping() || Time.time < dragAt || Time.frameCount - touching > 4) return;
            Vector3 v = body.linearVelocity; float slide = new Vector2(v.x, v.z).magnitude; if (slide < .5f || Mathf.Abs(v.y) > .8f || state == PropState.Carried) return;
            dragAt = Time.time + .42f; GameAudio.At("crate_drag", transform.position, Mathf.Clamp01(.35f + slide * .25f), 20, .12f, transform, true, 150);
        }
    }
}
