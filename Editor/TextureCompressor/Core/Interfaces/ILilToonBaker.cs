using System;
using System.Collections.Generic;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    internal readonly struct LilToonBakeResult
    {
        public LilToonBakeResult(int bakedSlots, int skippedByAnimation)
        {
            BakedSlots = bakedSlots;
            SkippedByAnimation = skippedByAnimation;
        }

        public int BakedSlots { get; }

        /// <summary>
        /// A bake is skipped when one of its input properties is animated.
        /// </summary>
        public int SkippedByAnimation { get; }
    }

    /// <summary>
    /// Bakes lilToon's color adjustments into textures at build time. The avatar then ships the
    /// adjusted texture and does not need the adjustment parameters and their input textures at
    /// runtime.
    /// </summary>
    /// <remarks>
    /// lilToon is optional and is not a compile-time dependency. Because the implementation
    /// reaches lilToon only by name at run time, the project compiles whether or not lilToon is
    /// installed. When lilToon is missing, <see cref="IsAvailable"/> is false and baking does
    /// nothing. The implementation lives in the <c>Integrations</c> folder next to the one for
    /// <see cref="IUnusedSlotOptimizer"/>.
    /// </remarks>
    internal interface ILilToonBaker
    {
        /// <summary>
        /// True if the backing shader package was found and can be invoked.
        /// </summary>
        bool IsAvailable { get; }

        /// <summary>
        /// Bakes every supported adjustment whose input properties are not animated and puts the
        /// newly generated textures into the affected slots. The material is changed in place, and
        /// the caller is expected to pass a clone. A material the implementation does not
        /// recognize is not touched.
        /// </summary>
        /// <param name="animatedProperties">
        /// Material property names driven by animation. A bake that reads any of them is skipped
        /// so the animation keeps working.
        /// </param>
        /// <param name="canReplaceTexture">
        /// Called with the texture and property name before a slot's texture is replaced.
        /// Returning false skips that bake. The pipeline uses it to apply the user's exclusion and
        /// frozen-skip settings. Baked output is uncompressed, and a baked texture that the
        /// pipeline then refuses to compress ends up larger than its source. Null allows every
        /// replacement.
        /// </param>
        /// <param name="isProtectedTexture">
        /// Returns true for a texture the bake must not repaint or drop. A frozen texture is
        /// protected because the user asked for it to ship as configured. A texture referenced by
        /// an animation curve ships with the avatar anyway, and clearing its slot would only keep
        /// it from being collected and compressed. Any bake or layer that would use a protected
        /// texture as its target, or clear its slot as an input, is skipped. Null means no texture
        /// is protected.
        /// </param>
        LilToonBakeResult Bake(
            Material material,
            IReadOnlyCollection<string> animatedProperties,
            Func<Texture2D, string, bool> canReplaceTexture,
            Func<Texture2D, bool> isProtectedTexture
        );

        /// <summary>
        /// Destroys baked textures that none of the given materials reference anymore. These are
        /// intermediates that a later bake in a chain replaced, or bake outputs that the pipeline
        /// replaced with a compressed copy. Because implementations cache their bake outputs,
        /// every caller has to call this once the build is done with them, after animation
        /// references have been remapped. Otherwise the full-resolution intermediates stay in
        /// memory until the next domain reload.
        /// </summary>
        void DestroyOrphanedBakes(IEnumerable<Material> materials);
    }
}
