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
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        private readonly Dictionary<int, AudioClip> _generated = new Dictionary<int, AudioClip>();

        private void Awake()
        {
            // Build the fallback sounds now so the first hit of each piece does not stall the frame.
            foreach (DrumPiece piece in Enum.GetValues(typeof(DrumPiece)))
            {
                Generated(piece, false);
                if (piece == DrumPiece.HiHat) Generated(piece, true);
            }
        }

        /// <summary>Returns a clip for the piece. hiHatOpen only matters for the hi-hat.</summary>
        public AudioClip Get(DrumPiece piece, bool hiHatOpen)
        {
            bool open = piece == DrumPiece.HiHat && hiHatOpen;

            foreach (Entry entry in entries)
            {
                if (entry == null || entry.piece != piece) continue;
                AudioClip assigned = Pick(open ? entry.openClips : entry.clips);
                if (assigned != null) return assigned;
            }
            return Generated(piece, open);
        }

        private AudioClip Generated(DrumPiece piece, bool open)
        {
            int key = (int)piece * 2 + (open ? 1 : 0);
            if (_generated.TryGetValue(key, out AudioClip cached) && cached != null) return cached;

            int rate = AudioSettings.outputSampleRate;
            float[] samples = ProceduralDrums.Generate(piece, open, rate);
            AudioClip clip = AudioClip.Create("generated_" + piece + (open ? "_open" : ""), samples.Length, 1, rate, false);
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
