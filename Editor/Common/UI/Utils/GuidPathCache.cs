using System.Collections.Generic;
using UnityEditor;

namespace dev.limitex.avatar.compressor.editor.ui
{
    /// <summary>
    /// Caches GUID to asset path lookups and clears itself whenever the project changes.
    /// </summary>
    [InitializeOnLoad]
    internal static class GuidPathCache
    {
        private static readonly Dictionary<string, string> s_cache = new();

        static GuidPathCache()
        {
            EditorApplication.projectChanged += Clear;
        }

        public static string GetPath(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return "";

            if (!s_cache.TryGetValue(guid, out var path))
            {
                path = AssetDatabase.GUIDToAssetPath(guid);
                s_cache[guid] = path;
            }
            return path;
        }

        public static void Clear()
        {
            s_cache.Clear();
        }
    }
}
