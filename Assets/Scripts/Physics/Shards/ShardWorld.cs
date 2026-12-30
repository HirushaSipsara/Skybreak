using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Skybreak.Shards
{
    /// <summary>
    /// Broken crystal, simulated by Jolt Physics (Assets/Plugins/SkybreakJolt, source in Tools/Native/SkybreakJolt).
    /// It is separate from Unity's physics: shards bounce off the level and are kicked by the characters, but never block
    /// a path, a shot or a jump. Without the library (another platform) Unity rigidbodies on the debris layer do the same job.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class ShardWorld : MonoBehaviour
    {
        const string Library = "SkybreakJolt";
        const uint None = 0xffffffff;
        [DllImport(Library)] static extern int sj_version();
        [DllImport(Library)] static extern IntPtr sj_create(int maxBodies, float gravity);
        [DllImport(Library)] static extern void sj_destroy(IntPtr world);
        [DllImport(Library)] static extern uint sj_add_static_box(IntPtr world, ref Vector3 position, ref Quaternion rotation, ref Vector3 half, float friction, float restitution);
        [DllImport(Library)] static extern uint sj_add_static_mesh(IntPtr world, Vector3[] vertices, int vertexCount, int[] indices, int indexCount, float friction, float restitution);
        [DllImport(Library)] static extern uint sj_add_shard(IntPtr world, Vector3[] points, int count, ref Vector3 position, ref Quaternion rotation, float density, float friction, float restitution, ref Vector3 velocity, ref Vector3 spin);
        [DllImport(Library)] static extern uint sj_add_pusher(IntPtr world, ref Vector3 position, float halfHeight, float radius);
        [DllImport(Library)] static extern void sj_move_pusher(IntPtr world, uint id, ref Vector3 position, float dt);
        [DllImport(Library)] static extern void sj_blast(IntPtr world, uint[] ids, int count, ref Vector3 centre, float radius, float speed, float lift);
        [DllImport(Library)] static extern void sj_step(IntPtr world, float dt, int steps);
        [DllImport(Library)] static extern void sj_read(IntPtr world, uint[] ids, int count, [Out] Pose[] poses);
        [DllImport(Library)] static extern int sj_take_hits(IntPtr world, [Out] Vector4[] hits, int max);
        [DllImport(Library)] static extern void sj_remove(IntPtr world, uint id);
        [DllImport(Library)] static extern int sj_awake(IntPtr world);

        sealed class Shard { public Transform transform; public Rigidbody body; public Vector3 size; public float born, life; }
        sealed class Pusher { public Transform actor; public uint id; public float height; }

        /// <summary>A shard struck something: where, and how fast.</summary>
        public event Action<Vector3, float> Struck;
        /// <summary>Speed of the shards' own time. Independent of Time.timeScale while <see cref="Unscaled"/> is set.</summary>
        public float Pace = 1;
        public bool Unscaled;
        /// <summary>Shards shrink away after this many seconds of their own time, so they never hide an attack warning for long.</summary>
        public Vector2 lifetime = new Vector2(7, 12);
        public int Count => shards.Count;
        public int Awake_ => world != IntPtr.Zero ? sj_awake(world) : 0;
        public bool UsesJolt => world != IntPtr.Zero;
        public float LastStepMilliseconds { get; private set; }

        static bool? available;
        /// <summary>True when the Jolt library is present and answers.</summary>
        public static bool Available
        {
            get
            {
                if (available.HasValue) return available.Value;
                try { available = sj_version() >= 50700; }
                catch (Exception error) when (error is DllNotFoundException || error is EntryPointNotFoundException || error is BadImageFormatException) { available = false; }
                return available.Value;
            }
        }

        IntPtr world;
        readonly List<Shard> shards = new List<Shard>();
        readonly List<Pusher> pushers = new List<Pusher>();
        uint[] ids = new uint[256]; Pose[] poses = new Pose[256];
        readonly Vector4[] hits = new Vector4[32];
        readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
        float clock, bottom;

        public static ShardWorld Create(string name, Vector3 centre, float radius, float floor)
        {
            var made = new GameObject(name).AddComponent<ShardWorld>();
            made.transform.position = centre; made.bottom = floor - 2;
            if (Available) { made.world = sj_create(768, -9.81f); made.ReadLevel(centre, radius, floor); }
            return made;
        }

        // The floor is one slab; everything standing on it is copied from the level's own colliders.
        void ReadLevel(Vector3 centre, float radius, float floor)
        {
            Vector3 slab = new Vector3(centre.x, floor - 4, centre.z), half = new Vector3(radius * 1.6f, 4, radius * 1.6f); var flat = Quaternion.identity;
            sj_add_static_box(world, ref slab, ref flat, ref half, .55f, .25f);
            foreach (var c in Physics.OverlapSphere(centre, radius, ~(1 << 8), QueryTriggerInteraction.Ignore))
            {
                if (c.attachedRigidbody != null || c.bounds.max.y < floor + .06f) continue;
                if (c is BoxCollider box)
                {
                    var t = box.transform; Vector3 at = t.TransformPoint(box.center), scale = t.lossyScale; var turn = t.rotation;
                    var h = Vector3.Scale(box.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z))) * .5f;
                    sj_add_static_box(world, ref at, ref turn, ref h, .5f, .3f);
                }
                else if (c is MeshCollider mesh && mesh.sharedMesh != null && mesh.sharedMesh.isReadable)
                {
                    var points = mesh.sharedMesh.vertices; for (int i = 0; i < points.Length; i++) points[i] = c.transform.TransformPoint(points[i]);
                    var faces = mesh.sharedMesh.triangles; if (faces.Length > 0) sj_add_static_mesh(world, points, points.Length, faces, faces.Length, .5f, .3f);
                }
                else
                {
                    Vector3 at = c.bounds.center, h = c.bounds.extents; sj_add_static_box(world, ref at, ref flat, ref h, .5f, .3f);
                }
            }
        }

        /// <summary>Hands a piece over to the simulation. The points are its convex outline in its own space, at scale 1.</summary>
        public void Add(Transform piece, Vector3[] outline, Vector3 velocity, Vector3 spin)
        {
            piece.SetParent(transform, true);
            var shard = new Shard { transform = piece, size = piece.localScale, born = clock, life = UnityEngine.Random.Range(lifetime.x, lifetime.y) };
            uint id = None;
            if (world != IntPtr.Zero)
            {
                Vector3 at = piece.position; var turn = piece.rotation; var points = outline;
                if ((piece.lossyScale - Vector3.one).sqrMagnitude > 1e-6f) { points = new Vector3[outline.Length]; for (int i = 0; i < points.Length; i++) points[i] = Vector3.Scale(outline[i], piece.lossyScale); }
                id = sj_add_shard(world, points, points.Length, ref at, ref turn, 2.4f, .42f, .34f, ref velocity, ref spin);
                if (id == None) { Destroy(piece.gameObject); return; }
            }
            else
            {
                piece.gameObject.layer = 8;
                var bounds = new Bounds(outline[0], Vector3.zero); foreach (var p in outline) bounds.Encapsulate(p);
                var box = piece.gameObject.AddComponent<BoxCollider>(); box.center = bounds.center; box.size = bounds.size * .8f; box.excludeLayers = 1 << 8;
                shard.body = piece.gameObject.AddComponent<Rigidbody>(); shard.body.linearVelocity = velocity; shard.body.angularVelocity = spin; shard.body.interpolation = RigidbodyInterpolation.Interpolate;
            }
            int n = shards.Count; if (n >= ids.Length) { Array.Resize(ref ids, n * 2); Array.Resize(ref poses, n * 2); }
            ids[n] = id; shards.Add(shard);
        }

        /// <summary>A character that shoves shards aside as it walks.</summary>
        public void AddPusher(Transform actor, float height, float radius)
        {
            if (world == IntPtr.Zero || actor == null) return;
            foreach (var p in pushers) if (p.actor == actor) return;
            Vector3 at = actor.position + Vector3.up * (height * .5f);
            pushers.Add(new Pusher { actor = actor, height = height, id = sj_add_pusher(world, ref at, Mathf.Max(.05f, height * .5f - radius), radius) });
        }

        /// <summary>Keeps pieces off the glass while a scene is filmed: they slide around an unseen ball at the camera.</summary>
        public void Lens(Transform camera)
        {
            if (world == IntPtr.Zero || camera == lens) return;
            if (lens != null) { for (int i = pushers.Count - 1; i >= 0; i--) if (pushers[i].actor == lens) { sj_remove(world, pushers[i].id); pushers.RemoveAt(i); } }
            lens = camera; if (camera == null) return;
            Vector3 at = camera.position; pushers.Add(new Pusher { actor = camera, id = sj_add_pusher(world, ref at, .05f, 1.35f) });
        }
        Transform lens;

        public void Blast(Vector3 centre, float radius, float speed, float lift)
        {
            if (world != IntPtr.Zero) sj_blast(world, ids, shards.Count, ref centre, radius, speed, lift);
            else foreach (var s in shards) if (s.body != null) s.body.AddExplosionForce(speed, centre, radius, lift * .2f, ForceMode.VelocityChange);
        }

        void Update()
        {
            if (Time.timeScale <= 0) return;    // paused
            float dt = Mathf.Min(Unscaled ? Time.unscaledDeltaTime : Time.deltaTime, 1f / 20) * Pace;
            if (dt <= 0 || shards.Count == 0) return;
            clock += dt;
            if (world != IntPtr.Zero)
            {
                foreach (var p in pushers) if (p.actor != null) { Vector3 at = p.actor.position + Vector3.up * (p.height * .5f); sj_move_pusher(world, p.id, ref at, dt); }
                watch.Restart(); sj_step(world, dt, Mathf.CeilToInt(dt * 70)); watch.Stop(); LastStepMilliseconds = (float)watch.Elapsed.TotalMilliseconds;
                sj_read(world, ids, shards.Count, poses);
                int struck = sj_take_hits(world, hits, hits.Length);
                if (Struck != null) for (int i = 0; i < struck; i++) Struck(hits[i], hits[i].w);
            }
            for (int i = shards.Count - 1; i >= 0; i--)
            {
                var s = shards[i]; float left = s.life - (clock - s.born);
                if (s.transform == null || left <= 0 || s.transform.position.y < bottom) { Remove(i); continue; }
                if (world != IntPtr.Zero) s.transform.SetPositionAndRotation(poses[i].position, poses[i].rotation);
                if (left < 1.2f) { float k = left / 1.2f; s.transform.localScale = s.size * (k * k * (3 - 2 * k)); }
            }
        }
        void Remove(int i)
        {
            if (world != IntPtr.Zero) sj_remove(world, ids[i]);
            if (shards[i].transform != null) Destroy(shards[i].transform.gameObject);
            int last = shards.Count - 1; shards[i] = shards[last]; ids[i] = ids[last]; poses[i] = poses[last]; shards.RemoveAt(last);
        }
        public void Clear() { for (int i = shards.Count - 1; i >= 0; i--) Remove(i); }

        void OnDestroy() { if (world != IntPtr.Zero) { sj_destroy(world); world = IntPtr.Zero; } }
    }
}
