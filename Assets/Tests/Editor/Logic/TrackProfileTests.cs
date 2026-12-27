using System;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Tracks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The marks' shapes and colours: the board's groove, carve, skid and ice scratch, the other
    /// riders' skis, prints, and a palette that reads against the snow.
    /// </summary>
    [TestFixture]
    public class TrackProfileTests
    {
        private readonly float[] _offsets = new float[TrackProfile.Across];
        private readonly float[] _rows = new float[TrackProfile.Across];
        private readonly float[] _tilts = new float[TrackProfile.Across];

        // How far into its kind's pair of rows a V is: 0 clear, 1 core, negative toward the berm
        private static float Amount(float v, TrackKind kind)
        {
            return v * TrackPalette.Rows - 0.5f - TrackPalette.ClearRow(kind);
        }

        [Test]
        public void SweptWidth_IsTheBoardFlat_AndWideAcross()
        {
            Assert.AreEqual(0.30f, TrackProfile.SweptWidth(0f), 1e-4f);
            Assert.AreEqual(1.05f, TrackProfile.SweptWidth(TrackProfile.SkidDegrees), 0.01f);
        }

        [Test]
        public void ABoardRidingFlat_CutsAGrooveItsWidth()
        {
            TrackLook look = TrackProfile.Board(5f, false, false);
            Assert.AreEqual(TrackKind.Groove, look.Kind);
            Assert.AreEqual(0.30f, look.Width, 1e-4f);
            Assert.AreEqual(0f, look.Berm);
            Assert.AreEqual(TrackProfile.BoardLife, look.Life);
        }

        [Test]
        public void Braking_SkidsWideAndShallow()
        {
            TrackLook skid = TrackProfile.Board(0f, true, false);
            TrackLook groove = TrackProfile.Board(0f, false, false);
            Assert.AreEqual(TrackKind.Skid, skid.Kind);
            Assert.AreEqual(1.05f, skid.Width, 0.01f);
            Assert.LessOrEqual(TrackProfile.Depth(TrackKind.Skid), TrackProfile.Depth(TrackKind.Groove) * 0.5f);
            Assert.Less(TrackPalette.Contrast(TrackPalette.SkidClear + 1), TrackPalette.Contrast(TrackPalette.GrooveClear + 1));
            Assert.Greater(skid.Width, groove.Width * 3f);
        }

        [Test]
        public void ACarve_IsNarrower_WithTheBermOnTheOutsideOfTheTurn()
        {
            TrackLook flat = TrackProfile.Board(10f, false, false);
            TrackLook right = TrackProfile.Board(40f, false, false);   // lean + turns right
            TrackLook left = TrackProfile.Board(-40f, false, false);

            Assert.AreEqual(TrackKind.Carve, right.Kind);
            Assert.Less(right.Width, flat.Width);
            Assert.Greater(right.Strength, flat.Strength);
            Assert.Less(right.Berm, 0f, "turning right throws the snow out to the left");
            Assert.Greater(left.Berm, 0f, "turning left throws it out to the right");

            // The berm points are where the look says: past the cut on the outside
            TrackProfile.Section(right, right.Strength, _offsets, _rows, _tilts);
            Assert.Less(Amount(_rows[1], TrackKind.Carve), 0f, "berm on the left");
            Assert.Less(_offsets[1], -right.Width * 0.5f + 1e-4f);
            TrackProfile.Section(left, left.Strength, _offsets, _rows, _tilts);
            Assert.Less(Amount(_rows[3], TrackKind.Carve), 0f, "berm on the right");
            Assert.Greater(_offsets[3], right.Width * 0.5f - 1e-4f);
        }

        [Test]
        public void OnIce_AThinFaintScratch()
        {
            foreach (float lean in new[] { 0f, 20f, 35f, 44f })
            {
                TrackLook scratch = TrackProfile.Board(lean, false, true);
                TrackLook groove = TrackProfile.Board(lean, false, false);
                Assert.AreEqual(TrackKind.Scratch, scratch.Kind);
                Assert.LessOrEqual(scratch.Width, 0.10f + 1e-5f);
                Assert.Less(scratch.Strength * TrackPalette.Contrast(TrackPalette.ScratchClear + 1) - 1e-4f,
                    groove.Strength * TrackPalette.Contrast(TrackPalette.GrooveClear + 1), "fainter than the groove");
                Assert.AreEqual(TrackProfile.ScratchLife, scratch.Life);
            }

            Assert.AreEqual(TrackKind.Scratch, TrackProfile.Board(0f, true, true).Kind, "braking on ice still scratches");
        }

        [Test]
        public void AGroomedRun_IsShallowerThanPowder()
        {
            TrackLook board = TrackProfile.Board(12f, false, false);
            TrackLook groomed = TrackProfile.OnSurface(board, true);
            TrackLook powder = TrackProfile.OnSurface(board, false);
            Assert.Less(groomed.Strength, powder.Strength);
            Assert.Less(groomed.Width, powder.Width);

            // A print is a print wherever it is
            var print = new TrackLook(TrackKind.Print, 0.3f, 0.9f, 0f, 40f);
            Assert.AreEqual(print.Strength, TrackProfile.OnSurface(print, true).Strength);
            Assert.AreEqual(print.Width, TrackProfile.OnSurface(print, false).Width);
        }

        [Test]
        public void Offsets_Increase_AndTheFlatKindsAreSymmetric()
        {
            foreach (TrackKind kind in Enum.GetValues(typeof(TrackKind)))
            {
                foreach (float berm in new[] { -0.8f, 0f, 0.8f })
                {
                    var look = new TrackLook(kind, 0.5f, 0.7f, berm, 10f);
                    TrackProfile.Section(look, look.Strength, _offsets, _rows, _tilts);
                    for (int i = 1; i < TrackProfile.Across; i++)
                    {
                        Assert.Greater(_offsets[i], _offsets[i - 1], kind + " left to right");
                    }

                    Assert.AreEqual(Amount(_rows[0], kind), 0f, 1e-4f, kind + " clear at the left lip");
                    Assert.AreEqual(Amount(_rows[4], kind), 0f, 1e-4f, kind + " clear at the right lip");

                    if (kind == TrackKind.Carve) continue;
                    for (int i = 0; i < TrackProfile.Across; i++)
                    {
                        Assert.AreEqual(-_offsets[TrackProfile.Across - 1 - i], _offsets[i], 1e-5f, kind + " symmetric");
                        Assert.AreEqual(_rows[TrackProfile.Across - 1 - i], _rows[i], 1e-5f, kind + " symmetric");
                        Assert.AreEqual(-_tilts[TrackProfile.Across - 1 - i], _tilts[i], 1e-4f, kind + " walls lean in");
                    }
                    float half = kind == TrackKind.Skis ? 0.13f + TrackProfile.SkiGroove : 0.25f;
                    Assert.AreEqual(half, _offsets[4], 1e-5f, kind + " half its width each side");
                }
            }
        }

        [Test]
        public void Walls_LeanIn_TowardTheMiddle()
        {
            var look = new TrackLook(TrackKind.Groove, 0.4f, 1f, 0f, 10f);
            TrackProfile.Section(look, 1f, _offsets, _rows, _tilts);
            Assert.Greater(_tilts[0], 30f, "the left wall faces right");
            Assert.Less(_tilts[4], -30f, "the right wall faces left");
            Assert.AreEqual(0f, _tilts[2]);

            TrackProfile.Section(look, 0.2f, _offsets, _rows, _tilts);
            Assert.Less(_tilts[0], 10f, "a faint mark hardly shades");
        }

        [Test]
        public void Skis_AreTwoLines_At013()
        {
            TrackLook skis = TrackProfile.NpcSkis(0.2f, 15f);
            Assert.AreEqual(TrackKind.Skis, skis.Kind);
            Assert.AreEqual(TrackProfile.NpcLife, skis.Life);
            TrackProfile.Section(skis, skis.Strength, _offsets, _rows, _tilts);

            Assert.AreEqual(-0.13f, _offsets[1], 1e-5f);
            Assert.AreEqual(0.13f, _offsets[3], 1e-5f);
            Assert.AreEqual(0f, _offsets[2], 1e-5f);
            Assert.AreEqual(skis.Strength, Amount(_rows[1], TrackKind.Skis), 1e-4f, "a groove under each ski");
            Assert.AreEqual(skis.Strength, Amount(_rows[3], TrackKind.Skis), 1e-4f);
            Assert.AreEqual(0f, Amount(_rows[2], TrackKind.Skis), 1e-4f, "untouched between them");

            Assert.Greater(TrackProfile.NpcSkis(0.8f, 15f).Strength, TrackProfile.NpcSkis(0.05f, 15f).Strength,
                "deeper the harder they turn");
        }

        [Test]
        public void Runners_AreTwoGrooves_AsFarApartAsTheLookIsWide()
        {
            foreach (float width in new[] { 0.45f, 1.2f })
            {
                var look = new TrackLook(TrackKind.Runners, width, 0.8f, 0f, 15f);
                foreach (bool groomed in new[] { true, false }) Assert.AreEqual(width, TrackProfile.OnSurface(look, groomed).Width, 1e-5f, "whatever the snow");
                Assert.Less(TrackProfile.OnSurface(look, true).Strength, TrackProfile.OnSurface(look, false).Strength);

                for (int side = -1; side <= 1; side += 2)
                {
                    TrackProfile.Runner(look, look.Strength, side, _offsets, _rows, _tilts);
                    float middle = side * (width * 0.5f - TrackProfile.RunnerGroove);
                    Assert.AreEqual(middle, _offsets[2], 1e-5f, "under its runner");
                    Assert.AreEqual(2f * TrackProfile.RunnerGroove, _offsets[4] - _offsets[0], 1e-5f, "no wider than a runner, so the snow between them is left alone");
                    Assert.AreEqual(width * 0.5f, side < 0 ? -_offsets[0] : _offsets[4], 1e-5f, "over all as wide as the look");
                    Assert.AreEqual(look.Strength, Amount(_rows[2], TrackKind.Runners), 1e-4f);
                    Assert.AreEqual(0f, Amount(_rows[0], TrackKind.Runners), 1e-4f);
                }
            }
        }

        [Test]
        public void Sledders_LeaveRunners_OrASmoothTrough()
        {
            TrackLook sled = TrackProfile.NpcSledder(NpcStyle.Sled, 0.72f, 0.1f, 15f), tube = TrackProfile.NpcSledder(NpcStyle.Tube, 1f, 0.1f, 15f),
                toboggan = TrackProfile.NpcSledder(NpcStyle.Toboggan, 1f, 0.1f, 15f);
            Assert.AreEqual(TrackKind.Runners, sled.Kind);
            Assert.AreEqual(2f * NpcRig.SledRunnerX * 0.72f, sled.Width - 2f * TrackProfile.RunnerGroove, 1e-4f, "a child's sled, as far apart as it is drawn");
            Assert.AreEqual(TrackKind.Slide, tube.Kind);
            Assert.AreEqual(TrackKind.Slide, toboggan.Kind);
            Assert.AreEqual(2f * NpcRig.TobogganHalfWidth, toboggan.Width, 1e-4f);
            Assert.Greater(tube.Width, toboggan.Width);
            foreach (TrackLook look in new[] { sled, tube, toboggan }) Assert.AreEqual(TrackProfile.NpcLife, look.Life);
        }

        [Test]
        public void ASnowmobile_PressesAWideBelt_WithTwoDeeperEdges()
        {
            TrackLook sled = TrackProfile.NpcSnowmobile(0.1f, 15f);
            Assert.AreEqual(TrackKind.Snowmobile, sled.Kind);
            Assert.AreEqual(TrackProfile.NpcLife, sled.Life);
            Assert.AreEqual(1.04f, sled.Width, 1e-4f, "as wide as its skis stand");
            Assert.AreEqual(sled.Width, TrackProfile.OnSurface(sled, true).Width, "on a groomed run");
            Assert.AreEqual(sled.Width, TrackProfile.OnSurface(sled, false).Width, 1e-5f, "and in powder");
            Assert.Less(TrackProfile.OnSurface(sled, true).Strength, TrackProfile.OnSurface(sled, false).Strength);

            TrackProfile.Section(sled, sled.Strength, _offsets, _rows, _tilts);
            float edge = Amount(_rows[1], TrackKind.Snowmobile), middle = Amount(_rows[2], TrackKind.Snowmobile);
            Assert.Greater(edge, middle, "the edges of the belt cut deeper");
            Assert.Greater(middle, 0.2f, "and the snow between them is pressed flat, not untouched");
            Assert.That(_offsets[3], Is.InRange(0.15f, 0.25f), "a belt about 0.4 m wide");
        }

        [Test]
        public void AnNpcBoard_LeansIntoItsTurns()
        {
            TrackLook straight = TrackProfile.NpcBoard(0f, 20f);
            Assert.AreEqual(TrackKind.Groove, straight.Kind);
            Assert.AreEqual(0.27f, straight.Width, 1e-4f);
            Assert.AreEqual(TrackProfile.NpcLife, straight.Life);

            // 13 m/s2 sideways is about 53 degrees of lean: a hard carve, berm on the outside
            TrackLook right = TrackProfile.NpcBoard(0.65f, 20f);
            Assert.AreEqual(TrackKind.Carve, right.Kind);
            Assert.Less(right.Berm, 0f);
            Assert.Greater(TrackProfile.NpcBoard(-0.65f, 20f).Berm, 0f);
        }

        [Test]
        public void TheRampIn_ReachesFullAt25m()
        {
            Assert.AreEqual(0f, TrackProfile.RampIn(0f));
            Assert.AreEqual(0.5f, TrackProfile.RampIn(1.25f), 1e-5f);
            Assert.AreEqual(1f, TrackProfile.RampIn(2.5f), 1e-5f);
            Assert.AreEqual(1f, TrackProfile.RampIn(40f));
        }

        [Test]
        public void APrint_IsDarkestInTheMiddle()
        {
            TrackProfile.StampSection(1, TrackKind.Print, 0.32f, 0.9f, _offsets, _rows, _tilts);
            float middle = Amount(_rows[2], TrackKind.Print);
            float width = _offsets[4] - _offsets[0];
            Assert.AreEqual(0.9f, middle, 1e-4f);
            Assert.AreEqual(0.32f, width, 1e-4f);

            TrackProfile.StampSection(0, TrackKind.Print, 0.32f, 0.9f, _offsets, _rows, _tilts);
            Assert.Less(Amount(_rows[2], TrackKind.Print), middle, "the heel is fainter");
            Assert.Less(_offsets[4] - _offsets[0], width, "and narrower");
            Assert.AreEqual(0f, Amount(_rows[0], TrackKind.Print), 1e-4f);
        }

        [Test]
        public void ThePalette_ReadsAgainstTheSnow()
        {
            // Cut, pressed and smoothed snow is darker than fresh snow laid over it at full strength
            Assert.GreaterOrEqual(TrackPalette.Contrast(TrackPalette.GrooveClear + 1), 0.15f, "groove");
            Assert.GreaterOrEqual(TrackPalette.Contrast(TrackPalette.PrintClear + 1), 0.15f, "print");
            Assert.GreaterOrEqual(TrackPalette.Contrast(TrackPalette.GiantPrintClear + 1), 0.45f, "a giant's print is read at full speed");
            Assert.GreaterOrEqual(TrackPalette.Contrast(TrackPalette.SlideClear + 1), 0.10f, "slide");
            Assert.GreaterOrEqual(TrackPalette.Contrast(TrackPalette.SkidClear + 1), 0.05f, "skid");

            // The berm and the ice scratch may be brighter than what they lie on, but not glaring
            Assert.Less(Math.Abs(TrackPalette.Contrast(TrackPalette.BermRow)), 0.1f, "berm");
            Assert.Less(Math.Abs(TrackPalette.Contrast(TrackPalette.ScratchClear + 1)), 0.1f, "scratch");
        }

        [Test]
        public void EachClearRow_IsItsCoresColour_WithNoOpacity()
        {
            foreach (int clear in new[] { TrackPalette.GrooveClear, TrackPalette.SkidClear, TrackPalette.ScratchClear,
                         TrackPalette.PrintClear, TrackPalette.SlideClear, TrackPalette.GiantPrintClear })
            {
                TrackPalette.RowColour(clear, out float r, out float g, out float b, out float a);
                TrackPalette.RowColour(clear + 1, out float cr, out float cg, out float cb, out float ca);
                Assert.AreEqual(0f, a, "row " + clear);
                Assert.Greater(ca, 0.3f, "row " + (clear + 1));
                Assert.AreEqual(cr, r);
                Assert.AreEqual(cg, g);
                Assert.AreEqual(cb, b);
            }

            foreach (TrackKind kind in Enum.GetValues(typeof(TrackKind)))
            {
                int clear = TrackPalette.ClearRow(kind);
                Assert.Less(clear + 1, TrackPalette.Rows, kind + " fits the palette");
            }
        }

        [Test]
        public void ThePalette_FadesByColumn()
        {
            TrackPalette.Pixel(0, TrackPalette.GrooveClear + 1, out _, out _, out _, out float gone);
            TrackPalette.Pixel(TrackPalette.Columns - 1, TrackPalette.GrooveClear + 1, out _, out _, out _, out float full);
            TrackPalette.RowColour(TrackPalette.GrooveClear + 1, out _, out _, out _, out float core);
            Assert.AreEqual(0f, gone);
            Assert.AreEqual(core, full, 1e-6f);
        }
    }
}
