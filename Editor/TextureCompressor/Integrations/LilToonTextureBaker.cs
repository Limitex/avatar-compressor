using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using nadena.dev.ndmf;
using UnityEngine;
using UnityEngine.Rendering;

namespace dev.limitex.avatar.compressor.editor.texture.integrations
{
    /// <summary>
    /// Bakes lilToon's texture adjustments into the textures with lilToon's baker shader
    /// (<c>Hidden/ltsother_baker</c>) and <see cref="Graphics.Blit"/>. The main bake folds the
    /// HSVG adjustment, the gradation map and the enabled 2nd and 3rd layers into the main
    /// texture. The alpha-mask bake writes the alpha mask into the main texture. The outline bake
    /// applies the outline tone correction to the outline texture.
    /// </summary>
    /// <remarks>
    /// <para>
    /// No lilToon C# method is called. The bake only needs lilToon's baker shader, which
    /// <see cref="Shader.Find"/> locates, the property names that lilToon's shaders declare, and
    /// the version constant in <c>lilConstants</c>, which is read through reflection. When lilToon
    /// is not installed the baker shader is missing, so <see cref="IsAvailable"/> is false and
    /// every call does nothing.
    /// </para>
    /// <para>
    /// The bake has to give the same result as lilToon's own inspector bake, so the property
    /// mapping must be re-checked whenever lilToon updates. Baking is turned off when the
    /// lilToon version is newer than <see cref="SupportedVersionMax"/> or cannot be read.
    /// </para>
    /// <para>
    /// The main color and the way source textures are read are handled differently from
    /// lilToon's inspector bakes. The main color (<c>_Color</c>) is never baked and stays a
    /// runtime tint, because color-change animations are common and a baked color would break
    /// them. In Replace mode the alpha-mask bake resets <c>_Color.a</c> to 1, since Replace mode
    /// never used it. lilToon's inspector reloads the original image files with
    /// <c>lilTextureUtils.LoadTexture</c>. The build reads the source textures on the GPU from
    /// the material, because it must not modify or destroy loaded assets.
    /// </para>
    /// </remarks>
    internal sealed class LilToonTextureBaker : ILilToonBaker
    {
        private const string BakerShaderName = "Hidden/ltsother_baker";
        private const string LilConstantsTypeName = "lilToon.lilConstants";
        private const string VersionFieldName = "currentVersionValue";
        private const int SupportedVersionMax = 45;

        private const string MainTexProperty = "_MainTex";
        private const string MainTexStProperty = "_MainTex_ST";
        private const string MainScrollRotateProperty = "_MainTex_ScrollRotate";
        private const string MainColorProperty = "_Color";
        private const string MainTexHsvgProperty = "_MainTexHSVG";
        private const string MainGradationStrengthProperty = "_MainGradationStrength";
        private const string MainGradationTexProperty = "_MainGradationTex";
        private const string MainColorAdjustMaskProperty = "_MainColorAdjustMask";

        private const string AlphaMaskModeProperty = "_AlphaMaskMode";
        private const string AlphaMaskProperty = "_AlphaMask";
        private const string AlphaMaskStProperty = "_AlphaMask_ST";
        private const string AlphaMaskScaleProperty = "_AlphaMaskScale";
        private const string AlphaMaskValueProperty = "_AlphaMaskValue";
        private const string AlphaMaskBakerKeyword = "_ALPHAMASK";
        private const float AlphaMaskModeReplace = 1f;
        private const float AlphaMaskModeMultiply = 2f;
        private const float AlphaMaskModeAdd = 3f;
        private const float AlphaMaskModeSubtract = 4f;

        private const string FurVectorProperty = "_FurVector";
        private const string GemChromaticAberrationProperty = "_GemChromaticAberration";
        private const string OutlinePassName = "FORWARD_OUTLINE";

        private const string OutlineTexProperty = "_OutlineTex";
        private const string OutlineTexHsvgProperty = "_OutlineTexHSVG";

        private const string Layer2nd = "2nd";
        private const string Layer3rd = "3rd";

        /// <summary>
        /// The HSVG value that lilToon treats as no adjustment.
        /// </summary>
        private static readonly Vector4 DefaultHsvg = new Vector4(0f, 1f, 1f, 1f);

        private static readonly string[] MainBakeInputProperties =
        {
            MainTexProperty,
            MainTexHsvgProperty,
            MainGradationStrengthProperty,
            MainGradationTexProperty,
            MainColorAdjustMaskProperty,
        };

        private static readonly string[] LayerFloatPropertyFormats =
        {
            "_Main{0}TexAngle",
            "_Main{0}TexIsDecal",
            "_Main{0}TexIsLeftOnly",
            "_Main{0}TexIsRightOnly",
            "_Main{0}TexShouldCopy",
            "_Main{0}TexShouldFlipMirror",
            "_Main{0}TexShouldFlipCopy",
            "_Main{0}TexIsMSDF",
            "_Main{0}TexBlendMode",
        };

        private static readonly string[] LayerVectorPropertyFormats =
        {
            "_Main{0}TexDecalAnimation",
            "_Main{0}TexDecalSubParam",
        };

        // When any of these properties is animated the layer is not baked. None of them is in the
        // lists that ConfigureOverlayLayer copies to the baker material. The layer ST reaches the
        // baker through SetTextureScale and SetTextureOffset in CopyLayerTexture, and the baker
        // shader cannot reproduce the others at all. Those are scroll and rotation, UV modes
        // other than uv0, and the layer features that HasUnbakeableLayerFeature checks, including
        // the alpha mode.
        private static readonly string[] LayerAnimationVetoPropertyFormats =
        {
            "_Main{0}Tex_ST",
            "_Main{0}Tex_ScrollRotate",
            "_Main{0}Tex_UVMode",
            "_Main{0}TexAlphaMode",
            "_Main{0}DissolveParams",
            "_Main{0}EnableLighting",
            "_Main{0}DistanceFade",
            "_Main{0}Tex_Cull",
            "_AudioLink2Main{0}",
        };

