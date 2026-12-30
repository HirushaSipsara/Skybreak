using System.Collections.Generic;
using Skybreak.Presentation;
using Skybreak.Shards;
using UnityEngine;

namespace Skybreak.AI.RiftWarden
{
    /// <summary>
    /// Everything seen and heard of the crystal form's attacks: the arm that takes aim, the crystal growing in its hand, the
    /// sight line, flying daggers and halo petals, the crack in the floor and the spikes that come out of it. It reads
    /// RiftWardenBrain and its RiftCrystalArts and never writes to them. Broken crystal goes to the shard simulation.
    /// </summary>
    [DefaultExecutionOrder(160)]     // after AgentMotion, before the final form follows the shoulders
    [DisallowMultipleComponent]
    public sealed class RiftCrystalFx : MonoBehaviour
    {
        public RiftWardenBrain brain;

        sealed class Look { public GameObject go; public Transform[] pieces; public Vector3[][] outlines; public TrailRenderer trail; public Light light; public Vector3 from, shown; public Quaternion turn; public float born, spin; public bool loaded; }
        sealed class Spike { public Transform transform; public Vector3[] outline; public float born, height, sink; public bool falls; }
        sealed class CrackLook { public LineRenderer line; public RiftCrack crack; public float over = -1; }
        sealed class Arm { public Transform upper, fore; public Vector3 axis, tip; public float length, weight; public Vector3 aim = Vector3.forward; public float recoil; }

        Material crystal, gold, glow, sight, trail; readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<List<CrystalPiece>> daggers = new List<List<CrystalPiece>>(), petals = new List<List<CrystalPiece>>(); readonly List<CrystalPiece> spikes = new List<CrystalPiece>();
        readonly Dictionary<FlyingCrystal, Look> looks = new Dictionary<FlyingCrystal, Look>(); readonly List<FlyingCrystal> ended = new List<FlyingCrystal>();
        readonly List<Spike> standing = new List<Spike>(); readonly List<CrackLook> cracks = new List<CrackLook>();
        readonly PoseLayer pose = new PoseLayer(); Arm left, right; Transform chest; float twist; bool poseHooked;
        Transform root; Look loaded; LineRenderer line; readonly TrailRenderer[] blade = new TrailRenderer[4]; Transform mark; Material markLight;
        RiftBloomScene scene; RiftAttackFx attacks; ShardWorld own; CameraShake shake; RiftCrystalArts arts;
        RiftAction last; int shotsSeen, haloNext; float now, lastBreak, loadedAt; System.Random random;
        static readonly Color Violet = new Color(.80f, .42f, 1f), Gold = new Color(1f, .74f, .36f);

        void Start() { if (brain == null) brain = GetComponent<RiftWardenBrain>(); scene = GetComponent<RiftBloomScene>(); attacks = GetComponent<RiftAttackFx>(); last = brain != null ? brain.Action : RiftAction.Dormant; StartCoroutine(CutEarly()); }

        // Cutting the crystals takes several milliseconds together, so it is done one a frame long before the crystal form appears.
        Ahead<List<CrystalPiece>> cuts;
        Ahead<List<CrystalPiece>> Cuts() { if (cuts == null) { random = new System.Random(911); cuts = new Ahead<List<CrystalPiece>>(Cut(random)); } return cuts; }
        System.Collections.IEnumerator CutEarly() { yield return null; while (root == null && Cuts().Step()) yield return null; }
        static IEnumerable<List<CrystalPiece>> Cut(System.Random random)
        {
            for (int i = 0; i < 4; i++) yield return CrystalShape.Petal(random, 1.05f, .27f, .19f, 3, .3f + .2f * i);
            for (int i = 0; i < 4; i++) yield return CrystalShape.Petal(random, i % 2 == 0 ? 1.35f : 1.05f, .36f, .13f, 2, .3f + .2f * i);
            for (int i = 0; i < 6; i++) yield return new List<CrystalPiece> { CrystalShape.Prism(random, Mathf.Lerp(1.05f, 1.95f, (float)random.NextDouble()), Mathf.Lerp(.15f, .25f, (float)random.NextDouble()), .15f * i) };
        }

