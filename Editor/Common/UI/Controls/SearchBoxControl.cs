using System;
using System.Collections.Generic;
using dev.limitex.avatar.compressor.editor;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.ui
{
    /// <summary>
    /// Wraps Unity's <see cref="SearchField"/> with a fuzzy search toggle and the matching
    /// logic that the filtered lists share.
    /// </summary>
    internal sealed class SearchBoxControl
    {
        public string SearchText { get; private set; }

        public bool UseFuzzySearch { get; private set; }

        public bool IsSearching => !string.IsNullOrEmpty(SearchText);

        private readonly SearchField _searchField = new();

        // CountMatches caches its result because IMGUI calls it on every repaint.
        private int _cachedCount;
        private string _cachedCountSearchText;
        private bool _cachedCountUseFuzzy;
        private object _cachedSourceRef;
        private int _cachedSourceCount;
        private object _cachedPredicate;
        private object _cachedContext;

        public SearchBoxControl(string searchText = "", bool useFuzzySearch = false)
        {
            SearchText = searchText;
            UseFuzzySearch = useFuzzySearch;
        }

        /// <summary>
        /// Draws the search field. The fuzzy toggle and the match count appear only while
        /// a search is active.
        /// </summary>
        /// <param name="matchedCount">Number of matched items (-1 to hide the summary).</param>
        /// <param name="totalCount">Total number of items (-1 to hide the summary).</param>
        /// <returns>True if search parameters changed.</returns>
        public bool Draw(int matchedCount = -1, int totalCount = -1)
        {
            bool changed = false;

            var newText = _searchField.OnGUI(SearchText);
            if (newText != SearchText)
            {
                SearchText = newText;
                changed = true;
            }

            if (IsSearching)
            {
                EditorGUILayout.BeginHorizontal();

                EditorGUI.BeginChangeCheck();
                var fuzzy = EditorGUILayout.ToggleLeft(
                    AvatarCompressorLocalization.Tr("Common:prop:fuzzySearch"),
                    UseFuzzySearch,
                    GUILayout.Width(80)
                );
                if (EditorGUI.EndChangeCheck())
                {
                    UseFuzzySearch = fuzzy;
                    changed = true;
                }

                GUILayout.FlexibleSpace();

                if (totalCount >= 0)
                {
                    GUILayout.Label(
                        AvatarCompressorLocalization.Tr(
                            "Common:message:searchShowing",
                            matchedCount,
                            totalCount
                        ),
                        EditorStyles.miniLabel
                    );
                }

                EditorGUILayout.EndHorizontal();
            }

            return changed;
        }

        /// <summary>
        /// Counts the items that match the current search and caches the result. When
        /// nothing is being searched, it returns <c>items.Count</c> without calling the
        /// predicate.
        /// </summary>
        /// <param name="predicate">Per-item match function (only called on cache miss).</param>
        /// <param name="context">
        /// Immutable key for external predicate state; equal values reuse the cached count.
        /// </param>
        public int CountMatches<T>(
            IReadOnlyCollection<T> items,
            Func<T, bool> predicate,
            object context = null
        )
        {
            if (!IsSearching)
                return items.Count;

            if (
                SearchText == _cachedCountSearchText
                && UseFuzzySearch == _cachedCountUseFuzzy
                && ReferenceEquals(items, _cachedSourceRef)
                && items.Count == _cachedSourceCount
                && Equals(predicate, _cachedPredicate)
                && Equals(context, _cachedContext)
            )
            {
                return _cachedCount;
            }

            int count = 0;
            foreach (var item in items)
            {
                if (predicate(item))
                    count++;
            }

            _cachedCount = count;
            _cachedCountSearchText = SearchText;
            _cachedCountUseFuzzy = UseFuzzySearch;
            _cachedSourceRef = items;
            _cachedSourceCount = items.Count;
            _cachedPredicate = predicate;
            _cachedContext = context;
            return count;
        }

        /// <summary>
        /// Makes <see cref="CountMatches{T}"/> count again on its next call. Call it when the
        /// source items change but their number stays the same, for example after the
        /// preview is regenerated.
        /// </summary>
        public void InvalidateCountCache()
        {
            _cachedCountSearchText = null;
            _cachedSourceRef = null;
            _cachedPredicate = null;
            _cachedContext = null;
        }

        public void Clear()
        {
            SearchText = "";
            UseFuzzySearch = false;
            InvalidateCountCache();
        }

        /// <summary>
        /// Every text matches while nothing is being searched. During a search, null or
        /// empty text never matches.
        /// </summary>
        public bool MatchesSearch(string text)
        {
            if (!IsSearching)
                return true;
            return MatchesCore(text);
        }

        public bool MatchesSearchAny(string text1, string text2)
        {
            if (!IsSearching)
                return true;

            return MatchesCore(text1) || MatchesCore(text2);
        }

        public bool MatchesSearchAny(string text1, string text2, string text3)
        {
            if (!IsSearching)
                return true;

            return MatchesCore(text1) || MatchesCore(text2) || MatchesCore(text3);
        }

        public bool MatchesSearchAny(string text1, string text2, string text3, string text4)
        {
            if (!IsSearching)
                return true;

            return MatchesCore(text1)
                || MatchesCore(text2)
                || MatchesCore(text3)
                || MatchesCore(text4);
        }

        /// <summary>
        /// Matches one text against the search text. Callers check IsSearching first.
        /// </summary>
        private bool MatchesCore(string text)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            if (UseFuzzySearch)
            {
                return FuzzyMatcher.Match(text, SearchText);
            }
            else
            {
                return text.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }
    }
}
