using UnityEngine;

namespace Skybreak.World
{
    /// <summary>
    /// A wall or floor piece copied after the lightmaps were baked borrows the baked light of the piece it was copied from.
    /// Does nothing once the scene has been baked again and the piece has light of its own.
    /// </summary>
    [ExecuteAlways]
    public sealed class LightmapTwin : MonoBehaviour
    {
        public Renderer source;
        void OnEnable() { Borrow(); }
        void Start() { Borrow(); }
        void Borrow()
        {
            var own = GetComponent<Renderer>(); if (own == null || source == null || source.lightmapIndex < 0 || source.lightmapIndex >= 0xFFFE) return;
            if (own.lightmapIndex >= 0 && own.lightmapIndex < 0xFFFE) return;
            own.lightmapIndex = source.lightmapIndex; own.lightmapScaleOffset = source.lightmapScaleOffset;
        }
    }
}
