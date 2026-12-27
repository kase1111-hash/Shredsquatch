using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Lettering, arrows and symbols stand at least PropArt.DecalLift off what is behind them: nearer than that they flicker at
    /// riding distance on WebGL. Everything with words or marks on it that is read from the slope belongs in one of these lists.
    /// </summary>
    [TestFixture]
    public class SignGapTests
    {
        // Faces further apart than this are of no interest (m)
        private const float Within = 0.06f;

        private static readonly Vec3 Uphill = new Vec3(0f, 0f, -1f);

        /// <summary>
        /// Every face of the model that looks uphill, or that way, is DecalLift clear of any other part's face behind it. facing
        /// (0, 0, 0) asks it of the faces on all sides.
        /// </summary>
        internal static void AssertClear(ArtModel model, Vec3 facing = default)
        {
            Assert.Greater(model.TriangleCount, 0, model.Name);
            Assert.GreaterOrEqual(ArtProbe.LeastGap(model, Within, out string what, facing), PropArt.DecalLift - 1e-4f, what);
        }

        /// <summary>These parts of a model alone: a sign's board and what is on it, without what else is drawn with it.</summary>
        internal static ArtModel Only(ArtModel model, params string[] parts)
        {
            var some = new ArtModel { Name = model.Name };
            foreach (string part in parts) some.Parts.Add(ArtProbe.Part(model, part));
            return some;
        }

        [Test]
        public void EveryLakeSign_HasItsLetteringClearOfItsBoard()
        {
            foreach (LakeSignKind kind in Enum.GetValues(typeof(LakeSignKind))) AssertClear(LakeMarkArt.Sign(kind));
            foreach (LakePoleKind kind in Enum.GetValues(typeof(LakePoleKind))) AssertClear(LakeMarkArt.Pole(kind));
            AssertClear(CurlingArt.Sign("CURLING"));
            for (int side = -1; side <= 1; side += 2)
            {
                AssertClear(CurlingArt.Mat(3.2f, 3f, side));
                // (without the trout on top, whose markings lie on it like paint)
                AssertClear(Only(FishingArt.Sign("FISHING", side), "Pole", "Navy", "Letters", "Snow"));
                AssertClear(FishingArt.Mat(3.2f, 3f, side));
            }
            AssertClear(RinkArt.Scoreboard());
            // (without the goals' netting, which hangs from its frame; the lines are seen from above)
            AssertClear(Only(RinkArt.Rink(), "Snow", "Red", "Blue"), Vec3.Up);
            foreach (LakeShackKind kind in Enum.GetValues(typeof(LakeShackKind)))
            {
                AssertClear(LakeShackArt.Shack(kind, 0, false));
                AssertClear(LakeShackArt.Shack(kind, 0, true));
            }
        }

        [Test]
        public void EveryOtherSign_HasItsLetteringClearOfItsBoard()
        {
            // As they are read: an info sign's words end level with the top of its post, which nobody sees from above
            foreach (ArtModel sign in OtherSigns()) AssertClear(sign, Uphill);
        }

        // Every kind of sign that stands by the way
        private static IEnumerable<ArtModel> OtherSigns()
        {
            yield return SlalomArt.Arch("SLALOM");
            yield return SlalomArt.Arch("FINISH");
            foreach (bool light in new[] { false, true })
            {
                var gate = new ModelBuilder("RailGate" + (light ? " light" : ""));
                RailGateArt.Add(gate, (x, z) => 0f, light);
                // (without the pennants, which hang over one another on their string)
                yield return Only(gate.Build(), "RailGateWood", "RailGateWhite", "RailGateBoard");
            }
            for (int difficulty = 0; difficulty < PropArt.TrailDifficulties; difficulty++) yield return PropArt.TrailSign(difficulty, "BUNNY HILL");
            yield return PropArt.WarningSign("SLOW");
            for (int style = 0; style < PropArt.InfoStyles; style++) yield return PropArt.InfoSign("HOT COCOA", style);
            var welcome = new[] { new TownItem { Kind = TownItemKind.WelcomeBoard, Length = 0.3, Width = 4.8 } };
            foreach (bool light in new[] { false, true }) yield return TownArt.Build(42, welcome, 0, 0, (x, z) => 0f, light, true, out _);
        }

        [Test]
        public void TheRescueHutsName_IsClearOfItsBoard()
        {
            // The name and its board alone: the hut's door frames have edges in one plane on purpose
            ArtModel sign = Only(RescueArt.Hut(), "orange", "cream");
            AssertClear(sign, Uphill);
            Assert.Less(ArtProbe.LeastGap(sign, Within, out _, Uphill), Within, "the board is behind the name");
        }

        [Test]
        public void TheScoreboardsDigits_StandWhereItsNamesDo()
        {
            // (HockeyRink puts them there)
            ArtModel board = RinkArt.Scoreboard();
            float front = float.MaxValue;
            foreach (Vec3 v in ArtProbe.Part(board, "Red").Vertices) front = Math.Min(front, v.Z);
            Assert.AreEqual(-0.045f, front, 1e-5f, "the front of the panels");
            Assert.LessOrEqual(RinkArt.TextZ, front - PropArt.DecalLift + 1e-5f);

            // (the snow on the board's top is of the names' part)
            float names = float.MaxValue;
            foreach (Vec3 v in ArtProbe.Part(board, "Snow").Vertices)
            {
                if (v.Y < RinkArt.BoardY + 0.7f) names = Math.Min(names, v.Z);
            }
            Assert.AreEqual(RinkArt.TextZ, names, 1e-4f);
        }

        [Test]
        public void TheScan_FindsAGapThatIsTooSmall()
        {
            ArtModel WithAMark(float lift)
            {
                var b = new ModelBuilder("Board");
                b.Paint("board", new ArtColor(1f, 1f, 1f));
                b.Box(1f, 1f, 0.1f);
                b.Paint("mark", new ArtColor(0f, 0f, 0f));
                float z = -0.05f - lift;
                b.Triangle(new Vec3(-0.2f, -0.2f, z), new Vec3(0.2f, -0.2f, z), new Vec3(0f, 0.2f, z), Uphill);
                return b.Build();
            }

            Assert.AreEqual(0.006f, ArtProbe.LeastGap(WithAMark(0.006f), Within, out string what), 1e-5f);
            StringAssert.Contains("mark", what);
            Assert.AreEqual(0.006f, ArtProbe.LeastGap(WithAMark(-0.006f), Within, out _), 1e-5f, "sunk into the board is no better");
            Assert.AreEqual(float.MaxValue, ArtProbe.LeastGap(WithAMark(0.1f), Within, out _));
            Assert.AreEqual(float.MaxValue, ArtProbe.LeastGap(WithAMark(0.006f), Within, out _, new Vec3(0f, 0f, 1f)), "not seen from behind");
        }
    }
}
