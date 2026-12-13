using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Detects drum hits for one tip (stick tip, controller or fingertip). Each step it sweeps a sphere
    /// from the previous tip position to the current one, so a fast swing cannot pass through a pad between
    /// samples. A hit fires when the tip ENTERS a pad (it was not inside that pad last step) at or above
    /// the minimum speed. Lingering or moving inside a pad, or leaving it, never fires.
    /// </summary>
    public class HitSource : MonoBehaviour
    {
        private const int MaxCandidates = 16;

        [SerializeField] private Transform tip;
        [SerializeField] private float radius = 0.02f;
        [SerializeField] private float minSpeed = 0.3f;
        [SerializeField] private float maxSpeed = 4f;
        [SerializeField] private LayerMask padMask = ~0;
        [SerializeField] private HandSide hand = HandSide.None;
        [SerializeField] private float cooldown = 0.08f;
        [Tooltip("A drum only sounds when the tip enters it moving within this many degrees of straight down.")]
        [SerializeField, Range(10f, 90f)] private float maxDownAngle = 60f;
        [Tooltip("Sample in LateUpdate using frame time. Use for tips moved by tracking (controllers, hands). " +
                 "Leave off for physics bodies such as sticks, which are sampled each physics step.")]
        [SerializeField] private bool sampleEachFrame;

        private readonly RaycastHit[] _castHits = new RaycastHit[8];
        private readonly Collider[] _overlaps = new Collider[8];
        private readonly int[] _candidateIds = new int[MaxCandidates];
        private readonly float[] _candidateDistances = new float[MaxCandidates];
        private readonly Dictionary<int, IHittable> _padById = new Dictionary<int, IHittable>();
        private DrumsetSettings _settings;
        private HashSet<int> _insideLast = new HashSet<int>();
        private HashSet<int> _insideNow = new HashSet<int>();
        private int _candidateCount;
        private CooldownGate _gate;
        private Func<Vector3> _positionSource;
        private Vector3 _lastPosition;
        private bool _hasLast;

        /// <summary>Sets the tracked tip and options. Used by the editor scene builder.</summary>
        public void Configure(Transform newTip, float newRadius, LayerMask newPadMask, HandSide newHand)
        {
            tip = newTip;
            radius = newRadius;
            padMask = newPadMask;
            hand = newHand;
        }

        /// <summary>Changes which controller gets haptics, for example when a stick is picked up or dropped.</summary>
        public void SetHand(HandSide newHand)
        {
            hand = newHand;
        }

        /// <summary>True: sample in LateUpdate with frame time (tracked tips). False: each physics step.</summary>
        public void SetSampleEachFrame(bool value)
        {
            sampleEachFrame = value;
        }

        /// <summary>Overrides where the tip position comes from (for example the physics pose of a Rigidbody).</summary>
        public void SetPositionSource(Func<Vector3> source)
        {
            _positionSource = source;
        }

        /// <summary>Forget the last position, for example after the tracked object was teleported.</summary>
        public void ResetTracking()
        {
            _hasLast = false;
            _insideLast.Clear();
        }

        private void Awake()
        {
            if (tip == null) tip = transform;
            _gate = new CooldownGate(cooldown);
            _settings = FindFirstObjectByType<DrumsetSettings>();
        }

        private void FixedUpdate()
        {
            if (!sampleEachFrame) Step(Time.fixedDeltaTime);
        }

        private void LateUpdate()
        {
            if (sampleEachFrame) Step(Time.deltaTime);
        }

        private void Step(float dt)
        {
            Vector3 now = _positionSource != null ? _positionSource() : tip.position;
            CollectInside(now);

            if (!_hasLast)
            {
                _lastPosition = now;
                _hasLast = true;
                SwapInside();
                return;
            }

            float speed = HitMath.Speed(_lastPosition, now, dt);
            if (_settings != null) speed *= _settings.HitSensitivity;
            float strength = HitMath.Strength(speed, minSpeed, maxSpeed);
            if (strength > 0f)
            {
                TryHit(_lastPosition, now, strength);
            }

            SwapInside();
            _lastPosition = now;
        }

        private void TryHit(Vector3 from, Vector3 to, float strength)
        {
            _candidateCount = 0;

            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance > 1e-5f)
            {
                int count = Physics.SphereCastNonAlloc(
                    from, radius, delta / distance, _castHits, distance, padMask, QueryTriggerInteraction.Collide);
                for (int i = 0; i < count; i++)
                {
                    IHittable pad = _castHits[i].collider.GetComponentInParent<IHittable>();
                    if (pad == null) continue;

                    int id = pad.Id;
                    _padById[id] = pad;
                    AddCandidate(id, _castHits[i].distance);
                }
            }

            // A pad overlapped at the end position but missed by the sweep (very short step) still counts
            // as an entry, ranked after any pad the sweep actually reached.
            foreach (int id in _insideNow)
            {
                AddCandidate(id, float.MaxValue);
            }

            if (!EntryPicker.TryPick(_insideLast, _candidateIds, _candidateDistances, _candidateCount, out int picked)) return;
            if (!_padById.TryGetValue(picked, out IHittable hitPad)) return;

            // Only a downward strike plays a drum. A rejected entry must not use up the cooldown.
            if (hitPad.RequiresDownStrike && !HitDirection.IsDownward(from, to, maxDownAngle)) return;
            if (!_gate.TryPass(picked, Time.time)) return;

            hitPad.Hit(strength, to);
            HapticPulse.Send(hand, strength, 0.05f);
        }

        private void AddCandidate(int id, float distance)
        {
            if (_candidateCount >= MaxCandidates) return;
            _candidateIds[_candidateCount] = id;
            _candidateDistances[_candidateCount] = distance;
            _candidateCount++;
        }

        private void CollectInside(Vector3 position)
        {
            _insideNow.Clear();
            _padById.Clear();

            int count = Physics.OverlapSphereNonAlloc(position, radius, _overlaps, padMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                IHittable pad = _overlaps[i].GetComponentInParent<IHittable>();
                if (pad == null) continue;

                int id = pad.Id;
                _padById[id] = pad;
                _insideNow.Add(id);
            }
        }

        private void SwapInside()
        {
            HashSet<int> previous = _insideLast;
            _insideLast = _insideNow;
            _insideNow = previous;
        }
    }
}
