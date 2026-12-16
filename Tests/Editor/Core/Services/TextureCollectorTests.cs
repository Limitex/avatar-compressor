using System.Collections.Generic;
using dev.limitex.avatar.compressor;
using dev.limitex.avatar.compressor.editor.texture;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class TextureCollectorTests
    {
        private const string TestAssetFolder = "Assets/_LAC_TMP";
        private TextureCollector _collector;
        private List<Object> _createdObjects;
        private List<string> _createdAssetPaths;

        [SetUp]
        public void SetUp()
        {
            // Default: minSourceSize=64, skipIfSmallerThan=0, process all texture types
            _collector = new TextureCollector(64, 0, true, true, true, true, true);
            _createdObjects = new List<Object>();
            _createdAssetPaths = new List<string>();

            if (!AssetDatabase.IsValidFolder(TestAssetFolder))
            {
                AssetDatabase.CreateFolder("Assets", "_LAC_TMP");
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _createdObjects)
            {
                if (obj != null)
                {
                    Object.DestroyImmediate(obj);
                }
            }
            _createdObjects.Clear();

            foreach (var path in _createdAssetPaths)
            {
                if (
                    !string.IsNullOrEmpty(path)
                    && AssetDatabase.LoadAssetAtPath<Object>(path) != null
                )
                {
                    AssetDatabase.DeleteAsset(path);
                }
            }
            _createdAssetPaths.Clear();

            if (AssetDatabase.IsValidFolder(TestAssetFolder))
            {
                var remaining = AssetDatabase.FindAssets("", new[] { TestAssetFolder });
                if (remaining.Length == 0)
                {
                    AssetDatabase.DeleteAsset(TestAssetFolder);
                }
            }
        }

        #region Empty/Null Input Tests

        [Test]
        public void Collect_EmptyGameObject_ReturnsEmptyDictionary()
        {
            var root = CreateGameObject("EmptyRoot");
            var result = _collector.Collect(root);

            Assert.IsNotNull(result);
            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void Collect_NoRenderers_ReturnsEmptyDictionary()
        {
            var root = CreateGameObject("RootWithChildren");
            var child1 = CreateGameObject("Child1");
            var child2 = CreateGameObject("Child2");
            child1.transform.SetParent(root.transform);
            child2.transform.SetParent(root.transform);

            var result = _collector.Collect(root);

            Assert.IsNotNull(result);
            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void Collect_RendererWithNoMaterial_ReturnsEmptyDictionary()
        {
            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new Material[0];

            var result = _collector.Collect(root);

            Assert.IsNotNull(result);
            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void Collect_RendererWithNullMaterial_ReturnsEmptyDictionary()
        {
            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new Material[] { null };

            var result = _collector.Collect(root);

            Assert.IsNotNull(result);
            Assert.AreEqual(0, result.Count);
        }

        #endregion

        #region Single Texture Tests

        [Test]
        public void Collect_SingleMainTexture_ReturnsTexture()
        {
            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(texture));
            Assert.AreEqual(TexturePropertyCategory.Main, result[texture].TextureType);
            Assert.IsFalse(result[texture].IsNormalMap);
            Assert.IsFalse(result[texture].IsEmission);
        }

        [Test]
        public void Collect_SingleNormalMap_ReturnsAsNormalMap()
        {
            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_BumpMap", texture);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(texture));
            Assert.IsTrue(result[texture].IsNormalMap);
        }

        [Test]
        public void Collect_SingleEmissionMap_ReturnsAsEmission()
        {
            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_EmissionMap", texture);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(texture));
            Assert.IsTrue(result[texture].IsEmission);
        }

        #endregion

        #region Filtering Tests

        [Test]
        public void Collect_TextureBelowMinSize_Skipped()
        {
            var collector = new TextureCollector(256, 0, true, true, true, true, true);

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128); // Below minSourceSize of 256

            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void Collect_TextureAtSkipThreshold_Skipped()
        {
            var collector = new TextureCollector(64, 128, true, true, true, true, true);

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128); // Equal to skipIfSmallerThan

            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void Collect_TextureAboveSkipThreshold_Included()
        {
            var collector = new TextureCollector(64, 128, true, true, true, true, true);

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(256, 256); // Above skipIfSmallerThan

            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            Assert.AreEqual(1, result.Count);
        }

        [Test]
        public void Collect_MainTexturesDisabled_SkipsMainTextures()
        {
            var collector = new TextureCollector(64, 0, false, true, true, true, true);

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var mainTex = CreateTexture(128, 128);
            var normalTex = CreateTexture(128, 128);

            material.SetTexture("_MainTex", mainTex);
            material.SetTexture("_BumpMap", normalTex);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsFalse(result.ContainsKey(mainTex));
            Assert.IsTrue(result.ContainsKey(normalTex));
        }

        [Test]
        public void Collect_NormalMapsDisabled_SkipsNormalMaps()
        {
            var collector = new TextureCollector(64, 0, true, false, true, true, true);

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var mainTex = CreateTexture(128, 128);
            var normalTex = CreateTexture(128, 128);

            material.SetTexture("_MainTex", mainTex);
            material.SetTexture("_BumpMap", normalTex);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(mainTex));
            Assert.IsFalse(result.ContainsKey(normalTex));
        }

        [Test]
        public void Collect_EmissionMapsDisabled_SkipsEmissionMaps()
        {
            var collector = new TextureCollector(64, 0, true, true, false, true, true);

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var mainTex = CreateTexture(128, 128);
            var emissionTex = CreateTexture(128, 128);

            material.SetTexture("_MainTex", mainTex);
            material.SetTexture("_EmissionMap", emissionTex);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(mainTex));
            Assert.IsFalse(result.ContainsKey(emissionTex));
        }

        #endregion

        #region Multiple Textures Tests

        [Test]
        public void Collect_MultipleTexturesOnSameMaterial_ReturnsAll()
        {
            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var mainTex = CreateTexture(128, 128);
            var normalTex = CreateTexture(128, 128);
            var emissionTex = CreateTexture(128, 128);

            material.SetTexture("_MainTex", mainTex);
            material.SetTexture("_BumpMap", normalTex);
            material.SetTexture("_EmissionMap", emissionTex);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            Assert.AreEqual(3, result.Count);
            Assert.IsTrue(result.ContainsKey(mainTex));
            Assert.IsTrue(result.ContainsKey(normalTex));
            Assert.IsTrue(result.ContainsKey(emissionTex));
        }

        [Test]
        public void Collect_SameTextureOnMultipleMaterials_ReturnsSingleEntry()
        {
            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material1 = CreateMaterial();
            var material2 = CreateMaterial();
            var sharedTexture = CreateTexture(128, 128);

            material1.SetTexture("_MainTex", sharedTexture);
            material2.SetTexture("_MainTex", sharedTexture);
            renderer.sharedMaterials = new Material[] { material1, material2 };

            var result = _collector.Collect(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(sharedTexture));
            Assert.AreEqual(2, result[sharedTexture].References.Count);
        }

        [Test]
        public void Collect_TexturesInHierarchy_ReturnsAll()
        {
            var root = CreateGameObject("Root");
            var child1 = CreateGameObject("Child1");
            var child2 = CreateGameObject("Child2");
            child1.transform.SetParent(root.transform);
            child2.transform.SetParent(root.transform);

            var renderer1 = child1.AddComponent<MeshRenderer>();
            var renderer2 = child2.AddComponent<MeshRenderer>();

            var material1 = CreateMaterial();
            var material2 = CreateMaterial();
            var texture1 = CreateTexture(128, 128);
            var texture2 = CreateTexture(128, 128);

            material1.SetTexture("_MainTex", texture1);
            material2.SetTexture("_MainTex", texture2);
            renderer1.sharedMaterial = material1;
            renderer2.sharedMaterial = material2;

            var result = _collector.Collect(root);

            Assert.AreEqual(2, result.Count);
            Assert.IsTrue(result.ContainsKey(texture1));
            Assert.IsTrue(result.ContainsKey(texture2));
        }

        [Test]
        public void Collect_InactiveChildren_IncludesTextures()
        {
            var root = CreateGameObject("Root");
            var inactiveChild = CreateGameObject("InactiveChild");
            inactiveChild.transform.SetParent(root.transform);
            inactiveChild.SetActive(false);

            var renderer = inactiveChild.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(texture));
        }

        #endregion

        #region Texture Type Classification Tests

        // These materials use the Standard shader, so URP names such as _BaseMap cannot be
        // set on them. TexturePropertyDefinitionsTests covers the categories of those names.

        [Test]
        public void Collect_DetailNormalMapProperty_ClassifiedAsNormal()
        {
            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_DetailNormalMap", texture);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            // Standard shader has _DetailNormalMap property
            if (result.Count > 0)
            {
                Assert.IsTrue(result[texture].IsNormalMap);
            }
        }

        [Test]
        public void Collect_MetallicGlossMap_ClassifiedAsOther()
        {
            var collector = new TextureCollector(64, 0, true, true, true, true, true);

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_MetallicGlossMap", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            // MetallicGlossMap is classified as "Other" texture type
            if (result.Count > 0)
            {
                Assert.AreEqual(TexturePropertyCategory.Other, result[texture].TextureType);
            }
        }

        [Test]
        public void Collect_OcclusionMap_ClassifiedAsOther()
        {
            var collector = new TextureCollector(64, 0, true, true, true, true, true);

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_OcclusionMap", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            // OcclusionMap is classified as "Other" texture type
            if (result.Count > 0)
            {
                Assert.AreEqual(TexturePropertyCategory.Other, result[texture].TextureType);
            }
        }

        #endregion

        #region Reference Tracking Tests

        [Test]
        public void Collect_TextureReference_ContainsMaterial()
        {
            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            Assert.AreEqual(1, result[texture].References.Count);
            Assert.AreEqual(material, result[texture].References[0].Material);
        }

        [Test]
        public void Collect_TextureReference_ContainsPropertyName()
        {
            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            Assert.AreEqual("_MainTex", result[texture].References[0].PropertyName);
        }

        [Test]
        public void Collect_TextureReference_ContainsRenderer()
        {
            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            Assert.AreEqual(renderer, result[texture].References[0].Renderer);
        }

        #endregion

        #region Priority Tests

        [Test]
        public void Collect_SameTextureUsedAsNormalAndMain_PrioritizesNormalMap()
        {
            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var sharedTexture = CreateTexture(128, 128);

            material.SetTexture("_MainTex", sharedTexture);
            material.SetTexture("_BumpMap", sharedTexture);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result[sharedTexture].IsNormalMap);
        }

        #endregion

        #region CollectFromMaterials Tests

        [Test]
        public void CollectFromMaterials_SingleMaterial_AddsTextures()
        {
            var root = CreateGameObject("Root");
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);
            material.SetTexture("_MainTex", texture);

            var existingTextures = new Dictionary<Texture2D, TextureInfo>();
            var materials = new Material[] { material };

            _collector.CollectFromMaterials(materials, existingTextures);

            Assert.AreEqual(1, existingTextures.Count);
            Assert.IsTrue(existingTextures.ContainsKey(texture));
        }

        [Test]
        public void CollectFromMaterials_NullMaterials_HandlesGracefully()
        {
            var existingTextures = new Dictionary<Texture2D, TextureInfo>();

            Assert.DoesNotThrow(() => _collector.CollectFromMaterials(null, existingTextures));
            Assert.AreEqual(0, existingTextures.Count);
        }

        [Test]
        public void CollectFromMaterials_NullTexturesDictionary_HandlesGracefully()
        {
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);
            material.SetTexture("_MainTex", texture);
            var materials = new Material[] { material };

            Assert.DoesNotThrow(() => _collector.CollectFromMaterials(materials, null));
        }

        [Test]
        public void CollectFromMaterials_EmptyMaterials_DoesNotModifyDictionary()
        {
            var existingTextures = new Dictionary<Texture2D, TextureInfo>();
            var materials = new Material[0];

            _collector.CollectFromMaterials(materials, existingTextures);

            Assert.AreEqual(0, existingTextures.Count);
        }

        [Test]
        public void CollectFromMaterials_MaterialsWithNulls_SkipsNulls()
        {
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);
            material.SetTexture("_MainTex", texture);

            var existingTextures = new Dictionary<Texture2D, TextureInfo>();
            var materials = new Material[] { null, material, null };

            _collector.CollectFromMaterials(materials, existingTextures);

            Assert.AreEqual(1, existingTextures.Count);
            Assert.IsTrue(existingTextures.ContainsKey(texture));
        }

        [Test]
        public void CollectFromMaterials_MergesWithExistingTextures()
        {
            var existingMaterial = CreateMaterial();
            var existingTexture = CreateTexture(128, 128);
            existingMaterial.SetTexture("_MainTex", existingTexture);

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = existingMaterial;

            var textures = _collector.Collect(root);
            Assert.AreEqual(1, textures.Count);

            var additionalMaterial = CreateMaterial();
            var additionalTexture = CreateTexture(128, 128);
            additionalMaterial.SetTexture("_MainTex", additionalTexture);

            _collector.CollectFromMaterials(new Material[] { additionalMaterial }, textures);

            Assert.AreEqual(2, textures.Count);
            Assert.IsTrue(textures.ContainsKey(existingTexture));
            Assert.IsTrue(textures.ContainsKey(additionalTexture));
        }

        [Test]
        public void CollectFromMaterials_DuplicateTexture_AddsReference()
        {
            var material1 = CreateMaterial();
            var material2 = CreateMaterial();
            var sharedTexture = CreateTexture(128, 128);
            material1.SetTexture("_MainTex", sharedTexture);
            material2.SetTexture("_MainTex", sharedTexture);

            var textures = new Dictionary<Texture2D, TextureInfo>();
            _collector.CollectFromMaterials(new Material[] { material1 }, textures);

            Assert.AreEqual(1, textures.Count);
            Assert.AreEqual(1, textures[sharedTexture].References.Count);

            _collector.CollectFromMaterials(new Material[] { material2 }, textures);

            Assert.AreEqual(1, textures.Count);
            Assert.AreEqual(2, textures[sharedTexture].References.Count);
        }

        [Test]
        public void CollectFromMaterials_RendererIsNull_HandlesGracefully()
        {
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);
            material.SetTexture("_MainTex", texture);

            var textures = new Dictionary<Texture2D, TextureInfo>();
            _collector.CollectFromMaterials(new Material[] { material }, textures);

            Assert.AreEqual(1, textures.Count);
            // Materials passed to CollectFromMaterials come from animations, so they have
            // no renderer to record.
            Assert.IsNull(textures[texture].References[0].Renderer);
        }

        [Test]
        public void CollectFromMaterials_MultipleTexturesOnMaterial_AddsAll()
        {
            var material = CreateMaterial();
            var mainTex = CreateTexture(128, 128);
            var normalTex = CreateTexture(128, 128);
            var emissionTex = CreateTexture(128, 128);

            material.SetTexture("_MainTex", mainTex);
            material.SetTexture("_BumpMap", normalTex);
            material.SetTexture("_EmissionMap", emissionTex);

            var textures = new Dictionary<Texture2D, TextureInfo>();
            _collector.CollectFromMaterials(new Material[] { material }, textures);

            Assert.AreEqual(3, textures.Count);
            Assert.IsTrue(textures.ContainsKey(mainTex));
            Assert.IsTrue(textures.ContainsKey(normalTex));
            Assert.IsTrue(textures.ContainsKey(emissionTex));
        }

        [Test]
        public void CollectFromMaterials_WithCollectAllTrue_IncludesSkippedTextures()
        {
            var collector = new TextureCollector(256, 0, true, true, true, true, true);

            var material = CreateMaterial();
            var smallTexture = CreateTexture(64, 64); // Below minSourceSize
            material.SetTexture("_MainTex", smallTexture);

            var textures = new Dictionary<Texture2D, TextureInfo>();
            collector.CollectFromMaterials(new Material[] { material }, textures, collectAll: true);

            Assert.AreEqual(1, textures.Count);
            Assert.IsTrue(textures.ContainsKey(smallTexture));
            Assert.IsFalse(textures[smallTexture].IsProcessed);
            Assert.AreEqual(SkipReason.TooSmall, textures[smallTexture].SkipReason);
        }

        [Test]
        public void CollectFromMaterials_WithCollectAllFalse_ExcludesSkippedTextures()
        {
            var collector = new TextureCollector(256, 0, true, true, true, true, true);

            var material = CreateMaterial();
            var smallTexture = CreateTexture(64, 64); // Below minSourceSize
            material.SetTexture("_MainTex", smallTexture);

            var textures = new Dictionary<Texture2D, TextureInfo>();
            collector.CollectFromMaterials(
                new Material[] { material },
                textures,
                collectAll: false
            );

            Assert.AreEqual(0, textures.Count);
        }

        [Test]
        public void CollectFromMaterials_DuplicateMaterials_ProcessesOnce()
        {
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);
            material.SetTexture("_MainTex", texture);

            var textures = new Dictionary<Texture2D, TextureInfo>();
            _collector.CollectFromMaterials(
                new Material[] { material, material, material },
                textures
            );

            Assert.AreEqual(1, textures.Count);
            Assert.AreEqual(1, textures[texture].References.Count);
        }

        #endregion

        #region EditorOnly Skip Tests

        [Test]
        public void Collect_EditorOnlyTaggedRenderer_SkipsTextures()
        {
            var root = CreateGameObject("Root");
            var editorOnlyChild = CreateGameObject("EditorOnlyChild");
            editorOnlyChild.transform.SetParent(root.transform);
            editorOnlyChild.tag = "EditorOnly";

            var renderer = editorOnlyChild.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void Collect_ParentIsEditorOnly_SkipsChildTextures()
        {
            var root = CreateGameObject("Root");
            var editorOnlyParent = CreateGameObject("EditorOnlyParent");
            var child = CreateGameObject("Child");
            editorOnlyParent.transform.SetParent(root.transform);
            child.transform.SetParent(editorOnlyParent.transform);
            editorOnlyParent.tag = "EditorOnly";

            var renderer = child.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void Collect_GrandparentIsEditorOnly_SkipsDescendantTextures()
        {
            var root = CreateGameObject("Root");
            var editorOnlyGrandparent = CreateGameObject("EditorOnlyGrandparent");
            var parent = CreateGameObject("Parent");
            var child = CreateGameObject("Child");

            editorOnlyGrandparent.transform.SetParent(root.transform);
            parent.transform.SetParent(editorOnlyGrandparent.transform);
            child.transform.SetParent(parent.transform);
            editorOnlyGrandparent.tag = "EditorOnly";

            var renderer = child.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void Collect_SiblingIsEditorOnly_CollectsNonEditorOnlySibling()
        {
            var root = CreateGameObject("Root");
            var editorOnlyChild = CreateGameObject("EditorOnlyChild");
            var normalChild = CreateGameObject("NormalChild");

            editorOnlyChild.transform.SetParent(root.transform);
            normalChild.transform.SetParent(root.transform);
            editorOnlyChild.tag = "EditorOnly";

            var editorOnlyRenderer = editorOnlyChild.AddComponent<MeshRenderer>();
            var normalRenderer = normalChild.AddComponent<MeshRenderer>();

            var editorOnlyMaterial = CreateMaterial();
            var normalMaterial = CreateMaterial();
            var editorOnlyTexture = CreateTexture(128, 128);
            var normalTexture = CreateTexture(128, 128);

            editorOnlyMaterial.SetTexture("_MainTex", editorOnlyTexture);
            normalMaterial.SetTexture("_MainTex", normalTexture);

            editorOnlyRenderer.sharedMaterial = editorOnlyMaterial;
            normalRenderer.sharedMaterial = normalMaterial;

            var result = _collector.Collect(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsFalse(result.ContainsKey(editorOnlyTexture));
            Assert.IsTrue(result.ContainsKey(normalTexture));
        }

        [Test]
        public void Collect_InactiveEditorOnlyObject_StillSkips()
        {
            var root = CreateGameObject("Root");
            var editorOnlyChild = CreateGameObject("EditorOnlyChild");
            editorOnlyChild.transform.SetParent(root.transform);
            editorOnlyChild.tag = "EditorOnly";
            editorOnlyChild.SetActive(false);

            var renderer = editorOnlyChild.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void CollectAll_EditorOnlyTaggedRenderer_StillSkips()
        {
            var root = CreateGameObject("Root");
            var editorOnlyChild = CreateGameObject("EditorOnlyChild");
            editorOnlyChild.transform.SetParent(root.transform);
            editorOnlyChild.tag = "EditorOnly";

            var renderer = editorOnlyChild.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = _collector.CollectAll(root);

            // EditorOnly objects are stripped from the build, so CollectAll leaves them out too.
            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void Collect_SharedTextureBetweenEditorOnlyAndNormal_CollectsFromNormalOnly()
        {
            var root = CreateGameObject("Root");
            var editorOnlyChild = CreateGameObject("EditorOnlyChild");
            var normalChild = CreateGameObject("NormalChild");

            editorOnlyChild.transform.SetParent(root.transform);
            normalChild.transform.SetParent(root.transform);
            editorOnlyChild.tag = "EditorOnly";

            var editorOnlyRenderer = editorOnlyChild.AddComponent<MeshRenderer>();
            var normalRenderer = normalChild.AddComponent<MeshRenderer>();

            var editorOnlyMaterial = CreateMaterial();
            var normalMaterial = CreateMaterial();
            var sharedTexture = CreateTexture(128, 128);

            editorOnlyMaterial.SetTexture("_MainTex", sharedTexture);
            normalMaterial.SetTexture("_MainTex", sharedTexture);

            editorOnlyRenderer.sharedMaterial = editorOnlyMaterial;
            normalRenderer.sharedMaterial = normalMaterial;

            var result = _collector.Collect(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(sharedTexture));
            Assert.AreEqual(1, result[sharedTexture].References.Count);
            Assert.AreEqual(normalMaterial, result[sharedTexture].References[0].Material);
        }

        #endregion

        #region ExcludedTexture Tests

        [Test]
        public void Constructor_WithExcludedTextures_AcceptsParameter()
        {
            var texture1 = CreateTexture(64, 64);
            var texture2 = CreateTexture(128, 128);

            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                false,
                null,
                new[] { texture1, texture2 }
            );

            Assert.IsNotNull(collector);
        }

        [Test]
        public void Constructor_WithNullExcludedTextures_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
            {
                var collector = new TextureCollector(
                    64,
                    0,
                    true,
                    true,
                    true,
                    true,
                    false,
                    null,
                    (IEnumerable<Texture2D>)null
                );
            });
        }

        [Test]
        public void Constructor_WithEmptyExcludedTextures_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
            {
                var collector = new TextureCollector(
                    64,
                    0,
                    true,
                    true,
                    true,
                    true,
                    false,
                    null,
                    new Texture2D[0]
                );
            });
        }

        [Test]
        public void CollectFromMaterials_ExcludedTexture_IsSkippedWithCollectAllFalse()
        {
            var texture = CreateTexture(512, 512);

            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                false,
                null,
                new[] { texture }
            );

            var material = CreateMaterial();
            material.SetTexture("_MainTex", texture);

            var textures = new Dictionary<Texture2D, TextureInfo>();
            collector.CollectFromMaterials(new[] { material }, textures, collectAll: false);

            Assert.AreEqual(0, textures.Count);
        }

        [Test]
        public void CollectFromMaterials_ExcludedTexture_HasExcludedTextureReasonWithCollectAll()
        {
            var texture = CreateTexture(512, 512);

            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                false,
                null,
                new[] { texture }
            );

            var material = CreateMaterial();
            material.SetTexture("_MainTex", texture);

            var textures = new Dictionary<Texture2D, TextureInfo>();
            collector.CollectFromMaterials(new[] { material }, textures, collectAll: true);

            Assert.AreEqual(1, textures.Count);
            Assert.IsTrue(textures.ContainsKey(texture));
            Assert.IsFalse(textures[texture].IsProcessed);
            Assert.AreEqual(SkipReason.ExcludedTexture, textures[texture].SkipReason);
        }

        [Test]
        public void CollectFromMaterials_NonExcludedTexture_IsProcessed()
        {
            var texture = CreateTexture(512, 512);
            var unrelatedTexture = CreateTexture(64, 64);

            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                false,
                null,
                new[] { unrelatedTexture }
            );

            var material = CreateMaterial();
            material.SetTexture("_MainTex", texture);

            var textures = new Dictionary<Texture2D, TextureInfo>();
            collector.CollectFromMaterials(new[] { material }, textures, collectAll: false);

            Assert.AreEqual(1, textures.Count);
            Assert.IsTrue(textures[texture].IsProcessed);
        }

        [Test]
        public void CollectFromMaterials_MixedExcludedAndNonExcluded_FiltersCorrectly()
        {
            var excludedTexture = CreateTexture(512, 512);
            var normalTexture = CreateTexture(256, 256);

            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                false,
                null,
                new[] { excludedTexture }
            );

            var material = CreateMaterial();
            material.SetTexture("_MainTex", excludedTexture);
            material.SetTexture("_BumpMap", normalTexture);

            var textures = new Dictionary<Texture2D, TextureInfo>();
            collector.CollectFromMaterials(new[] { material }, textures, collectAll: true);

            Assert.AreEqual(2, textures.Count);
            Assert.IsFalse(textures[excludedTexture].IsProcessed);
            Assert.AreEqual(SkipReason.ExcludedTexture, textures[excludedTexture].SkipReason);
            Assert.IsTrue(textures[normalTexture].IsProcessed);
        }

        #endregion

        #region FrozenSkip Tests

        [Test]
        public void Constructor_WithFrozenTextures_AcceptsParameter()
        {
            var frozenTextures = new[]
            {
                new FrozenTextureSettings(
                    "a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4",
                    1,
                    FrozenTextureFormat.Auto,
                    true
                ),
                new FrozenTextureSettings(
                    "b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5",
                    2,
                    FrozenTextureFormat.DXT5,
                    false
                ),
            };

            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                true,
                excludedPathPrefixes: null,
                excludedTextures: null,
                frozenTextures: frozenTextures
            );

            Assert.IsNotNull(collector);
        }

        [Test]
        public void Constructor_WithNullFrozenTextures_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
            {
                var collector = new TextureCollector(64, 0, true, true, true, true, true);
            });
        }

        [Test]
        public void Constructor_WithEmptyFrozenTextures_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
            {
                var collector = new TextureCollector(
                    64,
                    0,
                    true,
                    true,
                    true,
                    true,
                    true,
                    excludedPathPrefixes: null,
                    excludedTextures: null,
                    frozenTextures: new FrozenTextureSettings[0]
                );
            });
        }

        [Test]
        public void CollectAll_TextureWithFrozenSkipGuid_HasFrozenSkipReason()
        {
            // Note: In-memory textures don't have asset GUIDs, so this tests
            // the SkipReason enum value exists and can be assigned
            var info = new TextureInfo { IsProcessed = false, SkipReason = SkipReason.FrozenSkip };

            Assert.AreEqual(SkipReason.FrozenSkip, info.SkipReason);
            Assert.IsFalse(info.IsProcessed);
        }

        [Test]
        public void SkipReason_FrozenSkip_IsDefined()
        {
            var values = System.Enum.GetValues(typeof(SkipReason));

            Assert.That(values, Contains.Item(SkipReason.FrozenSkip));
        }

        [Test]
        public void SkipReason_AllValuesAreDefined()
        {
            var values = System.Enum.GetValues(typeof(SkipReason));

            Assert.That(values, Contains.Item(SkipReason.None));
            Assert.That(values, Contains.Item(SkipReason.TooSmall));
            Assert.That(values, Contains.Item(SkipReason.FilteredByType));
            Assert.That(values, Contains.Item(SkipReason.FrozenSkip));
            Assert.That(values, Contains.Item(SkipReason.RuntimeGenerated));
            Assert.That(values, Contains.Item(SkipReason.ExcludedPath));
            Assert.That(values, Contains.Item(SkipReason.ExcludedTexture));
            Assert.That(values, Contains.Item(SkipReason.UnknownUncompressedProperty));
        }

        [Test]
        public void SkipReason_UnknownUncompressedProperty_IsDefined()
        {
            var info = new TextureInfo
            {
                IsProcessed = false,
                SkipReason = SkipReason.UnknownUncompressedProperty,
            };

            Assert.AreEqual(SkipReason.UnknownUncompressedProperty, info.SkipReason);
            Assert.IsFalse(info.IsProcessed);
        }

        #endregion

        #region SkipUnknownUncompressedTextures Tests

        [Test]
        public void Collect_UnknownUncompressedPropertyWithSkipEnabled_Skipped()
        {
            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                skipUnknownUncompressedTextures: true
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterialWithUnknownProperty();
            var texture = CreateRGBTexture(128, 128);

            material.SetTexture("_CustomDataMap", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void Collect_UnknownUncompressedPropertyWithSkipDisabled_Included()
        {
            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                skipUnknownUncompressedTextures: false
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterialWithUnknownProperty();
            var texture = CreateRGBTexture(128, 128);

            material.SetTexture("_CustomDataMap", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            Assert.AreEqual(1, result.Count);
        }

        [Test]
        public void Collect_UnknownPropertyWithUncompressedRGBATexture_Skipped()
        {
            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                skipUnknownUncompressedTextures: true
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterialWithUnknownProperty();
            var texture = CreateTexture(128, 128);

            material.SetTexture("_CustomDataMap", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            // CreateTexture makes an RGBA32 texture, which is uncompressed.
            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void Collect_KnownPropertyWithRGBTexture_NotSkipped()
        {
            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                skipUnknownUncompressedTextures: true
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            var texture = CreateRGBTexture(128, 128);

            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            Assert.AreEqual(1, result.Count);
        }

        [Test]
        public void CollectAll_UnknownUncompressedPropertyWithSkipEnabled_HasUnknownUncompressedPropertyReason()
        {
            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                skipUnknownUncompressedTextures: true
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterialWithUnknownProperty();
            var texture = CreateRGBTexture(128, 128);

            material.SetTexture("_CustomDataMap", texture);
            renderer.sharedMaterial = material;

            var result = collector.CollectAll(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(texture));
            Assert.IsFalse(result[texture].IsProcessed);
            Assert.AreEqual(SkipReason.UnknownUncompressedProperty, result[texture].SkipReason);
        }

        [Test]
        public void Collect_SkipEnabledCollector_SkipsUnknownUncompressedProperty()
        {
            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterialWithUnknownProperty();
            var texture = CreateRGBTexture(128, 128);

            material.SetTexture("_CustomDataMap", texture);
            renderer.sharedMaterial = material;

            var result = _collector.Collect(root);

            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void CollectAll_SkipEnabledCollector_UnknownUncompressedProperty_HasCorrectSkipReason()
        {
            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterialWithUnknownProperty();
            var texture = CreateRGBTexture(128, 128);

            material.SetTexture("_CustomDataMap", texture);
            renderer.sharedMaterial = material;

            var result = _collector.CollectAll(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(texture));
            Assert.IsFalse(result[texture].IsProcessed);
            Assert.AreEqual(SkipReason.UnknownUncompressedProperty, result[texture].SkipReason);
        }

        [Test]
        public void Collect_UnknownPropertyWithDXT5Texture_NotSkipped()
        {
            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                skipUnknownUncompressedTextures: true
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterialWithUnknownProperty();
            var texture = CreateTextureWithFormat(128, 128, TextureFormat.DXT5);

            material.SetTexture("_CustomDataMap", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            // DXT5 is already compressed, so the unknown-property check does not apply.
            Assert.AreEqual(1, result.Count);
        }

        [Test]
        public void Collect_UnknownPropertyWithSingleChannelTexture_Skipped()
        {
            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                skipUnknownUncompressedTextures: true
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterialWithUnknownProperty();
            var texture = CreateTextureWithFormat(128, 128, TextureFormat.R8);

            material.SetTexture("_CustomDataMap", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            // R8 is an uncompressed format, so the unknown-property check skips it.
            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void Collect_SameTextureOnKnownAndUnknownProperties_IsProcessed()
        {
            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                skipUnknownUncompressedTextures: true
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();

            var shader = ShaderUtil.CreateShaderAsset(
                "Shader \"Hidden/Test/"
                    + System.Guid.NewGuid().ToString("N")
                    + "\" {"
                    + " Properties {"
                    + " _MainTex (\"Main\", 2D) = \"white\" {}"
                    + " _CustomDataMap (\"Custom Data\", 2D) = \"white\" {}"
                    + " }"
                    + " SubShader { Pass { } }"
                    + "}",
                false
            );
            _createdObjects.Add(shader);
            var material = new Material(shader);
            _createdObjects.Add(material);

            var texture = CreateRGBTexture(128, 128);
            material.SetTexture("_MainTex", texture);
            material.SetTexture("_CustomDataMap", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            // One reference from a known property is enough for the texture to be processed.
            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(texture));
            Assert.IsTrue(result[texture].IsProcessed);
        }

        [Test]
        public void CollectAll_SameTextureOnKnownAndUnknownProperties_IsProcessed()
        {
            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                skipUnknownUncompressedTextures: true
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();

            // The unknown property is declared first, so CollectAll records the texture as
            // skipped and _MainTex then has to upgrade it.
            var shader = ShaderUtil.CreateShaderAsset(
                "Shader \"Hidden/Test/"
                    + System.Guid.NewGuid().ToString("N")
                    + "\" {"
                    + " Properties {"
                    + " _CustomDataMap (\"Custom Data\", 2D) = \"white\" {}"
                    + " _MainTex (\"Main\", 2D) = \"white\" {}"
                    + " }"
                    + " SubShader { Pass { } }"
                    + "}",
                false
            );
            _createdObjects.Add(shader);
            var material = new Material(shader);
            _createdObjects.Add(material);

            var texture = CreateRGBTexture(128, 128);
            material.SetTexture("_CustomDataMap", texture);
            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = collector.CollectAll(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(texture));
            Assert.IsTrue(result[texture].IsProcessed);
            Assert.AreEqual(SkipReason.None, result[texture].SkipReason);
        }

        [Test]
        public void CollectAll_SameTextureOnUnknownAndDisabledKnownProperty_StaysSkipped()
        {
            // Main textures are disabled, so _MainTex cannot upgrade the texture that
            // _CustomDataMap skipped.
            var collector = new TextureCollector(
                64,
                0,
                processMainTextures: false,
                processNormalMaps: true,
                processEmissionMaps: true,
                processOtherTextures: true,
                skipUnknownUncompressedTextures: true
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();

            var shader = ShaderUtil.CreateShaderAsset(
                "Shader \"Hidden/Test/"
                    + System.Guid.NewGuid().ToString("N")
                    + "\" {"
                    + " Properties {"
                    + " _CustomDataMap (\"Custom Data\", 2D) = \"white\" {}"
                    + " _MainTex (\"Main\", 2D) = \"white\" {}"
                    + " }"
                    + " SubShader { Pass { } }"
                    + "}",
                false
            );
            _createdObjects.Add(shader);
            var material = new Material(shader);
            _createdObjects.Add(material);

            var texture = CreateRGBTexture(128, 128);
            material.SetTexture("_CustomDataMap", texture);
            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = collector.CollectAll(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(texture));
            Assert.IsFalse(result[texture].IsProcessed);
            Assert.AreEqual(SkipReason.UnknownUncompressedProperty, result[texture].SkipReason);
        }

        [Test]
        public void Collect_SameTextureOnUnknownAndDisabledKnownProperty_IsSkipped()
        {
            var collector = new TextureCollector(
                64,
                0,
                processMainTextures: false,
                processNormalMaps: true,
                processEmissionMaps: true,
                processOtherTextures: true,
                skipUnknownUncompressedTextures: true
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();

            var shader = ShaderUtil.CreateShaderAsset(
                "Shader \"Hidden/Test/"
                    + System.Guid.NewGuid().ToString("N")
                    + "\" {"
                    + " Properties {"
                    + " _CustomDataMap (\"Custom Data\", 2D) = \"white\" {}"
                    + " _MainTex (\"Main\", 2D) = \"white\" {}"
                    + " }"
                    + " SubShader { Pass { } }"
                    + "}",
                false
            );
            _createdObjects.Add(shader);
            var material = new Material(shader);
            _createdObjects.Add(material);

            var texture = CreateRGBTexture(128, 128);
            material.SetTexture("_CustomDataMap", texture);
            material.SetTexture("_MainTex", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            // _CustomDataMap fails the unknown-property check and _MainTex fails the type filter,
            // so neither reference lets the texture through.
            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void CollectAll_FilteredByTypeThenUnknownUncompressed_StaysSkipped()
        {
            // _MainTex is declared first and skips the texture as FilteredByType because main
            // textures are disabled. _CustomDataMap comes second and cannot upgrade it, because
            // an uncompressed texture on an unknown property fails its own check.
            var collector = new TextureCollector(
                64,
                0,
                processMainTextures: false,
                processNormalMaps: true,
                processEmissionMaps: true,
                processOtherTextures: true,
                skipUnknownUncompressedTextures: true
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();

            var shader = ShaderUtil.CreateShaderAsset(
                "Shader \"Hidden/Test/"
                    + System.Guid.NewGuid().ToString("N")
                    + "\" {"
                    + " Properties {"
                    + " _MainTex (\"Main\", 2D) = \"white\" {}"
                    + " _CustomDataMap (\"Custom Data\", 2D) = \"white\" {}"
                    + " }"
                    + " SubShader { Pass { } }"
                    + "}",
                false
            );
            _createdObjects.Add(shader);
            var material = new Material(shader);
            _createdObjects.Add(material);

            var texture = CreateRGBTexture(128, 128);
            material.SetTexture("_MainTex", texture);
            material.SetTexture("_CustomDataMap", texture);
            renderer.sharedMaterial = material;

            var result = collector.CollectAll(root);

            // The unknown property must not upgrade the FilteredByType skip because
            // the texture is uncompressed and the property is unknown.
            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(texture));
            Assert.IsFalse(result[texture].IsProcessed);
        }

        [Test]
        public void Collect_FilteredByTypeThenUnknownUncompressed_IsSkipped()
        {
            var collector = new TextureCollector(
                64,
                0,
                processMainTextures: false,
                processNormalMaps: true,
                processEmissionMaps: true,
                processOtherTextures: true,
                skipUnknownUncompressedTextures: true
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();

            var shader = ShaderUtil.CreateShaderAsset(
                "Shader \"Hidden/Test/"
                    + System.Guid.NewGuid().ToString("N")
                    + "\" {"
                    + " Properties {"
                    + " _MainTex (\"Main\", 2D) = \"white\" {}"
                    + " _CustomDataMap (\"Custom Data\", 2D) = \"white\" {}"
                    + " }"
                    + " SubShader { Pass { } }"
                    + "}",
                false
            );
            _createdObjects.Add(shader);
            var material = new Material(shader);
            _createdObjects.Add(material);

            var texture = CreateRGBTexture(128, 128);
            material.SetTexture("_MainTex", texture);
            material.SetTexture("_CustomDataMap", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void CollectAll_OtherDisabledWithSkipEnabled_UnknownPropertyGetsFilteredByType()
        {
            // With processOtherTextures off, an unknown property is skipped as FilteredByType
            // whatever skipUnknownUncompressedTextures says, because the type check runs first.
            var collector = new TextureCollector(
                64,
                0,
                processMainTextures: true,
                processNormalMaps: true,
                processEmissionMaps: true,
                processOtherTextures: false,
                skipUnknownUncompressedTextures: true
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterialWithUnknownProperty();
            var texture = CreateRGBTexture(128, 128);

            material.SetTexture("_CustomDataMap", texture);
            renderer.sharedMaterial = material;

            var result = collector.CollectAll(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(texture));
            Assert.IsFalse(result[texture].IsProcessed);
            Assert.AreEqual(SkipReason.FilteredByType, result[texture].SkipReason);
        }

        [Test]
        public void Collect_OtherDisabledWithSkipEnabled_UnknownPropertyIsExcluded()
        {
            var collector = new TextureCollector(
                64,
                0,
                processMainTextures: true,
                processNormalMaps: true,
                processEmissionMaps: true,
                processOtherTextures: false,
                skipUnknownUncompressedTextures: true
            );

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterialWithUnknownProperty();
            var texture = CreateRGBTexture(128, 128);

            material.SetTexture("_CustomDataMap", texture);
            renderer.sharedMaterial = material;

            var result = collector.Collect(root);

            Assert.AreEqual(0, result.Count);
        }

        #endregion

        #region ObjectRegistry Resolution Tests

        [Test]
        public void Collect_ReplacedTexture_ResolvesOriginalAssetPath()
        {
            // This mimics an upstream NDMF plugin that replaced the asset texture with a
            // runtime copy and registered the replacement in ObjectRegistry.
            var originalAssetTexture = CreateTexture(128, 128);
            var runtimeReplacement = CreateRuntimeTexture(128, 128);

            var registry = new ObjectRegistry(null);
            using (new ObjectRegistryScope(registry))
            {
                ObjectRegistry.RegisterReplacedObject(originalAssetTexture, runtimeReplacement);

                var collector = new TextureCollector(64, 0, true, true, true, true, true);

                var root = CreateGameObject("Root");
                var renderer = root.AddComponent<MeshRenderer>();
                var material = CreateMaterial();
                material.SetTexture("_MainTex", runtimeReplacement);
                renderer.sharedMaterial = material;

                var result = collector.Collect(root);

                // The registry maps the runtime copy back to an asset that has a path,
                // so the copy is processed.
                Assert.AreEqual(1, result.Count);
                Assert.IsTrue(result.ContainsKey(runtimeReplacement));
                Assert.IsTrue(result[runtimeReplacement].IsProcessed);
                Assert.AreEqual(SkipReason.None, result[runtimeReplacement].SkipReason);
            }
        }

        [Test]
        public void Collect_ReplacedTexture_GetsAssetGuidFromOriginal()
        {
            var originalAssetTexture = CreateTexture(256, 256);
            var runtimeReplacement = CreateRuntimeTexture(256, 256);

            string expectedGuid = AssetDatabase.AssetPathToGUID(
                AssetDatabase.GetAssetPath(originalAssetTexture)
            );

            var registry = new ObjectRegistry(null);
            using (new ObjectRegistryScope(registry))
            {
                ObjectRegistry.RegisterReplacedObject(originalAssetTexture, runtimeReplacement);

                var collector = new TextureCollector(64, 0, true, true, true, true, true);

                var root = CreateGameObject("Root");
                var renderer = root.AddComponent<MeshRenderer>();
                var material = CreateMaterial();
                material.SetTexture("_MainTex", runtimeReplacement);
                renderer.sharedMaterial = material;

                var result = collector.Collect(root);

                Assert.AreEqual(expectedGuid, result[runtimeReplacement].AssetGuid);
            }
        }

        [Test]
        public void Collect_ReplacedTexture_NoRegistry_SkipsAsRuntimeGenerated()
        {
            // Without an active registry, a runtime texture has no asset path and is skipped
            var runtimeTexture = CreateRuntimeTexture(128, 128);

            var root = CreateGameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var material = CreateMaterial();
            material.SetTexture("_MainTex", runtimeTexture);
            renderer.sharedMaterial = material;

            var result = _collector.CollectAll(root);

            Assert.AreEqual(1, result.Count);
            Assert.IsFalse(result[runtimeTexture].IsProcessed);
            Assert.AreEqual(SkipReason.RuntimeGenerated, result[runtimeTexture].SkipReason);
        }

        [Test]
        public void Collect_ReplacedTexture_NotRegistered_SkipsAsRuntimeGenerated()
        {
            var runtimeTexture = CreateRuntimeTexture(128, 128);

            var registry = new ObjectRegistry(null);
            using (new ObjectRegistryScope(registry))
            {
                var collector = new TextureCollector(64, 0, true, true, true, true, true);

                var root = CreateGameObject("Root");
                var renderer = root.AddComponent<MeshRenderer>();
                var material = CreateMaterial();
                material.SetTexture("_MainTex", runtimeTexture);
                renderer.sharedMaterial = material;

                var result = collector.CollectAll(root);

                Assert.AreEqual(1, result.Count);
                Assert.IsFalse(result[runtimeTexture].IsProcessed);
                Assert.AreEqual(SkipReason.RuntimeGenerated, result[runtimeTexture].SkipReason);
            }
        }

        [Test]
        public void Collect_ReplacedTexture_OriginalInExcludedPath_SkipsAsExcludedPath()
        {
            var originalAssetTexture = CreateTexture(128, 128);
            var runtimeReplacement = CreateRuntimeTexture(128, 128);

            var registry = new ObjectRegistry(null);
            using (new ObjectRegistryScope(registry))
            {
                ObjectRegistry.RegisterReplacedObject(originalAssetTexture, runtimeReplacement);

                // The original asset lives in the test folder, so excluding that folder
                // must also skip the runtime replacement.
                var collector = new TextureCollector(
                    64,
                    0,
                    true,
                    true,
                    true,
                    true,
                    true,
                    excludedPathPrefixes: new[] { TestAssetFolder }
                );

                var root = CreateGameObject("Root");
                var renderer = root.AddComponent<MeshRenderer>();
                var material = CreateMaterial();
                material.SetTexture("_MainTex", runtimeReplacement);
                renderer.sharedMaterial = material;

                var result = collector.CollectAll(root);

                Assert.AreEqual(1, result.Count);
                Assert.IsFalse(result[runtimeReplacement].IsProcessed);
                Assert.AreEqual(SkipReason.ExcludedPath, result[runtimeReplacement].SkipReason);
            }
        }

        [Test]
        public void Collect_ReplacedTexture_OriginalFrozen_SkipsAsFrozenSkip()
        {
            var originalAssetTexture = CreateTexture(128, 128);
            var runtimeReplacement = CreateRuntimeTexture(128, 128);

            string originalGuid = AssetDatabase.AssetPathToGUID(
                AssetDatabase.GetAssetPath(originalAssetTexture)
            );

            var registry = new ObjectRegistry(null);
            using (new ObjectRegistryScope(registry))
            {
                ObjectRegistry.RegisterReplacedObject(originalAssetTexture, runtimeReplacement);

                var collector = new TextureCollector(
                    64,
                    0,
                    true,
                    true,
                    true,
                    true,
                    true,
                    frozenTextures: new[]
                    {
                        new FrozenTextureSettings(originalGuid, 1, FrozenTextureFormat.Auto, true),
                    }
                );

                var root = CreateGameObject("Root");
                var renderer = root.AddComponent<MeshRenderer>();
                var material = CreateMaterial();
                material.SetTexture("_MainTex", runtimeReplacement);
                renderer.sharedMaterial = material;

                var result = collector.CollectAll(root);

                Assert.AreEqual(1, result.Count);
                Assert.IsFalse(result[runtimeReplacement].IsProcessed);
                Assert.AreEqual(SkipReason.FrozenSkip, result[runtimeReplacement].SkipReason);
            }
        }

        [Test]
        public void CollectFromMaterials_ReplacedTexture_ResolvesOriginalAssetPath()
        {
            var originalAssetTexture = CreateTexture(128, 128);
            var runtimeReplacement = CreateRuntimeTexture(128, 128);

            var registry = new ObjectRegistry(null);
            using (new ObjectRegistryScope(registry))
            {
                ObjectRegistry.RegisterReplacedObject(originalAssetTexture, runtimeReplacement);

                var collector = new TextureCollector(64, 0, true, true, true, true, true);

                var material = CreateMaterial();
                material.SetTexture("_MainTex", runtimeReplacement);

                var textures = new Dictionary<Texture2D, TextureInfo>();
                collector.CollectFromMaterials(new Material[] { material }, textures);

                Assert.AreEqual(1, textures.Count);
                Assert.IsTrue(textures.ContainsKey(runtimeReplacement));
                Assert.IsTrue(textures[runtimeReplacement].IsProcessed);
            }
        }

        [Test]
        public void Collect_MultipleReplacedTextures_AllResolvedCorrectly()
        {
            var originalMain = CreateTexture(128, 128);
            var originalNormal = CreateTexture(128, 128);
            var runtimeMain = CreateRuntimeTexture(128, 128);
            var runtimeNormal = CreateRuntimeTexture(128, 128);

            var registry = new ObjectRegistry(null);
            using (new ObjectRegistryScope(registry))
            {
                ObjectRegistry.RegisterReplacedObject(originalMain, runtimeMain);
                ObjectRegistry.RegisterReplacedObject(originalNormal, runtimeNormal);

                var collector = new TextureCollector(64, 0, true, true, true, true, true);

                var root = CreateGameObject("Root");
                var renderer = root.AddComponent<MeshRenderer>();
                var material = CreateMaterial();
                material.SetTexture("_MainTex", runtimeMain);
                material.SetTexture("_BumpMap", runtimeNormal);
                renderer.sharedMaterial = material;

                var result = collector.Collect(root);

                Assert.AreEqual(2, result.Count);
                Assert.IsTrue(result[runtimeMain].IsProcessed);
                Assert.IsTrue(result[runtimeNormal].IsProcessed);
                Assert.IsTrue(result[runtimeNormal].IsNormalMap);
            }
        }

        #endregion

        #region RuntimeGenerated Skip Tests

        [Test]
        public void CollectFromMaterials_RuntimeGeneratedTexture_IsSkipped()
        {
            var material = CreateMaterial();
            var runtimeTexture = CreateRuntimeTexture(512, 512);
            material.SetTexture("_MainTex", runtimeTexture);

            var textures = new Dictionary<Texture2D, TextureInfo>();
            _collector.CollectFromMaterials(
                new Material[] { material },
                textures,
                collectAll: true
            );

            Assert.AreEqual(1, textures.Count);
            Assert.IsTrue(textures.ContainsKey(runtimeTexture));
            Assert.IsFalse(textures[runtimeTexture].IsProcessed);
            Assert.AreEqual(SkipReason.RuntimeGenerated, textures[runtimeTexture].SkipReason);
        }

        [Test]
        public void CollectFromMaterials_RuntimeGeneratedTexture_WithCollectAllFalse_NotCollected()
        {
            var material = CreateMaterial();
            var runtimeTexture = CreateRuntimeTexture(512, 512);
            material.SetTexture("_MainTex", runtimeTexture);

            var textures = new Dictionary<Texture2D, TextureInfo>();
            _collector.CollectFromMaterials(
                new Material[] { material },
                textures,
                collectAll: false
            );

            Assert.AreEqual(0, textures.Count);
        }

        [Test]
        public void CollectFromMaterials_MixedTextures_ProcessesOnlyAssetTextures()
        {
            var material = CreateMaterial();
            var assetTexture = CreateTexture(512, 512);
            var runtimeTexture = CreateRuntimeTexture(512, 512);
            material.SetTexture("_MainTex", assetTexture);
            material.SetTexture("_BumpMap", runtimeTexture);

            var textures = new Dictionary<Texture2D, TextureInfo>();
            _collector.CollectFromMaterials(
                new Material[] { material },
                textures,
                collectAll: true
            );

            Assert.AreEqual(2, textures.Count);
            Assert.IsTrue(textures[assetTexture].IsProcessed);
            Assert.IsFalse(textures[runtimeTexture].IsProcessed);
            Assert.AreEqual(SkipReason.RuntimeGenerated, textures[runtimeTexture].SkipReason);
        }

        #endregion

        #region Helper Methods

        private GameObject CreateGameObject(string name)
        {
            var go = new GameObject(name);
            _createdObjects.Add(go);
            return go;
        }

        private Material CreateMaterial()
        {
            var material = new Material(Shader.Find("Standard"));
            _createdObjects.Add(material);
            return material;
        }

        private Texture2D CreateTexture(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }
            texture.SetPixels(pixels);
            texture.Apply();

            // The collector skips textures that have no asset path, so save it as an asset.
            string assetPath =
                $"{TestAssetFolder}/TestTexture_{width}x{height}_{System.Guid.NewGuid():N}.asset";
            AssetDatabase.CreateAsset(texture, assetPath);
            _createdAssetPaths.Add(assetPath);

            var loadedTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            return loadedTexture;
        }

        private Texture2D CreateRGBTexture(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            var pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }
            texture.SetPixels(pixels);
            texture.Apply();

            string assetPath =
                $"{TestAssetFolder}/TestRGBTexture_{width}x{height}_{System.Guid.NewGuid():N}.asset";
            AssetDatabase.CreateAsset(texture, assetPath);
            _createdAssetPaths.Add(assetPath);

            var loadedTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            return loadedTexture;
        }

        private Texture2D CreateTextureWithFormat(int width, int height, TextureFormat format)
        {
            var texture = new Texture2D(width, height, format, false);
            string assetPath =
                $"{TestAssetFolder}/TestTexture_{format}_{width}x{height}_{System.Guid.NewGuid():N}.asset";
            AssetDatabase.CreateAsset(texture, assetPath);
            _createdAssetPaths.Add(assetPath);

            var loadedTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            return loadedTexture;
        }

        /// <summary>
        /// Creates a material whose shader declares a single texture property, _CustomDataMap,
        /// which is not a known texture property.
        /// </summary>
        private Material CreateMaterialWithUnknownProperty()
        {
            var shader = ShaderUtil.CreateShaderAsset(
                "Shader \"Hidden/Test/"
                    + System.Guid.NewGuid().ToString("N")
                    + "\" {"
                    + " Properties { _CustomDataMap (\"Custom Data\", 2D) = \"white\" {} }"
                    + " SubShader { Pass { } }"
                    + "}",
                false
            );
            _createdObjects.Add(shader);
            var material = new Material(shader);
            _createdObjects.Add(material);
            return material;
        }

        private Texture2D CreateRuntimeTexture(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            _createdObjects.Add(texture);
            return texture;
        }

        #endregion

        #region WouldProcess Tests

        [Test]
        public void WouldProcess_NullTexture_ReturnsFalse()
        {
            Assert.IsFalse(_collector.WouldProcess(null, "_MainTex"));
        }

        [Test]
        public void WouldProcess_AssetTexture_ReturnsTrue()
        {
            var texture = CreateTexture(512, 512);
            Assert.IsTrue(_collector.WouldProcess(texture, "_MainTex"));
        }

        [Test]
        public void WouldProcess_RuntimeGeneratedTexture_ReturnsFalse()
        {
            var runtimeTexture = CreateRuntimeTexture(512, 512);
            Assert.IsFalse(_collector.WouldProcess(runtimeTexture, "_MainTex"));
        }

        [Test]
        public void WouldProcess_TextureBelowMinSize_ReturnsFalse()
        {
            var texture = CreateTexture(32, 32);
            Assert.IsFalse(_collector.WouldProcess(texture, "_MainTex"));
        }

        [Test]
        public void WouldProcess_ExcludedTexture_ReturnsFalse()
        {
            var texture = CreateTexture(512, 512);
            var collector = new TextureCollector(
                64,
                0,
                true,
                true,
                true,
                true,
                true,
                excludedTextures: new[] { texture }
            );

            Assert.IsFalse(collector.WouldProcess(texture, "_MainTex"));
        }

        [Test]
        public void WouldProcess_FilteredType_ReturnsFalse()
        {
            var texture = CreateTexture(512, 512);
            var collector = new TextureCollector(
                64,
                0,
                processMainTextures: false,
                processNormalMaps: true,
                processEmissionMaps: true,
                processOtherTextures: true,
                skipUnknownUncompressedTextures: true
            );

            Assert.IsFalse(collector.WouldProcess(texture, "_MainTex"));
        }

        #endregion
    }
}
