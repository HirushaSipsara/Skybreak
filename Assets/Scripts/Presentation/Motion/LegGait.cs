using System;
using UnityEngine;

namespace Skybreak.Presentation
{
    /// <summary>
    /// Procedural walk, run and gallop for any legged character. Steps follow the distance actually covered: a planted foot
    /// moves back under the body at exactly the ground speed, so it stays still on the floor, then swings forward to the next
    /// landing point. The pelvis sinks, sways and turns over the standing leg, and two-bone IK bends the knees to fit.
    /// Presentation only: it reads the character's velocity and never moves the character.
    /// Everything is computed in the character's own upright space (z forward, y up), in world metres.
    /// </summary>
    public sealed class LegGait
    {
        public sealed class Leg
        {
            public Transform upper, lower, foot;
            public float walkOffset, runOffset;          // where this leg is in the cycle, 0..1
            public Vector3 rest, stance;                 // foot under the standing body
            public Quaternion restRotation;
            public Vector3 bend;                         // direction the knee points
            public float a, b;
            public Vector3 plant; public float plantYaw; // where the foot stands while idle (world)
            public bool stepping; public float step; public Vector3 stepFrom; public float stepFromYaw;
            public bool down = true; public float ground;
            /// <summary>The sole is flat on the floor this frame (between heel strike and toe-off).</summary>
            public bool flat;
            // Where the foot landed. It is held there until toe-off, whatever the body does meanwhile.
            public bool pinned; public Vector3 pin, slip; public float pinYaw, slipYaw;
            public float Reach => a + b;
        }

        public Transform root, pelvis;
        public Leg[] legs;
        public bool quadruped, idleSteps, followGround;
        public float bodyMotion = 1;                     // how much pelvis motion to add on top of the clip
        public float hipTurn = .6f;                      // how far the hips turn towards the direction of travel
        public int groundMask = ~(1 << 8);

        /// <summary>A foot touched the ground: leg index, 0..1 strength.</summary>
        public event Action<int, float> Footfall;

        // Results the owner can use for the upper body and for audio
        public float Phase { get; private set; }
        public float Move { get; private set; }          // 0 standing .. 1 travelling
        public float Speed { get; private set; }
        public float Run { get; private set; }           // 0 walking .. 1 running
        public float HipYaw { get; private set; }
        public float PelvisYaw { get; private set; }
        public Vector3 PelvisOffset { get; private set; }
        public Vector3 Acceleration { get; private set; } // smoothed, character space
        public float Frequency { get; private set; }
        public float Air { get; private set; }
        public float Compression => squash;

        Vector3 local, lastLocal, travel = Vector3.forward;
        float drivenRate, stepNow, legLength, squash, squashVelocity, reachDrop;
        bool wasGrounded = true;
        Vector3[] targets; float[] pitches, yaws;

        public float LegLength => legLength;

        /// <summary>Reads the leg lengths and standing position. Call once while the character is in its rest pose.</summary>
        public void Capture()
        {
            legLength = 0;
            foreach (var leg in legs)
            {
                leg.a = Vector3.Distance(leg.upper.position, leg.lower.position);
                leg.b = Vector3.Distance(leg.lower.position, leg.foot.position);
                leg.rest = ToLocal(leg.foot.position); leg.stance = leg.rest;
                leg.restRotation = Quaternion.Inverse(Upright) * leg.foot.rotation;
                // The knee keeps bending the way it is modelled; a straight leg bends forward.
                Vector3 line = leg.foot.position - leg.upper.position;
                Vector3 off = Vector3.ProjectOnPlane(leg.lower.position - leg.upper.position, line.normalized);
                Vector3 bend = Quaternion.Inverse(Upright) * off;
                leg.bend = off.magnitude > leg.Reach * .06f ? bend.normalized : Vector3.forward;
                leg.plant = leg.foot.position; leg.plantYaw = Yaw;
                legLength += leg.Reach;
            }
            legLength /= legs.Length;
        }

        float Yaw => root.eulerAngles.y;
        Quaternion Upright => Quaternion.Euler(0, Yaw, 0);
        Vector3 ToLocal(Vector3 world) => Quaternion.Inverse(Upright) * (world - root.position);
        Vector3 ToWorld(Vector3 p) => root.position + Upright * p;

        /// <summary>Drop onto the legs, for landings and hits. Speed in metres per second.</summary>
        public void Impact(float speed) => squashVelocity -= speed;

