using System;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The boots: a pair, on their soles, with a shaft that goes over every outfit's trousers.</summary>
    [TestFixture]
    public class BootArtTests
    {
        [Test]
        public void Boots_AreSoundAllRound()
        {
            ArtProbe.AssertSound(BootArt.Build(true));
            ArtProbe.AssertSound(BootArt.Build(false));
            ArtProbe.AssertSound(BootArt.BuildPair());
            ArtProbe.AssertSound(BootArt.BuildShaft(1f));
            ArtProbe.AssertSound(BootArt.BuildShaft(1.3f));
        }

        [Test]
        public void TheRightBoot_MirrorsTheLeft()
        {
            Assert.IsTrue(BootArt.Build(true).Bounds(out Vec3 leftMin, out Vec3 leftMax));
            Assert.IsTrue(BootArt.Build(false).Bounds(out Vec3 rightMin, out Vec3 rightMax));
            Assert.AreEqual(leftMin.X, -rightMax.X, 1e-4f);
            Assert.AreEqual(leftMax.X, -rightMin.X, 1e-4f);
            Assert.AreEqual(leftMin.Z, rightMin.Z, 1e-4f);
            Assert.AreEqual(leftMax.Y, rightMax.Y, 1e-4f);
            Assert.AreEqual(BootArt.Build(true).TriangleCount, BootArt.Build(false).TriangleCount);
        }

        [Test]
        public void ABoot_StandsOnItsSole_AndIsTheSizeOfAFoot()
        {
            Assert.IsTrue(BootArt.Build(true).Bounds(out Vec3 min, out Vec3 max));
            Assert.AreEqual(BootArt.SoleY, min.Y, 0.001f);
            Assert.That(max.Z - min.Z, Is.InRange(0.27f, 0.32f), "long");
            Assert.That(max.X - min.X, Is.InRange(0.11f, 0.14f), "wide");

            // The sole is flat: its lowest points reach from heel to toe
            float back = float.MaxValue, front = float.MinValue;
            foreach (Vec3 v in ArtProbe.Part(BootArt.Build(true), "BootTrim").Vertices)
            {
                if (v.Y > min.Y + 0.0005f) continue;
                back = Math.Min(back, v.Z);
                front = Math.Max(front, v.Z);
            }
            Assert.Greater(front - back, 0.25f);
        }

        [Test]
        public void ThePair_IsBothBoots_InTheirBindings()
        {
            ArtModel pair = BootArt.BuildPair();
            Assert.AreEqual(2 * BootArt.Build(true).TriangleCount, pair.TriangleCount);
            Assert.IsTrue(pair.Bounds(out Vec3 min, out Vec3 max));
            Assert.AreEqual(BoardArt.HalfThickness + BindingArt.PlateThickness, min.Y, 0.001f, "on the plate");
            Assert.AreEqual(-min.Z, max.Z, 0.001f, "one either side of the middle");
            Assert.Greater(max.X, 0.1f, "the toes point at the toe edge");
        }

        [TestCase(RiderLook.Classic)]
        [TestCase(RiderLook.SpikyMerc)]
        [TestCase(RiderLook.SnowBunny)]
        [TestCase(RiderLook.LostHiker)]
        [TestCase(RiderLook.NeonRad)]
        [TestCase(RiderLook.YuleGrump)]
        [TestCase(RiderLook.Scrooge)]
        public void TheShaft_GoesOverTheTrousers(RiderLook look)
        {
            float girth = RiderGearArt.Outfit(look, ArtColor.Black, ArtColor.Black).Girth(RiderSlot.Shin);
            ArtModel shaft = BootArt.BuildShaft(girth);
            Assert.IsTrue(shaft.Bounds(out Vec3 min, out _));

            ArtPart boot = ArtProbe.Part(shaft, "Boot");
            int seen = 0;
            foreach (Vec3 v in RiderBodyArt.Build(RiderBodyPiece.Shin).Vertices)
            {
                if (v.Y < min.Y + 0.02f || v.Y > RiderProportions.ShinLength - 0.03f) continue;
                float leg = MathF.Sqrt(v.X * v.X + v.Z * v.Z) * girth, around = float.MaxValue;
                foreach (Vec3 s in boot.Vertices)
                {
                    float r = MathF.Sqrt(s.X * s.X + s.Z * s.Z);
                    if (MathF.Abs(s.Y - v.Y) < 0.04f && r > 0.045f) around = MathF.Min(around, r);
                }
                Assert.Less(leg, around + 0.001f, "the trousers come through at " + v.Y);
                seen++;
            }
            Assert.Greater(seen, 0);
        }

        [Test]
        public void AnOutfitsPlainerShins_ShareOneShaft()
        {
            Assert.IsTrue(BootArt.BuildShaft(1f).Bounds(out _, out Vec3 plain));
            Assert.IsTrue(BootArt.BuildShaft(0.9f).Bounds(out _, out Vec3 thin));
            Assert.AreEqual(plain.X, thin.X, 1e-4f, "never narrower than the boot it belongs to");
        }
    }
}
