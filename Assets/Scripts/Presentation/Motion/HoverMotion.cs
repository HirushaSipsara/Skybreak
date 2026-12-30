using UnityEngine;
using Skybreak.Combat;

namespace Skybreak.Presentation
{
    /// <summary>
    /// Gives a flying character mass: it tips into acceleration, banks through turns, overshoots a little when it stops and
    /// never hangs perfectly still. Works on two pivots inserted above the model, so clips, sensors and colliders are untouched.
    /// Added at run time by <see cref="CharacterMotionSetup"/>.
    /// </summary>
    [DefaultExecutionOrder(150)]
    [DisallowMultipleComponent]
    public sealed class HoverMotion : MonoBehaviour
    {
        public Transform model, facing;
        public float maxTilt = 24, drift = .05f, agility = 1;

        public float Speed { get; private set; }
        public Vector3 LocalAcceleration { get; private set; }

        Transform pivot;
        DamageSink sink;
        Vector3 previous, velocity, tilt, tiltSpeed, sway, swaySpeed, home;
        float lastYaw, turnRate, seed, lastHealth, glance, glanceUntil;

        public void Build(Transform body, Transform heading, float tiltLimit, float driftDistance, float quickness)
        {
            model = body; facing = heading; maxTilt = tiltLimit; drift = driftDistance; agility = quickness;
            var bounds = new Bounds(); bool any = false;
            void Include(Bounds b) { if (any) bounds.Encapsulate(b); else { bounds = b; any = true; } }
            foreach (var r in body.GetComponentsInChildren<Renderer>())
            {
                // Imported skins can report bounds many times too large, so a skinned body is measured by its bones.
                if (r is SkinnedMeshRenderer skin) { foreach (var bone in skin.bones) if (bone != null) Include(new Bounds(bone.position, Vector3.zero)); }
                else if (r is MeshRenderer) Include(r.bounds);
            }
            // pivot turns about the middle of the body; holder keeps the model's own local transform exactly as it was.
            pivot = new GameObject("Hover motion").transform; pivot.SetParent(body.parent, false);
            pivot.position = any ? bounds.center : body.position; home = pivot.localPosition;
            var holder = new GameObject("Hover holder").transform; holder.SetParent(pivot, false); holder.localPosition = -home;
            body.SetParent(holder, false);
            sink = GetComponent<DamageSink>(); lastHealth = sink != null ? sink.Health : 0;
            previous = transform.position; lastYaw = facing.eulerAngles.y; seed = Mathf.Repeat(transform.position.x * 2.3f + transform.position.z, 20);
        }

        /// <summary>A knock from firing or being hit, in degrees per second about the character's own axes.</summary>
        public void Kick(Vector3 degreesPerSecond, Vector3 metresPerSecond) { tiltSpeed += degreesPerSecond; swaySpeed += metresPerSecond; }

        void LateUpdate()
        {
            if (pivot == null) return;
            float dt = Mathf.Min(PresentationClock.Delta, .033f); if (dt <= 0) return;
            float now = PresentationClock.Now + seed;
            Vector3 movement = transform.position - previous; previous = transform.position; movement.y = 0;
            Vector3 measured = movement.magnitude > 2 || Time.deltaTime <= 0 ? Vector3.zero : movement / Time.deltaTime;
            Vector3 was = velocity; velocity = Vector3.Lerp(velocity, measured, 1 - Mathf.Exp(-9 * dt));
            Quaternion level = Quaternion.Euler(0, facing.eulerAngles.y, 0);
            Vector3 v = Quaternion.Inverse(level) * velocity, a = Quaternion.Inverse(level) * ((velocity - was) / dt);
            LocalAcceleration = Vector3.Lerp(LocalAcceleration, a, 1 - Mathf.Exp(-12 * dt)); Speed = velocity.magnitude;
            float yaw = facing.eulerAngles.y; turnRate = Mathf.Lerp(turnRate, Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw) / dt, -360, 360), 1 - Mathf.Exp(-9 * dt)); lastYaw = yaw;

            bool alive = sink == null || sink.Alive;
            float still = alive ? Mathf.Clamp01(1 - Speed / 1.5f) : 0;
            if (sink != null) { if (sink.Health < lastHealth - .01f && alive) Kick(new Vector3(-150, Mathf.Sin(now * 91) * 120, Mathf.Sin(now * 57) * 160), new Vector3(0, -.5f, -.7f)); lastHealth = sink.Health; }

            // Now and then it looks around, the way something curious would.
            if (now > glanceUntil) { glanceUntil = now + 1.6f + Mathf.Repeat(now * 7.31f, 2.4f); glance = still > .8f && Mathf.Repeat(now * 3.7f, 1) > .45f ? (Mathf.Repeat(now * 5.3f, 1) - .5f) * 44 : 0; }
            Vector3 want = alive ? new Vector3(
                Mathf.Clamp(v.z * 2.1f + LocalAcceleration.z * 1.5f, -maxTilt, maxTilt) + Mathf.Sin(now * 1.1f) * 1.6f * still,
                glance * still,
                Mathf.Clamp(-v.x * 2.1f - LocalAcceleration.x * 1.5f - turnRate * .07f, -maxTilt, maxTilt) + Mathf.Sin(now * .83f + 2) * 2.0f * still - glance * .18f * still) : new Vector3(14, 0, 9);
            // Slightly under-damped, so stopping reads as settling rather than freezing.
            float stiffness = 95 * agility, damping = 11.5f * Mathf.Sqrt(agility);
            tiltSpeed += ((want - tilt) * stiffness - tiltSpeed * damping) * dt; tilt += tiltSpeed * dt;
            Vector3 float3 = new Vector3(Mathf.Sin(now * .71f) * .6f + Mathf.Sin(now * 1.63f) * .4f, Mathf.Sin(now * 1.19f + 1) * .7f + Mathf.Sin(now * 2.3f) * .3f, Mathf.Sin(now * .93f + 3) * .6f) * drift * (alive ? 1 : 0);
            Vector3 lag = Vector3.ClampMagnitude(-LocalAcceleration * .011f, .16f); lag.y = -Mathf.Min(.06f, Mathf.Abs(turnRate) * .0002f);
            swaySpeed += ((float3 + lag - sway) * 70 - swaySpeed * 10) * dt; sway += swaySpeed * dt;

            Quaternion parent = pivot.parent.rotation, body = level * Quaternion.Euler(tilt.x, tilt.y, tilt.z) * Quaternion.Inverse(level);
            pivot.localRotation = Quaternion.Inverse(parent) * body * parent;
            pivot.localPosition = home + pivot.parent.InverseTransformVector(level * sway);
        }
    }
}
