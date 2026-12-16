using System.Collections.Generic;

namespace dev.limitex.avatar.compressor.editor
{
    /// <summary>
    /// A section that a feature adds to the Avatar Compressor preferences window.
    /// Implementations are found through TypeCache and need a parameterless constructor.
    /// They are drawn in Title order after the built-in General and Language settings.
    /// </summary>
    internal interface IPreferencesSection
    {
        /// <summary>Bold section header shown in the preferences window.</summary>
        string Title { get; }

        /// <summary>Search keywords merged into the preferences index.</summary>
        IEnumerable<string> Keywords { get; }

        void Draw();
    }
}
