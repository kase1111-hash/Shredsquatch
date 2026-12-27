using System;
using System.IO;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The mountain guide's pictures as they lie in the project: one for each word and none else, all of one size, and
    /// small, as every player downloads them. Shredsquatch > Take Guide Pictures takes them (GlossaryShots).
    /// </summary>
    [TestFixture]
    public class GlossaryPictureTests
    {
        private const int MostInAll = 2000 * 1000;

        private static string Folder()
        {
            string root = GameSources.Root();
            if (root == null) Assert.Ignore("the pictures are not beside the tests");
            return Path.Combine(root, "Assets", "Resources", GlossaryText.PictureFolder);
        }

        private static string FileOf(MountainTerm term) => Path.Combine(Folder(), term + GlossaryText.PictureEnding);

        [Test]
        public void EveryWord_HasItsPicture()
        {
            foreach (GlossaryCard card in GlossaryText.Cards)
            {
                Assert.IsTrue(File.Exists(FileOf(card.Term)), card.Name + " has no picture: Shredsquatch > Take Guide Pictures");
                Assert.AreEqual(Path.GetFileNameWithoutExtension(FileOf(card.Term)), Path.GetFileName(GlossaryText.PictureOf(card.Term)), "it is loaded by its name");
            }
        }

        [Test]
        public void Pictures_AreJpgsOfTheRightSize()
        {
            foreach (GlossaryCard card in GlossaryText.Cards)
            {
                if (!File.Exists(FileOf(card.Term))) continue;      // EveryWord_HasItsPicture's
                PictureInfo info = PictureFile.Inspect(File.ReadAllBytes(FileOf(card.Term)));
                Assert.AreEqual(PictureKind.Jpeg, info.Kind, card.Name);
                Assert.AreEqual(GlossaryText.PictureWidth, info.Width, card.Name);
                Assert.AreEqual(GlossaryText.PictureHeight, info.Height, card.Name);
                Assert.AreEqual(1, info.Orientation, card.Name + " is the right way up");
            }
        }

        [Test]
        public void Pictures_AreSmall()
        {
            long all = 0;
            foreach (GlossaryCard card in GlossaryText.Cards)
            {
                if (!File.Exists(FileOf(card.Term))) continue;
                long size = new FileInfo(FileOf(card.Term)).Length;
                Assert.LessOrEqual(size, GlossaryText.MaxPictureBytes, card.Name);
                all += size;
            }
            Assert.LessOrEqual(all, MostInAll);
        }

        [Test]
        public void NoPicture_WithoutAWord()
        {
            if (!Directory.Exists(Folder())) return;
            foreach (string file in Directory.GetFiles(Folder()))
            {
                string name = Path.GetFileName(file);
                if (name.EndsWith(".meta", StringComparison.Ordinal)) name = name.Substring(0, name.Length - ".meta".Length);
                Assert.IsTrue(name.EndsWith(GlossaryText.PictureEnding, StringComparison.Ordinal), file);
                string term = name.Substring(0, name.Length - GlossaryText.PictureEnding.Length);
                Assert.IsTrue(Enum.IsDefined(typeof(MountainTerm), term), file + " is no word's");
            }
        }
    }
}
