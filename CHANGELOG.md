# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Added an opt-in child setting under **Bake color adjustments into textures** to reuse the final baked main texture for outlines that originally shared its source. Outline tone correction is preserved at runtime; dedicated outline textures, protected or animated bindings, and other consumers such as backlighting are preserved. Affected build-time material clones also synchronize lilToon's `_BaseMap` and `_BaseColorMap` aliases and remove undeclared stale aliases.
- Added NDMF-based editor localization for English, Simplified Chinese, Traditional Chinese, Japanese, and Korean, with shared language switching in inspectors and Preferences.
- Added a Preferences option to show or hide Editor Languages in compressor and custom preset inspectors (shown by default).
- **Live translation updates** - Apply language changes and translation catalog updates to open compressor inspectors, custom preset inspectors, and Preferences
  - Preview search results and counts follow the current translations, and texture type labels size to fit translated text
- Added a **Skip** button next to **Freeze** in the compression preview. It adds the texture to **Frozen Textures** with **Skip compression** on. Textures with **Skip compression** on can be unfrozen from the preview's **Skipped Textures** list. Both buttons have tooltips.

### Changed

- Corrected editor UI text in all five languages that described behavior incorrectly, including the preset descriptions and several tooltips. The CPU backend option in Preferences is now labeled "CPU" instead of "Software".
- Console messages now start with `[Texture Compressor]`, or with `[Avatar Compressor]` when they come from the editor code shared by all compressors.

### Fixed

- Fix GameCI project setup, Unity license activation, and test reporting.
- Fix the lilToon alpha mask bake making meshes invisible when `_Color` alpha is below 1: Replace mode now resets `_Color` alpha to 1 after baking, and Add/Subtract modes (or a non-Multiply mode with animated `_Color`) are no longer baked when `_Color` alpha would change the result.
- Fix DXT5/BC7 normal maps with Read/Write enabled being flattened after compression, which broke lighting such as rim light and reflections: layout detection now recognizes Unity's imported normal map layout, including on copies that other build tools substitute for the original texture.
- Fix lilToon texture baking changing how some materials look; the bake now skips what it cannot reproduce:
  - Fur and gem materials, since their fur and gem passes do not apply the color adjustments or alpha mask
  - The alpha mask on outline materials, since the outline uses it too in Cutout and Transparent modes
  - The alpha mask on materials whose enabled 2nd/3rd layer has a Transparent Mode other than None, including when that mode, or the toggle of such a layer, is animated
- Fix a frozen texture with Auto format getting a different compression format than the preview showed before freezing. Textures already frozen with Auto format may get a different format on their next build if their source is uncompressed.

## [v0.9.0] - 2026-07-17

### Added

- **lilToon texture baking** - During the NDMF build, bakes lilToon's texture adjustments into the textures themselves so the adjusted texture ships instead of the adjustment inputs plus per-pixel shader work: main-color corrections (hue/saturation/value/gamma, gradation map, adjust mask) and active 2nd/3rd layers into the main texture, the alpha mask into the main texture's alpha channel, and outline tone correction into the outline texture
  - Uses lilToon's own baker shader (`Hidden/ltsother_baker`) through a standard `Graphics.Blit`, with no lilToon C# API calls; when lilToon is absent the feature passes through silently, and versions newer than the tested range disable baking with a warning instead of guessing
  - Animation-aware: a bake whose input property is driven by animation is skipped so the animation keeps working, and colors (`_Color`, `_OutlineColor`) are never baked so color-change animations stay intact
  - Layer baking is conservative about visual equivalence: layers are baked only while `_Color` is white and not animated (at runtime the tint applies before layer compositing) and while the main UV stays still, the 3rd layer is never baked under a live 2nd layer (compositing order), and layers with decal flipbooks, UV scroll-rotate, non-default UV modes, animated tiling/offset, or runtime features the baker shader cannot reproduce (dissolve, reduced lighting, distance fade, per-layer culling, AudioLink, non-default alpha modes) are excluded rather than mis-baked at an arbitrary build-time state
  - Honors the pipeline's own filters and pins: textures that are excluded, frozen or size/type-filtered are never used as bake targets (the uncompressed bake output would not be recompressed), and a bake never repaints or consumes a protected texture — one pinned by frozen settings or referenced by an animation curve; non-Texture2D inputs such as CustomRenderTextures are never consumed either
  - Consumed inputs (gradation map, layer textures, alpha mask) are cleared on the cloned material and drop out of the upload, independent of the unused-slot removal toggle; baked intermediates are destroyed after the build
  - The source texture's sampler settings (wrap/filter/anisotropy) and mip setting carry over to the baked replacement, and shared textures are baked once per distinct adjustment
  - Enabled by default, toggleable per avatar under the "lilToon Optimizations" foldout; runs only during the NDMF build and is not reflected in the inspector preview
