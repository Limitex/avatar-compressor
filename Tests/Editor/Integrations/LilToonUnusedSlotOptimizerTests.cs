using dev.limitex.avatar.compressor.editor.texture.integrations;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class LilToonUnusedSlotOptimizerTests
    {
        // lilToon is optional, so these tests cover a project with it and a project without it.
        // Tests that call the real lilToon API are ignored when lilToon is absent, and the
        // absent-path tests are ignored when it is installed. Each case has a sentinel test that
        // looks up the lilToon shader and fails with Assert, so a broken reflection bridge shows up
        // as a failure instead of every test being skipped.

        [Test]
        public void Constructor_DoesNotThrow_RegardlessOfLilToonPresence()
        {
            Assert.DoesNotThrow(() => new LilToonUnusedSlotOptimizer());
        }

        [Test]
        public void ClearUnusedSlots_DoesNotThrow_OnNullMaterial()
        {
            var optimizer = new LilToonUnusedSlotOptimizer();
            Assert.DoesNotThrow(() => optimizer.ClearUnusedSlots(null, null));
        }

        // If the bridge broke, every test below that depends on IsAvailable would be skipped and
        // nothing would fail. The shader lookup does not go through the bridge, so an installed
        // lilToon with an unresolved bridge fails here.
        [Test]
        public void IsAvailable_True_WhenLilToonIsInstalled()
        {
            if (Shader.Find("lilToon") == null)
                Assert.Ignore("lilToon not installed; present-path sentinel skipped.");

            Assert.That(
                new LilToonUnusedSlotOptimizer().IsAvailable,
                Is.True,
                "The lilToon shader was found, but the reflection bridge to "
                    + "lilMaterialUtils.RemoveUnusedTexture did not resolve. The type or method name "
                    + "may be out of date, the lilToon API may have changed, or the package may have "
                    + "failed to resolve. Without this check, every real-API test would be skipped."
            );
        }

        // These tests only run in a project without lilToon. They look up the lilToon shader and
        // fail with Assert, so a bridge that wrongly reports itself as available fails the test
        // instead of skipping it.
        #region lilToon absent (runs only in a project without lilToon)

        [Test]
        public void IsAvailable_False_WhenLilToonIsAbsent()
        {
            if (Shader.Find("lilToon") != null)
                Assert.Ignore("lilToon installed; absent-path sentinel skipped.");

            Assert.That(
                new LilToonUnusedSlotOptimizer().IsAvailable,
                Is.False,
                "The lilToon shader was not found, yet the reflection bridge reported the API as "
                    + "available. The optional-dependency guard is broken, so the feature would call "
                    + "a type that should be absent."
            );
        }

        [Test]
        public void ClearUnusedSlots_IsNoOp_WhenLilToonIsAbsent()
        {
            if (Shader.Find("lilToon") != null)
                Assert.Ignore("lilToon installed; absent-path no-op check skipped.");

            var shader = Shader.Find("Hidden/LAC/Tests/UnusedSlot");
            Assert.That(shader, Is.Not.Null);

            var optimizer = new LilToonUnusedSlotOptimizer();
            var material = new Material(shader);
            var texture = new Texture2D(4, 4);
            try
            {
                material.SetTexture("_EmissionMap", texture);

                optimizer.ClearUnusedSlots(material, new[] { "_SomeAnimatedProp" });

                Assert.That(material.GetTexture("_EmissionMap"), Is.EqualTo(texture));
            }
            finally
            {
                Object.DestroyImmediate(material);
                Object.DestroyImmediate(texture);
            }
        }

        #endregion

        // These tests call the real lilToon API through the reflection bridge, so they only run
        // when lilToon is installed. They pin the lilToon behavior that the integration depends
        // on. That covers clearing gated by feature toggles, the protection of animated
        // properties, the check on the shader name, and the _AudioLinkMask quirk that the wrapper
        // works around.
        #region Real lilToon behavior (requires lilToon installed)

        [Test]
        public void ClearUnusedSlots_OnLilToonMaterial_ClearsSlot_WhenToggleOff()
        {
            var optimizer = CreateInstalledOptimizer();
            WithLilToonMaterial(
                (material, texture) =>
                {
                    material.SetFloat("_UseEmission", 0f);
                    material.SetTexture("_EmissionMap", texture);

                    optimizer.ClearUnusedSlots(material, new string[0]);

                    Assert.That(material.GetTexture("_EmissionMap"), Is.Null);
                }
            );
        }

        [Test]
        public void ClearUnusedSlots_OnLilToonMaterial_KeepsSlot_WhenToggleOn()
        {
            var optimizer = CreateInstalledOptimizer();
            WithLilToonMaterial(
                (material, texture) =>
                {
                    material.SetFloat("_UseEmission", 1f);
                    material.SetTexture("_EmissionMap", texture);

                    optimizer.ClearUnusedSlots(material, new string[0]);

                    Assert.That(material.GetTexture("_EmissionMap"), Is.EqualTo(texture));
                }
            );
        }

        [Test]
        public void ClearUnusedSlots_OnLilToonMaterial_KeepsSlot_WhenToggleAnimated()
        {
            // A feature that a menu animation turns on keeps its slot even though it is off in the
            // material. lilToon itself does this through its handling of animated properties.
            var optimizer = CreateInstalledOptimizer();
            WithLilToonMaterial(
                (material, texture) =>
                {
                    material.SetFloat("_UseEmission", 0f);
                    material.SetTexture("_EmissionMap", texture);

                    optimizer.ClearUnusedSlots(material, new[] { "_UseEmission" });

                    Assert.That(material.GetTexture("_EmissionMap"), Is.EqualTo(texture));
                }
            );
        }

        [Test]
        public void ClearUnusedSlots_OnLilToonMaterial_PreservesAudioLinkMask_InSpectrumMaskMode()
        {
            // lilToon clears the mask for static UV mode 4 even though the shader samples it in
            // that mode. The wrapper's guard has to keep the mask anyway.
            var optimizer = CreateInstalledOptimizer();
            WithLilToonMaterial(
                (material, texture) =>
                {
                    material.SetFloat("_UseAudioLink", 1f);
                    material.SetFloat("_AudioLinkUVMode", 4f);
                    material.SetTexture("_AudioLinkMask", texture);

                    optimizer.ClearUnusedSlots(material, new string[0]);

                    Assert.That(material.GetTexture("_AudioLinkMask"), Is.EqualTo(texture));
                }
            );
        }

        [Test]
        public void ClearUnusedSlots_OnLilToonMaterial_PreservesAudioLinkMask_WhenUvModeAnimated()
        {
            // lilToon clears the mask when _AudioLinkUVMode is animated, which is the opposite of
            // how it treats other animated properties. The wrapper has to restore the mask.
            var optimizer = CreateInstalledOptimizer();
            WithLilToonMaterial(
                (material, texture) =>
                {
                    material.SetFloat("_UseAudioLink", 1f);
                    material.SetFloat("_AudioLinkUVMode", 3f);
                    material.SetTexture("_AudioLinkMask", texture);

                    optimizer.ClearUnusedSlots(material, new[] { "_AudioLinkUVMode" });

                    Assert.That(material.GetTexture("_AudioLinkMask"), Is.EqualTo(texture));
                }
            );
        }

        [Test]
        public void ClearUnusedSlots_OnLilToonMaterial_KeepsAudioLinkMask_InMaskMode()
        {
            // lilToon keeps the mask for static mode 3 on its own, and the wrapper leaves it alone.
            var optimizer = CreateInstalledOptimizer();
            WithLilToonMaterial(
                (material, texture) =>
                {
                    material.SetFloat("_UseAudioLink", 1f);
                    material.SetFloat("_AudioLinkUVMode", 3f);
                    material.SetTexture("_AudioLinkMask", texture);

                    optimizer.ClearUnusedSlots(material, new string[0]);

                    Assert.That(material.GetTexture("_AudioLinkMask"), Is.EqualTo(texture));
                }
            );
        }

        [Test]
        public void ClearUnusedSlots_OnLilToonMaterial_ClearsAudioLinkMask_WhenFeatureOff()
        {
            // AudioLink is off and not animated, so the mask is unused and the wrapper's guard
            // does not keep it.
            var optimizer = CreateInstalledOptimizer();
            WithLilToonMaterial(
                (material, texture) =>
                {
                    material.SetFloat("_UseAudioLink", 0f);
                    material.SetFloat("_AudioLinkUVMode", 4f);
                    material.SetTexture("_AudioLinkMask", texture);

                    optimizer.ClearUnusedSlots(material, new string[0]);

                    Assert.That(material.GetTexture("_AudioLinkMask"), Is.Null);
                }
            );
        }

        [Test]
        public void ClearUnusedSlots_LeavesNonLilToonMaterial_Untouched()
        {
            // RemoveUnusedTexture checks the shader name itself, which makes it safe for the
            // pruner to call the optimizer on every material of the avatar.
            var optimizer = CreateInstalledOptimizer();

            var shader = Shader.Find("Hidden/LAC/Tests/UnusedSlot");
            Assert.That(shader, Is.Not.Null);

            var material = new Material(shader);
            var texture = new Texture2D(4, 4);
            try
            {
                material.SetTexture("_EmissionMap", texture);

                optimizer.ClearUnusedSlots(material, new string[0]);

                Assert.That(material.GetTexture("_EmissionMap"), Is.EqualTo(texture));
            }
            finally
            {
                Object.DestroyImmediate(material);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void ClearUnusedSlots_DoesNotTouchOriginalTextureAsset_WhenSlotCleared()
        {
            var optimizer = CreateInstalledOptimizer();
            WithLilToonMaterialAndAssetTexture(
                (material, texture, assetPath, guid) =>
                {
                    material.SetFloat("_UseEmission", 0f);
                    material.SetTexture("_EmissionMap", texture);

                    optimizer.ClearUnusedSlots(material, new string[0]);

                    // Check that lilToon cleared the slot first. Otherwise the asset checks below
                    // would prove nothing.
                    Assert.That(
                        material.GetTexture("_EmissionMap"),
                        Is.Null,
                        "lilToon should clear a slot whose feature is off and not animated. "
                            + "Otherwise this test proves nothing."
                    );

                    Assert.That(
                        texture == null,
                        Is.False,
                        "Original texture asset must not be destroyed by slot clearing."
                    );
                    Assert.That(
                        AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath),
                        Is.SameAs(texture),
                        "Original texture asset file must still exist and resolve to the same instance."
                    );
                    Assert.That(
                        AssetDatabase.AssetPathToGUID(assetPath),
                        Is.EqualTo(guid),
                        "Original texture asset GUID must be unchanged."
                    );
                }
            );
        }

        private static LilToonUnusedSlotOptimizer CreateInstalledOptimizer()
        {
            var optimizer = new LilToonUnusedSlotOptimizer();
            if (!optimizer.IsAvailable)
            {
                if (Shader.Find("lilToon") == null)
                    Assert.Ignore(
                        "lilToon is not installed in this project; skipping the real-API integration check."
                    );

                Assert.Fail(
                    "lilToon is installed, but the reflection bridge to "
                        + "lilMaterialUtils.RemoveUnusedTexture is unavailable."
                );
            }

            return optimizer;
        }

        private static void WithLilToonMaterial(System.Action<Material, Texture2D> test)
        {
            var shader = Shader.Find("lilToon");
            Assert.That(
                shader,
                Is.Not.Null,
                "The lilToon API resolved but the 'lilToon' shader was not found."
            );

            var material = new Material(shader);
            var texture = new Texture2D(4, 4);
            try
            {
                test(material, texture);
            }
            finally
            {
                Object.DestroyImmediate(material);
                Object.DestroyImmediate(texture);
            }
        }

        // Works like WithLilToonMaterial, but the texture is a real asset on disk with a path and
        // a GUID, so a test can check that the original asset survives the lilToon call.
        private static void WithLilToonMaterialAndAssetTexture(
            System.Action<Material, Texture2D, string, string> test
        )
        {
            var shader = Shader.Find("lilToon");
            Assert.That(
                shader,
                Is.Not.Null,
                "The lilToon API resolved but the 'lilToon' shader was not found."
            );

            if (!AssetDatabase.IsValidFolder(TestAssetFolder))
                AssetDatabase.CreateFolder("Assets", TestAssetFolderName);

            string assetPath =
                $"{TestAssetFolder}/UnusedSlotAssetGuard_{System.Guid.NewGuid():N}.asset";
            AssetDatabase.CreateAsset(new Texture2D(4, 4), assetPath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            string guid = AssetDatabase.AssetPathToGUID(assetPath);

            var material = new Material(shader);
            try
            {
                test(material, texture, assetPath, guid);
            }
            finally
            {
                Object.DestroyImmediate(material);
                AssetDatabase.DeleteAsset(assetPath);
            }
        }

        private const string TestAssetFolderName = "_LAC_TMP";
        private const string TestAssetFolder = "Assets/" + TestAssetFolderName;

        #endregion

        // lilToon keeps _AudioLinkMask only for static UV mode 3, but the shader samples the mask
        // in mode 3 and in mode 4 (Spectrum Mask). lilToon also clears the mask when
        // _AudioLinkUVMode is animated, which is the opposite of how it protects other animated
        // properties. The guard tested here decides when the wrapper keeps the mask across the
        // lilToon call. These tests do not need lilToon.
        #region ShouldPreserveAudioLinkMask

        [Test]
        public void ShouldPreserveAudioLinkMask_True_WhenUvModeAnimatedAndToggleOn()
        {
            WithAudioLinkMaterial(
                useAudioLink: 1f,
                uvMode: 3f,
                material =>
                    Assert.That(
                        LilToonUnusedSlotOptimizer.ShouldPreserveAudioLinkMask(
                            material,
                            new[] { "_AudioLinkUVMode" }
                        ),
                        Is.True
                    )
            );
        }

        [Test]
        public void ShouldPreserveAudioLinkMask_True_WhenUvModeAndToggleBothAnimated()
        {
            WithAudioLinkMaterial(
                useAudioLink: 0f,
                uvMode: 3f,
                material =>
                    Assert.That(
                        LilToonUnusedSlotOptimizer.ShouldPreserveAudioLinkMask(
                            material,
                            new[] { "_AudioLinkUVMode", "_UseAudioLink" }
                        ),
                        Is.True
                    )
            );
        }

        [Test]
        public void ShouldPreserveAudioLinkMask_True_WhenStaticUvModeIsSpectrumMask()
        {
            // lilToon clears the mask whenever the static mode is not 3, but mode 4 samples the
            // mask too. No animation is involved here.
            WithAudioLinkMaterial(
                useAudioLink: 1f,
                uvMode: 4f,
                material =>
                    Assert.That(
                        LilToonUnusedSlotOptimizer.ShouldPreserveAudioLinkMask(
                            material,
                            new string[0]
                        ),
                        Is.True
                    )
            );
        }

        [Test]
        public void ShouldPreserveAudioLinkMask_False_WhenStaticUvModeDoesNotUseMask()
        {
            // Mode 0 does not sample the mask and nothing is animated, so the mask is unused.
            // lilToon clears it and the guard does not step in.
            WithAudioLinkMaterial(
                useAudioLink: 1f,
                uvMode: 0f,
                material =>
                    Assert.That(
                        LilToonUnusedSlotOptimizer.ShouldPreserveAudioLinkMask(
                            material,
                            new[] { "_UseEmission" }
                        ),
                        Is.False
                    )
            );
        }

        [Test]
        public void ShouldPreserveAudioLinkMask_False_WhenStaticUvModeIsMaskMode()
        {
            // lilToon keeps the mask for static mode 3 on its own, so the guard does not need to.
            WithAudioLinkMaterial(
                useAudioLink: 1f,
                uvMode: 3f,
                material =>
                    Assert.That(
                        LilToonUnusedSlotOptimizer.ShouldPreserveAudioLinkMask(
                            material,
                            new[] { "_UseEmission" }
                        ),
                        Is.False
                    )
            );
        }

        [Test]
        public void ShouldPreserveAudioLinkMask_False_WhenFeatureCannotBeActive()
        {
            // The AudioLink toggle is off and not animated, so the feature never runs and clearing
            // the mask is correct, even in mode 4.
            WithAudioLinkMaterial(
                useAudioLink: 0f,
                uvMode: 4f,
                material =>
                    Assert.That(
                        LilToonUnusedSlotOptimizer.ShouldPreserveAudioLinkMask(
                            material,
                            new[] { "_AudioLinkUVMode" }
                        ),
                        Is.False
                    )
            );
        }

        [Test]
        public void ShouldPreserveAudioLinkMask_False_WhenShaderLacksAudioLinkProperties()
        {
            var shader = Shader.Find("Standard");
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);
            try
            {
                Assert.That(
                    LilToonUnusedSlotOptimizer.ShouldPreserveAudioLinkMask(
                        material,
                        new[] { "_AudioLinkUVMode" }
                    ),
                    Is.False
                );
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void ShouldPreserveAudioLinkMask_False_WhenMaterialIsNull()
        {
            Assert.That(
                LilToonUnusedSlotOptimizer.ShouldPreserveAudioLinkMask(
                    null,
                    new[] { "_AudioLinkUVMode" }
                ),
                Is.False
            );
        }

        [Test]
        public void ShouldPreserveAudioLinkMask_NullAnimatedProperties_StillAppliesStaticUvModeRules()
        {
            // A null animated array must not turn off the static spectrum-mask preservation.
            WithAudioLinkMaterial(
                useAudioLink: 1f,
                uvMode: 4f,
                material =>
                    Assert.That(
                        LilToonUnusedSlotOptimizer.ShouldPreserveAudioLinkMask(material, null),
                        Is.True
                    )
            );
            WithAudioLinkMaterial(
                useAudioLink: 1f,
                uvMode: 3f,
                material =>
                    Assert.That(
                        LilToonUnusedSlotOptimizer.ShouldPreserveAudioLinkMask(material, null),
                        Is.False
                    )
            );
        }

        private static void WithAudioLinkMaterial(
            float useAudioLink,
            float uvMode,
            System.Action<Material> assert
        )
        {
            var shader = Shader.Find("Hidden/LAC/Tests/UnusedSlot");
            Assert.That(shader, Is.Not.Null);

            var material = new Material(shader);
            try
            {
                material.SetFloat("_UseAudioLink", useAudioLink);
                material.SetFloat("_AudioLinkUVMode", uvMode);
                assert(material);
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        #endregion
    }
}
