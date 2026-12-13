using UnityEngine;
using UnityEngine.InputSystem;

namespace Drumset
{
    /// <summary>
    /// Maps buttons to the foot pedals. Kick: tap the right primary button (A) or the K key.
    /// Hi-hat: hold the left primary button (X) or the H key to close it, release to open.
    /// </summary>
    public class PedalInput : MonoBehaviour
    {
        [SerializeField] private DrumPad kickPad;
        [SerializeField] private DrumPad hiHatPad;
        [SerializeField, Range(0f, 1f)] private float kickStrength = 0.8f;

        private InputAction _kick;
        private InputAction _hiHat;

        /// <summary>Sets the pads. Used by the editor scene builder.</summary>
        public void Configure(DrumPad newKickPad, DrumPad newHiHatPad)
        {
            kickPad = newKickPad;
            hiHatPad = newHiHatPad;
        }

        private void OnEnable()
        {
            _kick = new InputAction("Kick", InputActionType.Button);
            _kick.AddBinding("<XRController>{RightHand}/primaryButton");
            _kick.AddBinding("<Keyboard>/k");
            _kick.performed += OnKick;
            _kick.Enable();

            _hiHat = new InputAction("HiHatPedal", InputActionType.Button);
            _hiHat.AddBinding("<XRController>{LeftHand}/primaryButton");
            _hiHat.AddBinding("<Keyboard>/h");
            _hiHat.performed += OnHiHatDown;
            _hiHat.canceled += OnHiHatUp;
            _hiHat.Enable();
        }

        private void OnDisable()
        {
            if (_kick != null)
            {
                _kick.performed -= OnKick;
                _kick.Disable();
                _kick.Dispose();
                _kick = null;
            }
            if (_hiHat != null)
            {
                _hiHat.performed -= OnHiHatDown;
                _hiHat.canceled -= OnHiHatUp;
                _hiHat.Disable();
                _hiHat.Dispose();
                _hiHat = null;
            }
            if (hiHatPad != null) hiHatPad.SetHiHatPedal(false);
        }

        private void OnKick(InputAction.CallbackContext context)
        {
            if (kickPad != null) kickPad.Hit(kickStrength);
        }

        private void OnHiHatDown(InputAction.CallbackContext context)
        {
            if (hiHatPad != null) hiHatPad.SetHiHatPedal(true);
        }

        private void OnHiHatUp(InputAction.CallbackContext context)
        {
            if (hiHatPad != null) hiHatPad.SetHiHatPedal(false);
        }
    }
}
