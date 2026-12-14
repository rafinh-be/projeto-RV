using System;
using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// One drum or cymbal. Plays a sound when Hit is called. The hi-hat also owns the pedal state
    /// and chokes its open sound when the pedal closes.
    /// </summary>
    public class DrumPad : MonoBehaviour, IGripInteractable, IHittable
    {
        private const float ChokeReach = 0.1f;

        /// <summary>Raised on every hit (strength 0..1). Used by the debug overlay.</summary>
        public static event Action<DrumPad, float> AnyHit;

        /// <summary>Raised on every hit of this pad, with the volume (0..1). The kick pedal visual listens.</summary>
        public event Action<float> Struck;

        /// <summary>Hi-hat only: raised when the pedal really changes. The argument is true when closed.</summary>
        public event Action<bool> HiHatPedalChanged;

        [SerializeField] private DrumPiece piece;
        [SerializeField] private DrumSoundBank bank;
        [SerializeField, Range(1, 8)] private int voices = 4;
        [SerializeField, Range(0f, 0.1f)] private float pitchVariation = 0.03f;
        [Tooltip("How much the drum pops in size on a full-strength hit (0.15 = 15% bigger). 0 turns it off.")]
        [SerializeField, Range(0f, 0.5f)] private float pulseAmount = 0.15f;
        [Tooltip("Cymbals (crash, ride, hi-hat) spin and wiggle when hit. The hi-hat only does it while open.")]
        [SerializeField] private bool cymbalMotion = true;

        private AudioSource[] _sources;
        private bool[] _playingOpenHat;
        private int _next;
        private HiHatState _hiHat;
        private Vector3 _baseScale = Vector3.one;
        private float _pulseStart;
        private float _pulseAmplitude;
        private bool _pulsing;
        private Quaternion _baseRotation = Quaternion.identity;
        private CymbalMotion _motion;
        private bool _motionWasActive;
        private DrumsetSettings _settings;
        private AudioSource _chickSource;
        private Collider _collider;
        [SerializeField] private Transform surface; // child holding the solid collider; kept at a constant world size
        private ChokeHold _chokeHold;

        public DrumPiece Piece => piece;

        /// <summary>Drums only sound when struck from above.</summary>
        public bool RequiresDownStrike => true;

        private int _id;

        /// <summary>Our own unique id. Unity's instance ids changed type in newer 6000.x versions.</summary>
        public int Id
        {
            get
            {
                if (_id == 0) _id = HittableIds.Next();
                return _id;
            }
        }

        /// <summary>Sets the child that holds the solid collider. Used by the editor scene builder.</summary>
        public void SetSurface(Transform newSurface)
        {
            surface = newSurface;
        }

        /// <summary>
        /// Sets the pad's scale and cancels it on the surface child, so the solid collider keeps its world
        /// size while the pad pulses (a collider that grows would push a resting stick away).
        /// </summary>
        private void SetScale(Vector3 scale)
        {
            transform.localScale = scale;
            if (surface == null) return;

            surface.localScale = new Vector3(
                scale.x != 0f ? _baseScale.x / scale.x : 1f,
                scale.y != 0f ? _baseScale.y / scale.y : 1f,
                scale.z != 0f ? _baseScale.z / scale.z : 1f);
        }

        /// <summary>Sets the piece and sound bank. Used by the editor scene builder.</summary>
        public void Configure(DrumPiece newPiece, DrumSoundBank newBank)
        {
            piece = newPiece;
            bank = newBank;
        }

        private void Awake()
        {
            _baseScale = transform.localScale;
            _baseRotation = transform.localRotation;
            if (cymbalMotion && IsCymbal(piece)) _motion = new CymbalMotion();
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

            if (piece == DrumPiece.HiHat)
            {
                _chickSource = gameObject.AddComponent<AudioSource>();
                _chickSource.playOnAwake = false;
                _chickSource.spatialBlend = 1f;
                _chickSource.minDistance = 1f;
            }

            _settings = FindFirstObjectByType<DrumsetSettings>();
            ApplyReverb();
        }

        private void OnEnable()
        {
            if (_settings != null) _settings.Changed += ApplyReverb;
            if (IsCymbal(piece)) GripInteractables.Register(this);
        }

        /// <summary>True for a cymbal that is currently sounding or could be (a closed hi-hat cannot ring).</summary>
        public bool CanChoke
        {
            get
            {
                if (!IsCymbal(piece)) return false;
                return piece != DrumPiece.HiHat || (_hiHat != null && !_hiHat.IsClosed);
            }
        }

        /// <summary>Stops the cymbal's ring, spin and wiggle at once, as if grabbed by a hand.</summary>
        public void Choke()
        {
            if (!CanChoke || _sources == null) return;

            for (int i = 0; i < _sources.Length; i++)
            {
                _sources[i].Stop();
                _playingOpenHat[i] = false;
            }
            if (_motion != null) _motion.Stop();
        }

        /// <summary>A hand within reach of a cymbal that presses grip chokes it, and keeps it choked while held.</summary>
        public bool TryBegin(HandSide hand, Vector3 handPosition, out IHandHold hold)
        {
            hold = null;
            if (!CanChoke) return false;

            if (_collider == null) _collider = surface != null ? surface.GetComponent<Collider>() : GetComponent<Collider>();
            if (_collider == null) return false;

            Vector3 closest = _collider.ClosestPoint(handPosition);
            if ((closest - handPosition).sqrMagnitude > ChokeReach * ChokeReach) return false;

            Choke();
            if (_chokeHold == null) _chokeHold = new ChokeHold(this);
            hold = _chokeHold;
            return true;
        }

        private sealed class ChokeHold : IHandHold
        {
            private readonly DrumPad _pad;

            public ChokeHold(DrumPad pad)
            {
                _pad = pad;
            }

            public void Drag(Vector3 handPosition)
            {
                _pad.Choke();
            }

            public void Release()
            {
            }
        }

        /// <summary>Sets how much of the room reverb each of this pad's sounds gets.</summary>
        private void ApplyReverb()
        {
            if (_sources == null) return;

            float mix = (_settings != null ? _settings.ReverbAmount : 0.3f) * 1.1f;
            foreach (AudioSource source in _sources)
            {
                source.reverbZoneMix = mix;
            }
            if (_chickSource != null) _chickSource.reverbZoneMix = mix;
        }

        private void PlayChick()
        {
            if (bank == null || _chickSource == null) return;

            AudioClip clip = bank.GetChick();
            if (clip == null) return;

            _chickSource.clip = clip;
            _chickSource.volume = 0.6f;
            _chickSource.pitch = 1f;
            _chickSource.Play();
        }

        /// <summary>The zone of the most recent hit (Normal before any hit).</summary>
        public HitZone LastZone { get; private set; } = HitZone.Normal;

        /// <summary>Plays the pad's sound at the given strength (clamped to 0..1), as a plain hit.</summary>
        public void Hit(float strength)
        {
            Hit(strength, HitZone.Normal);
        }

        /// <summary>A tip struck the pad at a world position: the position decides the zone.</summary>
        public void Hit(float strength, Vector3 worldPoint)
        {
            Vector3 local = transform.InverseTransformPoint(worldPoint);
            Hit(strength, HitZones.Classify(piece, HitZones.RadialFraction(local)));
        }

        /// <summary>Plays the pad's sound for a hit in the given zone.</summary>
        public void Hit(float strength, HitZone zone)
        {
            LastZone = zone;
            float volume = Mathf.Clamp01(strength);
            bool open = _hiHat != null && !_hiHat.IsClosed;

            if (bank != null)
            {
                AudioClip clip = bank.Get(piece, open, zone, volume, out bool zoneSpecific, out float gain);
                if (clip != null)
                {
                    int index = _next;
                    _next = (_next + 1) % _sources.Length;

                    // A clip made for this zone plays as it is; a stand-in clip gets a small change. The gain
                    // follows the strength for a single clip and sits inside a strength layer for a layered kit.
                    float sourceVolume = zoneSpecific ? gain : Mathf.Clamp01(gain * HitZones.VolumeScale(zone));
                    float pitchScale = zoneSpecific ? 1f : HitZones.PitchScale(zone);

                    AudioSource source = _sources[index];
                    source.clip = clip;
                    source.volume = sourceVolume;
                    source.pitch = pitchScale * (1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation));
                    source.Play();
                    _playingOpenHat[index] = open;
                }
            }

            StartPulse(volume);

            // The hi-hat only spins and wiggles while open; a closed hat is clamped shut.
            if (_motion != null && (piece != DrumPiece.HiHat || open))
            {
                _motion.Hit(
                    volume,
                    UnityEngine.Random.Range(0f, 2f * Mathf.PI),
                    UnityEngine.Random.value < 0.5f ? -1f : 1f);
            }
            Struck?.Invoke(volume);
            AnyHit?.Invoke(this, volume);
        }

        private void StartPulse(float volume)
        {
            if (pulseAmount <= 0f) return;

            // Even a soft hit pops a little; a hard hit pops the full amount.
            _pulseAmplitude = pulseAmount * (0.4f + 0.6f * volume);
            _pulseStart = Time.time;
            _pulsing = true;
        }

        private static bool IsCymbal(DrumPiece p)
        {
            return p == DrumPiece.Crash || p == DrumPiece.Ride || p == DrumPiece.HiHat;
        }

        private void Update()
        {
            UpdatePulse();
            UpdateMotion();
        }

        private void UpdateMotion()
        {
            if (_motion == null) return;

            if (_motion.IsActive)
            {
                _motion.Step(Time.deltaTime);
                ApplyMotion();
                _motionWasActive = true;
            }
            else if (_motionWasActive)
            {
                ApplyMotion(); // settle on the final resting angle
                _motionWasActive = false;
            }
        }

        private void ApplyMotion()
        {
            // Spin about the cymbal's own vertical axis first, then tilt in the parent's frame so the
            // wiggle direction does not rotate along with the spin.
            transform.localRotation = _baseRotation
                * Quaternion.Euler(_motion.TiltX, 0f, _motion.TiltZ)
                * Quaternion.Euler(0f, _motion.SpinDegrees, 0f);
        }

        private void UpdatePulse()
        {
            if (!_pulsing) return;

            float elapsed = Time.time - _pulseStart;
            if (elapsed >= HitPulse.DefaultDuration)
            {
                SetScale(_baseScale);
                _pulsing = false;
                return;
            }
            SetScale(_baseScale * HitPulse.Scale(elapsed, _pulseAmplitude));
        }

        private void OnDisable()
        {
            if (_settings != null) _settings.Changed -= ApplyReverb;
            GripInteractables.Unregister(this);
            if (_pulsing) SetScale(_baseScale);
            _pulsing = false;
            if (_motion != null)
            {
                _motion.Stop();
                transform.localRotation = _baseRotation;
                _motionWasActive = false;
            }
        }

        /// <summary>Hi-hat only: true while the pedal is held (closed). Chokes a ringing open hat on close.</summary>
        public void SetHiHatPedal(bool down)
        {
            if (_hiHat == null) return;

            if (down && _motion != null) _motion.Stop(); // closing the hat stops it spinning and wiggling

            bool wasClosed = _hiHat.IsClosed;
            bool choke = _hiHat.SetPedal(down);
            if (wasClosed != _hiHat.IsClosed) HiHatPedalChanged?.Invoke(_hiHat.IsClosed);
            if (!choke) return;

            for (int i = 0; i < _sources.Length; i++)
            {
                if (_playingOpenHat[i] && _sources[i].isPlaying)
                {
                    _sources[i].Stop();
                }
                _playingOpenHat[i] = false;
            }

            PlayChick(); // the foot closing an open hat
        }
    }
}