        // ------------------------------------------------------------------ building, once, when the crystal form first appears
        bool Ready()
        {
            if (root != null) return true;
            var source = Resources.Load<Material>("Bloom/BloomCrystal"); var light = Resources.Load<Material>("Bloom/BloomLight"); if (source == null || light == null) { enabled = false; return false; }
            var cut = Cuts(); root = new GameObject("Crystal attacks").transform;
            crystal = Own(source); crystal.SetFloat("_Wake", .85f); crystal.SetFloat("_Clear", .24f); crystal.SetFloat("_Crack", .1f);
            gold = Own(crystal); gold.SetColor("_Deep", new Color(.55f, .22f, .05f)); gold.SetColor("_Tip", new Color(1.1f, .66f, .2f));
            glow = Own(light); glow.SetFloat("_Mode", 0); glow.SetColor("_Core", new Color(2.6f, 1.7f, 3.2f)); glow.SetColor("_Halo", new Color(.8f, .32f, 1.3f));
            trail = Own(glow); trail.SetFloat("_Strength", .9f);
            sight = Own(glow); sight.SetColor("_Core", new Color(3.4f, 1.1f, .8f)); sight.SetColor("_Halo", new Color(1.2f, .25f, .35f));
            markLight = Own(light); markLight.SetFloat("_Mode", 2); markLight.SetColor("_Core", new Color(3.2f, 1.0f, .55f)); markLight.SetColor("_Halo", new Color(1.2f, .3f, .2f));
            for (int i = 0; i < 4; i++) daggers.Add(Keep(cut.Next()));
            for (int i = 0; i < 4; i++) petals.Add(Keep(cut.Next()));
            for (int i = 0; i < 6; i++) spikes.Add(Keep(cut.Next())[0]);
            line = Line("Sight line", sight, .07f); mark = new GameObject("Aim mark").transform; mark.SetParent(root, false); mark.localRotation = Quaternion.Euler(90, 0, 0); CrystalBloom.Dress(mark.gameObject, BloomShapes.Quad, markLight); mark.gameObject.SetActive(false);
            for (int i = 0; i < blade.Length; i++) { blade[i] = Trail(new GameObject("Blade light " + i).transform, .20f, .55f); blade[i].transform.SetParent(root, false); blade[i].emitting = false; }
            Transform body = brain.presenter != null && brain.presenter.animator != null ? brain.presenter.animator.transform : transform;
            Transform Bone(string name) { foreach (var t in body.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t; return null; }
            left = MakeArm(Bone("UpperArm.L"), Bone("Forearm.L"), brain.leftArm); right = MakeArm(Bone("UpperArm.R"), Bone("Forearm.R"), brain.rightArm); chest = Bone("Chest");
            pose.Track(chest); foreach (var arm in new[] { left, right }) if (arm != null) { pose.Track(arm.upper); pose.Track(arm.fore); }
            if (brain.presenter != null) { brain.presenter.BeforePoseEvaluation += pose.Restore; poseHooked = true; }
            return true;
        }
        Material Own(Material source) => new Material(source) { hideFlags = HideFlags.DontSave };
        List<CrystalPiece> Keep(List<CrystalPiece> pieces) { foreach (var p in pieces) meshes.Add(p.mesh); return pieces; }
        LineRenderer Line(string name, Material material, float width)
        {
            var l = new GameObject(name).AddComponent<LineRenderer>(); l.transform.SetParent(root, false); l.useWorldSpace = true; l.positionCount = 2; l.sharedMaterial = material; l.widthMultiplier = width; l.textureMode = LineTextureMode.Stretch;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false; l.enabled = false; return l;
        }
        TrailRenderer Trail(Transform on, float seconds, float width)
        {
            var t = on.gameObject.AddComponent<TrailRenderer>(); t.sharedMaterial = trail; t.time = seconds; t.minVertexDistance = .06f; t.widthMultiplier = width; t.widthCurve = new AnimationCurve(new Keyframe(0, 1, 0, -1), new Keyframe(1, 0, -1, 0)); t.textureMode = LineTextureMode.Stretch;
            t.colorGradient = Fade; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; t.receiveShadows = false; return t;
        }
        static readonly Gradient Fade = MakeFade();
        static Gradient MakeFade() { var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); return g; }