        private static readonly string[] AlphaMaskBakeInputProperties =
        {
            MainTexProperty,
            AlphaMaskProperty,
            AlphaMaskStProperty,
            AlphaMaskModeProperty,
            AlphaMaskScaleProperty,
            AlphaMaskValueProperty,
        };

        private static readonly string[] OutlineBakeInputProperties =
        {
            OutlineTexProperty,
            OutlineTexHsvgProperty,
        };

        private readonly Shader _bakerShader;
        private readonly bool _reuseBakedMainTextureForOutline;

        private readonly Dictionary<(Texture2D Source, string Key), Texture2D> _bakeCache =
            new Dictionary<(Texture2D, string), Texture2D>();

        public LilToonTextureBaker(bool reuseBakedMainTextureForOutline = false)
        {
            _reuseBakedMainTextureForOutline = reuseBakedMainTextureForOutline;
            var version = GetLilToonVersion();

            // Without a graphics device (-batchmode -nographics), Blit and ReadPixels return
            // undefined data, so baking would replace textures with garbage and report no error.
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                if (version.HasValue)
                {
                    Debug.LogWarning(
                        "[LAC Texture Compressor] No graphics device is available "
                            + "(-nographics); texture baking is disabled for this build."
                    );
                }
                return;
            }

            if (version.HasValue && version.Value > SupportedVersionMax)
            {
                Debug.LogWarning(
                    "[LAC Texture Compressor] lilToon version "
                        + $"{version.Value} is newer than the tested version "
                        + $"({SupportedVersionMax}). Texture baking is disabled for this build."
                );
                return;
            }

            var shader = Shader.Find(BakerShaderName);
            _bakerShader = shader != null && shader.isSupported ? shader : null;

            if (version.HasValue && _bakerShader == null)
            {
                Debug.LogWarning(
                    "[LAC Texture Compressor] lilToon is installed, but the baker shader "
                        + $"'{BakerShaderName}' was not found or is not supported. "
                        + "Texture baking is disabled for this build."
                );
            }

            // Baking an unknown lilToon (shaders present, C# constants missing) would run with
            // no version guard at all, so treat it as untested instead.
            if (_bakerShader != null && !version.HasValue)
            {
                _bakerShader = null;
                Debug.LogWarning(
                    "[LAC Texture Compressor] The lilToon baker shader is present, but "
                        + "lilToon's version constant could not be read, so the "
                        + "supported-version guard cannot run. Texture baking is disabled "
                        + "for this build."
                );
            }
        }

        public bool IsAvailable => _bakerShader != null;

        private enum BakeOutcome
        {
            NotApplicable,
            Baked,
            SkippedByAnimation,
        }

        public LilToonBakeResult Bake(
            Material material,
            IReadOnlyCollection<string> animatedProperties,
            Func<Texture2D, string, bool> canReplaceTexture,
            Func<Texture2D, bool> isProtectedTexture
        )
        {
            if (
                !IsAvailable
                || material == null
                || material.shader == null
                || animatedProperties == null
            )
                return default;

            if (!IsLilToonShader(material.shader))
                return default;

            var originalMainTexture = GetTexture(material, MainTexProperty) as Texture2D;
            var originalOutlineTexture = GetTexture(material, OutlineTexProperty) as Texture2D;

            // The main and alpha-mask bakes run first so the outline can reuse their final output.
            // Reusing it is an opt-in setting and changes how the outline looks. The outline still
            // applies its own tone correction at runtime.
            var outcomes = new[]
            {
                BakeMainTexture(
                    material,
                    animatedProperties,
                    canReplaceTexture,
                    isProtectedTexture
                ),
                BakeAlphaMask(material, animatedProperties, canReplaceTexture, isProtectedTexture),
                _reuseBakedMainTextureForOutline
                && TryReuseBakedMainTextureForOutline(
                    material,
                    originalMainTexture,
                    originalOutlineTexture,
                    animatedProperties,
                    canReplaceTexture,
                    isProtectedTexture
                )
                    ? BakeOutcome.Baked
                    : BakeOutlineTexture(
                        material,
                        animatedProperties,
                        canReplaceTexture,
                        isProtectedTexture
                    ),
            };

            int bakedSlots = 0;
            int skippedByAnimation = 0;
            foreach (var outcome in outcomes)
            {
                if (outcome == BakeOutcome.Baked)
                    bakedSlots++;
                else if (outcome == BakeOutcome.SkippedByAnimation)
                    skippedByAnimation++;
            }

            return new LilToonBakeResult(bakedSlots, skippedByAnimation);
        }

        /// <summary>
        /// Gives the outline slot the final main bake when it held the same texture as the main
        /// slot before baking. Other slots that read that texture, such as backlighting, keep the
        /// original.
        /// </summary>
        internal static bool TryReuseBakedMainTextureForOutline(
            Material material,
            Texture2D originalMainTexture,
            Texture2D originalOutlineTexture,
            IReadOnlyCollection<string> animatedProperties,
            Func<Texture2D, string, bool> canReplaceTexture,
            Func<Texture2D, bool> isProtectedTexture
        )
        {
            if (
                material == null
                || originalMainTexture == null
                || originalOutlineTexture != originalMainTexture
                || animatedProperties == null
                || !material.HasProperty(MainTexProperty)
                || !material.HasProperty(OutlineTexProperty)
                || material.GetTexture(OutlineTexProperty) != originalOutlineTexture
                || !(material.GetTexture(MainTexProperty) is Texture2D bakedMain)
                || bakedMain == originalMainTexture
            )
                return false;

            if (
                HasAnimatedOutlineBakeInput(animatedProperties)
                || animatedProperties.Contains(MainTexProperty)
                || animatedProperties.Contains(MainTexStProperty)
                || animatedProperties.Contains(MainScrollRotateProperty)
                || animatedProperties.Contains("_OutlineTex_ST")
                || animatedProperties.Contains("_OutlineTex_ScrollRotate")
                || material.GetTextureScale(MainTexProperty)
                    != material.GetTextureScale(OutlineTexProperty)
                || material.GetTextureOffset(MainTexProperty)
                    != material.GetTextureOffset(OutlineTexProperty)
                || (isProtectedTexture != null && isProtectedTexture(originalMainTexture))
                || (
                    canReplaceTexture != null
                    && !canReplaceTexture(originalMainTexture, OutlineTexProperty)
                )
            )
                return false;

            material.SetTexture(OutlineTexProperty, bakedMain);
            UpdateMainTextureAliases(
                material,
                originalMainTexture,
                bakedMain,
                animatedProperties,
                canReplaceTexture
            );
            return true;
        }

