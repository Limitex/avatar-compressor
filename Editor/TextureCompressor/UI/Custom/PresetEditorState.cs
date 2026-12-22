using dev.limitex.avatar.compressor;

namespace dev.limitex.avatar.compressor.editor.texture.ui
{
    /// <summary>
    /// Edit mode is kept only in memory, so it resets on domain reload and a component with a
    /// preset asset then opens in use-only mode.
    /// </summary>
    internal static class PresetEditorState
    {
        private const int MaxCachedStates = 64;

        // Keyed by TextureCompressor instance ID. A missing entry counts as false, which means
        // use-only mode when a preset is assigned.
        private static readonly LruCache<int, bool> _editModeCache = new(MaxCachedStates);

        public static bool IsInEditMode(TextureCompressor config)
        {
            if (config == null)
                return false;

            return _editModeCache.TryGetValue(config.GetInstanceID(), out var isEditMode)
                && isEditMode;
        }

        public static void SetEditMode(TextureCompressor config, bool isEditMode)
        {
            if (config == null)
                return;

            _editModeCache.Set(config.GetInstanceID(), isEditMode);
        }

        public static bool IsCustomEditable(TextureCompressor config)
        {
            if (config == null || config.Preset != CompressorPreset.Custom)
                return false;

            if (config.CustomPresetAsset == null)
                return true;

            if (IsInEditMode(config) && !GetRestriction(config).RequiresUnlink())
                return true;

            return false;
        }

        public static PresetRestriction GetRestriction(TextureCompressor config)
        {
            if (config?.CustomPresetAsset == null)
                return PresetRestriction.None;

            return PresetLocationResolver.GetRestriction(config.CustomPresetAsset);
        }

        /// <summary>
        /// Does nothing when the preset has to be unlinked before editing, so callers check
        /// <see cref="GetRestriction"/> first.
        /// </summary>
        public static void SwitchToEditMode(TextureCompressor config)
        {
            if (config == null)
                return;

            if (GetRestriction(config).RequiresUnlink())
                return;

            SetEditMode(config, true);
        }

        /// <summary>
        /// The component keeps its current settings when the preset is unlinked.
        /// </summary>
        public static void UnlinkPresetAndSwitchToEditMode(TextureCompressor config)
        {
            if (config == null)
                return;

            config.CustomPresetAsset = null;
            SetEditMode(config, true);
        }

        public static void ApplyPresetAndSwitchToUseOnly(
            TextureCompressor config,
            CustomTextureCompressorPreset preset
        )
        {
            if (config == null || preset == null)
                return;

            config.Preset = CompressorPreset.Custom;
            config.CustomPresetAsset = preset;
            SetEditMode(config, false);
            preset.ApplyTo(config);
        }
    }
}
