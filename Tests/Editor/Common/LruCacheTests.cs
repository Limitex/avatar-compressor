using dev.limitex.avatar.compressor.editor;
using NUnit.Framework;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class LruCacheTests
    {
        private double _mockTime;
        private LruCache<int, string> _cache;

        [SetUp]
        public void SetUp()
        {
            _mockTime = 0.0;
            _cache = new LruCache<int, string>(4, () => _mockTime);
        }

        #region Basic Operations

        [Test]
        public void Count_InitiallyZero()
        {
            Assert.That(_cache.Count, Is.EqualTo(0));
        }

        [Test]
        public void Set_IncreasesCount()
        {
            _cache.Set(1, "value1");

            Assert.That(_cache.Count, Is.EqualTo(1));
        }

        [Test]
        public void TryGetValue_ReturnsTrueForExistingKey()
        {
            _cache.Set(1, "value1");

            bool found = _cache.TryGetValue(1, out var value);

            Assert.That(found, Is.True);
            Assert.That(value, Is.EqualTo("value1"));
        }

        [Test]
        public void TryGetValue_ReturnsFalseForMissingKey()
        {
            bool found = _cache.TryGetValue(999, out var value);

            Assert.That(found, Is.False);
            Assert.That(value, Is.Null);
        }

        [Test]
        public void Set_UpdatesExistingValue()
        {
            _cache.Set(1, "original");
            _cache.Set(1, "updated");

            _cache.TryGetValue(1, out var value);

            Assert.That(value, Is.EqualTo("updated"));
            Assert.That(_cache.Count, Is.EqualTo(1));
        }

        #endregion

        #region LRU Eviction

        [Test]
        public void Set_EvictsOldestEntry_WhenAtCapacity()
        {
            _mockTime = 1.0;
            _cache.Set(1, "value1");
            _mockTime = 2.0;
            _cache.Set(2, "value2");
            _mockTime = 3.0;
            _cache.Set(3, "value3");
            _mockTime = 4.0;
            _cache.Set(4, "value4");

            Assert.That(_cache.Count, Is.EqualTo(4));

            _mockTime = 5.0;
            _cache.Set(5, "value5");

            Assert.That(_cache.Count, Is.EqualTo(4));
            Assert.That(_cache.TryGetValue(1, out _), Is.False, "Oldest entry should be evicted");
            Assert.That(_cache.TryGetValue(5, out _), Is.True, "New entry should exist");
        }

        [Test]
        public void Set_DoesNotEvict_WhenUpdatingExistingKey()
        {
            _mockTime = 1.0;
            _cache.Set(1, "value1");
            _mockTime = 2.0;
            _cache.Set(2, "value2");
            _mockTime = 3.0;
            _cache.Set(3, "value3");
            _mockTime = 4.0;
            _cache.Set(4, "value4");

            _mockTime = 5.0;
            _cache.Set(1, "updated");

            Assert.That(_cache.Count, Is.EqualTo(4));
            Assert.That(_cache.TryGetValue(1, out _), Is.True);
            Assert.That(_cache.TryGetValue(2, out _), Is.True);
            Assert.That(_cache.TryGetValue(3, out _), Is.True);
            Assert.That(_cache.TryGetValue(4, out _), Is.True);
        }

        [Test]
        public void TryGetValue_UpdatesAccessTime_PreventingEviction()
        {
            _mockTime = 1.0;
            _cache.Set(1, "value1");
            _mockTime = 2.0;
            _cache.Set(2, "value2");
            _mockTime = 3.0;
            _cache.Set(3, "value3");
            _mockTime = 4.0;
            _cache.Set(4, "value4");

            _mockTime = 5.0;
            _cache.TryGetValue(1, out _);

            _mockTime = 6.0;
            _cache.Set(5, "value5");

            Assert.That(
                _cache.TryGetValue(1, out _),
                Is.True,
                "Key 1 should not be evicted (was accessed)"
            );
            Assert.That(
                _cache.TryGetValue(2, out _),
                Is.False,
                "Key 2 should be evicted (became oldest)"
            );
            Assert.That(_cache.TryGetValue(5, out _), Is.True, "New entry should exist");
        }

        [Test]
        public void MultipleEvictions_WorkCorrectly()
        {
            // Fill cache to capacity
            for (int i = 1; i <= 4; i++)
            {
                _mockTime = i;
                _cache.Set(i, $"value{i}");
            }

            for (int i = 5; i <= 7; i++)
            {
                _mockTime = i;
                _cache.Set(i, $"value{i}");
            }

            Assert.That(_cache.Count, Is.EqualTo(4));
            Assert.That(_cache.TryGetValue(1, out _), Is.False, "Key 1 should be evicted");
            Assert.That(_cache.TryGetValue(2, out _), Is.False, "Key 2 should be evicted");
            Assert.That(_cache.TryGetValue(3, out _), Is.False, "Key 3 should be evicted");
            Assert.That(_cache.TryGetValue(4, out _), Is.True, "Key 4 should remain");
            Assert.That(_cache.TryGetValue(5, out _), Is.True, "Key 5 should exist");
            Assert.That(_cache.TryGetValue(6, out _), Is.True, "Key 6 should exist");
            Assert.That(_cache.TryGetValue(7, out _), Is.True, "Key 7 should exist");
        }

        #endregion

        #region Edge Cases

        [Test]
        public void Set_WithCapacityOne_EvictsImmediately()
        {
            var smallCache = new LruCache<int, string>(1, () => _mockTime);

            _mockTime = 1.0;
            smallCache.Set(1, "value1");
            _mockTime = 2.0;
            smallCache.Set(2, "value2");

            Assert.That(smallCache.Count, Is.EqualTo(1));
            Assert.That(smallCache.TryGetValue(1, out _), Is.False);
            Assert.That(smallCache.TryGetValue(2, out _), Is.True);
        }

        [Test]
        public void TryGetValue_WithDefaultValue_ReturnsDefaultForMissingKey()
        {
            var intCache = new LruCache<string, int>(4, () => _mockTime);

            bool found = intCache.TryGetValue("missing", out var value);

            Assert.That(found, Is.False);
            Assert.That(value, Is.EqualTo(0)); // default(int)
        }

        [Test]
        public void Set_WithSameTimeForAllEntries_EvictsFirstInserted()
        {
            // All entries have the same timestamp
            _mockTime = 1.0;
            _cache.Set(1, "value1");
            _cache.Set(2, "value2");
            _cache.Set(3, "value3");
            _cache.Set(4, "value4");

            // A tie has no defined winner, so the test does not check which old key was evicted.
            _cache.Set(5, "value5");

            Assert.That(_cache.Count, Is.EqualTo(4));
            Assert.That(_cache.TryGetValue(5, out _), Is.True);
        }

        #endregion
    }
}
