using System;
using Skybreak.AI.RiftWarden;
using Skybreak.LocalCombatLab;
using Skybreak.Presentation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace Skybreak.Player
{
    /// <summary>
    /// The weapon of the last phase. When the flower has remade the Rift Warden, one of its seeds falls near Arc: the sunlight he
    /// stole, and it does not obey him. Taken up, it grows into the rifle.
    ///   bolts      go through the crystal around his heart, and bend towards it when aimed close
    ///   dawn beam  fills up with every hit; E lets it go: a beam that holds on to him, hurts a lot and breaks off his attack
    /// This class holds the rules. SunlanceLook draws it, MissionInterface.Sunlance shows it on screen.
    /// </summary>
    [DefaultExecutionOrder(155)]     // after LocalCombatDriver has moved the camera and the rifle
    [DisallowMultipleComponent]
    public sealed class Sunlance : MonoBehaviour
    {
        public enum Stage { Absent, Falling, Waiting, Coming, Growing, InHand }

        [Header("Bolts")]
        [Tooltip("Damage to the core. The rifle does 18, of which the crystal lets a third through.")]
        public float boltDamage = 6;
        [Tooltip("A shot that passes this close to his heart (metres) is pulled onto it.")]
        public float assistRadius = .95f;
        public float reloadSeconds = 1.3f;
        [Header("Dawn beam")]
        public int hitsToFill = 10;
        public float beamDamage = 60, beamWindup = .35f, beamSeconds = 1.2f, beamAngle = 24, staggerSeconds = 2f;
        [Header("The seed")]
        [Tooltip("Seconds it waits on the floor before it flies to the player by itself.")]
        public float waits = 4.5f;
        public float fallSeconds = 1.9f, reach = 1.7f, pull = 4.2f, growSeconds = 1.1f;

        public Stage Now { get; private set; }
        public bool SeedOut => Now >= Stage.Falling && Now <= Stage.Coming;
        public bool Equipped => Now == Stage.InHand || Now == Stage.Growing && Age > growSeconds * .4f;
        /// <summary>Seconds in the current stage.</summary>
        public float Age => Time.time - stageAt;
        public Vector3 Seed { get; private set; }
        public Vector3 Landing { get; private set; }
        public float Charge { get; private set; }
        public bool Ready => Equipped && Charge >= 1 && !Beaming;
        public bool Beaming { get; private set; }
        /// <summary>Seconds since the beam was let go; it burns after beamWindup.</summary>
        public float BeamClock => Time.time - beamAt;
        public bool BeamBurning => Beaming && BeamClock >= beamWindup;
        public Vector3 BeamFrom { get; private set; }
        public Vector3 BeamTo { get; private set; }
        public bool BeamHolds { get; private set; }
        /// <summary>The next bolt will find his heart.</summary>
        public bool Locked { get; private set; }
        public Vector3 Heart => boss.coreTarget.AimPoint;
        public int Bolts { get; private set; }
        public int BoltHits { get; private set; }
        public int Beams { get; private set; }
        public event Action<Vector3, Vector3, bool> BoltFired;
        public event Action<Stage> StageChanged;
        public event Action BeamStarted, Filled;

        const float BeamTick = .15f;
        LocalCombatDriver driver; RiftWardenBrain boss; RiftBloomScene bloom;
        float stageAt, beamAt = -99, rifleReload, burnt; Vector3 from; bool struck;

        public static Sunlance Install(LocalCombatDriver driver, RiftBloomScene bloom)
        {
            var lance = driver.GetComponent<Sunlance>(); if (lance == null) lance = driver.gameObject.AddComponent<Sunlance>();
            lance.driver = driver; lance.boss = driver.boss; lance.bloom = bloom; driver.Lance = lance;
            if (driver.GetComponent<SunlanceLook>() == null) driver.gameObject.AddComponent<SunlanceLook>().lance = lance;
            return lance;
        }

        // ------------------------------------------------------------------ the seed
        void Go(Stage next) { Now = next; stageAt = Time.time; StageChanged?.Invoke(next); }
        void Update()
        {
            if (driver == null || boss == null) return;
            if (Now != Stage.Absent && !boss.CoreExposed) { Drop(); return; }
            if (Now == Stage.Absent)
            {
                bool changed = bloom == null || !bloom.isActiveAndEnabled || bloom.Done && !bloom.Playing;
                if (boss.CrystalForm && changed && boss.Targetable) Fall();
                return;
            }
            Vector3 hands = driver.transform.position + Vector3.up * 1.25f; float dt = Time.deltaTime;
            switch (Now)
            {
                case Stage.Falling:
                {
                    // Out of the light where the flower was, in an arc, slower towards the floor.
                    float u = Mathf.Clamp01(Age / fallSeconds), s = 1 - (1 - u) * (1 - u); Vector3 at = Vector3.Lerp(from, Landing, s); at.y = Mathf.Lerp(from.y, Landing.y, u * u * (3 - 2 * u)) + Mathf.Sin(u * Mathf.PI) * 1.2f;
                    Seed = at; if (u >= 1) Go(Stage.Waiting); break;
                }
                case Stage.Waiting:
                {
                    Seed = Landing + Vector3.up * Mathf.Sin(Age * 2.1f) * .08f; float far = Vector3.Distance(Seed, hands);
                    if (far < pull || Age > waits) { from = Seed; Go(Stage.Coming); }
                    break;
                }
                case Stage.Coming:
                {
                    float far = Vector3.Distance(Seed, hands); Seed = Vector3.MoveTowards(Seed, hands, dt * (4 + Age * 16)); if (far < reach * .4f) Take();
                    break;
                }
                case Stage.Growing: if (Age >= growSeconds) Go(Stage.InHand); break;
            }
            bool alive = driver.vitals.Alive && boss.Targetable;
            if (Beaming && (!alive || BeamClock > beamWindup + beamSeconds + .02f)) Beaming = false;
            if (alive && MissionFlowController.InputAllowed && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked) LetGo();
        }
        void Fall()
        {
            Vector3 centre = boss.arenaCentre; from = centre + new Vector3(0, 9.5f, 5.5f); Landing = Spot() + Vector3.up * 1.15f; Seed = from; Go(Stage.Falling);
        }
        /// <summary>A free place a few steps from the player, in view, and not next to the Warden.</summary>
        Vector3 Spot()
        {
            Vector3 self = driver.transform.position, to = boss.transform.position - self; to.y = 0; if (to.sqrMagnitude < 1) to = driver.transform.forward; to.Normalize();
            foreach (float angle in new[] { 48f, -48f, 75f, -75f, 25f, -25f, 110f, -110f, 150f, -150f })
            {
                Vector3 at = self + Quaternion.Euler(0, angle, 0) * to * 5.6f, d = at - boss.arenaCentre; d.y = 0; Vector3 away = at - boss.transform.position; away.y = 0;
                if (d.magnitude > boss.arenaRadius - 1 || away.magnitude < 3.5f || !NavMesh.SamplePosition(at, out var floor, 1, NavMesh.AllAreas)) continue;
                if (Physics.Linecast(self + Vector3.up * 1.2f, floor.position + Vector3.up * 1.2f, ~(1 << 8), QueryTriggerInteraction.Ignore)) continue;
                return floor.position;
            }
            return self + to * 2;
        }
        void Take()
        {
            var mag = driver.Magazine; if (rifleReload <= 0) rifleReload = mag.reloadDuration; mag.reloadDuration = reloadSeconds; mag.ResetMagazine();
            Charge = 0; if (driver.Feedback != null) driver.Feedback.OwnShotSound = true; Go(Stage.Growing);
        }
        /// <summary>Straight into the hand, without the seed (tests).</summary>
        public void Give() { Take(); Go(Stage.InHand); }
        void Drop()
        {
            if (rifleReload > 0) driver.Magazine.reloadDuration = rifleReload; rifleReload = 0; if (driver.Feedback != null) driver.Feedback.OwnShotSound = false;
            Charge = 0; Beaming = Locked = false; Bolts = BoltHits = Beams = 0; Go(Stage.Absent);
        }

        // ------------------------------------------------------------------ aim
        /// <summary>Called by the driver whenever it has found what the crosshair is on.</summary>
        public void Assist(Ray view, bool onPetal, LocalCombatDriver on)
        {
            Locked = false; if (!Equipped || boss == null || !boss.CanDamage(RiftPart.Core)) return;
            Vector3 to = Heart - view.origin; float along = Vector3.Dot(to, view.direction); if (along <= 0) return;
            float miss = (to - view.direction * along).magnitude; if (miss > assistRadius || onPetal || !Sees(view.origin)) return;
            Locked = true; on.PullAim(Heart);
        }
        bool Sees(Vector3 eye) => !Physics.Linecast(eye, Heart, ~(1 << 8), QueryTriggerInteraction.Ignore);

        // ------------------------------------------------------------------ fire
        public void Bolt(Vector3 at, Vector3 to, bool hit)
        {
            Bolts++; if (hit) { BoltHits++; Fill(1f / Mathf.Max(1, hitsToFill)); } BoltFired?.Invoke(at, to, hit);
        }
        void Fill(float amount) { float old = Charge; Charge = Mathf.Min(1, Charge + amount); if (old < 1 && Charge >= 1) Filled?.Invoke(); }
        public bool LetGo()
        {
            if (!Ready || !driver.vitals.Alive) return false;
            Charge = 0; Beaming = true; beamAt = Time.time; struck = false; burnt = 0; Beams++; BeamHolds = false; Aim(); BeamStarted?.Invoke(); return true;
        }
        void LateUpdate()
        {
            if (!Beaming || driver == null || driver.Feedback == null) return;
            Aim(); if (!BeamBurning || !BeamHolds) return;
            if (!struck) { struck = true; boss.Stagger(staggerSeconds); }
            // It burns in ticks, so that every one of them is felt as a hit.
            burnt += Time.deltaTime; if (burnt < BeamTick) return; burnt -= BeamTick;
            float before = boss.CoreHealth; boss.DamagePart(RiftPart.Core, beamDamage * BeamTick / beamSeconds, true);
            if (boss.CoreHealth < before) driver.Feedback.ConfirmHit();
        }
        void Aim()
        {
            var eye = driver.cameraView.transform; Vector3 to = Heart - eye.position;
            BeamFrom = driver.Feedback != null && driver.Feedback.Muzzle != null ? driver.Feedback.Muzzle.position : driver.transform.position + Vector3.up * 1.5f;
            BeamHolds = boss.CanDamage(RiftPart.Core) && Vector3.Angle(eye.forward, to) < beamAngle && Sees(eye.position);
            BeamTo = BeamHolds ? Heart : Physics.Raycast(eye.position, eye.forward, out var wall, 60, ~(1 << 8), QueryTriggerInteraction.Ignore) ? wall.point : eye.position + eye.forward * 60;
        }
    }
}
