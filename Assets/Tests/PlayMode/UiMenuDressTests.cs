using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Art;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// What the menus wear: the picture of the game's name in the place of the written one, and snow and hair on
    /// the rows, which follow the row's size and the cursor and take no clicks.
    /// </summary>
    [TestFixture]
    public class UiMenuDressTests
    {
        private Canvas _canvas;

        [SetUp]
        public void SetUp()
        {
            _canvas = UiFactory.CreateCanvas("Dress Canvas", 5);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvas.gameObject);
        }

        [UnityTest]
        public IEnumerator TheLetters_FillTheTitlesBox_AndFollowIt()
        {
            UiView view = UiFactory.Build(MenuLayout.BuildTitle(), _canvas.transform);
            Text written = view.Label("titleLogo");
            RawImage letters = TitlePicture.Over(written);
            yield return null;

            Assert.IsNotNull(letters);
            Assert.IsFalse(written.enabled, "the name once, not twice");
            Assert.IsFalse(letters.raycastTarget);
            Assert.AreSame(TitlePicture.Texture, letters.texture, "painted once");
            AssertFits(letters, view.Rect("titleLogo"));

            UiFactory.Relayout(view, MenuLayout.BuildTitle(UiFormat.Wide, true, true));
            yield return null;
            AssertFits(letters, view.Rect("titleLogo"));
        }

        private static void AssertFits(RawImage letters, RectTransform box)
        {
            Rect at = letters.rectTransform.rect;
            Assert.Greater(at.height, 10f);
            Assert.AreEqual(TitleArt.Aspect, at.width / at.height, 0.01f);
            Assert.LessOrEqual(at.width, box.rect.width + 0.5f);
            Assert.LessOrEqual(at.height, box.rect.height + 0.5f);
        }

        [UnityTest]
        public IEnumerator TheLitRow_GrowsHair_AndTheOthersDoNot()
        {
            UiView view = UiFactory.Build(MenuLayout.BuildPause(), _canvas.transform);
            yield return null;
            view.SetColor(MenuLayout.PauseResume, UiFactory.ToColor(UiColors.ButtonSelected));
            Assert.IsTrue(view.Dress(MenuLayout.PauseResume).Lit);
            Assert.IsFalse(view.Dress(MenuLayout.PauseEnd).Lit);
            Assert.IsTrue(Part(view, MenuLayout.PauseResume, "Hair").enabled);
            Assert.IsFalse(Part(view, MenuLayout.PauseEnd, "Hair").enabled);
            Assert.IsTrue(Part(view, MenuLayout.PauseEnd, "Snow").enabled);
            Assert.AreEqual(UiFactory.ToColor(UiColors.ButtonSelected), view.Graphic(MenuLayout.PauseResume).color, "the row's own colour is the game's");

            view.SetColor(MenuLayout.PauseResume, UiFactory.ToColor(UiColors.Button));
            Assert.IsFalse(Part(view, MenuLayout.PauseResume, "Hair").enabled);

            foreach (Graphic graphic in view.Rect(MenuLayout.PauseResume).GetComponentsInChildren<Graphic>(true))
            {
                Assert.AreEqual(graphic.gameObject == view.Rect(MenuLayout.PauseResume).gameObject, graphic.raycastTarget, graphic.name);
            }
        }

        [UnityTest]
        public IEnumerator TheSnow_FollowsTheRowsSize_LaidOutAnewWhileHiddenToo()
        {
            UiView view = UiFactory.Build(MenuLayout.BuildPause(), _canvas.transform);
            yield return null;
            AssertSnowFits(view);

            view.Root.gameObject.SetActive(false);
            UiFactory.Relayout(view, MenuLayout.BuildPause(UiFormat.Wide, true));
            view.Root.gameObject.SetActive(true);
            yield return null;
            AssertSnowFits(view);
        }

        private static void AssertSnowFits(UiView view)
        {
            Rect row = view.Rect(MenuLayout.PauseResume).rect;
            Image snow = Part(view, MenuLayout.PauseResume, "Snow");
            float scale = RowDress.Scale(row.height, false);
            UiRect at = RowDress.Snow(row.width, row.height, scale);
            Assert.AreEqual(at.W, snow.rectTransform.rect.width * Mathf.Abs(snow.rectTransform.localScale.x), 0.5f);
            Assert.AreEqual(at.H, snow.rectTransform.rect.height, 0.5f);
            Assert.AreEqual(at.Y, snow.rectTransform.anchoredPosition.y, 0.5f);
            Assert.AreEqual(1f / scale, snow.pixelsPerUnitMultiplier, 1e-3f);
        }

        [Test]
        public void TheHud_StaysPlain()
        {
            UiView view = UiFactory.Build(HudLayout.Build(UiFormat.Wide), _canvas.transform);
            Assert.IsNull(view.Dress("scorePanel"));
            Assert.IsNull(view.Rect("scorePanel").Find("Snow"), "no snow lies on the HUD");
            Assert.IsNull(view.Rect("scorePanel").Find("Hair"));

            // Its own plate instead, and a line round it that goes with it when it fades
            Assert.AreEqual("Ui_" + ToySprites.HudPlate, view.Graphic("scorePanel").sprite.texture.name);
            Image line = Part(view, "scorePanel", "Rim");
            float full = line.color.a;
            Color panel = view.Graphic("scorePanel").color;
            view.SetColor("scorePanel", new Color(panel.r, panel.g, panel.b, panel.a * 0.5f));
            Assert.AreEqual(full * 0.5f, line.color.a, 0.01f);
        }

        [Test]
        public void TheHudsBars_AreRoundAtTheirEnds_InEveryVersion()
        {
            UiView view = UiFactory.Build(HudLayout.Build(UiFormat.Wide), _canvas.transform);
            AssertRound(view);
            UiFactory.Relayout(view, HudLayout.Build(UiFormat.Tall, true));
            AssertRound(view);
        }

        private static void AssertRound(UiView view)
        {
            foreach (string bar in new[] { HudLayout.ChaseBar, HudLayout.BearBar, HudLayout.SpeedBar })
            {
                Image track = view.Graphic(bar);
                Assert.AreEqual(ToySprites.PillBorder / track.pixelsPerUnitMultiplier, track.rectTransform.rect.height * 0.5f, 0.01f, bar);
            }
        }

        private static Image Part(UiView view, string row, string part)
        {
            return view.Rect(row).Find(part).GetComponent<Image>();
        }
    }
}
