namespace dev.limitex.avatar.compressor.editor.texture.ui
{
    internal enum PresetRestriction
    {
        /// <summary>
        /// The preset is outside any package and not locked, so it can be edited directly. Also
        /// used when no preset is assigned.
        /// </summary>
        None,

        /// <summary>The preset has Lock turned on and can be edited after unlinking.</summary>
        Locked,

        /// <summary>The preset is in another package and can be edited after unlinking.</summary>
        ExternalPackage,

        /// <summary>The preset ships with this package and can be edited after unlinking.</summary>
        BuiltIn,
    }

    internal static class PresetRestrictionExtensions
    {
        public static bool CanDirectEdit(this PresetRestriction restriction) =>
            restriction == PresetRestriction.None;

        public static bool RequiresUnlink(this PresetRestriction restriction) =>
            restriction != PresetRestriction.None;
    }
}
