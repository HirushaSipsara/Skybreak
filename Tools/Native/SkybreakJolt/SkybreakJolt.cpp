// SkybreakJolt - a small C interface over Jolt Physics (https://github.com/jrouwe/JoltPhysics, MIT, v5.7.0).
// It exposes only what the game's crystal debris needs: static level shapes, convex shards, kinematic
// pushers, stepping, poses, and the hits that should make a sound. Built by build.bat in this folder.
#include <Jolt/Jolt.h>
#include <Jolt/RegisterTypes.h>
#include <Jolt/Core/Factory.h>
#include <Jolt/Core/TempAllocator.h>
#include <Jolt/Core/JobSystemSingleThreaded.h>
#include <Jolt/Physics/PhysicsSettings.h>
#include <Jolt/Physics/PhysicsSystem.h>
#include <Jolt/Physics/Collision/Shape/BoxShape.h>
#include <Jolt/Physics/Collision/Shape/CapsuleShape.h>
#include <Jolt/Physics/Collision/Shape/ConvexHullShape.h>
#include <Jolt/Physics/Collision/Shape/MeshShape.h>
#include <Jolt/Physics/Collision/ContactListener.h>
#include <Jolt/Physics/Body/BodyCreationSettings.h>
#include <Jolt/Physics/Body/BodyLock.h>
#include <mutex>
#include <cmath>
#include <new>
using namespace JPH;
#define API extern "C" __declspec(dllexport)

namespace
{
constexpr ObjectLayer kStatic = 0, kMoving = 1;
constexpr uint32 kInvalid = 0xffffffff;
constexpr int kMaxHits = 64;

class BroadPhaseLayers final : public BroadPhaseLayerInterface
{
public:
    uint GetNumBroadPhaseLayers() const override { return 2; }
    BroadPhaseLayer GetBroadPhaseLayer(ObjectLayer l) const override { return BroadPhaseLayer((BroadPhaseLayer::Type)l); }
#if defined(JPH_EXTERNAL_PROFILE) || defined(JPH_PROFILE_ENABLED)
    const char *GetBroadPhaseLayerName(BroadPhaseLayer l) const override { return l == BroadPhaseLayer(0) ? "static" : "moving"; }
#endif
};
class VsBroadPhase final : public ObjectVsBroadPhaseLayerFilter
{ public: bool ShouldCollide(ObjectLayer a, BroadPhaseLayer b) const override { return a == kMoving || b == BroadPhaseLayer(1); } };
class LayerPairs final : public ObjectLayerPairFilter
{ public: bool ShouldCollide(ObjectLayer a, ObjectLayer b) const override { return a == kMoving || b == kMoving; } };

struct Hit { float x, y, z, speed; };

class Hits final : public ContactListener
{
public:
    void OnContactAdded(const Body &a, const Body &b, const ContactManifold &m, ContactSettings &) override
    {
        RVec3 p = m.GetWorldSpaceContactPointOn1(0);
        float speed = std::abs((a.GetPointVelocity(p) - b.GetPointVelocity(p)).Dot(m.mWorldSpaceNormal));
        if (speed < 1.0f) return;
        std::lock_guard<std::mutex> lock(mutex);
        if (count < kMaxHits) hits[count++] = { (float)p.GetX(), (float)p.GetY(), (float)p.GetZ(), speed };
    }
    std::mutex mutex; Hit hits[kMaxHits]; int count = 0;
};

struct World
{
    explicit World(uint maxBodies) : temp(16 * 1024 * 1024), jobs(cMaxPhysicsJobs)
    { system.Init(maxBodies, 0, 8192, 4096, layers, vsBroad, pairs); system.SetContactListener(&hits); }
    BroadPhaseLayers layers; VsBroadPhase vsBroad; LayerPairs pairs; Hits hits;
    TempAllocatorImplWithMallocFallback temp; JobSystemSingleThreaded jobs; PhysicsSystem system;
};

int gWorlds = 0;
std::mutex gLifetime;

Vec3 V(const float *f) { return Vec3(f[0], f[1], f[2]); }
Quat Q(const float *f) { Quat q(f[0], f[1], f[2], f[3]); return q.LengthSq() > 1e-8f ? q.Normalized() : Quat::sIdentity(); }

uint32 Add(World *w, const ShapeSettings::ShapeResult &shape, const float *pos, const float *rot, EMotionType motion,
           float friction, float restitution, const float *velocity = nullptr, const float *spin = nullptr)
{
    if (shape.HasError()) return kInvalid;
    BodyCreationSettings s(shape.Get(), RVec3(V(pos)), Q(rot), motion, motion == EMotionType::Static ? kStatic : kMoving);
    s.mFriction = friction; s.mRestitution = restitution;
    if (motion == EMotionType::Dynamic)
    {
        s.mMotionQuality = EMotionQuality::LinearCast;   // thin, fast shards must not pass through the floor
        s.mLinearDamping = .04f; s.mAngularDamping = .12f;
        if (velocity) s.mLinearVelocity = V(velocity);
        if (spin) s.mAngularVelocity = V(spin);
    }
    BodyID id = w->system.GetBodyInterface().CreateAndAddBody(s, motion == EMotionType::Static ? EActivation::DontActivate : EActivation::Activate);
    return id.IsInvalid() ? kInvalid : id.GetIndexAndSequenceNumber();
}
}

API int sj_version() { return JPH_VERSION_MAJOR * 10000 + JPH_VERSION_MINOR * 100 + JPH_VERSION_PATCH; }

