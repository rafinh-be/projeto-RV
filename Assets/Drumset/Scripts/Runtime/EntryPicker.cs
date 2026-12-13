using System.Collections.Generic;

namespace Drumset
{
    /// <summary>
    /// Chooses which pad a tip just entered. A pad the tip was already inside last step is ignored,
    /// so lingering, moving inside a pad, or leaving it never counts as a new hit.
    /// </summary>
    public static class EntryPicker
    {
        /// <summary>
        /// Picks the candidate with the smallest distance whose id is not in insideLast.
        /// Returns false if there is none.
        /// </summary>
        public static bool TryPick(HashSet<int> insideLast, int[] ids, float[] distances, int count, out int id)
        {
            id = 0;
            bool found = false;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                if (insideLast.Contains(ids[i])) continue;
                if (!found || distances[i] < bestDistance)
                {
                    found = true;
                    id = ids[i];
                    bestDistance = distances[i];
                }
            }
            return found;
        }
    }
}
