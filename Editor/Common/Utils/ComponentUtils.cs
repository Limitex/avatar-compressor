using UnityEngine;

namespace dev.limitex.avatar.compressor.editor
{
    internal static class ComponentUtils
    {
        public static void SafeDestroy(Object obj)
        {
            if (obj == null)
                return;
            Object.DestroyImmediate(obj);
        }

        /// <summary>
        /// Checks the parents too, because Unity strips everything under an EditorOnly
        /// object from the build.
        /// </summary>
        public static bool IsEditorOnly(GameObject obj)
        {
            if (obj == null)
                return false;

            var current = obj.transform;
            while (current != null)
            {
                if (current.CompareTag("EditorOnly"))
                    return true;
                current = current.parent;
            }
            return false;
        }
    }
}
