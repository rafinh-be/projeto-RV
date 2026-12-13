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
        [SerializeField] private Metronome metronome;
        [SerializeField] private DrumsetSettings settings;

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

            _events = DemoPatterns.RockBeat;
            _leftEvents = DemoPatterns.ForHand(_events, HandSide.Left);
            _rightEvents = DemoPatterns.ForHand(_events, HandSide.Right);

            // Where each drum is struck, taken once while the drums are at rest. The live bounds would
            // move with the hit pulse and the cymbal tilt and make the ghost sticks strike in the air.
            _strikePoints = new Vector3[pads.Length];
            for (int i = 0; i < pads.Length; i++)
            {
                if (pads[i] == null) continue;

                var renderer = pads[i].GetComponent<Renderer>();
                if (renderer == null) continue;

                Bounds bounds = renderer.bounds;
                float top = bounds.max.y + SurfaceOffset;
                if (i == (int)DrumPiece.HiHat) top -= HiHatClosedDrop; // the demo plays a closed hat
                _strikePoints[i] = new Vector3(bounds.center.x, top, bounds.center.z);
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

            double beat = metronome.BeatPhase;
            if (beat < _previousBeat) _previousBeat = beat; // the metronome was restarted

            int count = PatternScheduler.Due(_events, DemoPatterns.RockBeatLength, _previousBeat, beat, _due);
            for (int i = 0; i < count; i++)
            {
                DemoEvent e = _events[_due[i]];
                DrumPad pad = PadFor(e.Piece);
                if (pad != null) pad.Hit(e.Strength);
            }
            _previousBeat = beat;

            double secondsPerBeat = 60.0 / BpmMath.Clamp(settings.MetronomeBpm);
            MoveStick(leftStick, leftShoulder, _leftEvents, beat, secondsPerBeat);
            MoveStick(rightStick, rightShoulder, _rightEvents, beat, secondsPerBeat);
        }

        private void StartDemo()
        {
            if (metronome == null)
            {
                settings.DemoPlaying = false;
                return;
            }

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

            // Give back the metronome the way it was, unless the user turned it off to end the demo.
            if (settings != null && !_stoppedByMetronome) settings.MetronomeRunning = _metronomeWasRunning;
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
        /// Puts the stick's tip on an arc between the pad it last struck and the pad it strikes next, so the
        /// tip touches each pad exactly on its beat. The stick points from the shoulder to the tip.
        /// </summary>
        private void MoveStick(Transform stick, Transform shoulder, DemoEvent[] handEvents, double beat, double secondsPerBeat)
        {
            if (stick == null || shoulder == null || handEvents.Length == 0) return;

            PatternScheduler.Neighbors(
                handEvents, DemoPatterns.RockBeatLength, beat,
                out int previousIndex, out double previousBeat, out int nextIndex, out double nextBeat);
            if (previousIndex < 0 || nextIndex < 0) return;

            double span = nextBeat - previousBeat;
            float u = span > 1e-6 ? (float)((beat - previousBeat) / span) : 0f;
            float intervalSeconds = (float)(span * secondsPerBeat);

            Vector3 from = StrikePoint(handEvents[previousIndex].Piece);
            Vector3 to = StrikePoint(handEvents[nextIndex].Piece);
            Vector3 tip = Vector3.Lerp(from, to, SwingMotion.Ease(u))
                          + Vector3.up * SwingMotion.ArcHeight(u, SwingMotion.MaxHeightFor(intervalSeconds));

            Vector3 direction = tip - shoulder.position;
            if (direction.sqrMagnitude < 1e-6f) return;
            direction.Normalize();

            stick.SetPositionAndRotation(tip - direction * tipDistance, Quaternion.LookRotation(direction, Vector3.up));
        }

        private Vector3 StrikePoint(DrumPiece piece)
        {
            int index = (int)piece;
            if (_strikePoints == null || index < 0 || index >= _strikePoints.Length) return transform.position;
            return _strikePoints[index];
        }
    }
}
