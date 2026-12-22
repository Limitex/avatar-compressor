using System;
using System.Collections.Generic;
using System.Linq;
using dev.limitex.avatar.compressor.editor;
using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    internal static class MaterialCollector
    {
        /// <summary>
        /// Renderers are read through <see cref="Renderer.sharedMaterials"/> because that is much
        /// faster than walking every property with <see cref="UnityEditor.SerializedObject"/>,
        /// which is what <see cref="CollectFromComponents"/> does for other components.
        /// </summary>
        public static List<MaterialReference> CollectFromRenderers(GameObject root)
        {
            var references = new List<MaterialReference>();
            var renderers = root.GetComponentsInChildren<Renderer>(true);

            foreach (var renderer in renderers)
            {
                if (renderer == null)
                    continue;
                if (ComponentUtils.IsEditorOnly(renderer.gameObject))
                    continue;

                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null)
                        continue;

                    references.Add(MaterialReference.FromRenderer(material, renderer));
                }
            }

            return references;
        }

        /// <summary>
        /// Collects materials that the clips of the root's Animator controller swap in. It reads
        /// the controller directly and works without an NDMF build context.
        /// </summary>
        public static List<MaterialReference> CollectFromAnimator(GameObject root)
        {
            var references = new List<MaterialReference>();

            var animator = root.GetComponent<Animator>();
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return references;
            }

            var clips = GetAllAnimationClips(animator.runtimeAnimatorController);

            foreach (var clip in clips)
            {
                if (clip == null)
                    continue;

                var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                foreach (var binding in bindings)
                {
                    var keyframes = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                    foreach (var keyframe in keyframes)
                    {
                        if (keyframe.value is Material material && material != null)
                        {
                            references.Add(MaterialReference.FromAnimation(material, clip));
                        }
                    }
                }
            }

            return references;
        }

        /// <summary>
        /// Collects materials that animations swap in, using the animation index of NDMF's
        /// <see cref="AnimatorServicesContext"/>.
        /// </summary>
        private static List<MaterialReference> CollectFromAnimator(BuildContext ctx)
        {
            var references = new List<MaterialReference>();

            try
            {
                ctx.ActivateExtensionContextRecursive<AnimatorServicesContext>();
                var animatorServices = ctx.Extension<AnimatorServicesContext>();

                if (animatorServices?.AnimationIndex == null)
                {
                    return references;
                }

                var materials = animatorServices
                    .AnimationIndex.GetPPtrReferencedObjects.OfType<Material>()
                    .Distinct();

                foreach (var material in materials)
                {
                    if (material != null)
                    {
                        // The AnimationIndex does not tell which clip references the
                        // material, so the source is left empty.
                        references.Add(MaterialReference.FromAnimation(material, null));
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning(
                    $"[Texture Compressor] Failed to collect materials from animations: {ex.Message}"
                );
            }

            return references;
        }

        /// <summary>
        /// Collects materials that components such as Modular Avatar's Material Setter reference.
        /// Renderers are skipped because <see cref="CollectFromRenderers"/> already collects them
        /// through a faster path.
        /// </summary>
        public static List<MaterialReference> CollectFromComponents(GameObject root)
        {
            var references = new List<MaterialReference>();
            var allComponents = root.GetComponentsInChildren<Component>(true);

            foreach (var component in allComponents)
            {
                if (component == null)
                    continue;
                if (ComponentUtils.IsEditorOnly(component.gameObject))
                    continue;

                if (component is Renderer)
                    continue;

                try
                {
                    using var serializedObject = new SerializedObject(component);
                    var iterator = serializedObject.GetIterator();

                    while (iterator.NextVisible(true))
                    {
                        if (iterator.propertyType == SerializedPropertyType.ObjectReference)
                        {
                            var obj = iterator.objectReferenceValue;
                            if (obj is Material material && material != null)
                            {
                                references.Add(
                                    MaterialReference.FromComponent(material, component)
                                );
                            }
                        }
                    }
                }
                catch
                {
                    // Ignore errors from components that can't be serialized
                }
            }

            return references;
        }

        /// <summary>
        /// Collects materials from Renderers, animations and other components. Animations are
        /// read from the root's Animator controller.
        /// </summary>
        public static List<MaterialReference> CollectAll(GameObject root)
        {
            var references = new List<MaterialReference>();

            references.AddRange(CollectFromRenderers(root));
            references.AddRange(CollectFromAnimator(root));
            references.AddRange(CollectFromComponents(root));

            return references;
        }

        /// <summary>
        /// Collects materials from Renderers, animations and other components. Animations are
        /// read through NDMF's animation index.
        /// </summary>
        public static List<MaterialReference> CollectAll(BuildContext ctx)
        {
            var references = new List<MaterialReference>();

            references.AddRange(CollectFromRenderers(ctx.AvatarRootObject));
            references.AddRange(CollectFromAnimator(ctx));
            references.AddRange(CollectFromComponents(ctx.AvatarRootObject));

            return references;
        }

        public static IEnumerable<Material> GetDistinctMaterials(
            IEnumerable<MaterialReference> references
        )
        {
            return references.Where(r => r?.Material != null).Select(r => r.Material).Distinct();
        }

        #region Animation Clip Helpers

        private static List<AnimationClip> GetAllAnimationClips(
            RuntimeAnimatorController controller
        )
        {
            var clips = new HashSet<AnimationClip>();

            if (controller is AnimatorOverrideController overrideController)
            {
                var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(
                    overrideController.overridesCount
                );
                overrideController.GetOverrides(overrides);

                foreach (var pair in overrides)
                {
                    if (pair.Value != null)
                        clips.Add(pair.Value);
                    else if (pair.Key != null)
                        clips.Add(pair.Key);
                }

                if (overrideController.runtimeAnimatorController != null)
                {
                    foreach (
                        var clip in GetAllAnimationClips(
                            overrideController.runtimeAnimatorController
                        )
                    )
                    {
                        clips.Add(clip);
                    }
                }
            }
            else if (controller is AnimatorController animatorController)
            {
                foreach (var layer in animatorController.layers)
                {
                    CollectClipsFromStateMachine(layer.stateMachine, clips);
                }
            }
            else
            {
                foreach (var clip in controller.animationClips)
                {
                    if (clip != null)
                        clips.Add(clip);
                }
            }

            return clips.ToList();
        }

        private static void CollectClipsFromStateMachine(
            AnimatorStateMachine stateMachine,
            HashSet<AnimationClip> clips
        )
        {
            if (stateMachine == null)
                return;

            foreach (var state in stateMachine.states)
            {
                if (state.state?.motion is AnimationClip clip)
                {
                    clips.Add(clip);
                }
                else if (state.state?.motion is BlendTree blendTree)
                {
                    CollectClipsFromBlendTree(blendTree, clips);
                }
            }

            foreach (var subStateMachine in stateMachine.stateMachines)
            {
                CollectClipsFromStateMachine(subStateMachine.stateMachine, clips);
            }
        }

        private static void CollectClipsFromBlendTree(
            BlendTree blendTree,
            HashSet<AnimationClip> clips
        )
        {
            if (blendTree == null)
                return;

            foreach (var child in blendTree.children)
            {
                if (child.motion is AnimationClip clip)
                {
                    clips.Add(clip);
                }
                else if (child.motion is BlendTree childBlendTree)
                {
                    CollectClipsFromBlendTree(childBlendTree, clips);
                }
            }
        }

        #endregion
    }
}
