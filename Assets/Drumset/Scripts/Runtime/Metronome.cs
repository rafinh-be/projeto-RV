using UnityEngine;
using UnityEngine.UI;

namespace Drumset
{
    /// <summary>
    /// A physical metronome. While running it clicks on every beat (a higher click on the first of four),
    /// scheduled on the audio clock so the tempo stays steady, and its pendulum swings with the beat.
    /// The weight's height shows the tempo, and a text display shows the BPM.
    /// Start, stop and tempo come from DrumsetSettings. BeatPhase is the single beat timeline the demo
    /// follows, so the two always stay in step.
    /// </summary>
    public class Metronome : MonoBehaviour
    {
        private const float StartDelay = 0.1f;
        private const double Lookahead = 0.2;
        private const int QueueSize = 32;
        private const int BeatsPerBar = 4;

        [SerializeField] private Transform pendulum;
        [SerializeField] private float maxAngle = 25f;
        [SerializeField] private Transform weight;
        [SerializeField] private Transform armBottom;
        [SerializeField] private Transform armTop;
        [SerializeField] private Text bpmText;
        [SerializeField] private DrumSoundBank bank;
        [SerializeField] private DrumsetSettings settings;

        private readonly MetronomeClock _clock = new MetronomeClock();
        private readonly double[] _times = new double[8];
        private readonly int[] _indices = new int[8];
        private readonly double[] _queueTimes = new double[QueueSize];
        private readonly int[] _queueIndices = new int[QueueSize];
        private int _queueHead;
        private int _queueCount;

        private AudioSource[] _sources;
        private int _nextSource;
        private double _syncDsp;
        private double _syncTime;
        private double _beatPhase;
        private Quaternion _pendulumBase = Quaternion.identity;
        private float _angle;
        private int _shownBpm = -1;

        /// <summary>True while the metronome is clicking.</summary>
        public bool Running => _clock.Running;

        /// <summary>
        /// The beat position: the beat index plus how far through the beat we are. Zero is the first
        /// click, and it is negative during the short start-up delay. Moves smoothly through tempo changes.
        /// </summary>
        public double BeatPhase => _beatPhase;

        /// <summary>While true the pendulum rests at the centre (set while a hand drags the weight).</summary>
        public bool PendulumHeld { get; set; }

        /// <summary>Sets the parts. Used by the editor scene builder.</summary>
        public void Configure(
            Transform newPendulum, Transform newWeight, Transform newArmBottom, Transform newArmTop,
            Text newBpmText, DrumSoundBank newBank, DrumsetSettings newSettings)
        {
            pendulum = newPendulum;
            weight = newWeight;
            armBottom = newArmBottom;
            armTop = newArmTop;
            bpmText = newBpmText;
            bank = newBank;
            settings = newSettings;
        }

        /// <summary>Starts or stops the metronome.</summary>
        public void Toggle()
        {
            if (settings != null) settings.MetronomeRunning = !settings.MetronomeRunning;
        }

        /// <summary>Turns the metronome on and restarts it, so the next click is a fresh first beat.</summary>
        public void Restart()
        {
            if (settings == null) return;

            settings.MetronomeRunning = true;
            if (_clock.Running) EndClock();
            BeginClock();
        }

        private void Awake()
        {
            if (settings == null) settings = FindFirstObjectByType<DrumsetSettings>();
            if (bank == null) bank = FindFirstObjectByType<DrumSoundBank>();
            if (pendulum != null) _pendulumBase = pendulum.localRotation;

            // Two sources so a new click can be scheduled while the last one is still finishing.
            _sources = new AudioSource[2];
            for (int i = 0; i < _sources.Length; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.minDistance = 1f;
                source.reverbZoneMix = 0f; // the click stays dry
                _sources[i] = source;
            }

            Resync(AudioSettings.dspTime);
        }

        private void OnDisable()
        {
            if (_clock.Running) EndClock();
        }

        private void Update()
        {
            if (settings == null) return;

            bool wanted = settings.MetronomeRunning;
            if (wanted && !_clock.Running) BeginClock();
            else if (!wanted && _clock.Running) EndClock();

            if (_clock.Running)
            {
                // Integrating the phase keeps it continuous through tempo changes; each click snaps it exactly.
                _beatPhase += Time.deltaTime * BpmMath.Clamp(settings.MetronomeBpm) / 60.0;

                ScheduleClicks();
                AdvanceBeats(SmoothNow());
            }

            UpdatePendulum();
            UpdateWeightAndText();
        }

