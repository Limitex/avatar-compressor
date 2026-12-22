using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture.ui
{
    internal static class TextureFormatUtils
    {
        public static string GetDisplayName(TextureFormat format)
        {
            return format switch
            {
                TextureFormat.DXT1 => "DXT1",
                TextureFormat.DXT5 => "DXT5",
                TextureFormat.BC5 => "BC5",
                TextureFormat.BC7 => "BC7",
                TextureFormat.ASTC_4x4 => "ASTC 4x4",
                TextureFormat.ASTC_6x6 => "ASTC 6x6",
                TextureFormat.ASTC_8x8 => "ASTC 8x8",
                _ => format.ToString(),
            };
        }

        public static string GetInfo(TextureFormat format)
        {
            return format switch
            {
                TextureFormat.DXT1 => AvatarCompressorLocalization.Tr(
                    "TextureCompressor:format:dxt1"
                ),
                TextureFormat.DXT5 => AvatarCompressorLocalization.Tr(
                    "TextureCompressor:format:dxt5"
                ),
                TextureFormat.BC5 => AvatarCompressorLocalization.Tr(
                    "TextureCompressor:format:bc5"
                ),
                TextureFormat.BC7 => AvatarCompressorLocalization.Tr(
                    "TextureCompressor:format:bc7"
                ),
                TextureFormat.ASTC_4x4 => AvatarCompressorLocalization.Tr(
                    "TextureCompressor:format:astc4x4"
                ),
                TextureFormat.ASTC_6x6 => AvatarCompressorLocalization.Tr(
                    "TextureCompressor:format:astc6x6"
                ),
                TextureFormat.ASTC_8x8 => AvatarCompressorLocalization.Tr(
                    "TextureCompressor:format:astc8x8"
                ),
                _ => "",
            };
        }

        public static Color GetColor(TextureFormat format)
        {
            return format switch
            {
                // High quality formats
                TextureFormat.BC7 => new Color(0.2f, 0.8f, 0.4f),
                TextureFormat.ASTC_4x4 => new Color(0.2f, 0.8f, 0.4f),

                // Normal map formats
                TextureFormat.BC5 => new Color(0.2f, 0.7f, 0.9f),

                // Balanced formats
                TextureFormat.DXT5 => new Color(0.9f, 0.8f, 0.2f),
                TextureFormat.ASTC_6x6 => new Color(0.9f, 0.8f, 0.2f),

                // Efficient formats
                TextureFormat.DXT1 => new Color(0.9f, 0.6f, 0.2f),
                TextureFormat.ASTC_8x8 => new Color(0.9f, 0.6f, 0.2f),

                _ => Color.white,
            };
        }
    }
}
