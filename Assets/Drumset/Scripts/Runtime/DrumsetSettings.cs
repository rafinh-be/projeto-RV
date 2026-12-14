using System;
using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// The shared, adjustable settings of the kit. Other components read these values and listen to
    /// Changed. Values are clamped; NaN is ignored. Changed is raised only when a value really changes.
    /// </summary>
    public class DrumsetSettings : MonoBehaviour
    {
        public event Action Changed;

        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float reverbAmount = 0.3f;
        [SerializeField, Range(0f, 1f)] private float metronomeVolume = 0.6f;
        [SerializeField, Range(0.5f, 2f)] private float hitSensitivity = 1f;
        [SerializeField, Range(BpmMath.MinBpm, BpmMath.MaxBpm)] private float metronomeBpm = BpmMath.DefaultBpm;
        [SerializeField] private bool trailsEnabled = true;
        [SerializeField] private bool metronomeRunning;
        [SerializeField] private bool demoPlaying;
        [SerializeField] private bool playAlongRunning;
        [SerializeField, Min(0)] private int demoSong;

        public float MasterVolume
        {
            get => masterVolume;
            set { if (SetFloat(ref masterVolume, value, 0f, 1f)) { ApplyMasterVolume(); Changed?.Invoke(); } }
        }

        public float ReverbAmount
        {
            get => reverbAmount;
            set { if (SetFloat(ref reverbAmount, value, 0f, 1f)) Changed?.Invoke(); }
        }

        public float MetronomeVolume
        {
            get => metronomeVolume;
            set { if (SetFloat(ref metronomeVolume, value, 0f, 1f)) Changed?.Invoke(); }
        }

        public float HitSensitivity
        {
            get => hitSensitivity;
            set { if (SetFloat(ref hitSensitivity, value, 0.5f, 2f)) Changed?.Invoke(); }
        }

        public float MetronomeBpm
        {
            get => metronomeBpm;
            set { if (SetFloat(ref metronomeBpm, value, BpmMath.MinBpm, BpmMath.MaxBpm)) Changed?.Invoke(); }
        }

        public bool TrailsEnabled
        {
            get => trailsEnabled;
            set { if (SetBool(ref trailsEnabled, value)) Changed?.Invoke(); }
        }

        public bool MetronomeRunning
        {
            get => metronomeRunning;
            set { if (SetBool(ref metronomeRunning, value)) Changed?.Invoke(); }
        }

        public bool DemoPlaying
        {
            get => demoPlaying;
            set
            {
                if (!SetBool(ref demoPlaying, value)) return;
                if (value) playAlongRunning = false; // the demo and a play-along session exclude each other
                Changed?.Invoke();
            }
        }

        /// <summary>True while a play-along session runs. Starting one stops the demo, and vice versa.</summary>
        public bool PlayAlongRunning
        {
            get => playAlongRunning;
            set
            {
                if (!SetBool(ref playAlongRunning, value)) return;
                if (value) demoPlaying = false;
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// The selected demo song, clamped to the list. Choosing a different song also sets the metronome
        /// tempo to that song's default; the player can change the tempo afterwards.
        /// </summary>
        public int DemoSong
        {
            get => DemoPatterns.ClampSongIndex(demoSong, DemoPatterns.Songs.Length);
            set
            {
                int clamped = DemoPatterns.ClampSongIndex(value, DemoPatterns.Songs.Length);
                if (clamped == DemoSong) return;

                demoSong = clamped;
                MetronomeBpm = DemoPatterns.Songs[clamped].DefaultBpm;
                Changed?.Invoke();
            }
        }

        private void Awake()
        {
            ApplyMasterVolume();
        }

        private void OnValidate()
        {
            demoSong = DemoPatterns.ClampSongIndex(demoSong, DemoPatterns.Songs.Length);

            // Inspector edits during Play mode should behave like a setter call.
            if (!Application.isPlaying) return;
            ApplyMasterVolume();
            Changed?.Invoke();
        }

        private void ApplyMasterVolume()
        {
            AudioListener.volume = masterVolume;
        }

        private static bool SetFloat(ref float field, float value, float min, float max)
        {
            if (float.IsNaN(value)) return false;
            value = Mathf.Clamp(value, min, max);
            if (Mathf.Approximately(field, value)) return false;
            field = value;
            return true;
        }

        private static bool SetBool(ref bool field, bool value)
        {
            if (field == value) return false;
            field = value;
            return true;
        }
    }
}
