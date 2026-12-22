using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    internal enum MaterialSourceType
    {
        Renderer,

        /// <summary>An animation clip swaps the material in.</summary>
        Animation,

        /// <summary>
        /// A component other than a Renderer holds the material, such as Modular Avatar's
        /// Material Setter.
        /// </summary>
        Component,
    }

    internal sealed class MaterialReference
    {
        public Material Material { get; }

        public MaterialSourceType SourceType { get; }

        /// <summary>
        /// The Renderer, AnimationClip or component that references the material. It is null for
        /// animation references found during an NDMF build, because the animation index does not
        /// say which clip they came from.
        /// </summary>
        public Object SourceObject { get; }

        public MaterialReference(
            Material material,
            MaterialSourceType sourceType,
            Object sourceObject
        )
        {
            Material = material;
            SourceType = sourceType;
            SourceObject = sourceObject;
        }

        public static MaterialReference FromRenderer(Material material, Renderer renderer)
        {
            return new MaterialReference(material, MaterialSourceType.Renderer, renderer);
        }

        public static MaterialReference FromAnimation(Material material, Object animationSource)
        {
            return new MaterialReference(material, MaterialSourceType.Animation, animationSource);
        }

        public static MaterialReference FromComponent(Material material, Component component)
        {
            return new MaterialReference(material, MaterialSourceType.Component, component);
        }
    }
}
