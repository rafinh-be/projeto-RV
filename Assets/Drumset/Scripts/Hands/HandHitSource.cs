using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace Drumset
{
    /// <summary>
    /// Optional: moves a tip transform to the tracked index fingertip so a HitSource on the same object
    /// can play drums with bare hands. Does nothing when no hand subsystem or the hand is not tracked.
    /// Written for headset hand tracking; not verifiable in the simulator.
    /// </summary>
    [RequireComponent(typeof(HitSource))]
    public class HandHitSource : MonoBehaviour
    {
        private static readonly List<XRHandSubsystem> Subsystems = new List<XRHandSubsystem>();

        [SerializeField] private HandSide hand = HandSide.Right;
        [SerializeField] private Transform tip;
        [Tooltip("The transform hand poses are relative to, usually the camera offset under the XR Origin.")]
        [SerializeField] private Transform trackingSpace;

        private XRHandSubsystem _subsystem;
        private HitSource _hitSource;
        private bool _wasTracked;

        /// <summary>Sets hand, tip and tracking space. Used by the editor scene builder.</summary>
        public void Configure(HandSide newHand, Transform newTip, Transform newTrackingSpace)
        {
            hand = newHand;
            tip = newTip;
            trackingSpace = newTrackingSpace;
        }

        private void Awake()
        {
            _hitSource = GetComponent<HitSource>();
        }

        private void Update()
        {
            if (tip == null) return;

            if (_subsystem == null || !_subsystem.running)
            {
                SubsystemManager.GetSubsystems(Subsystems);
                _subsystem = Subsystems.Count > 0 ? Subsystems[0] : null;
                if (_subsystem == null) return;
            }

            XRHand xrHand = hand == HandSide.Left ? _subsystem.leftHand : _subsystem.rightHand;
            if (!xrHand.isTracked)
            {
                _wasTracked = false;
                return;
            }

            XRHandJoint joint = xrHand.GetJoint(XRHandJointID.IndexTip);
            if (!joint.TryGetPose(out Pose pose)) return;

            Transform space = trackingSpace != null ? trackingSpace : transform.parent;
            tip.position = space != null ? space.TransformPoint(pose.position) : pose.position;

            if (!_wasTracked)
            {
                _hitSource.ResetTracking(); // avoid a fake fast "swing" from the stale position
                _wasTracked = true;
            }
        }
    }
}
