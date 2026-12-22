using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace dev.limitex.avatar.compressor.editor
{
    internal sealed class LruCache<TKey, TValue>
    {
        private readonly Dictionary<TKey, (TValue value, double accessTime)> _cache = new();
        private readonly int _maxCapacity;
        private readonly Func<double> _timeProvider;

        /// <param name="timeProvider">
        /// Defaults to EditorApplication.timeSinceStartup. Tests pass their own clock.
        /// </param>
        public LruCache(int maxCapacity, Func<double> timeProvider = null)
        {
            _maxCapacity = maxCapacity;
            _timeProvider = timeProvider ?? (() => EditorApplication.timeSinceStartup);
        }

        public int Count => _cache.Count;

        /// <summary>
        /// A hit counts as a use and refreshes the entry's access time.
        /// </summary>
        public bool TryGetValue(TKey key, out TValue value)
        {
            if (_cache.TryGetValue(key, out var entry))
            {
                _cache[key] = (entry.value, _timeProvider());
                value = entry.value;
                return true;
            }
            value = default;
            return false;
        }

        /// <summary>
        /// Adding a new key to a full cache evicts the least recently used entry.
        /// </summary>
        public void Set(TKey key, TValue value)
        {
            if (_cache.Count >= _maxCapacity && !_cache.ContainsKey(key))
            {
                EvictOldest();
            }
            _cache[key] = (value, _timeProvider());
        }

        private void EvictOldest()
        {
            if (_cache.Count == 0)
                return;

            var oldest = _cache.First();
            foreach (var kvp in _cache)
            {
                if (kvp.Value.accessTime < oldest.Value.accessTime)
                {
                    oldest = kvp;
                }
            }
            _cache.Remove(oldest.Key);
        }
    }
}
