using System;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Throwing;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rules of the on-screen touch controls: the stick under the left thumb (its curve, the
    /// base that follows the thumb, tuck and brake, spins and flips in the air and the guard at
    /// take-off), the buttons (jump, grab, throw, view, pause), dragging the view round, which
    /// control a finger lands on, and fingers that land while the controls are off.
    /// </summary>
    [TestFixture]
    public class TouchPadTests
    {
        private const float Dt = 1f / 60f;
        private const float R = 120f;

        // A landscape canvas: the stick zone over the lower left, the buttons on the right
        private static readonly UiRect Zone = new UiRect(0f, 0f, 860f, 900f);
        private static readonly UiRect Home = new UiRect(100f, 100f, 300f, 300f);
        private static readonly UiRect JumpRect = new UiRect(1600f, 100f, 240f, 240f);
        private static readonly UiRect GrabRect = new UiRect(1380f, 120f, 160f, 160f);
        private static readonly UiRect ThrowRect = new UiRect(1640f, 380f, 160f, 160f);
        private static readonly UiRect ViewRect = new UiRect(1780f, 820f, 110f, 110f);
        private static readonly UiRect PauseRect = new UiRect(1640f, 820f, 110f, 110f);

        // Somewhere on the slope that is no control: a finger here turns the view
        private const float SlopeX = 1100f;
        private const float SlopeY = 700f;

        // Where the left thumb lands in the zone
        private const float StickX = 400f;
        private const float StickY = 400f;

        private static UiRect[] Buttons() => new[] { JumpRect, GrabRect, ThrowRect, ViewRect, PauseRect };

        private static TouchPad Pad(bool airborne = false, bool pellets = false)
        {
            var pad = new TouchPad();
            pad.SetLayout(Zone, Home, Buttons(), R);
            pad.SetContext(true, airborne, pellets);
            return pad;
        }

        private static float CentreX(UiRect r) => r.X + 0.5f * r.W;
        private static float CentreY(UiRect r) => r.Y + 0.5f * r.H;

        private static void Down(TouchPad pad, int id, UiRect r) => pad.FingerDown(id, CentreX(r), CentreY(r));
        private static void Up(TouchPad pad, int id, UiRect r) => pad.FingerUp(id, CentreX(r), CentreY(r));

        /// <summary>Put the left thumb down and push it by a share of the radius each way.</summary>
        private static void Push(TouchPad pad, int id, float x, float y)
        {
            pad.FingerMove(id, StickX + x * R, StickY + y * R);
        }

        #region The stick

        [Test]
        public void Curve_IsNothingInTheDeadZone_ThenRisesToFullLockShortOfTheRim()
        {
            Assert.AreEqual(0f, TouchPad.Curve(0f));
            Assert.AreEqual(0f, TouchPad.Curve(0.1f));
            Assert.AreEqual(0f, TouchPad.Curve(-0.12f));
            Assert.AreEqual(0.5f, TouchPad.Curve(0.37f), 1e-4f);
            Assert.AreEqual(-0.5f, TouchPad.Curve(-0.37f), 1e-4f);
            Assert.AreEqual(1f, TouchPad.Curve(0.62f), 1e-4f);
            Assert.AreEqual(1f, TouchPad.Curve(0.9f));
            Assert.AreEqual(-1f, TouchPad.Curve(-1f));
            Assert.AreEqual(0f, TouchPad.Curve(float.NaN));

            // The carve boost needs |steer| of 0.68: a thumb under half way to the rim holds it
            Assert.GreaterOrEqual(TouchPad.Curve(0.47f), 0.68f);
        }

        [Test]
        public void TheStick_SteersByHowFarItIsPushedSideways()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Assert.AreEqual(0f, pad.Step(Dt).Steer, "it lands unpushed");

            Push(pad, 1, 0.37f, 0f);
            Assert.AreEqual(0.5f, pad.Step(Dt).Steer, 1e-3f);

            Push(pad, 1, -1f, 0f);
            Assert.AreEqual(-1f, pad.Step(Dt).Steer, 1e-4f);

            pad.FingerUp(1, StickX - R, StickY);
            Assert.AreEqual(0f, pad.Step(Dt).Steer);
        }

        [Test]
        public void TheBase_FollowsAThumbThatGoesPastTheRim_SoReversingIsInstant()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);

            // Twice the radius out: full right, with the base dragged half way along behind it
            Push(pad, 1, 2f, 0f);
            Assert.AreEqual(1f, pad.Step(Dt).Steer, 1e-4f);

            // Back by half the radius is already half way back from full right...
            Push(pad, 1, 1.5f, 0f);
            Assert.AreEqual(TouchPad.Curve(0.5f), pad.Step(Dt).Steer, 1e-4f);

            // ...and past the base's centre steers left at once
            Push(pad, 1, 0.5f, 0f);
            Assert.AreEqual(-TouchPad.Curve(0.5f), pad.Step(Dt).Steer, 1e-4f);
        }

        [Test]
        public void TheKnob_NeverGoesFurtherThanTheRadiusFromTheBase()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Push(pad, 1, 3f, 2f);
            pad.Step(Dt);

            TouchPadView view = pad.View;
            Assert.IsTrue(view.StickActive);
            Assert.AreEqual(R, view.StickRadius);
            double reach = Math.Sqrt((view.KnobX - view.BaseX) * (view.KnobX - view.BaseX)
                + (view.KnobY - view.BaseY) * (view.KnobY - view.BaseY));
            Assert.AreEqual(R, reach, 0.01);
        }

        [Test]
        public void AThumbLandingByTheEdge_StartsUnpushed_WithTheStickDrawnWholeInsideTheZone()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, 20f, 30f);
            TouchCommands commands = pad.Step(Dt);
            Assert.AreEqual(0f, commands.Steer);
            Assert.IsFalse(commands.Brake);

            TouchPadView view = pad.View;
            Assert.AreEqual(0.5f * Home.W, view.BaseX, 1e-3f);
            Assert.AreEqual(0.5f * Home.H, view.BaseY, 1e-3f);
            Assert.AreEqual(view.BaseX, view.KnobX, 1e-3f);
            Assert.AreEqual(view.BaseY, view.KnobY, 1e-3f);

            // Pushed from there, the knob shows the push from the drawn base
            pad.FingerMove(1, 20f + 0.5f * R, 30f);
            commands = pad.Step(Dt);
            Assert.AreEqual(TouchPad.Curve(0.5f), commands.Steer, 1e-4f);
            Assert.AreEqual(pad.View.BaseX + 0.5f * R, pad.View.KnobX, 1e-3f);
        }

        [Test]
        public void InAZoneNarrowerThanTheBase_TheBaseIsDrawnInItsMiddle()
        {
            var pad = new TouchPad();
            pad.SetLayout(new UiRect(0f, 0f, 200f, 1000f), Home, Buttons(), R);
            pad.SetContext(true, false, false);
            pad.FingerDown(1, 30f, 500f);
            pad.Step(Dt);

            Assert.AreEqual(100f, pad.View.BaseX, 1e-3f);
            Assert.AreEqual(500f, pad.View.BaseY, 1e-3f);
        }

        [Test]
        public void WithNoThumbOnIt_TheStickWaitsAtHome()
        {
            TouchPad pad = Pad();
            pad.Step(Dt);

            TouchPadView view = pad.View;
            Assert.IsFalse(view.StickActive);
            Assert.AreEqual(CentreX(Home), view.BaseX, 1e-3f);
            Assert.AreEqual(CentreY(Home), view.BaseY, 1e-3f);
            Assert.AreEqual(view.BaseX, view.KnobX);
            Assert.AreEqual(view.BaseY, view.KnobY);
        }

        [Test]
        public void Tuck_ComesOnPastItsLine_AndLetsGoALittleInside()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);

            Push(pad, 1, 0f, 0.44f);
            Assert.IsFalse(pad.Step(Dt).Tuck);
            Push(pad, 1, 0f, 0.46f);
            Assert.IsTrue(pad.Step(Dt).Tuck);
            Push(pad, 1, 0f, 0.36f);
            Assert.IsTrue(pad.Step(Dt).Tuck, "held until it comes back inside 0.35");
            Push(pad, 1, 0f, 0.34f);
            Assert.IsFalse(pad.Step(Dt).Tuck);
            Push(pad, 1, 0f, 0.44f);
            Assert.IsFalse(pad.Step(Dt).Tuck, "and it needs the full push to come on again");
        }

        [Test]
        public void Brake_ComesOnPastItsLine_AndLetsGoALittleInside()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);

            Push(pad, 1, 0f, -0.44f);
            Assert.IsFalse(pad.Step(Dt).Brake);
            Push(pad, 1, 0f, -0.46f);
            TouchCommands commands = pad.Step(Dt);
            Assert.IsTrue(commands.Brake);
            Assert.IsFalse(commands.Tuck);
            Push(pad, 1, 0f, -0.36f);
            Assert.IsTrue(pad.Step(Dt).Brake);
            Push(pad, 1, 0f, -0.34f);
            Assert.IsFalse(pad.Step(Dt).Brake);
        }

        [Test]
        public void LiftingTheThumb_LetsGoOfEverythingTheStickHeld()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Push(pad, 1, 0.65f, -0.7f);
            TouchCommands commands = pad.Step(Dt);
            Assert.IsTrue(commands.Brake);
            Assert.AreEqual(1f, commands.Steer, 1e-4f);

            pad.FingerUp(1, StickX + 0.65f * R, StickY - 0.7f * R);
            commands = pad.Step(Dt);
            Assert.IsFalse(commands.Brake);
            Assert.AreEqual(0f, commands.Steer);
            Assert.IsFalse(pad.View.StickActive);
        }

        #endregion

        #region In the air

        [Test]
        public void OnTheGround_TheStickNeverSpinsOrFlips()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Push(pad, 1, 1f, 0f);
            TouchCommands commands = pad.Step(Dt);
            Assert.AreEqual(0f, commands.Spin);

            Push(pad, 1, 0f, 1f);
            commands = pad.Step(Dt);
            Assert.IsTrue(commands.Tuck);
            Assert.IsFalse(commands.FlipForward);
            Assert.IsFalse(commands.FlipBackward);
        }

        [Test]
        public void InTheAir_SidewaysSpins_AndUpOrDownFlips()
        {
            TouchPad pad = Pad(airborne: true);
            pad.Step(Dt);
            pad.FingerDown(1, StickX, StickY);

            Push(pad, 1, -0.37f, 0f);
            Assert.AreEqual(-0.5f, pad.Step(Dt).Spin, 1e-3f);

            Push(pad, 1, 0f, 0.55f);
            TouchCommands commands = pad.Step(Dt);
            Assert.AreEqual(0f, commands.Spin);
            Assert.IsTrue(commands.FlipForward);
            Assert.IsFalse(commands.FlipBackward);

            Push(pad, 1, 0f, -0.55f);
            commands = pad.Step(Dt);
            Assert.IsFalse(commands.FlipForward);
            Assert.IsTrue(commands.FlipBackward);

            Push(pad, 1, 0f, 0.45f);
            commands = pad.Step(Dt);
            Assert.IsFalse(commands.FlipForward || commands.FlipBackward, "a flip needs more than half way");
        }

        [Test]
        public void AStickPushedAtTakeOff_NeitherSpinsNorFlips_UntilItIsLetBack()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);

            // Carving hard and tucked into a kicker
            Push(pad, 1, 0.75f, 0.6f);
            TouchCommands commands = pad.Step(Dt);
            Assert.IsTrue(commands.Tuck);

            pad.SetContext(true, true, false);
            commands = pad.Step(Dt);
            Assert.AreEqual(0f, commands.Spin, "steering into the kicker does not start a spin");
            Assert.IsFalse(commands.FlipForward, "tucking into it does not start a flip");

            // Sideways back inside 0.25 frees the spin; the flip still waits for its own axis
            Push(pad, 1, 0.2f, 0.6f);
            commands = pad.Step(Dt);
            Assert.AreEqual(TouchPad.Curve(0.2f), commands.Spin, 1e-4f);
            Assert.IsFalse(commands.FlipForward);

            Push(pad, 1, 0.75f, 0.6f);
            commands = pad.Step(Dt);
            Assert.AreEqual(1f, commands.Spin, 1e-4f, "pushed out again, it spins");
            Assert.IsFalse(commands.FlipForward);

            Push(pad, 1, 0.75f, 0.2f);
            pad.Step(Dt);
            Push(pad, 1, 0.75f, 0.6f);
            Assert.IsTrue(pad.Step(Dt).FlipForward, "let back and pushed again, it flips");
        }

        [Test]
        public void AStickPushedAsTheThumbLetsGoOfJump_TurnsTheRiderAtOnce()
        {
            // Riding straight, JUMP held; off it and the stick up and over in one go, a frame before and a frame after
            foreach (int late in new[] { -1, 0, 1 })
            {
                TouchPad pad = Pad();
                pad.FingerDown(1, StickX, StickY);
                Down(pad, 2, JumpRect);
                for (int i = 0; i < 60; i++) pad.Step(Dt);
                if (late < 0)
                {
                    Push(pad, 1, 0.6f, 0.7f);
                    pad.Step(Dt);
                }
                Up(pad, 2, JumpRect);
                if (late == 0) Push(pad, 1, 0.6f, 0.7f);
                Assert.IsTrue(pad.Step(Dt).JumpReleased);
                if (late > 0) Push(pad, 1, 0.6f, 0.7f);

                pad.SetContext(true, true, false, true);
                TouchCommands commands = pad.Step(Dt);
                Assert.IsTrue(commands.FlipForward, "it flips, " + late);
                Assert.Greater(commands.Spin, 0.9f, "and spins, " + late);
            }
        }

        [Test]
        public void AStickPushedWhileTheJumpWaitsForTheLip_CountsToo_ALongTuckDoesNot()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Down(pad, 2, JumpRect);
            Push(pad, 1, 0f, 0.7f);                       // tucking for a second
            for (int i = 0; i < 60; i++) pad.Step(Dt);
            Up(pad, 2, JumpRect);
            pad.Step(Dt);
            Push(pad, 1, -0.6f, 0.7f);                    // over to the left just after letting go...
            for (int i = 0; i < 27; i++) pad.Step(Dt);    // ...and 0.45 s to the lip

            pad.SetContext(true, true, false, true);
            TouchCommands commands = pad.Step(Dt);
            Assert.Less(commands.Spin, -0.9f, "pushed for the jump, however long it waited");
            Assert.IsFalse(commands.FlipForward, "the tuck is only a tuck");
        }

        [Test]
        public void AStickPushedJustBeforeALip_WithNoJump_IsStillHeldBack()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            for (int i = 0; i < 30; i++) pad.Step(Dt);
            Push(pad, 1, 0.75f, 0.6f);
            pad.Step(Dt);
            pad.SetContext(true, true, false);
            TouchCommands commands = pad.Step(Dt);
            Assert.AreEqual(0f, commands.Spin);
            Assert.IsFalse(commands.FlipForward);
        }

        [Test]
        public void ALightPushAtTakeOff_IsNotHeldBack()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Push(pad, 1, 0.28f, 0f);
            pad.Step(Dt);

            pad.SetContext(true, true, false);
            Assert.AreEqual(TouchPad.Curve(0.28f), pad.Step(Dt).Spin, 1e-4f);
        }

        [Test]
        public void TheTakeOffGuards_ClearOnLanding_AndWhenTheThumbLifts()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Push(pad, 1, 0.75f, 0f);
            pad.Step(Dt);

            pad.SetContext(true, true, false);
            Assert.AreEqual(0f, pad.Step(Dt).Spin);

            // Landed: steering as ever, and the next take-off with the stick still over is held back again
            pad.SetContext(true, false, false);
            Assert.AreEqual(1f, pad.Step(Dt).Steer, 1e-4f);
            pad.SetContext(true, true, false);
            Assert.AreEqual(0f, pad.Step(Dt).Spin);

            // A thumb that lifts and lands again in the air spins straight away
            pad.FingerUp(1, StickX + 0.75f * R, StickY);
            pad.Step(Dt);
            pad.FingerDown(2, StickX, StickY);
            Push(pad, 2, 0.75f, 0f);
            Assert.AreEqual(1f, pad.Step(Dt).Spin, 1e-4f);
        }

        #endregion

        #region Buttons

        [Test]
        public void Jump_PressesThenHoldsThenReleases()
        {
            TouchPad pad = Pad();
            Down(pad, 2, JumpRect);
            TouchCommands commands = pad.Step(Dt);
            Assert.IsTrue(commands.JumpPressed);
            Assert.IsTrue(commands.JumpHeld);
            Assert.IsFalse(commands.JumpReleased);
            Assert.IsTrue(pad.View.Jump);
            Assert.IsTrue(pad.View.IsDown(TouchButton.Jump));

            commands = pad.Step(Dt);
            Assert.IsFalse(commands.JumpPressed);
            Assert.IsTrue(commands.JumpHeld);

            Up(pad, 2, JumpRect);
            commands = pad.Step(Dt);
            Assert.IsFalse(commands.JumpHeld);
            Assert.IsTrue(commands.JumpReleased);
            Assert.IsFalse(pad.View.Jump);

            Assert.IsFalse(pad.Step(Dt).JumpReleased);
        }

        [Test]
        public void AJumpTapBetweenTwoFrames_StillPressesAndReleases()
        {
            TouchPad pad = Pad();
            Down(pad, 2, JumpRect);
            Up(pad, 2, JumpRect);

            TouchCommands commands = pad.Step(Dt);
            Assert.IsTrue(commands.JumpPressed);
            Assert.IsTrue(commands.JumpReleased);
            Assert.IsFalse(commands.JumpHeld);
        }

        [Test]
        public void Jump_ReleasesWhereverTheFingerLifts()
        {
            TouchPad pad = Pad();
            Down(pad, 2, JumpRect);
            pad.Step(Dt);

            // Slid off the button onto the slope: still the jump, and it never turns the view
            pad.FingerMove(2, SlopeX, SlopeY);
            TouchCommands commands = pad.Step(Dt);
            Assert.IsTrue(commands.JumpHeld);
            Assert.AreEqual(0f, commands.LookYaw);
            Assert.IsFalse(commands.Looking);

            pad.FingerUp(2, SlopeX, SlopeY);
            Assert.IsTrue(pad.Step(Dt).JumpReleased);
        }

        [Test]
        public void Grab_HoldsAGrab_AndEachNewPressTakesTheNext()
        {
            TouchPad pad = Pad();
            int[] grabs = { 1, 2, 3, 4, 1 };
            for (int i = 0; i < grabs.Length; i++)
            {
                Down(pad, 3, GrabRect);
                Assert.AreEqual(grabs[i], pad.Step(Dt).Grab);
                Assert.AreEqual(grabs[i], pad.Step(Dt).Grab, "held");
                Up(pad, 3, GrabRect);
                Assert.AreEqual(0, pad.Step(Dt).Grab);
            }
        }

        [Test]
        public void AGrabTapBetweenTwoFrames_StillGrabsForAFrame()
        {
            TouchPad pad = Pad();
            Down(pad, 3, GrabRect);
            Up(pad, 3, GrabRect);
            Assert.AreEqual(1, pad.Step(Dt).Grab);
            Assert.AreEqual(0, pad.Step(Dt).Grab);
        }

        [Test]
        public void Snowballs_GoWhenTheFingerLifts()
        {
            TouchPad pad = Pad();
            Down(pad, 4, ThrowRect);
            TouchCommands commands = pad.Step(Dt);
            Assert.IsFalse(commands.ThrowPressed);
            Assert.IsFalse(commands.ThrowHeld);
            Assert.IsTrue(pad.View.Throw);

            Up(pad, 4, ThrowRect);
            commands = pad.Step(Dt);
            Assert.IsTrue(commands.ThrowPressed);
            Assert.IsTrue(commands.ThrowHeld);
            Assert.IsFalse(commands.AimHeld);

            commands = pad.Step(Dt);
            Assert.IsFalse(commands.ThrowPressed);
            Assert.IsFalse(commands.ThrowHeld);
        }

        [Test]
        public void ATap_TossesShort_AHeldFingerThrowsFar_AndNeverGoesBeforeTheLift()
        {
            float Lift(float seconds, bool aiming, out bool aimed)
            {
                TouchPad pad = Pad();
                float x = CentreX(ThrowRect), y = CentreY(ThrowRect);
                pad.FingerDown(4, x, y);
                if (aiming) pad.FingerMove(4, x - 60f, y);
                for (int i = 0; i < (int)Math.Round(seconds / Dt); i++)
                {
                    TouchCommands held = pad.Step(Dt);
                    Assert.IsFalse(held.ThrowPressed, "it waits for the lift, however long");
                    Assert.IsTrue(held.ThrowCharging, "the arm is drawn back");
                }
                pad.FingerUp(4, aiming ? x - 60f : x, y);
                TouchCommands lifted = pad.Step(Dt);
                Assert.IsTrue(lifted.ThrowPressed);
                Assert.IsFalse(lifted.ThrowCharging);
                aimed = lifted.AimHeld;
                return lifted.ThrowStrength;
            }

            Assert.AreEqual(0f, Lift(0f, false, out _), "down and up between two frames");
            Assert.AreEqual(0f, Lift(0.1f, false, out _), "a tap");
            Assert.AreEqual(ThrowCharge.Strength(0.3f), Lift(0.3f, false, out _), 0.01f);
            Assert.That(ThrowCharge.Strength(0.3f), Is.InRange(0.4f, 0.7f), "about half way");
            Assert.AreEqual(1f, Lift(0.6f, false, out bool quick), "held: a full throw");
            Assert.IsFalse(quick);
            Assert.AreEqual(1f, Lift(3f, true, out bool aimed), "taking its time to aim keeps it full");
            Assert.IsTrue(aimed);
            Assert.AreEqual(ThrowCharge.Strength(0.2f), Lift(0.2f, true, out _), 0.01f, "a quick aimed throw is a lighter one");
        }

        [Test]
        public void ASecondThrow_StartsItsOwnCharge()
        {
            TouchPad pad = Pad();
            Down(pad, 4, ThrowRect);
            for (int i = 0; i < 60; i++) pad.Step(Dt);
            Up(pad, 4, ThrowRect);
            Assert.AreEqual(1f, pad.Step(Dt).ThrowStrength);
            Down(pad, 4, ThrowRect);
            pad.Step(Dt);
            Up(pad, 4, ThrowRect);
            Assert.AreEqual(0f, pad.Step(Dt).ThrowStrength);
        }

        [Test]
        public void DraggingThrowFarEnough_Aims_TurnsTheView_AndThrowsSteadyOnTheLift()
        {
            TouchPad pad = Pad();
            float x = CentreX(ThrowRect);
            float y = CentreY(ThrowRect);
            pad.FingerDown(4, x, y);

            pad.FingerMove(4, x - 20f, y);
            TouchCommands commands = pad.Step(Dt);
            Assert.IsFalse(commands.AimHeld, "a little wobble is still a tap");
            Assert.IsFalse(commands.Looking);
            Assert.AreEqual(0f, commands.LookYaw);

            pad.FingerMove(4, x - 31f, y);
            commands = pad.Step(Dt);
            Assert.IsTrue(commands.AimHeld);
            Assert.IsTrue(commands.Looking);
            Assert.IsTrue(pad.View.Aiming);
            Assert.IsFalse(commands.ThrowPressed);

            pad.FingerMove(4, x - 81f, y + 10f);
            commands = pad.Step(Dt);
            Assert.AreEqual(-50f * TouchPad.LookDegreesPerUnit, commands.LookYaw, 1e-3f);
            Assert.AreEqual(10f * TouchPad.LookDegreesPerUnit, commands.LookPitch, 1e-3f);

            pad.FingerUp(4, x - 81f, y + 10f);
            commands = pad.Step(Dt);
            Assert.IsTrue(commands.ThrowPressed);
            Assert.IsTrue(commands.ThrowHeld);
            Assert.IsTrue(commands.AimHeld, "the throw goes with the aim's steady hand");
            Assert.IsFalse(commands.Looking);

            Assert.IsFalse(pad.Step(Dt).AimHeld);
        }

        [Test]
        public void Pellets_FireFromThePress_WhileHeld_AndNotOnTheLift()
        {
            TouchPad pad = Pad(pellets: true);
            Down(pad, 4, ThrowRect);
            TouchCommands commands = pad.Step(Dt);
            Assert.IsTrue(commands.ThrowPressed);
            Assert.IsTrue(commands.ThrowHeld);
            Assert.AreEqual(1f, commands.ThrowStrength, "a pellet goes at full speed");
            Assert.IsFalse(commands.ThrowCharging, "and charges nothing");

            commands = pad.Step(Dt);
            Assert.IsFalse(commands.ThrowPressed);
            Assert.IsTrue(commands.ThrowHeld);

            Up(pad, 4, ThrowRect);
            commands = pad.Step(Dt);
            Assert.IsFalse(commands.ThrowPressed);
            Assert.IsFalse(commands.ThrowHeld);
        }

        [Test]
        public void APelletTapBetweenTwoFrames_StillFires()
        {
            TouchPad pad = Pad(pellets: true);
            Down(pad, 4, ThrowRect);
            Up(pad, 4, ThrowRect);
            Assert.IsTrue(pad.Step(Dt).ThrowPressed);
        }

        [Test]
        public void ViewAndPause_ActAsTheyArePressed()
        {
            TouchPad pad = Pad();
            Down(pad, 6, ViewRect);
            TouchCommands commands = pad.Step(Dt);
            Assert.IsTrue(commands.ViewToggled);
            Assert.IsFalse(pad.PauseTapped);
            Assert.IsTrue(pad.View.View);
            Assert.IsFalse(pad.Step(Dt).ViewToggled, "held, it does not swap again");
            Up(pad, 6, ViewRect);
            pad.Step(Dt);

            Down(pad, 7, PauseRect);
            commands = pad.Step(Dt);
            Assert.IsTrue(pad.PauseTapped);
            Assert.IsFalse(commands.ViewToggled);
            Assert.IsTrue(pad.View.Pause);
            pad.Step(Dt);
            Assert.IsFalse(pad.PauseTapped);
        }

        [Test]
        public void ALiftNeverHeardAbout_IsTakenBeforeTheSameFingerLandsAgain()
        {
            TouchPad pad = Pad();
            Down(pad, 2, JumpRect);
            pad.Step(Dt);

            Down(pad, 2, JumpRect);
            TouchCommands commands = pad.Step(Dt);
            Assert.IsTrue(commands.JumpReleased);
            Assert.IsTrue(commands.JumpPressed);
            Assert.IsTrue(commands.JumpHeld);
        }

        #endregion

        #region Looking round

        [Test]
        public void AFingerOnTheSlope_TurnsTheViewByTheDegreesItIsDragged()
        {
            TouchPad pad = Pad();
            pad.FingerDown(5, SlopeX, SlopeY);
            TouchCommands commands = pad.Step(Dt);
            Assert.IsTrue(commands.Looking);
            Assert.AreEqual(0f, commands.LookYaw);

            // Right turns right, down looks down
            pad.FingerMove(5, SlopeX + 50f, SlopeY - 25f);
            commands = pad.Step(Dt);
            Assert.AreEqual(10f, commands.LookYaw, 1e-4f);
            Assert.AreEqual(-5f, commands.LookPitch, 1e-4f);

            // Several moves in a frame add up
            pad.FingerMove(5, SlopeX + 60f, SlopeY - 25f);
            pad.FingerMove(5, SlopeX + 70f, SlopeY - 15f);
            commands = pad.Step(Dt);
            Assert.AreEqual(4f, commands.LookYaw, 1e-4f);
            Assert.AreEqual(2f, commands.LookPitch, 1e-4f);

            // Resting, it still holds the view
            commands = pad.Step(Dt);
            Assert.IsTrue(commands.Looking);
            Assert.AreEqual(0f, commands.LookYaw);

            pad.FingerUp(5, SlopeX + 70f, SlopeY - 15f);
            Assert.IsFalse(pad.Step(Dt).Looking);
        }

        #endregion

        #region Fingers

        [Test]
        public void ASecondFingerOnAControlAlreadyHeld_IsIgnoredUntilItLifts()
        {
            TouchPad pad = Pad();
            Down(pad, 1, JumpRect);
            pad.Step(Dt);
            Down(pad, 2, JumpRect);
            Assert.IsFalse(pad.Step(Dt).JumpPressed);
            Up(pad, 2, JumpRect);
            TouchCommands commands = pad.Step(Dt);
            Assert.IsFalse(commands.JumpReleased);
            Assert.IsTrue(commands.JumpHeld);

            // A second thumb in the zone does not steer, even once the first lifts
            pad.FingerDown(3, StickX, StickY);
            pad.FingerDown(4, StickX + 100f, StickY - 100f);
            pad.FingerMove(4, StickX + 100f + R, StickY - 100f);
            Assert.AreEqual(0f, pad.Step(Dt).Steer);
            pad.FingerUp(3, StickX, StickY);
            pad.FingerMove(4, StickX + 100f - R, StickY - 100f);
            Assert.AreEqual(0f, pad.Step(Dt).Steer);

            // A second finger on the slope does not turn the view
            pad.FingerDown(5, SlopeX, SlopeY);
            pad.FingerDown(6, SlopeX + 100f, SlopeY);
            pad.FingerMove(6, SlopeX + 150f, SlopeY);
            Assert.AreEqual(0f, pad.Step(Dt).LookYaw);
        }

        [Test]
        public void AFingerThatLandsWhileTheControlsAreOff_IsIgnoredUntilItLifts()
        {
            TouchPad pad = Pad();
            pad.SetContext(false, false, false);
            Down(pad, 1, JumpRect);
            Assert.IsFalse(pad.Step(Dt).JumpPressed);

            pad.SetContext(true, false, false);
            TouchCommands commands = pad.Step(Dt);
            Assert.IsFalse(commands.JumpHeld);
            Up(pad, 1, JumpRect);
            Assert.IsFalse(pad.Step(Dt).JumpReleased);

            Down(pad, 2, JumpRect);
            Assert.IsTrue(pad.Step(Dt).JumpPressed, "the next press works");
        }

        [Test]
        public void GoingOff_DropsEverythingHeld_WithNoReleaseAndNoThrow()
        {
            TouchPad pad = Pad();
            Down(pad, 1, JumpRect);
            pad.FingerDown(2, StickX, StickY);
            Push(pad, 2, 1f, 0f);
            Down(pad, 3, ThrowRect);
            pad.FingerMove(3, CentreX(ThrowRect) - 40f, CentreY(ThrowRect));
            TouchCommands commands = pad.Step(Dt);
            Assert.IsTrue(commands.JumpHeld && commands.AimHeld);

            pad.SetContext(false, false, false);
            commands = pad.Step(Dt);
            Assert.IsFalse(commands.JumpHeld || commands.JumpReleased);
            Assert.IsFalse(commands.ThrowPressed || commands.AimHeld || commands.Looking);
            Assert.AreEqual(0f, commands.Steer);

            // On again with the fingers still down: they stay ignored, and lifting them does nothing
            pad.SetContext(true, false, false);
            Push(pad, 2, -1f, 0f);
            Assert.AreEqual(0f, pad.Step(Dt).Steer);
            Up(pad, 1, JumpRect);
            Up(pad, 3, ThrowRect);
            commands = pad.Step(Dt);
            Assert.IsFalse(commands.JumpReleased);
            Assert.IsFalse(commands.ThrowPressed);
        }

        [Test]
        public void Forget_DropsAChargingJump_WithoutJumping()
        {
            TouchPad pad = Pad();
            Down(pad, 1, JumpRect);
            pad.Step(Dt);

            pad.Forget();
            TouchCommands commands = pad.Step(Dt);
            Assert.IsFalse(commands.JumpHeld);
            Assert.IsFalse(commands.JumpReleased);

            Up(pad, 1, JumpRect);
            Assert.IsFalse(pad.Step(Dt).JumpReleased);
        }

        [Test]
        public void Forget_AlsoDropsPressesNotYetStepped()
        {
            TouchPad pad = Pad();
            Down(pad, 1, JumpRect);
            Down(pad, 2, PauseRect);
            pad.Forget();

            Assert.IsFalse(pad.Step(Dt).JumpPressed);
            Assert.IsFalse(pad.PauseTapped);
        }

        #endregion

        #region Which control a finger lands on

        [Test]
        public void Buttons_ReachALittlePastTheirEdge()
        {
            TouchPad pad = Pad();
            float half = 0.5f * JumpRect.W;
            Assert.AreEqual(TouchTarget.Jump, pad.TargetAt(CentreX(JumpRect) + 1.1f * half, CentreY(JumpRect)));
            Assert.AreEqual(TouchTarget.Look, pad.TargetAt(CentreX(JumpRect) + 1.2f * half, CentreY(JumpRect)));
        }

        [Test]
        public void WhereTwoButtonsReach_TheNearestCentreWins_AndATieGoesToTheOneTriedFirst()
        {
            var pad = new TouchPad();
            var jump = new UiRect(900f, 400f, 200f, 200f);     // centre (1000, 500)
            var grab = new UiRect(1080f, 400f, 200f, 200f);    // centre (1180, 500)
            var view = new UiRect(450f, 750f, 100f, 100f);     // centre (500, 800)
            var pause = new UiRect(550f, 750f, 100f, 100f);    // centre (600, 800)
            pad.SetLayout(new UiRect(0f, 0f, 300f, 300f), Home, new[] { jump, grab, default, view, pause }, R);
            pad.SetContext(true, false, false);

            Assert.AreEqual(TouchTarget.Jump, pad.TargetAt(1085f, 500f));
            Assert.AreEqual(TouchTarget.Grab, pad.TargetAt(1095f, 500f));
            Assert.AreEqual(TouchTarget.Jump, pad.TargetAt(1090f, 500f));
            Assert.AreEqual(TouchTarget.Pause, pad.TargetAt(550f, 800f));
            Assert.AreEqual(TouchTarget.View, pad.TargetAt(540f, 800f));
        }

        [Test]
        public void Buttons_BeatTheStickZone_AndTheRestOfTheScreenLooks()
        {
            var pad = new TouchPad();
            var grab = new UiRect(300f, 300f, 160f, 160f);     // inside the zone
            pad.SetLayout(Zone, Home, new[] { JumpRect, grab, ThrowRect, ViewRect, PauseRect }, R);
            pad.SetContext(true, false, false);

            Assert.AreEqual(TouchTarget.Grab, pad.TargetAt(380f, 380f));
            Assert.AreEqual(TouchTarget.Stick, pad.TargetAt(700f, 700f));
            Assert.AreEqual(TouchTarget.Look, pad.TargetAt(SlopeX, SlopeY));
            Assert.AreEqual(TouchTarget.Throw, pad.TargetAt(CentreX(ThrowRect), CentreY(ThrowRect)));
            Assert.AreEqual(TouchTarget.View, pad.TargetAt(CentreX(ViewRect), CentreY(ViewRect)));
        }

        [Test]
        public void ButtonsLeftOutOfTheLayout_TakeNoFingers()
        {
            var pad = new TouchPad();
            pad.SetLayout(Zone, Home, new[] { JumpRect }, R);
            pad.SetContext(true, false, false);

            Assert.AreEqual(TouchTarget.Jump, pad.TargetAt(CentreX(JumpRect), CentreY(JumpRect)));
            Assert.AreEqual(TouchTarget.Look, pad.TargetAt(CentreX(PauseRect), CentreY(PauseRect)));
            Assert.AreEqual(TouchTarget.Stick, pad.TargetAt(0f, 0f), "nor does an empty rectangle at the corner");
        }

        #endregion
    }
}
