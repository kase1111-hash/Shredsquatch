using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Every number of every model is a number: one corner that is not makes a mesh without bounds, which
    /// Unity complains about and never draws.
    /// </summary>
    [TestFixture]
    public class ArtFiniteTests
    {
        private static readonly List<Vec2> Projected = new List<Vec2>();

        private static bool IsFinite(Vec3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);

        private static void AssertFinite(ArtModel model, string where)
        {
            Assert.Greater(model.TriangleCount, 0, where);
            foreach (ArtPart part in model.Parts)
            {
                string name = where + "/" + part.Name;
                Assert.AreEqual(part.Vertices.Count, part.Normals.Count, name);
                for (int i = 0; i < part.Vertices.Count; i++)
                {
                    if (!IsFinite(part.Vertices[i])) Assert.Fail(name + ": vertex " + i);
                    if (!IsFinite(part.Normals[i])) Assert.Fail(name + ": normal " + i);
                }

                // As ArtMeshFactory has it: the part's own, or the ones its texture is laid with
                List<Vec2> uvs = part.Uvs;
                if (uvs.Count == 0 && part.Texture != ArtTexture.None)
                {
                    uvs = Projected;
                    ArtProjection.Box(part, ArtTextureArt.Metres(part.Texture), uvs);
                }
                if (uvs.Count > 0) Assert.AreEqual(part.Vertices.Count, uvs.Count, name);
                for (int i = 0; i < uvs.Count; i++)
                {
                    if (!float.IsFinite(uvs[i].X) || !float.IsFinite(uvs[i].Y)) Assert.Fail(name + ": uv " + i);
                }
            }
        }

        [Test]
        public void EveryModelOfTheClosingFilm_IsFinite()
        {
            AssertFinite(SasquatchFilmArt.Board(), "Board");
            AssertFinite(SasquatchFilmArt.Head(), "Head");
            AssertFinite(SasquatchFilmArt.Scarf(), "Scarf");
            AssertFinite(SasquatchFilmArt.ScarfTail(false), "ScarfTail");
            AssertFinite(SasquatchFilmArt.ScarfTail(true), "ScarfEnd");
            AssertFinite(ProjectileArt.Snowball(), "Snowball");
        }

        [Test]
        public void TheRopesOfTheFilmsBoard_ReachTheDeckOnBothSides()
        {
            ArtPart rope = SasquatchFilmArt.Board().Parts.Find(p => p.Name == "Rope");
            float left = 0f, right = 0f, top = 0f;
            foreach (Vec3 v in rope.Vertices)
            {
                if (v.Y < SasquatchFilmArt.HalfThickness)
                {
                    left = Math.Min(left, v.X);
                    right = Math.Max(right, v.X);
                }
                top = Math.Max(top, v.Y);
            }
            Assert.Less(left, -0.25f);
            Assert.Greater(right, 0.25f);
            Assert.That(top, Is.InRange(0.18f, 0.26f), "over a foot");
        }

        [Test]
        public void EveryOutfit_IsFinite()
        {
            var plastic = new ArtColor(0.2f, 0.5f, 0.2f);
            foreach (RiderLook look in Enum.GetValues(typeof(RiderLook)))
            {
                RiderOutfitArt outfit = RiderGearArt.Outfit(look, plastic, plastic.Scaled(0.6f));
                foreach (RiderGear gear in outfit.Gear) AssertFinite(gear.Build(), look + "/" + gear.Key);
                AssertFinite(RiderGearArt.GoldSkis(outfit), look + "/GoldSkis");
            }
        }

        [Test]
        public void EveryModelOfTheLibrary_IsFinite()
        {
            foreach (ArtKind kind in Enum.GetValues(typeof(ArtKind)))
            {
                for (int i = 0; i < ArtLibrary.VariantCount(kind); i++) AssertFinite(ArtLibrary.Build(kind, i), kind + " " + i);
            }
        }

        [Test]
        public void EveryModelOfTheLightShow_IsFinite()
        {
            foreach (LightShowKind kind in Enum.GetValues(typeof(LightShowKind)))
            {
                for (int i = 0; i < LightShowArt.Variants(kind); i++)
                {
                    AssertFinite(LightShowArt.AsArt(kind.ToString(), LightShowArt.Model(kind, i, false)), kind + " " + i);
                    AssertFinite(LightShowArt.AsArt(kind.ToString(), LightShowArt.Model(kind, i, true)), kind + " " + i + " light");
                }
            }
            AssertFinite(LightShowArt.AsArt("Cog", LightShowArt.Cog(false)), "Cog");
            AssertFinite(LightShowArt.AsArt("SmallCog", LightShowArt.Cog(true)), "SmallCog");
            AssertFinite(LightShowArt.AsArt("BeltGifts", LightShowArt.BeltGifts()), "BeltGifts");
        }

        // Whatever is made from nothing, or from a kind, a small number, a word or a yes or no: a new model
        // of that sort is looked at without being named here. The rest need a place, and have tests of their own
        [Test]
        public void EveryModelThatCanBeAskedFor_IsFinite()
        {
            int models = 0;
            foreach (Type type in typeof(ArtModel).Assembly.GetTypes())
            {
                if (type.Namespace != typeof(ArtModel).Namespace) continue;
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    if (method.ReturnType != typeof(ArtModel) && method.ReturnType != typeof(ArtModel[])) continue;
                    foreach (object[] call in Calls(method.GetParameters()))
                    {
                        string where = type.Name + "." + method.Name + "(" + string.Join(", ", call) + ")";
                        object made = method.Invoke(null, call);
                        foreach (ArtModel model in made as ArtModel[] ?? new[] { (ArtModel)made })
                        {
                            if (model == null || model.TriangleCount == 0) continue;     // a hat without a pom-pom, a bone with nothing on it
                            AssertFinite(model, where);
                            models++;
                        }
                    }
                }
            }
            Assert.Greater(models, 1000);
        }

        // Every way to fill the parameters in; none when one of them is of another sort
        private static List<object[]> Calls(ParameterInfo[] parameters)
        {
            var calls = new List<object[]> { new object[0] };
            foreach (ParameterInfo parameter in parameters)
            {
                var longer = new List<object[]>();
                foreach (object[] call in calls)
                {
                    foreach (object value in ValuesOf(parameter.ParameterType))
                    {
                        var next = new object[call.Length + 1];
                        call.CopyTo(next, 0);
                        next[call.Length] = value;
                        longer.Add(next);
                    }
                }
                calls = longer;
            }
            return calls;
        }

        private static Array ValuesOf(Type type)
        {
            if (type == typeof(bool)) return new[] { false, true };
            if (type == typeof(int)) return new[] { 0, 1, 2 };
            if (type == typeof(string)) return new[] { "SLOW" };
            return type.IsEnum ? Enum.GetValues(type) : new object[0];
        }
    }
}
