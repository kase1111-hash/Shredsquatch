using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The painted board faces: the size asked for, solid, the same every time, and each its own.</summary>
    [TestFixture]
    public class BoardGraphicsTests
    {
        private const int W = 64, H = 320;

        private static List<byte[]> Faces()
        {
            var faces = new List<byte[]>();
            for (int i = 0; i < Gear.Tops.Length; i++) faces.Add(BoardGraphics.PaintTop((BoardTop)i, W, H));
            for (int i = 0; i < Gear.Bases.Length; i++) faces.Add(BoardGraphics.PaintBase((BoardBase)i, W, H));
            return faces;
        }

        [Test]
        public void Faces_AreSolidAndOfTheSizeAskedFor()
        {
            foreach (byte[] face in Faces())
            {
                Assert.AreEqual(W * H * 4, face.Length);
                for (int i = 3; i < face.Length; i += 4) Assert.AreEqual(255, face[i]);
            }
        }

        [Test]
        public void Faces_AreTheSameEveryTime()
        {
            List<byte[]> first = Faces(), second = Faces();
            for (int i = 0; i < first.Count; i++) CollectionAssert.AreEqual(first[i], second[i]);
        }

        [Test]
        public void NoTwoFaces_LookAlike()
        {
            List<byte[]> faces = Faces();
            for (int a = 0; a < faces.Count; a++)
            {
                for (int b = a + 1; b < faces.Count; b++)
                {
                    double apart = 0;
                    for (int i = 0; i < faces[a].Length; i++) apart += Math.Abs(faces[a][i] - faces[b][i]);
                    Assert.Greater(apart / (W * H * 3), 6.0, "faces " + a + " and " + b);
                }
            }
        }

        [Test]
        public void Picture_IsPaintedAsAlibi()
        {
            CollectionAssert.AreEqual(BoardGraphics.PaintTop(BoardTop.Alibi, W, H), BoardGraphics.PaintTop(BoardTop.Picture, W, H));
            CollectionAssert.AreEqual(BoardGraphics.PaintBase(BoardBase.Alibi, W, H), BoardGraphics.PaintBase((BoardBase)77, W, H));
        }
    }
}
