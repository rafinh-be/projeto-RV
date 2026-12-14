using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Supplies the clip for each drum piece. Assign clips in the Inspector (or let the sample importer
    /// fill them from Assets/Drumset/Audio/Kit), or leave empty to use generated fallback sounds.
    /// </summary>
    public class DrumSoundBank : MonoBehaviour
    {
        /// <summary>The takes of one strength layer. One is picked per hit, never the same twice in a row.</summary>
        [Serializable]
        public class ClipGroup
        {
            public AudioClip[] clips;
        }

        [Serializable]
        public class Entry
        {
            public DrumPiece piece;
            [Tooltip("Clips for this piece. One is picked at random per hit. For the hi-hat these are the closed sounds.")]
            public AudioClip[] clips;
            [Tooltip("Hi-hat only: sounds used while the pedal is up (open).")]
            public AudioClip[] openClips;
            [Tooltip("Optional: sounds for a hit near the middle (the cymbal bell). Empty uses Clips with a small pitch change.")]
            public AudioClip[] centreClips;
            [Tooltip("Optional: sounds for a hit near the edge. Empty uses Clips with a small pitch and volume change.")]
            public AudioClip[] edgeClips;
            [Tooltip("Optional: sounds for a hit on the hoop (rim shot). Empty uses Clips.")]
            public AudioClip[] rimClips;

            [Header("Strength layers (softest first). A non-empty list replaces the flat clips of that kind.")]
            public ClipGroup[] layers;
            public ClipGroup[] openLayers;
            public ClipGroup[] centreLayers;
            public ClipGroup[] edgeLayers;
            public ClipGroup[] rimLayers;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();
        [Tooltip("Sounds for the hi-hat pedal closing. Leave empty to use a generated chick.")]
        [SerializeField] private AudioClip[] chickClips = Array.Empty<AudioClip>();

        private const int ChickKey = 1000;
        private const int ClickKey = 1001;
        private const int AccentClickKey = 1002;

        // Variant ids for the take memory.
        private const int VariantNormal = 0;
        private const int VariantCentre = 1;
        private const int VariantEdge = 2;
        private const int VariantRim = 3;
        private const int VariantOpen = 4;
        private const int VariantCount = 5;
        private const int MaxRememberedLayers = 8;

        private readonly Dictionary<int, AudioClip> _generated = new Dictionary<int, AudioClip>();
        private readonly Dictionary<int, int> _lastTake = new Dictionary<int, int>();

        /// <summary>Replaces the entries. Used by the editor sample importer.</summary>
        public void SetEntries(Entry[] newEntries)
        {
            entries = newEntries ?? Array.Empty<Entry>();
        }

        /// <summary>Replaces the hi-hat pedal sounds. Used by the editor sample importer.</summary>
        public void SetChickClips(AudioClip[] clips)
        {
            chickClips = clips ?? Array.Empty<AudioClip>();
        }

        private void Awake()
        {
            // Build the fallback sounds now so the first hit of each piece does not stall the frame.
            foreach (DrumPiece piece in Enum.GetValues(typeof(DrumPiece)))
            {
                foreach (HitZone zone in Enum.GetValues(typeof(HitZone)))
                {
                    if (piece == DrumPiece.Kick && zone != HitZone.Normal) continue;
                    if (zone == HitZone.Rim && HitZones.IsCymbal(piece)) continue;

                    Generated(piece, false, zone);
                    if (piece == DrumPiece.HiHat) Generated(piece, true, zone);
                }
            }
            GetChick();
            GetClick(false);
            GetClick(true);
        }

        /// <summary>The sound of the hi-hat pedal closing: an assigned clip, or a generated chick.</summary>
        public AudioClip GetChick()
        {
            AudioClip assigned = Pick(chickClips);
            if (assigned != null) return assigned;
            return Cached(ChickKey, "generated_chick", rate => ProceduralDrums.GenerateChick(rate));
        }

        /// <summary>A generated metronome click. The accent click is higher pitched.</summary>
        public AudioClip GetClick(bool accent)
        {
            return accent
                ? Cached(AccentClickKey, "generated_click_accent", rate => ProceduralDrums.GenerateClick(true, rate))
                : Cached(ClickKey, "generated_click", rate => ProceduralDrums.GenerateClick(false, rate));
        }

        private AudioClip Cached(int key, string clipName, Func<int, float[]> make)
        {
            if (_generated.TryGetValue(key, out AudioClip cached) && cached != null) return cached;

            int rate = AudioSettings.outputSampleRate;
            float[] samples = make(rate);
            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            _generated[key] = clip;
            return clip;
        }

        /// <summary>
        /// Returns a clip for the piece struck in a zone, as if hit at full strength (kept for callers that
        /// do not know the strength).
        /// </summary>
        public AudioClip Get(DrumPiece piece, bool hiHatOpen, HitZone zone, out bool zoneSpecific)
        {
            return Get(piece, hiHatOpen, zone, 1f, out zoneSpecific, out _);
        }

        /// <summary>
        /// Returns a clip for the piece struck in a zone at a strength (0..1). hiHatOpen only matters for the
        /// hi-hat. zoneSpecific is false when an assigned clip for the Normal zone stands in for another
        /// zone, so the caller can change its pitch and volume a little. gain is the volume to play the clip
        /// at: it follows the strength for single clips, and varies from 0.6 to 1.0 inside a strength layer.
        /// </summary>
        public AudioClip Get(
            DrumPiece piece, bool hiHatOpen, HitZone zone, float strength, out bool zoneSpecific, out float gain)
        {
            bool open = piece == DrumPiece.HiHat && hiHatOpen;
            if (piece == DrumPiece.Kick) zone = HitZone.Normal;
            else if (zone == HitZone.Rim && HitZones.IsCymbal(piece)) zone = HitZone.Edge;

            float flatGain = float.IsNaN(strength) ? 0f : Mathf.Clamp01(strength);

            foreach (Entry entry in entries)
            {
                if (entry == null || entry.piece != piece) continue;

                if (open)
                {
                    AudioClip openLayered = PickLayered(piece, VariantOpen, entry.openLayers, strength, out gain);
                    if (openLayered != null)
                    {
                        zoneSpecific = zone == HitZone.Normal;
                        return openLayered;
                    }

                    AudioClip openClip = Pick(entry.openClips);
                    if (openClip != null)
                    {
                        zoneSpecific = zone == HitZone.Normal;
                        gain = flatGain;
                        return openClip;
                    }
                    continue;
                }

                if (zone != HitZone.Normal)
                {
                    AudioClip zoneLayered = PickLayered(piece, VariantOf(zone), ZoneLayers(entry, zone), strength, out gain);
                    if (zoneLayered != null)
                    {
                        zoneSpecific = true;
                        return zoneLayered;
                    }

                    AudioClip zoneClip = Pick(ZoneClips(entry, zone));
                    if (zoneClip != null)
                    {
                        zoneSpecific = true;
                        gain = flatGain;
                        return zoneClip;
                    }
                }

                AudioClip layered = PickLayered(piece, VariantNormal, entry.layers, strength, out gain);
                if (layered != null)
                {
                    zoneSpecific = zone == HitZone.Normal;
                    return layered;
                }

                AudioClip assigned = Pick(entry.clips);
                if (assigned != null)
                {
                    zoneSpecific = zone == HitZone.Normal;
                    gain = flatGain;
                    return assigned;
                }
            }

            zoneSpecific = true;
            gain = flatGain;
            return Generated(piece, open, zone);
        }

        private static int VariantOf(HitZone zone)
        {
            switch (zone)
            {
                case HitZone.Centre: return VariantCentre;
                case HitZone.Edge: return VariantEdge;
                case HitZone.Rim: return VariantRim;
                default: return VariantNormal;
            }
        }

        private static AudioClip[] ZoneClips(Entry entry, HitZone zone)
        {
            switch (zone)
            {
                case HitZone.Centre: return entry.centreClips;
                case HitZone.Edge: return entry.edgeClips;
                case HitZone.Rim: return entry.rimClips;
                default: return null;
            }
        }

        private static ClipGroup[] ZoneLayers(Entry entry, HitZone zone)
        {
            switch (zone)
            {
                case HitZone.Centre: return entry.centreLayers;
                case HitZone.Edge: return entry.edgeLayers;
                case HitZone.Rim: return entry.rimLayers;
                default: return null;
            }
        }

        /// <summary>
        /// Picks a take from the strength layer for this hit. An empty layer falls back to the nearest layer
        /// that has a clip (the softer one first). Returns null when no layer has a clip.
        /// </summary>
        private AudioClip PickLayered(DrumPiece piece, int variant, ClipGroup[] groups, float strength, out float gain)
        {
            gain = 0f;
            if (groups == null || groups.Length == 0) return null;

            int layer = NearestFilledLayer(groups, SampleLayers.Layer(strength, groups.Length));
            if (layer < 0) return null;

            AudioClip[] takes = groups[layer].clips;
            int key = ((int)piece * VariantCount + variant) * MaxRememberedLayers + Mathf.Min(layer, MaxRememberedLayers - 1);
            int last = _lastTake.TryGetValue(key, out int remembered) ? remembered : -1;

            int index = SampleLayers.NextRoundRobin(takes.Length, last, UnityEngine.Random.value);
            if (takes[index] == null)
            {
                index = FirstFilledTake(takes);
            }

            _lastTake[key] = index;
            gain = SampleLayers.Gain(strength, groups.Length);
            return takes[index];
        }

        private static int NearestFilledLayer(ClipGroup[] groups, int wanted)
        {
            for (int distance = 0; distance < groups.Length; distance++)
            {
                int lower = wanted - distance;
                if (lower >= 0 && HasClip(groups[lower])) return lower;

                int upper = wanted + distance;
                if (upper < groups.Length && HasClip(groups[upper])) return upper;
            }
            return -1;
        }

        private static bool HasClip(ClipGroup group)
        {
            return group != null && FirstFilledTake(group.clips) >= 0;
        }

        private static int FirstFilledTake(AudioClip[] takes)
        {
            if (takes == null) return -1;

            for (int i = 0; i < takes.Length; i++)
            {
                if (takes[i] != null) return i;
            }
            return -1;
        }

        private AudioClip Generated(DrumPiece piece, bool open, HitZone zone)
        {
            int key = ((int)piece * 2 + (open ? 1 : 0)) * 4 + (int)zone;
            if (_generated.TryGetValue(key, out AudioClip cached) && cached != null) return cached;

            int rate = AudioSettings.outputSampleRate;
            float[] samples = ProceduralDrums.Generate(piece, open, zone, rate);
            AudioClip clip = AudioClip.Create(
                "generated_" + piece + (open ? "_open" : "") + "_" + zone, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            _generated[key] = clip;
            return clip;
        }

        private static AudioClip Pick(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return null;
            AudioClip chosen = clips[UnityEngine.Random.Range(0, clips.Length)];
            if (chosen != null) return chosen;
            foreach (AudioClip clip in clips)
            {
                if (clip != null) return clip;
            }
            return null;
        }
    }
}
