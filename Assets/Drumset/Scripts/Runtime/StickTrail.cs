using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Draws a fading trail behind a stick tip, only while it moves fast. Follows
    /// DrumsetSettings.TrailsEnabled.
    /// </summary>
    public class StickTrail : MonoBehaviour
    {
        private const float TeleportSpeed = 15f;

        [SerializeField] private TrailRenderer trail;
        [SerializeField] private Transform tip;
        [SerializeField] private float minSpeed = 0.8f;
        [SerializeField] private DrumsetSettings settings;

        private Vector3 _lastPosition;
        private bool _hasLast;
        private bool _wasActive;

        /// <summary>Sets the trail and tip. Used by the editor scene builder.</summary>
        public void Configure(TrailRenderer newTrail, Transform newTip)
        {
            trail = newTrail;
            tip = newTip;
        }

        private void Awake()
        {
            if (settings == null) settings = FindFirstObjectByType<DrumsetSettings>();
            if (tip == null && trail != null) tip = trail.transform;
        }

        private void OnEnable()
        {
            _hasLast = false;
            if (trail != null)
            {
                trail.emitting = false;
                trail.Clear();
            }
        }

        private void Update()
        {
            if (trail == null || tip == null) return;

            bool allowed = settings == null || settings.TrailsEnabled;
            if (!allowed)
            {
                if (_wasActive)
                {
                    trail.emitting = false;
                    trail.Clear();
                    _wasActive = false;
                }
                _hasLast = false;
                return;
            }

            Vector3 now = tip.position;
            float speed = 0f;
            if (_hasLast && Time.deltaTime > 0f) speed = (now - _lastPosition).magnitude / Time.deltaTime;
            _lastPosition = now;
            _hasLast = true;

            if (speed > TeleportSpeed)
            {
                // A jump (the stick was snapped into a hand or placed), not a swing: no streak.
                trail.emitting = false;
                trail.Clear();
                return;
            }

            bool shouldEmit = speed >= minSpeed;
            if (trail.emitting != shouldEmit) trail.emitting = shouldEmit;
            _wasActive = true;
        }
    }
}
