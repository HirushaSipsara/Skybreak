using System.Collections.Generic;
using Skybreak.Shards;
using UnityEngine;

namespace Skybreak.AI.RiftWarden
{
    /// <summary>
    /// The crystal sunflower above the Rift Warden's arena: two rings of petals, a heart of seeds laid out by the golden
    /// angle, and roots of raw crystal below. Its front is local +Z. It sleeps, wakes seed by seed, closes into a bud,
    /// cracks, and finally hands every piece to the shard simulation.
    /// </summary>
    public sealed class CrystalBloom : MonoBehaviour
    {
        struct Part { public Transform transform; public CrystalPiece piece; }
        sealed class Petal { public Transform pivot; public bool inner; public float angle, delay, length, sway; }

        public const float HeartRadius = 1.3f, OuterLength = 4.3f, InnerLength = 3.3f;
        readonly List<Part> parts = new List<Part>();
        readonly List<Petal> petals = new List<Petal>();
        readonly List<Mesh> meshes = new List<Mesh>();
        Material petalMaterial, seedMaterial;
        Light heart;
        static readonly int WakeId = Shader.PropertyToID("_Wake"), CrackId = Shader.PropertyToID("_Crack");
        public bool Shattered { get; private set; }
        public int PieceCount => parts.Count;

        public static CrystalBloom Create(Material crystal)
        {
            var bloom = new GameObject("Aurora bloom").AddComponent<CrystalBloom>();
            bloom.Build(crystal); return bloom;
        }

        void Build(Material crystal)
        {
            var random = new System.Random(610);
            petalMaterial = new Material(crystal) { hideFlags = HideFlags.DontSave };
            seedMaterial = new Material(crystal) { hideFlags = HideFlags.DontSave };
            seedMaterial.SetColor("_Deep", new Color(.55f, .22f, .05f)); seedMaterial.SetColor("_Tip", new Color(1.1f, .66f, .2f)); seedMaterial.SetColor("_Edge", new Color(1.3f, .95f, .5f)); seedMaterial.SetFloat("_Clear", .3f);
            Ring(random, 21, false, OuterLength, 1.02f, .30f, 3); Ring(random, 13, true, InnerLength, .82f, .26f, 3);

            // Seeds: n-th seed at n x 137.5 degrees and distance proportional to sqrt(n), exactly how a sunflower packs them.
            const int seeds = 89; float golden = Mathf.PI * (3 - Mathf.Sqrt(5));
            for (int n = 0; n < seeds; n++)
            {
                float r = HeartRadius * Mathf.Sqrt((n + .5f) / seeds), a = n * golden, k = r / HeartRadius;
                var piece = CrystalShape.Prism(random, Mathf.Lerp(.62f, .30f, k * k), .088f, k * .45f, false, true);
                var lean = Quaternion.LookRotation(Vector3.forward, Vector3.up) * Quaternion.Euler(90, 0, 0);
                var side = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                Quaternion turn = Quaternion.FromToRotation(Vector3.forward, (Vector3.forward + side * k * .5f).normalized) * lean;
                Place(piece, transform, side * r + turn * piece.centre, turn, seedMaterial);
            }
            // Roots: raw crystal hanging behind the heart.
            for (int i = 0; i < 15; i++)
            {
                float a = i * golden, r = HeartRadius * .85f * Mathf.Sqrt(i / 15f), k = r / HeartRadius;
                var piece = CrystalShape.Prism(random, Mathf.Lerp(3.1f, .9f, k) * Mathf.Lerp(.8f, 1.1f, (float)random.NextDouble()), Mathf.Lerp(.34f, .20f, k), .1f + .3f * k, false, true);
                var side = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                Quaternion turn = Quaternion.FromToRotation(Vector3.up, (Vector3.back + side * k * .55f).normalized);
                Place(piece, transform, side * r + turn * piece.centre, turn, petalMaterial);
            }
            var lamp = new GameObject("Bloom light"); lamp.transform.SetParent(transform, false); lamp.transform.localPosition = Vector3.forward * 1.6f;
            heart = lamp.AddComponent<Light>(); heart.type = LightType.Point; heart.range = 17; heart.shadows = LightShadows.None; heart.color = new Color(1, .74f, .42f); heart.intensity = 0;
            Pose(1, .1f, 0, 0);
        }

        void Ring(System.Random random, int count, bool inner, float length, float width, float depth, int cuts)
        {
            for (int i = 0; i < count; i++)
            {
                float own = (float)random.NextDouble(), wake = (inner ? .35f : .55f) + .4f * Mathf.Repeat(i * .618f, 1);
                var pivot = new GameObject(inner ? "Inner petal" : "Outer petal").transform; pivot.SetParent(transform, false);
                petals.Add(new Petal { pivot = pivot, inner = inner, angle = (i + (inner ? .5f : 0)) * Mathf.PI * 2 / count, delay = own, length = length, sway = own * 7 });
                foreach (var piece in CrystalShape.Petal(random, length, width, depth, cuts, wake)) Place(piece, pivot, piece.centre, Quaternion.identity, petalMaterial);
            }
        }

