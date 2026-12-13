using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// The metronome's sliding weight. Pressing grip with a hand next to it grabs it, and while grip is
    /// held the hand's position along the arm sets the tempo: higher is slower.
    /// </summary>
    public class MetronomeWeight : MonoBehaviour, IGripInteractable
    {
        [SerializeField] private Transform armBottom;
        [SerializeField] private Transform armTop;
        [SerializeField] private DrumsetSettings settings;
        [SerializeField] private float reach = 0.12f;

        private WeightHold _hold;
        private Metronome _metronome;

        /// <summary>The metronome to hold still while the weight is dragged. Used by the editor scene builder.</summary>
        public void SetMetronome(Metronome metronome)
        {
            _metronome = metronome;
        }

        /// <summary>Sets the arm ends. Used by the editor scene builder.</summary>
        public void Configure(Transform newArmBottom, Transform newArmTop, DrumsetSettings newSettings)
        {
            armBottom = newArmBottom;
            armTop = newArmTop;
            settings = newSettings;
        }

        private void Awake()
        {
            if (settings == null) settings = FindFirstObjectByType<DrumsetSettings>();
        }

        private void OnEnable()
        {
            GripInteractables.Register(this);
        }

        private void OnDisable()
        {
            GripInteractables.Unregister(this);
            LetGo();
        }

        public bool TryBegin(HandSide hand, Vector3 handPosition, out IHandHold hold)
        {
            hold = null;
            if (settings == null || armBottom == null || armTop == null) return false;
            if ((transform.position - handPosition).sqrMagnitude > reach * reach) return false;

            if (_hold == null) _hold = new WeightHold(this);
            hold = _hold;

            // A swinging arm would make the hand's position along it wobble, and the tempo with it.
            if (_metronome != null) _metronome.PendulumHeld = true;
            return true;
        }

        private void LetGo()
        {
            if (_metronome != null) _metronome.PendulumHeld = false;
        }

        private void SetTempoFromHand(Vector3 handPosition)
        {
            float t = BpmMath.ProjectOnSegment(handPosition, armBottom.position, armTop.position);
            settings.MetronomeBpm = BpmMath.BpmForWeight(t);
        }

        private sealed class WeightHold : IHandHold
        {
            private readonly MetronomeWeight _owner;

            public WeightHold(MetronomeWeight owner)
            {
                _owner = owner;
            }

            public void Drag(Vector3 handPosition)
            {
                _owner.SetTempoFromHand(handPosition);
            }

            public void Release()
            {
                _owner.LetGo();
            }
        }
    }
}
