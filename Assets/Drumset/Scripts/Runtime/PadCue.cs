using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// The rings on one drum that close in on its strike point before a note is due. Each ring is a flat
    /// object in its own XZ plane; this scales it from 2.2 times its normal size down to 1.0 at the target.
    /// </summary>
    public class PadCue : MonoBehaviour
    {
        [SerializeField] private Transform[] rings = new Transform[0];

        private Vector3[] _baseScales = new Vector3[0];

        /// <summary>Sets the rings. Used by the editor scene builder.</summary>
        public void Configure(Transform[] newRings)
        {
            rings = newRings ?? new Transform[0];
            CacheScales();
            Hide();
        }

        private void Awake()
        {
            CacheScales();
            Hide();
        }

        /// <summary>
        /// Shows one ring per upcoming target (the first count entries of upcoming, indices into targets) at the
        /// size that matches how close its note is, and hides the other rings.
        /// </summary>
        public void Refresh(PlayTarget[] targets, int[] upcoming, int count, double beat, float leadBeats)
        {
            for (int i = 0; i < rings.Length; i++)
            {
                Transform ring = rings[i];
                if (ring == null) continue;

                if (i >= count)
                {
                    SetActive(ring, false);
                    continue;
                }

                double progress = PlayAlongCue.Progress(targets[upcoming[i]].Beat, beat, leadBeats);
                float scale = PlayAlongCue.RingScale(progress);
                Vector3 baseScale = _baseScales[i];
                ring.localScale = new Vector3(baseScale.x * scale, baseScale.y, baseScale.z * scale);
                SetActive(ring, true);
            }
        }

        /// <summary>Hides every ring.</summary>
        public void Hide()
        {
            foreach (Transform ring in rings)
            {
                if (ring != null) SetActive(ring, false);
            }
        }

        private void CacheScales()
        {
            _baseScales = new Vector3[rings.Length];
            for (int i = 0; i < rings.Length; i++)
            {
                _baseScales[i] = rings[i] != null ? rings[i].localScale : Vector3.one;
            }
        }

        private static void SetActive(Transform ring, bool active)
        {
            if (ring.gameObject.activeSelf != active) ring.gameObject.SetActive(active);
        }
    }
}
