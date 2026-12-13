using System.Collections.Generic;
using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Moves one hand controller from a phone's AR pose and publishes the phone's grip, trigger and pedal
    /// buttons. Nothing happens until the phone has sent a Set origin press. While a phone drives the hand
    /// the controller's own pose drivers are switched off; when the phone stops they come back and the
    /// simulator takes over again.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class PhoneHand : MonoBehaviour
    {
        [SerializeField] private HandSide hand = HandSide.Right;
        [SerializeField] private Transform controller;
        [SerializeField] private PhoneServer server;
        [Tooltip("Hand movement per metre of phone movement. Raise it to cover the kit with small arm movements.")]
        [SerializeField] private float positionScale = 1f;
        [Tooltip("The phone counts as gone when no message arrives, or tracking is lost, for this long.")]
        [SerializeField] private float staleSeconds = 0.5f;
        [Tooltip("Easing time that smooths the phone's 60 Hz pose steps. 0 turns it off. Higher is smoother but laggier.")]
        [SerializeField] private float smoothingSeconds = 0.02f;

        private readonly List<Behaviour> _disabledDrivers = new List<Behaviour>();

        private PhoneMessage _latest;
        private PhoneMessage _pose; // the last message that had tracking
        private TrackingHold _hold;
        private float _lastSeen;
        private string _session;
        private int _seenCalibrateCount;
        private bool _hasRest;
        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private bool _calibrated;
        private bool _calibrationRefused;
        private PhoneCalibration _calibration;
        private bool _tookOver;
        private bool _snap;
        private HitSource _controllerHit;
        private int _resetHitFrames;
        private Vector3 _smoothPosition;
        private Quaternion _smoothRotation;

        /// <summary>True when the controller this hand drove no longer exists (the rig was rebuilt).</summary>
        public bool IsOrphaned => controller == null;

        /// <summary>Sets hand, controller and server. Used by the editor builder.</summary>
        public void Configure(HandSide newHand, Transform newController, PhoneServer newServer)
        {
            hand = newHand;
            controller = newController;
            server = newServer;
        }

        private void OnDisable()
        {
            Release();
            if (server != null) server.SetStatus(hand, null);
        }

        private void Update()
        {
            if (server == null || controller == null) return;

            // Switching between the phone and the simulator moves the controller in one jump. Forget the
            // hit sampler's last position for a couple of frames so the jump is not played as a swing.
            if (_resetHitFrames > 0)
            {
                ResetHitSampler();
                _resetHitFrames--;
            }

            if (server.TryTake(hand, out string json)
                && PhoneMessage.TryParse(json, out PhoneMessage message)
                && message.Side == hand)
            {
                _latest = message;
                _lastSeen = Time.unscaledTime;
            }

            if (_latest == null)
            {
                Release();
                Report("waiting for phone");
                return;
            }

            if (Time.unscaledTime - _lastSeen > staleSeconds)
            {
                Release();
                Report("phone stopped sending");
                return;
            }

            if (_latest.Session != _session)
            {
                // A new page load is a new AR session with a new origin, so the old calibration is void.
                _session = _latest.Session;
                _calibrated = false;
                _calibrationRefused = false;
                _seenCalibrateCount = _latest.CalibrateCount;
                _pose = null;
                _hold.Reset();
            }

            if (_latest.Tracking) _pose = _latest;

            // A frame or two of lost tracking in a fast flick keeps the last pose. Only a longer loss
            // hands the hand back, because that would drop the stick and flap the pedals.
            if (!_hold.Update(_latest.Tracking, Time.unscaledTime, staleSeconds))
            {
                Release();
                Report("tracking lost");
                return;
            }

            if (_latest.Tracking && _latest.CalibrateCount > _seenCalibrateCount)
            {
                _seenCalibrateCount = _latest.CalibrateCount;
                Calibrate();
            }

            if (!_calibrated)
            {
                Release();
                Report(_calibrationRefused
                    ? "point the camera at the kit, then tap Set origin again"
                    : "tap Set origin on the phone");
                return;
            }

            TakeOver();

            _calibration.Apply(
                PhonePoseMath.ToUnity(_pose.WebXrPosition),
                PhonePoseMath.ToUnity(_pose.WebXrRotation),
                out Vector3 position,
                out Quaternion rotation);

            // The phone sends about 60 poses a second and the editor often renders faster, so the raw pose
            // moves in steps and hit speed reads too high. A light easing smooths the steps.
            bool jumped = _snap;
            if (_snap || smoothingSeconds <= 0f)
            {
                _smoothPosition = position;
                _smoothRotation = rotation;
                _snap = false;
            }
            else
            {
                float k = ExpSmoothing.Step(0f, 1f, 1f / smoothingSeconds, Time.unscaledDeltaTime);
                _smoothPosition = Vector3.Lerp(_smoothPosition, position, k);
                _smoothRotation = Quaternion.Slerp(_smoothRotation, rotation, k);
            }
            controller.SetPositionAndRotation(_smoothPosition, _smoothRotation);
            if (jumped) ResetHitSampler(); // the sampler runs in LateUpdate, after this jump

            PhoneHandInput.Set(hand, _latest.Grip, _latest.Trigger, _latest.Pedal);
            Report(_latest.Tracking ? "tracking" : "tracking lost, holding the last pose");
        }

        private void Calibrate()
        {
            // The rest pose is wherever the simulator has the controller the first time, before we take it
            // over. Later presses reuse it so repeated calibration does not compound.
            if (!_hasRest)
            {
                _restPosition = controller.position;
                _restRotation = controller.rotation;
                _hasRest = true;
            }

            if (PhoneCalibration.TryCreate(
                    PhonePoseMath.ToUnity(_latest.WebXrPosition),
                    PhonePoseMath.ToUnity(_latest.WebXrRotation),
                    _restPosition,
                    _restRotation,
                    positionScale,
                    out PhoneCalibration created))
            {
                _calibration = created;
                _snap = true; // a new origin moves the target at once; do not glide there
                if (_tookOver) _resetHitFrames = 2;
                _calibrated = true;
                _calibrationRefused = false;
            }
            else
            {
                _calibrationRefused = true;
            }
        }

        private void ResetHitSampler()
        {
            if (_controllerHit == null) _controllerHit = controller.GetComponent<HitSource>();
            if (_controllerHit != null) _controllerHit.ResetTracking();
        }

        private void TakeOver()
        {
            if (_tookOver) return;
            _tookOver = true;
            _snap = true;
            _resetHitFrames = 2;

            foreach (MonoBehaviour behaviour in controller.GetComponents<MonoBehaviour>())
            {
                if (behaviour == null || !behaviour.enabled || !IsPoseDriver(behaviour)) continue;

                behaviour.enabled = false;
                _disabledDrivers.Add(behaviour);
            }

            if (_disabledDrivers.Count == 0)
            {
                Debug.LogWarning("Drumset: no pose driver found on '" + controller.name + "'. If the " + hand
                    + " hand jumps between the phone and the simulator, disable the component that tracks it.");
            }
        }

        private void Release()
        {
            PhoneHandInput.Clear(hand);
            if (!_tookOver) return;

            _tookOver = false;
            _resetHitFrames = 2;
            foreach (Behaviour behaviour in _disabledDrivers)
            {
                if (behaviour != null) behaviour.enabled = true;
            }
            _disabledDrivers.Clear();
        }

        private static bool IsPoseDriver(MonoBehaviour behaviour)
        {
            string name = behaviour.GetType().Name;
            return name.Contains("PoseDriver") || name == "ActionBasedController" || name == "XRController";
        }

        private void Report(string text)
        {
            server.SetStatus(hand, text);
        }
    }
}
