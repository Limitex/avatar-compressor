using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    /// <summary>
    /// Works out the source channel layout of a normal map. BC5 and uncompressed formats each
    /// have a fixed layout. For DXT5 and BC7, which can hold AG (DXTnm), RG or RGB data, the
    /// detector looks at the pixels.
    /// </summary>
    internal static class NormalMapSourceLayoutDetector
    {
        private const int MaxSamplePixels = 4096;

        /// <summary>
        /// An XY pair counts as a valid normal when x² + y² is at most this value. The limit sits
        /// slightly above one to allow for 8-bit quantization error.
        /// </summary>
        private const float UnitVectorLengthSqTolerance = 1.02f;

        /// <summary>
        /// Quantization can push x² + y² slightly above one, which makes the rebuilt z²
        /// negative. Pixels whose z² is not below this value still take part in the Z
        /// consistency checks.
        /// </summary>
        private const float NegativeZSqTolerance = -0.02f;

        /// <summary>
        /// An R or B byte at or above this value counts as padding at one.
        /// </summary>
        private const byte NearOneByteThreshold = 250;

        /// <summary>
        /// Unity's DXTnm import copies G into B. DXT5 and BC7 compression were measured to move B
        /// up to 6 steps away from G, and the tolerance leaves a small margin above that.
        /// </summary>
        private const int DXTnmBlueCopyTolerance = 8;

        /// <summary>
        /// A pixel has a positive or negative Z only when |Z| reaches this value. Smaller values
        /// are left undecided. Quantization noise is far smaller than the threshold and cannot
        /// decide the sign.
        /// </summary>
        private const float ZMagnitudeThreshold = 0.2f;

        /// <summary>
        /// A texture has mixed-sign Z, as an object-space normal map does, when the shares of
        /// sampled pixels with negative Z and with positive Z both reach this ratio.
        /// </summary>
        private const float MixedZRatioThreshold = 0.2f;

        /// <summary>
        /// A pixel fits the RGB layout when the Z in B differs from the Z rebuilt from RG by at
        /// most this much, with the sign taken into account.
        /// </summary>
        private const float SignedZMatchTolerance = 0.25f;

        /// <summary>
        /// The same check as <see cref="SignedZMatchTolerance"/>, comparing magnitudes and
        /// ignoring the sign.
        /// </summary>
        private const float AbsoluteZMatchTolerance = 0.2f;

        /// <summary>
        /// B carries real Z data only when the gap between its largest and smallest Z reaches
        /// this value. In an RG-layout texture B is often constant, for example zero.
        /// </summary>
        private const float MinBChannelVariance = 0.1f;

        public static NormalMapPreprocessor.SourceLayout Resolve(
            Texture2D originalTexture,
            TextureFormat format
        )
        {
            switch (format)
            {
                case TextureFormat.BC5:
                    return NormalMapPreprocessor.SourceLayout.RG;
                case TextureFormat.DXT5:
                case TextureFormat.DXT5Crunched:
                case TextureFormat.BC7:
                    // The heuristics need readable pixels. Without them, fall back to AG, which
                    // Unity's normal map import produces for DXT5 and BC7.
                    if (originalTexture != null && originalTexture.isReadable)
                        return DetectDXTnmLike(originalTexture);
                    return NormalMapPreprocessor.SourceLayout.AG;
                default:
                    return NormalMapPreprocessor.SourceLayout.RGB;
            }
        }

        /// <summary>
        /// Decides whether DXT5 or BC7 pixels hold AG (DXTnm), RG or RGB data. The result stays
        /// AG unless the evidence for another layout is strong, because AG is what Unity's normal
        /// map import produces.
        /// </summary>
        public static NormalMapPreprocessor.SourceLayout DetectDXTnmLike(Texture2D texture)
        {
            if (texture == null || !texture.isReadable)
            {
                return NormalMapPreprocessor.SourceLayout.AG;
            }

            try
            {
                var pixels = texture.GetPixels32();
                if (pixels.Length == 0)
                {
                    return NormalMapPreprocessor.SourceLayout.AG;
                }

                int sampleCount = Mathf.Min(pixels.Length, MaxSamplePixels);
                int step = Mathf.Max(1, pixels.Length / sampleCount);

                int validRgCount = 0;
                int validAgCount = 0;
                int dxtnmRbMatchCount = 0;
                int rgbSignedConsistentCount = 0;
                int rgbAbsConsistentCount = 0;
                int alphaNonOpaqueCount = 0;
                int alphaNearOneCount = 0;
                int zNegativeCount = 0;
                int zPositiveCount = 0;
                float zFromBMin = float.MaxValue;
                float zFromBMax = float.MinValue;
                int total = 0;

                for (int i = 0; i < pixels.Length; i += step)
                {
                    var p = pixels[i];

                    float xFromR = (p.r / 255f) * 2f - 1f;
                    float yFromG = (p.g / 255f) * 2f - 1f;
                    float zFromB = (p.b / 255f) * 2f - 1f;
                    float xFromA = (p.a / 255f) * 2f - 1f;

                    zFromBMin = Mathf.Min(zFromBMin, zFromB);
                    zFromBMax = Mathf.Max(zFromBMax, zFromB);

                    if (zFromB <= -ZMagnitudeThreshold)
                    {
                        zNegativeCount++;
                    }
                    else if (zFromB >= ZMagnitudeThreshold)
                    {
                        zPositiveCount++;
                    }

                    if (xFromR * xFromR + yFromG * yFromG <= UnitVectorLengthSqTolerance)
                    {
                        validRgCount++;
                    }

                    if (xFromA * xFromA + yFromG * yFromG <= UnitVectorLengthSqTolerance)
                    {
                        validAgCount++;
                    }

                    // In DXTnm data, B is either padded to one, as in the preprocessor's AG
                    // output, or a copy of G, as in Unity's import.
                    if (
                        p.r >= NearOneByteThreshold
                        && (
                            p.b >= NearOneByteThreshold
                            || Mathf.Abs(p.b - p.g) <= DXTnmBlueCopyTolerance
                        )
                    )
                    {
                        dxtnmRbMatchCount++;
                    }

                    float zFromRgSq = 1f - xFromR * xFromR - yFromG * yFromG;
                    float zFromRg = zFromRgSq > 0f ? Mathf.Sqrt(zFromRgSq) : 0f;
                    if (
                        zFromRgSq >= NegativeZSqTolerance
                        && Mathf.Abs(zFromB - zFromRg) <= SignedZMatchTolerance
                    )
                    {
                        rgbSignedConsistentCount++;
                    }
                    if (
                        zFromRgSq >= NegativeZSqTolerance
                        && Mathf.Abs(Mathf.Abs(zFromB) - zFromRg) <= AbsoluteZMatchTolerance
                    )
                    {
                        rgbAbsConsistentCount++;
                    }

                    if (p.a < AnalysisConstants.SignificantAlphaThreshold)
                    {
                        alphaNonOpaqueCount++;
                    }
                    else
                    {
                        alphaNearOneCount++;
                    }

                    total++;
                }

                float validRgRatio = (float)validRgCount / total;
                float validAgRatio = (float)validAgCount / total;
                float dxtnmRbMatchRatio = (float)dxtnmRbMatchCount / total;
                float rgbSignedConsistencyRatio = (float)rgbSignedConsistentCount / total;
                float rgbAbsConsistencyRatio = (float)rgbAbsConsistentCount / total;
                float alphaNonOpaqueRatio = (float)alphaNonOpaqueCount / total;
                float alphaNearOneRatio = (float)alphaNearOneCount / total;
                float zNegativeRatio = (float)zNegativeCount / total;
                float zPositiveRatio = (float)zPositiveCount / total;
                float rgAdvantage = validRgRatio - validAgRatio;
                bool mixedSignedZ =
                    zNegativeRatio >= MixedZRatioThreshold
                    && zPositiveRatio >= MixedZRatioThreshold;
                // With an opaque alpha, xFromA is 1 and the AG check fails for most non-flat
                // normals, which inflates rgAdvantage. The RGB checks below therefore stop
                // requiring rgAdvantage to be small in that case.
                bool alphaInflatesRgAdvantage = alphaNearOneRatio >= 0.9f;
                bool bChannelHasVariance = (zFromBMax - zFromBMin) >= MinBChannelVariance;
                // Nearly every pixel has a negative Z in B whose magnitude matches the Z rebuilt
                // from RG.
                bool strongSingleNegativeSignedZ =
                    zNegativeRatio >= 0.9f
                    && zPositiveRatio <= 0.05f
                    && rgbAbsConsistencyRatio >= 0.9f
                    && (rgAdvantage <= 0.05f || (alphaInflatesRgAdvantage && bChannelHasVariance));
                // R and B do not look like DXTnm, and B mostly agrees with the Z rebuilt from RG.
                bool strongRgbEvidence =
                    dxtnmRbMatchRatio < 0.9f && rgbSignedConsistencyRatio >= 0.85f;

                // The checks below run in priority order and the first match decides. A texture
                // that matches none of them is treated as AG.

                // R and B match the DXTnm padding and most AG pairs are valid normals.
                if (dxtnmRbMatchRatio >= 0.9f && validAgRatio >= 0.75f)
                {
                    return NormalMapPreprocessor.SourceLayout.AG;
                }

                // AG is substantially more plausible than RG.
                if (validAgRatio >= 0.9f && rgAdvantage <= -0.1f)
                {
                    return NormalMapPreprocessor.SourceLayout.AG;
                }

                // RGB object-space data can contain both positive and negative signed Z in B.
                if (
                    dxtnmRbMatchRatio < 0.9f
                    && mixedSignedZ
                    && rgbAbsConsistencyRatio >= 0.7f
                    && (rgAdvantage <= 0.05f || alphaInflatesRgAdvantage)
                )
                {
                    return NormalMapPreprocessor.SourceLayout.RGB;
                }

                // Some object-space RGB normals can be single-sign negative-Z (all back-facing)
                // while alpha remains fully opaque.
                if (dxtnmRbMatchRatio < 0.9f && strongSingleNegativeSignedZ)
                {
                    return NormalMapPreprocessor.SourceLayout.RGB;
                }

                // RG data, like BC5 output, usually comes with an opaque alpha. Prefer RG when
                // alpha is opaque and RG is about as plausible as AG or more.
                if (
                    alphaNearOneRatio >= 0.9f
                    && validRgRatio >= 0.75f
                    && rgAdvantage >= -0.05f
                    && !strongRgbEvidence
                )
                {
                    return NormalMapPreprocessor.SourceLayout.RG;
                }

                // RG is more plausible than AG by a margin that quantization noise cannot explain.
                if (validRgRatio >= 0.85f && rgAdvantage >= 0.12f)
                {
                    return NormalMapPreprocessor.SourceLayout.RG;
                }

                // Choose RGB when B plausibly holds a signed Z and alpha has real transparent
                // values, because the RGB layout keeps that alpha.
                if (
                    dxtnmRbMatchRatio < 0.9f
                    && rgbSignedConsistencyRatio >= 0.7f
                    && alphaNonOpaqueRatio >= 0.05f
                )
                {
                    return NormalMapPreprocessor.SourceLayout.RGB;
                }

                // RGB stores an explicit Z in B that should roughly match reconstructed Z from RG.
                if (dxtnmRbMatchRatio < 0.9f && rgbSignedConsistencyRatio >= 0.7f)
                {
                    return NormalMapPreprocessor.SourceLayout.RGB;
                }

                return NormalMapPreprocessor.SourceLayout.AG;
            }
            catch (System.Exception)
            {
                return NormalMapPreprocessor.SourceLayout.AG;
            }
        }
    }
}
