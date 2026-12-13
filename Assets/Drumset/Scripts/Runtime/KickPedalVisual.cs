using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Animates the kick pedal: on every kick hit (from the foot button or the demo) the beater swings into
    /// the drum's head and back, and the pedal board dips at the toe.
    /// </summary>
    public class KickPedalVisual : MonoBehaviour
    {
        private const float StrokeSeconds = 0.2f;

        [SerializeField] private DrumPad kick;
        [SerializeField] private Transform beaterPivot;
        [SerializeField] private Transform boardPivot;
        [SerializeField] private float beaterDegrees = 40f;
        [SerializeField] private float boardFactor = 0.4f;

        private Quaternion _beaterBase = Quaternion.identity;
        private Quaternion _boardBase = Quaternion.identity;
        private float _struckAt;
        private bool _animating;

        /// <summary>Sets the parts. Used by the editor scene builder.</summary>
        public void Configure(DrumPad newKick, Transform newBeaterPivot, Transform newBoardPivot)
        {
            kick = newKick;
            beaterPivot = newBeaterPivot;
            boardPivot = newBoardPivot;
        }

        private void Awake()
        {
            if (beaterPivot != null) _beaterBase = beaterPivot.localRotation;
            if (boardPivot != null) _boardBase = boardPivot.localRotation;
        }

        private void OnEnable()
        {
            if (kick != null) kick.Struck += OnStruck;
        }

        private void OnDisable()
        {
            if (kick != null) kick.Struck -= OnStruck;
            _animating = false;
            Apply(0f);
        }

        private void OnStruck(float strength)
        {
            _struckAt = Time.time;
            _animating = true;
        }

        private void Update()
        {
            if (!_animating) return;

            float elapsed = Time.time - _struckAt;
            if (elapsed >= StrokeSeconds)
            {
                _animating = false;
                Apply(0f);
                return;
            }
            Apply(BeaterMotion.Angle(elapsed, beaterDegrees));
        }

        // A positive rotation about X swings the beater toward the kick (+Z) and dips the board's toe.
        private void Apply(float angle)
        {
            if (beaterPivot != null) beaterPivot.localRotation = _beaterBase * Quaternion.Euler(angle, 0f, 0f);
            if (boardPivot != null) boardPivot.localRotation = _boardBase * Quaternion.Euler(angle * boardFactor, 0f, 0f);
        }
    }
}
