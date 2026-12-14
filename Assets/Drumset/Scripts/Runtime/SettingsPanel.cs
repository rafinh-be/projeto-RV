using UnityEngine;
using UnityEngine.UI;

namespace Drumset
{
    /// <summary>
    /// Connects the world-space settings controls to DrumsetSettings, in both directions: moving a
    /// control changes the setting, and a setting changed elsewhere (the metronome weight, the demo)
    /// moves the control.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private DrumsetSettings settings;
        [SerializeField] private Slider master;
        [SerializeField] private Slider reverb;
        [SerializeField] private Slider metronomeVolume;
        [SerializeField] private Slider bpm;
        [SerializeField] private Slider sensitivity;
        [SerializeField] private Toggle trails;
        [SerializeField] private Toggle metronome;
        [SerializeField] private Toggle demo;
        [SerializeField] private Toggle playAlong;
        [SerializeField] private Text bpmLabel;
        [SerializeField] private Button songPrevious;
        [SerializeField] private Button songNext;
        [SerializeField] private Text songLabel;

        /// <summary>Sets every control. Used by the editor scene builder.</summary>
        public void Configure(
            DrumsetSettings newSettings, Slider newMaster, Slider newReverb, Slider newMetronomeVolume,
            Slider newBpm, Slider newSensitivity, Toggle newTrails, Toggle newMetronome, Toggle newDemo,
            Text newBpmLabel, Button newSongPrevious, Button newSongNext, Text newSongLabel, Toggle newPlayAlong)
        {
            settings = newSettings;
            master = newMaster;
            reverb = newReverb;
            metronomeVolume = newMetronomeVolume;
            bpm = newBpm;
            sensitivity = newSensitivity;
            trails = newTrails;
            metronome = newMetronome;
            demo = newDemo;
            bpmLabel = newBpmLabel;
            songPrevious = newSongPrevious;
            songNext = newSongNext;
            songLabel = newSongLabel;
            playAlong = newPlayAlong;
        }

        private void Awake()
        {
            if (settings == null) settings = FindFirstObjectByType<DrumsetSettings>();
        }

        private void OnEnable()
        {
            if (settings == null) return;

            if (master != null) master.onValueChanged.AddListener(OnMaster);
            if (reverb != null) reverb.onValueChanged.AddListener(OnReverb);
            if (metronomeVolume != null) metronomeVolume.onValueChanged.AddListener(OnMetronomeVolume);
            if (bpm != null) bpm.onValueChanged.AddListener(OnBpm);
            if (sensitivity != null) sensitivity.onValueChanged.AddListener(OnSensitivity);
            if (trails != null) trails.onValueChanged.AddListener(OnTrails);
            if (metronome != null) metronome.onValueChanged.AddListener(OnMetronome);
            if (demo != null) demo.onValueChanged.AddListener(OnDemo);
            if (playAlong != null) playAlong.onValueChanged.AddListener(OnPlayAlong);
            if (songPrevious != null) songPrevious.onClick.AddListener(OnSongPrevious);
            if (songNext != null) songNext.onClick.AddListener(OnSongNext);

            settings.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (master != null) master.onValueChanged.RemoveListener(OnMaster);
            if (reverb != null) reverb.onValueChanged.RemoveListener(OnReverb);
            if (metronomeVolume != null) metronomeVolume.onValueChanged.RemoveListener(OnMetronomeVolume);
            if (bpm != null) bpm.onValueChanged.RemoveListener(OnBpm);
            if (sensitivity != null) sensitivity.onValueChanged.RemoveListener(OnSensitivity);
            if (trails != null) trails.onValueChanged.RemoveListener(OnTrails);
            if (metronome != null) metronome.onValueChanged.RemoveListener(OnMetronome);
            if (demo != null) demo.onValueChanged.RemoveListener(OnDemo);
            if (playAlong != null) playAlong.onValueChanged.RemoveListener(OnPlayAlong);
            if (songPrevious != null) songPrevious.onClick.RemoveListener(OnSongPrevious);
            if (songNext != null) songNext.onClick.RemoveListener(OnSongNext);

            if (settings != null) settings.Changed -= Refresh;
        }

        /// <summary>Moves every control to match the settings, without triggering their listeners.</summary>
        private void Refresh()
        {
            if (settings == null) return;

            if (master != null) master.SetValueWithoutNotify(settings.MasterVolume);
            if (reverb != null) reverb.SetValueWithoutNotify(settings.ReverbAmount);
            if (metronomeVolume != null) metronomeVolume.SetValueWithoutNotify(settings.MetronomeVolume);
            if (bpm != null) bpm.SetValueWithoutNotify(settings.MetronomeBpm);
            if (sensitivity != null) sensitivity.SetValueWithoutNotify(settings.HitSensitivity);
            if (trails != null) trails.SetIsOnWithoutNotify(settings.TrailsEnabled);
            if (metronome != null) metronome.SetIsOnWithoutNotify(settings.MetronomeRunning);
            if (demo != null) demo.SetIsOnWithoutNotify(settings.DemoPlaying);
            if (playAlong != null) playAlong.SetIsOnWithoutNotify(settings.PlayAlongRunning);
            if (songLabel != null && settings.DemoSong != _shownSong)
            {
                _shownSong = settings.DemoSong;
                songLabel.text = DemoPatterns.Songs[_shownSong].Name;
            }
            if (bpmLabel != null)
            {
                // Dragging the weight changes the tempo every physics step: only rebuild the text when it differs.
                int rounded = Mathf.RoundToInt(settings.MetronomeBpm);
                if (rounded != _shownBpm)
                {
                    _shownBpm = rounded;
                    bpmLabel.text = "Tempo: " + rounded + " BPM";
                }
            }
        }

        private int _shownBpm = -1;
        private int _shownSong = -1;

        private void OnMaster(float value) { settings.MasterVolume = value; }
        private void OnReverb(float value) { settings.ReverbAmount = value; }
        private void OnMetronomeVolume(float value) { settings.MetronomeVolume = value; }
        private void OnBpm(float value) { settings.MetronomeBpm = value; }
        private void OnSensitivity(float value) { settings.HitSensitivity = value; }
        private void OnTrails(bool value) { settings.TrailsEnabled = value; }
        private void OnMetronome(bool value) { settings.MetronomeRunning = value; }
        private void OnDemo(bool value) { settings.DemoPlaying = value; }
        private void OnPlayAlong(bool value) { settings.PlayAlongRunning = value; }

        private void OnSongPrevious()
        {
            int count = DemoPatterns.Songs.Length;
            settings.DemoSong = (settings.DemoSong + count - 1) % count;
        }

        private void OnSongNext()
        {
            settings.DemoSong = (settings.DemoSong + 1) % DemoPatterns.Songs.Length;
        }
    }
}
