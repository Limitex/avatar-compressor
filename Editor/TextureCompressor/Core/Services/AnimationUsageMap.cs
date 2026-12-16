using System;
using System.Collections.Generic;
using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;
using UnityEditor;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    /// <summary>
    /// Records which material properties any animation in the avatar's merged animator hierarchy
    /// touches, and every texture that an object reference curve points to. The shader
    /// integrations receive <see cref="AnimatedProperties"/>, so a slot or bake input that an
    /// animation drives is left alone. The animated textures are protected too, because they
    /// ship with the avatar through their curves whatever the material slots hold.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The map only records which material property names are animated across the whole avatar.
    /// It does not track which renderer or material they belong to. An animation curve binds to
    /// a renderer path and a <c>material.&lt;Property&gt;</c> name and never names a Material
    /// asset, so the material cannot be recovered reliably. A property that is animated anywhere
    /// is therefore treated as animated everywhere. That can only keep more slots than needed,
    /// which is the safe direction for unused-slot detection.
    /// </para>
    /// <para>
    /// Building the map needs NDMF's <see cref="AnimatorServicesContext"/>, which exists only
    /// during an NDMF build. Outside a build, for example in the inspector preview, there is no
    /// map and unused-slot detection is turned off. Guessing from the animators in the scene
    /// could clear a slot that an animation needs.
    /// </para>
    /// </remarks>
    internal sealed class AnimationUsageMap
    {
        private const string MaterialBindingPrefix = "material.";

        private readonly HashSet<string> _animatedMaterialProperties;
        private readonly HashSet<Texture2D> _animatedTextures;

        /// <summary>
        /// Production code uses <see cref="Build"/>. The property names must already have the
        /// <c>material.</c> prefix removed.
        /// </summary>
        public AnimationUsageMap(
            IEnumerable<string> animatedMaterialProperties,
            IEnumerable<Texture2D> animatedTextures = null
        )
        {
            _animatedMaterialProperties = new HashSet<string>();
            if (animatedMaterialProperties != null)
            {
                foreach (var prop in animatedMaterialProperties)
                {
                    if (!string.IsNullOrEmpty(prop))
                        _animatedMaterialProperties.Add(prop);
                }
            }

            _animatedTextures = new HashSet<Texture2D>();
            if (animatedTextures != null)
            {
                foreach (var texture in animatedTextures)
                {
                    if (texture != null)
                        _animatedTextures.Add(texture);
                }
            }
        }

        /// <summary>
        /// A map in which nothing is animated. Detection still runs with it, but animation never
        /// keeps a slot from being cleared.
        /// </summary>
        public static AnimationUsageMap Empty { get; } =
            new AnimationUsageMap(Array.Empty<string>());

        /// <summary>
        /// Names of the animated material properties, stored without the <c>material.</c> prefix.
        /// </summary>
        public IReadOnlyCollection<string> AnimatedProperties => _animatedMaterialProperties;

        /// <summary>
        /// Returns true if an object reference curve anywhere in the avatar points to the texture.
        /// Such a texture ships with the upload whatever its material slots hold. Clearing its
        /// slots would not remove it and would only stop it from being collected and compressed.
        /// </summary>
        public bool IsTextureAnimated(Texture2D texture)
        {
            return texture != null && _animatedTextures.Contains(texture);
        }

        /// <summary>
        /// Builds the map from the avatar's merged animator hierarchy.
        /// Returns <c>null</c> when the animator services are unavailable or the scan fails.
        /// Callers treat a <c>null</c> map as "nothing can be proven unused" and skip detection.
        /// </summary>
        public static AnimationUsageMap Build(BuildContext ctx)
        {
            if (ctx == null)
                return null;

            var properties = new HashSet<string>();
            var textures = new HashSet<Texture2D>();

            try
            {
                ctx.ActivateExtensionContextRecursive<AnimatorServicesContext>();
                var animatorServices = ctx.Extension<AnimatorServicesContext>();

                if (animatorServices?.ControllerContext == null)
                    return null;

                foreach (var controller in animatorServices.ControllerContext.GetAllControllers())
                {
                    if (controller == null)
                        continue;

                    foreach (var node in controller.AllReachableNodes())
                    {
                        if (node is VirtualClip clip)
                        {
                            CollectMaterialProperties(clip.GetFloatCurveBindings(), properties);
                            CollectFromObjectCurves(clip, properties, textures);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning(
                    $"[LAC Texture Compressor] Failed to scan animations for unused-slot detection: {ex.Message}. "
                        + "Unused-slot detection will be skipped (all slots treated as used)."
                );
                return null;
            }

            return new AnimationUsageMap(properties, textures);
        }

        private static void CollectFromObjectCurves(
            VirtualClip clip,
            HashSet<string> properties,
            HashSet<Texture2D> textures
        )
        {
            foreach (var binding in clip.GetObjectCurveBindings())
            {
                CollectMaterialProperty(binding, properties);

                var keyframes = clip.GetObjectCurve(binding);
                if (keyframes == null)
                    continue;

                foreach (var keyframe in keyframes)
                {
                    if (keyframe.value is Texture2D texture)
                        textures.Add(texture);
                }
            }
        }

        private static void CollectMaterialProperties(
            IEnumerable<EditorCurveBinding> bindings,
            HashSet<string> properties
        )
        {
            foreach (var binding in bindings)
                CollectMaterialProperty(binding, properties);
        }

        private static void CollectMaterialProperty(
            EditorCurveBinding binding,
            HashSet<string> properties
        )
        {
            string name = binding.propertyName;
            if (string.IsNullOrEmpty(name) || !name.StartsWith(MaterialBindingPrefix))
                return;

            string prop = name.Substring(MaterialBindingPrefix.Length);

            // A curve on _Color.r alone marks the whole _Color property as animated.
            int dot = prop.IndexOf('.');
            if (dot > 0)
                prop = prop.Substring(0, dot);

            if (prop.Length > 0)
                properties.Add(prop);
        }
    }
}
