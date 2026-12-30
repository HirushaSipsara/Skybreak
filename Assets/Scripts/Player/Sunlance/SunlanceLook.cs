using System.Collections.Generic;
using Skybreak.AI.RiftWarden;
using Skybreak.LocalCombatLab;
using Skybreak.Presentation;
using UnityEngine;

namespace Skybreak.Player
{
    /// <summary>
    /// Everything seen and heard of the Sunlance: the falling seed and its light, the crystals that grow out of the rifle, the small
    /// sunflower that opens around the muzzle as the beam fills, the bolts and the dawn beam. Reads Sunlance, never writes to it.
    /// </summary>
    [DefaultExecutionOrder(260)]     // after the rifle has its final place for this frame
    [DisallowMultipleComponent]
    public sealed class SunlanceLook : MonoBehaviour
    {
        public Sunlance lance;
        const int Petals = 9, Bolts = 6, Turns = 30;
        sealed class Growth { public Transform transform; public Vector3 size; public float at; }
        sealed class Shot { public LineRenderer line; public float at = -9; }

        LocalCombatDriver driver; RiftAttackFx sparks; Material crystal, petal, gold, soft, ring; readonly List<Mesh> meshes = new List<Mesh>();
        Transform root, seed, halo, mount; Light seedLight, gunLight; LineRenderer pillar, beam, beamGlow; readonly LineRenderer[] coil = new LineRenderer[2]; TrailRenderer tail;
        readonly List<Growth> grown = new List<Growth>(); readonly Transform[] flower = new Transform[Petals]; readonly List<Renderer> onGun = new List<Renderer>(); readonly Shot[] shots = new Shot[Bolts];
        float open, spin, flash, chime, sparkAt, handed = -9; int next; CameraShake shake; AudioSource burning;
        static readonly Color Sun = new Color(1f, .74f, .32f);

