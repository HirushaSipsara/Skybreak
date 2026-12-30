using System;
using Skybreak.AI.Algorithms.Bandit;
using Skybreak.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Skybreak.AI.RiftWarden
{
    // The final phase. He no longer jumps at the player: he walks around them and fights with crystal.
    //   CrystalVolley  raises his hand, takes aim, and shoots a burst of crystal daggers
    //   PetalStorm     lifts the petals of his halo overhead and throws them one by one (they can be shot down first)
    //   CrystalRift    drives his blade arm down; a crack runs along the floor and erupts (three cracks below half health)
    //   CrystalSweep   a wide cut with the blade arm when the player is close
    //   Slam           the old teleport and slam, kept as a rare last stand
    // Which one comes next is still decided by the same layers: the attack learner's beliefs, the expectimax planner over the
    // player's learned answers, and the director's temperament and fairness.
    public sealed partial class RiftWardenBrain
    {
        [Tooltip("Fight the final phase with crystal attacks. Off = the original exposed-core phase (teleport and slam).")]
        public bool crystalForm = true;
        /// <summary>Share of a hit that reaches the core through the crystal. The Sunlance goes through it (Player/Sunlance).</summary>
        [Range(.1f, 1)] public float crystalArmour = .33f;
        /// <summary>He has been remade and fights with crystal.</summary>
        public bool CrystalForm => crystalForm && CoreExposed;
        /// <summary>An attack he can walk during.</summary>
        public bool WalkingAttack => Action == RiftAction.CrystalVolley || Action == RiftAction.PetalStorm;
        public bool CrystalAttack => Action >= RiftAction.CrystalVolley && Action <= RiftAction.CrystalSweep;

        // The beats of each attack, in seconds from its start.
        public const float VolleyAim = .85f, VolleyGap = .26f, StormRise = 1.05f, StormGap = .2f, RiftLock = .35f, RiftEnd = 1.75f, SweepStrike = .7f, SweepEnd = 1.35f;
        public const float VolleyCooldown = 5.5f, StormCooldown = 12, RiftCooldown = 5.5f, SweepCooldown = 3.4f, LastStandCooldown = 20, LastStandBelow = .45f;
        public const int VolleyShots = 5, StormPetals = 8;
        /// <summary>How far outside the arena the player can still be shot at: leaving the circle is no longer a hiding place.</summary>
        public const float CrystalReach = 9;
        /// <summary>He walks for at least this long between two attacks.</summary>
        const float Breather = .55f, SearchStep = 40, SearchRing = 7, ArmLength = 3.2f;
        const float WalkRange = 6.5f, CastSpeed = 2.1f, VolleyLead = .2f;

        RiftCrystalArts arts;
        public RiftCrystalArts Arts => arts ??= NewArts();
        /// <summary>Where the raised hand points now. Presentation aims the arm and the sight line at it.</summary>
        public Vector3 CrystalAim { get; private set; }
        /// <summary>Seconds into the current attack.</summary>
        public float ActionClock => clock;
        public int VolleyCount { get; private set; }
        public int CrystalAttacks { get; private set; }
        public bool Wounded => CoreHealth < coreMaximum * .5f;
        float volleyReady, stormReady, riftReady, sweepReady, standReady, baseSpeed, stepAt, sideUntil, breatherUntil, searchAt; float searchAngle; int side = 1, sinceStand, fired; RiftRangeBand riftBand;
        readonly FlyingCrystal[] petals = new FlyingCrystal[StormPetals];

        RiftCrystalArts NewArts()
        {
            var made = new RiftCrystalArts(transform, () => playerVitals, arenaCentre.y);
            made.Finished += (c, hit) => learner.Record(c.Kind, c.band, hit);
            made.CrackFinished += hit => learner.Record(RiftAttackKind.CrystalRift, riftBand, hit);
            return made;
        }

        void WakeCrystal()
        {
            float now = Time.time; volleyReady = now; riftReady = now + 2.5f; stormReady = now + 6; sweepReady = now; standReady = now + 12; sinceStand = 0;
            side = model.StrafeBias >= 0 ? 1 : -1;
        }
        void ResetCrystal()
        {
            if (arts != null) arts.Forget(); System.Array.Clear(petals, 0, petals.Length); CrystalAttacks = 0; volleyReady = stormReady = riftReady = sweepReady = standReady = 0; Stride(false);
        }

        // ------------------------------------------------------------------ choosing
        void ChooseCrystal(float range)
        {
            float now = Time.time;
            if (CoreHealth < coreMaximum * LastStandBelow && now >= standReady && sinceStand >= 3 && director.Mood != RiftMood.Mercy)
            { standReady = now + LastStandCooldown; sinceStand = 0; Enter(RiftAction.CoreTeleport); Decision = "Last stand / teleport then warned slam"; return; }
            var band = RiftAttackLearner.Band(range);
            var state = new RiftFightState { band = band, crystal = true, volleyIn = Wait(volleyReady), stormIn = Wait(stormReady), riftIn = Wait(riftReady), sweepIn = Wait(sweepReady) };
            double RootBonus(RiftMove m)
            {
                if (m == RiftMove.Sweep && range > RiftCrystalArts.SweepReach - .3f) return double.NegativeInfinity;
                if (m == RiftMove.Volley && range < ArmLength) return double.NegativeInfinity;   // nobody can step aside at arm's length
                if (m == RiftMove.Approach || m == RiftMove.Hold) return 0;
                var kind = RiftComboPlanner.Kind(m); var belief = learner.Belief(kind, band);
                return (belief.Sample(rng) - belief.Mean) * planner.Payoff(kind);
            }
            var plan = planner.Plan(state, model, learner, T, model.DamageRate(now), coreMaximum, RootBonus);
            string why = $" / plan: {planner.PlannedLine} (value {plan.Value:F1}, {plan.NodesVisited} nodes)";
            switch (plan.HasAction ? plan.Best : RiftMove.Hold)
            {
                case RiftMove.Volley: Enter(RiftAction.CrystalVolley); Decision = "Crystal volley" + why; break;
                case RiftMove.Storm: Enter(RiftAction.PetalStorm); Decision = "Petal storm" + why; break;
                case RiftMove.Rift: Enter(RiftAction.CrystalRift); Decision = "Crystal rift" + why; break;
                case RiftMove.Sweep: Enter(RiftAction.CrystalSweep); Decision = "Crystal sweep" + why; break;
                case RiftMove.Approach: Decision = (motor.MoveTo(CutOffPoint(), WalkRange) ? "Closing in" : "Route blocked") + why; break;
                default: Walk(Time.deltaTime); Decision = "Circling" + why; break;
            }
        }
        /// <summary>Out of sight: first to where the player was last seen, then around the arena until he finds them again.</summary>
        void Search()
        {
            if (Time.time < searchAt) return; searchAt = Time.time + .3f;
            Vector3 seen = perception.LastSeen, flat = seen - arenaCentre; flat.y = 0; seen = arenaCentre + Vector3.ClampMagnitude(flat, arenaRadius - 1.5f);
            if (Time.time - perception.SeenAt < 2.5f && Planar(seen, transform.position) > 1.5f && motor.MoveTo(seen, 1)) { searchAngle = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg; Turn(); Decision = "Hunting / going to where the player was last seen"; return; }
            for (int i = 0; i < 4; i++)
            {
                Vector3 to = arenaCentre + Quaternion.Euler(0, searchAngle, 0) * Vector3.forward * SearchRing;
                if (Planar(to, transform.position) > 1.6f && motor.MoveTo(to, .5f)) { Turn(); Decision = "Hunting / circling the arena until the player is in sight"; return; }
                searchAngle += side * SearchStep;
            }
        }
        void Turn() { Vector3 way = motor.Agent.velocity; if (way.sqrMagnitude > .2f) Face(transform.position + way * 5, .3f); }
        static float Wait(float ready) => Mathf.Max(0, ready - Time.time);

        /// <summary>Walks around the player at fighting distance, facing them, and changes direction now and then.</summary>
        void Walk(float dt)
        {
            if (Time.time < stepAt) return; stepAt = Time.time + .3f;
            Vector3 away = transform.position - player.position; away.y = 0; if (away.sqrMagnitude < .01f) away = -transform.forward;
            if (Time.time >= sideUntil) { side = rng.NextDouble() < .7 ? -side : side; sideUntil = Time.time + 2.2f + (float)rng.NextDouble() * 2.4f; }
            for (int i = 0; i < 2; i++)
            {
                Vector3 to = player.position + Quaternion.Euler(0, side * 32, 0) * away.normalized * WalkRange, fromCentre = to - arenaCentre; fromCentre.y = 0;
                to = arenaCentre + Vector3.ClampMagnitude(fromCentre, arenaRadius - 1.5f); to.y = arenaCentre.y;
                if (Planar(to, transform.position) > .8f && motor.MoveTo(to, .3f)) return;
                side = -side;
            }
            motor.Stop();
        }
        /// <summary>Crystal form strafes: the body faces the player while the feet go where they must.</summary>
        void Stride(bool on, float speed = 0)
        {
            if (motor == null || motor.Agent == null) return;
            if (baseSpeed <= 0) baseSpeed = motor.Agent.speed;
            motor.Agent.updateRotation = !on; motor.Agent.speed = on && speed > 0 ? speed : baseSpeed;
        }

        // ------------------------------------------------------------------ starting
        string EnterCrystal(RiftAction action)
        {
            float now = Time.time, scale = Scale; RiftAttackKind kind; fired = 0; CrystalAttacks++; sinceStand++; stepAt = 0;
            CrystalAim = player.position + Vector3.up * 1.2f;
            switch (action)
            {
                case RiftAction.CrystalVolley: kind = RiftAttackKind.CrystalVolley; volleyReady = now + VolleyCooldown * scale; VolleyCount = VolleyShots + (Wounded ? 2 : 0) - (director.Mood == RiftMood.Mercy ? 2 : 0); break;
                case RiftAction.PetalStorm: kind = RiftAttackKind.PetalStorm; stormReady = now + StormCooldown * scale; System.Array.Clear(petals, 0, petals.Length); break;
                case RiftAction.CrystalRift: kind = RiftAttackKind.CrystalRift; riftBand = attackBand; riftReady = now + RiftCooldown * scale; break;
                default: kind = RiftAttackKind.CrystalSweep; sweepReady = now + SweepCooldown * scale; break;
            }
            Stride(true, CastSpeed); model.BeginResponse(kind, player.position, transform.position);
            return WalkingAttack ? "RW_CoreWalk" : "RW_CoreIdle";
        }

        // ------------------------------------------------------------------ carrying out
        void CrystalUpdate(float dt)
        {
            Vector3 chest = player.position + Vector3.up * 1.2f;
            if (WalkingAttack)
            {
                Walk(dt); Face(player.position, dt);
                string clip = motor.Agent.velocity.sqrMagnitude > .04f ? "RW_CoreWalk" : "RW_CoreIdle"; if (!presenter.CurrentClip.EndsWith(clip)) presenter.Play(clip, true);
            }
            switch (Action)
            {
                case RiftAction.CrystalVolley:
                    CrystalAim = Vector3.Lerp(CrystalAim, chest, 1 - Mathf.Exp(-14 * dt));
                    if (Mark(VolleyAim + VolleyGap * 2)) model.EndResponse(RiftAttackKind.CrystalVolley, player.position);
                    while (fired < VolleyCount && clock >= VolleyAim + fired * VolleyGap)
                    {
                        // Every other dagger is led, the ones between go where the player stands: running on in a straight
                        // line and standing still are both punished, changing direction is not.
                        Vector3 from = Hand(CrystalAim), at = chest; float time = Vector3.Distance(from, at) / RiftCrystalArts.DaggerSpeed;
                        if (fired % 2 == 0) at = LeadCrystal(chest, time, VolleyLead);
                        CrystalAim = at; Arts.Launch(from, at, attackBand); fired++;
                    }
                    if (clock >= VolleyAim + VolleyCount * VolleyGap + .3f) Enter(RiftAction.Recover);
                    break;
                case RiftAction.PetalStorm:
                    CrystalAim = Vector3.Lerp(CrystalAim, chest, 1 - Mathf.Exp(-14 * dt));
                    for (int i = 0; i < StormPetals; i++)
                    {
                        if (petals[i] == null && Mark(.1f + i * .05f)) petals[i] = Arts.Raise(i, Overhead(i), attackBand);
                        if (petals[i] != null && !petals[i].launched && !petals[i].over) petals[i].position = Vector3.MoveTowards(petals[i].position, Overhead(i), dt * 9);
                    }
                    if (Mark(StormRise + StormGap * 3)) model.EndResponse(RiftAttackKind.PetalStorm, player.position);
                    while (fired < StormPetals && clock >= StormRise + fired * StormGap)
                    {
                        var petal = petals[Order(fired)]; fired++;
                        if (petal != null && !petal.over) Arts.Release(petal, LeadCrystal(chest, Vector3.Distance(petal.position, chest) / RiftCrystalArts.PetalSpeed, 0));
                    }
                    if (clock >= StormRise + StormPetals * StormGap + .35f) Enter(RiftAction.Recover);
                    break;
                case RiftAction.CrystalRift:
                    if (clock < RiftLock) { Face(player.position, dt); CrystalAim = GroundPoint(Lead(player.position, model.Velocity, .7f)); }
                    if (Mark(RiftLock)) Tear();
                    if (Mark(RiftLock + RiftCrystalArts.CrackWarning + .2f)) { model.EndResponse(RiftAttackKind.CrystalRift, player.position); }
                    if (Mark(RiftLock + RiftCrystalArts.CrackWarning)) DamageWindows++;
                    if (clock >= RiftEnd) Enter(RiftAction.Recover);
                    break;
                case RiftAction.CrystalSweep:
                    if (clock < SweepStrike - .25f) { Face(player.position, dt); CrystalAim = player.position + Vector3.up; }
                    signals.Circle(transform.position, RiftCrystalArts.SweepReach, clock < SweepStrike ? new Color(1, .25f, .08f) : Color.magenta);
                    if (Mark(SweepStrike)) { model.EndResponse(RiftAttackKind.CrystalSweep, player.position); if (audioCues != null) audioCues.Play(CombatSound.Slash); learner.Record(RiftAttackKind.CrystalSweep, attackBand, AreaDamage(transform.position, RiftCrystalArts.SweepReach, RiftCrystalArts.SweepDamage, true)); }
                    if (clock >= SweepStrike + .25f) signals.Clear();
                    if (clock >= SweepEnd) Enter(RiftAction.Recover);
                    break;
            }
        }
        // Outside petals first, then towards the middle.
        static int Order(int i) => i % 2 == 0 ? i / 2 : StormPetals - 1 - i / 2;

        Vector3 LeadCrystal(Vector3 at, float seconds, float extra)
        {
            float old = leadFactor; leadFactor = Mathf.Min(1, old + (director.Mood == RiftMood.Mercy ? 0 : extra)); var led = Lead(at, model.Velocity, seconds); leadFactor = old; return led;
        }
        /// <summary>The end of the raised cannon arm, without asking the animation.</summary>
        public Vector3 Hand(Vector3 aim)
        {
            Vector3 shoulder = transform.TransformPoint(new Vector3(-.8f, 2.62f, .1f)), hand = shoulder + (aim - shoulder).normalized * 1.75f;
            return Physics.Linecast(shoulder, hand, ~(1 << 8), QueryTriggerInteraction.Ignore) ? shoulder : hand;
        }
        /// <summary>The place of a petal in the fan above his shoulders.</summary>
        Vector3 Overhead(int i)
        {
            float a = Mathf.Lerp(-72, 72, i / (StormPetals - 1f)) * Mathf.Deg2Rad, sway = Mathf.Sin(Time.time * 3 + i * 1.7f) * .07f;
            Vector3 chest = transform.position + Vector3.up * 2.4f, at = transform.TransformPoint(new Vector3(Mathf.Sin(a) * 2.5f, 3.1f + Mathf.Cos(a) * 1.5f + sway, -.1f));
            return Physics.Linecast(chest, at, out var wall, ~(1 << 8), QueryTriggerInteraction.Ignore) ? wall.point + wall.normal * .4f : at;
        }
        void Tear()
        {
            var filter = new NavMeshQueryFilter { agentTypeID = motor.Agent.agentTypeID, areaMask = motor.Agent.areaMask }; Vector3 way = CrystalAim - transform.position; way.y = 0; if (way.sqrMagnitude < .01f) way = transform.forward;
            Arts.OpenCracks(); Arts.Crack(transform.position, way, filter);
            if (Wounded && director.Mood != RiftMood.Mercy) { Arts.Crack(transform.position, Quaternion.Euler(0, 26, 0) * way, filter); Arts.Crack(transform.position, Quaternion.Euler(0, -26, 0) * way, filter); }
            Decision = "Path fixed; step aside or jump";
        }
        void OnDestroy() { if (arts != null) arts.Dispose(); }
    }
}
