using System;
using System.Collections.Generic;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    /// <summary>
    /// Runs an <see cref="IUnusedSlotOptimizer"/> over the avatar's cloned materials. Afterwards
    /// it restores the slots whose texture has to stay in the build, because the user froze it or
    /// an object reference curve in an animation points to it.
    /// </summary>
    /// <remarks>
    /// The optimizer decides which slots are unused, for example with lilToon's own logic. The
    /// pruner only handles the build pipeline side. It has to run before texture collection, so
    /// <see cref="TextureCollector"/> sees the final slot state. The collector's classification
    /// and filter rules then apply only to the slots that survived, and nothing has to be
    /// reconciled with the collector afterwards.
    /// </remarks>
    internal static class UnusedSlotPruner
    {
        internal readonly struct PruneResult
        {
            public PruneResult(int clearedSlots, int droppedTextures)
            {
                ClearedSlots = clearedSlots;
                DroppedTextures = droppedTextures;
            }

            /// <summary>
            /// Number of slots left cleared. Protected slots that were restored are not counted.
            /// </summary>
            public int ClearedSlots { get; }

            /// <summary>
            /// Counts the distinct textures that no slot of the given materials holds anymore. An
            /// animation curve can still keep such a texture in the build.
            /// </summary>
            public int DroppedTextures { get; }
        }

        /// <summary>
        /// Clears unused slots on every distinct material in <paramref name="materials"/>. After
        /// the optimizer runs, a slot is restored when <paramref name="usageMap"/> reports its
        /// texture as animated, or when <paramref name="isProtectedTexture"/> returns true, as it
        /// does for frozen textures. An animated texture ships with the avatar anyway, and keeping
        /// its slot lets it be collected and compressed. A frozen texture stays because the user
        /// asked for it explicitly.
        /// </summary>
        public static PruneResult Prune(
            IUnusedSlotOptimizer optimizer,
            AnimationUsageMap usageMap,
            IEnumerable<Material> materials,
            Func<Texture2D, bool> isProtectedTexture = null
        )
        {
            if (
                optimizer == null
                || !optimizer.IsAvailable
                || usageMap == null
                || materials == null
            )
                return default;

            int clearedSlots = 0;
            var clearedTextures = new HashSet<Texture2D>();
            var survivingTextures = new HashSet<Texture2D>();
            var processed = new HashSet<Material>();
            var slotSnapshot = new List<(string Property, Texture2D Texture)>();

            foreach (var material in materials)
            {
                if (material == null || material.shader == null || !processed.Add(material))
                    continue;

                slotSnapshot.Clear();
                foreach (var property in material.GetTexturePropertyNames())
                {
                    if (material.GetTexture(property) is Texture2D texture)
                        slotSnapshot.Add((property, texture));
                }

                optimizer.ClearUnusedSlots(material, usageMap.AnimatedProperties);

                foreach (var (property, texture) in slotSnapshot)
                {
                    if (material.GetTexture(property) == texture)
                    {
                        survivingTextures.Add(texture);
                        continue;
                    }

                    if (
                        material.GetTexture(property) == null
                        && (
                            usageMap.IsTextureAnimated(texture)
                            || (isProtectedTexture?.Invoke(texture) ?? false)
                        )
                    )
                    {
                        material.SetTexture(property, texture);
                        survivingTextures.Add(texture);
                        continue;
                    }

                    clearedSlots++;
                    clearedTextures.Add(texture);
                }
            }

            int droppedTextures = 0;
            foreach (var texture in clearedTextures)
            {
                if (!survivingTextures.Contains(texture))
                    droppedTextures++;
            }

            return new PruneResult(clearedSlots, droppedTextures);
        }
    }
}