        // The arm meshes tell where the forearm points: its far end, seen from the elbow.
        static Arm MakeArm(Transform upper, Transform fore, SkinnedMeshRenderer mesh)
        {
            if (upper == null || fore == null || mesh == null) return null;
            var baked = new Mesh(); mesh.BakeMesh(baked, true); var points = baked.vertices; Object.Destroy(baked);
            Vector3 elbow = fore.position, shoulder = upper.position; float far = 0; var world = points; var place = mesh.transform.localToWorldMatrix;    // one array, one matrix: the arms have thousands of points
            for (int i = 0; i < points.Length; i++) { world[i] = place.MultiplyPoint3x4(points[i]); if ((world[i] - shoulder).magnitude > far) far = (world[i] - shoulder).magnitude; }
            Vector3 end = Vector3.zero; int n = 0; foreach (var p in world) if ((p - shoulder).magnitude > far * .93f) { end += p; n++; }
            end = n > 0 ? end / n : elbow + (elbow - shoulder); return new Arm { upper = upper, fore = fore, axis = fore.InverseTransformDirection((end - elbow).normalized), length = (end - elbow).magnitude };
        }

        // ------------------------------------------------------------------ every frame
        void LateUpdate()
        {
            if (brain == null) return;
            if (!brain.CrystalForm && root == null) { last = brain.Action; return; }
            bool playing = scene != null && scene.Playing; if (playing || !Ready()) { last = brain.Action; return; }
            if (arts != brain.Arts) { if (arts != null) arts.Erupted -= Erupt; arts = brain.Arts; arts.Erupted += Erupt; }
            float dt = Time.deltaTime; now = Time.time; foreach (var m in new[] { glow, trail, sight, markLight }) m.SetFloat("_Now", now * .7f);
            var action = brain.Action; if (action != last) { Begin(action); last = action; }
            Pose(action, dt); Aim(action); Crystals(dt); Cracks(dt); Spikes(dt);
        }

        void Begin(RiftAction action)
        {
            Vector3 at = brain.transform.position + Vector3.up * 2.4f;
            if (action == RiftAction.CrystalVolley) { shotsSeen = arts.Launched; loadedAt = now; GameAudio.At("crystal_charge", at, .95f, 42, .03f, transform, true, 40); }
            else if (action == RiftAction.PetalStorm) GameAudio.At("petal_rise", at, 1, 45, .02f, transform, true, 40);
            else if (action == RiftAction.CrystalRift) GameAudio.At("rift_crack", at, 1, 45, .03f, transform, true, 40);
            else if (action == RiftAction.CrystalSweep) GameAudio.At("crystal_sweep", at, .9f, 30, .04f, transform, true, 40);
            if (action != RiftAction.CrystalVolley && loaded != null) { Destroy(loaded.go); loaded = null; }
        }

