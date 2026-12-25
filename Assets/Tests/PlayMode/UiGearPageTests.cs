using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The five gear pages by the keys, a gamepad and a finger: every choice and colour can be reached with
    /// each, a picture is fitted and kept, and by whatever road the picture page is left the board shows
    /// what the settings say again.
    /// </summary>
    [TestFixture]
    public class UiGearPageTests : InputTestFixture
    {
        /// <summary>A file window that hands over what the test gives it.</summary>
        private sealed class Pictures : IPictureSource
        {
            public byte[] File;
            public PictureState Now;
            public Rect Box;
            public bool ByKey;
            public int Opened, Disarmed;

            public bool HasFolder { get; set; }
            public bool OpensItself { get; set; }
            public bool Clean => false;
            public PictureState State => File != null ? PictureState.Ready : Now;
            public string Name => null;
            public bool HasMore => false;

            public void Arm(Rect box, bool byKey)
            {
                Box = box;
                ByKey = byKey;
            }

            public void Disarm()
            {
                Disarmed++;
                Box = default;
                File = null;
                Now = PictureState.Idle;
            }

            public void Open() => Opened++;

            public void Step(int direction)
            {
            }

            public void Refresh()
            {
            }

            public void OpenFolder()
            {
            }

            public bool TryTake(out byte[] file)
            {
                file = File;
                File = null;
                return file != null;
            }
        }

        private static readonly GearSlot[] Slots = (GearSlot[])Enum.GetValues(typeof(GearSlot));

        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private GameObject _gameManagerObj, _menusObj, _eventSystemObj;
        private GameManager _gameManager;
        private Pictures _pictures;
        private string _folder;

        private BoardTop _top;
        private BoardBase _base;
        private HatStyle _hat;
        private JacketStyle _jacket;
        private PantsStyle _pants;
        private GoggleStyle _goggles;
        private GloveStyle _gloves;
        private HairStyle _hair;
        private RiderSkinType _skin;
        private string _topFit, _baseFit;
        private readonly uint[] _colours = new uint[Slots.Length];
        private readonly bool[] _picked = new bool[Slots.Length];

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            _top = GearSettings.Top;
            _base = GearSettings.Base;
            _hat = GearSettings.Hat;
            _jacket = GearSettings.Jacket;
            _pants = GearSettings.Pants;
            _goggles = GearSettings.Goggles;
            _gloves = GearSettings.Gloves;
            _hair = GearSettings.Hair;
            _skin = GameSettings.RiderSkin;
            GameSettings.RiderSkin = RiderSkinType.Classic;
            _topFit = GearSettings.TopFit;
            _baseFit = GearSettings.BaseFit;
            for (int i = 0; i < Slots.Length; i++)
            {
                _picked[i] = GearSettings.HasColor(Slots[i]);
                _colours[i] = GearSettings.GetColor(Slots[i]);
            }
            GearSettings.Reset();

            _folder = Path.Combine(Application.temporaryCachePath, "UiGearPageTests");
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            GearFiles.Root = _folder;
            _pictures = new Pictures();
            PicturePicker.Source = _pictures;

            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            ControlScheme.SetTouch(false);

            bool hadEventSystem = Object.FindAnyObjectByType<EventSystem>() != null;
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            MakeMenus();
            EventSystem made = hadEventSystem ? null : Object.FindAnyObjectByType<EventSystem>();
            _eventSystemObj = made != null ? made.gameObject : null;
        }

        private void MakeMenus()
        {
            _menusObj = new GameObject("GameFlowUI");
            _menusObj.AddComponent<GameFlowUI>();
        }

        [TearDown]
        public override void TearDown()
        {
            // Gone before the Input System is put back, so they let go of what they hold in it
            if (_menusObj != null) Object.DestroyImmediate(_menusObj);
            if (_gameManagerObj != null) Object.DestroyImmediate(_gameManagerObj);
            if (_eventSystemObj != null) Object.DestroyImmediate(_eventSystemObj);

            GearLook.EndShowFace();
            GearLook.ClearPicture(true);
            GearLook.ClearPicture(false);
            PicturePicker.Source = null;
            GearFiles.Root = null;
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);

            GearSettings.Reset();
            GearSettings.Top = _top;
            GearSettings.Base = _base;
            GearSettings.Hat = _hat;
            GearSettings.Jacket = _jacket;
            GearSettings.Pants = _pants;
            GearSettings.Goggles = _goggles;
            GearSettings.Gloves = _gloves;
            GearSettings.Hair = _hair;
            GameSettings.RiderSkin = _skin;
            GearSettings.TopFit = _topFit;
            GearSettings.BaseFit = _baseFit;
            for (int i = 0; i < Slots.Length; i++)
            {
                if (_picked[i]) GearSettings.SetColor(Slots[i], _colours[i]);
            }
            GearSettings.Save();

            ControlScheme.SetTouch(false);
            Time.timeScale = 1f;
            base.TearDown();
        }

        private static byte[] Jpg(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32((byte)(i % width * 255 / width), 80, 200, 255);
            texture.SetPixels32(pixels);
            byte[] file = texture.EncodeToJPG(90);
            Object.DestroyImmediate(texture);
            return file;
        }

        #region MY GEAR

        [UnityTest]
        public IEnumerator TheKeys_ReachEveryChoice_AndComeBackAPageAtATime()
        {
            yield return null;
            Click(MenuLayout.TitleSettings);
            yield return Tap(_keyboard.escapeKey);
            yield return Tap(_keyboard.leftArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(IsUp(MenuLayout.GearTop), "MY GEAR is beside SETTINGS on the title");

            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual((BoardTop)2, GearSettings.Top, "the one after the first");
            StringAssert.Contains(GearText.Top(GearSettings.Top), Words(MenuLayout.GearTop + MenuLayout.ValueSuffix));
            Assert.AreEqual(GearText.TopHint(GearSettings.Top), Words(MenuLayout.GearHint));
            yield return Tap(_keyboard.leftArrowKey);
            Assert.AreEqual(Gear.DefaultTop, GearSettings.Top);
            yield return Tap(_keyboard.leftArrowKey);
            Assert.AreEqual(Gear.DefaultTop, GearSettings.Top, "left of the first there is nothing");

            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual((BoardBase)2, GearSettings.Base);

            // Over the two picture halves to the hat, and into its page
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(IsUp(MenuLayout.HatStyle));
            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual(GearText.HatPairsHint, Words(MenuLayout.HatHint), "the classic rider's own hat is one of these");
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(Gear.Next(HatStyle.OutfitsOwn, 1), GearSettings.Hat);
            yield return Tap(_keyboard.downArrowKey);
            uint before = GearSettings.GetColor(GearSlot.Hat);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreNotEqual(before, GearSettings.GetColor(GearSlot.Hat), "and now it has");
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(IsUp(MenuLayout.TintHue));
            Assert.AreEqual(GearText.ColourTitle(GearSlot.Hat), Words(MenuLayout.TintTitle));

            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(IsUp(MenuLayout.HatStyle));
            Assert.AreEqual(GearText.ColourHint(GearSlot.Hat, true), Words(MenuLayout.HatHint), "the cursor is where it left");
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(IsUp(MenuLayout.GearTop));
            Assert.AreEqual(GearText.HatHint(GearSettings.Hat), Words(MenuLayout.GearHint));
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(IsUp(MenuLayout.TitlePlay));
        }

        // Three lefts in a row on the first design, of either face, and nothing said about it
        [UnityTest]
        public IEnumerator TheThirdLeftOnTheFirstDesign_GoesOneFurther([Values] bool top)
        {
            yield return null;
            Click(MenuLayout.TitleGear);
            yield return null;      // a page that has just opened waits for a frame with no arrow held
            if (!top) yield return Tap(_keyboard.downArrowKey);
            string hint = Words(MenuLayout.GearHint);
            Assert.AreEqual(top ? GearText.TopHint(Gear.DefaultTop) : GearText.BaseHint(Gear.DefaultBase), hint, "like any other's");

            // Two, and away and back: the count starts again
            for (int i = 0; i < 2; i++) yield return Tap(_keyboard.leftArrowKey);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.upArrowKey);
            for (int i = 0; i < 2; i++) yield return Tap(_keyboard.leftArrowKey);
            Assert.AreEqual(1, Face(top));
            Assert.AreEqual(hint, Words(MenuLayout.GearHint));

            // So does the page, left and opened again
            yield return Tap(_keyboard.escapeKey);
            Click(MenuLayout.TitleGear);
            yield return null;
            if (!top) yield return Tap(_keyboard.downArrowKey);
            for (int i = 0; i < 2; i++) yield return Tap(_keyboard.leftArrowKey);
            Assert.AreEqual(1, Face(top));

            // A held key is one press; the pad counts as the keys do
            Press(_gamepad.dpad.left, queueEventOnly: true);
            yield return null;
            Assert.AreEqual(0, Face(top), "the third");
            float until = Time.unscaledTime + 0.6f;
            while (Time.unscaledTime < until) yield return null;
            Release(_gamepad.dpad.left, queueEventOnly: true);
            yield return null;
            Assert.AreEqual(0, Face(top), "a held key steps once");
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(1, Face(top), "and right of it is the first again");
        }

        private static int Face(bool top) => top ? (int)GearSettings.Top : (int)GearSettings.Base;

        [UnityTest]
        public IEnumerator TheHair_TheGoggles_AndTheGloves_ByTheKeysAlone()
        {
            yield return null;
            Click(MenuLayout.TitleGear);
            for (int i = 0; i < 4; i++) yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(GearText.HairHint(HairStyle.OutfitsOwn), Words(MenuLayout.GearHint), "beside the hat");
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(IsUp(MenuLayout.HairStyle));

            // What the outfit came with has no colour to pick
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(IsUp(MenuLayout.HairStyle));
            Assert.AreEqual(GearText.NoStyleHint, Words(MenuLayout.HairHint));
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(HairStyle.Ponytail, GearSettings.Hair);
            StringAssert.Contains(GearText.Hair(HairStyle.Ponytail), Words(MenuLayout.HairStyle + MenuLayout.ValueSuffix));
            Assert.AreEqual(GearText.Hair(HairStyle.Ponytail), Words(MenuLayout.HairCaption));
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(GearText.ColourTitle(GearSlot.Hair), Words(MenuLayout.TintTitle));
            yield return Tap(_keyboard.rightArrowKey);
            Assert.IsTrue(GearSettings.HasColor(GearSlot.Hair));
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(IsUp(MenuLayout.HairStyle));
            Assert.AreEqual(GearText.ColourHint(GearSlot.Hair, true), Words(MenuLayout.HairHint), "the cursor is where it left");
            yield return Tap(_keyboard.escapeKey);
            Assert.AreEqual(GearText.HairHint(HairStyle.Ponytail), Words(MenuLayout.GearHint));

            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual(GearText.GogglesHint(GoggleStyle.OutfitsOwn), Words(MenuLayout.GearHint));
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(IsUp(MenuLayout.GoggleStyle));
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(GoggleStyle.None, GearSettings.Goggles);
            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual(GearText.NoStyleHint, Words(MenuLayout.GoggleHint), "nor have bare eyes");
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(GoggleStyle.Classic, GearSettings.Goggles);
            Click(MenuLayout.GoggleLens);
            Assert.AreEqual(GearText.ColourTitle(GearSlot.GoggleLens), Words(MenuLayout.TintTitle));
            Click(MenuLayout.TintBack);
            Click(MenuLayout.GoggleBack);

            Click(MenuLayout.GearGloves);
            Assert.IsTrue(IsUp(MenuLayout.GloveStyle));
            yield return null;
            yield return Tap(_gamepad.dpad.left);
            Assert.AreEqual(GloveStyle.PipeMitts, GearSettings.Gloves);
            Click(MenuLayout.GloveTrim);
            Assert.AreEqual(GearText.ColourTitle(GearSlot.GloveTrim), Words(MenuLayout.TintTitle));
            yield return Tap(_gamepad.buttonEast);
            Assert.IsTrue(IsUp(MenuLayout.GloveStyle));
            yield return Tap(_gamepad.buttonEast);
            Assert.AreEqual(GearText.GlovesHint(GloveStyle.PipeMitts), Words(MenuLayout.GearHint));
        }

        [UnityTest]
        public IEnumerator TheSkinTone_IsSteppedOnTheHairsPage()
        {
            yield return null;
            Click(MenuLayout.TitleGear);
            Click(MenuLayout.GearHair);
            for (int i = 0; i < 2; i++) yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual(GearText.ColourHint(GearSlot.Skin, true), Words(MenuLayout.HairHint));
            string value = MenuLayout.HairSkin + MenuLayout.ValueSuffix;
            Assert.AreEqual(SettingsText.Choice(GearText.SkinTone(Gear.DefaultColor(GearSlot.Skin)), true), Words(value));

            // To the right is deeper; ENTER steps on too, as it does on every row with arrows
            yield return Tap(_keyboard.rightArrowKey);
            uint first = Gear.SkinTones[Gear.DefaultSkinTone + 1];
            Assert.AreEqual(first, GearSettings.GetColor(GearSlot.Skin));
            Assert.AreEqual(SettingsText.Choice(GearText.SkinTone(first), true), Words(value));
            Assert.AreEqual(GearText.SkinTone(first), Words(MenuLayout.HairCaption));
            Assert.AreEqual(CosmeticColor.FromHex(first).R, GearLook.For(GearSurface.Skin).color.r, 0.01f, "on the rider at once");
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(IsUp(MenuLayout.HairStyle), "no page of its own");
            Assert.AreEqual(Gear.SkinTones[Gear.DefaultSkinTone + 2], GearSettings.GetColor(GearSlot.Skin));
            for (int i = 0; i < 2; i++) yield return Tap(_gamepad.dpad.left);
            Assert.AreEqual(Gear.DefaultColor(GearSlot.Skin), GearSettings.GetColor(GearSlot.Skin));
        }

        [UnityTest]
        public IEnumerator ACostume_SaysThatItKeepsItsOwn()
        {
            GameSettings.RiderSkin = RiderSkinType.SpikyMerc;
            yield return null;
            RiderSkinDefinition merc = Cosmetics.RiderSkin(RiderSkinType.SpikyMerc);
            Click(MenuLayout.TitleGear);
            Click(MenuLayout.GearGoggles);
            Assert.AreEqual(GearText.ExtrasCaption(merc, GearText.TheGoggles, string.Empty), Words(MenuLayout.GoggleCaption));
            Click(MenuLayout.GoggleBack);
            Click(MenuLayout.GearHair);
            Assert.AreEqual(GearText.ExtrasCaption(merc, GearText.TheHair, string.Empty), Words(MenuLayout.HairCaption));
            for (int i = 0; i < 2; i++) yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual(GearText.ExtrasCaption(merc, GearText.TheSkin, string.Empty), Words(MenuLayout.HairCaption));
            Assert.AreEqual(GearText.SkinWaitHint, Words(MenuLayout.HairHint));
            Click(MenuLayout.HairBack);
            Click(MenuLayout.GearGloves);
            Assert.AreEqual(GearText.ExtrasCaption(merc, GearText.TheGloves, string.Empty), Words(MenuLayout.GloveCaption));
        }

        [UnityTest]
        public IEnumerator TheClothes_ByTheKeysAlone()
        {
            yield return null;
            Click(MenuLayout.TitleGear);
            for (int i = 0; i < 8; i++) yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual(GearText.ClothesHint, Words(MenuLayout.GearHint), "below the hat and the goggles");
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(IsUp(MenuLayout.ClothesJacket));

            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(Gear.Next(JacketStyle.Classic, 1), GearSettings.Jacket);
            StringAssert.Contains(GearText.Jacket(GearSettings.Jacket), Words(MenuLayout.ClothesJacket + MenuLayout.ValueSuffix));
            Assert.AreEqual(GearText.JacketHint(GearSettings.Jacket), Words(MenuLayout.ClothesHint));
            Assert.AreEqual(GearText.Clothes(GearSettings.Jacket, PantsStyle.Classic), Words(MenuLayout.ClothesCaption));

            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(GearText.ColourTitle(GearSlot.JacketTrim), Words(MenuLayout.TintTitle));
            yield return Tap(_keyboard.rightArrowKey);
            Assert.IsTrue(GearSettings.HasColor(GearSlot.JacketTrim));
            yield return Tap(_keyboard.escapeKey);
            Assert.AreEqual(GearText.ColourHint(GearSlot.JacketTrim, true), Words(MenuLayout.ClothesHint), "the cursor is where it left");

            // The Classic pants are of one colour: their trim says so, and opens nothing
            for (int i = 0; i < 3; i++) yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(IsUp(MenuLayout.ClothesPants));
            Assert.AreEqual(GearText.NoTrimHint, Words(MenuLayout.ClothesHint));
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.leftArrowKey);
            Assert.AreEqual(Gear.Next(PantsStyle.Classic, -1), GearSettings.Pants);
            Click(MenuLayout.ClothesPantsTrim);
            Assert.AreEqual(GearText.ColourTitle(GearSlot.PantsTrim), Words(MenuLayout.TintTitle));

            for (int i = 0; i < 2; i++) yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(IsUp(MenuLayout.GearTop));
            Assert.AreEqual(GearText.ClothesHint, Words(MenuLayout.GearHint));
        }

        [UnityTest]
        public IEnumerator AnotherOutfit_SaysThatItKeepsItsClothes()
        {
            GameSettings.RiderSkin = RiderSkinType.SpikyMerc;
            yield return null;
            Click(MenuLayout.TitleGear);
            Click(MenuLayout.GearClothes);
            Assert.AreEqual(GearText.ClothesWaitHint, Words(MenuLayout.ClothesHint));
            RiderSkinDefinition merc = Cosmetics.RiderSkin(RiderSkinType.SpikyMerc);
            Assert.AreEqual(GearText.ClothesCaption(merc, string.Empty), Words(MenuLayout.ClothesCaption));
        }

        [UnityTest]
        public IEnumerator Reset_AsksTwice_OfTheKeysToo()
        {
            yield return null;
            Click(MenuLayout.TitleGear);
            GearSettings.SetColor(GearSlot.Straps, 0x00FF00);
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.leftArrowKey);
            string words = Words(MenuLayout.GearReset);
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(GearSettings.HasColor(GearSlot.Straps), "once only asks");
            Assert.AreEqual(GearText.Sure, Words(MenuLayout.GearReset));
            Assert.AreEqual(GearText.ResetArmedHint, Words(MenuLayout.GearHint));

            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(words, Words(MenuLayout.GearReset), "another key takes it back");
            yield return Tap(_keyboard.leftArrowKey);
            yield return Tap(_keyboard.enterKey);
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(GearSettings.HasColor(GearSlot.Straps));
            Assert.AreEqual(words, Words(MenuLayout.GearReset));
            Assert.AreEqual(GearText.ResetDoneHint, Words(MenuLayout.GearHint));
        }

        [UnityTest]
        public IEnumerator FromAPause_ItComesBackToThePause()
        {
            yield return null;
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            ControlScheme.RequestPause();
            Click(MenuLayout.PauseGear);
            Assert.IsTrue(IsUp(MenuLayout.GearTop));
            Click(MenuLayout.GearBack);
            Assert.IsTrue(IsUp(MenuLayout.PauseResume));
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);
        }

        #endregion

        #region A colour

        [UnityTest]
        public IEnumerator AColour_ByTheKeysAlone()
        {
            yield return null;
            Click(MenuLayout.TitleGear);
            Click(MenuLayout.GearBoots);
            Click(MenuLayout.BootsStraps);
            Assert.AreEqual(GearText.ColourTitle(GearSlot.Straps), Words(MenuLayout.TintTitle));
            Assert.IsFalse(GearSettings.HasColor(GearSlot.Straps));
            yield return null;      // a page that has just opened waits for a frame with no arrow held

            yield return Tap(_keyboard.rightArrowKey);
            Assert.IsTrue(GearSettings.HasColor(GearSlot.Straps), "one press and it is worn");
            Hsv first = ColourWheel.FromRgb(GearSettings.GetColor(GearSlot.Straps));
            Assert.Greater(first.V, 0.4f, "lifted out of the black it came in, or nothing would show");

            // Held, the hue runs on
            Press(_keyboard.rightArrowKey, queueEventOnly: true);
            float until = Time.unscaledTime + 1f;
            while (Time.unscaledTime < until) yield return null;
            Release(_keyboard.rightArrowKey, queueEventOnly: true);
            yield return null;
            Assert.Greater(Mathf.DeltaAngle(first.H, ColourWheel.FromRgb(GearSettings.GetColor(GearSlot.Straps)).H), 10f);

            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.leftArrowKey);
            Assert.Less(ColourWheel.FromRgb(GearSettings.GetColor(GearSlot.Straps)).V, first.V, "darker");

            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(GearSettings.HasColor(GearSlot.Straps), "ORIGINAL is as it came");
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(IsUp(MenuLayout.BootsStraps));
            Assert.AreEqual(GearText.ColourHint(GearSlot.Straps, true), Words(MenuLayout.BootsHint), "the cursor is where it left");
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(IsUp(MenuLayout.GearTop));
            Assert.AreEqual(GearText.BootsHint, Words(MenuLayout.GearHint));
        }

        [UnityTest]
        public IEnumerator AFinger_PicksOnTheWheel_AndAlongTheBars()
        {
            yield return null;
            ControlScheme.SetTouch(true);
            Click(MenuLayout.TitleGear);
            Click(MenuLayout.GearBoots);
            Click(MenuLayout.BootsMain);
            yield return null;
            Canvas.ForceUpdateCanvases();

            RectTransform wheel = Node("Wheel").GetComponent<RectTransform>();
            Vector2 middle = Middle(wheel);
            float radius = Corner(wheel).x - middle.x;
            Down("Wheel", middle + new Vector2(radius * 0.9f, 0f), 0);
            Hsv red = ColourWheel.FromRgb(GearSettings.GetColor(GearSlot.Boots));
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(red.H, 0f)), 2f, "red is at the right");
            Assert.Greater(red.S, 0.85f);

            Drag("Wheel", middle + new Vector2(0f, radius * 2f), 0);
            Assert.AreEqual(90f, ColourWheel.FromRgb(GearSettings.GetColor(GearSlot.Boots)).H, 2f, "past the rim it follows on round");
            Up("Wheel", 0);
            Drag("Wheel", middle, 0);
            Assert.AreEqual(90f, ColourWheel.FromRgb(GearSettings.GetColor(GearSlot.Boots)).H, 2f, "let go is let go");

            RectTransform bar = Node(MenuLayout.TintBright + MenuLayout.BarSuffix).GetComponent<RectTransform>();
            Vector2 centre = Middle(bar);
            Down(MenuLayout.TintBright, centre, 0);
            Up(MenuLayout.TintBright, 0);
            Click(MenuLayout.TintBright);
            Assert.AreEqual(0.5f, ColourWheel.FromRgb(GearSettings.GetColor(GearSlot.Boots)).V, 0.01f, "set where the finger was, and the tap does not step it as well");

            // Down on the row's name is not on the bar
            uint was = GearSettings.GetColor(GearSlot.Boots);
            RectTransform row = Node(MenuLayout.TintBright).GetComponent<RectTransform>();
            Down(MenuLayout.TintBright, new Vector2(2f * Middle(row).x - Corner(row).x + 2f, Middle(row).y), 0);
            Up(MenuLayout.TintBright, 0);
            if (Middle(bar).x - (Corner(bar).x - Middle(bar).x) > 2f * Middle(row).x - Corner(row).x + 60f)
            {
                Assert.AreEqual(was, GearSettings.GetColor(GearSlot.Boots));
            }
        }

        #endregion

        #region A picture

        // The board shows the picture being fitted, which is smaller than a face is painted
        private static bool Fitting(bool top)
        {
            Texture shown = GearLook.For(top ? GearSurface.BoardTop : GearSurface.BoardBase).GetTexture("_BaseMap");
            return shown != null && shown.width < GearLook.FaceWidth;
        }

        private IEnumerator OpenPictureWithOne(bool top)
        {
            Click(MenuLayout.TitleGear);
            Click(top ? MenuLayout.GearTopPicture : MenuLayout.GearBasePicture);
            Assert.IsTrue(IsUp(MenuLayout.PicUse));
            _pictures.File = Jpg(300, 400);
            yield return null;
            yield return null;
            Assert.IsTrue(Fitting(top), "the board shows it at once");
        }

        [UnityTest]
        public IEnumerator APicture_ByAGamepadAlone_IsFittedAndRidden()
        {
            yield return null;
            Click(MenuLayout.TitleGear);
            yield return Tap(_gamepad.dpad.down);
            yield return Tap(_gamepad.dpad.down);
            yield return Tap(_gamepad.buttonSouth);
            Assert.IsTrue(IsUp(MenuLayout.PicUse));
            Assert.AreEqual(GearText.PictureTitle(true), Words(MenuLayout.PicTitle));

            yield return Tap(_gamepad.buttonSouth);
            Assert.AreEqual(1, _pictures.Opened, "the first row asks for one");
            _pictures.File = Jpg(300, 400);
            yield return null;
            yield return null;

            yield return Tap(_gamepad.dpad.down);
            string zoom = Words(MenuLayout.PicZoom + MenuLayout.ValueSuffix);
            for (int i = 0; i < 12; i++) yield return Tap(_gamepad.dpad.right);
            Assert.AreNotEqual(zoom, Words(MenuLayout.PicZoom + MenuLayout.ValueSuffix));
            yield return Tap(_gamepad.dpad.down);
            yield return Tap(_gamepad.dpad.right);
            Assert.AreEqual("51%", Words(MenuLayout.PicAcross + MenuLayout.ValueSuffix));

            // Up from the first row is CANCEL, the last, and left of it is USE IT
            for (int i = 0; i < 3; i++) yield return Tap(_gamepad.dpad.up);
            yield return Tap(_gamepad.dpad.left);
            Assert.AreEqual(GearText.UseHint, Words(MenuLayout.PicHint));
            yield return Tap(_gamepad.buttonSouth);

            Assert.IsTrue(IsUp(MenuLayout.GearTop));
            Assert.AreEqual(BoardTop.Picture, GearSettings.Top);
            Assert.IsFalse(Fitting(true));
            Assert.IsTrue(GearFiles.Exists(true), "kept");
            StringAssert.Contains(GearText.YourPicture, Words(MenuLayout.GearTop + MenuLayout.ValueSuffix));

            // Opened again it is there to push about, as it was
            Click(MenuLayout.GearTopPicture);
            Assert.AreEqual("51%", Words(MenuLayout.PicAcross + MenuLayout.ValueSuffix));
        }

        [UnityTest]
        public IEnumerator TwoFingers_BlowItUp_AndOneMovesIt()
        {
            yield return null;
            ControlScheme.SetTouch(true);
            yield return OpenPictureWithOne(false);
            Canvas.ForceUpdateCanvases();
            Vector2 middle = Middle(Node(MenuLayout.PicStage).GetComponent<RectTransform>());
            Assert.AreEqual("1.0x", Words(MenuLayout.PicZoom + MenuLayout.ValueSuffix));

            Down(MenuLayout.PicStage, middle - new Vector2(20f, 0f), 0);
            Down(MenuLayout.PicStage, middle + new Vector2(20f, 0f), 1);
            Drag(MenuLayout.PicStage, middle + new Vector2(60f, 0f), 1);
            Assert.AreEqual("2.0x", Words(MenuLayout.PicZoom + MenuLayout.ValueSuffix), "twice as far apart is twice as big");
            Up(MenuLayout.PicStage, 0);

            string along = Words(MenuLayout.PicAlong + MenuLayout.ValueSuffix);
            Drag(MenuLayout.PicStage, middle + new Vector2(60f, 30f), 1);
            Assert.AreNotEqual(along, Words(MenuLayout.PicAlong + MenuLayout.ValueSuffix), "the finger left goes on moving it");
            Up(MenuLayout.PicStage, 1);

            Click(MenuLayout.PicCancel);
            Assert.AreEqual(Gear.DefaultBase, GearSettings.Base, "cancelled is as it was");
            Assert.IsFalse(GearFiles.Exists(false));
        }

        [UnityTest]
        public IEnumerator FingersLostWithTheFocus_AreNotStillDown()
        {
            yield return null;
            ControlScheme.SetTouch(true);
            yield return OpenPictureWithOne(false);
            Canvas.ForceUpdateCanvases();
            Vector2 middle = Middle(Node(MenuLayout.PicStage).GetComponent<RectTransform>());

            // Two fingers, and neither is ever said to lift
            Down(MenuLayout.PicStage, middle - new Vector2(20f, 0f), 0);
            Down(MenuLayout.PicStage, middle + new Vector2(20f, 0f), 1);
            Node(MenuLayout.PicStage).SendMessage("OnApplicationFocus", false);
            Down(MenuLayout.PicStage, middle, 1);
            Drag(MenuLayout.PicStage, middle + new Vector2(0f, 30f), 1);
            Assert.AreEqual("1.0x", Words(MenuLayout.PicZoom + MenuLayout.ValueSuffix), "one finger only moves it");
            Up(MenuLayout.PicStage, 1);

            // The same with the focus never lost: a finger down again was let go
            Down(MenuLayout.PicStage, middle - new Vector2(20f, 0f), 0);
            Down(MenuLayout.PicStage, middle + new Vector2(20f, 0f), 1);
            Down(MenuLayout.PicStage, middle, 0);
            Drag(MenuLayout.PicStage, middle + new Vector2(0f, 30f), 0);
            Assert.AreEqual("1.0x", Words(MenuLayout.PicZoom + MenuLayout.ValueSuffix));
            Up(MenuLayout.PicStage, 0);
        }

        [UnityTest]
        public IEnumerator EveryRoadOut_GivesTheBoardBack_AndTakesTheButtonAway()
        {
            yield return null;
            Action[] roads =
            {
                () => Click(MenuLayout.PicCancel),
                () => _gameManager.StartRun(GameMode.Standard),
                () => Object.DestroyImmediate(_menusObj)
            };
            for (int i = -1; i < roads.Length; i++)
            {
                if (_gameManager.CurrentState != GameState.MainMenu)
                {
                    _gameManager.ReturnToMenu();
                    yield return null;
                }
                if (IsUp(MenuLayout.GearBack)) Click(MenuLayout.GearBack);
                yield return OpenPictureWithOne(true);
                int disarmed = _pictures.Disarmed;
                if (i < 0) yield return Tap(_keyboard.escapeKey);
                else roads[i]();
                Assert.IsFalse(Fitting(true), "road " + i);
                Assert.AreEqual(disarmed + 1, _pictures.Disarmed, "road " + i);
                Assert.AreEqual(Gear.DefaultTop, GearSettings.Top, "road " + i);
                yield return null;
                Assert.AreEqual(default(Rect), _pictures.Box, "and nothing arms it again, road " + i);
            }
        }

        [UnityTest]
        public IEnumerator FromAPause_RidingOnLeavesThePicturePageToo()
        {
            yield return null;
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            ControlScheme.RequestPause();
            Click(MenuLayout.PauseGear);
            Click(MenuLayout.GearTopPicture);
            _pictures.File = Jpg(200, 200);
            yield return null;
            yield return null;
            Assert.IsTrue(Fitting(true));
            _gameManager.ResumeGame();
            Assert.IsFalse(Fitting(true));
            Assert.AreEqual(1, _pictures.Disarmed);
        }

        [UnityTest]
        public IEnumerator TheBrowsersButton_IsWhereTheRowIs_AndEnterWorksItOnlyFromThere()
        {
            _pictures.OpensItself = true;
            yield return null;
            Click(MenuLayout.TitleGear);
            Click(MenuLayout.GearTopPicture);
            yield return null;
            Rect box = _pictures.Box;
            Vector2 middle = Middle(Node(MenuLayout.PicPick).GetComponent<RectTransform>());
            Assert.AreEqual(middle.x / Screen.width, box.center.x, 0.01f);
            Assert.AreEqual(middle.y / Screen.height, box.center.y, 0.01f);
            Assert.IsTrue(_pictures.ByKey);
            Assert.AreEqual(GearText.Choose, Words(MenuLayout.PicPick));
            Assert.AreEqual(GearText.BrowserHint, Words(MenuLayout.PicHint));

            yield return Tap(_gamepad.buttonSouth);
            Assert.AreEqual(GearText.BrowserPadHint, Words(MenuLayout.PicHint), "a pad cannot, and is told so");
            yield return Tap(_keyboard.downArrowKey);
            Assert.IsFalse(_pictures.ByKey);
            Assert.AreEqual(GearText.NeedPicture, Words(MenuLayout.PicHint));

            _pictures.Now = PictureState.TooBig;
            yield return null;
            Assert.AreEqual(GearText.TooBig, Words(MenuLayout.PicHint));
            _pictures.File = new byte[] { 1, 2, 3 };
            yield return null;
            Assert.AreEqual(GearText.NotAPicture, Words(MenuLayout.PicHint));

            // With no picture there is nothing to use
            Click(MenuLayout.PicUse);
            Assert.IsTrue(IsUp(MenuLayout.PicUse));
            Assert.AreEqual(Gear.DefaultTop, GearSettings.Top);
        }

        [UnityTest]
        public IEnumerator AKeptPicture_IsOnTheBoardSoonAfterTheStart_AndAMissingOneIsNotNamed()
        {
            BoardPicture picture = BoardPicture.Read(Jpg(100, 200), false, out _);
            GearPictures.Use(true, picture, BoardFit.Default(100, 200));
            GearLook.ClearPicture(true);
            GearSettings.Base = BoardBase.Picture;

            // The game starts again
            Object.DestroyImmediate(_menusObj);
            MakeMenus();
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsTrue(GearLook.HasPicture(true));
            Assert.AreEqual(BoardTop.Picture, GearSettings.Top);
            Assert.AreEqual(Gear.DefaultBase, GearSettings.Base, "its file is gone");
        }

        #endregion

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key, queueEventOnly: true);
            yield return null;
            Release(key, queueEventOnly: true);
            yield return null;
        }

        private static void Click(string id)
        {
            Transform row = Node(id);
            row.GetComponent<UiClickable>().OnPointerClick(new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, row.position)
            });
        }

        private static PointerEventData Finger(Vector2 at, int finger)
        {
            return new PointerEventData(EventSystem.current) { position = at, pointerId = finger };
        }

        private static void Down(string id, Vector2 at, int finger) => Node(id).GetComponent<UiDraggable>().OnPointerDown(Finger(at, finger));

        private static void Drag(string id, Vector2 at, int finger) => Node(id).GetComponent<UiDraggable>().OnDrag(Finger(at, finger));

        private static void Up(string id, int finger) => Node(id).GetComponent<UiDraggable>().OnPointerUp(Finger(default, finger));

        private static readonly Vector3[] Corners = new Vector3[4];

        private static Vector2 Middle(RectTransform rect)
        {
            rect.GetWorldCorners(Corners);
            return (Corners[0] + Corners[2]) * 0.5f;
        }

        private static Vector2 Corner(RectTransform rect)
        {
            rect.GetWorldCorners(Corners);
            return Corners[2];
        }

        private static bool IsUp(string id) => Node(id).gameObject.activeInHierarchy;

        private static string Words(string id)
        {
            Transform node = Node(id);
            Text text = node.GetComponent<Text>();
            return (text != null ? text : node.GetComponentInChildren<Text>(true)).text;
        }

        private static Transform Node(string id)
        {
            GameObject canvas = GameObject.Find("Menu Canvas");
            Assert.IsNotNull(canvas, "the menus' canvas");
            foreach (Transform node in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (node.name == id) return node;
            }
            Assert.Fail("no menu node " + id);
            return null;
        }
    }
}
