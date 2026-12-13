using System.Collections.Generic;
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

        // Grip interactables (cymbals, the metronome weight) currently held by either hand.
        private static readonly HashSet<IGripInteractable> BusyInteractables = new HashSet<IGripInteractable>();

        private IHandHold _activeHold;
        private IGripInteractable _holdOwner;

        // The trigger grabs cymbals and the metronome weight too, so a hand that is holding a stick
        // (grip down) can still choke a cymbal while drumming.
        private InputAction _triggerAction;
        private readonly GripState _triggerState = new GripState(0.5f, 0.3f);
        private bool _triggerWasHeld;
        private IHandHold _triggerHold;
        private IGripInteractable _triggerOwner;

        [SerializeField] private HandSide hand = HandSide.Right;
        [SerializeField] private Rigidbody anchor;
        [SerializeField] private float reach = 0.12f;
        [Tooltip("Pressing grip pulls the nearest free stick within this distance into the hand. " +
                 "Makes sticks easy to pick up with the simulator's mouse-driven controllers. " +
                 "Set it equal to Reach for realistic grabbing only.")]
        [SerializeField] private float summonRange = 1.5f;
        [SerializeField] private LayerMask stickMask = ~0;

        [Header("Hold (starting values, tune in play mode)")]
        [Tooltip("How hard the hand pulls a held stick toward it. All three axes use the same values, so the joint's " +
                 "axis directions do not matter. A stiff spring (not a lock) lets a stick that a drum blocks " +
                 "lag behind the hand and rest on the surface instead of jittering.")]
        [SerializeField] private float linearSpring = 6000f;
        [SerializeField] private float linearDamper = 40f;
        [SerializeField] private float linearMaxForce = 80f;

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

        public HandSide Hand => hand;
        public bool IsHolding => _heldStick != null;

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

            string triggerPath = hand == HandSide.Left
                ? "<XRController>{LeftHand}/trigger"
                : "<XRController>{RightHand}/trigger";
            _triggerAction = new InputAction("Trigger", InputActionType.Value, triggerPath, expectedControlType: "Axis");
            _triggerAction.Enable();
        }

        private void OnDisable()
        {
            ReleaseStick();
            ReleaseHold();
            ReleaseTriggerHold();
            if (_triggerAction != null)
            {
                _triggerAction.Disable();
                _triggerAction.Dispose();
                _triggerAction = null;
            }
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

            float grip = GripOverride ?? PhoneHandInput.Grip(hand) ?? _gripAction.ReadValue<float>();
            CurrentGrip = grip;

            bool wasHeld = _gripState.Held;
            bool isHeld = _gripState.Update(grip);

            if (isHeld && !wasHeld)
            {
                // A hand on a cymbal or the metronome weight takes priority over pulling a stick in.
                if (!TryBeginInteractable()) TryGrab();
            }
            else if (!isHeld && wasHeld)
            {
                ReleaseStick();
                ReleaseHold();
            }

            if (_activeHold != null) _activeHold.Drag(anchor.position);

            UpdateTriggerHold();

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

        private void UpdateTriggerHold()
        {
            if (_triggerAction == null) return;

            bool pressed = _triggerState.Update(PhoneHandInput.Trigger(hand) ?? _triggerAction.ReadValue<float>());
            if (pressed && !_triggerWasHeld)
            {
                BeginTriggerHold();
            }
            else if (!pressed && _triggerWasHeld)
            {
                ReleaseTriggerHold();
            }
            _triggerWasHeld = pressed;

            if (_triggerHold != null) _triggerHold.Drag(anchor.position);
        }

        private void BeginTriggerHold()
        {
            if (_activeHold != null || _triggerHold != null) return;
            if (!GripInteractables.TryBegin(
                    hand, anchor.position, BusyInteractables, out IHandHold hold, out IGripInteractable owner))
            {
                return;
            }

            _triggerHold = hold;
            _triggerOwner = owner;
            BusyInteractables.Add(owner);
        }

        private void ReleaseTriggerHold()
        {
            if (_triggerHold == null) return;

            _triggerHold.Release();
            if (_triggerOwner != null) BusyInteractables.Remove(_triggerOwner);
            _triggerHold = null;
            _triggerOwner = null;
        }

        private bool TryBeginInteractable()
        {
            if (_heldStick != null) return false;
            if (!GripInteractables.TryBegin(
                    hand, anchor.position, BusyInteractables, out IHandHold hold, out IGripInteractable owner))
            {
                return false;
            }

            _activeHold = hold;
            _holdOwner = owner;
            BusyInteractables.Add(owner);
            return true;
        }

        private void ReleaseHold()
        {
            if (_activeHold == null) return;

            _activeHold.Release();
            if (_holdOwner != null) BusyInteractables.Remove(_holdOwner);
            _activeHold = null;
            _holdOwner = null;
        }

        private void TryGrab()
        {
            int count = Physics.OverlapSphereNonAlloc(
                anchor.position, Mathf.Max(reach, summonRange), _overlaps, stickMask, QueryTriggerInteraction.Ignore);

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
            stick.Body.linearVelocity = Vector3.zero;
            stick.Body.angularVelocity = Vector3.zero;

            ConfigurableJoint joint = stick.gameObject.AddComponent<ConfigurableJoint>();
            joint.connectedBody = anchor;
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = stick.transform.InverseTransformPoint(stick.GrabPoint.position);
            joint.connectedAnchor = Vector3.zero;
            joint.enablePreprocessing = false;

            joint.xMotion = ConfigurableJointMotion.Free;
            joint.yMotion = ConfigurableJointMotion.Free;
            joint.zMotion = ConfigurableJointMotion.Free;
            var linearDrive = new JointDrive
            {
                positionSpring = linearSpring,
                positionDamper = linearDamper,
                maximumForce = linearMaxForce
            };
            joint.xDrive = linearDrive;
            joint.yDrive = linearDrive;
            joint.zDrive = linearDrive;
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
            if (_heldStick != null) _heldStick.GripAmount = GripMath.Amount(grip, EngageThreshold);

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
                _heldStick.GripAmount = 0f;
                if (_heldStick.HitSource != null) _heldStick.HitSource.SetHand(HandSide.None);
                Registry.Release(_heldStick.Id, (int)hand);
                _heldStick = null;
            }
        }
    }
}
