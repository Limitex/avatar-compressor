using System.Collections.Generic;
using UnityEngine.Serialization;

namespace dev.limitex.avatar.compressor
{
    internal enum FrozenTextureFormat
    {
        Auto,
        DXT1, // RGB only (Desktop)
        DXT5, // RGBA (Desktop)
        BC5, // Normal maps (Desktop)
        BC7, // Highest quality (Desktop)
        ASTC_4x4, // Mobile, highest quality
        ASTC_6x6, // Mobile, balanced
        ASTC_8x8, // Mobile, smallest
    }

    [System.Serializable]
    internal sealed class FrozenTextureSettings
    {
        /// <summary>
        /// GUID of the texture asset. It stays the same when the asset is renamed or moved.
        /// </summary>
        // Preserve values from older scenes and prefabs so their paths can be migrated.
        [FormerlySerializedAs("TexturePath")]
        public string TextureGuid;

        /// <summary>
        /// Each side is divided by this value, so 1 keeps the original size.
        /// </summary>
        public int Divisor = 1;

        public FrozenTextureFormat Format = FrozenTextureFormat.Auto;

        /// <summary>
        /// Leaves the texture as it is, with no resizing and no compression.
        /// </summary>
        public bool Skip = false;

        public static Dictionary<string, FrozenTextureSettings> BuildLookup(
            IEnumerable<FrozenTextureSettings> frozenTextures
        )
        {
            var lookup = new Dictionary<string, FrozenTextureSettings>();
            foreach (var frozen in frozenTextures)
            {
                if (!string.IsNullOrEmpty(frozen.TextureGuid))
                    lookup[frozen.TextureGuid] = frozen;
            }
            return lookup;
        }

        public FrozenTextureSettings() { }

        public FrozenTextureSettings(string textureGuid)
        {
            TextureGuid = textureGuid;
        }

        public FrozenTextureSettings(
            string textureGuid,
            int divisor,
            FrozenTextureFormat format,
            bool skip
        )
        {
            TextureGuid = textureGuid;
            Divisor = divisor;
            Format = format;
            Skip = skip;
        }
    }
}
