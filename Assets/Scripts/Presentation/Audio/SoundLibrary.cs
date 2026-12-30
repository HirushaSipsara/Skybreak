using System.Collections.Generic;
using UnityEngine;

namespace Skybreak.Presentation
{
    /// <summary>
    /// Every sound in Assets/Resources/Sound by family name. Files named "arc_run_1 … arc_run_6" are one family, and a family
    /// never plays the same recording twice in a row.
    /// </summary>
    public static class SoundLibrary
    {
        sealed class Family { public readonly List<AudioClip> clips = new List<AudioClip>(); public int last = -1; }
        static Dictionary<string, Family> families;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => families = null;

        static Dictionary<string, Family> Families
        {
            get
            {
                if (families != null) return families;
                families = new Dictionary<string, Family>();
                foreach (var clip in Resources.LoadAll<AudioClip>("Sound"))
                {
                    string name = clip.name; int cut = name.LastIndexOf('_');
                    Put(name, clip);
                    if (cut > 0 && int.TryParse(name.Substring(cut + 1), out _)) Put(name.Substring(0, cut), clip);
                }
                return families;
            }
        }
        static void Put(string name, AudioClip clip)
        {
            if (!families.TryGetValue(name, out var family)) families[name] = family = new Family();
            family.clips.Add(clip);
        }

        public static bool Has(string name) => Families.ContainsKey(name);
        public static AudioClip[] All(string name) => Families.TryGetValue(name, out var family) ? family.clips.ToArray() : new AudioClip[0];
        public static AudioClip Get(string name)
        {
            if (!Families.TryGetValue(name, out var family) || family.clips.Count == 0) return null;
            int next = Random.Range(0, family.clips.Count);
            if (next == family.last) next = (next + 1) % family.clips.Count;
            family.last = next; return family.clips[next];
        }
    }
}
