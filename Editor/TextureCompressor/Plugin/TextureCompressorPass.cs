using System;
using System.Collections.Generic;
using dev.limitex.avatar.compressor.editor;
using dev.limitex.avatar.compressor.editor.texture.integrations;
using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;
using nadena.dev.ndmf.runtime;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    internal sealed class TextureCompressorPass : Pass<TextureCompressorPass>
    {
        public override string DisplayName => "Avatar Compressor: Compress Avatar Textures";

        protected override void Execute(BuildContext ctx)
        {
            var components = ctx.AvatarRootObject.GetComponentsInChildren<TextureCompressor>(true);

            if (components.Length == 0)
                return;

            ValidateComponents(components);

            var config = components[0];

            var materialReferences = MaterialCollector.CollectAll(ctx);

            // The lilToon checks are cheap reflection lookups, so they run first, and the merged
            // animators are only scanned when one of the integrations can run. Builds without
            // lilToon then skip the usage map. Each service still checks the config, the map
            // and its integration again before it acts.
            LilToonUnusedSlotOptimizer unusedSlotOptimizer = null;
            LilToonTextureBaker lilToonBaker = null;
            AnimationUsageMap animationUsageMap = null;

            if (config.DetectUnusedTextures)
                unusedSlotOptimizer = new LilToonUnusedSlotOptimizer();
            if (config.BakeLilToonTextures)
                lilToonBaker = new LilToonTextureBaker(config.ReuseBakedMainTextureForOutline);

            if (unusedSlotOptimizer?.IsAvailable == true || lilToonBaker?.IsAvailable == true)
                animationUsageMap = AnimationUsageMap.Build(ctx);

            var service = new TextureCompressorService(
                config,
                TextureCompressorPreferences.AnalysisBackend,
                TextureCompressorPreferences.ResizeBackend,
                animationUsageMap,
                unusedSlotOptimizer,
                lilToonBaker
            );
            var (processedTextures, clonedMaterials) = service.CompressWithMappings(
                materialReferences,
                AvatarCompressorPreferences.EnableLogging
            );

            UpdateAnimationReferences(ctx, processedTextures, clonedMaterials);

            // This has to run after UpdateAnimationReferences, because baked textures can be
            // keys of processedTextures.
            lilToonBaker?.DestroyOrphanedBakes(clonedMaterials.Values);

            CleanupComponents(components);
        }

        private static void ValidateComponents(TextureCompressor[] components)
        {
            if (components == null || components.Length == 0)
                return;

            if (components.Length > 1)
            {
                Debug.LogWarning(
                    $"[LAC Texture Compressor] Multiple TextureCompressor components found ({components.Length}). "
                        + "Only the first component's settings will be used.",
                    components[0]
                );
            }

            foreach (var component in components)
            {
                if (component == null)
                    continue;

                if (!RuntimeUtil.IsAvatarRoot(component.transform))
                {
                    Debug.LogWarning(
                        $"[LAC Texture Compressor] Component on '{component.gameObject.name}' is not on the avatar root. "
                            + "It is recommended to place the component on the avatar root GameObject.",
                        component
                    );
                }
            }
        }

        private static void UpdateAnimationReferences(
            BuildContext ctx,
            Dictionary<Texture2D, Texture2D> processedTextures,
            Dictionary<Material, Material> clonedMaterials
        )
        {
            try
            {
                var animatorServices = ctx.Extension<AnimatorServicesContext>();
                if (animatorServices?.AnimationIndex == null)
                    return;

                var animationIndex = animatorServices.AnimationIndex;

                animationIndex.RewriteObjectCurves(obj =>
                {
                    if (obj is Material m && clonedMaterials.TryGetValue(m, out var cloned))
                        return cloned;
                    if (obj is Texture2D t && processedTextures.TryGetValue(t, out var compressed))
                        return compressed;
                    return obj;
                });
            }
            catch (Exception ex)
            {
                Debug.LogWarning(
                    $"[LAC Texture Compressor] Failed to update animation references: {ex.Message}. "
                        + "Some animation curves may reference original materials/textures."
                );
            }
        }

        private static void CleanupComponents(TextureCompressor[] components)
        {
            if (components == null)
                return;

            foreach (var component in components)
            {
                if (component != null)
                {
                    ComponentUtils.SafeDestroy(component);
                }
            }
        }
    }
}
