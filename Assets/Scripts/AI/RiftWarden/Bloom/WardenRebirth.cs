using System.Collections.Generic;
using Skybreak.Shards;
using UnityEngine;

namespace Skybreak.AI.RiftWarden
{
    /// <summary>
    /// The Warden's final form: crystal arms grown on the old bones, a mantle and a crown, and a halo of petals behind the
    /// shoulders. Looks only; health, targets, attacks and movement stay with RiftWardenBrain.
    /// </summary>
    public sealed class WardenRebirth : MonoBehaviour
    {
        struct Part { public Transform transform; public CrystalPiece piece; }
        readonly List<Part> parts = new List<Part>();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<GameObject> grown = new List<GameObject>();
        readonly List<Transform> petals = new List<Transform>();
        Material crystal, gold, ring;
        Transform halo, chest, body; RiftWardenBrain brain;
        Vector3 haloAt; Quaternion haloTurn; float spin; bool placed, broken;
        const int HaloPetals = 13;

        /// <summary>Call while the body stands in a neutral pose; the crystals are planted relative to it.</summary>
        public static WardenRebirth Grow(RiftWardenBrain brain, Transform body, Material crystalSource, Material lightSource, Ahead<Cut> cuts = null)
        {
            var form = new GameObject("Reborn crystal").AddComponent<WardenRebirth>(); form.brain = brain; form.body = body; form.Build(crystalSource, lightSource, cuts ?? new Ahead<Cut>(Cuts())); return form;
        }
        Transform Bone(string name) { foreach (var t in body.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t; return body; }

        /// <summary>One crystal of the form, and how far it leans where it grows.</summary>
        public struct Cut { public CrystalPiece piece; public float up, back; }
        /// <summary>Cuts every crystal in the order Build plants them. None of it depends on the body, so it can be done early.</summary>
        public static IEnumerable<Cut> Cuts()
        {
            var random = new System.Random(377); float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (int side = 0; side < 2; side++) for (int i = 0; i < 6; i++)
            {
                float k = i / 5f, up = R(.9f, 1.2f), back = R(.25f, .55f);
                yield return new Cut { up = up, back = back, piece = CrystalShape.Prism(random, Mathf.Lerp(.95f, .5f, Mathf.Abs(k - .35f) * 1.5f) * R(.85f, 1.15f), R(.10f, .16f), .1f * i) };
            }
            for (int i = 0; i < 7; i++) yield return new Cut { piece = CrystalShape.Prism(random, Mathf.Lerp(.62f, .30f, Mathf.Abs((i - 3) / 3f)), .055f, .1f, false) };
            for (int i = 0; i < HaloPetals; i++) foreach (var piece in CrystalShape.Petal(random, i % 2 == 0 ? 1.35f : 1.05f, .36f, .13f, HaloCuts, .2f + .05f * i)) yield return new Cut { piece = piece };
        }
        const int HaloCuts = 2;

        void Build(Material crystalSource, Material lightSource, Ahead<Cut> cuts)
        {
            crystal = new Material(crystalSource) { hideFlags = HideFlags.DontSave }; crystal.SetFloat("_Wake", .5f); crystal.SetFloat("_Clear", .3f);
            gold = new Material(crystal) { hideFlags = HideFlags.DontSave };
            gold.SetColor("_Deep", new Color(.55f, .22f, .05f)); gold.SetColor("_Tip", new Color(1.1f, .66f, .2f)); gold.SetFloat("_Wake", .8f);
            var arm = new Material(crystal) { hideFlags = HideFlags.DontSave }; arm.SetFloat("_Facets", 1); arm.SetFloat("_Clear", .22f); arm.SetFloat("_Crack", .22f); arm.SetFloat("_Wake", .4f); arms = arm;
            chest = Bone("Chest");
            Limb(brain.leftArm, arm); Limb(brain.rightArm, arm);

            Vector3 up = body.up, right = body.right, forward = body.forward; var head = Bone("Head"); var shoulders = new[] { Bone("UpperArm.L"), Bone("UpperArm.R") };
            for (int side = 0; side < 2; side++)
            {
                float s = Mathf.Sign(Vector3.Dot(shoulders[side].position - chest.position, right)); if (s == 0) s = side * 2 - 1;
                for (int i = 0; i < 6; i++)
                {
                    float k = i / 5f; Vector3 from = shoulders[side].position + up * .12f - forward * (.30f * k - .12f) - right * s * (.30f * k);
                    var cut = cuts.Next(); Vector3 to = (up * cut.up + right * s * Mathf.Lerp(.9f, .2f, k) - forward * cut.back).normalized;
                    Plant(cut.piece, chest, from, to, i % 3 == 1 ? gold : crystal);
                }
            }
            for (int i = 0; i < 7; i++)
            {
                float k = (i - 3) / 3f; Vector3 to = (up * 1.1f + right * k * .75f - forward * (.35f + .2f * Mathf.Abs(k))).normalized;
                Plant(cuts.Next().piece, head, head.position + up * .26f + right * k * .26f - forward * .10f, to, i % 2 == 1 ? gold : crystal);
            }

            halo = new GameObject("Petal halo").transform; halo.SetParent(transform, false);
            for (int i = 0; i < HaloPetals; i++)
            {
                var pivot = new GameObject("Halo petal").transform; pivot.SetParent(halo, false); petals.Add(pivot);
                for (int n = 0; n < HaloCuts; n++) { var piece = cuts.Next().piece; Place(piece, pivot, piece.centre, Quaternion.identity, i % 2 == 0 ? crystal : gold); }
            }
            ring = new Material(lightSource) { hideFlags = HideFlags.DontSave }; ring.SetFloat("_Mode", 2); ring.SetColor("_Core", new Color(2.6f, 1.75f, .85f)); ring.SetColor("_Halo", new Color(1.0f, .55f, .25f));
            var circle = new GameObject("Halo ring"); circle.transform.SetParent(halo, false); circle.transform.localScale = Vector3.one * 3.05f; circle.transform.localPosition = Vector3.forward * .06f;
            CrystalBloom.Dress(circle, BloomShapes.Quad, ring);
            haloSize = 0;
        }
        Material arms;
        float haloSize;

        void Limb(SkinnedMeshRenderer source, Material material)
        {
            if (source == null) return;
            var go = new GameObject("Crystal " + source.name); go.transform.SetParent(source.transform.parent, false); go.transform.SetLocalPositionAndRotation(source.transform.localPosition, source.transform.localRotation); go.transform.localScale = source.transform.localScale;
            var r = go.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = source.sharedMesh; r.bones = source.bones; r.rootBone = source.rootBone; r.localBounds = source.localBounds;
            var all = new Material[source.sharedMaterials.Length]; for (int i = 0; i < all.Length; i++) all[i] = material; r.sharedMaterials = all; r.updateWhenOffscreen = true;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; grown.Add(go);
        }
        void Plant(CrystalPiece piece, Transform bone, Vector3 at, Vector3 direction, Material material)
        {
            var go = new GameObject("Mantle crystal"); go.transform.SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, direction)); go.transform.SetParent(bone, true);
            CrystalBloom.Cut(go, piece.mesh, material); meshes.Add(piece.mesh); parts.Add(new Part { transform = go.transform, piece = piece }); grown.Add(go);
        }
        void Place(CrystalPiece piece, Transform parent, Vector3 at, Quaternion turn, Material material)
        {
            var go = new GameObject("Crystal"); go.transform.SetParent(parent, false); go.transform.localPosition = at; go.transform.localRotation = turn;
            CrystalBloom.Cut(go, piece.mesh, material); meshes.Add(piece.mesh); parts.Add(new Part { transform = go.transform, piece = piece });
        }

