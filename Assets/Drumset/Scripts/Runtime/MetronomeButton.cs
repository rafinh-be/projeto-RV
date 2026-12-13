using UnityEngine;

namespace Drumset
{
    /// <summary>The metronome's base. Hitting it with a stick tip, controller or fingertip starts or stops the metronome.</summary>
    public class MetronomeButton : MonoBehaviour, IHittable
    {
        private const float CooldownSeconds = 0.3f;

        [SerializeField] private Metronome metronome;

        private int _id;
        private float _lastToggle = -10f;

        public int Id
        {
            get
            {
                if (_id == 0) _id = HittableIds.Next();
                return _id;
            }
        }

        /// <summary>Sets the metronome. Used by the editor scene builder.</summary>
        public void Configure(Metronome newMetronome)
        {
            metronome = newMetronome;
        }

        /// <summary>The button reacts to a hit from any direction.</summary>
        public bool RequiresDownStrike => false;

        public void Hit(float strength, Vector3 worldPoint)
        {
            if (metronome == null) return;
            if (Time.unscaledTime - _lastToggle < CooldownSeconds) return;

            _lastToggle = Time.unscaledTime;
            metronome.Toggle();
        }
    }
}
