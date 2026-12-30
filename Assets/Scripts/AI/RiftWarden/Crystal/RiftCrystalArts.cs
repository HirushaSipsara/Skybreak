using System;
using System.Collections.Generic;
using Skybreak.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Skybreak.AI.RiftWarden
{
    public enum CrystalEnd { None, Hit, Wall, ShotDown, Gone }

    /// <summary>One flying crystal: a dagger from his hand, or a petal from the halo.</summary>
    public sealed class FlyingCrystal
    {
        public int id, slot;
        public bool petal, launched, over;
        public Vector3 position, velocity, endNormal;
        public float age, flown, homing;
        public CrystalEnd end;
        public RiftRangeBand band;
        public CrystalTarget target;                    // only petals can be shot down, and only while they hover
        public RiftAttackKind Kind => petal ? RiftAttackKind.PetalStorm : RiftAttackKind.CrystalVolley;
    }

    /// <summary>A crack that runs along the floor and erupts, place by place.</summary>
    public sealed class RiftCrack
    {
        public readonly List<Vector3> places = new List<Vector3>();
        public int erupted;
        public float age;                               // from the moment the path is fixed
        public bool Over => erupted >= places.Count;
    }

    /// <summary>A hovering petal the player can shoot. It is not an agent, so nobody aims at it or counts it as an enemy.</summary>
    public sealed class CrystalTarget : DamageSink
    {
        float health = 1;
        public override Allegiance Team => Allegiance.Hostile;
        public override float Health => health;
        public override float MaximumHealth => 1;
        public override Vector3 AimPoint => transform.position;
        public override void ReceiveDamage(float amount, Transform source) { if (amount > 0) health = 0; }
        public void Whole() => health = 1;
        protected override void OnEnable() { }
        protected override void OnDisable() { }
    }

    /// <summary>
    /// The things the crystal form throws: where they are, what they strike and how hard. RiftWardenBrain starts them and
    /// is told the result of every one (that is what the attack learner learns from); RiftCrystalFx only draws them.
    /// </summary>
    public sealed class RiftCrystalArts
    {
        // Volley: daggers from the raised hand.          Storm: the halo's petals, one after another.
        public const float DaggerSpeed = 17, DaggerRadius = .18f, DaggerDamage = .06f, PetalSpeed = 14, PetalRadius = .2f, PetalDamage = .05f;
        public const float PetalTurn = 40, PetalHoming = .4f, Reach = 30;
        // Rift: a crack along the floor.                 Sweep: the blade arm.
        public const float CrackWarning = .6f, CrackStep = .065f, CrackSpacing = 1.45f, CrackRadius = 1.0f, CrackDamage = .2f, JumpHeight = 1.05f;
        public const int CrackPlaces = 9;
        public const float SweepReach = 3.4f, SweepDamage = .22f;

        public readonly List<FlyingCrystal> flying = new List<FlyingCrystal>();
        public readonly List<RiftCrack> cracks = new List<RiftCrack>();
        public event Action<FlyingCrystal, bool> Finished;      // the crystal, and whether it struck the player
        public event Action<bool> CrackFinished;                // whether any of the cracks struck the player
        public event Action<Vector3> Erupted;
        public int Launched { get; private set; }
        public int Hits { get; private set; }

        readonly Transform self; readonly Func<DamageSink> player; readonly float floor;
        readonly RaycastHit[] hits = new RaycastHit[24]; readonly Collider[] near = new Collider[24];
        readonly List<DamageSink> struck = new List<DamageSink>(); bool cracksHitPlayer;
        readonly Stack<CrystalTarget> spare = new Stack<CrystalTarget>(); GameObject host; int nextId;

        public RiftCrystalArts(Transform self, Func<DamageSink> player, float floor) { this.self = self; this.player = player; this.floor = floor; }

        // ------------------------------------------------------------------ crystals in the air
        public FlyingCrystal Launch(Vector3 from, Vector3 at, RiftRangeBand band)
        {
            var c = new FlyingCrystal { id = nextId++, position = from, band = band, launched = true, velocity = (at - from).normalized * DaggerSpeed };
            flying.Add(c); Launched++; return c;
        }
        public FlyingCrystal Raise(int slot, Vector3 at, RiftRangeBand band)
        {
            var c = new FlyingCrystal { id = nextId++, slot = slot, petal = true, position = at, band = band, target = Target() };
            c.target.transform.position = at; flying.Add(c); return c;
        }
        public void Release(FlyingCrystal c, Vector3 at)
        {
            if (c == null || c.over || c.launched) return;
            c.launched = true; c.velocity = (at - c.position).normalized * PetalSpeed; c.homing = PetalHoming; Return(c); Launched++;
        }

        // ------------------------------------------------------------------ cracks in the floor
        public void OpenCracks() { struck.Clear(); cracksHitPlayer = false; }
        /// <summary>A path of places from the Warden outwards. It ends early at a wall or where nobody can stand.</summary>
        public RiftCrack Crack(Vector3 from, Vector3 direction, NavMeshQueryFilter filter)
        {
            var crack = new RiftCrack(); direction.y = 0; direction.Normalize(); Vector3 last = from + Vector3.up * .6f;
            for (int i = 0; i < CrackPlaces; i++)
            {
                Vector3 at = from + direction * (1.9f + i * CrackSpacing); at.y = floor;
                if (!NavMesh.SamplePosition(at, out var ground, .9f, filter)) break;
                at.y = ground.position.y; Vector3 now = at + Vector3.up * .6f;
                if (Physics.Linecast(last, now, ~(1 << 8), QueryTriggerInteraction.Ignore)) break;
                crack.places.Add(at); last = now;
            }
            if (crack.places.Count > 0) cracks.Add(crack); return crack;
        }

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var c = flying[i]; c.age += dt;
                if (!c.launched)
                {
                    if (c.target != null) { c.target.transform.position = c.position; if (!c.target.Alive) End(c, CrystalEnd.ShotDown, Vector3.up, false); }
                }
                else Fly(c, dt);
                if (c.over) flying.RemoveAt(i);
            }
            if (cracks.Count > 0) Run(dt);
        }

        void Fly(FlyingCrystal c, float dt)
        {
            var aim = player();
            if (c.homing > 0 && aim != null && aim.Alive)
            {
                c.homing -= dt; Vector3 to = aim.transform.position + Vector3.up * 1.2f - c.position;
                c.velocity = Vector3.RotateTowards(c.velocity, to.normalized * PetalSpeed, PetalTurn * Mathf.Deg2Rad * dt, 0);
            }
            float step = c.velocity.magnitude * dt; Vector3 way = c.velocity.normalized;
            int n = Physics.SphereCastNonAlloc(c.position, c.petal ? PetalRadius : DaggerRadius, way, hits, step, ~0, QueryTriggerInteraction.Ignore);
            float closest = float.PositiveInfinity; DamageSink target = null; Vector3 normal = -way; bool any = false;
            for (int i = 0; i < n; i++)
            {
                var hit = hits[i]; if (hit.collider.transform.IsChildOf(self) || hit.distance >= closest) continue;
                var sink = hit.collider.GetComponentInParent<DamageSink>();
                // Loose debris lies on the actor layer too; crystals pass it, and each other.
                if (sink == null ? hit.collider.gameObject.layer == 8 : sink.Team == Allegiance.Hostile || !sink.Alive) continue;
                closest = hit.distance; target = sink; any = true; if (hit.distance > 0) normal = hit.normal;
            }
            if (!any) { c.position += way * step; c.flown += step; if (c.flown > Reach) End(c, CrystalEnd.Gone, -way, false); return; }
            c.position += way * closest; bool hitPlayer = target != null && target == aim;
            if (target != null) { Hits++; target.ReceiveDamage(target.MaximumHealth * (c.petal ? PetalDamage : DaggerDamage), self); }
            End(c, target != null ? CrystalEnd.Hit : CrystalEnd.Wall, normal, hitPlayer);
        }

        void Run(float dt)
        {
            bool all = true;
            foreach (var crack in cracks)
            {
                crack.age += dt;
                while (!crack.Over && crack.age >= CrackWarning + crack.erupted * CrackStep) { Erupt(crack.places[crack.erupted]); crack.erupted++; }
                all &= crack.Over;
            }
            if (!all) return;
            cracks.Clear(); CrackFinished?.Invoke(cracksHitPlayer);
        }
        void Erupt(Vector3 at)
        {
            Erupted?.Invoke(at);
            int n = Physics.OverlapSphereNonAlloc(at + Vector3.up * .65f, CrackRadius + .5f, near, 1 << 8, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var sink = near[i].GetComponentInParent<DamageSink>();
                if (sink == null || !sink.Alive || sink.Team == Allegiance.Hostile || sink.Team == Allegiance.Neutral || struck.Contains(sink)) continue;
                Vector3 feet = sink.transform.position, flat = feet - at; flat.y = 0;
                if (feet.y > at.y + JumpHeight || flat.magnitude > CrackRadius) continue;      // jumped, or stepped aside
                struck.Add(sink); if (sink == player()) cracksHitPlayer = true;
                sink.ReceiveDamage(sink.MaximumHealth * CrackDamage, self);
            }
        }

        // ------------------------------------------------------------------ endings
        void End(FlyingCrystal c, CrystalEnd end, Vector3 normal, bool hitPlayer)
        {
            if (c.over) return; c.over = true; c.end = end; c.endNormal = normal; Return(c); Finished?.Invoke(c, hitPlayer);
        }
        /// <summary>His death: everything in the air breaks, nothing more erupts.</summary>
        public void BreakAll() { foreach (var c in flying) { c.over = true; c.end = CrystalEnd.Gone; c.endNormal = Vector3.up; Return(c); } flying.Clear(); cracks.Clear(); }
        /// <summary>A crystal that was never thrown (the attack was cut short).</summary>
        public void DropHovering() { for (int i = flying.Count - 1; i >= 0; i--) if (!flying[i].launched) { var c = flying[i]; c.over = true; c.end = CrystalEnd.Gone; Return(c); flying.RemoveAt(i); } }

        public void Forget() { BreakAll(); Launched = Hits = 0; }

        CrystalTarget Target()
        {
            CrystalTarget t = null; while (t == null && spare.Count > 0) t = spare.Pop();
            if (t == null)
            {
                if (host == null) host = new GameObject("Petal targets");
                var go = new GameObject("Petal target") { layer = 8 }; go.transform.SetParent(host.transform, false); go.AddComponent<SphereCollider>().radius = .34f; t = go.AddComponent<CrystalTarget>();
            }
            t.Whole(); t.gameObject.SetActive(true);
            var solid = t.GetComponent<Collider>(); var aim = player(); var walker = aim != null ? aim.GetComponent<Collider>() : null; if (walker != null) Physics.IgnoreCollision(solid, walker);
            return t;
        }
        void Return(FlyingCrystal c) { if (c.target == null) return; c.target.gameObject.SetActive(false); spare.Push(c.target); c.target = null; }
        public void Dispose() { flying.Clear(); cracks.Clear(); if (host != null) UnityEngine.Object.Destroy(host); }
    }
}
