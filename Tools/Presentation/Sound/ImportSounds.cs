using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Import settings for Assets/Resources/Sound. Run after rendering new sounds.</summary>
public static class ImportSounds
{
    public static string Main()
    {
        AssetDatabase.Refresh(); int changed = 0, total = 0;
        foreach (var path in Directory.GetFiles("Assets/Resources/Sound", "*.wav"))
        {
            var importer = AssetImporter.GetAtPath(path.Replace('\\', '/')) as AudioImporter; if (importer == null) continue; total++;
            bool music = Path.GetFileName(path).StartsWith("music_") || path.Contains("cave_wind"); var s = importer.defaultSampleSettings;
            var load = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; var format = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            if (s.loadType == load && s.compressionFormat == format && s.preloadAudioData && importer.loadInBackground == music) continue;
            s.loadType = load; s.compressionFormat = format; s.quality = .75f; s.preloadAudioData = true; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings = s; importer.forceToMono = false; importer.loadInBackground = music; importer.SaveAndReimport(); changed++;
        }
        return "sounds " + total + " changed " + changed;
    }
}
