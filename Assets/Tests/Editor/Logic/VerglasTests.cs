using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The ice on the slabs (CragSlabArt): between the rims, from 11 to 17 m down and nowhere else, just where the cap has a hole for it, with bare stone under it.
    /// How it is ridden is the Play Mode VerglasTests'.
    /// </summary>
    [TestFixture]
    public class VerglasTests
    {
        private static IEnumerable<(Crag Crag, RockFaceArt.Built Built, CragDeck Deck, CliffScene Scene)> Slabs(bool light = false)
        {
            int found = 0;
            foreach (int seed in new[] { 42, 7, 3 })
            {
                var scene = new CliffScene(seed);
                var all = new List<Crag>();
                CragLayout.InRect(seed, scene.Settings, -700, 0, 700, 9000, all);
                int each = 6;
                foreach (Crag c in all)
                {
                    if (c.Style != CragStyle.Slab || each-- <= 0) continue;
                    found++;
                    yield return (c, CragArt.Build("slab", in c, c.X, c.Z, scene.Snow, light), CragDeck.For(in c, scene.Snow), scene);
                }
            }
            Assert.Greater(found, 5);
        }

        [Test]
        public void TheIce_FillsTheHoleInTheCap_AndLiesNoHigherAndNoLower()
        {
            foreach (var (c, built, deck, _) in Slabs())
            {
                Assert.Greater(built.Ice.Count, 0);
                for (double u = 1; u < deck.End - 0.5; u += 0.37)
                {
                    for (double share = -0.96; share <= 0.96; share += 0.16)
                    {
                        double middle = 0.5 * (deck.Left(u) + deck.Right(u)), a = middle + share * 0.5 * (deck.Right(u) - deck.Left(u));
                        double cap = CliffScene.Top(built.Cap, a, u), ice = CliffScene.Top(built.Ice, a, u), within = Math.Min(a - deck.Left(u), deck.Right(u) - a) - Rim;
                        bool icy = u > CragSlabArt.IceFrom && u < CragSlabArt.IceTo && within > 0;
                        if (Math.Abs(within) < 0.2 || Math.Abs(u - CragSlabArt.IceFrom) < 0.05 || Math.Abs(u - CragSlabArt.IceTo) < 0.05) continue;
                        Assert.That(double.IsNaN(ice), Is.EqualTo(!icy), $"{a:F1} across, {u:F1} m down");
                        Assert.That(double.IsNaN(cap), Is.EqualTo(icy), $"{a:F1} across, {u:F1} m down: one or the other, never a hole");
                        Assert.That(icy ? ice : cap, Is.EqualTo(deck.At(0, a, u)).Within(0.12), "just where the deck is");
                    }
                }
                Assert.Less(CragSlabArt.IceTo, deck.End - 9, "it ends before the takeoff begins");
            }
        }

        // The bare edge of a deck (CragDeckArt.Rim)
        private const double Rim = 0.75;

        [Test]
        public void UnderIt_IsBareStone_WithAClearSheetOver_OrWetStoneOnLightSettings()
        {
            foreach (bool light in new[] { false, true })
            {
                foreach (var (c, built, deck, _) in Slabs(light))
                {
                    ArtPart ice = built.Model.Parts.Find(p => p.Name == CragSlabArt.IcePart), snow = built.Model.Parts.Find(p => p.Name == GroundScatter.SnowPart), stone = built.Model.Parts[0];
                    Assert.IsNotNull(ice);
                    Assert.That(ice.TriangleCount, Is.InRange(4, 60));
                    double middle = 0.5 * (CragSlabArt.IceFrom + CragSlabArt.IceTo);
                    foreach (double a in new[] { -2.0, 0.0, 2.0 })
                    {
                        double deckY = deck.At(0, a, middle), sheet = CliffScene.Top(ice.Vertices, a, middle);
                        Assert.That(CliffScene.Top(snow.Vertices, a, middle), Is.NaN.Or.LessThan(deckY - 0.5), "no snow on it");
                        if (light)
                        {
                            Assert.That(sheet, Is.EqualTo(deckY).Within(0.05));
                            continue;
                        }
                        Assert.That(sheet - deckY, Is.InRange(0.05, 0.12), "far enough over the stone not to flicker with it");
                        Assert.That(CliffScene.Top(stone.Vertices, a, middle), Is.EqualTo(deckY).Within(0.05), "the stone shows through it");
                    }

                    // It never lies over the rims, or past where nothing holds
                    foreach (Vec3 v in ice.Vertices)
                    {
                        Assert.That(v.Z, Is.InRange(CragSlabArt.IceFrom - 0.01, CragSlabArt.IceTo + 0.01));
                        Assert.That((double)v.X, Is.InRange(deck.Left(v.Z) + Rim - 0.02, deck.Right(v.Z) - Rim + 0.02));
                    }
                }
            }
        }
    }
}