API World *sj_create(int maxBodies, float gravity)
{
    std::lock_guard<std::mutex> lock(gLifetime);
    if (gWorlds++ == 0) { RegisterDefaultAllocator(); Factory::sInstance = new Factory(); RegisterTypes(); }
    World *w = new World((uint)maxBodies);
    w->system.SetGravity(Vec3(0, gravity, 0));
    return w;
}
API void sj_destroy(World *w)
{
    if (w == nullptr) return;
    std::lock_guard<std::mutex> lock(gLifetime);
    delete w;
    if (--gWorlds == 0) { UnregisterTypes(); delete Factory::sInstance; Factory::sInstance = nullptr; }
}
API uint32 sj_add_static_box(World *w, const float *pos, const float *rot, const float *half, float friction, float restitution)
{
    Vec3 h = Vec3::sMax(V(half), Vec3::sReplicate(.005f));
    BoxShapeSettings s(h, std::min(cDefaultConvexRadius, h.ReduceMin() * .5f)); s.SetEmbedded();
    return Add(w, s.Create(), pos, rot, EMotionType::Static, friction, restitution);
}
API uint32 sj_add_static_mesh(World *w, const float *vertices, int vertexCount, const int *indices, int indexCount, float friction, float restitution)
{
    VertexList v; v.reserve(vertexCount); IndexedTriangleList t; t.reserve(indexCount / 3);
    for (int i = 0; i < vertexCount; i++) v.push_back(Float3(vertices[i * 3], vertices[i * 3 + 1], vertices[i * 3 + 2]));
    for (int i = 0; i + 2 < indexCount; i += 3) t.push_back(IndexedTriangle(indices[i], indices[i + 1], indices[i + 2], 0));
    MeshShapeSettings s(std::move(v), std::move(t)); s.SetEmbedded();
    const float zero[3] = {}, identity[4] = { 0, 0, 0, 1 };
    return Add(w, s.Create(), zero, identity, EMotionType::Static, friction, restitution);
}
API uint32 sj_add_shard(World *w, const float *points, int pointCount, const float *pos, const float *rot, float density,
                        float friction, float restitution, const float *velocity, const float *spin)
{
    Array<Vec3> p; p.reserve(pointCount);
    for (int i = 0; i < pointCount; i++) p.push_back(V(points + i * 3));
    ConvexHullShapeSettings s(p, .01f); s.mDensity = density; s.SetEmbedded();
    return Add(w, s.Create(), pos, rot, EMotionType::Dynamic, friction, restitution, velocity, spin);
}
API uint32 sj_add_pusher(World *w, const float *pos, float halfHeight, float radius)
{
    CapsuleShapeSettings s(halfHeight, radius); s.SetEmbedded();
    const float identity[4] = { 0, 0, 0, 1 };
    return Add(w, s.Create(), pos, identity, EMotionType::Kinematic, .4f, 0);
}
API void sj_move_pusher(World *w, uint32 id, const float *pos, float dt)
{
    BodyInterface &b = w->system.GetBodyInterface(); BodyID body(id);
    // A teleport must not fling everything in its path.
    if ((b.GetPosition(body) - RVec3(V(pos))).LengthSq() > 4) b.SetPosition(body, RVec3(V(pos)), EActivation::Activate);
    else b.MoveKinematic(body, RVec3(V(pos)), Quat::sIdentity(), std::max(dt, 1e-4f));
}
API void sj_blast(World *w, const uint32 *ids, int count, const float *centre, float radius, float speed, float lift)
{
    BodyInterface &b = w->system.GetBodyInterface(); RVec3 c(V(centre));
    for (int i = 0; i < count; i++)
    {
        BodyID id(ids[i]); if (ids[i] == kInvalid || !b.IsAdded(id)) continue;
        Vec3 away(b.GetCenterOfMassPosition(id) - c); float d = away.Length();
        if (d > radius) continue;
        float k = 1 - d / radius;
        b.ActivateBody(id);
        b.AddLinearVelocity(id, (d > 1e-3f ? away / d : Vec3::sAxisY()) * speed * k + Vec3(0, lift * k, 0));
    }
}
API void sj_step(World *w, float dt, int steps) { w->system.Update(dt, std::max(1, steps), &w->temp, &w->jobs); }
API void sj_read(World *w, const uint32 *ids, int count, float *out)   // 7 floats each: position, rotation
{
    const BodyInterface &b = w->system.GetBodyInterface();
    for (int i = 0; i < count; i++, out += 7)
    {
        if (ids[i] == kInvalid) continue;
        RVec3 p; Quat q; b.GetPositionAndRotation(BodyID(ids[i]), p, q);
        out[0] = (float)p.GetX(); out[1] = (float)p.GetY(); out[2] = (float)p.GetZ();
        out[3] = q.GetX(); out[4] = q.GetY(); out[5] = q.GetZ(); out[6] = q.GetW();
    }
}
API int sj_take_hits(World *w, float *out, int max)   // 4 floats each: position, closing speed
{
    std::lock_guard<std::mutex> lock(w->hits.mutex);
    int n = std::min(max, w->hits.count);
    for (int i = 0; i < n; i++) { out[i * 4] = w->hits.hits[i].x; out[i * 4 + 1] = w->hits.hits[i].y; out[i * 4 + 2] = w->hits.hits[i].z; out[i * 4 + 3] = w->hits.hits[i].speed; }
    w->hits.count = 0;
    return n;
}
API void sj_remove(World *w, uint32 id)
{
    if (id == kInvalid) return;
    BodyInterface &b = w->system.GetBodyInterface(); BodyID body(id);
    if (b.IsAdded(body)) { b.RemoveBody(body); b.DestroyBody(body); }
}
API int sj_awake(World *w) { return (int)w->system.GetNumActiveBodies(EBodyType::RigidBody); }
