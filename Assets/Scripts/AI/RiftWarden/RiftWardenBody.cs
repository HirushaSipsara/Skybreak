using UnityEngine;

namespace Skybreak.AI.RiftWarden
{
    // His body as a target. Only the two arms and the core have damage colliders of their own; without this a shot at the chest,
    // the head or the legs went straight through him and hurt nothing.
    public sealed partial class RiftWardenBrain
    {
        [Tooltip("Share of a hit that still counts when it strikes his body instead of an arm or the core.")]
        [Range(0, 1)] public float armBodyShare = .5f, coreBodyShare = .6f;
        const float BodyFrom = .25f, BodyTo = 3.35f, BodyReach = .72f, CrystalBodyReach = 1.05f, StaggerRest = .8f;
        float staggerSeconds;
        public int BodyHits { get; private set; }
        public int Staggers { get; private set; }
        public bool Targetable => Action != RiftAction.Dying && !Defeated;

        /// <summary>Where a shot meets his body. In crystal form the crystal arms and shoulders count as body too.</summary>
        public bool BodyOnRay(Ray ray, float length, out float along)
        {
            along = 0; if (!Targetable) return false;
            Vector3 low = transform.position + Vector3.up * BodyFrom, axis = Vector3.up * (BodyTo - BodyFrom), way = ray.direction.normalized, between = ray.origin - low;
            float a = Vector3.Dot(axis, axis), b = Vector3.Dot(way, axis), c = Vector3.Dot(way, between), f = Vector3.Dot(axis, between), bottom = a - b * b, up = 0;
            float t = bottom > 1e-5f ? Mathf.Clamp((b * f - c * a) / bottom, 0, length) : 0;
            for (int i = 0; i < 2; i++) { up = Mathf.Clamp01((b * t + f) / a); t = Mathf.Clamp(Vector3.Dot(low + axis * up - ray.origin, way), 0, length); }
            float miss = (ray.origin + way * t - low - axis * up).magnitude; if (miss > (CrystalForm ? CrystalBodyReach : BodyReach)) return false;
            // The mark belongs on his skin, not on the middle of him.
            along = Mathf.Max(0, t - Mathf.Sqrt(Mathf.Max(0, .16f - miss * miss))); return true;
        }

        /// <summary>A hit on the body: the core feels it in the last phase, before that the arm on that side does. Returns the health it took.</summary>
        public float BodyHit(float amount, Vector3 at, bool pierces = false)
        {
            if (CoreExposed) return Hurt(RiftPart.Core, amount * coreBodyShare, pierces);
            var side = transform.InverseTransformPoint(at).x < 0 ? RiftPart.LeftArm : RiftPart.RightArm;
            if (!CanDamage(side)) side = side == RiftPart.LeftArm ? RiftPart.RightArm : RiftPart.LeftArm;
            return Hurt(side, amount * armBodyShare, false);
        }
        float Hurt(RiftPart part, float amount, bool pierces)
        {
            float before = PartHealth(part); DamagePart(part, amount, pierces); float took = before - PartHealth(part); if (took > 0) BodyHits++; return took;
        }

        /// <summary>Struck by the dawn beam: whatever he was doing breaks off, and the crystals in the air fall apart.</summary>
        public void Stagger(float seconds)
        {
            if (!CrystalForm || !Targetable) return;
            Staggers++; staggerSeconds = seconds; signals.Clear(); if (arts != null) arts.BreakAll(); System.Array.Clear(petals, 0, petals.Length);
            Enter(RiftAction.Staggered); Decision = "Staggered by the dawn beam";
        }
    }
}
