using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Throwing;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The snowball, the toy pellet, the splats and the dazed stars: sound geometry, cheap enough
    /// to pool, the right size for their hits, and the soldier's own plastic on his pellets.
    /// </summary>
    [TestFixture]
    public class ThrowArtTests
    {
        private static ArtColor Plastic(ToyColor color)
        {
            CosmeticColor plastic = Cosmetics.Toy(color).Plastic;
            return new ArtColor(plastic.R, plastic.G, plastic.B);
        }

        private static IEnumerable<ArtModel> AllModels()
        {
            yield return ProjectileArt.Snowball();
            yield return ProjectileArt.SnowPuff();
            yield return ProjectileArt.DizzyStars();
            yield return ProjectileArt.Banana();
            yield return ProjectileArt.HeldBanana();
            yield return ProjectileArt.BananaSplat();
            foreach (ToyColor color in Enum.GetValues(typeof(ToyColor)))
            {
                yield return ProjectileArt.Pellet(Plastic(color));
                yield return ProjectileArt.PlasticTick(Plastic(color));
            }
        }

        [Test]
        public void EveryModel_IsSoundGeometry_InOnePart()
        {
            foreach (ArtModel model in AllModels())
            {
                Assert.Greater(model.TriangleCount, 0, model.Name);
                Assert.LessOrEqual(model.TriangleCount, 200, model.Name + " is pooled by the dozen");
                Assert.AreEqual(1, model.Parts.Count, model.Name + ": one draw call each");

                foreach (ArtPart part in model.Parts)
                {
                    string where = model.Name + "/" + part.Name;
                    Assert.AreEqual(0, part.Vertices.Count % 3, where);
                    Assert.AreEqual(part.Vertices.Count, part.Normals.Count, where);

                    for (int i = 0; i < part.Vertices.Count; i += 3)
                    {
                        Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                        Vec3 n = part.Normals[i];
                        Assert.IsFalse(float.IsNaN(a.X + a.Y + a.Z + b.X + b.Y + b.Z + c.X + c.Y + c.Z), where);
                        Assert.AreEqual(1f, n.Length, 0.001f, where + " normal length");

                        Vec3 face = Vec3.Cross(b - a, c - a);
                        Assert.Greater(face.Length, 0f, where + " has a degenerate triangle");
                        Assert.Greater(Vec3.Dot(face.Normalized(), n), 0.999f, where + " winding");
                    }

                    Assert.That(part.Smoothness, Is.InRange(0f, 1f), where);
                    Assert.AreEqual(0f, part.Metallic, where + ": snow and toy plastic are not metal");

                    // Glow keeps them readable at night, but a bulb's worth at most
                    Assert.LessOrEqual(Math.Max(part.Emission.R, Math.Max(part.Emission.G, part.Emission.B)), 1f, where);
                    Assert.IsFalse(part.Emission.IsBlack, where + " glows a little in the dark");
                }
            }
        }

        [Test]
        public void TheSnowball_FillsItsHitRadius()
        {
            ArtModel snowball = ProjectileArt.Snowball();
            Assert.IsTrue(snowball.Bounds(out Vec3 min, out Vec3 max));

            float reach = 0f;
            foreach (Vec3 v in snowball.Parts[0].Vertices) reach = Math.Max(reach, v.Length);
            Assert.LessOrEqual(reach, ThrowTuning.SnowballRadius * 1.15f, "no lump sticks out much past where hits are measured");
            Assert.GreaterOrEqual(max.X - min.X, 1.6f * ProjectileArt.SnowballRadius, "big enough to follow with the eye");
            Assert.AreEqual(0f, (min.Y + max.Y) * 0.5f, 0.03f, "centred where the throw is");
        }

        [Test]
        public void Pellets_AreTheSoldiersOwnPlastic_AndPointTheWayTheyFly()
        {
            foreach (ToyColor color in Enum.GetValues(typeof(ToyColor)))
            {
                ArtColor plastic = Plastic(color);
                ArtModel pellet = ProjectileArt.Pellet(plastic);
                ArtPart part = pellet.Parts[0];

                Assert.AreEqual(plastic.R, part.Color.R, 1e-6f, color.ToString());
                Assert.AreEqual(plastic.G, part.Color.G, 1e-6f, color.ToString());
                Assert.AreEqual(plastic.B, part.Color.B, 1e-6f, color.ToString());
                Assert.That(part.Smoothness, Is.InRange(0.5f, 0.65f), "toy plastic sheen");

                // A faint glow in its own colour, like a tracer
                Assert.AreEqual(plastic.R * 0.2f, part.Emission.R, 1e-5f);
                Assert.AreEqual(plastic.B * 0.2f, part.Emission.B, 1e-5f);

                Assert.IsTrue(pellet.Bounds(out Vec3 min, out Vec3 max));
                Assert.Greater(max.Z, -min.Z, "the nose leads");
                Assert.Less(max.Z - min.Z, 0.2f, "a pellet, not a rocket");
                Assert.LessOrEqual(max.X - min.X, 2f * ThrowTuning.PelletRadius, "inside its hit radius");
                Assert.AreEqual(0f, min.X + max.X, 1e-4f, "round about its line of flight");
                Assert.AreEqual(0f, min.Y + max.Y, 1e-4f);
            }
        }

        [Test]
        public void Splats_SitOnTheSurfaceTheyHit_AndSpreadOverIt()
        {
            foreach (ArtModel splat in new[] { ProjectileArt.SnowPuff(), ProjectileArt.BananaSplat(), ProjectileArt.PlasticTick(Plastic(ToyColor.Tan)) })
            {
                Assert.IsTrue(splat.Bounds(out Vec3 min, out Vec3 max));
                Assert.GreaterOrEqual(min.Y, -0.05f, splat.Name + " barely sinks into what it hit");
                Assert.Greater(max.X - min.X, max.Y - min.Y, splat.Name + " spreads wider than it stands");
                Assert.Greater(max.Z - min.Z, max.Y - min.Y, splat.Name);
            }

            Assert.AreEqual(ProjectileArt.SnowPart, ProjectileArt.SnowPuff().Parts[0].Name);

            ArtColor red = Plastic(ToyColor.Red);
            ArtPart tick = ProjectileArt.PlasticTick(red).Parts[0];
            Assert.AreEqual(red.R, tick.Color.R, 1e-6f, "a pellet's tick is its own colour");
            Assert.Greater(tick.Emission.R, ProjectileArt.Pellet(red).Parts[0].Emission.R, "and flashes brighter than the pellet");
        }

        [Test]
        public void DizzyStars_CircleTheMiddle_Level_AndGlow()
        {
            ArtModel stars = ProjectileArt.DizzyStars();
            ArtPart part = stars.Parts[0];
            Assert.AreEqual(ProjectileArt.StarsPart, part.Name);
            Assert.Greater(part.Emission.R + part.Emission.G, 1f, "bright gold, even at night");

            float nearest = float.MaxValue, furthest = 0f, lowest = float.MaxValue, highest = float.MinValue;
            foreach (Vec3 v in part.Vertices)
            {
                float across = MathF.Sqrt(v.X * v.X + v.Z * v.Z);
                nearest = Math.Min(nearest, across);
                furthest = Math.Max(furthest, across);
                lowest = Math.Min(lowest, v.Y);
                highest = Math.Max(highest, v.Y);
            }

            Assert.Greater(nearest, ProjectileArt.StarRingRadius - 0.15f, "a ring: nothing in the middle where the head is");
            Assert.Less(furthest, ProjectileArt.StarRingRadius + 0.15f);
            Assert.Greater(lowest, -0.2f, "the ring lies level");
            Assert.Less(highest, 0.2f);
        }

        [Test]
        public void TheBanana_IsLongAndBent_WithBrownEnds()
        {
            foreach (ArtModel banana in new[] { ProjectileArt.Banana(), ProjectileArt.HeldBanana() })
            {
                ArtPart skin = banana.Parts[0];
                Assert.AreEqual(skin.Vertices.Count, skin.Uvs.Count, banana.Name + ": every corner has its place on the strip");
                Assert.Greater(skin.Color.R, 0.9f);
                Assert.Greater(skin.Color.G, 0.6f);
                Assert.Less(skin.Color.B, 0.3f, "yellow");

                // Both ends of the strip are on it, and the strip's ends are on its ends
                float least = 1f, most = 0f;
                foreach (Vec2 uv in skin.Uvs)
                {
                    least = Math.Min(least, uv.X);
                    most = Math.Max(most, uv.X);
                }
                Assert.AreEqual(0f, least, 1e-4f);
                Assert.AreEqual(1f, most, 1e-4f);
            }

            // The held one is across the palm, not up the hand or through it
            Assert.IsTrue(ProjectileArt.HeldBanana().Bounds(out Vec3 low, out Vec3 high));
            Assert.Greater(high.X - low.X, 2f * (high.Y - low.Y), "an end out at either side of the hand");
            Assert.Greater(high.X - low.X, 2f * (high.Z - low.Z));
            Assert.Less(low.X, -0.07f);
            Assert.Greater(high.X, 0.07f);
            Assert.Less(high.Z, 0.005f, "all of it on the palm's side");

            ArtModel flying = ProjectileArt.Banana();
            Assert.IsTrue(flying.Bounds(out Vec3 min, out Vec3 max));
            Assert.Greater(max.Z - min.Z, 2.2f * (max.X - min.X), "long along the way it leaves");
            Assert.Greater(max.X - min.X, 1.3f * (max.Y - min.Y), "and bent to one side");
            Assert.That(max.Z - min.Z, Is.InRange(0.25f, 0.4f));
            Assert.AreEqual(0f, (min.Z + max.Z) * 0.5f, 0.02f, "it tumbles about its middle");

            for (int i = 0; i < ProjectileArt.BananaShades; i++)
            {
                ArtColor shade = ProjectileArt.BananaShade(i);
                float at = (i + 0.5f) / ProjectileArt.BananaShades;
                Assert.That(Math.Max(shade.R, Math.Max(shade.G, shade.B)), Is.InRange(0f, 1f));
                if (at < 0.05f || at > 0.95f) Assert.Less(shade.R, 0.45f, "brown at " + at);
                if (at > 0.15f && at < 0.65f) Assert.AreEqual(1f, shade.G, 1e-4f, "plain yellow at " + at);
            }
        }

        [Test]
        public void Building_IsTheSameEveryTime()
        {
            ArtModel a = ProjectileArt.Snowball();
            ArtModel b = ProjectileArt.Snowball();
            Assert.AreEqual(a.TriangleCount, b.TriangleCount);
            for (int i = 0; i < a.Parts[0].Vertices.Count; i++)
            {
                Assert.AreEqual(a.Parts[0].Vertices[i].X, b.Parts[0].Vertices[i].X);
                Assert.AreEqual(a.Parts[0].Vertices[i].Y, b.Parts[0].Vertices[i].Y);
                Assert.AreEqual(a.Parts[0].Vertices[i].Z, b.Parts[0].Vertices[i].Z);
            }
        }
    }
}
