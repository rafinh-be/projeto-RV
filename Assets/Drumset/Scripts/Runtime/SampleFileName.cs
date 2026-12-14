using System.Globalization;
using System.IO;

namespace Drumset
{
    /// <summary>What kind of hit a sample file is for.</summary>
    public enum SampleVariant
    {
        Normal,
        Centre,
        Edge,
        Rim,
        Open,
        Chick
    }

    /// <summary>
    /// The naming convention for recorded samples: <c>variant_layer_take</c>, for example
    /// <c>normal_1_1.ogg</c> (softest layer, first take) or <c>rim_2_1.ogg</c>. Layers and takes start at 1.
    /// </summary>
    public static class SampleFileName
    {
        public static bool TryParse(string fileName, out SampleVariant variant, out int layer, out int take)
        {
            variant = SampleVariant.Normal;
            layer = 0;
            take = 0;
            if (string.IsNullOrEmpty(fileName)) return false;

            string[] parts = Path.GetFileNameWithoutExtension(fileName).Split('_');
            if (parts.Length != 3) return false;
            if (!TryVariant(parts[0], out variant)) return false;
            if (!TryCount(parts[1], out layer)) return false;
            if (!TryCount(parts[2], out take)) return false;
            return true;
        }

        private static bool TryVariant(string text, out SampleVariant variant)
        {
            switch (text.ToLowerInvariant())
            {
                case "normal": variant = SampleVariant.Normal; return true;
                case "centre": variant = SampleVariant.Centre; return true;
                case "edge": variant = SampleVariant.Edge; return true;
                case "rim": variant = SampleVariant.Rim; return true;
                case "open": variant = SampleVariant.Open; return true;
                case "chick": variant = SampleVariant.Chick; return true;
                default: variant = SampleVariant.Normal; return false;
            }
        }

        private static bool TryCount(string text, out int value)
        {
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value >= 1;
        }
    }
}
