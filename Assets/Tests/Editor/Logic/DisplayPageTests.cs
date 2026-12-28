using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The settings' DISPLAY page and the FPS counter, in all four versions on every shape of canvas.
    /// (PhoneLayoutTests and UiLayoutTests check the page as they do every other: fingertip rows,
    /// text sizes, footers, the same nodes in each version.)
    /// </summary>
    [TestFixture]
    public class DisplayPageTests
    {
        private const float RowLabelPadding = 24f;
        private static readonly bool[] Versions = { false, true };

        private struct Canvas
        {
            public float W, H;
            public override string ToString() => W.ToString("0") + "x" + H.ToString("0");
        }

        /// <summary>Every canvas the game can get of this shape (as PhoneLayoutTests' sweep), and the usual one.</summary>
        private static List<Canvas> Canvases(UiFormat format)
        {
            const float area = UiLayoutSolver.ReferenceWidth * UiLayoutSolver.ReferenceHeight;
            var all = new List<Canvas>();
            if (format == UiFormat.Wide)
            {
                all.Add(new Canvas { W = 1920f, H = 1080f });
                for (float h = 1288f; h >= UiLayoutSolver.WideMinHeight; h -= 16f) all.Add(new Canvas { W = area / h, H = h });
                all.Add(new Canvas { W = area / UiLayoutSolver.WideMinHeight, H = UiLayoutSolver.WideMinHeight });
                all.Add(new Canvas { W = 2600f, H = UiLayoutSolver.WideMinHeight });
            }
            else
            {
                for (float h = 1290f; h <= 2304f; h += 16f) all.Add(new Canvas { W = Math.Max(UiLayoutSolver.TallMinWidth, area / h), H = h });
                all.Add(new Canvas { W = UiLayoutSolver.TallMinWidth, H = 2700f });
            }
            return all;
        }

        private static float BoldWidth(string text, int size) => text.Length * size * 0.62f;

        [Test]
        public void DisplayAndBack_ShareTheSettingsLastRow()
        {
            string[] items = MenuLayout.SettingsItems;
            Assert.AreEqual(MenuLayout.SetDisplay, items[items.Length - 2]);
            Assert.AreEqual(MenuLayout.SetBack, items[items.Length - 1], "BACK stays the last");

            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            foreach (bool phone in Versions)
            {
                UiScreen settings = MenuLayout.BuildSettings(format, phone);
                foreach (Canvas c in Canvases(format))
                {
                    string at = format + (phone ? " phone " : " ") + c;
                    Dictionary<string, UiRect> r = UiLayoutSolver.Solve(settings, c.W, c.H);
                    UiRect display = r[MenuLayout.SetDisplay], back = r[MenuLayout.SetBack], trail = r[MenuLayout.SetTrail];
                    Assert.AreEqual(back.Y, display.Y, 0.01f, at);
                    Assert.AreEqual(back.H, display.H, 0.01f, at);
                    Assert.AreEqual(back.W, display.W, 0.01f, at);
                    Assert.Less(display.Right, back.X, at + ": DISPLAY at the left");
                    Assert.AreEqual(trail.X, display.X, 0.01f, at + ": as wide as the row over them");
                    Assert.AreEqual(trail.Right, back.Right, 0.01f, at);
                    Assert.AreEqual(trail.H, back.H, 0.01f, at);
                }
            }
        }

        [Test]
        public void TheRows_HoldTheirWordsApart_AndTheHintsFit()
        {
            var hints = new List<string>
            {
                DisplayText.CounterHint, DisplayText.EdgesHint(true), DisplayText.EdgesHint(false),
                DisplayText.ViewHint(true), DisplayText.ViewHint(false), DisplayText.MotionHint(true), DisplayText.MotionHint(false),
                DisplayText.FogHint, DisplayText.WeatherHint(WeatherChoice.Natural, true)
            };
            foreach (WeatherChoice weather in Enum.GetValues(typeof(WeatherChoice))) hints.Add(DisplayText.WeatherHint(weather, false));
            foreach (int limit in FrameRateRules.Limits)
            foreach (double screen in new[] { 0.0, 59.94, 60.0, 143.98, 165.0, 9999.0 })
            foreach (bool browser in Versions)
            {
                hints.Add(DisplayText.LimitHint(limit, screen, browser));
            }

            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            foreach (bool phone in Versions)
            {
                UiScreen page = MenuLayout.BuildDisplay(format, phone);
                foreach (Canvas c in Canvases(format))
                {
                    string at = format + (phone ? " phone " : " ") + c;
                    Dictionary<string, UiRect> r = UiLayoutSolver.Solve(page, c.W, c.H);
                    var canvas = new UiRect(0f, 0f, c.W, c.H);

                    foreach (string id in MenuLayout.DisplayItems)
                    {
                        if (id == MenuLayout.DispBack) continue;
                        UiNode row = page.Find(id);
                        UiNode value = page.Find(id + MenuLayout.ValueSuffix);
                        float widest = 0f;
                        if (id == MenuLayout.DispView) widest = BoldWidth(DisplayText.View(true), value.FontSize);
                        else if (id == MenuLayout.DispMotion) widest = BoldWidth(DisplayText.Motion(true), value.FontSize);
                        else if (id == MenuLayout.DispWeather)
                        {
                            foreach (WeatherChoice w in Enum.GetValues(typeof(WeatherChoice))) widest = Math.Max(widest, BoldWidth(DisplayText.Weather(w), value.FontSize));
                        }
                        else if (id == MenuLayout.DispFog)
                        {
                            foreach (FogChoice f in Enum.GetValues(typeof(FogChoice))) widest = Math.Max(widest, BoldWidth(DisplayText.Fog(f), value.FontSize));
                        }
                        else if (id != MenuLayout.DispLimit) widest = BoldWidth(DisplayText.OnOff(false), value.FontSize);
                        else foreach (int limit in FrameRateRules.Limits) widest = Math.Max(widest, BoldWidth(DisplayText.Limit(limit), value.FontSize));
                        Assert.LessOrEqual(widest, r[value.Id].W, at);
                        Assert.Less(r[id].X + RowLabelPadding + BoldWidth(row.Text, row.FontSize) + 16f, r[value.Id].Right - widest, at + ": " + id);
                        Assert.IsTrue(r[id].Inside(canvas), at);
                    }

                    UiNode hint = page.Find(MenuLayout.DispHint);
                    int lines = format == UiFormat.Tall ? 2 : 1;
                    Assert.AreEqual(format == UiFormat.Tall, hint.Wrap, at);
                    foreach (string line in hints)
                    {
                        Assert.LessOrEqual(line.Length * hint.FontSize * 0.5f, lines * r[hint.Id].W, at + ": " + line);
                    }

                    // Title, rows, hint, footer, top to bottom
                    foreach (string id in MenuLayout.DisplayItems)
                    {
                        Assert.GreaterOrEqual(r[MenuLayout.DispTitle].Y, r[id].Top, at + ": " + id);
                        Assert.LessOrEqual(r[MenuLayout.DispHint].Top, r[id].Y, at + ": " + id);
                    }
                    Assert.LessOrEqual(r[MenuLayout.DispTitle].Top, c.H, at);
                    Assert.GreaterOrEqual(r[MenuLayout.DispHint].Y, r[MenuLayout.DispNavHint].Top, at);
                }
            }
        }

        [Test]
        public void TheWords()
        {
            Assert.AreEqual("<  60  >", DisplayText.Limit(60));
            Assert.AreEqual("<  240  >", DisplayText.Limit(240));
            Assert.AreEqual("ON", DisplayText.Counter(true));
            Assert.AreEqual("OFF", DisplayText.Counter(false));
            Assert.AreEqual("ON", DisplayText.OnOff(true));
            Assert.AreEqual("<  OWN EYES  >", DisplayText.View(false));
            Assert.AreEqual("<  BEHIND THE RIDER  >", DisplayText.View(true));
            Assert.AreEqual("<  FULL  >", DisplayText.Motion(false));
            Assert.AreEqual("<  CALM  >", DisplayText.Motion(true));
            Assert.AreEqual("<  NATURAL  >", DisplayText.Weather(WeatherChoice.Natural));
            Assert.AreEqual("<  SNOWSTORM  >", DisplayText.Weather(WeatherChoice.Snowstorm));
            Assert.AreEqual("<  NATURAL  >", DisplayText.Fog(FogChoice.Natural));
            Assert.AreEqual("<  DENSE  >", DisplayText.Fog(FogChoice.Dense));
            Assert.AreEqual(DisplayText.SnowstormHint, DisplayText.WeatherHint(WeatherChoice.Snowstorm, false));
            Assert.AreEqual(DisplayText.StormModeHint, DisplayText.WeatherHint(WeatherChoice.Clear, true), "a run of it keeps its own weather");
            Assert.AreEqual(DisplayText.MotionCalmHint, DisplayText.MotionHint(true));
            Assert.AreEqual(DisplayText.ViewTouchHint, DisplayText.ViewHint(true));
            Assert.AreEqual(DisplayText.EdgesOnHint, DisplayText.EdgesHint(true));
            Assert.AreEqual(DisplayText.EdgesOffHint, DisplayText.EdgesHint(false));
            Assert.AreEqual(DisplayText.DefaultLimitHint, DisplayText.LimitHint(60, 60.0, false));
            Assert.AreEqual("Your screen shows 60 a second, so you will see no more", DisplayText.LimitHint(120, 59.94, false));
            Assert.AreEqual("Your screen shows 144 a second, so you will see no more", DisplayText.LimitHint(240, 143.98, false));
            Assert.AreEqual(DisplayText.FastHint, DisplayText.LimitHint(120, 119.88, false), "a screen of 120 by name");
            Assert.AreEqual(DisplayText.FastHint, DisplayText.LimitHint(120, 0.0, false), "not known");
            Assert.AreEqual(DisplayText.BrowserHint, DisplayText.LimitHint(240, 0.0, true));
        }

        [Test]
        public void TheWeatherAndTheFog_AreTheLastRowsBeforeBack_AndEachChoiceHasItsOwnWords()
        {
            string[] items = MenuLayout.DisplayItems;
            Assert.AreEqual(new[] { MenuLayout.DispWeather, MenuLayout.DispFog, MenuLayout.DispBack }, new[] { items[items.Length - 3], items[items.Length - 2], items[items.Length - 1] });

            var words = new HashSet<string>();
            var hints = new HashSet<string>();
            foreach (WeatherChoice weather in Enum.GetValues(typeof(WeatherChoice)))
            {
                Assert.IsTrue(words.Add(DisplayText.Weather(weather)), weather.ToString());
                Assert.IsTrue(hints.Add(DisplayText.WeatherHint(weather, false)), weather.ToString());
            }
            words.Clear();
            foreach (FogChoice fog in Enum.GetValues(typeof(FogChoice))) Assert.IsTrue(words.Add(DisplayText.Fog(fog)), fog.ToString());
        }

        [Test]
        public void TheCounter_IsReadable_AndInsideTheScreen()
        {
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            foreach (bool phone in Versions)
            foreach (bool menu in Versions)
            {
                UiScreen fps = FpsLayout.Build(format, phone, menu);
                Assert.AreEqual(1, fps.Nodes.Count);
                UiNode node = fps.Find(FpsLayout.Counter);
                Assert.AreEqual((FpsMeter.Most + " FPS").Length, FpsLayout.Longest);
                Assert.LessOrEqual(FpsLayout.Longest * node.FontSize * 0.62f, node.W, "9999 FPS");
                Assert.GreaterOrEqual(node.H, 1.15f * node.FontSize);
                if (phone) Assert.GreaterOrEqual(node.FontSize, format == UiFormat.Tall ? 31 : 30, "10 px on the smallest phone");
                foreach (Canvas c in Canvases(format))
                {
                    Assert.IsTrue(UiLayoutSolver.Solve(fps, c.W, c.H)[node.Id].Inside(new UiRect(0f, 0f, c.W, c.H)), format + " " + c);
                }
            }
        }

        [Test]
        public void TheCounter_CoversNothing_WhileRiding()
        {
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            foreach (bool phone in Versions)
            {
                UiScreen fps = FpsLayout.Build(format, phone, false);
                foreach (UiScreen over in new[] { HudLayout.Build(format, phone), TouchLayout.Build(format) })
                foreach (Canvas c in Canvases(format))
                {
                    // Everything the HUD can show, hidden or not, but the vignette, which is the whole screen
                    UiRect box = UiLayoutSolver.Solve(fps, c.W, c.H)[FpsLayout.Counter];
                    Dictionary<string, UiRect> r = UiLayoutSolver.Solve(over, c.W, c.H);
                    foreach (UiNode node in over.Nodes)
                    {
                        if (node.Kind == UiKind.Group || node.Id == HudLayout.Vignette) continue;
                        Assert.IsFalse(box.Overlaps(r[node.Id]), format + (phone ? " phone " : " ") + c + ": it covers " + node.Id);
                    }
                }
            }
        }

        [Test]
        public void TheCounter_CoversNoWordsOfAMenu()
        {
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            foreach (bool phone in Versions)
            {
                UiScreen fps = FpsLayout.Build(format, phone, true);
                foreach (UiScreen menu in new[]
                {
                    MenuLayout.BuildTitle(format, phone), MenuLayout.BuildPause(format, phone), MenuLayout.BuildGameOver(format, phone),
                    MenuLayout.BuildSettings(format, phone), MenuLayout.BuildDisplay(format, phone),
                    MenuLayout.BuildReceipt(format, phone), MenuLayout.BuildCredits(format, phone),
                    MenuLayout.BuildGear(format, phone), MenuLayout.BuildHat(format, phone),
                    MenuLayout.BuildTint(format, phone), MenuLayout.BuildPicture(format, phone),
                    MenuLayout.BuildRide(format, phone), MenuLayout.BuildShop(format, phone), MenuLayout.BuildTitle(format, phone, true),
                    MenuLayout.BuildFilm(format, phone),
                    MenuLayout.BuildHair(format, phone), MenuLayout.BuildGoggle(format, phone),
                    MenuLayout.BuildGlove(format, phone), MenuLayout.BuildBoots(format, phone),
                    MenuLayout.BuildCountIn(format, phone),
                    MenuLayout.BuildGlossary(format, phone), MenuLayout.BuildCard(format, phone),
                    MenuLayout.BuildSledCamp(format, phone)
                })
                foreach (Canvas c in Canvases(format))
                {
                    UiRect box = UiLayoutSolver.Solve(fps, c.W, c.H)[FpsLayout.Counter];
                    Dictionary<string, UiRect> r = UiLayoutSolver.Solve(menu, c.W, c.H);
                    foreach (UiNode node in menu.Nodes)
                    {
                        if (node.Kind == UiKind.Group || node.Id.EndsWith("Dim")) continue;

                        // What lies over the whole picture there has no words
                        if (node.Id == MenuLayout.FilmCard || node.Id == MenuLayout.FilmPad) continue;

                        // The credits roll by behind it: only what stands still must keep clear
                        if (menu.Name == "Credits" && node.Id != MenuLayout.CreditsSkip && node.Id != MenuLayout.CreditsNavHint) continue;

                        // A centred line's box reaches the sides of the screen; its words do not
                        UiRect drawn = r[node.Id];
                        if (node.Kind == UiKind.Text && node.Align == UiAlign.Center && !node.Wrap && !string.IsNullOrEmpty(node.Text))
                        {
                            float w = Math.Min(drawn.W, node.Text.Length * node.FontSize * (node.Bold ? 0.62f : 0.5f));
                            drawn = new UiRect(drawn.X + (drawn.W - w) * 0.5f, drawn.Y, w, drawn.H);
                        }
                        Assert.IsFalse(box.Overlaps(drawn), menu.Name + " " + format + (phone ? " phone " : " ") + c + ": it covers " + node.Id);
                    }
                }
            }
        }
    }
}
