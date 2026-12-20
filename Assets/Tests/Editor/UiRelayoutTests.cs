using System;
using NUnit.Framework;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// UiFactory.Relayout: a view built for one screen shape and re-placed for the other sits
    /// where a fresh build for that shape would, and keeps what the game has set on it since.
    /// Texts live in UnityEngine.UI, which this test assembly does not reference, so they are
    /// read by name.
    /// </summary>
    [TestFixture]
    public class UiRelayoutTests
    {
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Relayout test", typeof(RectTransform));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        private static Func<UiFormat, UiScreen>[] Layouts()
        {
            return new Func<UiFormat, UiScreen>[]
            {
                HudLayout.Build, MenuLayout.BuildTitle, MenuLayout.BuildPause,
                MenuLayout.BuildGameOver, MenuLayout.BuildSettings, TouchLayout.Build
            };
        }

        [Test]
        public void Relayout_PlacesAViewWhereAFreshBuildWouldBe()
        {
            foreach (Func<UiFormat, UiScreen> layout in Layouts())
            {
                UiView view = UiFactory.Build(layout(UiFormat.Wide), _root.transform);

                // Turned upright...
                UiFactory.Relayout(view, layout(UiFormat.Tall));
                AssertPlacedAlike(view, UiFactory.Build(layout(UiFormat.Tall), _root.transform), layout(UiFormat.Tall));

                // ...and back
                UiFactory.Relayout(view, layout(UiFormat.Wide));
                AssertPlacedAlike(view, UiFactory.Build(layout(UiFormat.Wide), _root.transform), layout(UiFormat.Wide));
            }
        }

        [Test]
        public void Relayout_KeepsWhatTheGameSet()
        {
            UiView view = UiFactory.Build(HudLayout.Build(UiFormat.Wide), _root.transform);
            view.SetText(HudLayout.Distance, "4.20 km");
            view.SetActive(HudLayout.Toast, true);
            view.SetActive(HudLayout.Distance, false);
            view.SetTextColor(HudLayout.Score, Color.red);
            view.Rect(HudLayout.TrickName).localScale = new Vector3(1.2f, 1.2f, 1f);

            UiFactory.Relayout(view, HudLayout.Build(UiFormat.Tall));

            Assert.AreEqual("4.20 km", TextProperty(view, HudLayout.Distance, "text"));
            Assert.IsTrue(view.IsActive(HudLayout.Toast), "a toast showing stays up");
            Assert.IsFalse(view.IsActive(HudLayout.Distance), "a text hidden stays hidden");
            Assert.AreEqual(Color.red, TextProperty(view, HudLayout.Score, "color"));
            Assert.AreEqual(new Vector3(1.2f, 1.2f, 1f), view.Rect(HudLayout.TrickName).localScale, "a popup's punch is its own");
        }

        [Test]
        public void Relayout_SkipsWhatTheViewDoesNotHave()
        {
            UiView view = UiFactory.Build(MenuLayout.BuildPause(UiFormat.Wide), _root.transform);
            UiScreen other = MenuLayout.BuildPause(UiFormat.Tall);
            other.Text("notBuilt", null, UiPlace.Center(0f, 0f, 100f, 40f), "?", 20, UiColors.White);

            Assert.DoesNotThrow(() => UiFactory.Relayout(view, other));
            Assert.IsNull(view.Rect("notBuilt"));
            Assert.DoesNotThrow(() => UiFactory.Relayout(view, null));
            Assert.DoesNotThrow(() => UiFactory.Relayout(null, other));
        }

        private static void AssertPlacedAlike(UiView view, UiView fresh, UiScreen screen)
        {
            foreach (UiNode node in screen.Nodes)
            {
                string at = $"{screen.Name}/{node.Id}";
                RectTransform a = view.Rect(node.Id);
                RectTransform b = fresh.Rect(node.Id);
                Assert.AreEqual(b.anchorMin, a.anchorMin, at);
                Assert.AreEqual(b.anchorMax, a.anchorMax, at);
                Assert.AreEqual(b.pivot, a.pivot, at);
                Assert.AreEqual(b.anchoredPosition, a.anchoredPosition, at);
                Assert.AreEqual(b.sizeDelta, a.sizeDelta, at);

                if (node.Kind != UiKind.Text && node.Kind != UiKind.Button) continue;
                foreach (string property in new[] { "fontSize", "alignment", "horizontalOverflow" })
                {
                    Assert.AreEqual(TextProperty(fresh, node.Id, property), TextProperty(view, node.Id, property), $"{at} {property}");
                }

                if (node.Kind != UiKind.Button) continue;
                var label = (RectTransform)a.Find("Label");
                var freshLabel = (RectTransform)b.Find("Label");
                Assert.AreEqual(freshLabel.offsetMin, label.offsetMin, at + " label");
                Assert.AreEqual(freshLabel.offsetMax, label.offsetMax, at + " label");
            }
        }

        /// <summary>A property of a text node's Text, or of a button's label.</summary>
        private static object TextProperty(UiView view, string id, string property)
        {
            Transform node = view.Rect(id);
            Component text = node.GetComponent("Text");
            if (text == null && node.Find("Label") != null) text = node.Find("Label").GetComponent("Text");
            Assert.IsNotNull(text, id + " has no Text");
            return text.GetType().GetProperty(property).GetValue(text);
        }
    }
}