        bool Ready()
        {
            if (root != null) return true;
            driver = GetComponent<LocalCombatDriver>(); var source = Resources.Load<Material>("Bloom/BloomCrystal"); var light = Resources.Load<Material>("Bloom/BloomLight");
            if (lance == null || source == null || light == null) { enabled = false; return false; }
            sparks = driver.boss.GetComponent<RiftAttackFx>(); root = new GameObject("Sunlance").transform; var random = new System.Random(77);
            crystal = new Material(source) { hideFlags = HideFlags.DontSave }; crystal.SetFloat("_Wake", .55f); crystal.SetFloat("_Clear", .3f); crystal.SetFloat("_Crack", .05f); crystal.SetColor("_Deep", new Color(.42f, .17f, .03f)); crystal.SetColor("_Tip", new Color(1.0f, .62f, .18f)); crystal.SetColor("_Glow", new Color(1.25f, .72f, .22f));
            petal = new Material(crystal) { hideFlags = HideFlags.DontSave }; petal.SetColor("_Deep", new Color(.5f, .16f, .02f)); petal.SetColor("_Tip", new Color(1.15f, .8f, .28f));
            gold = Light(light, 0, new Color(3.4f, 2.3f, .9f), new Color(1.5f, .62f, .12f)); soft = Light(light, 0, new Color(1.3f, .8f, .28f), new Color(.7f, .3f, .07f)); ring = Light(light, 2, new Color(2.6f, 1.6f, .5f), new Color(1.1f, .45f, .1f));

            // the seed: a long crystal grain with a crown of small petals
            seed = new GameObject("Sunseed").transform; seed.SetParent(root, false);
            var grain = Piece(CrystalShape.Prism(random, .62f, .15f, .5f, true, true), seed, crystal); grain.localPosition = Vector3.zero;
            for (int i = 0; i < 7; i++) { var p = Leaf(random, .30f, .11f, seed); float a = i * Mathf.PI * 2 / 7; p.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))) * Quaternion.Euler(62, 0, 0); p.localPosition = p.localRotation * Vector3.up * .06f + Vector3.down * .16f; }
            seedLight = Lamp(seed, 8, 14); tail = seed.gameObject.AddComponent<TrailRenderer>(); tail.sharedMaterial = gold; tail.time = .7f; tail.minVertexDistance = .08f; tail.widthMultiplier = .42f; tail.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0)); tail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tail.textureMode = LineTextureMode.Stretch;
            pillar = Line("Light over the seed", soft, 1.1f, 2); halo = new GameObject("Ring under the seed").transform; halo.SetParent(root, false); halo.rotation = Quaternion.Euler(90, 0, 0); CrystalBloom.Dress(halo.gameObject, BloomShapes.Quad, ring);

            for (int i = 0; i < Bolts; i++) shots[i] = new Shot { line = Line("Bolt", gold, .2f, 2) };
            beam = Line("Dawn beam", gold, .55f, 2); beamGlow = Line("Dawn beam glow", soft, 1.7f, 2); for (int i = 0; i < 2; i++) coil[i] = Line("Dawn beam coil", gold, .13f, Turns);
            seed.gameObject.SetActive(false); halo.gameObject.SetActive(false);
            lance.BoltFired += Fired; lance.StageChanged += Changed; lance.BeamStarted += Burn; lance.Filled += Full; return true;
        }
        static Material Light(Material source, int mode, Color core, Color halo) { var m = new Material(source) { hideFlags = HideFlags.DontSave }; m.SetFloat("_Mode", mode); m.SetColor("_Core", core); m.SetColor("_Halo", halo); return m; }
        Transform Piece(CrystalPiece piece, Transform parent, Material material) { meshes.Add(piece.mesh); var go = new GameObject("Crystal"); go.transform.SetParent(parent, false); CrystalBloom.Cut(go, piece.mesh, material); return go.transform; }
        Transform Leaf(System.Random random, float length, float width, Transform parent) { var piece = CrystalShape.Petal(random, length, width, length * .16f, 1, .5f)[0]; var hold = new GameObject("Petal").transform; hold.SetParent(parent, false); Piece(piece, hold, petal).localPosition = piece.centre; return hold; }
        static Light Lamp(Transform on, float range, float intensity) { var l = new GameObject("Sunlight FX").AddComponent<Light>(); l.transform.SetParent(on, false); l.type = LightType.Point; l.shadows = LightShadows.None; l.range = range; l.intensity = intensity; l.color = Sun; return l; }
        LineRenderer Line(string name, Material material, float width, int points)
        {
            var l = new GameObject(name).AddComponent<LineRenderer>(); l.transform.SetParent(root, false); l.useWorldSpace = true; l.positionCount = points; l.sharedMaterial = material; l.widthMultiplier = width; l.textureMode = LineTextureMode.Stretch;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false; l.enabled = false; return l;
        }

        // ------------------------------------------------------------------ the rifle
        void Mount()
        {
            if (mount != null || driver.Feedback == null || driver.Feedback.Weapon == null) return;
            var random = new System.Random(1905); float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            mount = new GameObject("Sunlance crystals").transform; mount.SetParent(driver.Feedback.Weapon.transform, false);
            for (int i = 0; i < 12; i++)
            {
                // two rows along the barrel, leaning forward, longest near the receiver
                float side = i % 2 == 0 ? -1 : 1, along = Mathf.Lerp(.10f, .42f, i / 11f), tall = R(.10f, .15f) * Mathf.Lerp(1.15f, .7f, i / 11f);
                var c = Piece(CrystalShape.Prism(random, tall, tall * R(.17f, .23f), R(.1f, .9f)), mount, crystal); c.localPosition = new Vector3(side * R(.040f, .058f), R(-.035f, .03f), along);
                c.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(side * R(.55f, .95f), R(-.1f, .55f), R(.9f, 1.4f)).normalized); grown.Add(new Growth { transform = c, size = Vector3.one, at = i / 11f * .6f });
            }
            for (int i = 0; i < Petals; i++) { flower[i] = Leaf(random, .17f, .062f, mount); grown.Add(new Growth { transform = flower[i], size = Vector3.one, at = .45f + i * .04f }); }
            foreach (var r in mount.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; onGun.Add(r); }
            gunLight = Lamp(mount, 5, 0); gunLight.transform.localPosition = new Vector3(0, .05f, .75f);
        }
        void Rifle(float dt)
        {
            bool has = lance.Now >= Sunlance.Stage.Growing; if (has) Mount(); if (mount == null) return;
            var arc = driver.cameraView.transform; bool first = driver.IsFirstPerson, near = !first && Vector3.Distance(arc.position, driver.transform.position + Vector3.up * 1.7f) <= 1.1f, alive = driver.vitals.Alive;
            mount.gameObject.SetActive(has); if (!has) return;
            foreach (var r in onGun) if (r != null) r.enabled = !near;
            float age = lance.Now == Sunlance.Stage.Growing ? lance.Age / lance.growSeconds : 2; bool scoped = driver.IsScoped;
            foreach (var g in grown) { float k = Mathf.Clamp01((age - g.at * .75f) / .28f), s = 1 + 2.7f * Mathf.Pow(k - 1, 3) + 1.7f * Mathf.Pow(k - 1, 2); g.transform.localScale = g.size * Mathf.Max(.001f, s) * (scoped ? .55f : 1); }
            // The flower opens as the beam fills. Firing makes it flinch, the beam throws it wide open.
            float want = lance.Beaming ? 1.25f : .15f + .75f * lance.Charge; open = Mathf.Lerp(open, want, 1 - Mathf.Exp(-9 * dt)); spin += dt * (lance.Beaming ? 520 : lance.Ready ? 70 : 14);
            float kick = driver.Feedback.FireStrength;
            for (int i = 0; i < Petals; i++)
            {
                var around = Quaternion.Euler(0, 0, spin + i * 360f / Petals); float lean = Mathf.Lerp(14, 68, open) - kick * 12;
                flower[i].localRotation = around * Quaternion.Euler(90 - lean, 0, 0) * Quaternion.identity; flower[i].localPosition = new Vector3(0, 0, .47f) + around * Vector3.up * .052f;
            }
            float beat = lance.Ready ? .75f + .25f * Mathf.Sin(Time.time * 7) : 0; crystal.SetFloat("_Wake", Mathf.Clamp01(.35f + .4f * lance.Charge + .25f * beat + kick * .3f)); petal.SetFloat("_Wake", Mathf.Clamp01(.45f + .55f * Mathf.Max(lance.Charge, lance.Beaming ? 1 : 0)));
            flash = Mathf.MoveTowards(flash, 0, dt * 9); gunLight.intensity = alive ? 1.1f + 1.6f * lance.Charge + 9 * flash + (lance.BeamBurning ? 13 : 0) : 0;
        }

        // ------------------------------------------------------------------ every frame
        void LateUpdate()
        {
            if (lance == null || lance.Now == Sunlance.Stage.Absent && root == null || !Ready()) return;
            float dt = Time.deltaTime, now = Time.time; foreach (var m in new[] { gold, soft, ring }) m.SetFloat("_Now", now * .7f);
            SeedLight(now); Rifle(dt);
            foreach (var s in shots)
            {
                float k = 1 - (now - s.at) / .13f; s.line.enabled = k > 0; if (k <= 0) continue; s.line.widthMultiplier = .05f + .17f * k * k; s.line.startColor = new Color(1, 1, 1, k * .7f); s.line.endColor = new Color(1, 1, 1, k);
            }
            Beam(now, dt);
        }
        void SeedLight(float now)
        {
            bool out_ = lance.SeedOut; if (seed.gameObject.activeSelf != out_) { seed.gameObject.SetActive(out_); if (out_) { seed.position = lance.Seed; tail.Clear(); } }
            bool lies = lance.Now == Sunlance.Stage.Falling || lance.Now == Sunlance.Stage.Waiting; pillar.enabled = lies; halo.gameObject.SetActive(lies); if (!out_) return;
            seed.position = lance.Seed; seed.rotation = Quaternion.Euler(8 * Mathf.Sin(now * 1.3f), now * 95, 0); float show = lance.Now == Sunlance.Stage.Falling ? Mathf.Clamp01(lance.Age / lance.fallSeconds) : 1, beat = .8f + .2f * Mathf.Sin(now * 5); seedLight.intensity = 14 * beat;
            if (lies)
            {
                Vector3 floor = lance.Landing + Vector3.down * 1.1f; pillar.SetPosition(0, floor); pillar.SetPosition(1, floor + Vector3.up * 11); pillar.widthMultiplier = 1.2f * show; pillar.startColor = new Color(1, 1, 1, .55f * show * beat); pillar.endColor = new Color(1, 1, 1, 0);
                halo.position = floor; halo.localScale = Vector3.one * Mathf.Lerp(3.4f, 2.1f, show) * (.95f + .05f * beat); ring.SetFloat("_Strength", show * beat);
            }
            if (now > chime) { chime = now + .42f; GameAudio.At("bloom_tinkle", lance.Seed, .7f, 35, .12f, null, false, 120); if (sparks != null) sparks.CrystalFx(lance.Seed, Vector3.up, Sun, .7f, 5); }
        }
        void Beam(float now, float dt)
        {
            bool on = lance.Beaming; beam.enabled = beamGlow.enabled = on && lance.BeamBurning; foreach (var c in coil) c.enabled = on && lance.BeamBurning;
            if (!on) return;
            float t = lance.BeamClock - lance.beamWindup; Vector3 a = lance.BeamFrom, b = lance.BeamTo, way = (b - a).normalized;
            if (t < 0) { if (now > sparkAt) { sparkAt = now + .05f; if (sparks != null) sparks.CrystalFx(a + way * .15f, way, Sun, .8f, 4); } return; }
            float life = Mathf.Clamp01(t / .07f) * Mathf.Clamp01((lance.beamSeconds - t) / .22f), shiver = 1 + .16f * Mathf.Sin(now * 71) + .1f * Mathf.Sin(now * 43);
            beam.SetPosition(0, a); beam.SetPosition(1, b); beam.widthCurve = Wide; beam.widthMultiplier = .40f * life * shiver; beamGlow.SetPosition(0, a); beamGlow.SetPosition(1, b); beamGlow.widthCurve = Wide; beamGlow.widthMultiplier = 1.15f * life; beamGlow.startColor = new Color(1, 1, 1, .12f); beamGlow.endColor = new Color(1, 1, 1, .3f);
            Vector3 side = Vector3.Cross(way, Vector3.up); if (side.sqrMagnitude < .01f) side = Vector3.right; side.Normalize(); Vector3 up = Vector3.Cross(side, way); float length = (b - a).magnitude;
            for (int c = 0; c < 2; c++) { for (int i = 0; i < Turns; i++) { float u = i / (Turns - 1f), angle = u * length * 1.7f - now * 19 + c * Mathf.PI, r = Mathf.Min(1, u * 5) * .30f * life; coil[c].SetPosition(i, Vector3.Lerp(a, b, u) + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * r); } coil[c].widthMultiplier = .11f * life; }
            if (now > sparkAt) { sparkAt = now + .08f; if (sparks != null) sparks.CrystalFx(b - way * .2f, (Random.insideUnitSphere - way).normalized, Sun, 1.2f, 6); Shake(.12f, b); }
        }
        static readonly AnimationCurve Wide = new AnimationCurve(new Keyframe(0, .22f), new Keyframe(.12f, 1), new Keyframe(1, 1));

        // ------------------------------------------------------------------ moments
        void Changed(Sunlance.Stage stage)
        {
            if (stage == Sunlance.Stage.Falling) GameAudio.At("seed_fall", lance.Landing, 1, 60, 0, null, false, 20);
            else if (stage == Sunlance.Stage.Growing) { GameAudio.Near("lance_grow", 1, 0); GameAudio.Hush(.4f); flash = 1; Shake(.35f, transform.position); if (sparks != null) sparks.CrystalFx(transform.position + Vector3.up * 1.3f + transform.forward * .8f, Vector3.up, Sun, 1.8f, 26); }
        }
        void Fired(Vector3 from, Vector3 to, bool hit)
        {
            var s = shots[next]; next = (next + 1) % Bolts; s.at = Time.time; s.line.SetPosition(0, from); s.line.SetPosition(1, to); flash = 1; GameAudio.Near("lance_shot", .85f, .03f); GameAudio.Hush(.8f);
            if (sparks != null) sparks.CrystalFx(to, (from - to).normalized + Vector3.up * .3f, Sun, hit ? 1.5f : .9f, hit ? 12 : 5);
            if (hit && Time.time > handed) { handed = Time.time + .09f; GameAudio.At("crystal_break", to, .45f, 40, .12f, null, false, 100); }
        }
        void Burn() { GameAudio.Near("lance_beam", 1, 0); GameAudio.Hush(.3f); }
        void Full() { GameAudio.Near("lance_ready", .9f, 0); }
        void Shake(float amount, Vector3 at) { if (shake == null) shake = CameraShake.ForMainCamera(); if (shake != null) shake.Add(amount, at, 30); }
        void OnDestroy()
        {
            if (lance != null) { lance.BoltFired -= Fired; lance.StageChanged -= Changed; lance.BeamStarted -= Burn; lance.Filled -= Full; }
            if (root != null) Destroy(root.gameObject); if (mount != null) Destroy(mount.gameObject); foreach (var m in meshes) if (m != null) Destroy(m); foreach (var m in new[] { crystal, petal, gold, soft, ring }) if (m != null) Destroy(m);
        }
    }
}
