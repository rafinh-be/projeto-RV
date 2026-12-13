using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Raises the physics rate to match headset tracking (Quest runs at 72-120 Hz). The default 50 Hz makes
    /// held sticks trail the hand and speed readings jitter. Sets Time.fixedDeltaTime when the scene starts.
    /// </summary>
    public class PhysicsRate : MonoBehaviour
    {
        [SerializeField, Range(30f, 120f)] private float hertz = 90f;

        private void Awake()
        {
            Time.fixedDeltaTime = 1f / hertz;
        }
    }
}
