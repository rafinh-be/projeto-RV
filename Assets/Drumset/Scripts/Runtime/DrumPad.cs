using System;
using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// One drum or cymbal. Plays a sound when Hit is called. The hi-hat also owns the pedal state
    /// and chokes its open sound when the pedal closes.
    /// </summary>
    public class DrumPad : MonoBehaviour
    {
        /// <summary>Raised on every hit (strength 0..1). Used by the debug overlay.</summary>
        public static event Action<DrumPad, float> AnyHit;

        [SerializeField] private DrumPiece piece;
        [SerializeField] private DrumSoundBank bank;
        [SerializeField, Range(1, 8)] private int voices = 4;
        [SerializeField, Range(0f, 0.1f)] private float pitchVariation = 0.03f;

        private AudioSource[] _sources;
        private bool[] _playingOpenHat;
        private int _next;
        private HiHatState _hiHat;

        public DrumPiece Piece => piece;
        private static int s_nextId;
        private int _id;

        public int Id {
            get {
                if (_id == 0) _id = ++s_nextId;
                return _id;
            }
        }

        /// <summary>Sets the piece and sound bank. Used by the editor scene builder.</summary>
        public void Configure(DrumPiece newPiece, DrumSoundBank newBank)
        {
            piece = newPiece;
            bank = newBank;
        }

        private void Awake()
        {
            if (bank == null) bank = FindFirstObjectByType<DrumSoundBank>();
            if (piece == DrumPiece.HiHat) _hiHat = new HiHatState();

            _sources = new AudioSource[voices];
            _playingOpenHat = new bool[voices];
            for (int i = 0; i < voices; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.minDistance = 1f;
                _sources[i] = source;
            }
        }

        /// <summary>Plays the pad's sound at the given strength (clamped to 0..1).</summary>
        public void Hit(float strength)
        {
            float volume = Mathf.Clamp01(strength);
            bool open = _hiHat != null && !_hiHat.IsClosed;

            if (bank != null)
            {
                AudioClip clip = bank.Get(piece, open);
                if (clip != null)
                {
                    int index = _next;
                    _next = (_next + 1) % _sources.Length;

                    AudioSource source = _sources[index];
                    source.clip = clip;
                    source.volume = volume;
                    source.pitch = 1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation);
                    source.Play();
                    _playingOpenHat[index] = open;
                }
            }

            AnyHit?.Invoke(this, volume);
        }

        /// <summary>Hi-hat only: true while the pedal is held (closed). Chokes a ringing open hat on close.</summary>
        public void SetHiHatPedal(bool down)
        {
            if (_hiHat == null) return;

            bool choke = _hiHat.SetPedal(down);
            if (!choke) return;

            for (int i = 0; i < _sources.Length; i++)
            {
                if (_playingOpenHat[i] && _sources[i].isPlaying)
                {
                    _sources[i].Stop();
                }
                _playingOpenHat[i] = false;
            }
        }
    }
}
