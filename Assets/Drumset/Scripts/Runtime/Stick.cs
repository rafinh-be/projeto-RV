using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// A drumstick: a light Rigidbody with a grab point (where the hand holds it) and a tip.
    /// It lies along its local +Z axis. If it falls out of the world or becomes invalid, or rests far
    /// from home after being dropped, it returns to its starting pose.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Stick : MonoBehaviour
    {
        [SerializeField] private Transform grabPoint;
        [SerializeField] private Transform tip;
        [SerializeField] private float maxDistanceFromHome = 10f;
        [SerializeField] private float recallRestSeconds = 2f;
        [SerializeField] private float recallMinDistance = 0.75f;

        private Rigidbody _body;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private Vector3 _tipLocal;
        private HitSource _hitSource;
        private StickRecall _recall;
        private Vector3 _lastTip;
        private bool _hasLastTip;

        private static int s_nextId;
        private int _id;

        /// <summary>Our own unique id. Unity's instance ids changed type in newer 6000.x versions.</summary>
        public int Id
        {
            get
            {
                if (_id == 0) _id = ++s_nextId;
                return _id;
            }
        }
        public Rigidbody Body => _body != null ? _body : GetComponent<Rigidbody>();
        public Transform GrabPoint => grabPoint != null ? grabPoint : transform;
        public Transform Tip => tip != null ? tip : transform;
        public HitSource HitSource => _hitSource;

        /// <summary>Set by the grabber while a hand holds this stick.</summary>
        public bool IsHeld { get; set; }

        /// <summary>How tightly the holding hand grips, 0 (loose) to 1 (full squeeze). Set by the grabber.</summary>
        public float GripAmount { get; set; }

        /// <summary>
        /// The tip's velocity over the previous physics step. It is updated at the start of each step, so
        /// during a collision callback it is the velocity from before the impact.
        /// </summary>
        public Vector3 TipVelocity { get; private set; }

        /// <summary>Sets the grab point and tip. Used by the editor scene builder.</summary>
        public void Configure(Transform newGrabPoint, Transform newTip)
        {
            grabPoint = newGrabPoint;
            tip = newTip;
        }

        /// <summary>Tip position from the physics pose (not the interpolated render pose).</summary>
        public Vector3 TipPosition()
        {
            return _body.position + _body.rotation * _tipLocal;
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            // Unity limits a body to 7 rad/s by default, which would clip a wrist rebound.
            _body.maxAngularVelocity = 50f;

            // A thin rod has a tiny inertia about its own axis, which makes joint drives jitter.
            // Give it an explicit, slightly fatter tensor (rod along local Z, about 0.4 m and 0.05 kg).
            _body.inertiaTensor = new Vector3(6.7e-4f, 6.7e-4f, 1e-4f);
            _body.inertiaTensorRotation = Quaternion.identity;

            _homePosition = transform.position;
            _homeRotation = transform.rotation;
            _tipLocal = transform.InverseTransformPoint(Tip.position);
            _recall = new StickRecall(recallRestSeconds, recallMinDistance);

            _hitSource = GetComponentInChildren<HitSource>();
            if (_hitSource != null) _hitSource.SetPositionSource(TipPosition);
        }

        private void FixedUpdate()
        {
            Vector3 tipNow = TipPosition();
            TipVelocity = _hasLastTip && Time.fixedDeltaTime > 0f ? (tipNow - _lastTip) / Time.fixedDeltaTime : Vector3.zero;
            _lastTip = tipNow;
            _hasLastTip = true;

            if (StickBounds.IsLost(_body.position, _homePosition, maxDistanceFromHome))
            {
                ReturnHome();
                return;
            }

            float distance = (_body.position - _homePosition).magnitude;
            if (_recall.Update(IsHeld, _body.linearVelocity.magnitude, distance, Time.fixedDeltaTime))
            {
                ReturnHome();
            }
        }

        private void ReturnHome()
        {
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.position = _homePosition;
            _body.rotation = _homeRotation;
            transform.SetPositionAndRotation(_homePosition, _homeRotation);
            _hasLastTip = false;
            if (_hitSource != null) _hitSource.ResetTracking();
        }
    }
}
