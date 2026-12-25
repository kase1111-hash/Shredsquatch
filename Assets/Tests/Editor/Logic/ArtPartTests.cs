using System;
using System.Reflection;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What a part is besides its triangles, and that whoever copies or moves one takes all of it along.</summary>
    [TestFixture]
    public class ArtPartTests
    {
        private static readonly ArtColor Grey = new ArtColor(0.5f, 0.5f, 0.5f);

        // By reflection, so that a field added later cannot be forgotten in the copy
        [Test]
        public void CopyFinish_CopiesEverythingButTheTriangles()
        {
            var part = new ArtPart();
            foreach (FieldInfo field in typeof(ArtPart).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.IsInitOnly) continue;
                if (field.FieldType == typeof(string)) field.SetValue(part, "Name");
                else if (field.FieldType == typeof(float)) field.SetValue(part, 0.37f);
                else if (field.FieldType == typeof(ArtColor)) field.SetValue(part, new ArtColor(0.1f, 0.2f, 0.3f));
                else if (field.FieldType == typeof(ArtTexture)) field.SetValue(part, ArtTexture.Rock);
                else if (field.FieldType == typeof(SprayKind)) field.SetValue(part, SprayKind.Park);
                else if (field.FieldType == typeof(bool)) field.SetValue(part, true);
                else Assert.Fail("a new kind of field: " + field.Name);
            }
            part.Vertices.Add(Vec3.Zero);
            part.Normals.Add(Vec3.Up);
            part.Uvs.Add(new Vec2(1f, 1f));

            ArtPart copy = part.CopyFinish();
            foreach (FieldInfo field in typeof(ArtPart).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!field.IsInitOnly) Assert.AreEqual(field.GetValue(part), field.GetValue(copy), field.Name);
            }
            Assert.AreEqual(0, copy.Vertices.Count + copy.Normals.Count + copy.Uvs.Count);
        }

        [Test]
        public void CarryUvs_KeepsOneAVertex()
        {
            var plain = new ArtPart();
            var mapped = new ArtPart();
            var into = new ArtPart();
            for (int i = 0; i < 3; i++)
            {
                plain.Vertices.Add(new Vec3(i, 0f, 0f));
                mapped.Vertices.Add(new Vec3(i, 1f, 0f));
                mapped.Uvs.Add(new Vec2(i, 5f));
            }

            Append(into, plain);
            Assert.AreEqual(0, into.Uvs.Count, "nobody has any: nothing is made");
            Append(into, mapped);
            Append(into, plain);
            Assert.AreEqual(9, into.Uvs.Count);
            Assert.AreEqual(new Vec2(0f, 0f), into.Uvs[1]);
            Assert.AreEqual(new Vec2(1f, 5f), into.Uvs[4]);
            Assert.AreEqual(new Vec2(0f, 0f), into.Uvs[7]);
        }

        private static void Append(ArtPart to, ArtPart from)
        {
            to.CarryUvs(from, 0, from.Vertices.Count);
            to.Vertices.AddRange(from.Vertices);
        }

        [Test]
        public void SoftAndTexture_AreTheCurrentPaintsAlone()
        {
            var b = new ModelBuilder("Two");
            b.Paint("Wool", Grey).Soft(50f).Texture(ArtTexture.Knit);
            b.Paint("Tin", Grey);
            b.Box(1f, 1f, 1f);
            b.Paint("Wool", Grey);
            b.Box(1f, 1f, 1f);

            ArtModel model = b.Build();
            Assert.AreEqual(ArtTexture.Knit, model.Parts[0].Texture);
            Assert.AreEqual(50f, model.Parts[0].CreaseDegrees);
            Assert.AreEqual(ArtTexture.None, model.Parts[1].Texture);
            Assert.AreEqual(0f, model.Parts[1].CreaseDegrees);
        }

        // A mirrored piece must still face out, each corner with its own UV
        [Test]
        public void MappedTriangle_KeepsItsCornersAndFacesOut([Values(1f, -1f)] float side)
        {
            var b = new ModelBuilder("Mapped");
            b.Paint("P", Grey);
            b.Push().Scale(side, 1f, 1f);
            Vec3 a = new Vec3(0f, 0f, 0f), up = new Vec3(0f, 0f, 1f), right = new Vec3(1f, 0f, 0f);
            b.Triangle(a, up, right, new Vec2(0f, 0f), new Vec2(0f, 1f), new Vec2(1f, 0f));
            b.Pop();

            ArtPart part = b.Build().Parts[0];
            Assert.AreEqual(3, part.Uvs.Count);
            Vec3 face = Vec3.Cross(part.Vertices[1] - part.Vertices[0], part.Vertices[2] - part.Vertices[0]);
            Assert.Greater(face.Y, 0.9f, "it faces up");
            Assert.Greater(part.Normals[0].Y, 0.9f);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(MathF.Abs(part.Vertices[i].X), part.Uvs[i].X, 1e-6f);
                Assert.AreEqual(part.Vertices[i].Z, part.Uvs[i].Y, 1e-6f);
            }
        }

        [Test]
        public void PlainTriangles_NeverMakeUvs()
        {
            var b = new ModelBuilder("Plain");
            b.Box(1f, 1f, 1f);
            Assert.AreEqual(0, b.Build().Parts[0].Uvs.Count);
        }

        // A plain place in a picture is for what gives none itself, until the next paint
        [Test]
        public void ASpot_IsWhereUnmappedTrianglesLie()
        {
            var b = new ModelBuilder("Spots");
            var spot = new Vec2(0.25f, 0.75f);
            b.Paint("Sheet", Grey).Spray(SprayKind.Park).Spot(spot);
            b.Box(1f, 1f, 1f);
            b.Paint("Plain", Grey);
            b.Box(1f, 1f, 1f);

            ArtModel model = b.Build();
            Assert.AreEqual(SprayKind.Park, model.Parts[0].Spray);
            Assert.AreEqual(model.Parts[0].Vertices.Count, model.Parts[0].Uvs.Count);
            foreach (Vec2 uv in model.Parts[0].Uvs) Assert.AreEqual(spot, uv);
            Assert.AreEqual(SprayKind.None, model.Parts[1].Spray);
            Assert.AreEqual(0, model.Parts[1].Uvs.Count);
        }

        [Test]
        public void GearFittedToTheBody_KeepsItsFinishAndUvs()
        {
            var b = new ModelBuilder("Sleeve");
            b.Paint("P", Grey, 0.3f, 0.1f).Texture(ArtTexture.Knit).Soft(40f);
            b.Tube(new Vec3(0f, 0.05f, 0f), new Vec3(0f, 0.2f, 0f), 0.06f, 0.06f, 12, false, false);
            ArtModel model = b.Build();
            foreach (Vec3 v in model.Parts[0].Vertices) model.Parts[0].Uvs.Add(new Vec2(v.X, v.Y));

            ArtPart fitted = RiderBodyArt.Conform(model, RiderSocket.UpperArmLeft, 1f).Parts[0];
            Assert.AreEqual(ArtTexture.Knit, fitted.Texture);
            Assert.AreEqual(40f, fitted.CreaseDegrees);
            Assert.AreEqual(fitted.Vertices.Count, fitted.Uvs.Count);

            // Still round: where two sides meet, they share a normal
            int shared = 0;
            for (int i = 0; i < fitted.Vertices.Count; i++)
            {
                int t = i / 3 * 3;
                Vec3 face = Vec3.Cross(fitted.Vertices[t + 1] - fitted.Vertices[t], fitted.Vertices[t + 2] - fitted.Vertices[t]).Normalized();
                if (Vec3.Dot(face, fitted.Normals[i]) < 0.9999f) shared++;
            }
            Assert.Greater(shared, fitted.Vertices.Count / 2);
        }
    }
}
