using System.Collections.Generic;
using UnityEngine;

namespace Skybreak.AI.RiftWarden
{
    /// <summary>Shapes used by the bloom scene: a plain square and the rock tube of the rift.</summary>
    public static class BloomShapes
    {
        static Mesh quad;
        public static Mesh Quad
        {
            get
            {
                if (quad != null) return quad;
                quad = new Mesh { name = "Bloom quad", hideFlags = HideFlags.DontSave };
                quad.vertices = new[] { new Vector3(-1, -1), new Vector3(1, -1), new Vector3(-1, 1), new Vector3(1, 1) };
                quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) }; quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                quad.triangles = new[] { 0, 2, 1, 1, 2, 3 }; quad.RecalculateBounds(); return quad;
            }
        }

        public const float TunnelLength = 176;
        /// <summary>The middle of the rift, <paramref name="z"/> metres in.</summary>
        public static Vector3 Path(float z) => new Vector3(Mathf.Sin(z * .047f) * 8 + Mathf.Sin(z * .023f + 1) * 5, Mathf.Cos(z * .041f) * 6 + Mathf.Sin(z * .09f) * 1.4f, z);
        public static Vector3 Along(float z) => (Path(z + .5f) - Path(z - .5f)).normalized;
        /// <summary>A frame around the path: x and y are across it.</summary>
        public static Vector3 Around(float z, float angle, float radius)
        {
            Vector3 f = Along(z), x = Vector3.Cross(Vector3.up, f).normalized, y = Vector3.Cross(f, x); return Path(z) + (x * Mathf.Cos(angle) + y * Mathf.Sin(angle)) * radius;
        }

        static float Bump(float z, float a)
        {
            // Sampled on a circle so the seam closes.
            float x = Mathf.Cos(a) * 1.5f + 20, y = Mathf.Sin(a) * 1.5f + 20;
            float big = Mathf.PerlinNoise(x + z * .11f, y - z * .07f), small = Mathf.PerlinNoise(x * 3.1f + z * .43f, y * 3.1f + z * .29f);
            return (big - .45f) * 5.2f + (small - .5f) * 2.1f;
        }
        public static float Wall(float z, float a) => Mathf.Max(3.1f, 6.6f - Bump(z, a));

        /// <summary>Raw rock, flat-shaded, seen from the inside.</summary>
        public static Mesh Tunnel()
        {
            const int around = 30; int rings = Mathf.RoundToInt(TunnelLength / 1.7f);
            var grid = new Vector3[rings + 1, around + 1];
            for (int r = 0; r <= rings; r++) for (int s = 0; s <= around; s++)
            {
                float z = r * TunnelLength / rings, a = (s % around + (r & 1) * .5f) * Mathf.PI * 2 / around; grid[r, s] = Around(z, a, Wall(z, a));
            }
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            void Face(Vector3 a, Vector3 b, Vector3 c, float z)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized; if (Vector3.Dot(normal, Path(z) - a) < 0) normal = -normal;
                foreach (var p in new[] { a, b, c }) { t.Add(v.Count); v.Add(p); n.Add(normal); }
            }
            for (int r = 0; r < rings; r++) for (int s = 0; s < around; s++)
            {
                float z = (r + .5f) * TunnelLength / rings;
                Face(grid[r, s], grid[r, s + 1], grid[r + 1, s], z); Face(grid[r, s + 1], grid[r + 1, s + 1], grid[r + 1, s], z);
            }
            var mesh = new Mesh { name = "Rift tunnel", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); return mesh;
        }
    }
}
