using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Drumset.EditorTools
{
    /// <summary>
    /// Fills a DrumSoundBank from the recorded samples under Assets/Drumset/Audio/Kit. Each drum has a folder
    /// named after its DrumPiece (Snare, HiHat, Tom1...) holding files named variant_layer_take (see
    /// SampleFileName). A drum with no folder keeps its generated sound.
    /// </summary>
    public static class DrumSampleImporter
    {
        public const string KitFolder = "Assets/Drumset/Audio/Kit";

        [MenuItem("Tools/Drumset/Fill Sound Bank From Samples")]
        private static void FillSceneBank()
        {
            var bank = UnityEngine.Object.FindFirstObjectByType<DrumSoundBank>();
            if (bank == null)
            {
                EditorUtility.DisplayDialog("Drumset", "No DrumSoundBank in the scene. Build the scene first.", "OK");
                return;
            }

            Undo.RecordObject(bank, "Fill Sound Bank");
            Fill(bank);
            EditorSceneManager.MarkSceneDirty(bank.gameObject.scene);
        }

        /// <summary>Reads the sample folders and sets the bank's entries. Does nothing if there are no samples.</summary>
        public static void Fill(DrumSoundBank bank)
        {
            if (bank == null || !AssetDatabase.IsValidFolder(KitFolder)) return;

            var entries = new List<DrumSoundBank.Entry>();
            var chicks = new List<AudioClip>();

            foreach (DrumPiece piece in Enum.GetValues(typeof(DrumPiece)))
            {
                string folder = KitFolder + "/" + piece;
                if (!AssetDatabase.IsValidFolder(folder)) continue;

                // variant -> layer -> take -> clip, all sorted so the order is the numbers in the file names.
                var found = new Dictionary<SampleVariant, SortedDictionary<int, SortedDictionary<int, AudioClip>>>();
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!SampleFileName.TryParse(Path.GetFileName(path), out SampleVariant variant, out int layer, out int take))
                    {
                        Debug.LogWarning("Drumset: skipped '" + path + "' (expected variant_layer_take, for example normal_1_1.ogg).");
                        continue;
                    }

                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip == null) continue;

                    if (variant == SampleVariant.Chick && piece != DrumPiece.HiHat)
                    {
                        Debug.LogWarning("Drumset: skipped '" + path + "' (chick sounds belong in the HiHat folder).");
                        continue;
                    }

                    if (!found.TryGetValue(variant, out var layers))
                    {
                        layers = new SortedDictionary<int, SortedDictionary<int, AudioClip>>();
                        found[variant] = layers;
                    }
                    if (!layers.TryGetValue(layer, out var takes))
                    {
                        takes = new SortedDictionary<int, AudioClip>();
                        layers[layer] = takes;
                    }
                    if (takes.ContainsKey(take))
                    {
                        Debug.LogWarning("Drumset: two files for " + piece + " " + variant + " layer " + layer + " take " + take + "; using '" + path + "'.");
                    }
                    takes[take] = clip;
                }

                if (found.Count == 0) continue;

                var entry = new DrumSoundBank.Entry { piece = piece };
                entry.layers = Groups(found, SampleVariant.Normal);
                entry.centreLayers = Groups(found, SampleVariant.Centre);
                entry.edgeLayers = Groups(found, SampleVariant.Edge);
                entry.rimLayers = Groups(found, SampleVariant.Rim);
                entry.openLayers = Groups(found, SampleVariant.Open);
                entries.Add(entry);

                DrumSoundBank.ClipGroup[] chickGroups = Groups(found, SampleVariant.Chick);
                if (chickGroups != null)
                {
                    foreach (DrumSoundBank.ClipGroup group in chickGroups) chicks.AddRange(group.clips);
                }
            }

            if (entries.Count == 0 && chicks.Count == 0) return;

            bank.SetEntries(entries.ToArray());
            if (chicks.Count > 0) bank.SetChickClips(chicks.ToArray());
            EditorUtility.SetDirty(bank);
            Debug.Log("Drumset: sound bank filled from samples for " + entries.Count + " drums.");
        }

        private static DrumSoundBank.ClipGroup[] Groups(
            Dictionary<SampleVariant, SortedDictionary<int, SortedDictionary<int, AudioClip>>> found, SampleVariant variant)
        {
            if (!found.TryGetValue(variant, out var layers) || layers.Count == 0) return null;

            var groups = new List<DrumSoundBank.ClipGroup>();
            foreach (SortedDictionary<int, AudioClip> takes in layers.Values)
            {
                var clips = new List<AudioClip>(takes.Values);
                groups.Add(new DrumSoundBank.ClipGroup { clips = clips.ToArray() });
            }
            return groups.ToArray();
        }
    }

    /// <summary>Import settings for the drum samples: small, mono, and ready to play without a delay.</summary>
    public class DrumSamplePostprocessor : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(DrumSampleImporter.KitFolder + "/", StringComparison.Ordinal)) return;

            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = true;
            importer.loadInBackground = false;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.5f;
            settings.preloadAudioData = true; // per-platform setting; AudioImporter.preloadAudioData is obsolete
            importer.defaultSampleSettings = settings;
        }

        // Raise this number to make Unity re-import the kit with new settings (the FLAC files were imported
        // before this postprocessor existed).
        public override uint GetVersion()
        {
            return 1;
        }
    }
}
