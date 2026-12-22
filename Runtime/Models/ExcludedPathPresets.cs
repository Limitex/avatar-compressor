namespace dev.limitex.avatar.compressor
{
    internal static class ExcludedPathPresets
    {
        public static readonly ExcludedPathPreset[] Presets = new[]
        {
            new ExcludedPathPreset("VRCFury Temp", "Packages/com.vrcfury.temp/"),
        };

        /// <summary>
        /// New components start with no excluded paths. The presets are offered in the menu
        /// of the Add Path button.
        /// </summary>
        public static string[] GetDefaultPaths()
        {
            return System.Array.Empty<string>();
        }
    }

    internal readonly struct ExcludedPathPreset
    {
        public readonly string Label;
        public readonly string Path;

        public ExcludedPathPreset(string label, string path)
        {
            Label = label;
            Path = path;
        }
    }
}
