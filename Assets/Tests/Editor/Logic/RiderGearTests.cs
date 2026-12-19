using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rider's outfits: one for every saved skin, every gear model sound and named, every
    /// outfit within its triangle budget, colours a material can show, and the toy soldier all in
    /// the plastic picked for it.
    /// </summary>
    [TestFixture]
    public class RiderGearTests
    {
        private static readonly ArtColor Green = ToArt(Cosmetics.Toy(ToyColor.Green).Plastic);
        private static readonly ArtColor GreenShade = ToArt(Cosmetics.Toy(ToyColor.Green).Shade);

        private static ArtColor ToArt(CosmeticColor color) => new ArtColor(color.R, color.G, color.B);

        private static IEnumerable<RiderLook> Looks()
        {
            foreach (RiderLook look in Enum.GetValues(typeof(RiderLook))) yield return look;
        }

        /// <summary>Every outfit, the toy soldier once in each of its colours.</summary>
        private static IEnumerable<RiderOutfitArt> AllOutfits()
        {
            foreach (RiderLook look in Looks())
            {
                if (look != RiderLook.ToySoldier)
                {
                    yield return RiderGearArt.Outfit(look, Green, GreenShade);
                    continue;
                }

                foreach (ToyColorDefinition toy in Cosmetics.ToyColors)
                {
                    yield return RiderGearArt.Outfit(look, ToArt(toy.Plastic), ToArt(toy.Shade));
                }
            }
        }

        private static void AssertColor(ArtColor color, string where)
        {
            Assert.IsFalse(float.IsNaN(color.R + color.G + color.B), where);
            Assert.GreaterOrEqual(Math.Min(color.R, Math.Min(color.G, color.B)), 0f, where);
            Assert.LessOrEqual(Math.Max(color.R, Math.Max(color.G, color.B)), 1f, where);
        }

        private static bool Same(ArtColor a, ArtColor b)
        {
            return Math.Abs(a.R - b.R) < 1e-5f && Math.Abs(a.G - b.G) < 1e-5f && Math.Abs(a.B - b.B) < 1e-5f;
        }

        private static List<RiderGear> GearOn(RiderOutfitArt outfit, RiderSocket socket)
        {
            return outfit.Gear.FindAll(g => g.Socket == socket);
        }

        [Test]
        public void Looks_MatchTheSavedSkinsOneForOne()
        {
            // The animator wears (RiderLook)(int)skin: same names, same order, nothing missing
            string[] looks = Enum.GetNames(typeof(RiderLook));
            string[] skins = Enum.GetNames(typeof(RiderSkinType));
            Assert.AreEqual(skins.Length, looks.Length);
            Assert.AreEqual(Cosmetics.RiderSkins.Length, looks.Length);
            foreach (RiderSkinType skin in Enum.GetValues(typeof(RiderSkinType)))
            {
                Assert.AreEqual(skin.ToString(), ((RiderLook)(int)skin).ToString());
            }
        }

        [Test]
        public void SlotAndSocketCounts_MatchTheirEnums()
        {
            Assert.AreEqual(Enum.GetValues(typeof(RiderSlot)).Length, RiderGearArt.SlotCount);
            Assert.AreEqual(Enum.GetValues(typeof(RiderSocket)).Length, RiderGearArt.SocketCount);
        }

        [Test]
        public void OnlyTheHeadAndTorso_AreHiddenInFirstPerson()
        {
            foreach (RiderSocket socket in Enum.GetValues(typeof(RiderSocket)))
            {
                bool hidden = socket == RiderSocket.Head || socket == RiderSocket.Torso;
                Assert.AreEqual(hidden, RiderGearArt.HiddenInFirstPerson(socket), socket.ToString());
            }
        }

        [Test]
        public void EveryOutfit_DressesEverySlot()
        {
            foreach (RiderOutfitArt outfit in AllOutfits())
            {
                Assert.IsNotNull(outfit);
                foreach (RiderSlot slot in Enum.GetValues(typeof(RiderSlot)))
                {
                    string where = outfit.Look + " " + slot;
                    RiderSurface surface = outfit.Surface(slot);

                    // An unset slot would be black, and black is nobody's colour here
                    Assert.IsFalse(surface.Color.IsBlack, where + " has no colour");
                    AssertColor(surface.Color, where);
                    AssertColor(surface.Emission, where + " glow");
                    Assert.That(surface.Smoothness, Is.InRange(0f, 1f), where);
                    Assert.That(surface.Metallic, Is.InRange(0f, 1f), where);
                    Assert.That(outfit.Girth(slot), Is.InRange(0.75f, 1.5f), where + " girth");
                }
            }
        }

        [Test]
        public void EveryGearModel_IsSoundAndNamed()
        {
            int models = 0;
            foreach (RiderOutfitArt outfit in AllOutfits())
            {
                foreach (RiderGear gear in outfit.Gear)
                {
                    string model = outfit.Look + " " + gear.Key;
                    Assert.IsFalse(string.IsNullOrEmpty(gear.Key), model);
                    Assert.IsTrue(gear.Key.StartsWith("Rider/", StringComparison.Ordinal), model + " keeps to the rider's keys");

                    ArtModel built = gear.Build();
                    models++;
                    Assert.IsFalse(string.IsNullOrEmpty(built.Name), model);
                    Assert.Greater(built.TriangleCount, 0, model);
                    Assert.LessOrEqual(built.Parts.Count, 6, model + ": each part is a draw call");

                    var names = new HashSet<string>();
                    foreach (ArtPart part in built.Parts)
                    {
                        string where = model + "/" + part.Name;
                        Assert.IsFalse(string.IsNullOrEmpty(part.Name), where);
                        Assert.IsTrue(names.Add(part.Name), where + " is named once");
                        Assert.Greater(part.TriangleCount, 0, where);
                        Assert.AreEqual(0, part.Vertices.Count % 3, where);
                        Assert.AreEqual(part.Vertices.Count, part.Normals.Count, where);

                        for (int i = 0; i < part.Vertices.Count; i += 3)
                        {
                            Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                            Vec3 n = part.Normals[i];
                            Assert.IsFalse(float.IsNaN(a.X + a.Y + a.Z + b.X + b.Y + b.Z + c.X + c.Y + c.Z), where);
                            Assert.AreEqual(1f, n.Length, 0.001f, where + " normal length");

                            // Unity draws the side cross(b - a, c - a) points to: the stored normal
                            // has to be that side, or the face is lit from behind
                            Vec3 face = Vec3.Cross(b - a, c - a);
                            Assert.Greater(face.Length, 0f, where + " has a degenerate triangle");
                            Assert.Greater(Vec3.Dot(face.Normalized(), n), 0.999f, where + " winding");

                            // Worn on the body: nothing reaches more than a metre from its socket
                            Assert.Less(Math.Max(a.Length, Math.Max(b.Length, c.Length)), 1.1f, where + " size");
                        }

                        AssertColor(part.Color, where);
                        AssertColor(part.Emission, where + " glow");
                        Assert.That(part.Smoothness, Is.InRange(0f, 1f), where);
                        Assert.That(part.Metallic, Is.InRange(0f, 1f), where);
                    }
                }
            }
            Assert.Greater(models, 30);
        }

        [Test]
        public void EveryOutfit_StaysInItsTriangleBudget()
        {
            foreach (RiderOutfitArt outfit in AllOutfits())
            {
                // Both of a pair are drawn, so both count
                int triangles = 0;
                foreach (RiderGear gear in outfit.Gear) triangles += gear.Build().TriangleCount;
                Assert.LessOrEqual(triangles, RiderGearArt.TriangleBudget, outfit.Look + " has " + triangles + " triangles");
                if (outfit.Look != RiderLook.Classic) Assert.Greater(triangles, 300, outfit.Look + " is more than a recolour");
            }
        }

        [Test]
        public void Gear_IsBuiltTheSameEveryTime_AndOneKeyIsOneModel()
        {
            // The mesh cache builds each key once and hands that mesh to everyone who asks
            var byKey = new Dictionary<string, ArtModel>();
            foreach (RiderOutfitArt outfit in AllOutfits())
            {
                foreach (RiderGear gear in outfit.Gear)
                {
                    ArtModel built = gear.Build();
                    if (!byKey.TryGetValue(gear.Key, out ArtModel first))
                    {
                        byKey[gear.Key] = built;
                        continue;
                    }

                    Assert.AreEqual(first.Parts.Count, built.Parts.Count, gear.Key);
                    for (int p = 0; p < first.Parts.Count; p++)
                    {
                        ArtPart a = first.Parts[p], b = built.Parts[p];
                        Assert.AreEqual(a.Name, b.Name, gear.Key);
                        Assert.IsTrue(Same(a.Color, b.Color) && Same(a.Emission, b.Emission), gear.Key + " colour");
                        Assert.AreEqual(a.Vertices.Count, b.Vertices.Count, gear.Key);
                        for (int i = 0; i < a.Vertices.Count; i++)
                        {
                            Vec3 u = a.Vertices[i], v = b.Vertices[i];
                            Assert.IsTrue(u.X == v.X && u.Y == v.Y && u.Z == v.Z, gear.Key + " vertex " + i);
                        }
                    }
                }
            }
        }

        [Test]
        public void Outfits_LookDifferentFromEachOther()
        {
            var torsos = new List<ArtColor>();
            foreach (RiderLook look in Looks())
            {
                RiderOutfitArt outfit = RiderGearArt.Outfit(look, Green, GreenShade);
                ArtColor torso = outfit.Surface(RiderSlot.Torso).Color;
                foreach (ArtColor other in torsos)
                {
                    float distance = Math.Abs(torso.R - other.R) + Math.Abs(torso.G - other.G) + Math.Abs(torso.B - other.B);
                    Assert.Greater(distance, 0.25f, look + " is told apart from the others at a glance");
                }
                torsos.Add(torso);

                // Each new look changes the silhouette at the head
                if (look != RiderLook.Classic) Assert.AreEqual(1, GearOn(outfit, RiderSocket.Head).Count, look + " head");
            }
        }

        [Test]
        public void Classic_KeepsTheOriginalLook()
        {
            RiderOutfitArt classic = RiderGearArt.Outfit(RiderLook.Classic, Green, GreenShade);
            var jacket = new ArtColor(0.95f, 0.4f, 0.1f);
            var pants = new ArtColor(0.12f, 0.15f, 0.25f);

            Assert.IsTrue(Same(jacket, classic.Surface(RiderSlot.Torso).Color));
            Assert.IsTrue(Same(jacket, classic.Surface(RiderSlot.UpperArm).Color));
            Assert.IsTrue(Same(jacket, classic.Surface(RiderSlot.Forearm).Color));
            Assert.IsTrue(Same(new ArtColor(0.92f, 0.92f, 0.96f), classic.Surface(RiderSlot.Head).Color));
            Assert.IsTrue(Same(new ArtColor(0.08f, 0.08f, 0.1f), classic.Surface(RiderSlot.Hand).Color));
            Assert.IsTrue(Same(pants, classic.Surface(RiderSlot.Thigh).Color));
            Assert.IsTrue(Same(pants, classic.Surface(RiderSlot.Shin).Color));
            Assert.IsTrue(Same(new ArtColor(0.2f, 0.16f, 0.12f), classic.Surface(RiderSlot.Foot).Color));
            Assert.IsTrue(Same(new ArtColor(0.1f, 0.1f, 0.15f), classic.Surface(RiderSlot.Board).Color));

            foreach (RiderSlot slot in Enum.GetValues(typeof(RiderSlot)))
            {
                Assert.AreEqual(0.8f, classic.Surface(slot).Smoothness, 1e-5f, slot.ToString());
                Assert.AreEqual(0.2f, classic.Surface(slot).Metallic, 1e-5f, slot.ToString());
                Assert.IsTrue(classic.Surface(slot).Emission.IsBlack, slot.ToString());
                Assert.AreEqual(1f, classic.Girth(slot), slot.ToString());
            }

            Assert.IsFalse(classic.ModelledBoots);
            Assert.IsFalse(classic.CoveredBoard);
            Assert.AreEqual(1, classic.Gear.Count, "only the snowball it throws");
            Assert.AreEqual(RiderGearShow.Snowball, classic.Gear[0].Show);
        }

        [Test]
        public void ToySoldier_IsAllInThePickedPlastic()
        {
            var keys = new HashSet<string>();
            foreach (ToyColorDefinition toy in Cosmetics.ToyColors)
            {
                ArtColor plastic = ToArt(toy.Plastic);
                ArtColor shade = ToArt(toy.Shade);
                RiderOutfitArt soldier = RiderGearArt.Outfit(RiderLook.ToySoldier, plastic, shade);
                string name = toy.Name;

                foreach (RiderSlot slot in Enum.GetValues(typeof(RiderSlot)))
                {
                    RiderSurface surface = soldier.Surface(slot);
                    Assert.IsTrue(Same(plastic, surface.Color), name + " " + slot);
                    Assert.AreEqual(0.55f, surface.Smoothness, 0.05f, name + " " + slot + " is toy plastic");
                    Assert.AreEqual(0f, surface.Metallic, name + " " + slot);
                    Assert.IsTrue(surface.Emission.IsBlack, name + " " + slot);
                }

                bool plasticUsed = false;
                foreach (RiderGear gear in soldier.Gear)
                {
                    Assert.IsTrue(keys.Add(gear.Key) || gear.Socket == RiderSocket.FootRight,
                        gear.Key + ": every colour has its own models, so the cache never mixes them");
                    foreach (ArtPart part in gear.Build().Parts)
                    {
                        string where = name + " " + gear.Key + "/" + part.Name;
                        Assert.IsTrue(part.Name == "Plastic" || part.Name == "Shade", where + " is moulded plastic");
                        Assert.IsTrue(Same(part.Name == "Plastic" ? plastic : shade, part.Color), where);
                        Assert.AreEqual(0f, part.Metallic, where);
                        plasticUsed |= part.Name == "Plastic";
                    }
                }
                Assert.IsTrue(plasticUsed, name);

                Assert.IsTrue(soldier.ModelledBoots, "sculpted boots");
                Assert.IsTrue(soldier.CoveredBoard, "the base is the board");
                Assert.AreEqual(1, GearOn(soldier, RiderSocket.Board).Count, "the base");
                Assert.AreEqual(1, GearOn(soldier, RiderSocket.Head).Count, "the helmet");
                Assert.AreEqual(2, GearOn(soldier, RiderSocket.FootLeft).Count + GearOn(soldier, RiderSocket.FootRight).Count, "boots");
            }
        }

        [Test]
        public void ToySoldier_CarriesItsRifleAndThrowsNothing()
        {
            RiderOutfitArt soldier = RiderGearArt.Outfit(RiderLook.ToySoldier, Green, GreenShade);
            List<RiderGear> drawn = soldier.Gear.FindAll(g => g.Show == RiderGearShow.Drawn);
            List<RiderGear> stowed = soldier.Gear.FindAll(g => g.Show == RiderGearShow.Stowed);
            Assert.AreEqual(1, drawn.Count, "the rifle in the hands");
            Assert.AreEqual(RiderSocket.Weapon, drawn[0].Socket);
            Assert.AreEqual(1, stowed.Count, "the rifle on the back");
            Assert.AreEqual(RiderSocket.Torso, stowed[0].Socket);
            Assert.IsFalse(soldier.Gear.Exists(g => g.Show == RiderGearShow.Snowball), "it fires pellets instead");

            // The pellets leave from the end of the barrel, which points along the aim
            drawn[0].Build().Bounds(out Vec3 min, out Vec3 max);
            Assert.AreEqual(max.Z, RiderGearArt.Muzzle.Z, 0.01f, "the muzzle is the front of the rifle");
            Assert.Less(min.Z, -0.15f, "a stock behind the grip");
            Assert.AreEqual(0f, RiderGearArt.Muzzle.X, 1e-5f);
            Assert.That(RiderGearArt.Muzzle.Y, Is.InRange(min.Y, max.Y));
        }

        [Test]
        public void ToySoldier_BaseIsAMouldedSlabCoveringTheBoard()
        {
            RiderOutfitArt soldier = RiderGearArt.Outfit(RiderLook.ToySoldier, Green, GreenShade);
            GearOn(soldier, RiderSocket.Board)[0].Build().Bounds(out Vec3 min, out Vec3 max);

            // Board socket space: the board's centre, its top 1 cm up, 0.3 m wide and 1.5 m long
            float halfThickness = RiderProportions.BoardThickness * 0.5f;
            Assert.Greater(max.X - min.X, RiderProportions.BoardWidth + 0.04f, "wider than the board");
            Assert.Less(max.X - min.X, 0.5f);
            Assert.AreEqual(RiderProportions.BoardLength, max.Z - min.Z, 0.12f, "as long as the board");
            Assert.Less(min.Y, -halfThickness, "covers the board's underside");
            Assert.Greater(max.Y, halfThickness + 0.01f, "a little thicker than the board");
            Assert.Less(max.Y - min.Y, 0.08f, "still a slab");
            Assert.AreEqual(0f, min.X + max.X, 0.05f, "centred across");
            Assert.AreEqual(0f, min.Z + max.Z, 0.08f, "centred along");
        }

        [Test]
        public void EveryThrower_HoldsItsSnowballInTheThrowingHand()
        {
            foreach (RiderLook look in Looks())
            {
                if (look == RiderLook.ToySoldier) continue;

                RiderOutfitArt outfit = RiderGearArt.Outfit(look, Green, GreenShade);
                List<RiderGear> snowballs = outfit.Gear.FindAll(g => g.Show == RiderGearShow.Snowball);
                Assert.AreEqual(1, snowballs.Count, look.ToString());
                Assert.AreEqual(RiderSocket.HandRight, snowballs[0].Socket, look.ToString());
                Assert.IsFalse(outfit.Gear.Exists(g => g.Show == RiderGearShow.Drawn || g.Show == RiderGearShow.Stowed), look.ToString());

                snowballs[0].Build().Bounds(out Vec3 min, out Vec3 max);
                Assert.That(max.X - min.X, Is.InRange(0.1f, 0.18f), look + ": a snowball fills the glove");
            }
        }

        [Test]
        public void HeadGear_SitsOnTheHead()
        {
            foreach (RiderLook look in Looks())
            {
                RiderOutfitArt outfit = RiderGearArt.Outfit(look, Green, GreenShade);
                foreach (RiderGear gear in GearOn(outfit, RiderSocket.Head))
                {
                    gear.Build().Bounds(out Vec3 min, out Vec3 max);
                    string where = look + " " + gear.Key;

                    // Centred on the head, round it, and not hanging far below the chin
                    Assert.AreEqual(0f, min.X + max.X, 0.03f, where + " is symmetric");
                    Assert.Greater(max.X, RiderProportions.HeadRadius * 0.9f, where + " reaches round the head");
                    Assert.Greater(min.Y, -0.2f, where);
                    Assert.Greater(max.Y, RiderProportions.HeadRadius, where + " sits over the top of the head");
                    Assert.Less(max.Y, 0.55f, where);
                }
            }
        }

        /// <summary>
        /// How far a point (in a socket's space) is outside the primitive the socket's body piece
        /// is: the head's sphere, or a capsule stretched along +Y from the joint as
        /// ProceduralRig.PlaceCapsule makes it. Negative inside. False for sockets with no piece.
        /// </summary>
        private static bool OutsideBody(RiderOutfitArt outfit, RiderSocket socket, out RiderSlot slot, out Func<Vec3, float> outside)
        {
            float length, thickness;
            switch (socket)
            {
                case RiderSocket.Head:
                    slot = RiderSlot.Head;
                    outside = p => p.Length - RiderProportions.HeadRadius;
                    return true;
                case RiderSocket.Torso: slot = RiderSlot.Torso; length = RiderProportions.NeckHeight; thickness = RiderProportions.TorsoThickness; break;
                case RiderSocket.UpperArmLeft:
                case RiderSocket.UpperArmRight: slot = RiderSlot.UpperArm; length = RiderProportions.UpperArmLength; thickness = RiderProportions.UpperArmThickness; break;
                case RiderSocket.ForearmLeft:
                case RiderSocket.ForearmRight: slot = RiderSlot.Forearm; length = RiderProportions.ForearmLength; thickness = RiderProportions.ForearmThickness; break;
                case RiderSocket.ThighLeft:
                case RiderSocket.ThighRight: slot = RiderSlot.Thigh; length = RiderProportions.ThighLength; thickness = RiderProportions.ThighThickness; break;
                case RiderSocket.ShinLeft:
                case RiderSocket.ShinRight: slot = RiderSlot.Shin; length = RiderProportions.ShinLength; thickness = RiderProportions.ShinThickness; break;
                default:
                    slot = RiderSlot.Board;
                    outside = null;
                    return false;
            }

            // Unity's capsule (radius 0.5, 2 tall) scaled by (w, s, w): a barrel s tall, ends
            // that are half-ellipsoids s / 2 deep
            float width = thickness * outfit.Girth(slot);
            float radius = width * 0.5f;
            float half = (length + width * 0.5f) * 0.25f;
            float centre = length * 0.5f;
            outside = p =>
            {
                float r = MathF.Sqrt(p.X * p.X + p.Z * p.Z);
                float along = Math.Abs(p.Y - centre) - half;
                if (along <= 0f) return r - radius;
                float q = MathF.Sqrt((r / radius) * (r / radius) + (along / half) * (along / half));
                return (q - 1f) * Math.Min(radius, half);
            };
            return true;
        }

        /// <summary>Which way is straight out of the body at a point near it.</summary>
        private static Vec3 AwayFrom(Func<Vec3, float> outside, Vec3 p)
        {
            const float Step = 0.001f;
            var gradient = new Vec3(
                outside(p + new Vec3(Step, 0f, 0f)) - outside(p - new Vec3(Step, 0f, 0f)),
                outside(p + new Vec3(0f, Step, 0f)) - outside(p - new Vec3(0f, Step, 0f)),
                outside(p + new Vec3(0f, 0f, Step)) - outside(p - new Vec3(0f, 0f, Step)));
            return gradient.Normalized();
        }

        [Test]
        public void StripesCuffsAndCollars_StayProudOfTheBody()
        {
            // A band round a limb is faceted: its corners can clear the limb while the middle of
            // each facet sinks into it, and then the limb's colour shows through in a pattern.
            // Where gear meets the body on purpose (a hairline) a facet may graze it, no deeper
            // than the depth buffer can tell apart at riding distance.
            const float Graze = 0.001f;
            var sunk = new List<string>();
            foreach (RiderOutfitArt outfit in AllOutfits())
            {
                foreach (RiderGear gear in outfit.Gear)
                {
                    if (!OutsideBody(outfit, gear.Socket, out RiderSlot slot, out Func<Vec3, float> outside)) continue;

                    foreach (ArtPart part in gear.Build().Parts)
                    {
                        if (Same(part.Color, outfit.Surface(slot).Color)) continue;     // the same colour cannot show through
                        if (part.Name == "Hair") continue;      // meets the face along a hairline on purpose

                        for (int i = 0; i < part.Vertices.Count; i += 3)
                        {
                            Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];

                            // A face that dips into the body on purpose (a ball set into it) is fine
                            if (outside(a) < 0f || outside(b) < 0f || outside(c) < 0f) continue;

                            // Only faces turned out from the body show: the edges of a strap meet
                            // the body side-on, and the body hides where they go in
                            Vec3 middle = (a + b + c) * (1f / 3f);
                            if (Vec3.Dot(part.Normals[i], AwayFrom(outside, middle)) < 0.5f) continue;

                            Vec3[] between = { (a + b) * 0.5f, (b + c) * 0.5f, (c + a) * 0.5f, middle };
                            foreach (Vec3 p in between)
                            {
                                float depth = -outside(p);
                                if (depth <= Graze) continue;
                                sunk.Add(outfit.Look + " " + gear.Key + "/" + part.Name + " sinks " + (depth * 1000f).ToString("0.0")
                                    + " mm into the " + slot + " at " + p.X.ToString("0.000") + ", " + p.Y.ToString("0.000") + ", " + p.Z.ToString("0.000"));
                                break;
                            }
                        }
                    }
                }
            }
            Assert.IsEmpty(sunk, string.Join("\n", sunk));
        }

        [Test]
        public void NeonRad_GlowsAfterDark()
        {
            // The only outfit whose suit glows: enough of it to read at night, never past full
            RiderOutfitArt neon = RiderGearArt.Outfit(RiderLook.NeonRad, Green, GreenShade);
            int glowing = 0;
            foreach (RiderSlot slot in Enum.GetValues(typeof(RiderSlot)))
            {
                if (!neon.Surface(slot).Emission.IsBlack) glowing++;
            }
            Assert.GreaterOrEqual(glowing, 4);

            foreach (RiderLook look in Looks())
            {
                if (look == RiderLook.NeonRad) continue;
                RiderOutfitArt outfit = RiderGearArt.Outfit(look, Green, GreenShade);
                foreach (RiderSlot slot in Enum.GetValues(typeof(RiderSlot)))
                {
                    Assert.IsTrue(outfit.Surface(slot).Emission.IsBlack, look + " " + slot);
                }
            }
        }
    }
}
