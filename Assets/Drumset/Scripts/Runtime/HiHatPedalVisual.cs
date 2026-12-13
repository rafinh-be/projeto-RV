using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Shows the hi-hat pedal: the pedal tilts down and the hi-hat cymbal drops while the pedal is held
    /// (closed), and both ease back up when it is released.
    /// </summary>
    public class HiHatPedalVisual : MonoBehaviour
    {
        [SerializeField] private DrumPad hiHat;
        [SerializeField] private Transform pedal;
        [SerializeField] private Transform cymbal;
        [SerializeField] private float tiltDegrees = 12f;
        [SerializeField] private float dropMeters = 0.025f;
        [SerializeField] private float easeRate = 25f;

        private float _amount;   // 0 = open, 1 = closed
        private float _target;
        private Quaternion _pedalBaseRotation = Quaternion.identity;
        private Vector3 _cymbalBasePosition;

        /// <summary>Sets the parts. Used by the editor scene builder.</summary>
        public void Configure(DrumPad newHiHat, Transform newPedal, Transform newCymbal)
        {
            hiHat = newHiHat;
            pedal = newPedal;
            cymbal = newCymbal;
        }

        private void Awake()
        {
            if (pedal != null) _pedalBaseRotation = pedal.localRotation;
            if (cymbal != null) _cymbalBasePosition = cymbal.localPosition;
        }

        private void OnEnable()
        {
            if (hiHat != null) hiHat.HiHatPedalChanged += OnPedalChanged;
        }

        private void OnDisable()
        {
            if (hiHat != null) hiHat.HiHatPedalChanged -= OnPedalChanged;
        }

        private void OnPedalChanged(bool closed)
        {
            _target = closed ? 1f : 0f;
        }

        private void Update()
        {
            if (Mathf.Approximately(_amount, _target)) return;

            _amount = ExpSmoothing.Step(_amount, _target, easeRate, Time.deltaTime);
            if (Mathf.Abs(_amount - _target) < 0.001f) _amount = _target;

            if (pedal != null) pedal.localRotation = _pedalBaseRotation * Quaternion.Euler(tiltDegrees * _amount, 0f, 0f);
            if (cymbal != null) cymbal.localPosition = _cymbalBasePosition + Vector3.down * (dropMeters * _amount);
        }
    }
}
