using System.Collections.Generic;
using UnityEngine;

namespace Skybreak.Presentation
{
    /// <summary>
    /// Lets a script add motion on top of an animated skeleton without the offsets piling up.
    /// An Animator normally rewrites every bone each frame, but not while it is culled or paused.
    /// If a bone still holds exactly what we wrote last frame, its clean pose is put back first.
    /// </summary>
    public sealed class PoseLayer
    {
        sealed class Bone { public Transform t; public Vector3 cleanPos, wrotePos; public Quaternion cleanRot, wroteRot; public bool wrote; }
        readonly List<Bone> bones = new List<Bone>();

        public void Track(Transform t)
        {
            if (t == null) return;
            foreach (var b in bones) if (b.t == t) return;
            bones.Add(new Bone { t = t });
        }

        public void Begin()
        {
            foreach (var b in bones)
            {
                if (b.t == null) continue;
                if (b.wrote && Same(b.t.localRotation, b.wroteRot)) b.t.localRotation = b.cleanRot;
                if (b.wrote && b.t.localPosition == b.wrotePos) b.t.localPosition = b.cleanPos;
                b.cleanPos = b.t.localPosition; b.cleanRot = b.t.localRotation;
            }
        }

        public void End()
        {
            foreach (var b in bones)
            {
                if (b.t == null) continue;
                b.wrotePos = b.t.localPosition; b.wroteRot = b.t.localRotation; b.wrote = true;
            }
        }

        /// <summary>Puts the clean pose back, for when the layer is switched off.</summary>
        public void Restore() { Begin(); foreach (var b in bones) b.wrote = false; }

        static bool Same(Quaternion a, Quaternion b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;
    }
}
