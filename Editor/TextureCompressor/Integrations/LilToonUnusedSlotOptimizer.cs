using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture.integrations
{
    /// <summary>
    /// Clears unused texture slots by calling lilToon's own
    /// <c>lilToon.lilMaterialUtils.RemoveUnusedTexture</c> through reflection.
    /// </summary>
    /// <remarks>
    /// <para>
    /// lilToon is an optional package that this project does not declare as a dependency, so it
    /// cannot be referenced at compile time. Looking the method up through
    /// <see cref="OptionalStaticMethod"/> lets the project compile whether or not lilToon is
    /// installed. When lilToon is missing, <see cref="IsAvailable"/> is false and every call does
    /// nothing.
    /// </para>
    /// <para>
    /// Calling lilToon's own method keeps the mapping from feature toggles to textures in step
    /// with the installed lilToon. <c>RemoveUnusedTexture</c> checks the shader name itself, so it
    /// can be called on every material and only changes lilToon materials.
    /// </para>
    /// <para>
    /// <c>RemoveUnusedTexture</c> also removes every serialized property that the material's
    /// current shader does not declare. That changes more than the texture slots, which is
    /// acceptable because the call only runs on build-time clones. It looks at
    /// <c>animatedProperties</c> only for feature toggles, so a slot whose texture is animated
    /// but whose toggle is off in the material is still cleared. <see cref="UnusedSlotPruner"/>
    /// then keeps such a texture in the build by restoring slots that hold textures referenced by
    /// animations.
    /// </para>
    /// <para>
    /// <c>_AudioLinkMask</c> needs its own handling, described in
    /// <see cref="ShouldPreserveAudioLinkMask"/>. The other slots that do not follow the plain
    /// toggle pattern are the outline and fur slots that lilToon clears by shader name, the
    /// two-toggle <c>_AudioLinkLocalMap</c>, the strength-gated <c>_MainGradationTex</c> and the
    /// cubemap <c>_ReflectionCubeTex</c>. lilToon consults <c>animatedProperties</c> for them in
    /// the protective way or not at all, so they need no compensation here.
    /// </para>
    /// </remarks>
    internal sealed class LilToonUnusedSlotOptimizer : IUnusedSlotOptimizer
    {
        private const string TypeName = "lilToon.lilMaterialUtils";
        private const string MethodName = "RemoveUnusedTexture";

        private const string AudioLinkMaskProperty = "_AudioLinkMask";
        private const string AudioLinkToggleProperty = "_UseAudioLink";
        private const string AudioLinkUvModeProperty = "_AudioLinkUVMode";

        private readonly OptionalStaticMethod _removeUnusedTexture;

        public LilToonUnusedSlotOptimizer()
        {
            _removeUnusedTexture = new OptionalStaticMethod(
                TypeName,
                MethodName,
                typeof(Material),
                typeof(string[])
            );

            // TypeNotFound means lilToon is not installed, and the feature then does nothing
            // without a warning. MethodNotFound means lilToon is installed and the user turned the
            // feature on, so doing nothing silently would look like success.
            if (_removeUnusedTexture.Status == OptionalStaticMethod.ResolutionStatus.MethodNotFound)
            {
                Debug.LogWarning(
                    $"[LAC Texture Compressor] lilToon is installed, but {TypeName}.{MethodName}"
                        + "(Material, params string[]) was not found (requires lilToon 1.8.0 or "
                        + "newer). Unused texture slot removal is skipped."
                );
            }
        }

        public bool IsAvailable => _removeUnusedTexture.IsAvailable;

        public void ClearUnusedSlots(
            Material material,
            IReadOnlyCollection<string> animatedProperties
        )
        {
            if (!IsAvailable || material == null || material.shader == null)
                return;

            string[] animated =
                animatedProperties != null ? animatedProperties.ToArray() : Array.Empty<string>();

            Texture audioLinkMask = ShouldPreserveAudioLinkMask(material, animated)
                ? material.GetTexture(AudioLinkMaskProperty)
                : null;

            // After a failed call OptionalStaticMethod disables itself and IsAvailable turns
            // false. A broken lilToon API logs this warning once, and later materials return at
            // the guard above. That guard also means error is never null here.
            if (
                !_removeUnusedTexture.TryInvoke(
                    new object[] { material, animated },
                    out _,
                    out Exception error
                )
            )
            {
                Debug.LogWarning(
                    "[LAC Texture Compressor] lilToon unused-texture removal failed: "
                        + $"{error.Message}. Unused-slot detection is disabled "
                        + "for the rest of this build."
                );
            }

            if (audioLinkMask != null && material.GetTexture(AudioLinkMaskProperty) == null)
                material.SetTexture(AudioLinkMaskProperty, audioLinkMask);
        }

        /// <summary>
        /// lilToon's <c>RemoveUnusedTexture</c> keeps <c>_AudioLinkMask</c> only when
        /// <c>_AudioLinkUVMode</c> is set to 3 (Mask) in the material. The shader also samples the
        /// mask in mode 4 (Spectrum Mask). It even clears the mask when the UV mode is
        /// animated, although an animated property usually protects a texture. So the mask is kept
        /// whenever AudioLink can be active, with its toggle on or animated, and the mode is 4 or
        /// is animated. Mode 3 needs nothing here because lilToon keeps the mask itself.
        /// </summary>
        public static bool ShouldPreserveAudioLinkMask(
            Material material,
            string[] animatedProperties
        )
        {
            if (material == null)
                return false;

            if (
                !material.HasProperty(AudioLinkMaskProperty)
                || !material.HasProperty(AudioLinkToggleProperty)
                || !material.HasProperty(AudioLinkUvModeProperty)
            )
                return false;

            bool featureCanBeActive =
                material.GetFloat(AudioLinkToggleProperty) != 0f
                || IsAnimated(animatedProperties, AudioLinkToggleProperty);
            if (!featureCanBeActive)
                return false;

            return material.GetFloat(AudioLinkUvModeProperty) == 4f
                || IsAnimated(animatedProperties, AudioLinkUvModeProperty);
        }

        private static bool IsAnimated(string[] animatedProperties, string property)
        {
            return animatedProperties != null && Array.IndexOf(animatedProperties, property) >= 0;
        }
    }
}
