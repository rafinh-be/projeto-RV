using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Makes a held stick bounce back up after it hits a drum, like a wrist rebound. The rebound is a
    /// rotation about the grip point, so a loose grip (the stick can pivot) rebounds strongly and a
    /// firm grip (the stick is locked to the wrist) gives a dead stroke.
    /// </summary>
    [RequireComponent(typeof(Stick))]
    public class StickRebound : MonoBehaviour
    {
        [Tooltip("Multiplies the rebound. Raise it for livelier sticks, lower it for deader ones.")]
        [SerializeField] private float strengthMultiplier = 1f;
        [SerializeField] private float cooldown = 0.03f;

        private Stick _stick;
        private float _lastRebound = -10f;

        private void Awake()
        {
            _stick = GetComponent<Stick>();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!_stick.IsHeld) return;
            if (collision.collider.GetComponentInParent<DrumPad>() == null) return;
            if (Time.time - _lastRebound < cooldown) return;

            // Use the tip's velocity from before the impact, and a normal that opposes it.
            Vector3 incoming = _stick.TipVelocity;
            Vector3 normal = collision.GetContact(0).normal;
            if (Vector3.Dot(normal, incoming) > 0f) normal = -normal;

            float normalSpeed = -Vector3.Dot(incoming, normal);
            float restitution = ReboundMath.Restitution(_stick.GripAmount);
            float tipSpeed = ReboundMath.TipSpeed(normalSpeed, restitution) * strengthMultiplier;
            if (tipSpeed <= 0f) return;

            Vector3 lever = _stick.Tip.position - _stick.GrabPoint.position;
            Vector3 kick = ReboundMath.AngularKick(lever, normal, tipSpeed);
            _stick.Body.AddTorque(kick, ForceMode.VelocityChange);

            // AddTorque turns the stick about its centre of mass. Move the centre of mass too, so the
            // stick turns about the grip and the tip really gets the intended speed.
            Vector3 gripToCenter = _stick.Body.worldCenterOfMass - _stick.GrabPoint.position;
            _stick.Body.AddForce(ReboundMath.PivotLinearKick(kick, gripToCenter), ForceMode.VelocityChange);
            _lastRebound = Time.time;
        }
    }
}