        /// <summary>Forget where the feet were, after a teleport or reset.</summary>
        public void Replant()
        {
            foreach (var leg in legs) { leg.pinned = false; leg.slip = Vector3.zero; leg.slipYaw = 0; leg.plant = ToWorld(leg.stance); leg.plantYaw = Yaw; leg.stepping = false; }
            lastLocal = local = Vector3.zero; Speed = Move = 0; Acceleration = Vector3.zero;
        }

        // Human cadence and ground-contact share against speed, for a 0.9 m leg. Other sizes are scaled so that small
        // animals take quick steps and giants slow ones.
        static float Cadence(float v) => v < 2 ? Mathf.Lerp(.8f, 1.08f, v / 2) : v < 4.7f ? Mathf.Lerp(1.08f, 1.48f, (v - 2) / 2.7f) : Mathf.Lerp(1.48f, 1.98f, (v - 4.7f) / 3.2f);
        static float Contact(float v) => v < 2 ? Mathf.Lerp(.66f, .58f, v / 2) : v < 4.7f ? Mathf.Lerp(.58f, .35f, (v - 2) / 2.7f) : Mathf.Lerp(.35f, .28f, (v - 4.7f) / 3.2f);

        /// <summary>
        /// Advances the walk and poses pelvis and legs. weight fades the whole layer (0 leaves the clip alone);
        /// phase can be driven from outside (0..1) to stay in step with an upper-body clip.
        /// </summary>
        public void Apply(Vector3 velocity, bool grounded, float verticalSpeed, float weight, float dt, float drivenPhase = -1)
        {
            if (dt <= 0) dt = 1e-4f;
            velocity.y = 0;
            local = Quaternion.Inverse(Upright) * velocity;
            Speed = local.magnitude;
            Vector3 raw = (local - lastLocal) / dt; lastLocal = local;
            Acceleration = Vector3.Lerp(Acceleration, Vector3.ClampMagnitude(raw, 40), 1 - Mathf.Exp(-9 * dt));

            float size = Mathf.Sqrt(.9f / Mathf.Max(.1f, legLength)), scaled = Speed * size;
            Frequency = Cadence(scaled) * size;
            float duty = Contact(scaled), longest = (quadruped ? 1.05f : 1.22f) * legLength;
            // Short legs cannot take longer strides, so they step faster instead of skating.
            if (Speed * duty > longest * Frequency) Frequency = Speed * duty / longest;
            Run = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.2f, 4.4f, scaled));
            float wantMove = grounded ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.12f, .9f, Speed)) : 0;
            Move = Mathf.MoveTowards(Move, wantMove, dt * 7);
            float stepRate = Frequency;
            if (drivenPhase >= 0)
            {
                float moved = Mathf.Repeat(drivenPhase - Phase + .5f, 1) - .5f; Phase = drivenPhase;
                // The clip keeps the time, so the stride is sized to the rate it is really playing at.
                drivenRate = drivenRate <= 0 ? Frequency : Mathf.Lerp(drivenRate, Mathf.Clamp(moved / dt, Frequency * .4f, Frequency * 2.5f), 1 - Mathf.Exp(-20 * dt)); stepRate = drivenRate;
            }
            else if (Speed > .05f) Phase = Mathf.Repeat(Phase + Frequency * dt, 1);
            Air = Mathf.MoveTowards(Air, grounded ? 0 : 1, dt * (grounded ? 9 : 7));
            if (Speed > .15f) travel = Vector3.Slerp(travel, local / Speed, 1 - Mathf.Exp(-14 * dt)).normalized;

            if (grounded && !wasGrounded) Impact(Mathf.Clamp(-verticalSpeed * .22f, .5f, 2.6f));
            wasGrounded = grounded;
            float h = Mathf.Min(dt, .033f);
            squashVelocity += (-230 * squash - 21 * squashVelocity) * h; squash = Mathf.Clamp(squash + squashVelocity * h, -.3f, .12f);

            // ---- hips turn towards the travel direction; walking backwards keeps them facing forward
            float heading = Mathf.Atan2(travel.x, travel.z) * Mathf.Rad2Deg;
            if (Mathf.Abs(heading) > 100) heading -= Mathf.Sign(heading) * 180;
            HipYaw = Mathf.Lerp(HipYaw, quadruped ? 0 : Mathf.Clamp(heading * hipTurn, -48, 48) * Move, 1 - Mathf.Exp(-9 * dt));

            stepNow = stepRate;
            float stride = Mathf.Min(Speed * duty / Mathf.Max(.1f, stepRate), 1.4f * legLength);
            if (targets == null || targets.Length != legs.Length) { targets = new Vector3[legs.Length]; pitches = new float[legs.Length]; yaws = new float[legs.Length]; }
            for (int i = 0; i < legs.Length; i++) FootTarget(i, stride, duty, dt, verticalSpeed, out targets[i], out pitches[i], out yaws[i]);

            // ---- pelvis
            float unit = legLength / .9f, two = Mathf.PI * 2, mid = Phase - duty * .5f, live = Move * (1 - Air) * bodyMotion;
            Vector3 offset; float yaw, roll, pitch;
            if (quadruped)
            {
                // Trot bounces twice per cycle; gallop rocks the spine once.
                float bounce = Mathf.Lerp(Mathf.Cos(two * 2 * mid) * -.018f, Mathf.Sin(two * (Phase - .1f)) * .055f, Run);
                offset = new Vector3(0, bounce - .05f * Run, 0) * unit * live;
                pitch = Mathf.Lerp(Mathf.Sin(two * 2 * Phase) * 1.2f, Mathf.Sin(two * (Phase + .12f)) * 7.5f, Run) * live;
                yaw = Mathf.Sin(two * Phase) * 2.5f * live; roll = Mathf.Cos(two * Phase) * Mathf.Lerp(2.5f, 1.2f, Run) * live;
            }
            else
            {
                float rise = Mathf.Lerp(.024f, -.045f, Mathf.InverseLerp(.56f, .45f, duty)) * Mathf.Cos(two * 2 * mid);
                float side = -Mathf.Cos(two * mid) * Mathf.Lerp(.034f, .018f, Run);
                offset = (Quaternion.Euler(0, HipYaw, 0) * new Vector3(side, 0, 0) + Vector3.up * (rise - .02f - .045f * Run)) * unit * live;
                yaw = Mathf.Cos(two * Phase) * Mathf.Lerp(6, 9, Run) * Mathf.Clamp(travel.z, -1, 1) * live;
                roll = -Mathf.Cos(two * mid) * 3.2f * live; pitch = 0;
            }
            Vector3 push = Vector3.ClampMagnitude(new Vector3(Acceleration.x, 0, Acceleration.z) / 30, 1);
            float lean = quadruped ? 5 : 12;
            pitch += push.z * lean * bodyMotion * (1 - .5f * Air); roll += -push.x * lean * bodyMotion;
            if (!quadruped) { pitch += Mathf.Lerp(0, 5.5f, Run) * travel.z * Move * bodyMotion; roll += -travel.x * 4 * Move * Run * bodyMotion; }
            offset.y += squash * unit;
            PelvisYaw = yaw;

            if (weight <= 0.001f)
            {
                PelvisOffset = Vector3.zero; foreach (var leg in legs) { leg.plant = leg.foot.position; leg.plantYaw = Yaw; leg.stepping = false; }
                RaiseSteps(duty); return;
            }

            var before = pelvis.position;
            pelvis.position = before + Upright * offset * weight;
            Quaternion turn = Upright * Quaternion.Euler(0, HipYaw + yaw, 0) * Quaternion.Euler(pitch, 0, roll) * Quaternion.Inverse(Upright);
            pelvis.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * pelvis.rotation;

            // ---- sink until every standing foot can be reached
            float need = 0;
            for (int i = 0; i < legs.Length; i++)
            {
                var leg = legs[i]; Vector3 hip = leg.upper.position, foot = ToWorld(targets[i]);
                float limit = leg.Reach * .992f, flat = new Vector2(hip.x - foot.x, hip.z - foot.z).magnitude;
                float height = Mathf.Sqrt(Mathf.Max(.01f, limit * limit - flat * flat));
                need = Mathf.Max(need, hip.y - foot.y - height);
            }
            need = Mathf.Min(need, legLength * .28f) * (1 - Air);
            reachDrop = Mathf.Lerp(reachDrop, need, 1 - Mathf.Exp(-(need > reachDrop ? 45 : 14) * dt));
            pelvis.position += Vector3.down * reachDrop * weight;
            PelvisOffset = pelvis.position - before;

            for (int i = 0; i < legs.Length; i++) Solve(legs[i], ToWorld(targets[i]), pitches[i], yaws[i], weight);
            RaiseSteps(duty);
        }

        float Offset(Leg leg) => Mathf.Lerp(leg.walkOffset, leg.runOffset, Run);

        void FootTarget(int index, float stride, float duty, float dt, float verticalSpeed, out Vector3 target, out float pitch, out float yaw)
        {
            var leg = legs[index];
            float unit = legLength / .9f, p = Mathf.Repeat(Phase + Offset(leg), 1), x, lift, tilt;
            float heel = quadruped ? .5f : 1;
            leg.flat = p > duty * .25f && p < duty * .52f && Move > .95f && Air <= 0;
            if (p < duty)
            {
                float u = p / duty; x = stride * (.5f - u); lift = 0;
                tilt = u < .22f ? Mathf.Lerp(-17, 0, u / .22f) : u > .55f ? Mathf.Lerp(0, 42, Mathf.Pow((u - .55f) / .45f, 1.5f)) : 0;
            }
            else
            {
                float u = (p - duty) / (1 - duty), u2 = u * u, u3 = u2 * u;
                float slope = -Mathf.Min((1 - duty) / duty * stride, stride * .7f);
                x = (2 * u3 - 3 * u2 + 1) * (-.5f * stride) + (u3 - 2 * u2 + u) * slope + (-2 * u3 + 3 * u2) * (.5f * stride) + (u3 - u2) * slope;
                lift = Mathf.Sin(Mathf.PI * Mathf.Pow(u, .8f)) * Mathf.Lerp(.09f, quadruped ? .2f : .27f, Run) * unit * Mathf.Clamp01(Speed / 1.2f);
                tilt = u < .25f ? Mathf.Lerp(42, 58, u / .25f) : Mathf.Lerp(58, -17, Mathf.SmoothStep(0, 1, (u - .25f) / .6f));
            }
            tilt *= heel * Mathf.Clamp01(Speed / 1.5f);
            float footLength = .16f * unit * heel;
            lift += footLength * Mathf.Sin(Mathf.Max(0, tilt) * Mathf.Deg2Rad);
            Vector3 walk = new Vector3(leg.rest.x * Mathf.Lerp(1, .62f, quadruped ? Run * .5f : Run), leg.rest.y + lift, leg.rest.z) + travel * x;
            float walkYaw = HipYaw * .85f;
            if (Move > .3f && Air <= .3f)
            {
                Vector3 nominal = ToWorld(walk);
                if (p < duty)
                {
                    if (!leg.pinned) { leg.pinned = true; leg.pin = nominal + leg.slip; leg.pinYaw = Yaw + walkYaw + leg.slipYaw; }
                    leg.slip = leg.pin - nominal; leg.slip.y = 0; leg.slipYaw = Mathf.DeltaAngle(Yaw + walkYaw, leg.pinYaw);
                    // Let go only when holding on would tear the leg out of its socket.
                    if (leg.slip.magnitude > legLength * .3f) { leg.slip = Vector3.ClampMagnitude(leg.slip, legLength * .3f); leg.pin = nominal + leg.slip; }
                    if (Mathf.Abs(leg.slipYaw) > 32) { leg.slipYaw = Mathf.Clamp(leg.slipYaw, -32, 32); leg.pinYaw = Yaw + walkYaw + leg.slipYaw; }
                }
                else
                {
                    float left = 1 - (p - duty) / (1 - duty), fade = Mathf.Clamp01(1 - dt * stepNow / ((1 - duty) * Mathf.Max(.05f, left * .8f)));
                    leg.pinned = false; leg.slip *= fade; leg.slipYaw *= fade;
                }
                walk += Quaternion.Inverse(Upright) * leg.slip; walkYaw += leg.slipYaw;
            }
            else { leg.pinned = false; leg.slip = Vector3.zero; leg.slipYaw = 0; }

            // ---- standing: the feet stay where they are and take a step only when the body has turned or drifted away
            Vector3 stand = leg.stance; float standYaw = 0, standTilt = 0;
            if (idleSteps)
            {
                Vector3 home = ToWorld(leg.stance);
                if (Move > .6f || Air > .4f) { leg.plant = ToWorld(new Vector3(walk.x, leg.rest.y, walk.z)); leg.plantYaw = Yaw + walkYaw; leg.stepping = false; }
                else if (!leg.stepping)
                {
                    bool free = true; foreach (var other in legs) if (other != leg && other.stepping && other.step < .75f) free = false;
                    Vector3 away = home - leg.plant; away.y = 0;
                    if (free && (away.magnitude > legLength * .17f || Mathf.Abs(Mathf.DeltaAngle(leg.plantYaw, Yaw)) > 26))
                    { leg.stepping = true; leg.step = 0; leg.stepFrom = leg.plant; leg.stepFromYaw = leg.plantYaw; }
                }
                Vector3 at = leg.plant; float yawAt = leg.plantYaw, up = 0;
                if (leg.stepping)
                {
                    leg.step += dt / .27f; float e = Mathf.SmoothStep(0, 1, leg.step);
                    at = Vector3.Lerp(leg.stepFrom, home, e); yawAt = Mathf.LerpAngle(leg.stepFromYaw, Yaw, e); up = Mathf.Sin(Mathf.PI * Mathf.Clamp01(leg.step));
                    standTilt = up * 16;
                    if (leg.step >= 1) { leg.stepping = false; leg.plant = home; leg.plantYaw = Yaw; at = home; yawAt = Yaw; up = 0; standTilt = 0; if (Move < .3f) Footfall?.Invoke(index, .25f); }
                }
                stand = ToLocal(at); stand.y = leg.stance.y + up * .075f * unit; standYaw = Mathf.DeltaAngle(Yaw, yawAt);
            }
            target = Vector3.Lerp(stand, walk, Move); pitch = Mathf.Lerp(standTilt, tilt, Move); yaw = Mathf.LerpAngle(standYaw, walkYaw, Move);

            // ---- in the air: one knee up while rising, legs reaching down while falling
            if (Air > 0 && !quadruped)
            {
                float falling = Mathf.InverseLerp(2, -5, verticalSpeed); bool front = index == 0;
                Vector3 tuck = leg.rest + new Vector3(0, front ? .40f : .22f, front ? .22f : -.24f) * unit;
                Vector3 reach = leg.rest + new Vector3(0, front ? .06f : .12f, front ? .14f : -.12f) * unit;
                float e = Mathf.SmoothStep(0, 1, Air);
                target = Vector3.Lerp(target, Vector3.Lerp(tuck, reach, falling), e); pitch = Mathf.Lerp(pitch, Mathf.Lerp(front ? 22 : 48, 14, falling), e); yaw = Mathf.LerpAngle(yaw, 0, e);
            }

            if (followGround && Air < .5f)
            {
                Vector3 above = ToWorld(new Vector3(target.x, 0, target.z)) + Vector3.up * legLength * .7f;
                float floor = Physics.Raycast(above, Vector3.down, out var hit, legLength * 1.15f, groundMask, QueryTriggerInteraction.Ignore) ? Mathf.Clamp(hit.point.y - root.position.y, -.32f, .32f) : 0;
                leg.ground = Mathf.Lerp(leg.ground, floor, 1 - Mathf.Exp(-18 * dt));
                target.y += leg.ground * (1 - Air);
            }
        }

        void RaiseSteps(float duty)
        {
            for (int i = 0; i < legs.Length; i++)
            {
                bool down = Mathf.Repeat(Phase + Offset(legs[i]), 1) < duty;
                if (down && !legs[i].down && Move > .35f) Footfall?.Invoke(i, Mathf.Clamp01(.35f + Speed * .09f));
                legs[i].down = down;
            }
        }

        void Solve(Leg leg, Vector3 target, float pitch, float yaw, float weight)
        {
            Quaternion upperWas = leg.upper.rotation, lowerWas = leg.lower.rotation, footWas = leg.foot.rotation;
            Vector3 delta = target - leg.upper.position; if (delta.sqrMagnitude < 1e-6f) return;
            float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(leg.a - leg.b) + .001f, leg.Reach * .9985f);
            Vector3 along = delta.normalized;
            Vector3 hint = Upright * Quaternion.Euler(0, yaw, 0) * leg.bend;
            Vector3 bend = Vector3.ProjectOnPlane(hint, along); if (bend.sqrMagnitude < 1e-5f) bend = Vector3.ProjectOnPlane(root.forward, along); bend.Normalize();
            float reach = (leg.a * leg.a + distance * distance - leg.b * leg.b) / (2 * distance);
            Vector3 knee = leg.upper.position + along * reach + bend * Mathf.Sqrt(Mathf.Max(0, leg.a * leg.a - reach * reach));
            leg.upper.rotation = Quaternion.FromToRotation(leg.lower.position - leg.upper.position, knee - leg.upper.position) * leg.upper.rotation;
            leg.lower.rotation = Quaternion.FromToRotation(leg.foot.position - leg.lower.position, leg.upper.position + along * distance - leg.lower.position) * leg.lower.rotation;
            leg.foot.rotation = Upright * Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(pitch, 0, 0) * leg.restRotation;
            if (weight >= .999f) return;
            Quaternion u = leg.upper.rotation, l = leg.lower.rotation, f = leg.foot.rotation;
            leg.upper.rotation = Quaternion.Slerp(upperWas, u, weight); leg.lower.rotation = Quaternion.Slerp(lowerWas, l, weight); leg.foot.rotation = Quaternion.Slerp(footWas, f, weight);
        }
    }
}
