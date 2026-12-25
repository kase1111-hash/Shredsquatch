using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The takeoff zone ParkFeatureBuilder.AddTakeoffZone puts on kickers, cabins and car ramps:
    /// over the run-up and the deck to just past the lip, no auto-jump, with the lime band painted
    /// on the deck before the lip stripe.
    /// </summary>
    [TestFixture]
    public class TakeoffZoneTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created)
            {
                if (o != null) Object.DestroyImmediate(o);
            }
            _created.Clear();
        }

        private T Track<T>(T o) where T : Object
        {
            _created.Add(o);
            return o;
        }

        private static TakeoffSpec Spec()
        {
            return new TakeoffSpec
            {
                Ramp = JumpController.RampType.MediumRamp,
                Lip = new Vector3(0.5f, 2.1f, 6.1f),
                Yaw = 30f,
                DeckAngle = 20f,
                DeckLength = 6.5f,
                Width = 5f
            };
        }

        private ParkMaterials Materials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Material marker = Track(new Material(lit != null ? lit : Shader.Find("Standard")) { name = "Test marker" });
            return new ParkMaterials { Marker = marker };
        }

        [Test]
        public void TheZone_CoversTheRunUpAndDeck_ToJustPastTheLip()
        {
            Transform root = Track(new GameObject("TestRamp")).transform;
            TakeoffSpec spec = Spec();
            RampZone zone = ParkFeatureBuilder.AddTakeoffZone(root, spec, null);
            Assert.IsNotNull(zone);

            Assert.AreEqual(spec.Lip, zone.transform.localPosition);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, spec.Yaw, 0f), zone.transform.localRotation), 1e-3f);
            Assert.AreEqual(2, zone.gameObject.layer, "Ignore Raycast, as every ramp zone");

            float a = spec.DeckAngle * Mathf.Deg2Rad;
            float flat = spec.DeckLength * Mathf.Cos(a);
            float rise = spec.DeckLength * Mathf.Sin(a);
            BoxCollider box = zone.GetComponent<BoxCollider>();
            Assert.IsTrue(box.isTrigger);
            Assert.AreEqual(-(flat + TakeoffRules.RunUp), box.center.z - box.size.z * 0.5f, 1e-3f, "back edge");
            Assert.AreEqual(TakeoffRules.PastLip, box.center.z + box.size.z * 0.5f, 1e-3f, "front edge");
            Assert.AreEqual(-(rise + 0.4f), box.center.y - box.size.y * 0.5f, 1e-3f, "bottom");
            Assert.AreEqual(5f, box.center.y + box.size.y * 0.5f, 1e-3f, "top");
            Assert.AreEqual(spec.Width + 1f, box.size.x, 1e-3f);

            Assert.IsTrue(zone.Takeoff);
            Assert.IsFalse(zone.AutoLaunch);
            Assert.AreEqual(-flat, zone.DeckStartLocalZ, 1e-3f);
            Assert.AreEqual(spec.Width * 0.5f, zone.DeckHalfWidth, 1e-4f);
            Assert.AreEqual(spec.Ramp, zone.Ramp);
            Assert.AreEqual(Constants.Launch.KickerMaxEntryAngle, zone.MaxEntryAngle);
        }

        [Test]
        public void TheBand_EndsAtTheStripe_AndTheStripeSitsOnTheLip()
        {
            Transform root = Track(new GameObject("TestRamp")).transform;
            TakeoffSpec spec = Spec();
            ParkFeatureBuilder.AddTakeoffZone(root, spec, null);

            Quaternion yaw = Quaternion.Euler(0f, spec.Yaw, 0f);
            float a = spec.DeckAngle * Mathf.Deg2Rad;
            Vector3 back = yaw * new Vector3(0f, -Mathf.Sin(a), -Mathf.Cos(a));

            Transform stripe = root.Find("LipStripe");
            Assert.IsNotNull(stripe);
            Vector3 stripeCentre = spec.Lip + back * (TakeoffRules.LipStripe * 0.5f) + Vector3.up * 0.03f;
            Assert.Less(Vector3.Distance(stripeCentre, stripe.localPosition), 1e-3f);
            Assert.AreEqual(new Vector3(spec.Width, 0.05f, TakeoffRules.LipStripe), stripe.localScale);

            Transform band = root.Find("TakeoffBand");
            Assert.IsNotNull(band);
            float length = TakeoffRules.BandLength(spec.DeckLength);
            Assert.AreEqual(length, band.localScale.z, 1e-4f);
            Vector3 nearEdge = band.localPosition - Vector3.up * 0.03f - back * (length * 0.5f);
            Assert.Less(Vector3.Distance(spec.Lip + back * TakeoffRules.LipStripe, nearEdge), 1e-3f, "the band's lip end meets the stripe");
            Assert.IsNull(band.GetComponent<Collider>());
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, band.GetComponent<MeshRenderer>().shadowCastingMode);
        }

        [Test]
        public void NoStripeAndNoBand_DrawNothing()
        {
            Transform root = Track(new GameObject("TestCarRamp")).transform;
            TakeoffSpec spec = Spec();
            spec.NoStripe = true;
            spec.NoBand = true;
            spec.MinSpeed = 9f;
            spec.ExtraLaunchHeight = 1.5f;
            RampZone zone = ParkFeatureBuilder.AddTakeoffZone(root, spec, Materials());
            Assert.IsNull(root.Find("LipStripe"));
            Assert.IsNull(root.Find("TakeoffBand"));
            Assert.AreEqual(0, root.GetComponentsInChildren<MeshRenderer>(true).Length);
            Assert.AreEqual(9f, zone.MinSpeed);
            Assert.AreEqual(1.5f, zone.ExtraLaunchHeight);
        }

        [Test]
        public void TheBandMaterial_IsMadeOnce_AndNullWithoutMaterials()
        {
            Transform root = Track(new GameObject("TestRamp")).transform;
            Assert.DoesNotThrow(() => ParkFeatureBuilder.AddTakeoffZone(root, Spec(), null));
            Assert.IsNull(root.Find("TakeoffBand").GetComponent<MeshRenderer>().sharedMaterial);

            ParkMaterials mats = Materials();
            Transform first = Track(new GameObject("TestRampA")).transform;
            Transform second = Track(new GameObject("TestRampB")).transform;
            ParkFeatureBuilder.AddTakeoffZone(first, Spec(), mats);
            Material made = mats.Takeoff;
            Assert.IsNotNull(made);
            ParkFeatureBuilder.AddTakeoffZone(second, Spec(), mats);
            Assert.AreSame(made, mats.Takeoff);
            Assert.AreSame(made, second.Find("TakeoffBand").GetComponent<MeshRenderer>().sharedMaterial);
            // Per channel: the material's colour comes back through the shader's property, not bit for bit
            Color want = ParkFeatureBuilder.TakeoffColor, got = made.color;
            Assert.AreEqual(want.r, got.r, 1e-3f, "red");
            Assert.AreEqual(want.g, got.g, 1e-3f, "green");
            Assert.AreEqual(want.b, got.b, 1e-3f, "blue");
            Assert.AreEqual(want.a, got.a, 1e-3f, "alpha");
            Assert.IsTrue(made.IsKeywordEnabled("_EMISSION"), "the band glows, so it reads in the dark");
            Assert.Greater(made.GetColor("_EmissionColor").g, 0.1f, "in its own lime");

            // Sprayed on: a picture blended over the deck, under the tracks, with no keyword a build could have stripped
            Assert.IsNotNull(made.mainTexture, "the sprayed picture");
            Assert.AreEqual(SprayPaint.Width, made.mainTexture.width);
            Assert.AreEqual(SprayPaintMaterial.CoatQueue, made.renderQueue);
            Assert.Less(made.renderQueue, 2990, "the tracks are pressed into it");
            Assert.IsFalse(made.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"));
            if (made.HasProperty("_ZWrite")) Assert.AreEqual(0f, made.GetFloat("_ZWrite"));
            if (made.HasProperty("_SrcBlend")) Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.SrcAlpha, made.GetFloat("_SrcBlend"));
            if (made.HasProperty("_DstBlend")) Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, made.GetFloat("_DstBlend"));

            // The same one for what is drawn with a chunk's own art
            ArtPart part = SprayPaint.Paint(new ModelBuilder("Other"), "Other").Box(1f, 1f, 1f).Build().Parts[0];
            Assert.AreSame(made, ArtMeshFactory.GetMaterial(part, mats.Marker));
        }

        [Test]
        public void TheBandsMesh_IsShared_AndReachesPastItForTheSpecks()
        {
            Transform first = Track(new GameObject("TestRampA")).transform;
            Transform second = Track(new GameObject("TestRampB")).transform;
            ParkFeatureBuilder.AddTakeoffZone(first, Spec(), null);
            ParkFeatureBuilder.AddTakeoffZone(second, Spec(), null);
            Mesh mesh = first.Find("TakeoffBand").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreSame(mesh, second.Find("TakeoffBand").GetComponent<MeshFilter>().sharedMesh);
            Assert.AreEqual(0.5f, mesh.bounds.max.z, 1e-4f, "its lip end is the band's");
            Assert.AreEqual(-0.5f - SprayPaint.Over, mesh.bounds.min.z, 1e-4f);
            Assert.AreEqual(1f, mesh.bounds.size.x, 1e-4f);
        }

        [Test]
        public void EveryKicker_GetsATakeoffZoneAtItsLip()
        {
            foreach (ParkPiece piece in new[] { ParkPiece.KickerSmall, ParkPiece.KickerMedium, ParkPiece.KickerLarge, ParkPiece.LogRamp })
            {
                GameObject root = Track(ParkFeatureBuilder.BuildKicker(piece, null));
                ParkFeatureBuilder.GetKickerDims(piece, out float width, out float zLip, out float yLip, out _, out _);
                RampZone[] zones = root.GetComponentsInChildren<RampZone>(true);
                Assert.AreEqual(1, zones.Length, piece.ToString());
                RampZone zone = zones[0];
                Assert.IsTrue(zone.Takeoff, piece.ToString());
                Assert.IsFalse(zone.AutoLaunch, piece.ToString());
                Assert.AreEqual(zLip, zone.transform.localPosition.z, 1e-3f, piece.ToString());
                Assert.AreEqual(yLip, zone.transform.localPosition.y, 1e-3f, piece.ToString());
                Assert.AreEqual(-zLip, zone.DeckStartLocalZ, 1e-3f, piece.ToString());
                Assert.AreEqual(width * 0.5f, zone.DeckHalfWidth, 1e-3f, piece.ToString());

                BoxCollider box = zone.GetComponent<BoxCollider>();
                Assert.AreEqual(-(zLip + TakeoffRules.RunUp), box.center.z - box.size.z * 0.5f, 1e-3f, piece + ": the run-up");
                Assert.IsNotNull(root.transform.Find("TakeoffBand"), piece.ToString());
            }
        }
    }
}