        // ------------------------------------------------------------------ the halo is also his ammunition
        readonly float[] regrow = new float[HaloPetals];
        /// <summary>Takes a petal out of the halo and says where it was. It grows again after a few seconds.</summary>
        public bool Take(int i, float seconds, out Vector3 at, out Quaternion turn)
        {
            at = Vector3.zero; turn = Quaternion.identity; if (broken || halo == null || i < 0 || i >= petals.Count) return false;
            at = petals[i].TransformPoint(Vector3.up * .55f); turn = petals[i].rotation; regrow[i] = seconds; return true;
        }
        /// <summary>A bone of the body this form grew on.</summary>
        public Transform Joint(string name) => Bone(name);

        /// <summary>Halo size 0..1, driven by the scene as it unfolds.</summary>
        public void Unfold(float k) => haloSize = k;
        public void Show(bool visible) { foreach (var g in grown) if (g != null) g.SetActive(visible); if (halo != null) halo.gameObject.SetActive(visible); }

        /// <summary>Follows the shoulders with a little weight. Uses real time while the world is held still.</summary>
        public void Follow(float dt, bool snap)
        {
            if (broken || halo == null || chest == null) return;
            Quaternion turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized, Vector3.up);
            Vector3 at = new Vector3(chest.position.x, Mathf.Max(chest.position.y + .28f, body.position.y + 1.2f), chest.position.z) - turn * Vector3.forward * .72f;
            if (snap || !placed || (at - haloAt).sqrMagnitude > 9) { haloAt = at; haloTurn = turn; placed = true; }
            float k = 1 - Mathf.Exp(-dt * 11); haloAt = Vector3.Lerp(haloAt, at, k); haloTurn = Quaternion.Slerp(haloTurn, turn, k); spin += dt * 11;
            halo.SetPositionAndRotation(haloAt, haloTurn * Quaternion.Euler(0, 0, spin)); halo.localScale = Vector3.one * Mathf.Max(.001f, haloSize);
            for (int i = 0; i < petals.Count; i++)
            {
                float a = i * Mathf.PI * 2 / petals.Count, lift = Mathf.Sin(spin * .09f + i * 2.4f) * .05f; Vector3 side = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                petals[i].localPosition = side * (1.62f + lift + (1 - haloSize) * 1.4f); petals[i].localRotation = Quaternion.LookRotation(Vector3.forward, side);
                regrow[i] = Mathf.Max(0, regrow[i] - dt); float grown = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 1.2f, regrow[i]));
                petals[i].localScale = Vector3.one * Mathf.Max(.001f, grown); bool there = grown > .01f; if (petals[i].gameObject.activeSelf != there) petals[i].gameObject.SetActive(there);
            }
            ring.SetFloat("_Now", spin * .3f); ring.SetFloat("_Strength", haloSize * .5f);
        }

        /// <summary>His death: everything that grew breaks off.</summary>
        public void Break(ShardWorld world, Vector3 centre)
        {
            if (broken) return; broken = true;
            foreach (var p in parts) if (p.transform != null && p.transform.lossyScale.x > .2f)
            {
                Vector3 away = (p.transform.position - centre).normalized;
                world.Add(p.transform, p.piece.outline, away * Random.Range(2.5f, 6f) + Vector3.up * Random.Range(1f, 4.5f), Random.insideUnitSphere * 9);
            }
            parts.Clear(); foreach (var g in grown) if (g != null && g.GetComponent<SkinnedMeshRenderer>() != null) Destroy(g); if (halo != null) Destroy(halo.gameObject);
        }

        void OnDestroy()
        {
            foreach (var g in grown) if (g != null) Destroy(g);
            foreach (var m in meshes) if (m != null) Destroy(m);
            foreach (var m in new[] { crystal, gold, ring, arms }) if (m != null) Destroy(m);
        }
    }
}
