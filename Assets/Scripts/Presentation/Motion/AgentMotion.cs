using System;
using System.Collections.Generic;
using UnityEngine;
using Skybreak.AI.Disruptor;
using Skybreak.AI.RiftWarden;
using Skybreak.AI.SawanIS.VaultHound;

namespace Skybreak.Presentation
{
    /// <summary>
    /// Adds planted footsteps, weight and attention to a walking enemy, on top of its own animation clips.
    /// It reads the agent's public state and never writes to its brain, motor or colliders.
    /// Added at run time by <see cref="CharacterMotionSetup"/>.
    /// </summary>
    [DefaultExecutionOrder(150)]
    [DisallowMultipleComponent]
    public sealed class AgentMotion : MonoBehaviour
    {
        /// <summary>A foot touched the floor: leg index, 0..1 strength, world position.</summary>
        public event Action<int, float, Vector3> Footfall;
        public LegGait Gait => gait;

        LegGait gait;
        readonly PoseLayer pose = new PoseLayer();
        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        Transform chest, head, tail;
        Animator animator;
        TimedClipPresenter presenter;
        Func<bool> legsFree, alive;
        Func<Vector3?> interest;
        Func<float> clipPhase;
        Action matchClip;
        Vector3 previous, velocity;
        float weight = 1, lookYaw, lookPitch, lookYawLimit = 45, lookPitchLimit = 20, tailYaw, tailSpeed, lastYaw, turnRate, seed;
        static readonly int Rate = Animator.StringToHash("LocomotionRate"), RunBlend = Animator.StringToHash("Speed");
        Quaternion headRest;

        void Start()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (!bones.ContainsKey(t.name)) bones[t.name] = t;
            seed = Mathf.Repeat(transform.position.x * 1.7f + transform.position.z * .9f, 10);
            if (TryGetComponent<DisruptorBrain>(out var disruptor)) SetUp(disruptor);
            else if (TryGetComponent<VaultHoundBrain>(out var hound)) SetUp(hound);
            else if (TryGetComponent<RiftWardenBrain>(out var boss)) SetUp(boss);
            if (gait == null || gait.pelvis == null) { enabled = false; return; }
            gait.root = transform; gait.Capture();
            gait.Footfall += (leg, strength) => Footfall?.Invoke(leg, strength, gait.legs[leg].foot.position);
            pose.Track(gait.pelvis); pose.Track(chest); pose.Track(head); pose.Track(tail);
            foreach (var leg in gait.legs) { pose.Track(leg.upper); pose.Track(leg.lower); pose.Track(leg.foot); }
            if (head != null) headRest = Quaternion.Inverse(transform.rotation) * head.rotation;
            previous = transform.position; lastYaw = transform.eulerAngles.y;
        }

        LegGait.Leg Leg(string upper, string lower, string foot, float walk, float run) =>
            new LegGait.Leg { upper = bones[upper], lower = bones[lower], foot = bones[foot], walkOffset = walk, runOffset = run };
        Transform Bone(string name) => bones.TryGetValue(name, out var t) ? t : null;

        void SetUp(DisruptorBrain brain)
        {
            if (Bone("Ankle_L") == null) return;
            gait = new LegGait { pelvis = Bone("Hips"), idleSteps = true, bodyMotion = .55f, hipTurn = .45f,
                legs = new[] { Leg("Hip_L", "Knee_L", "Ankle_L", 0, 0), Leg("Hip_R", "Knee_R", "Ankle_R", .5f, .5f) } };
            chest = Bone("Torso");      // the shared presenter already turns the head
            animator = GetComponentInChildren<Animator>();
            alive = () => brain.Alive; legsFree = () => brain.Alive && (!brain.Pulse.Busy || gait.Speed > .5f);
            // The arm swing belongs to the clip, so the clip is nudged until its arms swing against the stepping legs.
            matchClip = () =>
            {
                if (animator == null) return;
                float blend = animator.GetFloat(RunBlend), length = blend < 2.6f ? Mathf.Lerp(2.4f, .9f, blend / 2.6f) : Mathf.Lerp(.9f, .62f, (blend - 2.6f) / 4.9f);
                if (gait.Speed <= .3f) return;
                float ahead = Mathf.Repeat(gait.Phase - animator.GetCurrentAnimatorStateInfo(0).normalizedTime - DisruptorClipOffset + .5f, 1) - .5f;
                animator.SetFloat(Rate, Mathf.Clamp(gait.Frequency * length * (1 + ahead), .4f, 2.6f));
            };
        }

        void SetUp(VaultHoundBrain brain)
        {
            if (Bone("Rear_L_Paw") == null) return;
            // Walk: diagonal pairs, a trot. Run: hind legs drive together, front legs catch, a gallop.
            gait = new LegGait { pelvis = Bone("Body"), quadruped = true, idleSteps = true, bodyMotion = 1, legs = new[] {
                Leg("Front_L_Upper", "Front_L_Lower", "Front_L_Paw", 0, .42f), Leg("Front_R_Upper", "Front_R_Lower", "Front_R_Paw", .5f, .54f),
                Leg("Rear_L_Upper", "Rear_L_Lower", "Rear_L_Paw", .5f, 0), Leg("Rear_R_Upper", "Rear_R_Lower", "Rear_R_Paw", 0, .1f) } };
            head = Bone("Neck"); tail = Bone("Tail"); lookYawLimit = 38; lookPitchLimit = 22;
            alive = () => brain.CurrentState != HoundState.Dead;
            legsFree = () => brain.CurrentState != HoundState.Dead && brain.CurrentState != HoundState.Attack && brain.CurrentState != HoundState.LungeRecovery;
            interest = () => brain.CurrentState == HoundState.Search ? (Vector3?)null : PlayerWithin(18);
        }

