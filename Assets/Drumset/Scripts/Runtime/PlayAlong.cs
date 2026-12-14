using System.Text;
using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// A timed play-along session. The selected demo song plays as notes to hit: a one-bar count-in, then
    /// the song several times through, following the metronome's beat like the demo does. Each drum shows
    /// rings that close in on it before a note is due; hits are scored by timing (PlayAlongScorer) and the
    /// score panel shows points, combo and the last judgement, then a summary. It follows
    /// DrumsetSettings.PlayAlongRunning and stops, without a summary, if the metronome is turned off or
    /// another song is chosen.
    /// </summary>
    public class PlayAlong : MonoBehaviour
    {
        private const float HudInterval = 0.1f;
        private const int CueSlots = 3;
        private const double EndPaddingBeats = 2.0;

        [SerializeField] private DrumPad[] pads = new DrumPad[0]; // indexed by DrumPiece
        [SerializeField] private PadCue[] cues = new PadCue[0];   // indexed by DrumPiece, entries may be null
        [SerializeField] private PlayAlongHud hud;
        [SerializeField] private Metronome metronome;
        [SerializeField] private DrumsetSettings settings;

        [Tooltip("How many times the song plays through, 1 to 8.")]
        [SerializeField, Range(1, 8)] private int loops = 4;
        [Tooltip("Beats of count-in before the first note.")]
        [SerializeField] private float countInBeats = 4f;
        [Tooltip("How many beats ahead a ring starts to close in on a drum.")]
        [SerializeField] private float cueLeadBeats = 2f;
        [Tooltip("Shift hit times by this many milliseconds to make up for audio delay. Raise it if you hit late " +
                 "but the sound is on time.")]
        [SerializeField] private float latencyMs;
        [SerializeField] private float perfectMs = 45f;
        [SerializeField] private float goodMs = 90f;
        [SerializeField] private float okMs = 130f;

        private readonly int[] _upcoming = new int[CueSlots];
        private readonly StringBuilder _text = new StringBuilder(256);

        private PlayAlongScorer _scorer;
        private bool _running;
        private int _songIndex;
        private float _totalBeats;
        private float _lastTargetBeat;
        private float _nextHudTime;
        private string _judgement = string.Empty;
        private string _summary;

        /// <summary>Sets the parts. Used by the editor scene builder.</summary>
        public void Configure(
            DrumPad[] newPads, PadCue[] newCues, PlayAlongHud newHud, Metronome newMetronome, DrumsetSettings newSettings)
        {
            pads = newPads;
            cues = newCues;
            hud = newHud;
            metronome = newMetronome;
            settings = newSettings;
        }

        private void Awake()
        {
            if (settings == null) settings = FindFirstObjectByType<DrumsetSettings>();
            if (metronome == null) metronome = FindFirstObjectByType<Metronome>();
        }

        private void OnEnable()
        {
            DrumPad.AnyHit += OnAnyHit;
        }

        private void OnDisable()
        {
            DrumPad.AnyHit -= OnAnyHit;
            if (_running) EndSession(false);
        }

        private void Update()
        {
            if (settings == null) return;

            if (settings.PlayAlongRunning && !_running) StartSession();
            else if (!settings.PlayAlongRunning && _running) EndSession(false);
            if (!_running) return;

            // The session follows the metronome's beat. Without it, or on another song, it cannot go on.
            if (metronome == null || !metronome.Running || settings.DemoSong != _songIndex)
            {
                EndSession(false);
                settings.PlayAlongRunning = false;
                return;
            }

            double beat = metronome.BeatPhase;
            float bpm = BpmMath.Clamp(settings.MetronomeBpm);

            int missed = _scorer.Advance(beat - LatencyBeats(bpm), bpm);
            if (missed > 0) _judgement = "<color=#ff5555>Miss</color>";

            RefreshCues(beat);

            bool allDone = _scorer.Finished && beat > _lastTargetBeat + EndPaddingBeats;
            if (allDone || beat > _totalBeats + EndPaddingBeats)
            {
                EndSession(true);
                settings.PlayAlongRunning = false;
                return;
            }

            if (Time.unscaledTime >= _nextHudTime)
            {
                _nextHudTime = Time.unscaledTime + HudInterval;
                ShowScore(beat);
            }
        }

        private void StartSession()
        {
            if (metronome == null)
            {
                settings.PlayAlongRunning = false;
                return;
            }

            _songIndex = settings.DemoSong;
            DemoSong song = DemoPatterns.Songs[_songIndex];
            PlayTarget[] targets = PlayAlongTargets.Build(song, loops, countInBeats);

            _scorer = new PlayAlongScorer(targets, new PlayAlongWindows(perfectMs, goodMs, okMs));
            _totalBeats = PlayAlongTargets.TotalBeats(song, loops, countInBeats);
            _lastTargetBeat = targets.Length > 0 ? targets[targets.Length - 1].Beat : 0f;
            _judgement = string.Empty;
            _summary = null;
            _nextHudTime = 0f;

            // Restarting the metronome makes the next click beat 0, so the song begins at beat countInBeats.
            metronome.Restart();
            _running = true;
        }

        private void EndSession(bool showSummary)
        {
            _running = false;
            HideCues();

            if (showSummary && _scorer != null)
            {
                _summary = BuildSummary();
                if (hud != null) hud.Show(_summary);
            }
            else
            {
                _summary = null;
                if (hud != null) hud.Show(string.Empty);
            }
        }

        private void OnAnyHit(DrumPad pad, float strength)
        {
            if (!_running || _scorer == null || settings == null || metronome == null || pad == null) return;

            float bpm = BpmMath.Clamp(settings.MetronomeBpm);
            HitResult result = _scorer.OnHit(pad.Piece, metronome.BeatPhase - LatencyBeats(bpm), bpm);
            if (result.Matched) _judgement = Describe(result);
        }

        private double LatencyBeats(float bpm)
        {
            return latencyMs / 1000.0 * bpm / 60.0;
        }

        private void RefreshCues(double beat)
        {
            for (int i = 0; i < cues.Length; i++)
            {
                if (cues[i] == null) continue;

                int count = _scorer.Upcoming((DrumPiece)i, beat, cueLeadBeats, _upcoming);
                cues[i].Refresh(_scorer.Targets, _upcoming, count, beat, cueLeadBeats);
            }
        }

        private void HideCues()
        {
            foreach (PadCue cue in cues)
            {
                if (cue != null) cue.Hide();
            }
        }

        private void ShowScore(double beat)
        {
            if (hud == null) return;

            int multiplier = 1 + Mathf.Min(3, _scorer.Combo / 10);
            _text.Clear();
            if (beat < countInBeats)
            {
                _text.Append("Count-in ").Append(Mathf.Clamp(Mathf.CeilToInt((float)(countInBeats - beat)), 1, Mathf.Max(1, Mathf.CeilToInt(countInBeats))));
            }
            else
            {
                _text.Append("Playing");
            }
            _text.Append('\n').Append("Score ").Append(_scorer.Score);
            _text.Append("    Combo ").Append(_scorer.Combo).Append(" x").Append(multiplier);
            _text.Append('\n').Append(_judgement);
            hud.Show(_text.ToString());
        }

        private string BuildSummary()
        {
            float accuracy = _scorer.Accuracy;
            _text.Clear();
            _text.Append("Finished!  Grade ").Append(PlayAlongGrades.Letter(accuracy)).Append('\n');
            _text.Append("Score ").Append(_scorer.Score).Append('\n');
            _text.Append("Accuracy ").Append(Mathf.RoundToInt(accuracy * 100f)).Append("%\n");
            _text.Append("Perfect ").Append(_scorer.Perfects);
            _text.Append("   Good ").Append(_scorer.Goods);
            _text.Append("   Ok ").Append(_scorer.Oks);
            _text.Append("   Miss ").Append(_scorer.Misses).Append('\n');
            _text.Append("Best combo ").Append(_scorer.MaxCombo);
            _text.Append("   Extra hits ").Append(_scorer.Extras);
            return _text.ToString();
        }

        private static string Describe(HitResult result)
        {
            string color = result.Grade == PlayGrade.Perfect ? "#7cfc00"
                : result.Grade == PlayGrade.Good ? "#ffd84d"
                : "#ff9f43";
            int milliseconds = Mathf.RoundToInt(Mathf.Abs(result.OffsetMs));
            string direction = result.OffsetMs < 0f ? "early" : "late";
            return "<color=" + color + ">" + result.Grade + "</color>  " + milliseconds + " ms " + direction;
        }
    }
}
