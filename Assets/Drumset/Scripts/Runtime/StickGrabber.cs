using UnityEngine;
using UnityEngine.InputSystem;

namespace Drumset
{
    /// <summary>
    /// Lets one hand pick up a Stick. The stick is held by a ConfigurableJoint to a kinematic anchor on
    /// the controller. Grip pressure sets the joint's angular spring and damper: a light squeeze lets the
    /// stick pivot and rebound in the hand, a full squeeze locks it to the wrist.
    /// </summary>
    public class StickGrabber : MonoBehaviour
    {
        private const float EngageThreshold = 0.3f;
        private const float ReleaseThreshold = 0.2f;
        private const float LockAmount = 0.95f;

        /// <summary>
        /// When set, replaces the real grip value for every hand. The debug keys use this because the
        /// simulator may report grip as on/off only.
        /// </summary>
        public static float? GripOverride { get; set; }

        private static readonly HoldRegistry Registry = new HoldRegistry();

        [SerializeField] private HandSide hand = HandSide.Right;
        [SerializeField] private Rigidbody anchor;
        [SerializeField] private float reach = 0.12f;
        [SerializeField] private LayerMask stickMask = ~0;

        [Header("Stiffness (starting values, tune in play mode)")]
        [SerializeField] private float looseSpring = 1f;
        [SerializeField] private float fullSpring = 100f;
        [SerializeField] private float looseDamper = 0.02f;
        [SerializeField] private float fullDamper = 0.75f;

        private readonly Collider[] _overlaps = new Collider[8];
        private readonly GripState _gripState = new GripState(EngageThreshold, ReleaseThreshold);
        private InputAction _gripAction;
        private Stick _heldStick;
        private ConfigurableJoint _joint;

        /// <summary>Last grip value read (real or overridden). Shown by the debug overlay.</summary>
        public float CurrentGrip { get; private set; }

        /// <summary>Sets hand, anchor and stick layers. Used by the editor scene builder.</summary>
        public void Configure(HandSide newHand, Rigidbody newAnchor, LayerMask newStickMask)
        {
            hand = newHand;
            anchor = newAnchor;
            stickMask = newStickMask;
        }

        private void OnEnable()
        {
            string path = hand == HandSide.Left
                ? "<XRController>{LeftHand}/grip"
                : "<XRController>{RightHand}/grip";
            _gripAction = new InputAction("Grip", InputActionType.Value, path, expectedControlType: "Axis");
            _gripAction.Enable();
        }

        private void OnDisable()
        {
            ReleaseStick();
            if (_gripAction != null)
            {
                _gripAction.Disable();
                _gripAction.Dispose();
                _gripAction = null;
            }
        }

        private void FixedUpdate()
        {
            if (anchor == null) return;

            // Drive the anchor with MovePosition/MoveRotation so it has real velocity. A kinematic body
            // moved through its transform teleports, and the joint would never feel the hand's motion.
            anchor.MovePosition(transform.position);
            anchor.MoveRotation(transform.rotation);

            float grip = GripOverride ?? _gripAction.ReadValue<float>();
            CurrentGrip = grip;

            bool wasHeld = _gripState.Held;
            bool isHeld = _gripState.Update(grip);

            if (isHeld && !wasHeld)
            {
                TryGrab();
            }
            else if (!isHeld && wasHeld)
            {
                ReleaseStick();
            }

            if (_heldStick != null && _joint == null)
            {
                // The joint was destroyed from outside; drop our claim.
                ReleaseStick();
            }
            else if (_joint != null)
            {
                ApplyStiffness(grip);
            }
        }

        private void TryGrab()
        {
            int count = Physics.OverlapSphereNonAlloc(
                anchor.position, reach, _overlaps, stickMask, QueryTriggerInteraction.Ignore);

            Stick best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Stick stick = _overlaps[i].GetComponentInParent<Stick>();
                if (stick == null || Registry.IsHeld(stick.Id)) continue;

                float distance = (stick.GrabPoint.position - anchor.position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    best = stick;
                    bestDistance = distance;
                }
            }

            if (best == null) return;
            if (!Registry.TryClaim(best.Id, (int)hand)) return;

            Attach(best);
        }

        private void Attach(Stick stick)
        {
            // Snap the stick so its grab point sits in the hand, keeping its current orientation.
            Vector3 offset = anchor.position - stick.GrabPoint.position;
            stick.transform.position += offset;
            stick.Body.position = stick.transform.position;

            ConfigurableJoint joint = stick.gameObject.AddComponent<ConfigurableJoint>();
            joint.connectedBody = anchor;
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = stick.transform.InverseTransformPoint(stick.GrabPoint.position);
            joint.connectedAnchor = Vector3.zero;
            joint.enablePreprocessing = false;

            joint.xMotion = ConfigurableJointMotion.Locked;
            joint.yMotion = ConfigurableJointMotion.Locked;
            joint.zMotion = ConfigurableJointMotion.Locked;
            joint.angularXMotion = ConfigurableJointMotion.Free;
            joint.angularYMotion = ConfigurableJointMotion.Free;
            joint.angularZMotion = ConfigurableJointMotion.Free;
            joint.rotationDriveMode = RotationDriveMode.Slerp;

            _joint = joint;
            _heldStick = stick;
            stick.IsHeld = true;
            if (stick.HitSource != null)
            {
                stick.HitSource.SetHand(hand); // haptics go to the holding hand
                stick.HitSource.ResetTracking(); // the snap above is a jump, not a swing
            }
            ApplyStiffness(CurrentGrip);
        }

        private void ApplyStiffness(float grip)
        {
            JointDrive drive = _joint.slerpDrive;
            drive.positionSpring = GripMath.Scale(grip, EngageThreshold, looseSpring, fullSpring);
            drive.positionDamper = GripMath.Scale(grip, EngageThreshold, looseDamper, fullDamper);
            drive.maximumForce = 1000f;
            _joint.slerpDrive = drive;

            // A full squeeze locks the stick to the wrist; anything lighter lets it pivot on the drive.
            ConfigurableJointMotion motion = GripMath.IsLocked(grip, EngageThreshold, LockAmount)
                ? ConfigurableJointMotion.Locked
                : ConfigurableJointMotion.Free;
            _joint.angularXMotion = motion;
            _joint.angularYMotion = motion;
            _joint.angularZMotion = motion;
        }

        private void ReleaseStick()
        {
            if (_joint != null)
            {
                Destroy(_joint);
                _joint = null;
            }
            if (_heldStick != null)
            {
                _heldStick.IsHeld = false;
                if (_heldStick.HitSource != null) _heldStick.HitSource.SetHand(HandSide.None);
                Registry.Release(_heldStick.Id, (int)hand);
                _heldStick = null;
            }
        }
    }
}
