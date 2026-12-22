using dev.limitex.avatar.compressor.editor.texture;
using dev.limitex.avatar.compressor.editor.texture.ui;
using NUnit.Framework;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class PreviewSectionTests
    {
        [Test]
        public void GetEntryButtons_TextureToCompress_OffersFreezeOrSkip()
        {
            var data = new TexturePreviewData { IsProcessed = true, IsFrozen = false };

            var buttons = PreviewSection.GetEntryButtons(data);

            Assert.That(buttons, Is.EqualTo(PreviewSection.EntryButtons.FreezeOrSkip));
        }

        [Test]
        public void GetEntryButtons_FrozenTexture_OffersUnfreeze()
        {
            var data = new TexturePreviewData { IsProcessed = true, IsFrozen = true };

            var buttons = PreviewSection.GetEntryButtons(data);

            Assert.That(buttons, Is.EqualTo(PreviewSection.EntryButtons.Unfreeze));
        }

        [Test]
        public void GetEntryButtons_FrozenSkip_OffersUnfreeze()
        {
            var data = new TexturePreviewData
            {
                IsProcessed = false,
                SkipReason = SkipReason.FrozenSkip,
                IsFrozen = true,
            };

            var buttons = PreviewSection.GetEntryButtons(data);

            Assert.That(buttons, Is.EqualTo(PreviewSection.EntryButtons.Unfreeze));
        }

        [Test]
        public void GetEntryButtons_ExcludedTextureWithFrozenEntry_OffersNothing()
        {
            var data = new TexturePreviewData
            {
                IsProcessed = false,
                SkipReason = SkipReason.ExcludedTexture,
                IsFrozen = true,
            };

            var buttons = PreviewSection.GetEntryButtons(data);

            Assert.That(buttons, Is.EqualTo(PreviewSection.EntryButtons.None));
        }
    }
}