        void SetUp(RiftWardenBrain brain)
        {
            if (Bone("Foot.L") == null) return;
            gait = new LegGait { pelvis = Bone("Pelvis"), idleSteps = true, bodyMotion = 1.1f, hipTurn = .45f,
                legs = new[] { Leg("Thigh.L", "Shin.L", "Foot.L", 0, 0), Leg("Thigh.R", "Shin.R", "Foot.R", .5f, .5f) } };
            chest = Bone("Chest"); head = Bone("Head"); lookYawLimit = 50; lookPitchLimit = 24;
            presenter = GetComponent<TimedClipPresenter>();
            if (presenter != null) presenter.BeforePoseEvaluation += pose.Restore;
            alive = () => brain.Action != RiftAction.Dying && brain.Action != RiftAction.Defeated;
            legsFree = () => brain.Action == RiftAction.Pursue || brain.Action == RiftAction.Recover || brain.WalkingAttack;
            interest = () => brain.Action == RiftAction.Dormant ? (Vector3?)null : PlayerWithin(40);
            clipPhase = () => presenter != null && Walking() ? Mathf.Repeat(presenter.TimeInClip / Mathf.Max(.1f, presenter.Duration) + BossClipOffset, 1) : -1;
            matchClip = () => { if (presenter != null) presenter.Rate = Walking() ? Mathf.Clamp(gait.Frequency * presenter.Duration, .4f, 2) : 1; };
            bool Walking() => presenter.CurrentClip.EndsWith("Walk");
        }
        // Where the left foot lands in each authored walk clip, as a share of the cycle, so arm swing opposes the right leg.
        public static float DisruptorClipOffset = .75f, BossClipOffset = .75f;

        Transform player;
        Vector3? PlayerWithin(float range)
        {
            if (player == null) { var arc = FindAnyObjectByType<Skybreak.LocalCombatLab.LocalCombatDriver>(); if (arc != null) player = arc.transform; }
            if (player == null || (player.position - transform.position).sqrMagnitude > range * range) return null;
            return player.position + Vector3.up * 1.5f;
        }

        void LateUpdate()
        {
            float dt = PresentationClock.Delta; if (dt <= 0 || gait == null) return;
            pose.Begin();
            Vector3 movement = transform.position - previous; previous = transform.position;
            if (movement.magnitude > 1.5f) { gait.Replant(); velocity = movement = Vector3.zero; }
            Vector3 measured = Time.deltaTime > 0 ? movement / Time.deltaTime : Vector3.zero;
            velocity = Vector3.Lerp(velocity, measured, 1 - Mathf.Exp(-16 * dt));
            float yaw = transform.eulerAngles.y; turnRate = Mathf.Lerp(turnRate, Mathf.DeltaAngle(lastYaw, yaw) / dt, 1 - Mathf.Exp(-8 * dt)); lastYaw = yaw;

            weight = Mathf.MoveTowards(weight, legsFree() ? 1 : 0, dt * 6);
            matchClip?.Invoke();
            gait.Apply(velocity, true, 0, Mathf.SmoothStep(0, 1, weight), dt, clipPhase != null && weight > 0 ? clipPhase() : -1);

            if (alive())
            {
                float now = PresentationClock.Now + seed, still = 1 - gait.Move;
                float breath = Mathf.Sin(now * (gait.quadruped ? 3.1f : 1.4f));
                if (chest != null)
                    Turn(chest, breath * .9f * still + gait.Move * 2.5f, -(gait.HipYaw + gait.PelvisYaw) * .9f * weight, Mathf.Clamp(-turnRate * .03f, -6, 6));
                LookAround(dt, now, still);
                if (tail != null)
                {
                    // The tail lags behind turns and sways while the hound is alert.
                    tailSpeed += (-60 * (tailYaw + Mathf.Clamp(turnRate * .16f, -45, 45)) - 7 * tailSpeed) * Mathf.Min(dt, .033f); tailYaw += tailSpeed * Mathf.Min(dt, .033f);
                    Turn(tail, Mathf.Sin(gait.Phase * Mathf.PI * 2) * 9 * gait.Move, tailYaw + Mathf.Sin(now * 5) * 7 * still, 0);
                }
            }
            pose.End();
        }

        void LookAround(float dt, float now, float still)
        {
            if (head == null) return;
            var target = interest?.Invoke();
            float yaw = Mathf.Sin(now * .5f) * 10 * still + Mathf.Sin(now * 1.3f) * 3 * still, pitch = 0;
            if (target.HasValue)
            {
                Vector3 to = Quaternion.Inverse(transform.rotation) * (target.Value - head.position);
                yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -lookYawLimit, lookYawLimit);
                pitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -lookPitchLimit, lookPitchLimit);
            }
            float k = 1 - Mathf.Exp(-6 * dt); lookYaw = Mathf.Lerp(lookYaw, yaw, k); lookPitch = Mathf.Lerp(lookPitch, pitch, k);
            Turn(head, lookPitch, lookYaw, 0);
            // Eyes stay level while the body bounces underneath.
            var level = transform.rotation * Quaternion.Euler(lookPitch, lookYaw, 0) * headRest;
            head.rotation = Quaternion.Slerp(head.rotation, level, .55f * weight);
        }

        void Turn(Transform bone, float pitch, float yaw, float roll) =>
            bone.rotation = transform.rotation * Quaternion.Euler(pitch, yaw, roll) * Quaternion.Inverse(transform.rotation) * bone.rotation;

        void OnDisable()
        {
            pose.Restore();
            if (presenter != null) { presenter.BeforePoseEvaluation -= pose.Restore; presenter.Rate = 1; }
        }
    }
}
