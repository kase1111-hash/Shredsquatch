using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Shredsquatch.Npc;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The snapshots of the credits' cast: everybody rides in from outside the picture and freezes whole in
    /// the middle of it, and the textures of cards that have gone by are used again and go with the stage.
    /// </summary>
    [TestFixture]
    public class CreditsCastStageTests
    {
        private CastStage _stage;
        private Texture2D _read;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _stage = new GameObject("CastStage").AddComponent<CastStage>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_stage != null) Object.Destroy(_stage.gameObject);
            if (_read != null) Object.Destroy(_read);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Everybody_RidesIn_AndFreezesWholeInThePicture()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Nothing is drawn here");

            var wrong = new System.Text.StringBuilder();
            for (int i = 0; i < CreditsCast.Count; i++)
            {
                string who = CreditsCast.Get(i).Name;
                yield return Drawn(i, -CreditsCast.EnterSeconds);
                Seen(i, out float early, out _);
                yield return Drawn(i, 0f);
                Seen(i, out float share, out int edge);
                if (early > 0.02f) wrong.AppendLine($"{who} is in the picture before riding in: {early:P1}");
                if (share < 0.06f || share > 0.6f) wrong.AppendLine($"{who} takes {share:P1} of the picture");
                if (edge > 0) wrong.AppendLine($"{who} is cut off: {edge} pixels at the edge");
                _stage.LetGo(i);
            }
            Assert.IsEmpty(wrong.ToString());
        }

        [UnityTest]
        public IEnumerator Textures_AreUsedAgain_AndGoWithTheStage()
        {
            _stage.Draw(0, 0f);
            Assert.IsTrue(_stage.IsDrawing);
            Texture first = _stage.PictureOf(0);
            Assert.IsNotNull(first);
            yield return null;
            _stage.Rest();
            Assert.IsFalse(_stage.IsDrawing);

            _stage.Draw(1, -1f);
            Texture second = _stage.PictureOf(1);
            Assert.AreNotSame(first, second, "both are on the screen");
            _stage.LetGo(0);
            Assert.IsNull(_stage.PictureOf(0));
            _stage.Draw(2, 0f);
            Assert.AreSame(first, _stage.PictureOf(2));
            yield return null;

            Object.Destroy(_stage.gameObject);
            yield return null;
            Assert.IsTrue(first == null, "destroyed");
            Assert.IsTrue(second == null, "destroyed");
        }

        // Two frames: the camera draws after the first of them has yielded
        private IEnumerator Drawn(int index, float seconds)
        {
            for (int i = 0; i < 2; i++)
            {
                _stage.Draw(index, seconds);
                yield return null;
            }
            _stage.Rest();
        }

        /// <summary>How much of the picture is somebody, and how many pixels at its edge are.</summary>
        private void Seen(int index, out float share, out int edge)
        {
            var picture = (RenderTexture)_stage.PictureOf(index);
            int size = picture.width;
            if (_read == null) _read = new Texture2D(size, size, TextureFormat.RGBA32, false);
            RenderTexture.active = picture;
            _read.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
            RenderTexture.active = null;
            Color32[] pixels = _read.GetPixels32();
            int seen = 0;
            edge = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a < 128) continue;
                seen++;
                int x = i % size, y = i / size;
                if (x < 2 || y < 2 || x >= size - 2 || y >= size - 2) edge++;
            }
            share = seen / (float)pixels.Length;
        }
    }
}
