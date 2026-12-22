using System.Collections.Generic;
using System.Linq;
using nadena.dev.ndmf;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    internal static class MaterialCloner
    {
        /// <summary>
        /// Clones each distinct material once and points Renderer references at the clones.
        /// References from animations and other components get their clone, but their sources
        /// are left for the caller to update.
        /// </summary>
        /// <returns>Maps each original material to its clone.</returns>
        public static Dictionary<Material, Material> CloneAndReplace(
            IEnumerable<MaterialReference> references
        )
        {
            var clonedMaterials = new Dictionary<Material, Material>();
            var referenceList = references.ToList();

            foreach (var reference in referenceList)
            {
                if (reference?.Material == null)
                    continue;
                GetOrCloneMaterial(reference.Material, clonedMaterials);
            }

            UpdateRendererReferences(referenceList, clonedMaterials);

            return clonedMaterials;
        }

        private static void UpdateRendererReferences(
            IEnumerable<MaterialReference> references,
            Dictionary<Material, Material> clonedMaterials
        )
        {
            var rendererGroups = references
                .Where(r =>
                    r != null
                    && r.SourceType == MaterialSourceType.Renderer
                    && r.SourceObject is Renderer
                )
                .GroupBy(r => (Renderer)r.SourceObject);

            foreach (var group in rendererGroups)
            {
                var renderer = group.Key;
                if (renderer == null)
                    continue;

                var originalMaterials = renderer.sharedMaterials;
                var newMaterials = new Material[originalMaterials.Length];
                bool hasChanges = false;

                for (int i = 0; i < originalMaterials.Length; i++)
                {
                    var originalMat = originalMaterials[i];
                    if (
                        originalMat != null
                        && clonedMaterials.TryGetValue(originalMat, out var clonedMat)
                    )
                    {
                        newMaterials[i] = clonedMat;
                        hasChanges = true;
                    }
                    else
                    {
                        newMaterials[i] = originalMat;
                    }
                }

                if (hasChanges)
                {
                    renderer.sharedMaterials = newMaterials;
                }
            }
        }

        private static Material GetOrCloneMaterial(
            Material originalMat,
            Dictionary<Material, Material> clonedMaterials
        )
        {
            if (clonedMaterials.TryGetValue(originalMat, out var clonedMat))
            {
                return clonedMat;
            }

            clonedMat = Object.Instantiate(originalMat);
            clonedMat.name = originalMat.name + "_clone";

            // Later NDMF plugins, such as TexTransTool and Avatar Optimizer, can look up the
            // original material behind the clone in ObjectRegistry.
            ObjectRegistry.RegisterReplacedObject(originalMat, clonedMat);
            clonedMaterials[originalMat] = clonedMat;

            return clonedMat;
        }
    }
}
