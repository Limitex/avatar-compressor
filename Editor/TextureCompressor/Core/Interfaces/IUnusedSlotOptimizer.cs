using System.Collections.Generic;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    /// <summary>
    /// Clears texture slots that an external shader integration can prove are unused at runtime.
    /// </summary>
    /// <remarks>
    /// The shader package behind an implementation is optional and is not a compile-time
    /// dependency. Implementations call it through reflection, so the project compiles whether or
    /// not the package is installed. When it is missing, <see cref="IsAvailable"/> is false and the
    /// optimizer does nothing. Implementations live in the <c>Integrations</c> folder.
    /// </remarks>
    internal interface IUnusedSlotOptimizer
    {
        /// <summary>
        /// True if the backing shader package was found and can be invoked.
        /// </summary>
        bool IsAvailable { get; }

        /// <summary>
        /// Clears the texture slots on the material that are provably unused. The material is
        /// changed in place. Implementations decide which slots qualify and do nothing to
        /// materials they do not recognize. <paramref name="animatedProperties"/> lists material
        /// property names driven by animation, and those must never be treated as unused.
        /// </summary>
        /// <remarks>
        /// Implementations may set a slot to <c>null</c> but must not bind a different texture to
        /// it. <see cref="UnusedSlotPruner"/> compares each slot with a snapshot taken before the
        /// call to restore protected slots and count dropped textures, and that comparison assumes
        /// a slot is either unchanged or null.
        /// </remarks>
        void ClearUnusedSlots(Material material, IReadOnlyCollection<string> animatedProperties);
    }
}
