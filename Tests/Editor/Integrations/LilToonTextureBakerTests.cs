using System;
using System.Collections.Generic;
using dev.limitex.avatar.compressor.editor.texture;
using dev.limitex.avatar.compressor.editor.texture.integrations;
using NUnit.Framework;
using UnityEngine;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class LilToonTextureBakerTests
    {
        private const string BakeTestShaderName = "Hidden/LAC/Tests/LilToonBake";
        private const string SlotTestShaderName = "Hidden/LAC/Tests/UnusedSlot";

        private Material _material;
        private Texture2D _texture;

        [SetUp]
        public void SetUp()
        {
            var shader = Shader.Find(BakeTestShaderName);
            Assert.That(shader, Is.Not.Null, $"Test shader '{BakeTestShaderName}' is missing");
            _material = new Material(shader);
            _texture = new Texture2D(4, 4);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_material);
            UnityEngine.Object.DestroyImmediate(_texture);
        }

        private (bool Bake2nd, bool Bake3rd) SelectLayers(
            IReadOnlyCollection<string> animatedProperties,
            Func<Texture2D, bool> isProtectedTexture = null
        )
        {
            var (bake2nd, bake3rd, _) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                animatedProperties,
                isProtectedTexture
            );
            return (bake2nd, bake3rd);
        }

        [Test]
        public void Constructor_DoesNotThrow_RegardlessOfLilToonPresence()
        {
            Assert.DoesNotThrow(() => new LilToonTextureBaker());
        }

        // The two sentinels below only run when lilToon is installed. They fail when the bridge
        // is broken, so the baker tests are not skipped without anyone noticing.
        // Bake_ReturnsZeroResult_WhenLilToonNotInstalled covers the project without lilToon.

        [Test]
        public void IsAvailable_True_WhenLilToonInstalledWithGraphicsDevice()
        {
            if (Shader.Find("lilToon") == null)
                Assert.Ignore("lilToon is not installed; installed-path sentinel skipped.");
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("No graphics device; the baker deliberately disables itself.");

            Assert.IsTrue(
                new LilToonTextureBaker().IsAvailable,
                "lilToon is installed but the baker is unavailable — the baker shader is "
                    + "missing, the version constant is unreadable, or this lilToon is newer "
                    + "than the tested version and the mapping must be re-checked."
            );
        }

        [Test]
        public void BakerShader_DeclaresAllConfiguredProperties_WhenLilToonInstalled()
        {
            var shader = Shader.Find("Hidden/ltsother_baker");
            if (shader == null)
                Assert.Ignore("lilToon is not installed; shader tripwire skipped.");

            // Keep this list in sync with the properties that LilToonTextureBaker sets on the
            // baker material in ConfigureMainBaker, ConfigureOverlayLayer and BakeAlphaMask. The
            // decal animation properties are left out because some lilToon versions bind them to
            // HLSL uniforms without declaring them in the Properties block.
            var fixedNames = new[]
            {
                "_MainTex",
                "_Color",
                "_MainTexHSVG",
                "_MainGradationStrength",
                "_MainGradationTex",
                "_MainColorAdjustMask",
                "_AlphaMaskMode",
                "_AlphaMask",
                "_AlphaMaskScale",
                "_AlphaMaskValue",
            };
            var layerFormats = new[]
            {
                "_UseMain{0}Tex",
                "_Color{0}",
                "_Main{0}Tex",
                "_Main{0}BlendMask",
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
            var expected = new List<string>(fixedNames);
            foreach (var layer in new[] { "2nd", "3rd" })
            {
                foreach (var format in layerFormats)
                {
                    expected.Add(string.Format(format, layer));
                }
            }

            var declared = new HashSet<string>();
            int count = UnityEditor.ShaderUtil.GetPropertyCount(shader);
            for (int i = 0; i < count; i++)
            {
                declared.Add(UnityEditor.ShaderUtil.GetPropertyName(shader, i));
            }

            foreach (var name in expected)
            {
                Assert.IsTrue(
                    declared.Contains(name),
                    $"The lilToon baker shader no longer declares '{name}'; the property "
                        + "mapping must be re-checked against this lilToon version."
                );
            }
        }

        [Test]
        public void Bake_ReturnsZeroResult_WhenLilToonNotInstalled()
        {
            // The test looks up the lilToon shader and fails with Assert, so a baker that wrongly
            // reports itself as available fails the test instead of skipping it.
            if (Shader.Find("lilToon") != null)
                Assert.Ignore("lilToon installed; absent-package no-op check skipped.");

            var baker = new LilToonTextureBaker();
            Assert.That(
                baker.IsAvailable,
                Is.False,
                "lilToon is not installed (its shader did not resolve), yet the baker reported "
                    + "itself available. The optional-dependency guard is broken."
            );

            var material = new Material(Shader.Find("Standard"));
            var result = baker.Bake(material, Array.Empty<string>(), null, null);

            Assert.AreEqual(0, result.BakedSlots);
            Assert.AreEqual(0, result.SkippedByAnimation);

            UnityEngine.Object.DestroyImmediate(material);
        }

        [Test]
        public void Bake_ReturnsZeroResult_OnNullMaterial()
        {
            var baker = new LilToonTextureBaker();
            var result = baker.Bake(null, Array.Empty<string>(), null, null);

            Assert.AreEqual(0, result.BakedSlots);
            Assert.AreEqual(0, result.SkippedByAnimation);
        }

        [Test]
        public void Bake_ReturnsZeroResult_OnNullShader()
        {
            var baker = new LilToonTextureBaker();
            var material = new Material(Shader.Find("Standard"));
            material.shader = null;

            var result = baker.Bake(material, Array.Empty<string>(), null, null);

            Assert.AreEqual(0, result.BakedSlots);
            Assert.AreEqual(0, result.SkippedByAnimation);

            UnityEngine.Object.DestroyImmediate(material);
        }

        #region HasBakeableColorAdjustments

        [Test]
        public void HasBakeableColorAdjustments_DefaultMaterial_ReturnsFalse()
        {
            Assert.IsFalse(LilToonTextureBaker.HasBakeableColorAdjustments(_material));
        }

        [Test]
        public void HasBakeableColorAdjustments_NullMaterial_ReturnsFalse()
        {
            Assert.IsFalse(LilToonTextureBaker.HasBakeableColorAdjustments(null));
        }

        [Test]
        public void HasBakeableColorAdjustments_NonDefaultHsvg_ReturnsTrue()
        {
            _material.SetVector("_MainTexHSVG", new Vector4(0.5f, 1f, 1f, 1f));
            Assert.IsTrue(LilToonTextureBaker.HasBakeableColorAdjustments(_material));
        }

        [Test]
        public void HasBakeableColorAdjustments_GradationStrength_ReturnsTrue()
        {
            _material.SetFloat("_MainGradationStrength", 0.5f);
            Assert.IsTrue(LilToonTextureBaker.HasBakeableColorAdjustments(_material));
        }

        [Test]
        public void HasBakeableColorAdjustments_SecondLayerEnabled_ReturnsTrue()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            Assert.IsTrue(LilToonTextureBaker.HasBakeableColorAdjustments(_material));
        }

        [Test]
        public void HasBakeableColorAdjustments_ThirdLayerEnabled_ReturnsTrue()
        {
            _material.SetFloat("_UseMain3rdTex", 1f);
            Assert.IsTrue(LilToonTextureBaker.HasBakeableColorAdjustments(_material));
        }

        [Test]
        public void HasBakeableColorAdjustments_MainColorOnly_ReturnsFalse()
        {
            _material.SetColor("_Color", Color.red);
            Assert.IsFalse(LilToonTextureBaker.HasBakeableColorAdjustments(_material));
        }

        [Test]
        public void HasBakeableColorAdjustments_ShaderWithoutHsvg_ReturnsFalse()
        {
            var shader = Shader.Find(SlotTestShaderName);
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);

            Assert.IsFalse(LilToonTextureBaker.HasBakeableColorAdjustments(material));

            UnityEngine.Object.DestroyImmediate(material);
        }

        #endregion

        #region HasAnimatedMainBakeInput

        [Test]
        public void HasAnimatedMainBakeInput_EmptySet_ReturnsFalse()
        {
            Assert.IsFalse(LilToonTextureBaker.HasAnimatedMainBakeInput(Array.Empty<string>()));
        }

        [Test]
        public void HasAnimatedMainBakeInput_UnrelatedAnimatedProperty_ReturnsFalse()
        {
            var props = new HashSet<string> { "_UseEmission", "_Color" };
            Assert.IsFalse(LilToonTextureBaker.HasAnimatedMainBakeInput(props));
        }

        [Test]
        public void HasAnimatedMainBakeInput_AnimatedHsvg_ReturnsTrue()
        {
            var props = new HashSet<string> { "_MainTexHSVG" };
            Assert.IsTrue(LilToonTextureBaker.HasAnimatedMainBakeInput(props));
        }

        [Test]
        public void HasAnimatedMainBakeInput_AnimatedMainTexture_ReturnsTrue()
        {
            var props = new HashSet<string> { "_MainTex" };
            Assert.IsTrue(LilToonTextureBaker.HasAnimatedMainBakeInput(props));
        }

        [Test]
        public void HasAnimatedMainBakeInput_AnimatedLayerToggle_ReturnsFalse()
        {
            var props = new HashSet<string> { "_UseMain2ndTex" };
            Assert.IsFalse(LilToonTextureBaker.HasAnimatedMainBakeInput(props));
        }

        [Test]
        public void HasAnimatedMainBakeInput_AnimatedGradationStrength_ReturnsTrue()
        {
            var props = new HashSet<string> { "_MainGradationStrength" };
            Assert.IsTrue(LilToonTextureBaker.HasAnimatedMainBakeInput(props));
        }

        [Test]
        public void HasAnimatedMainBakeInput_AnimatedGradationTex_ReturnsTrue()
        {
            var props = new HashSet<string> { "_MainGradationTex" };
            Assert.IsTrue(LilToonTextureBaker.HasAnimatedMainBakeInput(props));
        }

        [Test]
        public void HasAnimatedMainBakeInput_AnimatedColorAdjustMask_ReturnsTrue()
        {
            var props = new HashSet<string> { "_MainColorAdjustMask" };
            Assert.IsTrue(LilToonTextureBaker.HasAnimatedMainBakeInput(props));
        }

        #endregion

        #region Protected Input Gates

        [Test]
        public void HasProtectedMainBakeInput_NullPredicate_ReturnsFalse()
        {
            _material.SetTexture("_MainGradationTex", _texture);
            Assert.IsFalse(LilToonTextureBaker.HasProtectedMainBakeInput(_material, null));
        }

        [Test]
        public void HasProtectedMainBakeInput_NoInputTextures_ReturnsFalse()
        {
            Assert.IsFalse(LilToonTextureBaker.HasProtectedMainBakeInput(_material, _ => true));
        }

        [Test]
        public void HasProtectedMainBakeInput_ProtectedGradationTex_ReturnsTrue()
        {
            _material.SetTexture("_MainGradationTex", _texture);
            Assert.IsTrue(
                LilToonTextureBaker.HasProtectedMainBakeInput(_material, t => t == _texture)
            );
        }

        [Test]
        public void HasProtectedMainBakeInput_ProtectedColorAdjustMask_ReturnsTrue()
        {
            _material.SetTexture("_MainColorAdjustMask", _texture);
            Assert.IsTrue(
                LilToonTextureBaker.HasProtectedMainBakeInput(_material, t => t == _texture)
            );
        }

        [Test]
        public void HasProtectedMainBakeInput_UnprotectedInputTextures_ReturnsFalse()
        {
            _material.SetTexture("_MainGradationTex", _texture);
            Assert.IsFalse(LilToonTextureBaker.HasProtectedMainBakeInput(_material, _ => false));
        }

        [Test]
        public void HasProtectedMainBakeInput_RenderTextureInput_ReturnsTrue()
        {
            // An input that is not a Texture2D, such as a CustomRenderTexture, blocks the bake
            // even without a protection predicate. Its content changes at runtime, so the bake
            // cannot read it.
            var renderTexture = new RenderTexture(4, 4, 0);
            _material.SetTexture("_MainGradationTex", renderTexture);

            Assert.IsTrue(LilToonTextureBaker.HasProtectedMainBakeInput(_material, null));

            _material.SetTexture("_MainGradationTex", null);
            UnityEngine.Object.DestroyImmediate(renderTexture);
        }

        #endregion

        #region SelectOverlayLayersToBake (per-layer gates)

        [Test]
        public void SelectOverlayLayersToBake_EnabledSecondLayer_Baked()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            Assert.IsTrue(SelectLayers(Array.Empty<string>()).Bake2nd);
        }

        [Test]
        public void SelectOverlayLayersToBake_DisabledSecondLayer_NotBaked()
        {
            Assert.IsFalse(SelectLayers(Array.Empty<string>()).Bake2nd);
        }

        [Test]
        public void SelectOverlayLayersToBake_AnimatedSecondToggle_SecondNotBaked()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            var props = new HashSet<string> { "_UseMain2ndTex" };
            Assert.IsFalse(SelectLayers(props).Bake2nd);
        }

        [Test]
        public void SelectOverlayLayersToBake_AnimatedLayerParameter_SecondNotBaked()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            var props = new HashSet<string> { "_Main2ndTexAngle" };
            Assert.IsFalse(SelectLayers(props).Bake2nd);
        }

        [Test]
        public void SelectOverlayLayersToBake_ProtectedLayerTexture_SecondNotBaked()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            _material.SetTexture("_Main2ndTex", _texture);
            Assert.IsFalse(SelectLayers(Array.Empty<string>(), t => t == _texture).Bake2nd);
        }

        [Test]
        public void SelectOverlayLayersToBake_ProtectedBlendMask_ThirdNotBaked()
        {
            _material.SetFloat("_UseMain3rdTex", 1f);
            _material.SetTexture("_Main3rdBlendMask", _texture);
            Assert.IsFalse(SelectLayers(Array.Empty<string>(), t => t == _texture).Bake3rd);
        }

        [Test]
        public void SelectOverlayLayersToBake_UnprotectedLayerTexture_SecondBaked()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            _material.SetTexture("_Main2ndTex", _texture);
            Assert.IsTrue(SelectLayers(Array.Empty<string>(), _ => false).Bake2nd);
        }

        [Test]
        public void SelectOverlayLayersToBake_RenderTextureLayerTexture_SecondNotBaked()
        {
            var renderTexture = new RenderTexture(4, 4, 0);
            _material.SetFloat("_UseMain2ndTex", 1f);
            _material.SetTexture("_Main2ndTex", renderTexture);

            Assert.IsFalse(SelectLayers(Array.Empty<string>()).Bake2nd);

            _material.SetTexture("_Main2ndTex", null);
            UnityEngine.Object.DestroyImmediate(renderTexture);
        }

        [Test]
        public void SelectOverlayLayersToBake_DecalFlipbookLayer_SecondNotBaked()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            _material.SetVector("_Main2ndTexDecalAnimation", new Vector4(4f, 4f, 16f, 30f));
            Assert.IsFalse(SelectLayers(Array.Empty<string>()).Bake2nd);
        }

        [Test]
        public void SelectOverlayLayersToBake_AnimatedLayerSt_SecondNotBaked()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            var props = new HashSet<string> { "_Main2ndTex_ST" };
            Assert.IsFalse(SelectLayers(props).Bake2nd);
        }

        [Test]
        public void SelectOverlayLayersToBake_AnimatedLayerScrollRotate_SecondNotBaked()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            var props = new HashSet<string> { "_Main2ndTex_ScrollRotate" };
            Assert.IsFalse(SelectLayers(props).Bake2nd);
        }

        [Test]
        public void SelectOverlayLayersToBake_NonZeroUVMode_SecondNotBaked()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            _material.SetFloat("_Main2ndTex_UVMode", 1f);
            Assert.IsFalse(SelectLayers(Array.Empty<string>()).Bake2nd);
        }

        [Test]
        public void SelectOverlayLayersToBake_AnimatedUVMode_ThirdNotBaked()
        {
            _material.SetFloat("_UseMain3rdTex", 1f);
            var props = new HashSet<string> { "_Main3rdTex_UVMode" };
            Assert.IsFalse(SelectLayers(props).Bake3rd);
        }

        #endregion

        #region HasTimeAnimatedLayer

        [Test]
        public void HasTimeAnimatedLayer_DefaultValues_ReturnsFalse()
        {
            Assert.IsFalse(LilToonTextureBaker.HasTimeAnimatedLayer(_material, "2nd"));
        }

        [Test]
        public void HasTimeAnimatedLayer_Flipbook_ReturnsTrue()
        {
            _material.SetVector("_Main2ndTexDecalAnimation", new Vector4(4f, 4f, 16f, 30f));
            Assert.IsTrue(LilToonTextureBaker.HasTimeAnimatedLayer(_material, "2nd"));
        }

        [Test]
        public void HasTimeAnimatedLayer_MultiFrameZeroFps_ReturnsFalse()
        {
            _material.SetVector("_Main2ndTexDecalAnimation", new Vector4(4f, 4f, 16f, 0f));
            Assert.IsFalse(LilToonTextureBaker.HasTimeAnimatedLayer(_material, "2nd"));
        }

        [Test]
        public void HasTimeAnimatedLayer_ScrollRotate_ReturnsTrue()
        {
            _material.SetVector("_Main3rdTex_ScrollRotate", new Vector4(0.1f, 0f, 0f, 0f));
            Assert.IsTrue(LilToonTextureBaker.HasTimeAnimatedLayer(_material, "3rd"));
        }

        [Test]
        public void HasTimeAnimatedLayer_ShaderWithoutProperties_ReturnsFalse()
        {
            var shader = Shader.Find(SlotTestShaderName);
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);

            Assert.IsFalse(LilToonTextureBaker.HasTimeAnimatedLayer(material, "2nd"));

            UnityEngine.Object.DestroyImmediate(material);
        }

        #endregion

        #region HasUnbakeableLayerFeature

        [Test]
        public void HasUnbakeableLayerFeature_DefaultValues_ReturnsFalse()
        {
            Assert.IsFalse(LilToonTextureBaker.HasUnbakeableLayerFeature(_material, "2nd"));
        }

        [Test]
        public void HasUnbakeableLayerFeature_DissolveEnabled_ReturnsTrue()
        {
            _material.SetVector("_Main2ndDissolveParams", new Vector4(1f, 0f, 0.5f, 0.1f));
            Assert.IsTrue(LilToonTextureBaker.HasUnbakeableLayerFeature(_material, "2nd"));
        }

        [Test]
        public void HasUnbakeableLayerFeature_ReducedLighting_ReturnsTrue()
        {
            _material.SetFloat("_Main2ndEnableLighting", 0.5f);
            Assert.IsTrue(LilToonTextureBaker.HasUnbakeableLayerFeature(_material, "2nd"));
        }

        [Test]
        public void HasUnbakeableLayerFeature_DistanceFadeActive_ReturnsTrue()
        {
            _material.SetVector("_Main2ndDistanceFade", new Vector4(0.1f, 0.01f, 0.8f, 0f));
            Assert.IsTrue(LilToonTextureBaker.HasUnbakeableLayerFeature(_material, "2nd"));
        }

        [Test]
        public void HasUnbakeableLayerFeature_CullSet_ReturnsTrue()
        {
            _material.SetFloat("_Main3rdTex_Cull", 1f);
            Assert.IsTrue(LilToonTextureBaker.HasUnbakeableLayerFeature(_material, "3rd"));
        }

        [Test]
        public void HasUnbakeableLayerFeature_AudioLinkToLayer_ReturnsTrue()
        {
            _material.SetFloat("_AudioLink2Main2nd", 1f);
            Assert.IsTrue(LilToonTextureBaker.HasUnbakeableLayerFeature(_material, "2nd"));
        }

        [Test]
        public void HasUnbakeableLayerFeature_NonDefaultAlphaMode_ReturnsTrue()
        {
            _material.SetFloat("_Main2ndTexAlphaMode", 1f);
            Assert.IsTrue(LilToonTextureBaker.HasUnbakeableLayerFeature(_material, "2nd"));
        }

        [Test]
        public void HasUnbakeableLayerFeature_ShaderWithoutProperties_ReturnsFalse()
        {
            var shader = Shader.Find(SlotTestShaderName);
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);

            Assert.IsFalse(LilToonTextureBaker.HasUnbakeableLayerFeature(material, "2nd"));

            UnityEngine.Object.DestroyImmediate(material);
        }

        [Test]
        public void SelectOverlayLayersToBake_DissolveLayer_SecondNotBaked()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            _material.SetVector("_Main2ndDissolveParams", new Vector4(1f, 0f, 0.5f, 0.1f));
            Assert.IsFalse(SelectLayers(Array.Empty<string>()).Bake2nd);
        }

        [Test]
        public void SelectOverlayLayersToBake_AnimatedEnableLighting_SecondNotBaked()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            var props = new HashSet<string> { "_Main2ndEnableLighting" };
            Assert.IsFalse(SelectLayers(props).Bake2nd);
        }

        [Test]
        public void SelectOverlayLayersToBake_AnimatedAudioLinkToggle_SecondNotBaked()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            var props = new HashSet<string> { "_AudioLink2Main2nd" };
            Assert.IsFalse(SelectLayers(props).Bake2nd);
        }

        #endregion

        #region SelectOverlayLayersToBake

        [Test]
        public void SelectOverlayLayersToBake_WhiteColor_BakesEnabledLayers()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            _material.SetFloat("_UseMain3rdTex", 1f);

            var (bake2nd, bake3rd, _) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                Array.Empty<string>(),
                null
            );

            Assert.IsTrue(bake2nd);
            Assert.IsTrue(bake3rd);
        }

        [Test]
        public void SelectOverlayLayersToBake_NonWhiteColor_BakesNoLayers()
        {
            _material.SetColor("_Color", new Color(1f, 0.4f, 0.4f, 1f));
            _material.SetFloat("_UseMain2ndTex", 1f);
            _material.SetFloat("_UseMain3rdTex", 1f);

            var (bake2nd, bake3rd, _) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                Array.Empty<string>(),
                null
            );

            Assert.IsFalse(bake2nd);
            Assert.IsFalse(bake3rd);
        }

        [Test]
        public void SelectOverlayLayersToBake_AnimatedColor_BakesNoLayers()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            var props = new HashSet<string> { "_Color" };

            var (bake2nd, bake3rd, _) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                props,
                null
            );

            Assert.IsFalse(bake2nd);
            Assert.IsFalse(bake3rd);
        }

        [Test]
        public void SelectOverlayLayersToBake_ThirdLayerUnderLiveSecond_NotBaked()
        {
            // The 2nd layer is enabled but animated, so it stays live at runtime. The 3rd layer
            // could be baked on its own, but that would put it under the live 2nd layer and
            // reverse the compositing order.
            _material.SetFloat("_UseMain2ndTex", 1f);
            _material.SetFloat("_UseMain3rdTex", 1f);
            var props = new HashSet<string> { "_UseMain2ndTex" };

            var (bake2nd, bake3rd, _) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                props,
                null
            );

            Assert.IsFalse(bake2nd);
            Assert.IsFalse(bake3rd);
        }

        [Test]
        public void SelectOverlayLayersToBake_ThirdLayerWithSecondPermanentlyOff_Baked()
        {
            _material.SetFloat("_UseMain3rdTex", 1f);

            var (bake2nd, bake3rd, _) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                Array.Empty<string>(),
                null
            );

            Assert.IsFalse(bake2nd);
            Assert.IsTrue(bake3rd);
        }

        [Test]
        public void SelectOverlayLayersToBake_AnimatedMainTexSt_BakesNoLayers()
        {
            // Layers sample uv0 while the main texture uses uvMain. A layer baked under an
            // animated main ST would move with the main UV, which the live layer does not do.
            _material.SetFloat("_UseMain2ndTex", 1f);
            var props = new HashSet<string> { "_MainTex_ST" };

            var (bake2nd, bake3rd, _) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                props,
                null
            );

            Assert.IsFalse(bake2nd);
            Assert.IsFalse(bake3rd);
        }

        [Test]
        public void SelectOverlayLayersToBake_StaticMainScrollRotate_BakesNoLayers()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            _material.SetVector("_MainTex_ScrollRotate", new Vector4(0.1f, 0f, 0f, 0f));

            var (bake2nd, bake3rd, _) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                Array.Empty<string>(),
                null
            );

            Assert.IsFalse(bake2nd);
            Assert.IsFalse(bake3rd);
        }

        [Test]
        public void SelectOverlayLayersToBake_AnimatedMainScrollRotate_BakesNoLayers()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            var props = new HashSet<string> { "_MainTex_ScrollRotate" };

            var (bake2nd, bake3rd, _) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                props,
                null
            );

            Assert.IsFalse(bake2nd);
            Assert.IsFalse(bake3rd);
        }

        [Test]
        public void SelectOverlayLayersToBake_ThirdLayerWithSecondToggleAnimatedOff_NotBaked()
        {
            // The 2nd layer is off now, but its toggle is animated, so it can appear at runtime.
            _material.SetFloat("_UseMain3rdTex", 1f);
            var props = new HashSet<string> { "_UseMain2ndTex" };

            var (bake2nd, bake3rd, _) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                props,
                null
            );

            Assert.IsFalse(bake2nd);
            Assert.IsFalse(bake3rd);
        }

        [Test]
        public void SelectOverlayLayersToBake_ThirdBlockedByAnimatedSecondToggle_ReportsAnimationVeto()
        {
            // Without the animation on the 2nd toggle, the 3rd layer could bake, so this no-op
            // counts as caused by animation.
            _material.SetFloat("_UseMain3rdTex", 1f);
            var props = new HashSet<string> { "_UseMain2ndTex" };

            var (_, _, vetoedByAnimation) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                props,
                null
            );

            Assert.IsTrue(vetoedByAnimation);
        }

        [Test]
        public void SelectOverlayLayersToBake_NonWhiteColorWithAnimatedLayerInput_ReportsNoAnimationVeto()
        {
            // The non-white tint blocks layer baking with or without the animation, so this
            // no-op does not count as caused by animation.
            _material.SetColor("_Color", new Color(1f, 0.4f, 0.4f, 1f));
            _material.SetFloat("_UseMain2ndTex", 1f);
            var props = new HashSet<string> { "_Main2ndTexAngle" };

            var (_, _, vetoedByAnimation) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                props,
                null
            );

            Assert.IsFalse(vetoedByAnimation);
        }

        [Test]
        public void SelectOverlayLayersToBake_AnimatedColorWithBakeableLayer_ReportsAnimationVeto()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            var props = new HashSet<string> { "_Color" };

            var (_, _, vetoedByAnimation) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                props,
                null
            );

            Assert.IsTrue(vetoedByAnimation);
        }

        [Test]
        public void SelectOverlayLayersToBake_AnimatedColorWithProtectedLayer_ReportsNoAnimationVeto()
        {
            // The protected layer texture would block the bake even without the _Color
            // animation, so this no-op does not count as caused by animation.
            _material.SetFloat("_UseMain2ndTex", 1f);
            _material.SetTexture("_Main2ndTex", _texture);
            var props = new HashSet<string> { "_Color" };

            var (_, _, vetoedByAnimation) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                props,
                t => t == _texture
            );

            Assert.IsFalse(vetoedByAnimation);
        }

        [Test]
        public void SelectOverlayLayersToBake_AnimatedLayerInput_ReportsAnimationVeto()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);
            var props = new HashSet<string> { "_Main2ndTexAngle" };

            var (_, _, vetoedByAnimation) = LilToonTextureBaker.SelectOverlayLayersToBake(
                _material,
                props,
                null
            );

            Assert.IsTrue(vetoedByAnimation);
        }

        #endregion

        #region HasBakeableAlphaMask

        [Test]
        public void HasBakeableAlphaMask_NullMaterial_ReturnsFalse()
        {
            Assert.IsFalse(LilToonTextureBaker.HasBakeableAlphaMask(null));
        }

        [Test]
        public void HasBakeableAlphaMask_DefaultMaterial_ReturnsFalse()
        {
            Assert.IsFalse(LilToonTextureBaker.HasBakeableAlphaMask(_material));
        }

        [Test]
        public void HasBakeableAlphaMask_ModeWithoutMask_ReturnsFalse()
        {
            _material.SetFloat("_AlphaMaskMode", 1f);
            Assert.IsFalse(LilToonTextureBaker.HasBakeableAlphaMask(_material));
        }

        [Test]
        public void HasBakeableAlphaMask_MaskWithModeOff_ReturnsFalse()
        {
            _material.SetTexture("_AlphaMask", _texture);
            Assert.IsFalse(LilToonTextureBaker.HasBakeableAlphaMask(_material));
        }

        [Test]
        public void HasBakeableAlphaMask_ModeAndMask_ReturnsTrue()
        {
            _material.SetFloat("_AlphaMaskMode", 1f);
            _material.SetTexture("_AlphaMask", _texture);
            Assert.IsTrue(LilToonTextureBaker.HasBakeableAlphaMask(_material));
        }

        [Test]
        public void HasBakeableAlphaMask_NonDefaultMaskTiling_ReturnsFalse()
        {
            _material.SetFloat("_AlphaMaskMode", 1f);
            _material.SetTexture("_AlphaMask", _texture);
            _material.SetTextureScale("_AlphaMask", new Vector2(2f, 2f));
            Assert.IsFalse(LilToonTextureBaker.HasBakeableAlphaMask(_material));
        }

        [Test]
        public void HasBakeableAlphaMask_ShaderWithoutAlphaMask_ReturnsFalse()
        {
            var shader = Shader.Find(SlotTestShaderName);
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);

            Assert.IsFalse(LilToonTextureBaker.HasBakeableAlphaMask(material));

            UnityEngine.Object.DestroyImmediate(material);
        }

        #endregion

        #region Fur and gem variants

        private static Material CreateLilToonMaterialOrIgnore(string shaderName)
        {
            if (Shader.Find("lilToon") == null)
                Assert.Ignore("lilToon is not installed.");
            var shader = Shader.Find(shaderName);
            Assert.That(
                shader,
                Is.Not.Null,
                $"lilToon no longer provides '{shaderName}'; re-check LilToonTextureBaker's "
                    + "shader-variant handling against this lilToon version."
            );
            return new Material(shader);
        }

        [TestCase("Hidden/lilToonFur")]
        [TestCase("Hidden/lilToonGem")]
        public void Bake_FurOrGemVariant_LeavesMainTextureAlphaMaskAndColorUntouched(
            string shaderName
        )
        {
            var material = CreateLilToonMaterialOrIgnore(shaderName);
            var baker = new LilToonTextureBaker();
            try
            {
                if (!baker.IsAvailable)
                    Assert.Ignore(
                        "lilToon baker requires a supported version and graphics device."
                    );

                var hsvg = new Vector4(0.1f, 1f, 1f, 1f);
                material.SetTexture("_MainTex", _texture);
                material.SetVector("_MainTexHSVG", hsvg);
                material.SetFloat("_AlphaMaskMode", 1f);
                material.SetTexture("_AlphaMask", _texture);
                material.SetColor("_Color", new Color(1f, 1f, 1f, 0f));

                var result = baker.Bake(material, Array.Empty<string>(), null, null);

                Assert.AreEqual(0, result.BakedSlots);
                Assert.AreSame(_texture, material.GetTexture("_MainTex"));
                Assert.AreEqual(hsvg, material.GetVector("_MainTexHSVG"));
                Assert.AreEqual(1f, material.GetFloat("_AlphaMaskMode"));
                Assert.AreSame(_texture, material.GetTexture("_AlphaMask"));
                Assert.AreEqual(0f, material.GetColor("_Color").a);
            }
            finally
            {
                baker.DestroyOrphanedBakes(Array.Empty<Material>());
                UnityEngine.Object.DestroyImmediate(material);
            }
        }

        #endregion

        #region Layer alpha modes before the alpha mask

        [TestCase("2nd")]
        [TestCase("3rd")]
        public void HasLayerAlphaModeBeforeAlphaMask_EnabledLayerWithAlphaMode_ReturnsTrue(
            string layer
        )
        {
            _material.SetFloat($"_UseMain{layer}Tex", 1f);
            _material.SetFloat($"_Main{layer}TexAlphaMode", 1f);

            Assert.IsTrue(LilToonTextureBaker.HasLayerAlphaModeBeforeAlphaMask(_material));
        }

        [Test]
        public void HasLayerAlphaModeBeforeAlphaMask_DisabledLayerWithAlphaMode_ReturnsFalse()
        {
            _material.SetFloat("_Main2ndTexAlphaMode", 1f);

            Assert.IsFalse(LilToonTextureBaker.HasLayerAlphaModeBeforeAlphaMask(_material));
        }

        [Test]
        public void HasLayerAlphaModeBeforeAlphaMask_EnabledLayerWithAlphaModeNone_ReturnsFalse()
        {
            _material.SetFloat("_UseMain2ndTex", 1f);

            Assert.IsFalse(LilToonTextureBaker.HasLayerAlphaModeBeforeAlphaMask(_material));
        }

        [TestCase("2nd")]
        [TestCase("3rd")]
        public void HasAnimatedLayerAlphaMode_AnimatedAlphaMode_ReturnsTrue(string layer)
        {
            var props = new HashSet<string> { $"_Main{layer}TexAlphaMode" };

            Assert.IsTrue(LilToonTextureBaker.HasAnimatedLayerAlphaMode(_material, props));
        }

        [Test]
        public void HasAnimatedLayerAlphaMode_UnrelatedAnimationWithAlphaMode_ReturnsFalse()
        {
            _material.SetFloat("_Main2ndTexAlphaMode", 1f);
            var props = new HashSet<string> { "_Color" };

            Assert.IsFalse(LilToonTextureBaker.HasAnimatedLayerAlphaMode(_material, props));
        }

        [Test]
        public void HasAnimatedLayerAlphaMode_AnimatedToggleWithAlphaModeNone_ReturnsFalse()
        {
            var props = new HashSet<string> { "_UseMain2ndTex" };

            Assert.IsFalse(LilToonTextureBaker.HasAnimatedLayerAlphaMode(_material, props));
        }

        [Test]
        public void Bake_LayerAlphaModeBeforeAlphaMask_KeepsAlphaMask()
        {
            var material = CreateLilToonMaterialOrIgnore("Hidden/lilToonTransparent");
            var baker = new LilToonTextureBaker();
            try
            {
                if (!baker.IsAvailable)
                    Assert.Ignore(
                        "lilToon baker requires a supported version and graphics device."
                    );

                material.SetTexture("_MainTex", _texture);
                material.SetFloat("_AlphaMaskMode", 1f);
                material.SetTexture("_AlphaMask", _texture);
                material.SetFloat("_UseMain2ndTex", 1f);
                material.SetTexture("_Main2ndTex", _texture);
                material.SetFloat("_Main2ndTexAlphaMode", 1f);

                var result = baker.Bake(material, Array.Empty<string>(), null, null);

                Assert.AreEqual(0, result.BakedSlots);
                Assert.AreSame(_texture, material.GetTexture("_MainTex"));
                Assert.AreEqual(1f, material.GetFloat("_AlphaMaskMode"));
                Assert.AreSame(_texture, material.GetTexture("_AlphaMask"));
            }
            finally
            {
                baker.DestroyOrphanedBakes(Array.Empty<Material>());
                UnityEngine.Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void Bake_AnimatedToggleOfLayerWithAlphaMode_SkipsAlphaMaskByAnimation()
        {
            var material = CreateLilToonMaterialOrIgnore("Hidden/lilToonTransparent");
            var baker = new LilToonTextureBaker();
            try
            {
                if (!baker.IsAvailable)
                    Assert.Ignore(
                        "lilToon baker requires a supported version and graphics device."
                    );

                material.SetTexture("_MainTex", _texture);
                material.SetFloat("_AlphaMaskMode", 1f);
                material.SetTexture("_AlphaMask", _texture);
                material.SetTexture("_Main2ndTex", _texture);
                material.SetFloat("_Main2ndTexAlphaMode", 1f);
                var animated = new HashSet<string> { "_UseMain2ndTex" };

                var result = baker.Bake(material, animated, null, null);

                Assert.AreEqual(0, result.BakedSlots);
                Assert.AreEqual(1, result.SkippedByAnimation);
                Assert.AreEqual(1f, material.GetFloat("_AlphaMaskMode"));
            }
            finally
            {
                baker.DestroyOrphanedBakes(Array.Empty<Material>());
                UnityEngine.Object.DestroyImmediate(material);
            }
        }

        #endregion

        #region HasAnimatedAlphaMaskBakeInput

        [Test]
        public void HasAnimatedAlphaMaskBakeInput_EmptySet_ReturnsFalse()
        {
            Assert.IsFalse(
                LilToonTextureBaker.HasAnimatedAlphaMaskBakeInput(Array.Empty<string>())
            );
        }

        [Test]
        public void HasAnimatedAlphaMaskBakeInput_AnimatedMask_ReturnsTrue()
        {
            var props = new HashSet<string> { "_AlphaMask" };
            Assert.IsTrue(LilToonTextureBaker.HasAnimatedAlphaMaskBakeInput(props));
        }

        [Test]
        public void HasAnimatedAlphaMaskBakeInput_AnimatedMode_ReturnsTrue()
        {
            var props = new HashSet<string> { "_AlphaMaskMode" };
            Assert.IsTrue(LilToonTextureBaker.HasAnimatedAlphaMaskBakeInput(props));
        }

        [Test]
        public void HasAnimatedAlphaMaskBakeInput_UnrelatedProperty_ReturnsFalse()
        {
            var props = new HashSet<string> { "_Color", "_UseEmission" };
            Assert.IsFalse(LilToonTextureBaker.HasAnimatedAlphaMaskBakeInput(props));
        }

        [Test]
        public void HasAnimatedAlphaMaskBakeInput_AnimatedScale_ReturnsTrue()
        {
            var props = new HashSet<string> { "_AlphaMaskScale" };
            Assert.IsTrue(LilToonTextureBaker.HasAnimatedAlphaMaskBakeInput(props));
        }

        [Test]
        public void HasAnimatedAlphaMaskBakeInput_AnimatedValue_ReturnsTrue()
        {
            var props = new HashSet<string> { "_AlphaMaskValue" };
            Assert.IsTrue(LilToonTextureBaker.HasAnimatedAlphaMaskBakeInput(props));
        }

        [Test]
        public void HasAnimatedAlphaMaskBakeInput_AnimatedMainTex_ReturnsTrue()
        {
            var props = new HashSet<string> { "_MainTex" };
            Assert.IsTrue(LilToonTextureBaker.HasAnimatedAlphaMaskBakeInput(props));
        }

        [Test]
        public void HasAnimatedAlphaMaskBakeInput_AnimatedMaskSt_ReturnsTrue()
        {
            var props = new HashSet<string> { "_AlphaMask_ST" };
            Assert.IsTrue(LilToonTextureBaker.HasAnimatedAlphaMaskBakeInput(props));
        }

        #endregion

        #region AlphaMaskBakeDependsOnMainColorAlpha

        [Test]
        public void AlphaMaskBakeDependsOnMainColorAlpha_Replace_ReturnsTrue()
        {
            _material.SetFloat("_AlphaMaskMode", 1f);
            Assert.IsTrue(LilToonTextureBaker.AlphaMaskBakeDependsOnMainColorAlpha(_material));
        }

        [Test]
        public void AlphaMaskBakeDependsOnMainColorAlpha_Multiply_ReturnsFalse()
        {
            _material.SetFloat("_AlphaMaskMode", 2f);
            Assert.IsFalse(LilToonTextureBaker.AlphaMaskBakeDependsOnMainColorAlpha(_material));
        }

        [Test]
        public void AlphaMaskBakeDependsOnMainColorAlpha_Add_ReturnsTrue()
        {
            _material.SetFloat("_AlphaMaskMode", 3f);
            Assert.IsTrue(LilToonTextureBaker.AlphaMaskBakeDependsOnMainColorAlpha(_material));
        }

        [Test]
        public void AlphaMaskBakeDependsOnMainColorAlpha_Subtract_ReturnsTrue()
        {
            _material.SetFloat("_AlphaMaskMode", 4f);
            Assert.IsTrue(LilToonTextureBaker.AlphaMaskBakeDependsOnMainColorAlpha(_material));
        }

        #endregion

        #region HasBakeableOutline

        [Test]
        public void HasBakeableOutline_NullMaterial_ReturnsFalse()
        {
            Assert.IsFalse(LilToonTextureBaker.HasBakeableOutline(null));
        }

        [Test]
        public void HasBakeableOutline_DefaultMaterial_ReturnsFalse()
        {
            Assert.IsFalse(LilToonTextureBaker.HasBakeableOutline(_material));
        }

        [Test]
        public void HasBakeableOutline_TextureWithDefaultHsvg_ReturnsFalse()
        {
            _material.SetTexture("_OutlineTex", _texture);
            Assert.IsFalse(LilToonTextureBaker.HasBakeableOutline(_material));
        }

        [Test]
        public void HasBakeableOutline_HsvgWithoutTexture_ReturnsFalse()
        {
            _material.SetVector("_OutlineTexHSVG", new Vector4(0.5f, 1f, 1f, 1f));
            Assert.IsFalse(LilToonTextureBaker.HasBakeableOutline(_material));
        }

        [Test]
        public void HasBakeableOutline_TextureAndHsvg_ReturnsTrue()
        {
            _material.SetTexture("_OutlineTex", _texture);
            _material.SetVector("_OutlineTexHSVG", new Vector4(0.5f, 1f, 1f, 1f));
            Assert.IsTrue(LilToonTextureBaker.HasBakeableOutline(_material));
        }

        [Test]
        public void HasBakeableOutline_ShaderWithoutOutline_ReturnsFalse()
        {
            var shader = Shader.Find(SlotTestShaderName);
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);

            Assert.IsFalse(LilToonTextureBaker.HasBakeableOutline(material));

            UnityEngine.Object.DestroyImmediate(material);
        }

        [Test]
        public void HasBakeableOutline_NonDefaultOutlineTiling_ReturnsFalse()
        {
            _material.SetTexture("_OutlineTex", _texture);
            _material.SetVector("_OutlineTexHSVG", new Vector4(0.5f, 1f, 1f, 1f));
            _material.SetTextureScale("_OutlineTex", new Vector2(2f, 2f));
            Assert.IsFalse(LilToonTextureBaker.HasBakeableOutline(_material));
        }

        [Test]
        public void HasBakeableOutline_NonDefaultOutlineOffset_ReturnsFalse()
        {
            _material.SetTexture("_OutlineTex", _texture);
            _material.SetVector("_OutlineTexHSVG", new Vector4(0.5f, 1f, 1f, 1f));
            _material.SetTextureOffset("_OutlineTex", new Vector2(0.5f, 0f));
            Assert.IsFalse(LilToonTextureBaker.HasBakeableOutline(_material));
        }

        #endregion

        #region HasAnimatedOutlineBakeInput

        [Test]
        public void HasAnimatedOutlineBakeInput_EmptySet_ReturnsFalse()
        {
            Assert.IsFalse(LilToonTextureBaker.HasAnimatedOutlineBakeInput(Array.Empty<string>()));
        }

        [Test]
        public void HasAnimatedOutlineBakeInput_AnimatedHsvg_ReturnsTrue()
        {
            var props = new HashSet<string> { "_OutlineTexHSVG" };
            Assert.IsTrue(LilToonTextureBaker.HasAnimatedOutlineBakeInput(props));
        }

        [Test]
        public void HasAnimatedOutlineBakeInput_AnimatedTexture_ReturnsTrue()
        {
            var props = new HashSet<string> { "_OutlineTex" };
            Assert.IsTrue(LilToonTextureBaker.HasAnimatedOutlineBakeInput(props));
        }

        [Test]
        public void HasAnimatedOutlineBakeInput_OutlineColor_ReturnsFalse()
        {
            var props = new HashSet<string> { "_OutlineColor" };
            Assert.IsFalse(LilToonTextureBaker.HasAnimatedOutlineBakeInput(props));
        }

        #endregion

        #region Orphaned Bake Cleanup

        [Test]
        public void CollectLiveTextures_ReferencedTexture_IsLive()
        {
            _material.SetTexture("_MainTex", _texture);

            var live = LilToonTextureBaker.CollectLiveTextures(new[] { _material });

            Assert.IsTrue(live.Contains(_texture));
        }

        [Test]
        public void CollectLiveTextures_UnreferencedTexture_IsNotLive()
        {
            var live = LilToonTextureBaker.CollectLiveTextures(new[] { _material });

            Assert.IsFalse(live.Contains(_texture));
        }

        [Test]
        public void CollectLiveTextures_NullMaterial_IsIgnored()
        {
            var live = LilToonTextureBaker.CollectLiveTextures(new Material[] { null });

            Assert.AreEqual(0, live.Count);
        }

        [Test]
        public void DestroyOrphanedBakes_EmptyCache_DoesNotThrow()
        {
            var baker = new LilToonTextureBaker();
            Assert.DoesNotThrow(() => baker.DestroyOrphanedBakes(new[] { _material }));
        }

        #endregion

        #region BlitBake Color Space

        // The test shader passes _MainTex through unchanged, so baking through it has to keep
        // the stored bytes. That only holds because BlitBake turns on the sRGB encode for its
        // own write and does not depend on the current GL.sRGBWrite state.

        private static void RequireGraphicsDevice()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("No graphics device; the baker deliberately disables itself.");
        }

        // llvmpipe (GameCI's software rasterizer) does not round-trip bytes through the
        // material-blit sRGB raster path, so byte-exact assertions are only meaningful on
        // a GPU renderer — same skip as NormalMapResizePipelineTests' blit precision tests.
        private static void RequireGpuRasterizer()
        {
            if (SystemInfo.graphicsDeviceName.Contains("llvmpipe"))
                Assert.Ignore("Byte-exact blit test requires a GPU renderer.");
        }

        private static Texture2D CreateGradientTexture(bool linear, out Color32[] pixels)
        {
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false, linear);
            pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32((byte)(i * 16 + 8), (byte)(255 - i * 16), 128, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        [Test]
        public void BlitBake_SRGBSource_RoundTripsBytes_WhenSRGBWriteLeftDisabled()
        {
            RequireGraphicsDevice();
            RequireGpuRasterizer();

            var source = CreateGradientTexture(linear: false, out var pixels);
            bool previousSRGBWrite = GL.sRGBWrite;
            Texture2D baked = null;
            try
            {
                // Editor IMGUI leaves sRGBWrite false, and the bake must not depend on it.
                GL.sRGBWrite = false;
                baked = LilToonTextureBaker.BlitBake(source, _material);

                Assert.IsNotNull(baked);
                var bakedPixels = baked.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    Assert.That(bakedPixels[i].r, Is.EqualTo(pixels[i].r).Within(2), $"R at {i}");
                    Assert.That(bakedPixels[i].g, Is.EqualTo(pixels[i].g).Within(2), $"G at {i}");
                    Assert.That(bakedPixels[i].b, Is.EqualTo(pixels[i].b).Within(2), $"B at {i}");
                    Assert.AreEqual(pixels[i].a, bakedPixels[i].a, $"A at {i}");
                }
            }
            finally
            {
                GL.sRGBWrite = previousSRGBWrite;
                UnityEngine.Object.DestroyImmediate(source);
                if (baked != null)
                    UnityEngine.Object.DestroyImmediate(baked);
            }
        }

        [Test]
        public void BlitBake_LinearSource_PreservesSampledValues()
        {
            RequireGraphicsDevice();
            RequireGpuRasterizer();

            var source = CreateGradientTexture(linear: true, out var pixels);
            bool previousSRGBWrite = GL.sRGBWrite;
            Texture2D baked = null;
            try
            {
                GL.sRGBWrite = false;
                baked = LilToonTextureBaker.BlitBake(source, _material);

                Assert.IsNotNull(baked);
                Assert.IsTrue(
                    baked.isDataSRGB,
                    "The bake output keeps the sRGB flag regardless of the source flag"
                );

                // Linear bytes are re-encoded to sRGB storage, so decoding the stored byte
                // must yield the original linear value.
                var bakedPixels = baked.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    byte expectedR = EncodeSRGB(pixels[i].r);
                    byte expectedG = EncodeSRGB(pixels[i].g);
                    byte expectedB = EncodeSRGB(pixels[i].b);
                    Assert.That(bakedPixels[i].r, Is.EqualTo(expectedR).Within(2), $"R at {i}");
                    Assert.That(bakedPixels[i].g, Is.EqualTo(expectedG).Within(2), $"G at {i}");
                    Assert.That(bakedPixels[i].b, Is.EqualTo(expectedB).Within(2), $"B at {i}");
                    Assert.AreEqual(pixels[i].a, bakedPixels[i].a, $"A at {i}");
                }
            }
            finally
            {
                GL.sRGBWrite = previousSRGBWrite;
                UnityEngine.Object.DestroyImmediate(source);
                if (baked != null)
                    UnityEngine.Object.DestroyImmediate(baked);
            }
        }

        private static byte EncodeSRGB(byte linearValue)
        {
            return (byte)Mathf.RoundToInt(Mathf.LinearToGammaSpace(linearValue / 255f) * 255f);
        }

        [Test]
        public void BlitBake_RestoresSRGBWriteAndActiveRenderTexture()
        {
            RequireGraphicsDevice();

            var source = CreateGradientTexture(linear: false, out _);
            bool previousSRGBWrite = GL.sRGBWrite;
            var previousActive = RenderTexture.active;
            Texture2D baked = null;
            try
            {
                GL.sRGBWrite = false;
                baked = LilToonTextureBaker.BlitBake(source, _material);

                Assert.IsFalse(GL.sRGBWrite, "GL.sRGBWrite must be restored after the bake");
                Assert.IsTrue(
                    RenderTexture.active == previousActive,
                    "RenderTexture.active must be restored after the bake"
                );
            }
            finally
            {
                GL.sRGBWrite = previousSRGBWrite;
                UnityEngine.Object.DestroyImmediate(source);
                if (baked != null)
                    UnityEngine.Object.DestroyImmediate(baked);
            }
        }

        #endregion
    }
}
