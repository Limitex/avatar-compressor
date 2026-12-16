using UnityEngine;

namespace dev.limitex.avatar.compressor.editor
{
    internal static class MathUtils
    {
        /// <summary>
        /// Maps value linearly from the range between lowPercentile and highPercentile onto
        /// 0 to 1. Values outside the range are clamped.
        /// </summary>
        public static float NormalizeWithPercentile(
            float value,
            float lowPercentile,
            float highPercentile
        )
        {
            if (value <= lowPercentile)
                return 0f;
            if (value >= highPercentile)
                return 1f;
            return (value - lowPercentile) / (highPercentile - lowPercentile);
        }
    }
}
