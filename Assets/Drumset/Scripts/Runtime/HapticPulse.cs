using UnityEngine;
using UnityEngine.XR;

namespace Drumset
{
    /// <summary>Sends a short haptic buzz to a controller. Does nothing if no device or no haptics.</summary>
    public static class HapticPulse
    {
        public static void Send(HandSide hand, float amplitude, float duration)
        {
            if (hand == HandSide.None) return;

            XRNode node = hand == HandSide.Left ? XRNode.LeftHand : XRNode.RightHand;
            UnityEngine.XR.InputDevice device = InputDevices.GetDeviceAtXRNode(node);
            if (!device.isValid) return;

            if (device.TryGetHapticCapabilities(out HapticCapabilities capabilities) && capabilities.supportsImpulse)
            {
                device.SendHapticImpulse(0u, Mathf.Clamp01(amplitude), duration);
            }
        }
    }
}
