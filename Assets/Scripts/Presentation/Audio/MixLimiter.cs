using UnityEngine;

namespace Skybreak.Presentation
{
    /// <summary>Sits on the listener and keeps the finished mix below full scale, so a slam, a shot and a pulse together never crackle.</summary>
    public sealed class MixLimiter : MonoBehaviour
    {
        const float Ceiling = .89f;
        float gain = 1;
        void OnAudioFilterRead(float[] data, int channels)
        {
            float recover = 1 - Mathf.Exp(-1f / (48000 * .18f));
            for (int i = 0; i < data.Length; i += channels)
            {
                float peak = 0; for (int c = 0; c < channels; c++) { float a = data[i + c] < 0 ? -data[i + c] : data[i + c]; if (a > peak) peak = a; }
                float wanted = peak * gain > Ceiling ? Ceiling / peak : 1;
                gain = wanted < gain ? wanted : gain + (1 - gain) * recover;
                for (int c = 0; c < channels; c++) data[i + c] = Mathf.Clamp(data[i + c] * gain, -Ceiling, Ceiling);
            }
        }
    }
}