        void Place(CrystalPiece piece, Transform parent, Vector3 at, Quaternion turn, Material material)
        {
            var go = new GameObject("Crystal"); go.transform.SetParent(parent, false); go.transform.localPosition = at; go.transform.localRotation = turn;
            Cut(go, piece.mesh, material); meshes.Add(piece.mesh); parts.Add(new Part { transform = go.transform, piece = piece });
        }
        static Material depth;
        /// <summary>A crystal: its depth first, then its look.</summary>
        public static MeshRenderer Cut(GameObject go, Mesh mesh, Material material)
        {
            var r = Dress(go, mesh, material); if (depth == null) depth = Resources.Load<Material>("Bloom/BloomDepth");
            if (depth != null) r.sharedMaterials = new[] { depth, material }; return r;
        }
        public static MeshRenderer Dress(GameObject go, Mesh mesh, Material material)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return r;
        }

        /// <summary>Everything about its look: open 1 = full flower, 0 = closed bud. Wake and crack run 0..1.</summary>
        public void Pose(float open, float wake, float crack, float time)
        {
            if (Shattered) return;
            foreach (var p in petals)
            {
                float early = p.inner ? 0 : .22f, k = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(early + p.delay * .18f, early + p.delay * .18f + .6f, 1 - open));
                float breathe = Mathf.Sin(time * .9f + p.sway) * 2.2f * open, seat = Mathf.Lerp(p.inner ? 1.32f : 1.62f, p.inner ? 1.12f : 1.22f, k);
                float shut = 90 + Mathf.Asin(Mathf.Clamp01(seat / p.length)) * Mathf.Rad2Deg - 1.5f, pitch = Mathf.Lerp(shut, p.inner ? 27 : -5, k) + breathe, rad = pitch * Mathf.Deg2Rad;
                Vector3 side = new Vector3(Mathf.Cos(p.angle), Mathf.Sin(p.angle), 0);
                Vector3 along = side * Mathf.Cos(rad) + Vector3.forward * Mathf.Sin(rad), front = -side * Mathf.Sin(rad) + Vector3.forward * Mathf.Cos(rad);
                p.pivot.localPosition = side * seat + Vector3.back * (p.inner ? 0 : .12f); p.pivot.localRotation = Quaternion.LookRotation(front, along);
            }
            petalMaterial.SetFloat(WakeId, wake); petalMaterial.SetFloat(CrackId, crack); seedMaterial.SetFloat(WakeId, Mathf.Clamp01(wake * 1.5f + .12f)); seedMaterial.SetFloat(CrackId, crack);
            heart.intensity = 3.5f + wake * 46 + crack * 60;
        }

        /// <summary>Breaks along the cuts it was built with. The pieces leave from exactly where they are.</summary>
        public void Shatter(ShardWorld world, Vector3 centre, float speed)
        {
            if (Shattered) return; Shattered = true;
            // Giving a piece to the simulation costs time, so every third piece leaves now and the others in the next two frames.
            var pieces = parts.ToArray(); parts.Clear(); Release(pieces, 0, world, centre, speed); StartCoroutine(ReleaseRest(pieces, world, centre, speed));
            petalMaterial.SetFloat(WakeId, .75f); seedMaterial.SetFloat(WakeId, 1); petalMaterial.SetFloat(CrackId, .15f); seedMaterial.SetFloat(CrackId, 0);
            heart.intensity = 0;
        }
        const int Waves = 3;
        static System.Collections.IEnumerator ReleaseRest(Part[] pieces, ShardWorld world, Vector3 centre, float speed) { for (int wave = 1; wave < Waves; wave++) { yield return null; Release(pieces, wave, world, centre, speed); } }
        static void Release(Part[] pieces, int wave, ShardWorld world, Vector3 centre, float speed)
        {
            if (world == null) return;
            for (int i = wave; i < pieces.Length; i += Waves)
            {
                var part = pieces[i]; if (part.transform == null) continue;
                Vector3 away = part.transform.position - centre, flat = away; flat.y *= .55f; float size = part.piece.mesh.bounds.size.magnitude;
                Vector3 velocity = flat.normalized * speed * Random.Range(.55f, 1.1f) * Mathf.Lerp(1.25f, .8f, Mathf.InverseLerp(.4f, 2, size)) + Vector3.up * Random.Range(0, 3.2f);
                world.Add(part.transform, part.piece.outline, velocity, Random.insideUnitSphere * Mathf.Lerp(9, 3.2f, Mathf.InverseLerp(.4f, 2, size)));
            }
        }
        /// <summary>The broken pieces lose their light.</summary>
        public void Cool(float k) { petalMaterial.SetFloat(WakeId, Mathf.Lerp(.75f, .12f, k)); seedMaterial.SetFloat(WakeId, Mathf.Lerp(1, .2f, k)); petalMaterial.SetFloat(CrackId, Mathf.Lerp(.15f, 0, k)); }

        public void SetVisible(bool visible) { if (gameObject.activeSelf != visible) gameObject.SetActive(visible); }

        void OnDestroy()
        {
            foreach (var m in meshes) if (m != null) Destroy(m);
            if (petalMaterial != null) Destroy(petalMaterial); if (seedMaterial != null) Destroy(seedMaterial);
        }
    }
}
