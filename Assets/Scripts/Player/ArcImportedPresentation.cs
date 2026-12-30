using System;
using System.Collections.Generic;
using UnityEngine;
using Skybreak.Descent;
using Skybreak.LocalCombatLab;
using Skybreak.Presentation;

namespace Skybreak.Player
{
    [DefaultExecutionOrder(250)]
    public sealed class ArcImportedPresentation : MonoBehaviour
    {
        public Transform modelRoot, carbine, rightGrip, leftGrip, magazine;
        DescentCharacterController arc;
        LocalCombatDriver combat;
        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        readonly Dictionary<Transform, Quaternion> rest = new Dictionary<Transform, Quaternion>();
        Renderer[] oldBody, newBody, gunBody;
        Renderer[] carrierBody, optic;
        Vector3 previous, magazineRest, hipsRest, velocity;
        LegGait gait;
        Transform hips, spine, chest, head;
        Quaternion headRest;
        CharacterController body;
        float twist;
        bool collected;

        /// <summary>A boot touched the floor: 0 left / 1 right, 0..1 strength. Raised in first person too.</summary>
        public event Action<int, float> Footfall;
        public LegGait Gait => gait;

        void Start()
        {
            arc = GetComponent<DescentCharacterController>();
            combat = GetComponent<LocalCombatDriver>();
            previous = transform.position;
            foreach (var t in modelRoot.GetComponentsInChildren<Transform>())
            {
                bones[t.name] = t;
                rest[t] = t.localRotation;
            }
            newBody = modelRoot.GetComponentsInChildren<Renderer>();
            gunBody = carbine.GetComponentsInChildren<Renderer>();
            collected = false; CollectBodies();
            if (magazine != null) magazineRest = magazine.localPosition;
            BuildGait();
        }
        void BuildGait()
        {
            body = GetComponent<CharacterController>();
            bones.TryGetValue("Hips", out hips); bones.TryGetValue("Spine", out spine); bones.TryGetValue("Chest", out chest); bones.TryGetValue("Head", out head);
            var left = MakeLeg("L", 0); var right = MakeLeg("R", .5f);
            if (hips == null || left == null || right == null) return;
            hipsRest = hips.localPosition;
            if (head != null) headRest = Quaternion.Inverse(transform.rotation) * head.rotation;
            gait = new LegGait { root = transform, pelvis = hips, legs = new[] { left, right }, idleSteps = true, followGround = true };
            gait.Capture();
            // A relaxed shooting stance: left boot slightly ahead, right boot slightly back.
            float size = gait.LegLength;
            left.stance += new Vector3(-.03f, 0, .13f) * size; right.stance += new Vector3(.05f, 0, -.13f) * size;
            gait.Replant();
            gait.Footfall += (foot, strength) => Footfall?.Invoke(foot, strength);
        }
        LegGait.Leg MakeLeg(string side, float offset)
        {
            if (!bones.TryGetValue("Thigh." + side, out var upper) || !bones.TryGetValue("Shin." + side, out var lower) || !bones.TryGetValue("Foot." + side, out var foot)) return null;
            return new LegGait.Leg { upper = upper, lower = lower, foot = foot, walkOffset = offset, runOffset = offset };
        }
        void CollectBodies()
        {
            var feedback = combat != null ? combat.Feedback : null;
            if (feedback != null && feedback.Weapon != null)
            {
                carrierBody = feedback.Weapon.GetComponentsInChildren<Renderer>(true);
                optic = feedback.Sight.GetComponentsInChildren<Renderer>(true);
                collected = true;
            }
            var originals = new List<Renderer>();
            foreach (var r in arc.visual.GetComponentsInChildren<Renderer>())
                if (!r.transform.IsChildOf(modelRoot) && !r.transform.IsChildOf(carbine)) originals.Add(r);
            oldBody = originals.ToArray();
        }

