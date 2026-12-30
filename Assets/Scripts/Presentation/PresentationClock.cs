using UnityEngine;
using Skybreak.Player;

namespace Skybreak.Presentation
{
    /// <summary>
    /// Time for breathing, idle sway and other harmless motion. The menu and the introduction stop world time, but the
    /// characters on screen should still look alive; a paused mission stays frozen.
    /// </summary>
    public static class PresentationClock
    {
        static int frame = -1; static float time;

        public static float Delta
        {
            get
            {
                if (Time.timeScale > 0) return Time.deltaTime;
                var mission = MissionFlowController.Instance;
                bool alive = mission != null && (mission.State == MissionState.MainMenu || mission.State == MissionState.Introduction);
                return alive ? Mathf.Min(Time.unscaledDeltaTime, .05f) : 0;
            }
        }

        public static float Now
        {
            get { if (frame != Time.frameCount) { frame = Time.frameCount; time += Delta; } return time; }
        }
    }
}
