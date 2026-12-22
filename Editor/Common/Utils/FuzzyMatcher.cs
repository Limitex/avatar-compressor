using System.Collections.Generic;

namespace dev.limitex.avatar.compressor.editor
{
    /// <summary>
    /// Fuzzy string matching using the Bitap algorithm with Wu-Manber extension.
    /// </summary>
    internal static class FuzzyMatcher
    {
        private const int MaxPatternLength = 31;
        private const int NoMatchMask = ~0;

        /// <param name="maxErrors">How many insertions, deletions or substitutions are allowed.</param>
        public static bool Match(string text, string pattern, int maxErrors = 1)
        {
            if (string.IsNullOrEmpty(pattern))
                return true;

            if (string.IsNullOrEmpty(text))
                return false;

            if (maxErrors < 0)
                maxErrors = 0;

            text = text.ToLowerInvariant();
            pattern = pattern.ToLowerInvariant();

            int m = pattern.Length;
            int n = text.Length;

            if (m > n + maxErrors)
                return false;

            if (text.Contains(pattern))
                return true;

            if (m > MaxPatternLength)
                return false;

            return BitapFuzzyMatch(text, pattern, maxErrors);
        }

        private static bool BitapFuzzyMatch(string text, string pattern, int maxErrors)
        {
            int m = pattern.Length;
            int n = text.Length;

            // patternMask[c] has bit i cleared if pattern[i] == c
            var patternMask = new Dictionary<char, int>();
            for (int i = 0; i < m; i++)
            {
                char c = pattern[i];
                if (!patternMask.ContainsKey(c))
                    patternMask[c] = NoMatchMask;
                patternMask[c] &= ~(1 << i);
            }

            // Bit i of R[k] is 0 if the first i chars of the pattern match with k errors.
            var R = new int[maxErrors + 1];
            for (int k = 0; k <= maxErrors; k++)
                R[k] = NoMatchMask;

            int matchBit = 1 << (m - 1);

            for (int i = 0; i < n; i++)
            {
                char c = text[i];
                int mask = patternMask.TryGetValue(c, out int charMask) ? charMask : NoMatchMask;

                int oldRk1 = R[0];
                R[0] = (R[0] << 1) | mask;

                for (int k = 1; k <= maxErrors; k++)
                {
                    int tmp = R[k];
                    // match | substitution | insertion | deletion
                    R[k] = ((R[k] << 1) | mask) & (oldRk1 << 1) & (R[k - 1] << 1) & oldRk1;
                    oldRk1 = tmp;
                }

                for (int k = 0; k <= maxErrors; k++)
                {
                    if ((R[k] & matchBit) == 0)
                        return true;
                }
            }

            return false;
        }
    }
}
