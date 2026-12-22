using System.Collections.Generic;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    internal interface ITextureAnalysisBackend
    {
        /// <summary>
        /// Returns a raw complexity score between 0 and 1 for each texture.
        /// </summary>
        /// <remarks>
        /// Every key in the returned dictionary must come from the input. An implementation may
        /// leave out a texture it cannot analyze at all, such as a reference that Unity has
        /// already destroyed. When the analysis of a valid texture fails, the implementation
        /// returns a default score for it. Callers rely on that to tell a failed analysis from a
        /// missing texture.
        /// </remarks>
        Dictionary<Texture2D, float> AnalyzeBatch(Dictionary<Texture2D, TextureInfo> textures);
    }
}
