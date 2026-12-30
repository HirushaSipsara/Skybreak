using UnityEngine;

namespace Skybreak.Presentation
{
    /// <summary>Player settings that outlive a mission.</summary>
    public static class GameSettings
    {
        const string Key = "skybreak.volume";
        public static float Volume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(Key, 1));
            set { PlayerPrefs.SetFloat(Key, Mathf.Clamp01(value)); AudioListener.volume = Mathf.Clamp01(value); }
        }
        /// <summary>100, 80, 60, 40, 20, off, and round again.</summary>
        public static void StepVolume() { float next = Volume - .2f; Volume = next < -.01f ? 1 : Mathf.Round(next * 5) / 5; }
        public static string VolumeLabel => Volume <= .01f ? "SOUND   OFF" : "SOUND   " + Mathf.RoundToInt(Volume * 100) + "%";
    }
}