        // lilToon's inspector mirrors _MainTex into these compatibility properties. Keep
        // declared lilToon aliases in sync so the collector compresses the shared bake once.
        // Shader switching can also leave undeclared aliases behind, and those stale entries are
        // removed.
        private static void UpdateMainTextureAliases(
            Material material,
            Texture2D source,
            Texture2D bakedMain,
            IReadOnlyCollection<string> animatedProperties,
            Func<Texture2D, string, bool> canReplaceTexture
        )
        {
            using var serialized = new UnityEditor.SerializedObject(material);
            var textures = serialized.FindProperty("m_SavedProperties.m_TexEnvs");
            if (textures == null || !textures.isArray)
                return;

            for (int i = textures.arraySize - 1; i >= 0; i--)
            {
                var entry = textures.GetArrayElementAtIndex(i);
                string name = entry.FindPropertyRelative("first").stringValue;
                if (
                    (name != "_BaseMap" && name != "_BaseColorMap")
                    || animatedProperties.Contains(name)
                    || animatedProperties.Contains(name + "_ST")
                    || entry.FindPropertyRelative("second.m_Texture").objectReferenceValue != source
                )
                    continue;

                if (material.HasProperty(name))
                {
                    if (
                        IsLilToonShader(material.shader)
                        && (canReplaceTexture == null || canReplaceTexture(source, name))
                    )
                        entry.FindPropertyRelative("second.m_Texture").objectReferenceValue =
                            bakedMain;
                }
                else
                {
                    textures.DeleteArrayElementAtIndex(i);
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private BakeOutcome BakeMainTexture(
            Material material,
            IReadOnlyCollection<string> animatedProperties,
            Func<Texture2D, string, bool> canReplaceTexture,
            Func<Texture2D, bool> isProtectedTexture
        )
        {
            if (!HasBakeableColorAdjustments(material))
                return BakeOutcome.NotApplicable;

            var mainTexture = GetTexture(material, MainTexProperty) as Texture2D;
            if (mainTexture == null)
                return BakeOutcome.NotApplicable;

            if (!IsDefaultTilingOffset(material, MainTexProperty))
                return BakeOutcome.NotApplicable;

            if (canReplaceTexture != null && !canReplaceTexture(mainTexture, MainTexProperty))
                return BakeOutcome.NotApplicable;

            if (isProtectedTexture != null && isProtectedTexture(mainTexture))
                return BakeOutcome.NotApplicable;

            if (HasProtectedMainBakeInput(material, isProtectedTexture))
                return BakeOutcome.NotApplicable;

            if (HasAnimatedMainBakeInput(animatedProperties))
                return BakeOutcome.SkippedByAnimation;

            var (bake2nd, bake3rd, layersVetoedByAnimation) = SelectOverlayLayersToBake(
                material,
                animatedProperties,
                isProtectedTexture
            );

            if (!HasNonLayerAdjustments(material) && !bake2nd && !bake3rd)
                return layersVetoedByAnimation
                    ? BakeOutcome.SkippedByAnimation
                    : BakeOutcome.NotApplicable;

            var baked = BakeTexture(
                mainTexture,
                BuildMainBakeKey(material, bake2nd, bake3rd),
                baker => ConfigureMainBaker(material, baker, mainTexture, bake2nd, bake3rd)
            );
            if (baked == null)
                return BakeOutcome.NotApplicable;

            material.SetTexture(MainTexProperty, baked);
            material.SetVector(MainTexHsvgProperty, DefaultHsvg);
            material.SetFloat(MainGradationStrengthProperty, 0f);
            material.SetTexture(MainGradationTexProperty, null);
            material.SetTexture(MainColorAdjustMaskProperty, null);

            if (bake2nd)
                ClearOverlayLayer(material, Layer2nd);
            if (bake3rd)
                ClearOverlayLayer(material, Layer3rd);

            return BakeOutcome.Baked;
        }

        /// <summary>
        /// False when the shader does not declare the adjustment properties at all, as with
        /// lilToon Lite.
        /// </summary>
        public static bool HasBakeableColorAdjustments(Material material)
        {
            if (material == null || !material.HasProperty(MainTexHsvgProperty))
                return false;

            if (IsFurOrGemVariant(material))
                return false;

            return HasNonLayerAdjustments(material)
                || IsOverlayLayerEnabled(material, Layer2nd)
                || IsOverlayLayerEnabled(material, Layer3rd);
        }

        /// <summary>
        /// Layer toggles and layer properties are not checked here. They are checked per layer in
        /// <see cref="SelectOverlayLayersToBake"/>, so an animated layer is only left out of the
        /// bake and does not stop the main bake.
        /// </summary>
        public static bool HasAnimatedMainBakeInput(IReadOnlyCollection<string> animatedProperties)
        {
            return AnyAnimated(animatedProperties, MainBakeInputProperties);
        }

        /// <summary>
        /// True when the gradation map or the color-adjust mask is protected or is not a
        /// Texture2D, for example a CustomRenderTexture whose content changes at runtime. The main
        /// bake reads both textures and then clears their slots.
        /// </summary>
        public static bool HasProtectedMainBakeInput(
            Material material,
            Func<Texture2D, bool> isProtectedTexture
        )
        {
            return IsBlockedInputSlot(material, MainGradationTexProperty, isProtectedTexture)
                || IsBlockedInputSlot(material, MainColorAdjustMaskProperty, isProtectedTexture);
        }

        private static bool HasNonLayerAdjustments(Material material)
        {
            return material.GetVector(MainTexHsvgProperty) != DefaultHsvg
                || GetFloat(material, MainGradationStrengthProperty, 0f) != 0f;
        }

        /// <summary>
        /// Decides which overlay layers the main bake may composite into the main texture.
        /// </summary>
        /// <remarks>
        /// Layers are baked only while <c>_Color</c> is white and not animated. At runtime lilToon
        /// applies <c>_Color</c> to the main layer before it composites the 2nd and 3rd layers, so
        /// a layer baked under a non-white tint would be tinted as well. The main UV also has to
        /// stay still, because the layers sample coordinates based on uv0 while the main texture
        /// uses uvMain. If the main ST is animated or the main scroll or rotation is active, a
        /// baked layer would move along with the main texture. lilToon composites the 2nd layer
        /// before the 3rd, so the 3rd layer is baked only when the 2nd is baked too, or when the
        /// 2nd is off and its toggle is not animated. Baking the 3rd under a live 2nd would
        /// reverse that order. <c>VetoedByAnimation</c> is true when no layer is baked but at
        /// least one would have been if nothing were animated, which lets the caller count a main
        /// bake that had only layers to bake as skipped because of animation.
        /// </remarks>
        public static (
            bool Bake2nd,
            bool Bake3rd,
            bool VetoedByAnimation
        ) SelectOverlayLayersToBake(
            Material material,
            IReadOnlyCollection<string> animatedProperties,
            Func<Texture2D, bool> isProtectedTexture
        )
        {
            bool layersAllowedStatic =
                GetColor(material, MainColorProperty, Color.white) == Color.white
                && GetVector(material, MainScrollRotateProperty, Vector4.zero) == Vector4.zero;
            if (!layersAllowedStatic)
                return (false, false, false);

            bool layer2ndEnabled = IsOverlayLayerEnabled(material, Layer2nd);
            bool canBake2ndIgnoringAnimation = CanBakeOverlayLayerIgnoringAnimation(
                material,
                isProtectedTexture,
                Layer2nd
            );
            bool canBake3rdIgnoringAnimation = CanBakeOverlayLayerIgnoringAnimation(
                material,
                isProtectedTexture,
                Layer3rd
            );
            bool bake3rdIgnoringAnimation =
                canBake3rdIgnoringAnimation && (canBake2ndIgnoringAnimation || !layer2ndEnabled);
            bool anyBakeIgnoringAnimation = canBake2ndIgnoringAnimation || bake3rdIgnoringAnimation;

            bool mainLevelAnimationVeto =
                animatedProperties.Contains(MainColorProperty)
                || animatedProperties.Contains(MainTexStProperty)
                || animatedProperties.Contains(MainScrollRotateProperty);
            if (mainLevelAnimationVeto)
                return (false, false, anyBakeIgnoringAnimation);

            bool bake2nd =
                canBake2ndIgnoringAnimation
                && !HasAnimatedOverlayLayerInput(animatedProperties, Layer2nd);
            bool secondPermanentlyAbsent =
                !layer2ndEnabled && !animatedProperties.Contains(UseLayerProperty(Layer2nd));
            bool bake3rd =
                canBake3rdIgnoringAnimation
                && !HasAnimatedOverlayLayerInput(animatedProperties, Layer3rd)
                && (bake2nd || secondPermanentlyAbsent);

            bool vetoedByAnimation = anyBakeIgnoringAnimation && !bake2nd && !bake3rd;

            return (bake2nd, bake3rd, vetoedByAnimation);
        }

        /// <summary>
        /// True when the layer is enabled, samples uv0 as the baker shader does, and has no
        /// protected input, no change over shader time and no feature the baker shader cannot
        /// reproduce. The caller checks animation separately so it can count skips caused by
        /// animation.
        /// </summary>
        private static bool CanBakeOverlayLayerIgnoringAnimation(
            Material material,
            Func<Texture2D, bool> isProtectedTexture,
            string layer
        )
        {
            return IsOverlayLayerEnabled(material, layer)
                && GetFloat(material, LayerUVModeProperty(layer), 0f) == 0f
                && !HasProtectedOverlayLayerInput(material, isProtectedTexture, layer)
                && !HasTimeAnimatedLayer(material, layer)
                && !HasUnbakeableLayerFeature(material, layer);
        }

        /// <summary>
        /// True when the layer uses dissolve, reduced lighting, distance fade, per-layer culling,
        /// AudioLink alpha modulation or a non-default alpha mode, which lilToon's baker shader
        /// does not reproduce. Baking such a layer would composite it without the feature and then
        /// clear the slot, so the effect would disappear without any warning.
        /// </summary>
        public static bool HasUnbakeableLayerFeature(Material material, string layer)
        {
            return GetVector(material, LayerDissolveParamsProperty(layer), Vector4.zero).x != 0f
                || GetFloat(material, LayerEnableLightingProperty(layer), 1f) != 1f
                || GetVector(material, LayerDistanceFadeProperty(layer), Vector4.zero).z != 0f
                || GetFloat(material, LayerCullProperty(layer), 0f) != 0f
                || GetFloat(material, LayerAudioLinkProperty(layer), 0f) != 0f
                || GetFloat(material, LayerAlphaModeProperty(layer), 0f) != 0f;
        }

        /// <summary>
        /// True when the layer changes over shader time without any animation clip, through a
        /// decal flipbook with more than one frame and a non-zero frame rate or through a non-zero
        /// UV scroll or rotation. Baking such a layer would freeze it at whatever frame the build
        /// rendered. lilToon's baker does not reproduce scroll or rotation either, so any
        /// non-zero value would also make the bake inexact.
        /// </summary>
        public static bool HasTimeAnimatedLayer(Material material, string layer)
        {
            Vector4 decalAnimation = GetVector(
                material,
                LayerDecalAnimationProperty(layer),
                new Vector4(1f, 1f, 1f, 30f)
            );
            if (decalAnimation.z > 1f && decalAnimation.w != 0f)
                return true;

            return GetVector(material, LayerScrollRotateProperty(layer), Vector4.zero)
                != Vector4.zero;
        }

        private static bool HasAnimatedOverlayLayerInput(
            IReadOnlyCollection<string> animatedProperties,
            string layer
        )
        {
            if (
                animatedProperties.Contains(UseLayerProperty(layer))
                || animatedProperties.Contains(LayerColorProperty(layer))
                || animatedProperties.Contains(LayerTexProperty(layer))
                || animatedProperties.Contains(LayerBlendMaskProperty(layer))
            )
                return true;

            foreach (var format in LayerFloatPropertyFormats)
            {
                if (animatedProperties.Contains(string.Format(format, layer)))
                    return true;
            }

            foreach (var format in LayerVectorPropertyFormats)
            {
                if (animatedProperties.Contains(string.Format(format, layer)))
                    return true;
            }

            foreach (var format in LayerAnimationVetoPropertyFormats)
            {
                if (animatedProperties.Contains(string.Format(format, layer)))
                    return true;
            }

            return false;
        }

        private static bool HasProtectedOverlayLayerInput(
            Material material,
            Func<Texture2D, bool> isProtectedTexture,
            string layer
        )
        {
            return IsBlockedInputSlot(material, LayerTexProperty(layer), isProtectedTexture)
                || IsBlockedInputSlot(material, LayerBlendMaskProperty(layer), isProtectedTexture);
        }

        /// <summary>
        /// True when a bake must not read and clear the slot's texture. That is the case for a
        /// texture that is not a Texture2D, such as a CustomRenderTexture whose live content the
        /// bake would freeze to one frame, and for a Texture2D that
        /// <paramref name="isProtectedTexture"/> reports as protected.
        /// </summary>
        private static bool IsBlockedInputSlot(
            Material material,
            string property,
            Func<Texture2D, bool> isProtectedTexture
        )
        {
            var texture = GetTexture(material, property);
            if (texture == null)
                return false;

            if (!(texture is Texture2D texture2D))
                return true;

            return isProtectedTexture != null && isProtectedTexture(texture2D);
        }

        private static void ConfigureMainBaker(
            Material material,
            Material baker,
            Texture2D mainTexture,
            bool bake2nd,
            bool bake3rd
        )
        {
            baker.SetColor(MainColorProperty, Color.white);
            baker.SetVector(MainTexHsvgProperty, material.GetVector(MainTexHsvgProperty));
            baker.SetFloat(
                MainGradationStrengthProperty,
                GetFloat(material, MainGradationStrengthProperty, 0f)
            );
            baker.SetTexture(
                MainGradationTexProperty,
                GetTexture(material, MainGradationTexProperty)
            );
            baker.SetTexture(
                MainColorAdjustMaskProperty,
                GetTexture(material, MainColorAdjustMaskProperty)
            );
            baker.SetTexture(MainTexProperty, mainTexture);

            if (bake2nd)
                ConfigureOverlayLayer(material, baker, Layer2nd);
            if (bake3rd)
                ConfigureOverlayLayer(material, baker, Layer3rd);
        }

        private static void ConfigureOverlayLayer(Material material, Material baker, string layer)
        {
            baker.SetFloat(
                UseLayerProperty(layer),
                GetFloat(material, UseLayerProperty(layer), 1f)
            );
            baker.SetColor(
                LayerColorProperty(layer),
                GetColor(material, LayerColorProperty(layer), Color.white)
            );

            foreach (var format in LayerFloatPropertyFormats)
            {
                string name = string.Format(format, layer);
                baker.SetFloat(name, GetFloat(material, name, 0f));
            }

            foreach (var format in LayerVectorPropertyFormats)
            {
                string name = string.Format(format, layer);
                baker.SetVector(name, GetVector(material, name, Vector4.zero));
            }

            CopyLayerTexture(material, baker, LayerTexProperty(layer));
            CopyLayerTexture(material, baker, LayerBlendMaskProperty(layer));
        }

        private static void CopyLayerTexture(Material material, Material baker, string name)
        {
            if (!material.HasProperty(name))
            {
                baker.SetTexture(name, Texture2D.whiteTexture);
                return;
            }

            var texture = material.GetTexture(name);
            baker.SetTexture(name, texture != null ? texture : Texture2D.whiteTexture);
            baker.SetTextureScale(name, material.GetTextureScale(name));
            baker.SetTextureOffset(name, material.GetTextureOffset(name));
        }

        private static void ClearOverlayLayer(Material material, string layer)
        {
            material.SetFloat(UseLayerProperty(layer), 0f);
            material.SetTexture(LayerTexProperty(layer), null);
            material.SetTexture(LayerBlendMaskProperty(layer), null);
        }

        private static string BuildMainBakeKey(Material material, bool bake2nd, bool bake3rd)
        {
            var key = new StringBuilder("main");
            key.Append('|').Append(material.GetVector(MainTexHsvgProperty).ToString("R"));
            key.Append('|')
                .Append(GetFloat(material, MainGradationStrengthProperty, 0f).ToString("R"));
            AppendTextureKey(key, material, MainGradationTexProperty);
            AppendTextureKey(key, material, MainColorAdjustMaskProperty);

            if (bake2nd)
                AppendOverlayLayerKey(key, material, Layer2nd);
            if (bake3rd)
                AppendOverlayLayerKey(key, material, Layer3rd);

            return key.ToString();
        }

        private static void AppendOverlayLayerKey(
            StringBuilder key,
            Material material,
            string layer
        )
        {
            key.Append('|').Append(layer);
            key.Append('|')
                .Append(GetColor(material, LayerColorProperty(layer), Color.white).ToString("R"));

            foreach (var format in LayerFloatPropertyFormats)
            {
                key.Append('|')
                    .Append(GetFloat(material, string.Format(format, layer), 0f).ToString("R"));
            }

            foreach (var format in LayerVectorPropertyFormats)
            {
                key.Append('|')
                    .Append(
                        GetVector(material, string.Format(format, layer), Vector4.zero)
                            .ToString("R")
                    );
            }

            AppendTextureKey(key, material, LayerTexProperty(layer));
            AppendTextureKey(key, material, LayerBlendMaskProperty(layer));
        }

        private BakeOutcome BakeAlphaMask(
            Material material,
            IReadOnlyCollection<string> animatedProperties,
            Func<Texture2D, string, bool> canReplaceTexture,
            Func<Texture2D, bool> isProtectedTexture
        )
        {
            if (!HasBakeableAlphaMask(material))
                return BakeOutcome.NotApplicable;

            var mainTexture = GetTexture(material, MainTexProperty) as Texture2D;
            if (mainTexture == null)
                return BakeOutcome.NotApplicable;

            if (!IsDefaultTilingOffset(material, MainTexProperty))
                return BakeOutcome.NotApplicable;

            if (canReplaceTexture != null && !canReplaceTexture(mainTexture, MainTexProperty))
                return BakeOutcome.NotApplicable;

            if (isProtectedTexture != null && isProtectedTexture(mainTexture))
                return BakeOutcome.NotApplicable;

            if (IsBlockedInputSlot(material, AlphaMaskProperty, isProtectedTexture))
                return BakeOutcome.NotApplicable;

            if (HasLayerAlphaModeBeforeAlphaMask(material))
                return BakeOutcome.NotApplicable;

            if (HasAnimatedAlphaMaskBakeInput(animatedProperties))
                return BakeOutcome.SkippedByAnimation;

            if (
                AlphaMaskBakeDependsOnMainColorAlpha(material)
                && animatedProperties.Contains(MainColorProperty)
            )
                return BakeOutcome.SkippedByAnimation;

            if (HasAnimatedLayerAlphaMode(material, animatedProperties))
                return BakeOutcome.SkippedByAnimation;

            float mode = GetFloat(material, AlphaMaskModeProperty, 0f);
            if (
                (mode == AlphaMaskModeAdd || mode == AlphaMaskModeSubtract)
                && GetColor(material, MainColorProperty, Color.white).a != 1f
            )
                return BakeOutcome.NotApplicable;

            var baked = BakeTexture(
                mainTexture,
                BuildAlphaMaskBakeKey(material),
                baker =>
                {
                    baker.EnableKeyword(AlphaMaskBakerKeyword);
                    baker.SetColor(MainColorProperty, Color.white);
                    baker.SetVector(MainTexHsvgProperty, DefaultHsvg);
                    baker.SetFloat(AlphaMaskModeProperty, mode);
                    baker.SetFloat(
                        AlphaMaskScaleProperty,
                        GetFloat(material, AlphaMaskScaleProperty, 1f)
                    );
                    baker.SetFloat(
                        AlphaMaskValueProperty,
                        GetFloat(material, AlphaMaskValueProperty, 0f)
                    );
                    baker.SetTexture(MainTexProperty, mainTexture);
                    baker.SetTexture(AlphaMaskProperty, GetTexture(material, AlphaMaskProperty));
                }
            );
            if (baked == null)
                return BakeOutcome.NotApplicable;

            material.SetTexture(MainTexProperty, baked);
            material.SetFloat(AlphaMaskModeProperty, 0f);
            material.SetTexture(AlphaMaskProperty, null);
            material.SetFloat(AlphaMaskValueProperty, 0f);
            if (mode == AlphaMaskModeReplace && material.HasProperty(MainColorProperty))
            {
                var color = GetColor(material, MainColorProperty, Color.white);
                color.a = 1f;
                material.SetColor(MainColorProperty, color);
            }
            return BakeOutcome.Baked;
        }

        /// <summary>
        /// True when the alpha-mask mode is on and a mask is assigned with default tiling and
        /// offset. False when the shader does not declare the alpha-mask properties, and for fur,
        /// gem and outline variants.
        /// </summary>
        public static bool HasBakeableAlphaMask(Material material)
        {
            if (
                material == null
                || !material.HasProperty(AlphaMaskModeProperty)
                || !material.HasProperty(AlphaMaskProperty)
            )
                return false;

            if (IsFurOrGemVariant(material) || HasOutlinePass(material))
                return false;

            if (material.GetFloat(AlphaMaskModeProperty) == 0f)
                return false;

            if (material.GetTexture(AlphaMaskProperty) == null)
                return false;

            return IsDefaultTilingOffset(material, AlphaMaskProperty);
        }

        public static bool HasAnimatedAlphaMaskBakeInput(
            IReadOnlyCollection<string> animatedProperties
        )
        {
            return AnyAnimated(animatedProperties, AlphaMaskBakeInputProperties);
        }

        /// <summary>
        /// lilToon applies layer alpha modes before the alpha mask; folding the mask into
        /// <c>_MainTex</c> would reverse that order.
        /// </summary>
        public static bool HasLayerAlphaModeBeforeAlphaMask(Material material)
        {
            return HasLayerAlphaMode(material, Layer2nd) || HasLayerAlphaMode(material, Layer3rd);
        }

        public static bool HasAnimatedLayerAlphaMode(
            Material material,
            IReadOnlyCollection<string> animatedProperties
        )
        {
            return IsLayerAlphaModeAnimated(material, animatedProperties, Layer2nd)
                || IsLayerAlphaModeAnimated(material, animatedProperties, Layer3rd);
        }

        private static bool HasLayerAlphaMode(Material material, string layer)
        {
            return IsOverlayLayerEnabled(material, layer)
                && GetFloat(material, LayerAlphaModeProperty(layer), 0f) != 0f;
        }

        private static bool IsLayerAlphaModeAnimated(
            Material material,
            IReadOnlyCollection<string> animatedProperties,
            string layer
        )
        {
            if (animatedProperties.Contains(LayerAlphaModeProperty(layer)))
                return true;

            return animatedProperties.Contains(UseLayerProperty(layer))
                && GetFloat(material, LayerAlphaModeProperty(layer), 0f) != 0f;
        }

        public static bool AlphaMaskBakeDependsOnMainColorAlpha(Material material)
        {
            return material != null
                && GetFloat(material, AlphaMaskModeProperty, 0f) != AlphaMaskModeMultiply;
        }

        private static string BuildAlphaMaskBakeKey(Material material)
        {
            var key = new StringBuilder("alpha");
            key.Append('|').Append(GetFloat(material, AlphaMaskModeProperty, 0f).ToString("R"));
            key.Append('|').Append(GetFloat(material, AlphaMaskScaleProperty, 1f).ToString("R"));
            key.Append('|').Append(GetFloat(material, AlphaMaskValueProperty, 0f).ToString("R"));
            AppendTextureKey(key, material, AlphaMaskProperty);
            return key.ToString();
        }

        private BakeOutcome BakeOutlineTexture(
            Material material,
            IReadOnlyCollection<string> animatedProperties,
            Func<Texture2D, string, bool> canReplaceTexture,
            Func<Texture2D, bool> isProtectedTexture
        )
        {
            if (!HasBakeableOutline(material))
                return BakeOutcome.NotApplicable;

            var outlineTexture = GetTexture(material, OutlineTexProperty) as Texture2D;
            if (outlineTexture == null)
                return BakeOutcome.NotApplicable;

            if (canReplaceTexture != null && !canReplaceTexture(outlineTexture, OutlineTexProperty))
                return BakeOutcome.NotApplicable;

            if (isProtectedTexture != null && isProtectedTexture(outlineTexture))
                return BakeOutcome.NotApplicable;

            if (HasAnimatedOutlineBakeInput(animatedProperties))
                return BakeOutcome.SkippedByAnimation;

            Vector4 outlineHsvg = material.GetVector(OutlineTexHsvgProperty);
            var baked = BakeTexture(
                outlineTexture,
                "outline|" + outlineHsvg.ToString("R"),
                baker =>
                {
                    baker.SetColor(MainColorProperty, Color.white);
                    baker.SetVector(MainTexHsvgProperty, outlineHsvg);
                    baker.SetTexture(MainTexProperty, outlineTexture);
                }
            );
            if (baked == null)
                return BakeOutcome.NotApplicable;

            material.SetTexture(OutlineTexProperty, baked);
            material.SetVector(OutlineTexHsvgProperty, DefaultHsvg);
            return BakeOutcome.Baked;
        }

        /// <summary>
        /// True when an outline texture is assigned with default tiling and offset and its tone
        /// correction is not the neutral value.
        /// </summary>
        public static bool HasBakeableOutline(Material material)
        {
            return material != null
                && material.HasProperty(OutlineTexProperty)
                && material.HasProperty(OutlineTexHsvgProperty)
                && material.GetTexture(OutlineTexProperty) != null
                && material.GetVector(OutlineTexHsvgProperty) != DefaultHsvg
                && IsDefaultTilingOffset(material, OutlineTexProperty);
        }

        public static bool HasAnimatedOutlineBakeInput(
            IReadOnlyCollection<string> animatedProperties
        )
        {
            return AnyAnimated(animatedProperties, OutlineBakeInputProperties);
        }

        /// <summary>
        /// Destroys baked textures that no material references anymore. A bake loses its last
        /// reference when a later bake replaces it, as when the alpha-mask bake runs on a main
        /// texture that was just baked, or when the pipeline swaps in a compressed copy. Without
        /// this, the full-resolution RGBA32 textures would stay in memory until the next domain
        /// reload. Call it only after the build has finished with the bake outputs, including the
        /// remapping of animation references. Each cache entry holds its own newly created
        /// texture, so one pass over the cache is enough.
        /// </summary>
        public void DestroyOrphanedBakes(IEnumerable<Material> materials)
        {
            if (_bakeCache.Count == 0)
                return;

            var live = CollectLiveTextures(materials);
            foreach (var entry in _bakeCache.ToList())
            {
                if (entry.Value != null && live.Contains(entry.Value))
                    continue;

                _bakeCache.Remove(entry.Key);
                if (entry.Value != null)
                    UnityEngine.Object.DestroyImmediate(entry.Value);
            }
        }

        public static HashSet<Texture2D> CollectLiveTextures(IEnumerable<Material> materials)
        {
            var live = new HashSet<Texture2D>();
            foreach (var material in materials)
            {
                if (material == null || material.shader == null)
                    continue;

                foreach (var name in material.GetTexturePropertyNames())
                {
                    if (material.GetTexture(name) is Texture2D texture)
                        live.Add(texture);
                }
            }
            return live;
        }

        private Texture2D BakeTexture(Texture2D source, string key, Action<Material> configure)
        {
            if (_bakeCache.TryGetValue((source, key), out var cached) && cached != null)
                return cached;

            Texture2D baked;
            var baker = new Material(_bakerShader);
            try
            {
                configure(baker);
                baked = BlitBake(source, baker);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(baker);
            }

            if (baked == null)
                return null;

            baked.name = source.name + "_baked";
            ObjectRegistry.RegisterReplacedObject(source, baked);
            _bakeCache[(source, key)] = baked;
            return baked;
        }

        /// <summary>
        /// Runs the baker material over the source texture and reads the result back into a new
        /// readable RGBA32 texture. The RenderTexture uses the Default color space, which is sRGB
        /// in linear projects and raw in gamma projects. The output is flagged sRGB, so sampling
        /// it gives what the baker shader produced. For the rare color source that is flagged
        /// linear, the bytes are re-encoded to sRGB but sample to the same values.
        /// </summary>
        public static Texture2D BlitBake(Texture2D source, Material baker)
        {
            int width = source.width;
            int height = source.height;
            bool mipChain = source.mipmapCount > 1;

            lock (TextureReadback.RenderTextureLock)
            {
                // Graphics.Blit changes RenderTexture.active, and ReadbackToTexture2D only
                // restores the RenderTexture it was given, so the caller's active RenderTexture
                // is saved here before the blit.
                var previousActive = RenderTexture.active;
                var previousSRGBWrite = GL.sRGBWrite;
                RenderTexture rt = null;
                try
                {
                    rt = new RenderTexture(width, height, 0);
                    rt.Create();

                    // Writing to an sRGB RenderTexture only encodes linear values to sRGB while
                    // GL.sRGBWrite is true. Editor IMGUI leaves it false, for example right after
                    // another plugin repaints its progress window in the middle of a build. The
                    // baked texture would then hold linear values under an sRGB flag and look
                    // visibly darker, and no exception would be thrown.
                    GL.sRGBWrite = true;
                    Graphics.Blit(source, rt, baker);

                    var output = TextureReadback.ReadbackToTexture2D(
                        rt,
                        width,
                        height,
                        mipChain,
                        linear: false
                    );
                    TextureReadback.CopyTextureSettings(source, output);
                    return output;
                }
                finally
                {
                    GL.sRGBWrite = previousSRGBWrite;
                    RenderTexture.active = previousActive;
                    if (rt != null)
                    {
                        rt.Release();
                        UnityEngine.Object.DestroyImmediate(rt);
                    }
                }
            }
        }

        private static bool AnyAnimated(
            IReadOnlyCollection<string> animatedProperties,
            string[] properties
        )
        {
            foreach (var property in properties)
            {
                if (animatedProperties.Contains(property))
                    return true;
            }
            return false;
        }

        private static bool IsDefaultTilingOffset(Material material, string property)
        {
            return material.GetTextureScale(property) == Vector2.one
                && material.GetTextureOffset(property) == Vector2.zero;
        }

        private static void AppendTextureKey(StringBuilder key, Material material, string name)
        {
            var texture = GetTexture(material, name);
            key.Append('|').Append(texture != null ? texture.GetInstanceID() : 0);
            if (texture != null)
            {
                key.Append('@').Append(material.GetTextureScale(name).ToString("R"));
                key.Append('+').Append(material.GetTextureOffset(name).ToString("R"));
            }
        }

        private static bool IsOverlayLayerEnabled(Material material, string layer)
        {
            return GetFloat(material, UseLayerProperty(layer), 0f) != 0f;
        }

        private static string UseLayerProperty(string layer) => "_UseMain" + layer + "Tex";

        private static string LayerColorProperty(string layer) => "_Color" + layer;

        private static string LayerTexProperty(string layer) => "_Main" + layer + "Tex";

        private static string LayerBlendMaskProperty(string layer) => "_Main" + layer + "BlendMask";

        private static string LayerDecalAnimationProperty(string layer) =>
            "_Main" + layer + "TexDecalAnimation";

        private static string LayerScrollRotateProperty(string layer) =>
            "_Main" + layer + "Tex_ScrollRotate";

        private static string LayerUVModeProperty(string layer) => "_Main" + layer + "Tex_UVMode";

        private static string LayerDissolveParamsProperty(string layer) =>
            "_Main" + layer + "DissolveParams";

        private static string LayerEnableLightingProperty(string layer) =>
            "_Main" + layer + "EnableLighting";

        private static string LayerDistanceFadeProperty(string layer) =>
            "_Main" + layer + "DistanceFade";

        private static string LayerCullProperty(string layer) => "_Main" + layer + "Tex_Cull";

        private static string LayerAudioLinkProperty(string layer) => "_AudioLink2Main" + layer;

        private static string LayerAlphaModeProperty(string layer) =>
            "_Main" + layer + "TexAlphaMode";

        private static float GetFloat(Material material, string name, float fallback)
        {
            return material.HasProperty(name) ? material.GetFloat(name) : fallback;
        }

        private static Vector4 GetVector(Material material, string name, Vector4 fallback)
        {
            return material.HasProperty(name) ? material.GetVector(name) : fallback;
        }

        private static Color GetColor(Material material, string name, Color fallback)
        {
            return material.HasProperty(name) ? material.GetColor(name) : fallback;
        }

        private static Texture GetTexture(Material material, string name)
        {
            return material.HasProperty(name) ? material.GetTexture(name) : null;
        }

        /// <summary>
        /// The fur and gem passes read <c>_MainTex</c> without the main pass's color adjustments,
        /// layers or alpha mask. The check recognizes those variants by the <c>_FurVector</c> and
        /// <c>_GemChromaticAberration</c> properties, so another lilToon shader that declares
        /// either property would be skipped as well.
        /// </summary>
        private static bool IsFurOrGemVariant(Material material)
        {
            return material.HasProperty(FurVectorProperty)
                || material.HasProperty(GemChromaticAberrationProperty);
        }

        /// <summary>
        /// Outside Opaque mode the outline pass applies the alpha mask too. Opaque outline
        /// variants are skipped as well, leaving their unused mask texture in the build.
        /// </summary>
        private static bool HasOutlinePass(Material material)
        {
            return material.FindPass(OutlinePassName) >= 0;
        }

        private static bool IsLilToonShader(Shader shader)
        {
            if (shader == null)
                return false;
            var name = shader.name;
            return name.Contains("lilToon");
        }

        private static int? GetLilToonVersion()
        {
            var type = OptionalStaticMethod.FindType(LilConstantsTypeName);
            var field = type?.GetField(VersionFieldName, BindingFlags.Public | BindingFlags.Static);
            if (field?.GetValue(null) is int version)
                return version;
            return null;
        }
    }
}