        // ------------------------------------------------------------------ the body
        void Pose(RiftAction action, float dt)
        {
            pose.Begin();
            float t = brain.ActionClock; Vector3 ahead = transform.forward, side = transform.right, aim = brain.CrystalAim; float turn = 0, l = 0, r = 0; Vector3 lookL = left != null ? left.aim : ahead, lookR = right != null ? right.aim : ahead;
            switch (action)
            {
                case RiftAction.CrystalVolley:
                    l = Mathf.SmoothStep(0, 1, t / .38f); if (left != null) lookL = (aim - left.upper.position).normalized; turn = 13 * l;
                    r = .55f * l; lookR = (-side * -.55f + Vector3.down * .75f - ahead * .45f).normalized; break;
                case RiftAction.PetalStorm:
                {
                    // Both arms lift the petals, then follow them forward as they leave.
                    float lift = Mathf.SmoothStep(0, 1, t / .55f), thrown = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(RiftWardenBrain.StormRise - .12f, RiftWardenBrain.StormRise + .2f, t)); l = r = lift; float swing = Mathf.Sin(t * 9) * .16f * thrown;
                    Vector3 upL = (Vector3.up * .95f - side * .75f + ahead * .15f).normalized, upR = (Vector3.up * .95f + side * .75f + ahead * .15f).normalized, to = (aim - transform.position - Vector3.up * 2.4f).normalized;
                    lookL = Vector3.Slerp(upL, (to - side * .28f + Vector3.up * swing).normalized, thrown); lookR = Vector3.Slerp(upR, (to + side * .28f - Vector3.up * swing).normalized, thrown); break;
                }
                case RiftAction.CrystalRift:
                {
                    float raise = Mathf.SmoothStep(0, 1, t / .28f), strike = Mathf.Clamp01(Mathf.InverseLerp(RiftWardenBrain.RiftLock, RiftWardenBrain.RiftLock + .16f, t)); strike *= strike; r = raise * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.35f, 1.7f, t)));
                    lookR = Vector3.Slerp((Vector3.up + ahead * .25f + side * .25f).normalized, (Vector3.down + ahead * .75f).normalized, strike); turn = Mathf.Lerp(-10, 14, strike) * raise; break;
                }
                case RiftAction.CrystalSweep:
                {
                    float wind = Mathf.SmoothStep(0, 1, t / .4f), cut = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(RiftWardenBrain.SweepStrike - .17f, RiftWardenBrain.SweepStrike + .16f, t)), away = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.0f, 1.32f, t));
                    r = wind * away; float yaw = Mathf.Lerp(118, -78, cut); lookR = Quaternion.AngleAxis(yaw, Vector3.up) * ahead + Vector3.down * Mathf.Lerp(.05f, .42f, Mathf.Sin(cut * Mathf.PI)); lookR.Normalize(); turn = Mathf.Lerp(24, -26, cut) * wind * away; break;
                }
            }
            float ease = dt > 0 ? 1 - Mathf.Exp(-9 * dt) : 0; twist = Mathf.Lerp(twist, turn, dt > 0 ? 1 - Mathf.Exp(-16 * dt) : 0);
            if (chest != null && Mathf.Abs(twist) > .05f) chest.rotation = Quaternion.AngleAxis(-twist, Vector3.up) * chest.rotation;
            Hold(left, lookL, l, ease, dt, -side); Hold(right, lookR, r, ease, dt, side); pose.End();

            bool cutting = action == RiftAction.CrystalSweep && t > RiftWardenBrain.SweepStrike - .2f && t < RiftWardenBrain.SweepStrike + .2f || action == RiftAction.CrystalRift && t > RiftWardenBrain.RiftLock - .05f && t < RiftWardenBrain.RiftLock + .2f;
            if (right != null) for (int i = 0; i < blade.Length; i++) { blade[i].transform.position = Vector3.Lerp(right.fore.position, right.tip, .35f + .22f * i); if (blade[i].emitting != cutting) { if (cutting) blade[i].Clear(); blade[i].emitting = cutting; } }
        }
        // Upper arm half way, forearm all the way: an arm that points instead of a stick that turns.
        void Hold(Arm arm, Vector3 to, float weight, float ease, float dt, Vector3 outward)
        {
            if (arm == null) return;
            arm.weight = weight >= arm.weight ? weight : Mathf.MoveTowards(arm.weight, weight, dt * 3.2f); arm.recoil = Mathf.Max(0, arm.recoil - dt * 5.5f); if (weight > 0) arm.aim = to;
            if (arm.weight > .001f)
            {
                Vector3 aim = Vector3.Slerp(arm.aim, (arm.aim + Vector3.up * .7f).normalized, arm.recoil * .45f), bend = (aim + Vector3.down * .32f + outward * .30f).normalized;
                Vector3 along = (arm.fore.position - arm.upper.position).normalized; arm.upper.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(along, bend), arm.weight) * arm.upper.rotation;
                arm.fore.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(arm.fore.TransformDirection(arm.axis), aim), arm.weight) * arm.fore.rotation;
            }
            arm.tip = arm.fore.position + arm.fore.TransformDirection(arm.axis) * arm.length;
        }

        // ------------------------------------------------------------------ taking aim
        void Aim(RiftAction action)
        {
            float t = brain.ActionClock; bool aiming = action == RiftAction.CrystalVolley && left != null && t > .2f && arts != null && t < RiftWardenBrain.VolleyAim + brain.VolleyCount * RiftWardenBrain.VolleyGap;
            line.enabled = aiming; mark.gameObject.SetActive(aiming); if (!aiming) { if (loaded != null && action != RiftAction.CrystalVolley) { Destroy(loaded.go); loaded = null; } return; }
            float full = Mathf.InverseLerp(.2f, RiftWardenBrain.VolleyAim, t); Vector3 from = left.tip, way = (brain.CrystalAim - from).normalized, to = brain.CrystalAim;
            if (Physics.Raycast(from, way, out var wall, 40, ~(1 << 8), QueryTriggerInteraction.Ignore) && wall.distance < (to - from).magnitude) to = wall.point; else if (brain.player != null) to -= way * .5f;
            line.SetPosition(0, from); line.SetPosition(1, to); line.widthMultiplier = Mathf.Lerp(.02f, .085f, full * full); sight.SetFloat("_Strength", Mathf.Lerp(.12f, .8f, full * full) * (.85f + .15f * Mathf.Sin(now * 60)));
            var ground = brain.player != null ? brain.player.position : to; mark.position = new Vector3(ground.x, Floor(ground) + .06f, ground.z); mark.localScale = Vector3.one * Mathf.Lerp(1.9f, .75f, full); markLight.SetFloat("_Strength", .25f + .75f * full);

            // the next dagger grows in his hand
            if (arts.Launched != shotsSeen) { shotsSeen = arts.Launched; if (loaded != null) { Destroy(loaded.go); loaded = null; } loadedAt = now; }
            if (loaded == null) loaded = Make(daggers[random.Next(daggers.Count)], crystal, false);
            float size = Mathf.SmoothStep(0, 1, (now - loadedAt) / (t < RiftWardenBrain.VolleyAim ? RiftWardenBrain.VolleyAim - .1f : RiftWardenBrain.VolleyGap)); loaded.go.transform.localScale = Vector3.one * Mathf.Max(.02f, size);
            loaded.go.transform.SetPositionAndRotation(from + way * .2f, Quaternion.FromToRotation(Vector3.up, way) * Quaternion.Euler(0, now * 420, 0));
        }

        // ------------------------------------------------------------------ crystals in the air
        Look Make(List<CrystalPiece> cut, Material material, bool flies)
        {
            var look = new Look { go = new GameObject("Flying crystal"), pieces = new Transform[cut.Count], outlines = new Vector3[cut.Count][], born = now }; look.go.transform.SetParent(root, false);
            float middle = 0; foreach (var p in cut) middle += p.centre.y / cut.Count;
            for (int i = 0; i < cut.Count; i++)
            {
                var go = new GameObject("Crystal"); go.transform.SetParent(look.go.transform, false); go.transform.localPosition = cut[i].centre - Vector3.up * middle; CrystalBloom.Cut(go, cut[i].mesh, material); look.pieces[i] = go.transform; look.outlines[i] = cut[i].outline;
            }
            if (flies) look.trail = Trail(look.go.transform, .24f, .30f); return look;
        }
        void Crystals(float dt)
        {
            foreach (var c in arts.flying)
            {
                if (!looks.TryGetValue(c, out var look))
                {
                    if (c.petal)
                    {
                        look = Make(petals[c.slot % petals.Count], c.slot % 2 == 0 ? crystal : gold, true); look.trail.emitting = false; look.from = c.position; look.turn = transform.rotation; var form = scene != null ? scene.Form : null;
                        if (form != null && form.Take((c.slot * 2 + haloNext) % 13, 5.5f + c.slot * .15f, out var at, out var turn)) { look.from = at; look.turn = turn; }
                        if (c.slot == 7) haloNext = (haloNext + 5) % 13;
                        GameAudio.At("bloom_tinkle", c.position, .35f, 30, .1f, null, false, 150);
                    }
                    else
                    {
                        look = Make(daggers[c.id % daggers.Count], crystal, true); look.from = left != null ? left.tip : c.position; look.turn = Quaternion.FromToRotation(Vector3.up, c.velocity); Lamp(look, Violet); if (left != null) left.recoil = 1;
                        GameAudio.At("crystal_shot", look.from, .95f, 48, .05f, null, false, 45); Shake(.10f, look.from); if (attacks != null) attacks.CrystalFx(look.from, c.velocity, Violet, 1.5f, 12);
                    }
                    looks[c] = look;
                }
                Transform t = look.go.transform; float settle = Mathf.SmoothStep(0, 1, (now - look.born) / (c.petal ? .75f : .12f));
                if (!c.launched)
                {
                    // Up from the halo in an arc, then every tip turns to the player.
                    Vector3 to = brain.player != null ? (brain.player.position + Vector3.up * 1.2f - c.position).normalized : transform.forward; float point = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.45f, 1.0f, now - look.born));
                    t.position = Vector3.Lerp(look.from, c.position, settle) + Vector3.up * Mathf.Sin(settle * Mathf.PI) * .45f;
                    var up = Quaternion.LookRotation(transform.forward, (c.position - transform.position - Vector3.up * 2.6f).normalized); t.rotation = Quaternion.Slerp(Quaternion.Slerp(look.turn, up, settle), Quaternion.FromToRotation(Vector3.up, to), point);
                    t.position += new Vector3(Mathf.Sin(now * 53 + c.slot), Mathf.Sin(now * 47 + c.slot * 2), 0) * .012f * point; look.shown = t.position;
                    continue;
                }
                if (c.petal && !look.loaded)
                {
                    look.loaded = true; look.from = look.shown; look.born = now; settle = 0; look.trail.Clear(); look.trail.emitting = true; Lamp(look, c.slot % 2 == 0 ? Violet : Gold);
                    GameAudio.At("petal_shot", c.position, .85f, 48, .06f, null, false, 60); if (attacks != null) attacks.CrystalFx(c.position, c.velocity, c.slot % 2 == 0 ? Violet : Gold, 1.1f, 7);
                }
                look.spin += dt * (c.petal ? 900 : 620); t.position = Vector3.Lerp(look.from + c.velocity.normalized * c.flown, c.position, settle);
                t.rotation = Quaternion.FromToRotation(Vector3.up, c.velocity) * Quaternion.Euler(0, look.spin, 0);
            }
            ended.Clear(); foreach (var pair in looks) if (pair.Key.over) ended.Add(pair.Key);
            foreach (var c in ended) { Shatter(c, looks[c]); looks.Remove(c); }
        }
        int lamps;
        void Lamp(Look look, Color colour)
        {
            if (lamps >= 4) return; lamps++; look.light = new GameObject("Glow").AddComponent<Light>(); look.light.transform.SetParent(look.go.transform, false); look.light.type = LightType.Point; look.light.shadows = LightShadows.None; look.light.range = 4.5f; look.light.intensity = 7; look.light.color = colour;
        }
        void Shatter(FlyingCrystal c, Look look)
        {
            if (look.light != null) lamps--;
            if (c.end == CrystalEnd.Gone && c.launched && c.flown > RiftCrystalArts.Reach || brain.Action == RiftAction.Dormant || !brain.CoreExposed) { Destroy(look.go); return; }
            Vector3 way = c.velocity.sqrMagnitude > .1f ? c.velocity.normalized : Vector3.down, back = Vector3.Reflect(way, c.endNormal); bool player = c.end == CrystalEnd.Hit; look.go.transform.position = c.launched ? c.position : look.go.transform.position;
            Vector3 at = look.go.transform.position;
            // Pieces that struck the player stay out of the camera.
            for (int i = 0; i < look.pieces.Length; i++) { look.pieces[i].SetParent(root, true); if (player) look.pieces[i].localScale *= .5f; Loose(look.pieces[i], look.outlines[i], (player ? -way * 3.4f : back * 4.2f) + Random.insideUnitSphere * 2.2f + Vector3.up * 1.6f, player ? .45f : 1); }
            if (attacks != null) attacks.CrystalFx(at, back + Vector3.up * .3f, c.petal && c.slot % 2 == 1 ? Gold : Violet, player ? 1.2f : 1.8f, 16);
            if (now - lastBreak > .04f) { lastBreak = now; GameAudio.At("crystal_break", at, c.end == CrystalEnd.ShotDown ? 1 : .8f, 38, .08f, null, false, 80); }
            Destroy(look.go);
        }
        void Loose(Transform piece, Vector3[] outline, Vector3 velocity, float stay = 1)
        {
            var world = scene != null ? scene.Debris : own != null ? own : own = ShardWorld.Create("Broken crystal", brain.arenaCentre, brain.arenaRadius + 6, brain.arenaCentre.y);
            if (world.Count > 260) { Destroy(piece.gameObject); return; }
            var life = world.lifetime; world.lifetime = new Vector2(2.6f, 4.4f) * stay; world.Add(piece, outline, velocity, Random.insideUnitSphere * 10); world.lifetime = life;
        }

        // ------------------------------------------------------------------ the floor breaks
        void Cracks(float dt)
        {
            foreach (var crack in arts.cracks)
            {
                bool known = false; foreach (var c in cracks) known |= c.crack == crack; if (known) continue;
                var l = Line("Crack", Own(sight), RiftCrystalArts.CrackRadius * 2.3f); l.alignment = LineAlignment.TransformZ; l.transform.rotation = Quaternion.Euler(90, 0, 0); l.numCapVertices = 0; l.enabled = true; cracks.Add(new CrackLook { line = l, crack = crack });
            }
            for (int i = cracks.Count - 1; i >= 0; i--)
            {
                var c = cracks[i]; bool live = arts.cracks.Contains(c.crack); if (!live && c.over < 0) c.over = now;
                float grown = Mathf.Clamp01(c.crack.age / .28f), fade = c.over < 0 ? 1 : 1 - (now - c.over) / .5f; if (fade <= 0) { Destroy(c.line.sharedMaterial); Destroy(c.line.gameObject); cracks.RemoveAt(i); continue; }
                Vector3 from = c.crack.places[0], to = c.crack.places[c.crack.places.Count - 1]; from -= (to - from).normalized * .9f; to = Vector3.Lerp(from, to + (to - from).normalized * .8f, grown);
                c.line.positionCount = 12; for (int k = 0; k < 12; k++) { Vector3 at = Vector3.Lerp(from, to, k / 11f); at.y = Floor(at) + .05f; c.line.SetPosition(k, at); }
                var m = c.line.sharedMaterial; float beat = .75f + .25f * Mathf.Sin(c.crack.age * 34); m.SetFloat("_Strength", Mathf.Lerp(.25f, .8f, Mathf.Clamp01(c.crack.age / RiftCrystalArts.CrackWarning)) * beat * fade); m.SetFloat("_Now", now * .4f);
            }
        }
        void Erupt(Vector3 at)
        {
            if (root == null) return; float floor = Floor(at);
            Vector3 way = at - brain.transform.position; way.y = 0; way.Normalize(); Vector3 across = Vector3.Cross(Vector3.up, way);
            for (int i = 0; i < 4; i++)
            {
                var piece = spikes[random.Next(spikes.Count)]; float s = i == 0 ? 0 : i - 2, own = (float)random.NextDouble(); var go = new GameObject("Spike"); go.transform.SetParent(root, false);
                go.transform.position = new Vector3(at.x, floor - .12f, at.z) + across * (i == 0 ? 0 : (s + (own - .5f) * .5f) * .62f) + way * (own - .5f) * .8f;
                go.transform.rotation = Quaternion.FromToRotation(Vector3.up, (Vector3.up * 1.5f + way * .55f + across * s * .45f).normalized) * Quaternion.Euler(0, own * 360, 0); go.transform.localScale = new Vector3(1, .02f, 1);
                CrystalBloom.Cut(go, piece.mesh, i == 0 || own > .35f ? crystal : gold); standing.Add(new Spike { transform = go.transform, outline = piece.outline, born = now, height = i == 0 ? 1 : .62f + .25f * own, sink = .85f + own * .35f, falls = i == 1 });
            }
            GameAudio.At("spike_burst", at + Vector3.up * .3f, .8f, 42, .08f, null, false, 70); if (attacks != null) attacks.EruptionFx(new Vector3(at.x, floor, at.z)); Shake(.12f, at);
        }
        void Spikes(float dt)
        {
            for (int i = standing.Count - 1; i >= 0; i--)
            {
                var s = standing[i]; float age = now - s.born; if (s.transform == null) { standing.RemoveAt(i); continue; }
                if (age < s.sink) { float k = Mathf.Clamp01(age / .13f), up = 1 - (1 - k) * (1 - k) + Mathf.Sin(k * Mathf.PI) * .16f; s.transform.localScale = new Vector3(1, Mathf.Max(.02f, up * s.height), 1) * Mathf.Lerp(.7f, 1, k); continue; }
                if (s.falls) { Loose(s.transform, s.outline, Random.insideUnitSphere * 1.2f + Vector3.up * .8f); standing.RemoveAt(i); continue; }
                float down = (age - s.sink) / .45f; if (down >= 1) { Destroy(s.transform.gameObject); standing.RemoveAt(i); continue; }
                s.transform.localScale = new Vector3(1 - down * .4f, Mathf.Max(.02f, s.height * (1 - down * down)), 1 - down * .4f);
            }
        }

        float Floor(Vector3 at) => Physics.Raycast(new Vector3(at.x, brain.arenaCentre.y + 1.6f, at.z), Vector3.down, out var hit, 4, ~(1 << 8), QueryTriggerInteraction.Ignore) ? hit.point.y : brain.arenaCentre.y;
        void Shake(float amount, Vector3 at) { if (shake == null) shake = CameraShake.ForMainCamera(); if (shake != null) shake.Add(amount, at, 24); }

        void OnDisable() { pose.Restore(); }
        void OnDestroy()
        {
            if (arts != null) arts.Erupted -= Erupt; if (poseHooked && brain != null && brain.presenter != null) brain.presenter.BeforePoseEvaluation -= pose.Restore;
            foreach (var c in cracks) if (c.line != null) Destroy(c.line.sharedMaterial); if (root != null) Destroy(root.gameObject); if (own != null) Destroy(own.gameObject);
            if (cuts != null) cuts.Drop(list => { foreach (var p in list) Destroy(p.mesh); });
            foreach (var m in meshes) if (m != null) Destroy(m); foreach (var m in new[] { crystal, gold, glow, trail, sight, markLight }) if (m != null) Destroy(m);
        }
    }
}
