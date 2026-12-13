using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Supplies the clip for each drum piece. Assign clips in the Inspector, or leave empty
    /// to use generated fallback sounds.
    /// </summary>
    public class DrumSoundBank : MonoBehaviour
    {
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
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();
        [Tooltip("Sounds for the hi-hat pedal closing. Leave empty to use a generated chick.")]
        [SerializeField] private AudioClip[] chickClips = Array.Empty<AudioClip>();

        private const int ChickKey = 1000;
        private const int ClickKey = 1001;
        private const int AccentClickKey = 1002;

        private readonly Dictionary<int, AudioClip> _generated = new Dictionary<int, AudioClip>();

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
        /// Returns a clip for the piece struck in a zone. hiHatOpen only matters for the hi-hat.
        /// zoneSpecific is false when an assigned clip for the Normal zone stands in for another zone,
        /// so the caller can change its pitch and volume a little.
        /// </summary>
        public AudioClip Get(DrumPiece piece, bool hiHatOpen, HitZone zone, out bool zoneSpecific)
        {
            bool open = piece == DrumPiece.HiHat && hiHatOpen;
            if (piece == DrumPiece.Kick) zone = HitZone.Normal;
            else if (zone == HitZone.Rim && HitZones.IsCymbal(piece)) zone = HitZone.Edge;

            foreach (Entry entry in entries)
            {
                if (entry == null || entry.piece != piece) continue;

                if (open)
                {
                    AudioClip openClip = Pick(entry.openClips);
                    if (openClip != null)
                    {
                        zoneSpecific = zone == HitZone.Normal;
                        return openClip;
                    }
                    continue;
                }

                AudioClip zoneClip = Pick(ZoneClips(entry, zone));
                if (zoneClip != null)
                {
                    zoneSpecific = true;
                    return zoneClip;
                }

                AudioClip assigned = Pick(entry.clips);
                if (assigned != null)
                {
                    zoneSpecific = zone == HitZone.Normal;
                    return assigned;
                }
            }

            zoneSpecific = true;
            return Generated(piece, open, zone);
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
