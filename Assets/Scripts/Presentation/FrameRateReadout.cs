using UnityEngine;
using UnityEngine.InputSystem;

namespace Skybreak.Presentation
{
    /// <summary>F6 shows how fast the game is running: frames per second, and the slowest frame of the last few seconds. Off at start.</summary>
    public sealed class FrameRateReadout : MonoBehaviour
    {
        const float Refresh = .5f; const int Remembered = 8;    // half-second steps
        readonly float[] slowest = new float[Remembered]; int step, frames; float since; Label label;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install() { if (FindAnyObjectByType<FrameRateReadout>() != null) return; var go = new GameObject("Frame rate readout"); DontDestroyOnLoad(go); go.AddComponent<FrameRateReadout>(); }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys != null && keys.f6Key.wasPressedThisFrame)
            {
                if (label == null) label = gameObject.AddComponent<Label>(); else label.enabled = !label.enabled;
                System.Array.Clear(slowest, 0, Remembered); frames = 0; since = 0; label.text = "measuring"; return;
            }
            if (label == null || !label.enabled) return;
            float dt = Time.unscaledDeltaTime; frames++; since += dt; slowest[step] = Mathf.Max(slowest[step], dt); if (since < Refresh) return;
            float worst = 0; foreach (float s in slowest) worst = Mathf.Max(worst, s);
            label.text = Mathf.RoundToInt(frames / since) + " FPS    slowest frame " + (worst * 1000).ToString("0") + " ms"; frames = 0; since = 0; step = (step + 1) % Remembered; slowest[step] = 0;
        }

        // Its own component, so nothing is drawn or called while the readout is off.
        sealed class Label : MonoBehaviour
        {
            public string text = ""; GUIStyle style;
            void OnGUI()
            {
                if (Event.current.type != EventType.Repaint) return; style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold };
                style.fontSize = Mathf.Max(12, Screen.height / 54); var area = new Rect(0, Screen.height * .012f, Screen.width - Screen.height * .016f, Screen.height * .05f);
                style.normal.textColor = new Color(0, 0, 0, .8f); GUI.Label(new Rect(area.x + 1.5f, area.y + 1.5f, area.width, area.height), text, style); style.normal.textColor = new Color(.75f, 1, .8f); GUI.Label(area, text, style);
            }
        }
    }
}