        void LateUpdate()
        {
            if (arc == null || modelRoot == null) return;
            // The combat driver is added at run time and builds its rifle, helmet and plates after this Start.
            if (!collected) CollectBodies();
            foreach (var r in oldBody) if (r != null) r.enabled = false;
            bool firstPerson=combat!=null&&combat.IsFirstPerson;
            bool visible = !firstPerson&&(arc.viewCamera == null || Vector3.Distance(arc.viewCamera.transform.position, transform.position + Vector3.up * 1.7f) > 1.1f);
            foreach (var r in newBody) r.enabled = visible;
            foreach (var r in gunBody) r.enabled = visible;
            // The local view uses one complete rifle with an open sight.
            if (carrierBody != null)
                foreach (var r in carrierBody) r.enabled = firstPerson;
            if (optic != null)
                foreach (var r in optic) r.enabled = firstPerson || visible;
            foreach (var pair in rest) pair.Key.localRotation = pair.Value;
            PoseBody();
            if (combat != null && combat.Feedback != null && combat.Feedback.Weapon != null)
            {
                var carrier = combat.Feedback.Weapon.transform;
                if (carbine.parent != carrier)
                {
                    carbine.SetParent(carrier, false);
                    carbine.localPosition = Vector3.zero;
                    carbine.localRotation = Quaternion.identity;
                    carbine.localScale = Vector3.one;
                }
                SolveArm("L", leftGrip.position, -transform.right - Vector3.up);
                SolveArm("R", rightGrip.position, transform.right - Vector3.up);
                if (magazine != null && combat.Magazine != null)
                {
                    float motion = combat.Magazine.IsReloading ? Mathf.Sin(combat.Magazine.ReloadProgress * Mathf.PI) : 0;
                    magazine.localPosition = magazineRest + Vector3.down * (.26f * motion);
                    magazine.localRotation = Quaternion.Euler(-10 * motion, 0, -20 * motion);
                }
            }
        }
        // Legs and hips come from the step solver. The spine carries the lean, the chest turns against the hips so the rifle
        // stays on target, and the head stays level on whatever Arc is aiming at.
        void PoseBody()
        {
            if (gait == null) return;
            hips.localPosition = hipsRest;
            float dt = PresentationClock.Delta, now = PresentationClock.Now;
            Vector3 movement = transform.position - previous; previous = transform.position;
            if (movement.magnitude > 2) { gait.Replant(); velocity = movement = Vector3.zero; }
            Vector3 measured = Time.deltaTime > 0 ? movement / Time.deltaTime : Vector3.zero; measured.y = 0;
            velocity = Vector3.Lerp(velocity, measured, 1 - Mathf.Exp(-22 * dt));
            bool grounded = body == null || !body.enabled || body.isGrounded || Time.deltaTime <= 0;
            gait.Apply(velocity, grounded, combat != null ? combat.VerticalSpeed : 0, 1, dt);

            var feedback = combat != null ? combat.Feedback : null;
            float still = 1 - gait.Move, breath = Mathf.Sin(now * 1.7f), shift = Mathf.Sin(now * .43f) * .7f + Mathf.Sin(now * .27f + 1) * .3f;
            float fire = feedback != null ? feedback.FireStrength : 0, sprint = feedback != null ? feedback.SprintAmount : 0;
            Turn(spine, 2 + breath * .7f * still + 3 * gait.Run * gait.Move + 5 * sprint - gait.Compression * 60, 0, shift * 1.6f * still);
            twist = Mathf.Lerp(twist, -(gait.HipYaw + gait.PelvisYaw * 1.2f), 1 - Mathf.Exp(-16 * dt));
            Turn(chest, breath * 1.1f - fire * 3.5f, twist, -shift * 1.2f * still);
            if (feedback != null) feedback.CarryOffset = gait.PelvisOffset * .85f + Vector3.up * (breath * .004f);

            if (head == null) return;
            float pitch = 0;
            if (combat != null)
            {
                var direction = combat.AimPoint - head.position;
                pitch = -Mathf.Clamp(Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg, -45, 45) * .55f;
            }
            var level = transform.rotation * Quaternion.Euler(pitch + breath * .4f, Mathf.Sin(now * .61f) * 2.2f * still, 0) * headRest;
            head.rotation = Quaternion.Slerp(head.rotation, level, .88f);
        }
        void Turn(Transform bone, float pitch, float yaw, float roll)
        {
            if (bone == null) return;
            bone.rotation = transform.rotation * Quaternion.Euler(pitch, yaw, roll) * Quaternion.Inverse(transform.rotation) * bone.rotation;
        }
        void SolveArm(string side, Vector3 grip, Vector3 hint)
        {
            // Some imported explorer variants omit the optional arm-bone naming convention.
            // Keep the first-person weapon presentation alive instead of throwing each frame.
            if (!bones.TryGetValue("UpperArm." + side, out var upper) ||
                !bones.TryGetValue("Forearm." + side, out var lower) ||
                !bones.TryGetValue("Hand." + side, out var hand)) return;
            Vector3 target = grip - carbine.forward * (.065f * arc.visual.lossyScale.y);
            float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, hand.position);
            Vector3 delta = target - upper.position;
            if (delta.sqrMagnitude < .0001f) return;
            Vector3 direction = delta.normalized;
            float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .001f, a + b - .001f);
            float along = (a * a + distance * distance - b * b) / (2 * distance);
            var bend = Vector3.ProjectOnPlane(hint, direction).normalized;
            var elbow = upper.position + direction * along + bend * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, target - lower.position) * lower.rotation;
            hand.rotation = Quaternion.FromToRotation(hand.up, carbine.forward) * hand.rotation;
        }
    }
}
