using System.Collections.Generic;
using System.Linq;
using nadena.dev.ndmf;
using UnityEditor;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    internal sealed class TextureCollector
    {
        private readonly int _minSourceSize;
        private readonly int _skipIfSmallerThan;
        private readonly bool _processMainTextures;
        private readonly bool _processNormalMaps;
        private readonly bool _processEmissionMaps;
        private readonly bool _processOtherTextures;
        private readonly bool _skipUnknownUncompressedTextures;
        private readonly List<string> _excludedPathPrefixes;
        private readonly HashSet<string> _excludedTextureGuids;
        private readonly HashSet<string> _frozenSkipGuids;

        public TextureCollector(
            int minSourceSize,
            int skipIfSmallerThan,
            bool processMainTextures,
            bool processNormalMaps,
            bool processEmissionMaps,
            bool processOtherTextures,
            bool skipUnknownUncompressedTextures,
            IEnumerable<string> excludedPathPrefixes = null,
            IEnumerable<Texture2D> excludedTextures = null,
            IEnumerable<FrozenTextureSettings> frozenTextures = null
        )
        {
            _minSourceSize = minSourceSize;
            _skipIfSmallerThan = skipIfSmallerThan;
            _processMainTextures = processMainTextures;
            _processNormalMaps = processNormalMaps;
            _processEmissionMaps = processEmissionMaps;
            _processOtherTextures = processOtherTextures;
            _skipUnknownUncompressedTextures = skipUnknownUncompressedTextures;
            _excludedPathPrefixes =
                excludedPathPrefixes != null
                    ? new List<string>(
                        excludedPathPrefixes.Where(p => !string.IsNullOrWhiteSpace(p))
                    )
                    : new List<string>();
            _excludedTextureGuids =
                excludedTextures != null
                    ? new HashSet<string>(ToAssetGuids(excludedTextures))
                    : new HashSet<string>();
            _frozenSkipGuids =
                frozenTextures != null
                    ? new HashSet<string>(
                        frozenTextures
                            .Where(f => f.Skip && !string.IsNullOrEmpty(f.TextureGuid))
                            .Select(f => f.TextureGuid)
                    )
                    : new HashSet<string>();
        }

        /// <summary>
        /// Returns the original object that ObjectRegistry maps a replacement back to, when
        /// another NDMF plugin replaced it. Otherwise returns the object itself.
        /// </summary>
        internal static Object ResolveOriginalObject(Object obj)
        {
            var registry = ObjectRegistry.ActiveRegistry;
            if (registry != null)
            {
                var reference = registry.GetReference(obj, create: false);
                if (reference?.Object != null && reference.Object != obj)
                    return reference.Object;
            }
            return obj;
        }

        /// <summary>
        /// Returns only the textures that will be processed.
        /// </summary>
        public Dictionary<Texture2D, TextureInfo> Collect(GameObject root)
        {
            return CollectInternal(root, collectAll: false);
        }

        /// <summary>
        /// Also returns skipped textures, with IsProcessed set to false and SkipReason filled in.
        /// </summary>
        public Dictionary<Texture2D, TextureInfo> CollectAll(GameObject root)
        {
            return CollectInternal(root, collectAll: true);
        }

        private Dictionary<Texture2D, TextureInfo> CollectInternal(GameObject root, bool collectAll)
        {
            var textures = new Dictionary<Texture2D, TextureInfo>();
            var renderers = root.GetComponentsInChildren<Renderer>(true);

            foreach (var renderer in renderers)
            {
                // EditorOnly objects are stripped from the build.
                if (ComponentUtils.IsEditorOnly(renderer.gameObject))
                    continue;

                var materials = renderer.sharedMaterials;
                foreach (var material in materials)
                {
                    if (material == null)
                        continue;
                    CollectFromMaterial(material, renderer, textures, collectAll);
                }
            }

            return textures;
        }

        /// <summary>
        /// Adds the textures of the given materials to <paramref name="textures"/>. A texture that
        /// is already in the dictionary gains the new references.
        /// </summary>
        /// <param name="collectAll">When true, skipped textures are added as well.</param>
        public void CollectFromMaterials(
            IEnumerable<Material> materials,
            Dictionary<Texture2D, TextureInfo> textures,
            bool collectAll = false
        )
        {
            if (materials == null || textures == null)
                return;

            foreach (var material in materials.Distinct())
            {
                if (material == null)
                    continue;
                CollectFromMaterial(material, null, textures, collectAll);
            }
        }

        private void CollectFromMaterial(
            Material material,
            Renderer renderer,
            Dictionary<Texture2D, TextureInfo> textures,
            bool collectAll = false
        )
        {
            var shader = material.shader;
            int propertyCount = ShaderUtil.GetPropertyCount(shader);

            for (int i = 0; i < propertyCount; i++)
            {
                if (ShaderUtil.GetPropertyType(shader, i) != ShaderUtil.ShaderPropertyType.TexEnv)
                    continue;

                string propertyName = ShaderUtil.GetPropertyName(shader, i);
                var texture = material.GetTexture(propertyName) as Texture2D;

                if (texture == null)
                    continue;

                var category = TexturePropertyDefinitions.GetCategory(propertyName);
                bool isNormalMap = category == TexturePropertyCategory.Normal;
                bool isEmission = category == TexturePropertyCategory.Emission;

                if (!textures.TryGetValue(texture, out var info))
                {
                    info = new TextureInfo
                    {
                        TextureType = category,
                        IsNormalMap = isNormalMap,
                        IsEmission = isEmission,
                    };
                    EvaluateProcessability(info, texture, propertyName);

                    if (!collectAll && !info.IsProcessed)
                        continue;

                    textures[texture] = info;
                }
                else
                {
                    // A texture used both as a normal map and as something else is handled as a
                    // normal map, so it gets the normal map analysis, resize, format and channel
                    // layout.
                    if (isNormalMap && !info.IsNormalMap)
                    {
                        info.IsNormalMap = true;
                        info.TextureType = TexturePropertyCategory.Normal;
                    }
                    // Emission use is kept the same way, because the emission score boost needs it.
                    if (isEmission && !info.IsEmission)
                    {
                        info.IsEmission = true;
                    }
                    // Path, size and frozen state give the same result for every property. A skip
                    // that depends on the property can still be lifted when a later reference to
                    // the same texture passes the property checks.
                    if (
                        !info.IsProcessed
                        && IsPropertyDependentReason(info.SkipReason)
                        && GetPropertyDependentSkipReason(texture, propertyName) == null
                    )
                    {
                        info.IsProcessed = true;
                        info.SkipReason = SkipReason.None;
                    }
                }

                info.References.Add(
                    new MaterialTextureReference
                    {
                        Material = material,
                        PropertyName = propertyName,
                        Renderer = renderer,
                    }
                );
            }
        }

        /// <summary>
        /// Returns true if a texture assigned to the given property would be collected for
        /// processing under the current filter settings. Earlier pipeline steps such as lilToon
        /// texture baking use it to avoid replacing a texture whose replacement the pipeline
        /// would then refuse to compress.
        /// </summary>
        public bool WouldProcess(Texture2D texture, string propertyName)
        {
            if (texture == null)
                return false;

            var info = new TextureInfo();
            EvaluateProcessability(info, texture, propertyName);
            return info.IsProcessed;
        }

        private void EvaluateProcessability(
            TextureInfo info,
            Texture2D texture,
            string propertyName
        )
        {
            // A replacement texture from another NDMF plugin has no asset path of its own.
            // ObjectRegistry maps it back to the original asset, and the checks below use that.
            Object resolvedObj = ResolveOriginalObject(texture);

            string assetPath = AssetDatabase.GetAssetPath(resolvedObj);

            // A texture without an asset path was generated during the build. Such a texture may
            // store non-visual data in RGB, such as depth or deformation vectors, and compression
            // would corrupt it.
            if (string.IsNullOrEmpty(assetPath))
            {
                info.IsProcessed = false;
                info.SkipReason = SkipReason.RuntimeGenerated;
                return;
            }

            foreach (var prefix in _excludedPathPrefixes)
            {
                if (assetPath.StartsWith(prefix))
                {
                    info.IsProcessed = false;
                    info.SkipReason = SkipReason.ExcludedPath;
                    return;
                }
            }

            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            info.AssetGuid = guid ?? string.Empty;

            if (!string.IsNullOrEmpty(guid) && _excludedTextureGuids.Contains(guid))
            {
                info.IsProcessed = false;
                info.SkipReason = SkipReason.ExcludedTexture;
                return;
            }

            if (!string.IsNullOrEmpty(guid) && _frozenSkipGuids.Contains(guid))
            {
                info.IsProcessed = false;
                info.SkipReason = SkipReason.FrozenSkip;
                return;
            }

            int maxDim = Mathf.Max(texture.width, texture.height);
            if (maxDim < _minSourceSize || maxDim <= _skipIfSmallerThan)
            {
                info.IsProcessed = false;
                info.SkipReason = SkipReason.TooSmall;
                return;
            }

            var propertySkipReason = GetPropertyDependentSkipReason(texture, propertyName);
            if (propertySkipReason != null)
            {
                info.IsProcessed = false;
                info.SkipReason = propertySkipReason.Value;
                return;
            }

            info.IsProcessed = true;
            info.SkipReason = SkipReason.None;
        }

        private static IEnumerable<string> ToAssetGuids(IEnumerable<Texture2D> textures)
        {
            if (textures == null)
                return Enumerable.Empty<string>();

            return textures
                .Where(t => t != null)
                .Select(t => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(t)))
                .Where(g => !string.IsNullOrEmpty(g));
        }

        /// <summary>
        /// Returns the skip reason that depends on the property, or null if the property passes.
        /// The first evaluation of a texture and the later lifting of its skip both use this, so
        /// the two cannot disagree.
        /// </summary>
        private SkipReason? GetPropertyDependentSkipReason(Texture2D texture, string propertyName)
        {
            if (!IsTypeEnabled(propertyName))
                return SkipReason.FilteredByType;

            // An uncompressed texture on an unknown shader property may hold non-visual data,
            // such as SPS bake data, masks or LUTs, that compression would corrupt. Unknown
            // properties always fall in the Other category. That matches the UI, where this
            // toggle sits under the Other filter and is disabled while Other is off.
            // A texture that is already block-compressed is not skipped, because someone chose to
            // compress it before it reached this plugin.
            if (
                _skipUnknownUncompressedTextures
                && !TextureFormatInfo.IsCompressed(texture.format)
                && !TexturePropertyDefinitions.IsKnownTextureProperty(propertyName)
            )
                return SkipReason.UnknownUncompressedProperty;

            return null;
        }

        /// <summary>
        /// Returns true if the skip reason depends on the property name. A different property
        /// that references the same texture can then lift it. Path, size, frozen state and
        /// generation at build time belong to the texture itself and are never lifted.
        /// </summary>
        private static bool IsPropertyDependentReason(SkipReason reason)
        {
            return reason == SkipReason.FilteredByType
                || reason == SkipReason.UnknownUncompressedProperty;
        }

        private bool IsTypeEnabled(string propertyName)
        {
            switch (TexturePropertyDefinitions.GetCategory(propertyName))
            {
                case TexturePropertyCategory.Main:
                    return _processMainTextures;
                case TexturePropertyCategory.Normal:
                    return _processNormalMaps;
                case TexturePropertyCategory.Emission:
                    return _processEmissionMaps;
                default:
                    return _processOtherTextures;
            }
        }
    }
}
