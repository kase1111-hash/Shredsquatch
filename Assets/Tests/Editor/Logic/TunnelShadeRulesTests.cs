using System;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The light in a tunnel (TunnelShadeRules): dimmer than the day at every hour, blue in snow and ice and warm in a mine, never
    /// black at night, and eased in and out.
    /// </summary>
    [TestFixture]
    public class TunnelShadeRulesTests
    {
        private const float Dt = 1f / 60f;

        private static readonly UnderKind[] Tunnels = { UnderKind.SnowTunnel, UnderKind.IceTunnel, UnderKind.Mine };

        private static float Grey(SkyColor c) => 0.3f * c.R + 0.59f * c.G + 0.11f * c.B;

        [Test]
        public void EveryTunnel_IsDimAtEveryHour_AndNeverBlack()
        {
            foreach (UnderKind kind in Tunnels)
            {
                TunnelLook look = TunnelShadeRules.Of(kind);
                for (float km = 0f; km < 40f; km += 0.5f)
                {
                    SkyState sky = SkyModel.Evaluate(km, false);
                    SkyColor inside = TunnelShadeRules.Ambient(sky.Ambient, look, 1f);
                    string at = kind + " at " + km + " km";
                    Assert.That(Grey(inside), Is.GreaterThan(0.18f), at + ": the way is seen");
                    Assert.That(Grey(inside), Is.LessThan(Math.Max(0.32f, 0.75f * Grey(sky.Ambient))), at + ": dimmer than the day");
                    Assert.That(TunnelShadeRules.Sight(sky.Visibility, look, 1f), Is.InRange(look.Near, look.Far), at);

                    SkyColor haze = TunnelShadeRules.Haze(sky.Horizon, look, 1f);
                    Assert.That(Grey(haze), Is.LessThan(0.4f), at + ": no bright mist in the dark");
                    if (kind == UnderKind.Mine)
                    {
                        Assert.That(inside.R, Is.GreaterThan(inside.B), at + ": warm");
                    }
                    else
                    {
                        Assert.That(inside.B, Is.GreaterThan(inside.R + 0.1f), at + ": blue");
                        Assert.That(haze.B, Is.GreaterThan(haze.R + 0.1f), at + ": blue haze");
                    }
                }
                Assert.That(look.Sun, Is.LessThan(0.3f), kind + ": hardly a trace of the sun");
            }
        }

        [Test]
        public void OutsideATunnel_NothingIsTouched()
        {
            TunnelLook look = TunnelShadeRules.Of(UnderKind.SnowTunnel);
            var c = new SkyColor(0.3f, 0.5f, 0.9f);
            SkyColor ambient = TunnelShadeRules.Ambient(c, look, 0f), haze = TunnelShadeRules.Haze(c, look, 0f);
            Assert.That(ambient.R, Is.EqualTo(c.R));
            Assert.That(ambient.B, Is.EqualTo(c.B));
            Assert.That(haze.G, Is.EqualTo(c.G));
            Assert.That(TunnelShadeRules.Sight(900f, look, 0f), Is.EqualTo(900f));
            Assert.That(TunnelShadeRules.Left(look.Sun, 0f), Is.EqualTo(1f));
        }

        [Test]
        public void TheShade_TakesItsSeconds_BothWays_WithoutAJump()
        {
            var shade = new TunnelShade();
            shade.Step(UnderKind.None, 0f, Dt, true);
            Assert.That(shade.Depth, Is.EqualTo(0f));

            Assert.That(Ease(shade, UnderKind.SnowTunnel, 1f), Is.EqualTo(TunnelShadeRules.EaseSeconds).Within(2f * Dt));
            Assert.That(shade.Depth, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(Ease(shade, UnderKind.None, 0f), Is.EqualTo(TunnelShadeRules.EaseSeconds).Within(2f * Dt));
            Assert.That(shade.Depth, Is.EqualTo(0f).Within(1e-3f));

            shade.Step(UnderKind.Mine, 1f, Dt, true);
            Assert.That(shade.Depth, Is.EqualTo(1f), "a cut goes at once");
            shade.Step(UnderKind.Mine, 1f, 0f, false);
            Assert.That(shade.Depth, Is.EqualTo(1f), "a pause changes nothing");
            for (int i = 0; i < 60; i++) shade.Step(UnderKind.Mine, 0.5f, Dt, false);
            Assert.That(shade.Depth, Is.EqualTo(0.5f).Within(1e-3f), "half the shade at a mouth");
        }

        private static float Ease(TunnelShade shade, UnderKind kind, float to)
        {
            float last = shade.Depth;
            int frames = 0;
            while (Math.Abs(shade.Depth - to) > 1e-4f && frames++ < 600)
            {
                shade.Step(kind, 1f, Dt, false);
                Assert.That(Math.Abs(shade.Depth - last), Is.LessThan(0.08f));
                last = shade.Depth;
            }
            return frames * Dt;
        }

        [Test]
        public void FromOneTunnelIntoAnother_TheLookGoesOverInSteps()
        {
            var shade = new TunnelShade();
            shade.Step(UnderKind.IceTunnel, 1f, Dt, true);
            float last = shade.Look.Tint.B, mine = TunnelShadeRules.Of(UnderKind.Mine).Tint.B;
            for (int i = 0; i < 120; i++)
            {
                shade.Step(UnderKind.Mine, 1f, Dt, false);
                Assert.That(shade.Look.Tint.B, Is.InRange(mine - 1e-3f, last + 1e-4f));
                Assert.That(last - shade.Look.Tint.B, Is.LessThan(0.1f));
                last = shade.Look.Tint.B;
            }
            Assert.That(last, Is.EqualTo(mine).Within(1e-3f));

            // Out, and later into another: its own light from the first frame, there is no shade to see it change in
            for (int i = 0; i < 60; i++) shade.Step(UnderKind.None, 0f, Dt, false);
            shade.Step(UnderKind.SnowTunnel, 1f, Dt, false);
            Assert.That(shade.Look.Tint.B, Is.EqualTo(TunnelShadeRules.Of(UnderKind.SnowTunnel).Tint.B));
        }
    }
}
