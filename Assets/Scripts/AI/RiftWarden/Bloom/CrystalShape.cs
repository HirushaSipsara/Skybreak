using System.Collections.Generic;
using UnityEngine;

namespace Skybreak.AI.RiftWarden
{
    /// <summary>One convex piece of crystal: its corner points (also its physics outline) and a flat-shaded mesh.</summary>
    public sealed class CrystalPiece { public Vector3[] outline; public Mesh mesh; public Vector3 centre; }

    /// <summary>
    /// Cuts crystals out of points. Every face carries what the crystal shader needs:
    /// uv.x = place along the crystal (0 base, 1 tip), uv.y = distance to the nearest edge of the face in metres,
    /// uv2.x = when this piece wakes (0..1), uv2.y = a random number per piece.
    /// </summary>
    public static class CrystalShape
    {
        public static CrystalPiece Hull(IList<Vector3> points, float wake, float chance, float from, float to, bool centred = true)
        {
            Vector3 centre = Vector3.zero; if (centred) { foreach (var p in points) centre += p; centre /= points.Count; }
            float low = float.MaxValue, high = float.MinValue; foreach (var p in points) { low = Mathf.Min(low, p.y); high = Mathf.Max(high, p.y); }
            var corners = new Vector3[points.Count]; for (int i = 0; i < corners.Length; i++) corners[i] = points[i] - centre;
            var vertices = new List<Vector3>(); var normals = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var faces = new List<int>();
            var seen = new List<Vector4>(); int n = corners.Length; var ring = new List<Vector3>();
            for (int a = 0; a < n; a++) for (int b = a + 1; b < n; b++) for (int c = b + 1; c < n; c++)
            {
                Vector3 normal = Vector3.Cross(corners[b] - corners[a], corners[c] - corners[a]); if (normal.sqrMagnitude < 1e-10f) continue;
                normal.Normalize(); float d = Vector3.Dot(normal, corners[a]); bool above = false, below = false;
                foreach (var p in corners) { float side = Vector3.Dot(normal, p) - d; if (side > 1e-4f) above = true; else if (side < -1e-4f) below = true; }
                if (above && below) continue;
                if (above) { normal = -normal; d = -d; }
                bool known = false; foreach (var s in seen) if (Vector3.Dot(normal, s) > .9999f && Mathf.Abs(d - s.w) < 1e-3f) { known = true; break; }
                if (known) continue; seen.Add(new Vector4(normal.x, normal.y, normal.z, d));
                ring.Clear(); foreach (var p in corners) if (Mathf.Abs(Vector3.Dot(normal, p) - d) < 1e-3f) ring.Add(p);
                Vector3 middle = Vector3.zero; foreach (var p in ring) middle += p; middle /= ring.Count;
                Vector3 x = (ring[0] - middle).normalized, y = Vector3.Cross(normal, x);
                ring.Sort((p, q) => Mathf.Atan2(Vector3.Dot(p - middle, y), Vector3.Dot(p - middle, x)).CompareTo(Mathf.Atan2(Vector3.Dot(q - middle, y), Vector3.Dot(q - middle, x))));
                float Along(Vector3 p) => Mathf.Lerp(from, to, Mathf.InverseLerp(low, high, p.y + centre.y));
                for (int i = 0; i < ring.Count; i++)
                {
                    Vector3 p = ring[i], q = ring[(i + 1) % ring.Count]; float reach = Vector3.Cross(q - p, middle - p).magnitude / Mathf.Max(1e-5f, (q - p).magnitude);
                    int at = vertices.Count; vertices.Add(p); vertices.Add(q); vertices.Add(middle); for (int k = 0; k < 3; k++) { normals.Add(normal); uv2.Add(new Vector2(wake, chance)); }
                    uv.Add(new Vector2(Along(p), 0)); uv.Add(new Vector2(Along(q), 0)); uv.Add(new Vector2(Along(middle), reach));
                    // Unity draws clockwise faces.
                    faces.Add(at); faces.Add(at + 1); faces.Add(at + 2);
                    if (Vector3.Dot(Vector3.Cross(q - p, middle - p), normal) < 0) { faces[faces.Count - 1] = at + 1; faces[faces.Count - 2] = at + 2; }
                }
            }
            var mesh = new Mesh { name = "Crystal piece", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetUVs(1, uv2); mesh.SetTriangles(faces, 0); mesh.RecalculateBounds();
            return new CrystalPiece { outline = corners, mesh = mesh, centre = centre };
        }

        // Width of a petal along its length.
        static readonly AnimationCurve Outline = new AnimationCurve(new Keyframe(0, .34f, 0, 1.8f), new Keyframe(.38f, 1, 0, 0), new Keyframe(.75f, .66f, -1.7f, -1.7f), new Keyframe(1, 0, -3.2f, 0));

        /// <summary>A petal along +Y whose front looks along +Z, already cut into the pieces it will break into.</summary>
        public static List<CrystalPiece> Petal(System.Random random, float length, float width, float depth, int cuts, float wake)
        {
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            float Back(float t) => -.09f * length * t * t;
            width *= R(.9f, 1.1f); length *= R(.95f, 1.05f); float ridge = R(-.12f, .12f), chance = R(0, 1);
            Vector3[] Cut(float t, float tilt)
            {
                float w = Outline.Evaluate(t) * width * .5f, h = depth * (.35f + .65f * Outline.Evaluate(t)) * (1 - t * .55f);
                return new[] { new Vector3(-w, (t + tilt) * length, Back(t)), new Vector3(w, (t - tilt) * length, Back(t)), new Vector3(ridge * w, t * length, Back(t) + h), new Vector3(-ridge * w, t * length, Back(t) - h * .45f) };
            }
            var at = new float[cuts + 1]; for (int i = 0; i <= cuts; i++) at[i] = i == 0 ? 0 : i == cuts ? 1 : i / (float)cuts + R(-.05f, .05f);
            var tilts = new float[cuts + 1]; for (int i = 1; i < cuts; i++) tilts[i] = R(-.05f, .05f);
            var pieces = new List<CrystalPiece>();
            for (int i = 0; i < cuts; i++)
            {
                var points = new List<Vector3>(Cut(at[i], tilts[i])); points.AddRange(Cut((at[i] + at[i + 1]) * .5f, 0));
                if (i == cuts - 1) points.Add(new Vector3(0, length, Back(1))); else points.AddRange(Cut(at[i + 1], tilts[i + 1]));
                pieces.Add(Hull(points, wake, chance, at[i], at[i + 1]));
            }
            return pieces;
        }

        /// <summary>A six-sided crystal along +Y with a pointed tip.</summary>
        public static CrystalPiece Prism(System.Random random, float height, float radius, float wake, bool bothEnds = false, bool centred = false)
        {
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            var points = new List<Vector3>(); float turn = R(0, 1), shoulder = R(.62f, .78f);
            for (int i = 0; i < 6; i++)
            {
                float a = (i + turn) * Mathf.PI / 3; var side = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius * R(.88f, 1.1f);
                points.Add(side * .82f + Vector3.up * (bothEnds ? height * .3f : 0)); points.Add(side + Vector3.up * height * shoulder);
            }
            points.Add(new Vector3(R(-.2f, .2f) * radius, height, R(-.2f, .2f) * radius)); if (bothEnds) points.Add(Vector3.zero);
            return Hull(points, wake, R(0, 1), 0, 1, centred);
        }
    }
}
