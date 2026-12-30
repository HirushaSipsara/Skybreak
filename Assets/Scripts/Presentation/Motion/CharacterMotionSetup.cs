using UnityEngine;
using Skybreak.AI.Disruptor;
using Skybreak.AI.Relay;
using Skybreak.AI.RiftWarden;
using Skybreak.AI.SawanIS.VaultHound;
using Skybreak.Warden;

namespace Skybreak.Presentation
{
    /// <summary>
    /// Adds the presentation layers when the main map loads. Nothing is stored in the scene or in the agents' prefabs, so every
    /// member's agent stays as its author made it; set <see cref="Enabled"/> to false to play without them.
    /// </summary>
    public static class CharacterMotionSetup
    {
        public static bool Enabled = true;

        /// <summary>Called by MainCombatBootstrap once the main map is ready. Safe to call twice.</summary>
        public static void Install()
        {
            if (!Enabled) return;
            foreach (var brain in Object.FindObjectsByType<DisruptorBrain>(FindObjectsInactive.Include)) Add<AgentMotion>(brain);
            foreach (var brain in Object.FindObjectsByType<VaultHoundBrain>(FindObjectsInactive.Include)) Add<AgentMotion>(brain);
            foreach (var brain in Object.FindObjectsByType<RiftWardenBrain>(FindObjectsInactive.Include)) Add<AgentMotion>(brain);
            foreach (var brain in Object.FindObjectsByType<RelayBrain>(FindObjectsInactive.Include))
                if (brain.visual != null && brain.visual.childCount > 0) Add<HoverMotion>(brain)?.Build(brain.visual.GetChild(0), brain.visual, 26, .055f, 1.1f);
            foreach (var brain in Object.FindObjectsByType<WardenBrain>(FindObjectsInactive.Include))
            {
                var look = brain.GetComponent<WardenPresentation>();
                if (look != null && look.visual != null) Add<HoverMotion>(brain)?.Build(look.visual, brain.transform, 20, .08f, .75f);
            }
        }

        static T Add<T>(Component host) where T : Component => host.GetComponent<T>() != null ? null : host.gameObject.AddComponent<T>();
    }
}