- **Area Averaging resize** - Replaces the single-pass GPU bilinear blit with a separable 2-pass area averaging (box) filter that considers all source pixels overlapping each output pixel, eliminating aliasing and moiré artifacts on large downscale ratios (e.g. 4096→512). GPU compute shader implementation with CPU fallback, independently selectable via the Resize Backend preference
  - Averaging happens in linear color space keyed off each texture's own sRGB flag, and the output keeps the source's color space — so sRGB albedo, linear masks (metallic/roughness), and normal maps all round-trip correctly on both backends, readable or not
  - Targets larger than the source (per-axis Min Resolution clamp, multiple-of-4 rounding) are interpolated bilinearly per axis instead of degenerating to pixel replication
  - A per-texture GPU failure (e.g. VRAM pressure) falls back to the CPU area-average implementation rather than a lower-quality path, and the Inspector preview honors the Resize Backend preference
  - HDR sources (e.g. RGBAHalf/BC6H emission) are clamped to [0,1] per source texel before averaging so both backends filter identical values; texels above 1.0 next to dark texels average slightly darker than the old blit, which clamped once after filtering
  - The CPU backend streams the filter through a bounded ring buffer, keeping peak memory at a few tap-window rows instead of a full-image intermediate — 16K sources resize without gigabyte-scale allocations
- **Software rasterizer exclusion for GPU analysis** - The analysis backend's Auto selection now refuses known software rasterizers (llvmpipe, softpipe, SwiftShader) the same way the resize backend does, since they advertise compute support but produce unreliable results that the CPU fallback cannot detect
- **Unused texture slot detection** - During the NDMF build, clears texture slots whose lilToon feature toggle (e.g. `_UseEmission`, `_UseBumpMap`) is off on the cloned material, then drops any texture left unreferenced so it is excluded from the upload entirely — cutting download size and VRAM for hidden slots
  - Delegates the unused-slot decision to lilToon's own `lilMaterialUtils.RemoveUnusedTexture` via reflection, so the logic always matches lilToon's maintained behavior (covering every gated slot it knows) rather than a copy that can drift; the lilToon API also strips serialized properties not declared by the shader, on the build-time clone only
  - lilToon is treated as an optional external dependency: when it is not installed the feature passes through silently, and the project compiles either way (no hard reference); when lilToon is installed but older than 1.8.0 (no `RemoveUnusedTexture(Material, params string[])` overload), a warning explains that slot removal is skipped instead of failing silently. Behavior verified against lilToon source 1.8.0 through 2.3.2, and CI runs the integration tests against the real lilToon API
  - Animation-aware: any feature toggle driven by animation (e.g. a menu that turns emission on) is always treated as used, and a texture referenced by an animation curve keeps its slot so it is still compressed and the curve rewritten (it would ship with the avatar either way)
  - Guards against lilToon's `_AudioLinkMask` handling quirks: the mask is preserved while the AudioLink feature can be active and the UV mode can sample it — covering both an animated `_AudioLinkUVMode` (which lilToon treats as a reason to clear, inverted from its other slots) and static Spectrum Mask mode (4), which lilToon clears even though the shader samples the mask there
  - Frozen textures are an explicit user pin and are never removed by slot detection
  - Operates on the final post-build material state, so MA Material Setter swaps and merged animators are accounted for
  - Conservative by design: non-lilToon materials are left untouched; a texture is only dropped once every slot referencing it has been cleared
  - Acts at the material level: exclusion filters control compression only and do not keep an unused slot's texture in the upload
  - Not reflected in the inspector preview (it requires the NDMF build context); the preview shows a notice while the feature is enabled
  - Enabled by default, toggleable per avatar in the inspector

### Changed

- **The package no longer exposes a public C# API** - All runtime and editor types are now `internal` (the package's own editor and test assemblies keep access via `InternalsVisibleTo`), non-inherited classes are `sealed`, and members used only within their declaring class are `private`; components, presets, and the Inspector UI are unaffected (**Breaking**)

### Fixed

