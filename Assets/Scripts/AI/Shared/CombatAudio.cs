using UnityEngine;

namespace Skybreak.AI
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class CombatAudio : MonoBehaviour
    {
        public CombatSoundBank bank;
        public bool playerForeground;
        public float volume = .55f;
        AudioSource source;
        /// <summary>The mission's sound layer answers cues here; without it, or when it returns false, the bank below plays.</summary>
        public static System.Func<CombatAudio, CombatSound, float, bool> Route;
        public int Played { get; private set; }
        public CombatSound LastSound { get; private set; }
        public AudioSource Source => source;
        void Awake()
        {
            source = GetComponent<AudioSource>(); source.playOnAwake = false; source.loop = false;
            source.spatialBlend = playerForeground ? 0 : 1; source.minDistance = 3; source.maxDistance = 32;
            source.rolloffMode = AudioRolloffMode.Linear; source.dopplerLevel = 0; source.priority = playerForeground ? 80 : 110;
        }
        public void Play(CombatSound sound, float gain = 1)
        {
            if (Route != null && Route(this, sound, gain)) { LastSound = sound; Played++; return; }
            var clip = bank != null ? bank.Get(sound) : null; if (clip == null || source == null) return;
            source.PlayOneShot(clip, Mathf.Clamp01(volume * gain)); LastSound = sound; Played++;
        }
    }
}
