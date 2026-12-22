using dev.limitex.avatar.compressor;
using NUnit.Framework;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class FrozenTextureSettingsTests
    {
        #region Constructor Tests

        [Test]
        public void DefaultConstructor_SetsDefaultValues()
        {
            var settings = new FrozenTextureSettings();

            Assert.IsNull(settings.TextureGuid);
            Assert.AreEqual(1, settings.Divisor);
            Assert.AreEqual(FrozenTextureFormat.Auto, settings.Format);
            Assert.IsFalse(settings.Skip);
        }

        [Test]
        public void GuidConstructor_SetsGuidAndDefaults()
        {
            var guid = "a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4";
            var settings = new FrozenTextureSettings(guid);

            Assert.AreEqual(guid, settings.TextureGuid);
            Assert.AreEqual(1, settings.Divisor);
            Assert.AreEqual(FrozenTextureFormat.Auto, settings.Format);
            Assert.IsFalse(settings.Skip);
        }

        [Test]
        public void FullConstructor_SetsAllValues()
        {
            var guid = "a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4";
            var settings = new FrozenTextureSettings(guid, 4, FrozenTextureFormat.BC7, true);

            Assert.AreEqual(guid, settings.TextureGuid);
            Assert.AreEqual(4, settings.Divisor);
            Assert.AreEqual(FrozenTextureFormat.BC7, settings.Format);
            Assert.IsTrue(settings.Skip);
        }

        #endregion
    }

    [TestFixture]
    internal class FrozenTextureFormatTests
    {
        #region Enum Value Tests

        // Unity stores the format of a frozen texture as its integer value in scenes and prefabs,
        // so changing a value would silently switch the format of existing frozen entries.
        [Test]
        public void FrozenTextureFormat_SerializedValues_StayStable()
        {
            Assert.AreEqual(0, (int)FrozenTextureFormat.Auto);
            Assert.AreEqual(1, (int)FrozenTextureFormat.DXT1);
            Assert.AreEqual(2, (int)FrozenTextureFormat.DXT5);
            Assert.AreEqual(3, (int)FrozenTextureFormat.BC5);
            Assert.AreEqual(4, (int)FrozenTextureFormat.BC7);
            Assert.AreEqual(5, (int)FrozenTextureFormat.ASTC_4x4);
            Assert.AreEqual(6, (int)FrozenTextureFormat.ASTC_6x6);
            Assert.AreEqual(7, (int)FrozenTextureFormat.ASTC_8x8);
        }

        #endregion
    }
}