        private void BeginClock()
        {
            Resync(AudioSettings.dspTime);
            _queueHead = 0;
            _queueCount = 0;
            _beatPhase = -StartDelay * BpmMath.Clamp(settings.MetronomeBpm) / 60.0;
            _clock.Start(AudioSettings.dspTime + StartDelay);
        }

        private void EndClock()
        {
            _clock.Stop();
            _queueHead = 0;
            _queueCount = 0;
            if (_sources == null) return;
            foreach (AudioSource source in _sources) source.Stop();
        }

        private void ScheduleClicks()
        {
            int count = _clock.Collect(AudioSettings.dspTime, Lookahead, settings.MetronomeBpm, _times, _indices);
            for (int i = 0; i < count; i++)
            {
                PlayClick(_times[i], _indices[i]);
                Enqueue(_times[i], _indices[i]);
            }
        }

        private void PlayClick(double dspTime, int beatIndex)
        {
            if (bank == null) return;

            AudioClip clip = bank.GetClick(beatIndex % BeatsPerBar == 0);
            if (clip == null) return;

            AudioSource source = _sources[_nextSource];
            _nextSource = (_nextSource + 1) % _sources.Length;
            source.clip = clip;
            source.volume = settings.MetronomeVolume;
            source.PlayScheduled(dspTime);
        }

        private void Enqueue(double time, int index)
        {
            if (_queueCount == QueueSize)
            {
                _queueHead = (_queueHead + 1) % QueueSize; // full: drop the oldest
                _queueCount--;
            }

            int tail = (_queueHead + _queueCount) % QueueSize;
            _queueTimes[tail] = time;
            _queueIndices[tail] = index;
            _queueCount++;
        }

        /// <summary>When a click's time has arrived, snap the beat phase onto that exact beat.</summary>
        private void AdvanceBeats(double now)
        {
            while (_queueCount > 0 && _queueTimes[_queueHead] <= now)
            {
                int index = _queueIndices[_queueHead];
                if (System.Math.Abs(_beatPhase - index) < 0.5) _beatPhase = index;

                _queueHead = (_queueHead + 1) % QueueSize;
                _queueCount--;
            }
        }

        private void UpdatePendulum()
        {
            // Rest at the centre when stopped or while a hand holds the weight. Easing hides the start-up
            // jump from the centre to the swing, and any small snap when the phase locks onto a click.
            bool swing = _clock.Running && !PendulumHeld;
            float target = swing ? PendulumMath.AngleForPhase(_beatPhase, maxAngle) : 0f;
            float rate = swing ? 40f : 12f;
            _angle = ExpSmoothing.Step(_angle, target, rate, Time.deltaTime);

            if (pendulum != null) pendulum.localRotation = _pendulumBase * Quaternion.Euler(0f, 0f, _angle);
        }

        private void UpdateWeightAndText()
        {
            float bpm = settings.MetronomeBpm;

            if (weight != null && armBottom != null && armTop != null)
            {
                weight.position = Vector3.Lerp(armBottom.position, armTop.position, BpmMath.WeightForBpm(bpm));
            }

            int rounded = Mathf.RoundToInt(bpm);
            if (rounded != _shownBpm && bpmText != null)
            {
                _shownBpm = rounded;
                bpmText.text = rounded.ToString();
            }
        }

        /// <summary>
        /// The audio clock only advances once per audio buffer, which would make the clicks' timing step.
        /// Follow it with the smooth frame clock and re-sync if the two drift apart.
        /// </summary>
        private double SmoothNow()
        {
            double dsp = AudioSettings.dspTime;
            double predicted = _syncDsp + (Time.unscaledTimeAsDouble - _syncTime);
            if (System.Math.Abs(predicted - dsp) > 0.05)
            {
                Resync(dsp);
                predicted = dsp;
            }
            return predicted;
        }

        private void Resync(double dsp)
        {
            _syncDsp = dsp;
            _syncTime = Time.unscaledTimeAsDouble;
        }
    }
}
