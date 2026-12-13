using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Motion of a struck cymbal: it spins about its vertical axis and keeps that momentum (slowing
    /// gradually), and it wiggles, tilting like a damped spring. Pure math; DrumPad applies the angles.
    /// </summary>
    public sealed class CymbalMotion
    {
        /// <summary>Spin speed added by a full-strength hit, degrees per second.</summary>
        public const float SpinImpulse = 540f;

        /// <summary>Spin speed limit, degrees per second.</summary>
        public const float MaxSpinSpeed = 1080f;

        /// <summary>Tilt speed added by a full-strength hit, degrees per second.</summary>
        public const float TiltImpulse = 300f;

        private const float SubStep = 1f / 120f;
        private const float SameDirectionSpeed = 20f;

        private readonly float _spinDrag;
        private readonly float _springK;
        private readonly float _springC;
        private readonly float _maxTilt;

        private float _spinVelocity;
        private float _tiltX;
        private float _tiltZ;
        private float _tiltVelocityX;
        private float _tiltVelocityZ;

        /// <summary>Spin angle in degrees, wrapped to 0..360.</summary>
        public float SpinDegrees { get; private set; }

        public float SpinVelocity => _spinVelocity;

        /// <summary>Tilt about the X axis in degrees.</summary>
        public float TiltX => _tiltX;

        /// <summary>Tilt about the Z axis in degrees.</summary>
        public float TiltZ => _tiltZ;

        /// <summary>True while anything is still moving noticeably.</summary>
        public bool IsActive =>
            Mathf.Abs(_spinVelocity) > 1f ||
            Mathf.Abs(_tiltX) > 0.05f || Mathf.Abs(_tiltZ) > 0.05f ||
            Mathf.Abs(_tiltVelocityX) > 0.5f || Mathf.Abs(_tiltVelocityZ) > 0.5f;

        /// <param name="spinDrag">Per-second slowdown of the spin. Lower keeps spinning longer.</param>
        /// <param name="wiggleHertz">How fast the tilt wobbles.</param>
        /// <param name="wiggleDamping">0 never settles, 1 settles with no wobble. Small values wobble longer.</param>
        /// <param name="maxTilt">Largest tilt in degrees.</param>
        public CymbalMotion(float spinDrag = 0.7f, float wiggleHertz = 6f, float wiggleDamping = 0.12f, float maxTilt = 15f)
        {
            float omega = 2f * Mathf.PI * wiggleHertz;
            _spinDrag = spinDrag;
            _springK = omega * omega;
            _springC = 2f * wiggleDamping * omega;
            _maxTilt = maxTilt;
        }

        /// <summary>
        /// Adds a hit. The spin keeps its current direction if already spinning, otherwise it follows
        /// randomSpinSign. wiggleDirectionRadians picks which way the cymbal tilts first.
        /// </summary>
        public void Hit(float strength, float wiggleDirectionRadians, float randomSpinSign)
        {
            if (!(strength > 0f)) return;
            strength = Mathf.Min(strength, 1f);

            float sign = Mathf.Abs(_spinVelocity) > SameDirectionSpeed
                ? Mathf.Sign(_spinVelocity)
                : (randomSpinSign >= 0f ? 1f : -1f);
            _spinVelocity = Mathf.Clamp(_spinVelocity + sign * strength * SpinImpulse, -MaxSpinSpeed, MaxSpinSpeed);

            _tiltVelocityX += Mathf.Cos(wiggleDirectionRadians) * strength * TiltImpulse;
            _tiltVelocityZ += Mathf.Sin(wiggleDirectionRadians) * strength * TiltImpulse;
        }

        /// <summary>Advances the motion. Ignores zero, negative and NaN time steps.</summary>
        public void Step(float dt)
        {
            if (!(dt > 0f)) return;
            dt = Mathf.Min(dt, 0.1f);

            while (dt > 0f)
            {
                float h = Mathf.Min(dt, SubStep);
                Integrate(h);
                dt -= h;
            }
        }

        /// <summary>Kills the spin and wiggle at once, for example when the hi-hat closes.</summary>
        public void Stop()
        {
            _spinVelocity = 0f;
            _tiltVelocityX = 0f;
            _tiltVelocityZ = 0f;
            _tiltX = 0f;
            _tiltZ = 0f;
        }

        private void Integrate(float h)
        {
            SpinDegrees = Mathf.Repeat(SpinDegrees + _spinVelocity * h, 360f);
            _spinVelocity *= Mathf.Exp(-_spinDrag * h);

            _tiltVelocityX += (-_springK * _tiltX - _springC * _tiltVelocityX) * h;
            _tiltVelocityZ += (-_springK * _tiltZ - _springC * _tiltVelocityZ) * h;
            _tiltX = Mathf.Clamp(_tiltX + _tiltVelocityX * h, -_maxTilt, _maxTilt);
            _tiltZ = Mathf.Clamp(_tiltZ + _tiltVelocityZ * h, -_maxTilt, _maxTilt);
        }
    }
}
