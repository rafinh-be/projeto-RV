using System;
using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// One pose-and-buttons message from the phone page, parsed from its JSON text. The pose is exactly as
    /// WebXR reports it (right-handed, +Y up, -Z forward); PhonePoseMath converts it for Unity.
    /// </summary>
    [Serializable]
    public class PhoneMessage
    {
        // Field names are the JSON keys the page sends.
        [SerializeField] private string s;
        [SerializeField] private string hand;
        [SerializeField] private float[] p;
        [SerializeField] private float[] q;
        [SerializeField] private float grip;
        [SerializeField] private float trigger;
        [SerializeField] private int pedal;
        [SerializeField] private int track;
        [SerializeField] private int cal;

        private const float MinQuaternionLength = 1e-6f;

        /// <summary>Random id per page load. A new id means a new AR session and a new origin.</summary>
        public string Session => s;

        public HandSide Side => hand == "left" ? HandSide.Left : hand == "right" ? HandSide.Right : HandSide.None;

        public Vector3 WebXrPosition => new Vector3(p[0], p[1], p[2]);

        public Quaternion WebXrRotation
        {
            get
            {
                var raw = new Quaternion(q[0], q[1], q[2], q[3]);
                float length = Mathf.Sqrt(raw.x * raw.x + raw.y * raw.y + raw.z * raw.z + raw.w * raw.w);
                return new Quaternion(raw.x / length, raw.y / length, raw.z / length, raw.w / length);
            }
        }

        public float Grip => Clamp01(grip);
        public float Trigger => Clamp01(trigger);
        public bool Pedal => pedal != 0;
        public bool Tracking => track != 0;

        /// <summary>Counts presses of the page's Set origin button. Sent on every message.</summary>
        public int CalibrateCount => cal;

        /// <summary>Parses and validates a message. False for anything the controller must not act on.</summary>
        public static bool TryParse(string json, out PhoneMessage message)
        {
            message = null;
            if (string.IsNullOrEmpty(json)) return false;

            PhoneMessage parsed;
            try
            {
                parsed = JsonUtility.FromJson<PhoneMessage>(json);
            }
            catch (ArgumentException)
            {
                return false;
            }

            if (parsed == null) return false;
            if (string.IsNullOrEmpty(parsed.s)) return false;
            if (parsed.Side == HandSide.None) return false;
            if (parsed.p == null || parsed.p.Length != 3) return false;
            if (parsed.q == null || parsed.q.Length != 4) return false;
            if (!AllFinite(parsed.p) || !AllFinite(parsed.q)) return false;

            float lengthSquared = parsed.q[0] * parsed.q[0] + parsed.q[1] * parsed.q[1]
                + parsed.q[2] * parsed.q[2] + parsed.q[3] * parsed.q[3];
            if (lengthSquared < MinQuaternionLength * MinQuaternionLength) return false;

            message = parsed;
            return true;
        }

        /// <summary>
        /// Finds the hand in raw message text without parsing it. Network threads use this because
        /// JsonUtility only works on the main thread. The page writes compact JSON, so the text is exact.
        /// </summary>
        public static HandSide PeekHand(string rawJson)
        {
            if (rawJson == null) return HandSide.None;
            if (rawJson.Contains("\"hand\":\"left\"")) return HandSide.Left;
            if (rawJson.Contains("\"hand\":\"right\"")) return HandSide.Right;
            return HandSide.None;
        }

        private static float Clamp01(float value)
        {
            if (float.IsNaN(value)) return 0f;
            return Mathf.Clamp01(value);
        }

        private static bool AllFinite(float[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (float.IsNaN(values[i]) || float.IsInfinity(values[i])) return false;
            }
            return true;
        }
    }
}