- **GPU analysis no longer breaks when other tools repaint the editor GUI during the build** - Coexisting build tools that synchronously repaint an editor window mid-build (e.g. VRCFury's progress window during play-mode builds) corrupted the editor graphics state so that compute shaders silently read all-zero pixels from RenderTextures, collapsing every sRGB texture's complexity to the sparse-texture penalty (10%) and over-compressing the whole avatar to minimum resolution
  - The GPU backend now binds sRGB textures directly to the compute shader instead of pre-blitting them into a linear RenderTexture; `*_SRGB` texture formats decode to linear in hardware even for `Load()`, and direct texture binds are unaffected by the corruption
  - Also removes the per-texture RenderTexture allocation, and sRGB pixel values are no longer quantized to 8-bit before analysis

## [v0.8.0] - 2026-05-01

### Added

- **Excluded Textures list** - Exclude specific textures from compression by adding them directly to the exclusion list in the inspector
- **Skip uncompressed textures on unknown properties** - Option to exclude uncompressed textures on unrecognized shader properties from compression
  - Prevents data corruption for non-visual textures (e.g., SPS bake data, masks, LUTs) that use pixel data for non-visual purposes
  - Already-compressed textures (DXT, BC, ASTC, etc.) on unknown properties are not affected
  - Configurable per avatar, enabled by default
  - Known properties from Unity Standard / URP / HDRP, lilToon, Poiyomi, and UTS shaders are always allowed

### Changed

- **Default excluded paths are now empty** - Excluded path presets (e.g., VRCFury temp) are no longer applied by default; they remain available via the UI "Add Path" menu
- **Texture filter flags no longer managed by presets** - `ProcessMainTextures`, `ProcessNormalMaps`, `ProcessEmissionMaps`, and `ProcessOtherTextures` are now per-component settings that persist across preset changes, consistent with other filter settings (Data Protection, Path Exclusions)
- **Separate search boxes for Frozen Textures and Preview sections** - Each section now owns its own search state, allowing independent filtering; search boxes use Unity's standard `SearchField` control
- **Texture type label relocated in preview entries** - Moved below the thumbnail for better visual grouping
- **Analysis backends return raw complexity scores** - `ITextureAnalysisBackend.AnalyzeBatch` now returns `Dictionary<Texture2D, float>` (0–1 scores) instead of fully built `TextureAnalysisResult`; score→divisor→resolution conversion moved to the service layer via `AnalysisResultHelper`
  - `CpuAnalysisBackend`, `GpuAnalysisBackend`, `AnalysisBackendFactory`, and `TextureAnalyzer` no longer depend on `ComplexityCalculator`
  - Backend contract documented: returned keys must be a subset of input keys; analysis failures on valid textures return a default score rather than dropping the entry
  - Behavior-preserving: final `TextureAnalysisResult` values are unchanged

### Fixed

- Resolve original asset path via ObjectRegistry for textures replaced by other NDMF plugins
- Collect all material references for shared textures regardless of per-property type filter
- Disable preview entry when frozen state changes in either direction (freeze or unfreeze) since the previous scan
- Frozen texture search matches the GUID fallback when the asset path cannot be resolved, consistent with the displayed text
- Invalidate the GUID-to-path cache on Unity project changes so renamed/moved assets resolve correctly
- Freeze/Unfreeze button in Preview and Frozen entries is no longer pushed off-screen by long texture names; entries are capped to the inspector view width and the texture name label clips when it would overlap the button

## [v0.7.0] - 2026-03-27

### Added

- **GPU analysis backend** - Compute shader-based texture complexity analysis
  - 15 GPU kernels mirroring all CPU analysis strategies (Fast, HighAccuracy, Perceptual, NormalMap, Combined)
  - Fixed-point atomic accumulation (scale 4000) for uint32-safe parallel reduction
  - sRGB-to-linear conversion unified via RenderTexture blit (matches CPU path)
  - AsyncGPUReadback for non-blocking result retrieval
  - Automatic GPU→CPU fallback when compute shaders are unavailable
- **Analysis backend abstraction** - `ITextureAnalysisBackend` interface with `AnalysisBackendFactory`
  - `CpuAnalysisBackend` extracted from `TextureAnalyzer` for clean separation
  - `GpuAnalysisBackend` dispatches compute shader kernels directly on source textures
  - `AnalysisResultHelper` centralizes score→divisor→resolution pipeline for both backends
  - `GpuBufferLayout` mirrors HLSL intermediate buffer layout in C#
- **Editor preferences** - Edit > Preferences > Avatar Compressor settings panel
  - Analysis backend selection (Auto / Software)
  - Debug logging toggle
  - Context-sensitive help text per backend option
- **GPU/CPU parity tests** - Comprehensive verification that GPU and CPU backends produce matching results
  - Constant sync tests validate HLSL `#define` values match `AnalysisConstants.cs`
  - Parity tests for transparent textures, varied normal maps, and all strategy types
- **Analysis backend tests** - Unit tests for `CpuAnalysisBackend`, `AnalysisBackendFactory`, `AnalysisResultHelper`, `GpuBufferLayout`
- **Editor preferences tests** - Unit tests for `AvatarCompressorPreferences`
- **Preview LRU analysis cache** - LRU cache (capacity 256) for analysis results in `PreviewGenerator` to avoid redundant recomputation

### Changed

- **Streaming texture pipeline** - Reduced peak memory from O(all textures) to O(parallelism) intermediate textures
  - Pixel reading streams one texture at a time, downsamples immediately, then releases full-resolution data
  - Build pipeline processes textures sequentially (resize→preprocess→compress→register) instead of batching all resizes upfront
  - `Parallel.ForEach` analysis releases pixel arrays per-item via `finally` block
- **RenderTexture lifecycle** - Replaced `GetTemporary`/`ReleaseTemporary` with explicit `new`/`DestroyImmediate`
  - Native GPU memory freed immediately instead of pooled across calls
- **sRGB-to-linear decode unified** - Both CPU and GPU backends blit sRGB textures to linear RenderTexture
  - Ensures identical hardware decode path regardless of backend
  - `GetReadablePixelsSingle` forces blit path for sRGB textures even when readable
- **CPU analysis optimization** - Texture-level parallelism via `CpuAnalysisBackend.Parallel.ForEach`
  - Welford's algorithm for single-pass block variance computation
  - Sobel gradient sqrt calls reduced from 2 to 1 per pixel in `NormalMapPreprocessor`
  - `HasSignificantAlpha` computed during analysis to eliminate redundant GPU readback
- **Magic numbers replaced with constants** - `AnalysisConstants` expanded with all shared thresholds
  - DCT high-frequency threshold, emission boost divisor, sparse texture penalty, alpha threshold, epsilon
  - Sub-sampling denominators for Sobel, edge density, and DCT blocks
  - Detail density block size, min threshold, and variance multiplier
- **Warning flags scoped to instance** - `_streamingMipmapsWarningShown` and `_buildContextWarningShown` changed from `static` to instance fields
- **Debug settings migrated** - Moved from `TextureCompressorEditor` inline UI to `AvatarCompressorPreferences` with DI injection
- **Dead code removed** - Unused `Summary` property from `IAnalysisResult`, `TexturePixelData`, `TextureComplexityResult` fields, frozen-skip dead code in preview

### Fixed

- **Negative float-to-uint UB** - `AtomicAddFixed` now clamps to zero before conversion to prevent undefined behavior from Welford's rounding errors
- **GPU uint32 overflow** - Fixed-point scale tuned to 4000 and DCT accumulation restructured to stay within uint32 range
- **Alpha detection on resized texture** - Alpha now detected after resize instead of on original, avoiding unnecessary BC7 selection when downscaling removes alpha regions
- **Frozen texture alpha parity** - Frozen preview alpha detection deferred to after resize to match build pipeline
- **Degenerate normal reset** - Zero-length normals reset to flat normal (0, 0, 1) instead of z=0
- **Compression failure resource leak** - Resized texture destroyed on compression failure to prevent native resource leak
- **SerializedObject native memory leak** - Preview `SerializedObject` wrapped in `using` to prevent native memory leak
- **Preview analysis cache key** - Added asset dependency hash to cache key to invalidate on texture changes
- **GPU normal map sampling offset** - Aligned GPU normal map sampling to start at 1 (not 0), matching CPU backend
- **Per-texture error handling** - Analysis and resize failures caught per-texture instead of aborting entire batch
- **Analysis normalization bounds** - Recalibrated percentile bounds for linear color space
  - Both CPU and GPU backends now process textures in linear space, shifting raw metric values from sRGB-calibrated bounds; bounds scaled to compensate
  - Fast ×1.18, HighAccuracy ×1.03, Perceptual ×1.05; Low and High bounds scaled uniformly to preserve score linearity
- **Preset compression ordering** - Aggressive/Maximum presets switched from Fast to Combined strategy
  - Fast strategy produced ~2× higher complexity scores than Combined, causing Aggressive to compress less than Balanced
  - All built-in presets now use Combined strategy with calibrated thresholds for monotonic compression progression
  - Maximum preset MinDivisor raised to 4 for guaranteed minimum 4× reduction
  - AggressivePlus/MaximumPlus custom presets updated to match (Combined strategy, recalibrated thresholds)

## [v0.6.0] - 2026-03-06

### Added

- **Normal map preprocessing pipeline** - Channel layout conversion for correct compression output
  - Reads XY from source channels (RG/AG/RGB) and reconstructs Z via unit sphere constraint
  - Writes to target layout per format: BC5→RG, DXTnm→AG, BC7 RGB→alpha preserved, Uncompressed→RGB
  - Normalizes degenerate vectors (length < 0.0001) to default flat normal (0, 0, 1)
  - Preserves Z sign for 3-channel formats (object-space normal maps)
- **Normal map source layout auto-detection** - Pixel heuristic analysis for ambiguous formats (DXT5/BC7)
  - Detects AG (DXTnm), RG, and RGB layouts using R/B constants, unit vector validity, Z sign consistency, and alpha patterns
  - Falls back to AG layout for non-readable DXT5/BC7 textures

### Changed

- **Texture compression flow restructured** - Extracted from TextureFormatSelector into TextureCompressorService
  - `ProcessSingleTexture()` handles individual texture processing with frozen settings, resizing, format selection, and logging
  - `ApplyCompression()` applies compression with normal map preprocessing and fallback handling
  - `ApplyFallbackCompression()` restores original pixels and re-preprocesses for fallback format
  - TextureFormatSelector now handles format selection only (no side effects)
- **Normal map resize quality improved** - TextureProcessor uses linear color space for normal maps
  - Prevents sRGB gamma correction from corrupting vector data
  - Uses higher precision RenderTextures (Float/Half) to reduce quantization error during resizing
- **ZSignThreshold split** - Replaced single threshold with `ZMagnitudeThreshold` and `MixedZRatioThreshold` for clearer semantics

### Fixed

- **Texture Format Selector** - Fixed the issue where uncompressed textures were compressed with PC format on iOS build target
- **Normal map sRGB corruption** - Fixed normal map vector data being corrupted by sRGB gamma correction during resize
- **Non-readable normal map handling** - Fixed layout detection failure for non-readable DXT5/BC7 textures by defaulting to AG layout

## [v0.5.0] - 2026-01-31

### Added

- **Custom Preset Asset** - ScriptableObject-based preset system for reusable custom settings
  - Create presets via Assets menu or "+" button in Inspector
  - Save current settings to linked preset with sync indicator (Modified/Synced)
  - Discard local changes and reload from preset
  - Unlink preset while keeping current settings
  - Auto-apply preset settings when switching to Custom mode with linked asset
  - Presets can be shared across multiple avatars and projects
  - Unit tests for preset operations (ApplyTo, CopyFrom, MatchesSettings)
- **Custom Preset Selection Menu** - Dropdown menu for selecting presets by `MenuPath`
  - Hierarchical menu structure (e.g., "PC/High Detail", "Quest/Optimized")
  - Checkmark indicator for currently selected preset
  - Presets without `MenuPath` are hidden from menu but can be assigned via object field
- **Use Only Mode** - Read-only preset viewing when a preset is selected
  - Settings summary shows current configuration at a glance
  - Description field displayed when set on preset
  - Edit button to switch to edit mode
- **Preset Editing Restrictions** - Protection for non-editable presets
  - `Lock` field to prevent accidental modifications to user presets
  - Built-in preset detection (presets bundled with this package)
  - External package preset detection (presets from other packages)
  - Lock icon indicates restricted presets with tooltip explaining reason
  - Unlink confirmation dialog when attempting to edit restricted presets
- **LRU Cache Utility** - Generic `LruCache<TKey, TValue>` class for editor state management
  - Configurable capacity with automatic eviction of oldest entries
  - Used for button rect caching and edit mode state tracking
  - Comprehensive unit tests for cache operations
- **Custom preset UI tests** - Unit tests for new custom preset components
  - `PresetEditorStateTests` - Edit mode state management
  - `PresetEditTransitionTests` - Mode transition logic
  - `PresetScannerTests` - Preset discovery and menu building
  - `PresetLocationResolverTests` - Preset location and restriction detection
- **Menu ordering for custom presets** - `MenuOrder` field to control display order
  - Lower values appear first in the menu
  - Default value is 1000, allowing built-in presets to appear before user presets
- **Built-in custom presets** - 5 presets to fill gaps between existing compression presets
  - `High Quality+` (MenuOrder: 100) - Between High Quality and Quality
  - `Quality+` (MenuOrder: 200) - Between Quality and Balanced
  - `Balanced+` (MenuOrder: 300) - Between Balanced and Aggressive
  - `Aggressive+` (MenuOrder: 400) - Between Aggressive and Maximum
  - `Maximum+` (MenuOrder: 500) - Slightly better than Maximum

### Changed

- **Settings UI simplified** - Removed section headers from custom settings for cleaner layout
- **Namespace restructured** - Reorganized namespaces for consistency (**Breaking**)
  - Editor: `common` → `editor`
  - Editor: `texture` → `editor.texture`
  - Editor: `texture.editor` → `editor.texture`
  - Editor: `texture.ui` → `editor.texture.ui`
  - Runtime: `texture` → (root namespace)
- **Editor UI refactored** - Modularized Inspector code for maintainability
- **Test structure reorganized** - Grouped tests by module (Analysis, Core, UI, etc.)
- **Custom preset class renamed** - `CustomCompressorPreset` → `CustomTextureCompressorPreset` (**Breaking**)
  - Clearer naming to indicate texture-specific functionality
  - Added `Lock` and `Description` fields for preset management
- **Custom preset UI restructured** - Extracted into dedicated `UI/Custom/` directory
  - `CustomSection` - Main entry point for custom preset UI
  - `PresetEditorState` - Manages edit mode vs use-only mode state
  - `PresetRestriction` - Enum for editing restriction levels
  - `PresetLocationResolver` - Determines preset editability based on location
  - `PresetEditTransition` - Handles mode transitions with confirmation dialogs
  - `PresetScanner` - Scans and caches presets with `MenuPath` for menu building

### Fixed

- **MinResolution default value alignment** - Fixed inconsistency between field default and Balanced preset
  - Changed default from 32 to 64 in both `TextureCompressor` and `CustomTextureCompressorPreset`
  - Ensures new components start with values matching the Balanced preset
- **Preset not applied on component add** - Added `Reset()` method to `TextureCompressor`
  - Preset settings are now automatically applied when the component is first added
  - Also applies when using "Reset" from the Inspector context menu
- **Preset button layout** - Fixed uneven spacing of preset selection buttons in Editor UI
  - Buttons now evenly distributed across available width
  - Consistent spacing between buttons using calculated widths
- **Emission map quality boost** - Fixed calculation that was incorrectly reducing quality instead of boosting it
- **Custom preset edit mode stability** - Fixed issues with edit mode state management
  - NullReferenceException no longer occurs after unlinking a preset
  - Edit mode now auto-exits when preset becomes locked externally
  - Locked presets can no longer be edited even when edit mode flag is set

## [v0.4.0] - 2026-01-16

### Added

- **Search functionality** - Filter frozen textures and preview list by texture name
  - Search box at the top of the frozen textures and preview sections
  - Supports both exact substring matching and fuzzy matching (Bitap algorithm)
  - Toggle button to switch between exact and fuzzy search modes
  - Shows filtered count in section headers (e.g., "Frozen Textures (2/5)")
  - Displays "X hidden by search" indicator when items are filtered out
- **Clickable texture thumbnails** - Click thumbnails to highlight assets in Project window
  - Applies to both frozen textures list and compression preview
  - Cursor changes to link pointer on hover for visual feedback
  - Works even when the row is disabled (e.g., skipped textures)
- **GitHub repository link** - Added repository link section at bottom of Inspector
  - Direct link to project homepage for easy access to documentation and issues
- **Runtime-generated texture skipping** - Textures without asset paths are now automatically skipped
  - Prevents corruption of data textures dynamically created during build
  - These textures may use RGB values for non-visual data (depth, deformation vectors)
  - New `SkipReason.RuntimeGenerated` enum value for UI display
- **Path-based texture exclusion** - Exclude textures by asset path prefix
  - `ExcludedPaths` list in TextureCompressor component for user-defined exclusions
  - Textures with paths starting with listed prefixes are skipped from compression
  - Built-in presets for common packages (e.g., VRCFury Temp)
  - Collapsible "Path Exclusions" section in Editor UI with preset buttons
  - New `SkipReason.ExcludedPath` enum value for UI display
- **Animation-referenced material support** - Materials referenced by animations are now included in compression
  - Uses NDMF's `AnimatorServicesContext` to detect materials in animation clips (MaterialSwap, etc.)
  - MaterialCloner can now clone additional materials beyond renderer-attached ones
  - TextureCollector collects textures from animation-referenced materials
  - Animation curves are automatically updated to reference compressed textures
- **Component-referenced material support** - Materials referenced by components (MA MaterialSetter, etc.) are now detected
  - Scans all components' serialized properties for Material references
  - Respects `EditorOnly` tag (excluded from collection as they are stripped from build)
- **Non-NDMF usage warning** - Added runtime warning when `ICompressor.Compress()` is called outside NDMF build context
  - Warns users that Renderer material references will be changed (though original .mat files are NOT modified)
  - Recommends using the NDMF plugin for non-destructive workflow

### Changed

- **NDMF plugin configuration** - Added `WithRequiredExtensions` for `AnimatorServicesContext`
  - Ensures animation reference updates work correctly by requiring the animator services context
- **Frozen texture identification** - Changed from asset path to GUID-based identification (**Breaking**)
  - `FrozenTextureSettings.TexturePath` renamed to `TextureGuid`
  - `TextureCompressor` API methods now accept GUID instead of asset path:
    - `IsFrozen(string guid)`
    - `GetFrozenSettings(string guid)`
    - `SetFrozenSettings(string guid, FrozenTextureSettings settings)`
    - `UnfreezeTexture(string guid)`
  - Prevents broken references when texture files are moved or renamed
  - Legacy path-based settings are automatically migrated via `[FormerlySerializedAs]`
  - Migration UI in Inspector to convert legacy path entries to GUID
- **TextureProcessor responsibility simplified** - Now handles resizing only, compression moved to TextureFormatSelector
  - Clearer separation of concerns between resizing and compression
  - TextureCompressorService now coordinates both operations
- **TextureCompressorPass refactored** - Extracted pass logic into dedicated class
  - Better separation of concerns between plugin registration and execution
  - Improved error handling with try-catch and warning messages
- **MaterialCloner moved** - Relocated from `Common/Services` to `TextureCompressor/Core/Services`
  - Now part of the TextureCompressor module for better cohesion
  - Enhanced to support cloning additional materials beyond renderer-attached ones
- **Streaming mipmaps warning** - Now only displays once per build instead of per texture
- **Unit tests expanded** - Added comprehensive tests for new features
  - MaterialCollector tests (animation/component material detection, EditorOnly filtering)
  - MaterialReference tests (equality, cloning, source tracking)
  - ComponentUtils tests (IsEditorOnly hierarchy traversal)
  - TextureCollector tests (EditorOnly tagged object skipping, RuntimeGenerated skip, ExcludedPath skip)
  - TextureProcessor tests for resize functionality and settings preservation

### Fixed

- **Normal map alpha channel preservation** - Normal maps with alpha now use BC7 instead of BC5
  - BC5 format only stores 2 channels (RG), losing alpha data
  - Ensures alpha information is preserved for special normal map workflows
- **Preview format consistency** - Preview now correctly shows preserved format for already-compressed textures
  - Matches the actual compression behavior where original compressed formats are maintained
  - Prevents misleading format predictions in the preview UI
- **DXT/BC texture dimension compatibility** - `EnsureMultipleOf4` now rounds up instead of down
  - Ensures textures meet the 4x4 block size requirement for DXT/BC compression formats
  - Prevents potential texture corruption from undersized dimensions
- **Frozen texture skip handling** - Skipped frozen textures now display correctly in preview
- **Modular Avatar compatibility** - Added `AfterPlugin("nadena.dev.modular-avatar")` to ensure proper execution order
  - Fixes potential issues with materials added/modified by Modular Avatar not being processed correctly
  - Ensures animation-referenced materials from MA are properly detected and compressed
- **Preview memory calculation accuracy** - Fixed memory estimation to account for mipmap levels ([@KosmicAnomaly](https://github.com/KosmicAnomaly))
  - Previously used `Profiler.GetRuntimeMemorySizeLong` which returns runtime overhead, not VRAM usage
  - Now calculates compressed memory based on format bits-per-pixel and all mipmap levels
  - Each mipmap level adds 1/4 of the previous level's memory (geometric series)
  - Provides more accurate before/after memory comparison in the preview UI

## [v0.3.4] - 2026-01-06

### Fixed

- **Mipmap streaming** - Fixed NDMF warning about mipmap streaming not being enabled on generated textures
  - Newly compressed textures now have `m_StreamingMipmaps` enabled via SerializedObject
  - Follows the same approach as TexTransTool for proper streaming mipmap support
  - Added comprehensive unit tests for mipmap streaming behavior

## [v0.3.3] - 2026-01-06

### Fixed

- **Mipmap preservation** - Fixed mipmap generation being lost during texture processing ([@dtupper](https://github.com/dtupper))
  - `ResizeTo` and `Copy` methods now preserve source texture's mipmap setting
  - Improves performance, visual quality, and VRAM optimization for processed textures
  - Added comprehensive unit tests for mipmap preservation behavior

## [v0.3.2] - 2026-01-06

### Added

- **Non-destructive tests** - Comprehensive test suite verifying compression process doesn't modify original assets
  - Material non-destructive tests (texture reference, shader, color, name, render queue)
  - Texture non-destructive tests (pixels, dimensions, name, format)
  - Multiple and shared texture tests across materials
  - Hierarchy tests including inactive GameObjects
  - Post-compression state verification tests
  - Frozen texture settings compatibility tests
  - Mixed renderer type tests (MeshRenderer, SkinnedMeshRenderer)
  - Preset variation tests for all compression presets
  - Edge case tests (null materials, empty arrays, size boundary conditions)

### Fixed

- **TexTransTool compatibility** - Fixed conflicts with TexTransTool's AtlasTexture feature
  - Added `ObjectRegistry.RegisterReplacedObject` for materials and textures to enable proper reference tracking across NDMF plugins
  - Plugin now runs before TexTransTool in the build pipeline

## [v0.3.1] 2026-01-05

### Fixed

- **CHANGELOG** - Fixed version header not updated for v0.3.0 release

## [v0.3.0] 2026-01-05

### Added

- **Frozen Textures** - Manual override for individual texture compression settings
  - Freeze specific textures to control their compression independently
  - Configurable divisor (1, 2, 4, 8, 16) per frozen texture
  - Format override (Auto, DXT1, DXT5, BC5, BC7, ASTC_4x4, ASTC_6x6, ASTC_8x8)
  - Skip compression option to exclude textures entirely
  - Validation for divisor values with automatic correction to nearest valid value
  - Warning display for missing texture assets in frozen list
  - Freeze/Unfreeze buttons in preview and dedicated Frozen Textures section
- **Unit tests** for FrozenTextureSettings, TextureCollector, and TextureCompressor config management

### Changed

- **Runtime directory restructured** - Organized into `Components/` and `Models/` subdirectories

## [v0.2.0] 2026-01-04

### Added

- **Component placement warning** - Displays warning when TextureCompressor is not on avatar root
  - Editor: HelpBox warning in Inspector
  - Build: Warning logged to Unity console (does not fail build)
- **Platform-specific compression formats** - Automatic format selection based on build target
  - Desktop (PC): DXT1, DXT5, BC5 (normal maps), BC7 (high complexity)
  - Mobile (Quest/Android): ASTC 4x4, 6x6, 8x8 based on complexity and alpha
- **High-quality format option** for high complexity textures (BC7/ASTC_4x4)
- **Memory estimation display** in compression preview showing estimated VRAM usage
- **Predicted compression format display** in texture list preview
- **Unit tests** for TextureProcessor and TextureFormatSelector

### Changed

- **Renamed** `TextureResizer` to `TextureProcessor` for better clarity
- **Renamed** `HighQualityComplexityThreshold` to `HighComplexityThreshold` for consistency
- **Refactored** texture format selection into dedicated `TextureFormatSelector` class

### Fixed

- **Texture settings preservation** during resizing - wrapMode, filterMode, and anisoLevel are now copied from source texture
- **Build phase** changed from Transforming to Optimizing for proper NDMF pipeline integration
- **Mobile format selection** now properly incorporates alpha channel support
- **ASTC format** alpha support clarified in mobile format selection
- **Unnecessary compression** now skipped for already formatted textures
- **Pixel reading failures** now logged for better debugging
- **ExecuteAlways attribute removed** from TextureCompressor to prevent unintended execution in edit mode
- **Auto-referencing disabled** in asmdef files to avoid unnecessary dependencies

## [0.1.0] - 2026-01-03

### Added

- Initial release of Avatar Compressor (LAC - Limitex Avatar Compressor)
- **Texture Compressor** with complexity-based compression
  - Multiple analysis strategies: Fast, HighAccuracy, Perceptual, and Combined
  - 5 built-in presets: HighQuality, Quality, Balanced, Aggressive, Maximum
  - Custom configuration mode for fine-tuned control
  - Texture type awareness with specialized handling for normal maps and emission maps
  - Shared texture optimization (textures used by multiple materials are processed once)
- Editor UI with real-time compression preview
- NDMF integration for non-destructive avatar builds
- Runs before Avatar Optimizer in the build pipeline for optimal results
