using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Drumset
{
    /// <summary>
    /// Keyboard aids for testing in the XR Device Simulator.
    /// 1-8 fire pads in DrumPiece order (hold Right Shift for a hard hit, otherwise medium).
    /// [ and ] lower and raise a fake grip value. F2 turns the fake grip on or off. F1 shows or hides the overlay.
    /// </summary>
    public class DebugKeys : MonoBehaviour
    {
        private static readonly Key[] DrumKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8
        };

        private const int MaxLogLines = 8;

        [SerializeField] private DrumPad[] pads = new DrumPad[0];
        [SerializeField] private float gripRatePerSecond = 0.6f;

        private readonly List<string> _log = new List<string>();
        private bool _fakeGripOn;
        private float _fakeGrip = 0.6f;
        private bool _showOverlay = true;
        private HitZone _zone = HitZone.Normal;
        private StickGrabber[] _grabbers = new StickGrabber[0];
        private DrumsetSettings _settings;

        /// <summary>Sets the pads, indexed by DrumPiece. Used by the editor scene builder.</summary>
        public void Configure(DrumPad[] newPads)
        {
            pads = newPads;
        }

        private void Start()
        {
            _grabbers = FindObjectsByType<StickGrabber>(FindObjectsSortMode.None);
            _settings = FindFirstObjectByType<DrumsetSettings>();
        }

        private void OnEnable()
        {
            DrumPad.AnyHit += OnAnyHit;
        }

        private void OnDisable()
        {
            DrumPad.AnyHit -= OnAnyHit;
            StickGrabber.GripOverride = null;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            float strength = keyboard.rightShiftKey.isPressed ? 1f : 0.5f;
            for (int i = 0; i < DrumKeys.Length && i < pads.Length; i++)
            {
                if (pads[i] != null && keyboard[DrumKeys[i]].wasPressedThisFrame)
                {
                    pads[i].Hit(strength, _zone);
                }
            }

            if (keyboard.zKey.wasPressedThisFrame) _zone = (HitZone)(((int)_zone + 1) % 4);

            if (keyboard.cKey.wasPressedThisFrame)
            {
                foreach (DrumPad pad in pads)
                {
                    if (pad != null) pad.Choke();
                }
            }

            if (_settings != null)
            {
                if (keyboard.f3Key.wasPressedThisFrame) _settings.MetronomeRunning = !_settings.MetronomeRunning;
                if (keyboard.f4Key.wasPressedThisFrame) _settings.DemoPlaying = !_settings.DemoPlaying;
                if (keyboard.f9Key.wasPressedThisFrame) _settings.PlayAlongRunning = !_settings.PlayAlongRunning;
                if (keyboard.f5Key.wasPressedThisFrame) _settings.MetronomeBpm -= 5f;
                if (keyboard.f6Key.wasPressedThisFrame) _settings.MetronomeBpm += 5f;

                int songCount = DemoPatterns.Songs.Length;
                if (keyboard.f7Key.wasPressedThisFrame) _settings.DemoSong = (_settings.DemoSong + songCount - 1) % songCount;
                if (keyboard.f8Key.wasPressedThisFrame) _settings.DemoSong = (_settings.DemoSong + 1) % songCount;
            }

            if (keyboard.f1Key.wasPressedThisFrame) _showOverlay = !_showOverlay;
            if (keyboard.f2Key.wasPressedThisFrame) _fakeGripOn = !_fakeGripOn;

            int direction = 0;
            if (keyboard.rightBracketKey.isPressed) direction += 1;
            if (keyboard.leftBracketKey.isPressed) direction -= 1;
            if (direction != 0)
            {
                _fakeGrip = GripMath.Step(_fakeGrip, direction, Time.deltaTime, gripRatePerSecond);
            }

            StickGrabber.GripOverride = _fakeGripOn ? _fakeGrip : (float?)null;
        }

        private void OnAnyHit(DrumPad pad, float strength)
        {
            _log.Add(pad.Piece + "  " + strength.ToString("0.00") + "  " + pad.LastZone);
            if (_log.Count > MaxLogLines) _log.RemoveAt(0);
        }

        private void OnGUI()
        {
            if (!_showOverlay) return;

            string gripLine = _fakeGripOn
                ? "Fake grip ON: " + _fakeGrip.ToString("0.00") + "  ([ ] to change, F2 off)"
                : "Fake grip off (F2 on)";
            GUILayout.BeginArea(new Rect(10f, 10f, 380f, 360f), GUI.skin.box);
            GUILayout.Label("Drumset debug (F1 hides)");
            GUILayout.Label(gripLine);
            GUILayout.Label("Keys 1-8 fire pads, Right Shift = hard, K kick, H hi-hat, C choke, F3 metronome, F4 demo, F5/F6 tempo, F7/F8 song, F9 play along");
            GUILayout.Label("Zone for keys 1-8 (Z to change): " + _zone);
            foreach (StickGrabber grabber in _grabbers)
            {
                if (grabber == null) continue;
                GUILayout.Label(
                    grabber.Hand + " grip " + grabber.CurrentGrip.ToString("0.00") +
                    (grabber.IsHolding ? "  HOLDING" : ""));
            }
            if (_grabbers.Length == 0) GUILayout.Label("No StickGrabber found in the scene");
            foreach (string line in _log)
            {
                GUILayout.Label(line);
            }
            GUILayout.EndArea();
        }
    }
}
