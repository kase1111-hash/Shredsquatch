using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The grey dot on the wall of the glacier's tunnels and the name it lights: where a rider on the bank reaches it and one on
    /// the floor does not, and where the name hangs, clear of the roof, the holes and a rider's head.
    /// </summary>
    [TestFixture]
    public class SnowTunnelDotTests
    {
        private static IEnumerable<SnowTunnel> Tunnels(SnowTunnelPlace place)
        {
            for (int seed = 1; seed <= 12; seed++)
                for (int cycle = 0; cycle < 2; cycle++)
                    for (int line = -8; line <= 8; line++)
                        if (SnowTunnelLayout.TryGet(seed * 7919, place, cycle, line, out SnowTunnel t)) yield return t;
        }

        private static bool Dot(in SnowTunnel t, out SnowTunnelDot dot) => SnowTunnelDot.TryGet(in t, SnowTunnelArt.LampFirst, SnowTunnelArt.LampEvery, out dot);

        [Test]
        public void EveryGlacierTunnelHasOne_AndNoOther()
        {
            int seen = 0;
            foreach (SnowTunnel t in Tunnels(SnowTunnelPlace.Glacier))
            {
                seen++;
                Assert.IsTrue(Dot(in t, out SnowTunnelDot dot));
                Assert.That(dot.Z, Is.InRange(t.StartZ + 40, t.EndZ - 80));
                Assert.That(dot.NameZ - dot.Z, Is.InRange(SnowTunnelDot.Ahead, 100), "soon after the touch");
                Assert.Less(dot.NameZ, t.EndZ - 20);
                t.NearestHole(dot.NameZ, out double away);
                Assert.Greater(away, SnowTunnel.HoleLong + 5, "under a whole roof");
                Assert.IsTrue(Dot(in t, out SnowTunnelDot again));
                Assert.AreEqual(dot.Z, again.Z);
                Assert.AreEqual(dot.Side, again.Side);
            }
            Assert.Greater(seen, 40);
            foreach (SnowTunnel t in Tunnels(SnowTunnelPlace.TreeLine)) Assert.IsFalse(Dot(in t, out _));
            foreach (SnowTunnel t in Tunnels(SnowTunnelPlace.Ridge)) Assert.IsFalse(Dot(in t, out _));
        }

        [Test]
        public void ItIsReachedFromTheBank_NotFromTheFloor()
        {
            const double Body = 0.8;    // SnowTunnelDotSpot: the middle of a rider over the snow
            foreach (SnowTunnel t in Tunnels(SnowTunnelPlace.Glacier))
            {
                Dot(in t, out SnowTunnelDot dot);
                Vec3 at = SnowTunnelArt.OnWall(in t, dot.Z, dot.Side, SnowTunnelDot.Along, 0.02, t.CentreX(dot.Z), dot.Z, (x, z) => 0);
                Assert.AreEqual(dot.Side == 1, at.X > 0f);
                Assert.That(at.Y, Is.InRange(1.2f, 2.4f));
                bool From(double u) => SnowTunnelDot.Touches((float)u, (float)(t.Shape.BankRise(u) + Body), -3f, (float)u, (float)(t.Shape.BankRise(u) + Body), 4f, at.X, at.Y, at.Z);
                double side = dot.Side == 1 ? 1 : -1;
                Assert.IsTrue(From(side * (t.Shape.BankU - 0.3)), "along the top of the bank");
                Assert.IsTrue(From(side * (t.Shape.BankU - 1.2)), "a little under it");
                Assert.IsFalse(From(side * t.Shape.Flat), "from the edge of the floor");
                Assert.IsFalse(From(-side * (t.Shape.BankU - 0.3)), "from the other side");
            }
        }

        [Test]
        public void ATouch_IsNotMissedBetweenTwoFrames()
        {
            Assert.IsTrue(SnowTunnelDot.Touches(1f, 0f, -20f, 1f, 0f, 20f, 0f, 0f, 0f));
            Assert.IsFalse(SnowTunnelDot.Touches(1f, 0f, -20f, 1f, 0f, -10f, 0f, 0f, 0f), "not there yet");
            Assert.IsFalse(SnowTunnelDot.Touches(3f, 0f, -20f, 3f, 0f, 20f, 0f, 0f, 0f), "too far off");
            Assert.IsTrue(SnowTunnelDot.Touches(0.5f, 0f, 0f, 0.5f, 0f, 0f, 0f, 0f, 0f), "standing at it");
        }

        [Test]
        public void TheName_HangsUnderTheVault_OverARidersHead()
        {
            ArtModel name = SnowTunnelNameArt.Name();
            Assert.AreEqual(1, name.Parts.Count);
            Assert.That(name.TriangleCount, Is.InRange(300, 2500));
            SnowTunnelShape shape = SnowTunnelShape.Of(SnowTunnelPlace.Glacier);
            foreach (Vec3 v in name.Parts[0].Vertices)
            {
                Assert.Greater(v.Y, 2.8f, "over a rider's head");
                Assert.Less(v.Y, shape.RoofAt(v.X) - 0.15, "under the vault at " + v.X);
                Assert.Less(Math.Abs(v.Z), 0.1f);
            }
            foreach (char letter in SnowTunnelDot.First + SnowTunnelDot.Last) Assert.IsTrue(SnowLetters.TryGet(letter, out _), "no letter " + letter);

            for (float t = 0f; t < 6f; t += 0.05f)
            {
                ArtColor glow = SnowTunnelNameArt.Glow(t);
                Assert.That(glow.R, Is.InRange(0f, 1f));
                Assert.Greater(glow.R + glow.G + glow.B, 1.2f, "never dark");
            }
            ArtPart dot = SnowTunnelNameArt.Dot().Parts[0];
            Assert.AreEqual(dot.Color.R, dot.Color.G);
            Assert.AreEqual(dot.Color.G, dot.Color.B);
        }
    }
}
