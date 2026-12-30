using System;
using UnityEngine;
using Skybreak.LocalCombatLab;

namespace Skybreak.Player
{
    /// <summary>
    /// Visual only. LocalPlayerFeedback assembles the first-person rifle from simple blocks at run time; this swaps
    /// the detailed meshes onto those same objects, so aiming, recoil, reload motion and visibility are unchanged.
    /// MainCombatBootstrap adds the combat driver during play, so this waits for the rifle, swaps once and switches itself off.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class ArcRifleDetail : MonoBehaviour
    {
        [Serializable] public struct Part { public string objectName; public Mesh mesh; [Tooltip("Slots after the part's own material")] public Material[] extraMaterials; }
        public Part[] parts = Array.Empty<Part>();
        [Serializable] public struct Maps { public Texture2D colour, normal, mask; }
        [Tooltip("Surface texture for the rifle's own painted parts; the colour still comes from LocalPlayerFeedback. Empty = plain.")]
        public Maps bodyPaint;

        void LateUpdate()
        {
            var feedback = GetComponent<LocalPlayerFeedback>();
            if (feedback == null || feedback.Weapon == null) return;
            enabled = false;
            foreach (var filter in feedback.Weapon.GetComponentsInChildren<MeshFilter>(true))
                foreach (var part in parts)
                {
                    if (part.mesh == null || part.objectName != filter.name) continue;
                    var body = filter.GetComponent<MeshRenderer>(); var materials = new Material[1 + part.extraMaterials.Length];
                    materials[0] = body.sharedMaterial; part.extraMaterials.CopyTo(materials, 1);
                    filter.sharedMesh = part.mesh; body.sharedMaterials = materials; Texture(materials[0]);
                    break;
                }
        }

        // These materials are created at run time for this rifle only, so changing them affects nothing else.
        void Texture(Material m)
        {
            if (bodyPaint.colour == null || m == null || !m.HasProperty("_BumpMap") || m.GetTexture("_BaseMap") == bodyPaint.colour) return;
            m.SetTexture("_BaseMap", bodyPaint.colour); m.SetTextureScale("_BaseMap", Vector2.one * 4.5f); m.SetTexture("_BumpMap", bodyPaint.normal); m.SetTexture("_MetallicGlossMap", bodyPaint.mask); m.SetTexture("_OcclusionMap", bodyPaint.mask);
            m.SetFloat("_Smoothness", 1); m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP");
        }
    }
}
