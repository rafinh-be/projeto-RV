using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// The auto-play demo. A pair of translucent "ghost" sticks swing between the drums in time with the
    /// metronome while the drums play a built-in rock beat. The demo follows the metronome's beat
    /// position, so the two never drift apart, and it stops when the metronome is turned off. The demo
    /// fires the hits itself, so the ghost sticks need no hit sensor. It follows DrumsetSettings.DemoPlaying.
    /// </summary>
    public class DemoPlayer : MonoBehaviour
    {
        private const float SurfaceOffset = 0.01f;
        private const float HiHatClosedDrop = 0.025f; // matches HiHatPedalVisual's default drop

        [SerializeField] private DrumPad[] pads = new DrumPad[0]; // indexed by DrumPiece
        [SerializeField] private Transform leftStick;
        [SerializeField] private Transform rightStick;
        [SerializeField] private Transform leftShoulder;
        [SerializeField] private Transform rightShoulder;
        [SerializeField] private float tipDistance = 0.2f; // from a stick's centre to its tip, along +Z
        [SerializeField] private float gripOffset = 0.1f;  // from a stick's centre back to where the hand holds it
        [SerializeField] private float handLift = 0.03f;   // how far the hand rises while the wrist cocks
        [SerializeField] private Metronome metronome;
        [SerializeField] private DrumsetSettings settings;

        private DemoSong _song;
        private int _songIndex = -1;
        private DemoEvent[] _events;
        private DemoEvent[] _leftEvents;
        private DemoEvent[] _rightEvents;
        private readonly int[] _due = new int[32];
        private Vector3[] _strikePoints;
        private bool _playing;
        private bool _metronomeWasRunning;
        private bool _stoppedByMetronome;
        private double _previousBeat;

        /// <summary>Sets the parts. Used by the editor scene builder.</summary>
        public void Configure(
            DrumPad[] newPads, Transform newLeftStick, Transform newRightStick,
            Transform newLeftShoulder, Transform newRightShoulder,
            Metronome newMetronome, DrumsetSettings newSettings)
        {
            pads = newPads;
            leftStick = newLeftStick;
            rightStick = newRightStick;
            leftShoulder = newLeftShoulder;
            rightShoulder = newRightShoulder;
            metronome = newMetronome;
            settings = newSettings;
        }

        private void Awake()
        {
            if (settings == null) settings = FindFirstObjectByType<DrumsetSettings>();

            LoadSong(settings != null ? settings.DemoSong : 0);

            // Where each drum is struck, taken once while the drums are at rest. The live bounds would
            // move with the hit pulse and the cymbal tilt and make the ghost sticks strike in the air.
            _strikePoints = new Vector3[pads.Length];
            for (int i = 0; i < pads.Length; i++)
            {
                if (pads[i] == null) continue;

                // The collider's bounds: cymbal renderers may be hidden in favour of a detailed mesh.
                Bounds bounds;
                var collider = pads[i].GetComponentInChildren<Collider>(); // the Surface child, or none for the kick
                if (collider != null)
                {
                    bounds = collider.bounds;
                }
                else
                {
                    var renderer = pads[i].GetComponent<Renderer>();
                    if (renderer == null) continue;
                    bounds = renderer.bounds;
                }
                float top = bounds.max.y + SurfaceOffset;

                // Cymbals are struck on the bow, between the bell and the edge, on the player's side.
                float bowOffset = HitZones.IsCymbal((DrumPiece)i) ? bounds.extents.z * 0.6f : 0f;
                if (i == (int)DrumPiece.HiHat) top -= HiHatClosedDrop; // the demo plays a closed hat
                _strikePoints[i] = new Vector3(bounds.center.x, top, bounds.center.z - bowOffset);
            }

            SetGhostsVisible(false);
        }

        private void OnDisable()
        {
            if (_playing) StopDemo();
        }

        private void Update()
        {
            if (settings == null) return;

            if (settings.DemoPlaying && !_playing) StartDemo();
            else if (!settings.DemoPlaying && _playing) StopDemo();
            if (!_playing) return;

            // The demo needs the metronome's beat. If the metronome was turned off, the demo ends too.
            if (metronome == null || !metronome.Running)
            {
                _stoppedByMetronome = true;
                settings.DemoPlaying = false;
                return;
            }

            // Choosing another song while playing starts it from bar one.
            if (settings.DemoSong != _songIndex)
            {
                LoadSong(settings.DemoSong);
                metronome.Restart();
                _previousBeat = metronome.BeatPhase;
            }

            double beat = metronome.BeatPhase;
            if (beat < _previousBeat) _previousBeat = beat; // the metronome was restarted

            int count = PatternScheduler.Due(_events, _song.LengthBeats, _previousBeat, beat, _due);
            for (int i = 0; i < count; i++)
            {
                DemoEvent e = _events[_due[i]];
                DrumPad pad = PadFor(e.Piece);
                if (pad == null) continue;

                // Each hi-hat strike sets the pedal first: an open one rings, the next closed one chokes it.
                if (e.Piece == DrumPiece.HiHat) pad.SetHiHatPedal(!e.HiHatOpen);
                pad.Hit(e.Strength, e.Zone);
            }
            _previousBeat = beat;

            double secondsPerBeat = 60.0 / BpmMath.Clamp(settings.MetronomeBpm);
            MoveStick(leftStick, leftShoulder, _leftEvents, HandSide.Left, beat, secondsPerBeat);
            MoveStick(rightStick, rightShoulder, _rightEvents, HandSide.Right, beat, secondsPerBeat);
        }

        private void LoadSong(int index)
        {
            _songIndex = DemoPatterns.ClampSongIndex(index, DemoPatterns.Songs.Length);
            _song = DemoPatterns.Songs[_songIndex];
            _events = _song.Events;
            _leftEvents = DemoPatterns.ForHand(_events, HandSide.Left);
            _rightEvents = DemoPatterns.ForHand(_events, HandSide.Right);
        }

        private void StartDemo()
        {
            if (metronome == null)
            {
                settings.DemoPlaying = false;
                return;
            }

            LoadSong(settings.DemoSong);
            _playing = true;
            _stoppedByMetronome = false;
            _metronomeWasRunning = settings.MetronomeRunning;

            DrumPad hat = PadFor(DrumPiece.HiHat);
            if (hat != null) hat.SetHiHatPedal(true); // the rock beat plays a closed hat

            metronome.Restart(); // a fresh bar one; the demo then follows the metronome's beat
            _previousBeat = metronome.BeatPhase;
            SetGhostsVisible(true);
        }

        private void StopDemo()
        {
            _playing = false;
            SetGhostsVisible(false);

            DrumPad hat = PadFor(DrumPiece.HiHat);
            if (hat != null) hat.SetHiHatPedal(false);

            // Give back the metronome the way it was, unless the user turned it off to end the demo or a
            // play-along session has just taken it over (it needs the metronome running).
            if (settings != null && !_stoppedByMetronome && !settings.PlayAlongRunning)
            {
                settings.MetronomeRunning = _metronomeWasRunning;
            }
            _stoppedByMetronome = false;
        }

        private DrumPad PadFor(DrumPiece piece)
        {
            int index = (int)piece;
            return pads != null && index >= 0 && index < pads.Length ? pads[index] : null;
        }

        private void SetGhostsVisible(bool visible)
        {
            if (leftStick != null) leftStick.gameObject.SetActive(visible);
            if (rightStick != null) rightStick.gameObject.SetActive(visible);
        }

        /// <summary>
        /// Moves the held end of the ghost stick (the hand) between the two strikes and turns the stick
        /// about it: the wrist cocks the tip up after a strike, then whips it down so it is fastest at the
        /// next one. Cock and roll are exactly zero at both strikes, so the tip lands on the pad on the beat.
        /// </summary>
        private void MoveStick(
            Transform stick, Transform shoulder, DemoEvent[] handEvents, HandSide hand, double beat, double secondsPerBeat)
        {
            if (stick == null || shoulder == null || handEvents.Length == 0) return;

            PatternScheduler.Neighbors(
                handEvents, _song.LengthBeats, beat,
                out int previousIndex, out double previousBeat, out int nextIndex, out double nextBeat);
            if (previousIndex < 0 || nextIndex < 0) return;

            double span = nextBeat - previousBeat;
            float u = span > 1e-6 ? (float)((beat - previousBeat) / span) : 0f;
            float intervalSeconds = (float)(span * secondsPerBeat);

            Vector3 strikePrevious = StrikePoint(handEvents[previousIndex].Piece);
            Vector3 strikeNext = StrikePoint(handEvents[nextIndex].Piece);

            Vector3 aimPrevious = strikePrevious - shoulder.position;
            Vector3 aimNext = strikeNext - shoulder.position;
            if (aimPrevious.sqrMagnitude < 1e-6f || aimNext.sqrMagnitude < 1e-6f) return;

            Vector3 directionPrevious = aimPrevious.normalized;
            Vector3 directionNext = aimNext.normalized;

            // Where the hand is when each strike lands: the stick runs from the hand to the strike point.
            float gripToTip = tipDistance + gripOffset;
            Vector3 handPrevious = strikePrevious - directionPrevious * gripToTip;
            Vector3 handNext = strikeNext - directionNext * gripToTip;

            float eased = SwingMotion.Ease(u);
            float wrist = SwingMotion.Wrist(u);

            Vector3 handPosition = Vector3.Lerp(handPrevious, handNext, eased) + Vector3.up * (handLift * wrist);
            Vector3 direction = Vector3.Slerp(directionPrevious, directionNext, eased);

            // Cock the stick up about the hand. A positive rotation about "right" pitches a forward-pointing
            // vector down, so the cock angle is applied negated.
            Vector3 right = Vector3.Cross(Vector3.up, direction);
            right = right.sqrMagnitude > 1e-6f ? right.normalized : Vector3.right;
            direction = Quaternion.AngleAxis(-SwingMotion.CockAngle(intervalSeconds) * wrist, right) * direction;

            Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up)
                                  * Quaternion.Euler(0f, 0f, SwingMotion.Roll(u, hand));
            stick.SetPositionAndRotation(handPosition + direction * gripOffset, rotation);
        }

        private Vector3 StrikePoint(DrumPiece piece)
        {
            int index = (int)piece;
            if (_strikePoints == null || index < 0 || index >= _strikePoints.Length) return transform.position;
            return _strikePoints[index];
        }
    }
}
