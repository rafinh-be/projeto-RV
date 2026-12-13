using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Maps a phone's pose to a hand pose. At calibration the phone's current pose is remembered as the
    /// origin and the hand's rest pose is the target. Later phone motion is applied relative to that:
    /// moves are rotated so the phone's heading at calibration becomes the rig's +Z, and rotations are
    /// applied around the rest orientation as if the stick were attached to the phone. All poses are in
    /// Unity axes (see PhonePoseMath).
    /// </summary>
    public readonly struct PhoneCalibration
    {
        // A phone pointing within 30 degrees of straight up or down has no usable heading.
        private const float MaxForwardY = 0.8660254f;

        private readonly Vector3 _originPosition;
        private readonly Quaternion _originRotation;
        private readonly Vector3 _restPosition;
        private readonly Quaternion _restRotation;
        private readonly Quaternion _toRig;
        private readonly float _scale;

        private PhoneCalibration(
            Vector3 originPosition,
            Quaternion originRotation,
            Vector3 restPosition,
            Quaternion restRotation,
            Quaternion toRig,
            float scale)
        {
            _originPosition = originPosition;
            _originRotation = originRotation;
            _restPosition = restPosition;
            _restRotation = restRotation;
            _toRig = toRig;
            _scale = scale;
        }

        public static bool TryCreate(
            Vector3 phonePosition,
            Quaternion phoneRotation,
            Vector3 restPosition,
            Quaternion restRotation,
            float positionScale,
            out PhoneCalibration calibration)
        {
            calibration = default;

            if (float.IsNaN(positionScale) || float.IsInfinity(positionScale) || positionScale <= 0f) return false;
            if (!IsFinite(phonePosition) || !IsFinite(restPosition)) return false;
            if (!IsFinite(phoneRotation) || !IsFinite(restRotation)) return false;

            Vector3 forward = phoneRotation * Vector3.forward;
            if (Mathf.Abs(forward.y) > MaxForwardY) return false;

            float heading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            Quaternion toRig = Quaternion.Inverse(Quaternion.AngleAxis(heading, Vector3.up));

            calibration = new PhoneCalibration(
                phonePosition, phoneRotation, restPosition, restRotation, toRig, positionScale);
            return true;
        }

        public void Apply(Vector3 phonePosition, Quaternion phoneRotation, out Vector3 position, out Quaternion rotation)
        {
            position = _restPosition + _scale * (_toRig * (phonePosition - _originPosition));

            Quaternion delta = phoneRotation * Quaternion.Inverse(_originRotation);
            rotation = Quaternion.Normalize(_toRig * delta * Quaternion.Inverse(_toRig) * _restRotation);
        }

        private static bool IsFinite(Vector3 v)
        {
            return IsFinite(v.x) && IsFinite(v.y) && IsFinite(v.z);
        }

        private static bool IsFinite(Quaternion q)
        {
            return IsFinite(q.x) && IsFinite(q.y) && IsFinite(q.z) && IsFinite(q.w);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
