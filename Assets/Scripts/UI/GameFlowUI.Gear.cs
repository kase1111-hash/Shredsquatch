using System;
using UnityEngine;
using UnityEngine.UI;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// MY GEAR: the board's two faces, and from there the pages of the hat, the hair and the skin tone, the goggles, the gloves,
    /// the clothes (jacket and pants) and the boots with their bindings and straps, the colour page every piece shares (its wheel and its three bars), and the rider beside
    /// them all. The page that fits a picture is in GameFlowUI.Picture.
    /// </summary>
    public partial class GameFlowUI
    {
        // How long a line that answers a press stays before the row's own is back
        private const float GearNoteSeconds = 3f;

        // How far beside a bar's ends a press still takes it, in canvas units
        private const float BarReach = 40f;

        private static readonly GearSlot[] ChipSlots =
        {
            GearSlot.Boots, GearSlot.Bindings, GearSlot.Straps, GearSlot.Hat, GearSlot.HatTrim,
            GearSlot.Jacket, GearSlot.JacketTrim, GearSlot.Pants, GearSlot.PantsTrim,
            GearSlot.BikeFrame, GearSlot.BikeSkis, GearSlot.BikeSeat,
            GearSlot.GoggleFrame, GearSlot.GoggleLens, GearSlot.Glove, GearSlot.GloveTrim, GearSlot.Hair, GearSlot.Skin
        };

        private Page _gearReturn = Page.Title;
        private string _gearNote;
        private bool _gearNoteBad;

        // A browser keeps what is saved and loses the rest when its tab closes, and a dragged colour
        // changes every frame: so a change is saved once nothing has changed for this long
        private const float GearSaveSeconds = 0.5f;
        private float _gearSaveIn;      // 0 when nothing waits

        private static bool IsGearPage(Page page)
        {
            return page == Page.Gear || page == Page.Hat || page == Page.Clothes || page == Page.Tint || page == Page.Picture
                || page == Page.Ride || page == Page.Hair || page == Page.Goggles || page == Page.Gloves || page == Page.Boots;
        }

        private void HandleGearChanged()
        {
            if (IsGearPage(_screen)) _gearSaveIn = GearSaveSeconds;
        }

        private void UpdateGearSave(float dt)
        {
            if (_gearSaveIn <= 0f) return;
            _gearSaveIn -= dt;
            if (_gearSaveIn <= 0f) SaveGear();
        }

        private void SaveGear()
        {
            _gearSaveIn = 0f;
            GearSettings.Save();
        }

        #region Building

        /// <summary>What the pages have beyond their layouts: the wheel, the colours along the bars, and what can be dragged.</summary>
        private void BuildGearPages()
        {
            UiView tint = _views[Page.Tint];
            _wheel = AddPicture(tint.Rect(MenuLayout.TintWheel), "Wheel");
            _wheel.transform.SetAsFirstSibling();
            _wheel.raycastTarget = true;
            var wheel = _wheel.gameObject.AddComponent<UiDraggable>();
            wheel.Begun = at => WheelPoint(at).sqrMagnitude <= 1.2f;
            wheel.Dragged = (at, was) => PickOnWheel(WheelPoint(at));

            _hueStrip = AddPicture(tint.Rect(MenuLayout.TintHue + MenuLayout.StripSuffix), "Colours");
            _strengthStrip = AddPicture(tint.Rect(MenuLayout.TintStrength + MenuLayout.StripSuffix), "Colours");
            _brightStrip = AddPicture(tint.Rect(MenuLayout.TintBright + MenuLayout.StripSuffix), "Colours");
            AddBar(Page.Tint, MenuLayout.TintHue, share => SetHue(share * 360f));
            AddBar(Page.Tint, MenuLayout.TintStrength, SetStrength);
            AddBar(Page.Tint, MenuLayout.TintBright, SetBrightness);

            BuildPicturePage();
        }

        /// <summary>A plain picture over the whole of a box, with nothing in it yet.</summary>
        private static RawImage AddPicture(RectTransform box, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = box.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(box, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var picture = go.AddComponent<RawImage>();
            picture.raycastTarget = false;
            return picture;
        }

        /// <summary>Let a row's bar be set by a finger or the mouse, anywhere up and down the row.</summary>
        private void AddBar(Page page, string id, Action<float> set)
        {
            var drag = _views[page].Rect(id).gameObject.AddComponent<UiDraggable>();
            drag.Begun = at =>
            {
                RectTransform bar = BarOf(page, id);
                float x = LocalPoint(bar, at).x;
                return x >= bar.rect.xMin - BarReach && x <= bar.rect.xMax + BarReach;
            };
            drag.Dragged = (at, was) =>
            {
                RectTransform bar = BarOf(page, id);
                // A mark slides within the bar's own width
                float inset = page == Page.Tint ? MenuLayout.MarkWidth * 0.5f : 0f;
                set(Mathf.InverseLerp(bar.rect.xMin + inset, bar.rect.xMax - inset, LocalPoint(bar, at).x));
            };
        }

        private RectTransform BarOf(Page page, string id) => _views[page].Rect(id + MenuLayout.BarSuffix);

        /// <summary>A screen point in a part's own space.</summary>
        private static Vector2 LocalPoint(RectTransform rect, Vector2 screen)
        {
            // The menus' canvas is an overlay, which takes no camera
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, null, out Vector2 local);
            return local;
        }

        /// <summary>After the pages were laid out again: what is placed here and not by the layouts.</summary>
        private void PlaceGearPages()
        {
            if (_screen == Page.Tint) PlaceTint();
            else if (_screen == Page.Picture) PlacePicture();
        }

        private void DestroyGearPages()
        {
            EndPicture();
            DestroyPictureTextures();
            Destroy(_wheelTexture);
            Destroy(_hueTexture);
            Destroy(_strengthTexture);
            Destroy(_brightTexture);
        }

        #endregion

        #region The rows

        /// <summary>The other half of a row two buttons share, or null: across goes from the one to the other.</summary>
        private static string OtherHalf(string id)
        {
            switch (id)
            {
                // One way only: across on the difficulty is for stepping through it
                case MenuLayout.TitlePlay: return MenuLayout.TitleDifficulty;
                case MenuLayout.TitleRide: return MenuLayout.TitleQuit;
                case MenuLayout.TitleQuit: return MenuLayout.TitleRide;
                case MenuLayout.GearTopPicture: return MenuLayout.GearBasePicture;
                case MenuLayout.GearBasePicture: return MenuLayout.GearTopPicture;
                case MenuLayout.GearHat: return MenuLayout.GearHair;
                case MenuLayout.GearHair: return MenuLayout.GearHat;
                case MenuLayout.GearGoggles: return MenuLayout.GearGloves;
                case MenuLayout.GearGloves: return MenuLayout.GearGoggles;
                case MenuLayout.GearClothes: return MenuLayout.GearBoots;
                case MenuLayout.GearBoots: return MenuLayout.GearClothes;
                case MenuLayout.GearReset: return MenuLayout.GearBack;
                case MenuLayout.GearBack: return MenuLayout.GearReset;
                case MenuLayout.TintOriginal: return MenuLayout.TintBack;
                case MenuLayout.TintBack: return MenuLayout.TintOriginal;
                case MenuLayout.PicTurn: return MenuLayout.PicFlip;
                case MenuLayout.PicFlip: return MenuLayout.PicTurn;
                case MenuLayout.PicUse: return MenuLayout.PicCancel;
                case MenuLayout.PicCancel: return MenuLayout.PicUse;
                default: return null;
            }
        }

        /// <summary>A row whose bar follows the finger: the tap that ends a drag must not step it as well.</summary>
        private static bool IsBarRow(string id)
        {
            switch (id)
            {
                case MenuLayout.TintHue:
                case MenuLayout.TintStrength:
                case MenuLayout.TintBright:
                case MenuLayout.PicZoom:
                case MenuLayout.PicAcross:
                case MenuLayout.PicAlong:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Across a row two buttons share: to the other one. False for any other row.</summary>
        private bool StepToOtherHalf(string id, bool repeat)
        {
            string other = OtherHalf(id);
            if (other == null) return false;
            int index = _items[_screen].IndexOf(other);
            if (repeat || index < 0) return true;
            _selected = index;
            RefreshSelection();
            PlayUi(SoundId.UiMove);
            return true;
        }

        // MY GEAR, SETTINGS and GUIDE share a row, on the title and in pause
        private static readonly string[][] Threes =
        {
            new[] { MenuLayout.TitleGear, MenuLayout.TitleSettings, MenuLayout.TitleGuide },
            new[] { MenuLayout.PauseGear, MenuLayout.PauseSettings, MenuLayout.PauseGuide }
        };

        /// <summary>Across a row three buttons share: to the next one that way, round the end. False for any other row.</summary>
        private bool StepAcrossThree(string id, int direction, bool repeat)
        {
            foreach (string[] row in Threes)
            {
                int at = System.Array.IndexOf(row, id);
                if (at < 0) continue;
                if (repeat) return true;
                _selected = _items[_screen].IndexOf(row[(at + direction + row.Length) % row.Length]);
                RefreshSelection();
                PlayUi(SoundId.UiMove);
                return true;
            }
            return false;
        }

        /// <summary>A row a click steps through its values, by the side of the value it lands on.</summary>
        private static bool StepsGearByTap(string id)
        {
            switch (id)
            {
                case MenuLayout.GearTop:
                case MenuLayout.GearBase:
                case MenuLayout.HatStyle:
                case MenuLayout.HatColours:
                case MenuLayout.HairStyle:
                case MenuLayout.HairSkin:
                case MenuLayout.GoggleStyle:
                case MenuLayout.GloveStyle:
                case MenuLayout.ClothesJacket:
                case MenuLayout.ClothesPants:
                case MenuLayout.RideWhat:
                    return true;
                case MenuLayout.PicPick:
                    return PicturePicker.Source.HasFolder;
                default:
                    return false;
            }
        }

        /// <summary>Confirming a row of the gear pages. False for a row that is none of theirs or that only steps.</summary>
        private bool ActivateGear(string id)
        {
            switch (id)
            {
                case MenuLayout.TitleGear:
                case MenuLayout.PauseGear:
                    PlayUi(SoundId.UiSelect);
                    _gearReturn = _screen;
                    Show(Page.Gear);
                    return true;

                case MenuLayout.TitleRide:
                    PlayUi(SoundId.UiSelect);
                    Show(Page.Ride);
                    return true;
                case MenuLayout.RideFrame:
                case MenuLayout.RideSkis:
                case MenuLayout.RideSeat:
                    OpenTint(SlotOfRide(id));
                    return true;

                case MenuLayout.GearTopPicture:
                case MenuLayout.GearBasePicture:
                    PlayUi(SoundId.UiSelect);
                    OpenPicture(id == MenuLayout.GearTopPicture);
                    return true;
                case MenuLayout.GearHat:
                case MenuLayout.GearHair:
                case MenuLayout.GearGoggles:
                case MenuLayout.GearGloves:
                case MenuLayout.GearClothes:
                case MenuLayout.GearBoots:
                    PlayUi(SoundId.UiSelect);
                    Show(PageBehind(id));
                    return true;
                case MenuLayout.BootsMain:
                    OpenTint(GearSlot.Boots);
                    return true;
                case MenuLayout.BootsBindings:
                    OpenTint(GearSlot.Bindings);
                    return true;
                case MenuLayout.BootsStraps:
                    OpenTint(GearSlot.Straps);
                    return true;
                case MenuLayout.HatMain:
                    OpenTint(GearSlot.Hat);
                    return true;
                case MenuLayout.HatTrim:
                    OpenTint(GearSlot.HatTrim);
                    return true;
                case MenuLayout.HairMain:
                    OpenTint(GearSlot.Hair);
                    return true;
                case MenuLayout.GoggleFrame:
                    OpenTint(GearSlot.GoggleFrame);
                    return true;
                case MenuLayout.GoggleLens:
                    OpenTint(GearSlot.GoggleLens);
                    return true;
                case MenuLayout.GloveMain:
                    OpenTint(GearSlot.Glove);
                    return true;
                case MenuLayout.GloveTrim:
                    OpenTint(GearSlot.GloveTrim);
                    return true;
                case MenuLayout.ClothesJacketMain:
                    OpenTint(GearSlot.Jacket);
                    return true;
                case MenuLayout.ClothesJacketTrim:
                    OpenTint(GearSlot.JacketTrim);
                    return true;
                case MenuLayout.ClothesPantsMain:
                    OpenTint(GearSlot.Pants);
                    return true;
                case MenuLayout.ClothesPantsTrim:
                    OpenTint(GearSlot.PantsTrim);
                    return true;
                case MenuLayout.GearReset:
                    PlayUi(SoundId.UiSelect);
                    GearSettings.Reset();
                    RefreshGearPage();
                    Note(GearText.ResetDoneHint, false);
                    return true;

                case MenuLayout.TintOriginal:
                    PlayUi(SoundId.UiSelect);
                    GearSettings.ClearColor(_tintSlot);
                    StartTint();
                    RefreshTint();
                    return true;

                case MenuLayout.GearBack:
                case MenuLayout.HatBack:
                case MenuLayout.HairBack:
                case MenuLayout.GoggleBack:
                case MenuLayout.GloveBack:
                case MenuLayout.ClothesBack:
                case MenuLayout.BootsBack:
                case MenuLayout.TintBack:
                case MenuLayout.RideBack:
                    BackFromGear();
                    return true;

                default:
                    return ActivatePicture(id);
            }
        }

        /// <summary>The page a button of MY GEAR opens.</summary>
        private static Page PageBehind(string id)
        {
            switch (id)
            {
                case MenuLayout.GearHair: return Page.Hair;
                case MenuLayout.GearGoggles: return Page.Goggles;
                case MenuLayout.GearGloves: return Page.Gloves;
                case MenuLayout.GearClothes: return Page.Clothes;
                case MenuLayout.GearBoots: return Page.Boots;
                default: return Page.Hat;
            }
        }

        /// <summary>Back a page, with the cursor on the row that led here.</summary>
        private void BackFromGear()
        {
            PlayUi(SoundId.UiBack);
            switch (_screen)
            {
                case Page.Gear:
                    Show(_gearReturn, _gearReturn == Page.Pause ? MenuLayout.PauseGear : MenuLayout.TitleGear);
                    break;
                case Page.Hat:
                    Show(Page.Gear, MenuLayout.GearHat);
                    break;
                case Page.Hair:
                    Show(Page.Gear, MenuLayout.GearHair);
                    break;
                case Page.Goggles:
                    Show(Page.Gear, MenuLayout.GearGoggles);
                    break;
                case Page.Gloves:
                    Show(Page.Gear, MenuLayout.GearGloves);
                    break;
                case Page.Boots:
                    Show(Page.Gear, MenuLayout.GearBoots);
                    break;
                case Page.Clothes:
                    Show(Page.Gear, MenuLayout.GearClothes);
                    break;
                case Page.Tint:
                    Show(PageOf(_tintSlot), RowOf(_tintSlot));
                    break;
                case Page.Picture:
                    Show(Page.Gear, _picTop ? MenuLayout.GearTopPicture : MenuLayout.GearBasePicture);
                    break;
                case Page.Ride:
                    LeaveRide();
                    break;
            }
        }

        private static bool IsHat(GearSlot slot) => slot == GearSlot.Hat || slot == GearSlot.HatTrim;

        private static bool IsClothes(GearSlot slot)
        {
            return slot == GearSlot.Jacket || slot == GearSlot.JacketTrim || slot == GearSlot.Pants || slot == GearSlot.PantsTrim;
        }

        private static bool IsGoggles(GearSlot slot) => slot == GearSlot.GoggleFrame || slot == GearSlot.GoggleLens;

        private static bool IsGloves(GearSlot slot) => slot == GearSlot.Glove || slot == GearSlot.GloveTrim;

        private static bool IsBoots(GearSlot slot) => slot == GearSlot.Boots || slot == GearSlot.Bindings || slot == GearSlot.Straps;

        /// <summary>The page a piece's colour is chosen on.</summary>
        private static Page PageOf(GearSlot slot)
        {
            if (IsBike(slot)) return Page.Ride;
            if (IsClothes(slot)) return Page.Clothes;
            if (IsGoggles(slot)) return Page.Goggles;
            if (IsGloves(slot)) return Page.Gloves;
            if (IsBoots(slot)) return Page.Boots;
            return slot == GearSlot.Hair || slot == GearSlot.Skin ? Page.Hair : Page.Hat;
        }

        private static string RowOf(GearSlot slot)
        {
            switch (slot)
            {
                case GearSlot.Boots: return MenuLayout.BootsMain;
                case GearSlot.Bindings: return MenuLayout.BootsBindings;
                case GearSlot.Straps: return MenuLayout.BootsStraps;
                case GearSlot.Hair: return MenuLayout.HairMain;
                case GearSlot.Skin: return MenuLayout.HairSkin;
                case GearSlot.GoggleFrame: return MenuLayout.GoggleFrame;
                case GearSlot.GoggleLens: return MenuLayout.GoggleLens;
                case GearSlot.Glove: return MenuLayout.GloveMain;
                case GearSlot.GloveTrim: return MenuLayout.GloveTrim;
                case GearSlot.Hat: return MenuLayout.HatMain;
                case GearSlot.Jacket: return MenuLayout.ClothesJacketMain;
                case GearSlot.JacketTrim: return MenuLayout.ClothesJacketTrim;
                case GearSlot.Pants: return MenuLayout.ClothesPantsMain;
                case GearSlot.PantsTrim: return MenuLayout.ClothesPantsTrim;
                case GearSlot.BikeFrame: return MenuLayout.RideFrame;
                case GearSlot.BikeSkis: return MenuLayout.RideSkis;
                case GearSlot.BikeSeat: return MenuLayout.RideSeat;
                default: return MenuLayout.HatTrim;
            }
        }

        /// <summary>A step on a row of the gear pages. A held key runs along a bar and steps a choice once.</summary>
        private void AdjustGear(string id, int direction, bool repeat)
        {
            switch (id)
            {
                case MenuLayout.TintHue:
                    SetHue(ColourWheel.StepHue(_tint.H, direction, repeat));
                    if (!repeat) PlayUi(SoundId.UiMove);
                    return;
                case MenuLayout.TintStrength:
                    SetStrength(ColourWheel.StepShare(_tint.S, direction, repeat));
                    if (!repeat) PlayUi(SoundId.UiMove);
                    return;
                case MenuLayout.TintBright:
                    SetBrightness(ColourWheel.StepShare(_tint.V, direction, repeat));
                    if (!repeat) PlayUi(SoundId.UiMove);
                    return;
                case MenuLayout.PicZoom:
                case MenuLayout.PicAcross:
                case MenuLayout.PicAlong:
                    StepPictureBar(id, direction, repeat);
                    return;
            }
            if (repeat) return;

            switch (id)
            {
                case MenuLayout.GearTop:
                    StepTop(direction);
                    break;
                case MenuLayout.GearBase:
                    StepBase(direction);
                    break;
                case MenuLayout.HatStyle:
                    GearSettings.Hat = Gear.Next(GearSettings.Hat, direction);
                    AfterSettingChanged();
                    break;
                case MenuLayout.HairStyle:
                    GearSettings.Hair = Gear.Next(GearSettings.Hair, direction);
                    AfterSettingChanged();
                    break;
                case MenuLayout.HairSkin:
                    GearSettings.SetColor(GearSlot.Skin, Gear.NextSkinTone(GearSettings.GetColor(GearSlot.Skin), direction));
                    AfterSettingChanged();
                    break;
                case MenuLayout.GoggleStyle:
                    GearSettings.Goggles = Gear.Next(GearSettings.Goggles, direction);
                    AfterSettingChanged();
                    break;
                case MenuLayout.GloveStyle:
                    GearSettings.Gloves = Gear.Next(GearSettings.Gloves, direction);
                    AfterSettingChanged();
                    break;
                case MenuLayout.ClothesJacket:
                    GearSettings.Jacket = Gear.Next(GearSettings.Jacket, direction);
                    AfterSettingChanged();
                    break;
                case MenuLayout.ClothesPants:
                    GearSettings.Pants = Gear.Next(GearSettings.Pants, direction);
                    AfterSettingChanged();
                    break;
                case MenuLayout.HatColours:
                {
                    if (NoHatOfHisOwn()) break;
                    int pair = Gear.NextHatColor(Gear.HatColorIndex(GearSettings.GetColor(GearSlot.Hat), GearSettings.GetColor(GearSlot.HatTrim)), direction);
                    GearSettings.SetHatColors(Gear.HatColors[pair].Main, Gear.HatColors[pair].Trim);
                    AfterSettingChanged();
                    break;
                }
                case MenuLayout.RideWhat:
                    StepRide();
                    break;
                case MenuLayout.PicPick:
                    StepPictureFile(direction);
                    break;
            }
        }

        // How many steps left in a row there have been on _leftsRow (Gear.Step), which starts again with
        // the cursor on another row and with a page
        private int _lefts;
        private string _leftsRow;

        private void KeepLefts(string row)
        {
            if (row == _leftsRow) return;
            _leftsRow = row;
            _lefts = 0;
        }

        private void StepTop(int direction)
        {
            BoardTop next = Gear.Step(GearSettings.Top, direction, GearPictures.Has(true), ref _lefts);
            // A file that turns out to be no picture any more is passed over
            if (next == BoardTop.Picture && !GearPictures.Load(true)) next = Gear.Step(next, direction, false, ref _lefts);
            if (next == GearSettings.Top) return;   // at the end of the list, where there is nothing to hear
            GearSettings.Top = next;
            AfterSettingChanged();
        }

        private void StepBase(int direction)
        {
            BoardBase next = Gear.Step(GearSettings.Base, direction, GearPictures.Has(false), ref _lefts);
            if (next == BoardBase.Picture && !GearPictures.Load(false)) next = Gear.Step(next, direction, false, ref _lefts);
            if (next == GearSettings.Base) return;
            GearSettings.Base = next;
            AfterSettingChanged();
        }

        private bool HatTakesColours() => GearText.HatTakesColours(CurrentRider(BestDistance()).Type, GearSettings.Hat);

        /// <summary>The colours are the hat's own: with the outfit's headgear on there is nothing to colour, and the line says so.</summary>
        private bool NoHatOfHisOwn()
        {
            if (HatTakesColours()) return false;
            PlayUi(SoundId.UiBack);
            Note(GearText.NoHatHint, true);
            return true;
        }

        /// <summary>Whether the piece this colour is for has the player's colours: what an outfit comes with keeps its own.</summary>
        private static bool TakesColour(GearSlot slot)
        {
            if (IsGoggles(slot)) return Gear.HasColors(GearSettings.Goggles);
            if (IsGloves(slot)) return Gear.HasColors(GearSettings.Gloves);
            return slot != GearSlot.Hair || Gear.HasColors(GearSettings.Hair);
        }

        private bool NoStyleYet(GearSlot slot)
        {
            if (TakesColour(slot)) return false;
            PlayUi(SoundId.UiBack);
            Note(GearText.NoStyleHint, true);
            return true;
        }

        /// <summary>The same for pants of one colour, which have no trim.</summary>
        private bool NoTrim()
        {
            if (Gear.HasTrim(GearSettings.Pants)) return false;
            PlayUi(SoundId.UiBack);
            Note(GearText.NoTrimHint, true);
            return true;
        }

        #endregion

        #region What the pages say

        private void RefreshGearPage()
        {
            switch (_screen)
            {
                case Page.Gear:
                    RefreshGear();
                    break;
                case Page.Hat:
                    RefreshHat();
                    break;
                case Page.Clothes:
                    RefreshClothes();
                    break;
                case Page.Hair:
                    RefreshExtras(MenuLayout.HairStyle, GearText.Hair(GearSettings.Hair));
                    break;
                case Page.Goggles:
                    RefreshExtras(MenuLayout.GoggleStyle, GearText.Goggles(GearSettings.Goggles));
                    break;
                case Page.Gloves:
                    RefreshExtras(MenuLayout.GloveStyle, GearText.Gloves(GearSettings.Gloves));
                    break;
                case Page.Boots:
                    RefreshChips(_views[Page.Boots]);
                    RefreshGearHint();
                    break;
                case Page.Tint:
                    RefreshTint();
                    break;
                case Page.Picture:
                    RefreshPicture();
                    break;
                case Page.Ride:
                    RefreshRide();
                    break;
            }
        }

        private void RefreshGear()
        {
            UiView view = _views[Page.Gear];
            view.SetText(MenuLayout.GearTop + MenuLayout.ValueSuffix, SettingsText.Choice(GearText.Top(GearSettings.Top), true));
            view.SetText(MenuLayout.GearBase + MenuLayout.ValueSuffix, SettingsText.Choice(GearText.Base(GearSettings.Base), true));
            RefreshGearHint();
        }

        /// <summary>The page of the hair, the goggles or the gloves: a style, and its colours while it has any.</summary>
        private void RefreshExtras(string style, string name)
        {
            UiView view = _views[_screen];
            view.SetText(style + MenuLayout.ValueSuffix, SettingsText.Choice(name, true));
            for (int i = 0; i < ChipSlots.Length; i++)
            {
                if (PageOf(ChipSlots[i]) != _screen) continue;
                view.SetTextColor(RowOf(ChipSlots[i]), UiFactory.ToColor(TakesColour(ChipSlots[i]) ? UiColors.White : UiColors.Dim));
            }
            RefreshChips(view);
            RefreshGearHint();
        }

        private void RefreshHat()
        {
            UiView view = _views[Page.Hat];
            bool own = HatTakesColours();
            view.SetText(MenuLayout.HatStyle + MenuLayout.ValueSuffix, SettingsText.Choice(GearText.Hat(GearSettings.Hat), true));
            view.SetText(MenuLayout.HatColours + MenuLayout.ValueSuffix,
                SettingsText.Choice(GearText.HatColours(GearSettings.GetColor(GearSlot.Hat), GearSettings.GetColor(GearSlot.HatTrim)), own));

            Color ink = UiFactory.ToColor(own ? UiColors.White : UiColors.Dim);
            view.SetTextColor(MenuLayout.HatColours, ink);
            view.SetTextColor(MenuLayout.HatColours + MenuLayout.ValueSuffix, ink);
            view.SetTextColor(MenuLayout.HatMain, ink);
            view.SetTextColor(MenuLayout.HatTrim, ink);
            RefreshChips(view);
            RefreshGearHint();
        }

        private void RefreshClothes()
        {
            UiView view = _views[Page.Clothes];
            view.SetText(MenuLayout.ClothesJacket + MenuLayout.ValueSuffix, SettingsText.Choice(GearText.Jacket(GearSettings.Jacket), true));
            view.SetText(MenuLayout.ClothesPants + MenuLayout.ValueSuffix, SettingsText.Choice(GearText.Pants(GearSettings.Pants), true));
            view.SetTextColor(MenuLayout.ClothesPantsTrim, UiFactory.ToColor(Gear.HasTrim(GearSettings.Pants) ? UiColors.White : UiColors.Dim));
            RefreshChips(view);
            RefreshGearHint();
        }

        /// <summary>The colour chips of a page's rows, and what the colours are called.</summary>
        private static void RefreshChips(UiView view)
        {
            for (int i = 0; i < ChipSlots.Length; i++)
            {
                GearSlot slot = ChipSlots[i];
                string id = RowOf(slot);
                if (view.Rect(id) == null) continue;

                uint rgb = ColourOf(slot);
                Color face = UiFactory.ToColor(CosmeticColor.FromHex(rgb));
                Color edge = face * 0.55f;
                edge.a = 1f;
                view.SetColor(id + MenuLayout.ChipSuffix, edge);
                view.SetColor(id + MenuLayout.ChipSuffix + MenuLayout.FaceSuffix, face);
                if (slot == GearSlot.Skin)
                {
                    view.SetText(id + MenuLayout.ValueSuffix, SettingsText.Choice(GearText.SkinTone(rgb), true));
                    continue;
                }
                // The first colours of a hat, of clothes and so on are colours like the others: only what an outfit or the board came with has no name
                view.SetText(id + MenuLayout.ValueSuffix, GearText.Colour(!IsBoots(slot) || GearSettings.HasColor(slot), rgb));
            }
        }

        /// <summary>A piece's colour as it is worn: the boots have the outfit's until one is picked.</summary>
        private static uint ColourOf(GearSlot slot)
        {
            if (slot != GearSlot.Boots || GearSettings.HasColor(slot)) return GearSettings.GetColor(slot);
            Color32 worn = GearLook.For(GearSurface.Boots).color;
            return (uint)(worn.r << 16 | worn.g << 8 | worn.b);
        }

        /// <summary>The line under the rows, about the row the cursor is on, and the rider beside them, who shows it.</summary>
        private void RefreshGearHint()
        {
            string id = CurrentItem();
            KeepLefts(id);
            switch (_screen)
            {
                case Page.Gear:
                    SetGearLine(Page.Gear, MenuLayout.GearHint, GearHintFor(id));
                    if (id == MenuLayout.GearClothes) SetClothesCaption(MenuLayout.GearCaption);
                    else if (id == MenuLayout.GearHair) SetHairCaption(MenuLayout.GearCaption);
                    else if (id == MenuLayout.GearGoggles) SetGogglesCaption(MenuLayout.GearCaption);
                    else if (id == MenuLayout.GearGloves) SetGlovesCaption(MenuLayout.GearCaption);
                    else SetCaption(MenuLayout.GearCaption, id == MenuLayout.GearHat, GearCaptionFor(id));
                    break;
                case Page.Hat:
                    SetGearLine(Page.Hat, MenuLayout.HatHint, HatHintFor(id));
                    SetCaption(MenuLayout.HatCaption, true, GearText.Hat(GearSettings.Hat));
                    break;
                case Page.Clothes:
                    SetGearLine(Page.Clothes, MenuLayout.ClothesHint, ClothesHintFor(id));
                    SetClothesCaption(MenuLayout.ClothesCaption);
                    break;
                case Page.Hair:
                    SetGearLine(Page.Hair, MenuLayout.HairHint, ExtrasHintFor(id));
                    if (id == MenuLayout.HairSkin) SetExtrasCaption(MenuLayout.HairCaption, GearText.TheSkin, GearText.SkinTone(GearSettings.GetColor(GearSlot.Skin)));
                    else SetHairCaption(MenuLayout.HairCaption);
                    break;
                case Page.Goggles:
                    SetGearLine(Page.Goggles, MenuLayout.GoggleHint, ExtrasHintFor(id));
                    SetGogglesCaption(MenuLayout.GoggleCaption);
                    break;
                case Page.Gloves:
                    SetGearLine(Page.Gloves, MenuLayout.GloveHint, ExtrasHintFor(id));
                    SetGlovesCaption(MenuLayout.GloveCaption);
                    break;
                case Page.Boots:
                    SetGearLine(Page.Boots, MenuLayout.BootsHint, BootsHintFor(id));
                    SetCaption(MenuLayout.BootsCaption, false, BootsCaptionFor(id));
                    break;
                case Page.Tint:
                    SetGearLine(Page.Tint, MenuLayout.TintHint,
                        GearSettings.HasColor(_tintSlot) ? GearText.ColourLine(ColourWheel.ToRgb(_tint)) : GearText.ColourHint(_tintSlot, false));
                    break;
                case Page.Picture:
                    RefreshPictureHint();
                    break;
                case Page.Ride:
                    RefreshRideHint(id);
                    break;
            }
            AimPreview();
        }

        private void SetGearLine(Page page, string id, string line)
        {
            bool note = _hintFlash > 0f && _gearNote != null;
            _views[page].SetText(id, note ? _gearNote : line);
            _views[page].SetTextColor(id, UiFactory.ToColor(note && _gearNoteBad ? UiColors.Warning : UiColors.Dim));
        }

        private void SetCaption(string id, bool hat, string shown)
        {
            SetCaption(id, GearText.Caption(CurrentRider(BestDistance()), hat, shown), shown);
        }

        private void SetClothesCaption(string id)
        {
            string shown = GearText.Clothes(GearSettings.Jacket, GearSettings.Pants);
            SetCaption(id, GearText.ClothesCaption(CurrentRider(BestDistance()), shown), shown);
        }

        private void SetHairCaption(string id) => SetExtrasCaption(id, GearText.TheHair, GearText.Hair(GearSettings.Hair));

        private void SetGogglesCaption(string id) => SetExtrasCaption(id, GearText.TheGoggles, GearText.Goggles(GearSettings.Goggles));

        private void SetGlovesCaption(string id) => SetExtrasCaption(id, GearText.TheGloves, GearText.Gloves(GearSettings.Gloves));

        private void SetExtrasCaption(string id, string whose, string shown)
        {
            SetCaption(id, GearText.ExtrasCaption(CurrentRider(BestDistance()), whose, shown), shown);
        }

        // In the warning colour where the outfit keeps its own and the caption says so
        private void SetCaption(string id, string caption, string shown)
        {
            UiView view = _views[_screen];
            view.SetText(id, caption);
            view.SetTextColor(id, UiFactory.ToColor(caption == shown ? UiColors.White : UiColors.Warning));
        }

        /// <summary>Say something in place of the row's line for a moment.</summary>
        private void Note(string line, bool bad)
        {
            _gearNote = line;
            _gearNoteBad = bad;
            _hintFlash = GearNoteSeconds;
            RefreshGearHint();
        }

        private string GearHintFor(string id)
        {
            switch (id)
            {
                case MenuLayout.GearTop: return GearText.TopHint(GearSettings.Top);
                case MenuLayout.GearBase: return GearText.BaseHint(GearSettings.Base);
                case MenuLayout.GearTopPicture: return GearText.PictureHint(GearPictures.Has(true));
                case MenuLayout.GearBasePicture: return GearText.PictureHint(GearPictures.Has(false));
                case MenuLayout.GearHat: return GearText.HatHint(GearSettings.Hat);
                case MenuLayout.GearClothes: return WearsClothes() ? GearText.ClothesHint : GearText.ClothesWaitHint;
                case MenuLayout.GearHair: return GearText.HairHint(GearSettings.Hair);
                case MenuLayout.GearGoggles: return GearText.GogglesHint(GearSettings.Goggles);
                case MenuLayout.GearGloves: return GearText.GlovesHint(GearSettings.Gloves);
                case MenuLayout.GearBoots: return GearText.BootsHint;
                case MenuLayout.GearReset: return IsArmed(Page.Gear, id) ? GearText.ResetArmedHint : GearText.ResetHint;
                default: return string.Empty;
            }
        }

        private string HatHintFor(string id)
        {
            switch (id)
            {
                case MenuLayout.HatStyle: return GearText.HatHint(GearSettings.Hat);
                case MenuLayout.HatColours: return HatTakesColours() ? GearText.HatPairsHint : GearText.NoHatHint;
                case MenuLayout.HatMain: return GearText.ColourHint(GearSlot.Hat, true);
                case MenuLayout.HatTrim: return GearText.ColourHint(GearSlot.HatTrim, true);
                default: return string.Empty;
            }
        }

        private static string ExtrasHintFor(string id)
        {
            switch (id)
            {
                case MenuLayout.HairStyle: return GearText.HairHint(GearSettings.Hair);
                case MenuLayout.HairMain: return SlotHint(GearSlot.Hair);
                case MenuLayout.HairSkin: return GearText.TakesSkin(CurrentRider(BestDistance()).Type) ? SlotHint(GearSlot.Skin) : GearText.SkinWaitHint;
                case MenuLayout.GoggleStyle: return GearText.GogglesHint(GearSettings.Goggles);
                case MenuLayout.GoggleFrame: return SlotHint(GearSlot.GoggleFrame);
                case MenuLayout.GoggleLens: return SlotHint(GearSlot.GoggleLens);
                case MenuLayout.GloveStyle: return GearText.GlovesHint(GearSettings.Gloves);
                case MenuLayout.GloveMain: return SlotHint(GearSlot.Glove);
                case MenuLayout.GloveTrim: return SlotHint(GearSlot.GloveTrim);
                default: return string.Empty;
            }
        }

        private static string SlotHint(GearSlot slot) => TakesColour(slot) ? GearText.ColourHint(slot, true) : GearText.NoStyleHint;

        private static string BootsHintFor(string id)
        {
            switch (id)
            {
                case MenuLayout.BootsMain: return GearText.ColourHint(GearSlot.Boots, GearSettings.HasColor(GearSlot.Boots));
                case MenuLayout.BootsBindings: return GearText.ColourHint(GearSlot.Bindings, true);
                case MenuLayout.BootsStraps: return GearText.ColourHint(GearSlot.Straps, true);
                default: return string.Empty;
            }
        }

        private static string BootsCaptionFor(string id)
        {
            return id == MenuLayout.BootsBindings ? "BINDINGS" : id == MenuLayout.BootsStraps ? "STRAPS" : "BOOTS";
        }

        private static bool WearsClothes() => GearText.TakesClothes(CurrentRider(BestDistance()).Type);

        private static string ClothesHintFor(string id)
        {
            if (id == MenuLayout.ClothesBack) return string.Empty;
            if (!WearsClothes()) return GearText.ClothesWaitHint;
            switch (id)
            {
                case MenuLayout.ClothesJacket: return GearText.JacketHint(GearSettings.Jacket);
                case MenuLayout.ClothesPants: return GearText.PantsHint(GearSettings.Pants);
                case MenuLayout.ClothesJacketMain: return GearText.ColourHint(GearSlot.Jacket, true);
                case MenuLayout.ClothesJacketTrim: return GearText.ColourHint(GearSlot.JacketTrim, true);
                case MenuLayout.ClothesPantsMain: return GearText.ColourHint(GearSlot.Pants, true);
                case MenuLayout.ClothesPantsTrim:
                    return Gear.HasTrim(GearSettings.Pants) ? GearText.ColourHint(GearSlot.PantsTrim, true) : GearText.NoTrimHint;
                default: return string.Empty;
            }
        }

        /// <summary>Under the rider: the name of what he shows.</summary>
        private static string GearCaptionFor(string id)
        {
            switch (id)
            {
                case MenuLayout.GearTop:
                case MenuLayout.GearTopPicture: return GearText.Top(GearSettings.Top);
                case MenuLayout.GearBase:
                case MenuLayout.GearBasePicture: return GearText.Base(GearSettings.Base);
                case MenuLayout.GearHat: return GearText.Hat(GearSettings.Hat);
                case MenuLayout.GearBoots: return "BOOTS";
                default: return CurrentRider(BestDistance()).Name.ToUpperInvariant();
            }
        }

        #endregion

        #region The rider beside the rows

        /// <summary>The box a page has for the rider, or null for a page without one.</summary>
        private static string PreviewBoxOf(Page page)
        {
            switch (page)
            {
                case Page.Settings: return MenuLayout.SetPreview;
                case Page.Gear: return MenuLayout.GearPreview;
                case Page.Hat: return MenuLayout.HatPreview;
                case Page.Clothes: return MenuLayout.ClothesPreview;
                case Page.Hair: return MenuLayout.HairPreview;
                case Page.Goggles: return MenuLayout.GogglePreview;
                case Page.Gloves: return MenuLayout.GlovePreview;
                case Page.Boots: return MenuLayout.BootsPreview;
                case Page.Tint: return MenuLayout.TintPreview;
                case Page.Picture: return MenuLayout.PicPreview;
                case Page.Ride: return MenuLayout.RidePreview;
                case Page.Shop: return MenuLayout.ShopPreview;
                default: return null;
            }
        }

        /// <summary>One picture of the rider serves all the pages that show him: it goes to the one that is up.</summary>
        private void MovePreview(Page page)
        {
            string id = PreviewBoxOf(page);
            RectTransform box = id != null ? _views[page].Rect(id) : null;
            if (box == null || _preview == null || box == _previewBox) return;
            _previewBox = box;
            _preview.rectTransform.SetParent(box, false);
            FitPreview();
        }

        /// <summary>Turn the preview to what the cursor is on: the whole rider, the board, the boots, his head, his face, his hands, the clothes, or the face being fitted.</summary>
        private void AimPreview()
        {
            if (_previewSource == null || _previewFailed) return;

            PreviewView look = PreviewView.Rider;
            bool top = true;
            switch (_screen)
            {
                case Page.Gear:
                    switch (CurrentItem())
                    {
                        case MenuLayout.GearTop:
                        case MenuLayout.GearTopPicture:
                            look = PreviewView.Board;
                            break;
                        case MenuLayout.GearBase:
                        case MenuLayout.GearBasePicture:
                            look = PreviewView.Board;
                            top = false;
                            break;
                        case MenuLayout.GearHat:
                        case MenuLayout.GearHair:
                        case MenuLayout.GearGoggles:
                        case MenuLayout.GearGloves:
                        case MenuLayout.GearClothes:
                        case MenuLayout.GearBoots:
                            look = LookFor(PageBehind(CurrentItem()));
                            break;
                    }
                    break;
                case Page.Hair:
                    look = CurrentItem() == MenuLayout.HairSkin ? PreviewView.Skin : LookFor(_screen);
                    break;
                case Page.Hat:
                case Page.Goggles:
                case Page.Gloves:
                case Page.Clothes:
                case Page.Boots:
                    look = LookFor(_screen);
                    break;
                case Page.Tint:
                    look = LookFor(PageOf(_tintSlot));
                    break;
                case Page.Picture:
                    look = PreviewView.Face;
                    top = _picTop;
                    break;
                case Page.Ride:
                    look = GearSettings.Ride == RideKind.SnowBike || IsRideColour(CurrentItem()) ? PreviewView.Bike : PreviewView.Rider;
                    break;
                case Page.Shop:
                    look = ShopShowsBike() ? PreviewView.Bike : PreviewView.Rider;
                    break;
            }

            if (_previewSource.View == look && _previewSource.ShowsTop == top) return;
            try
            {
                _previewSource.Show(look, top);
            }
            catch (Exception ex)
            {
                NoteFailure(ref _previewFailed, "The rider preview", ex);
            }
        }

        /// <summary>What to look at while something of this page is chosen.</summary>
        private static PreviewView LookFor(Page page)
        {
            switch (page)
            {
                case Page.Hat:
                case Page.Goggles: return PreviewView.Head;
                case Page.Hair: return PreviewView.Hair;
                case Page.Gloves: return PreviewView.Hands;
                case Page.Clothes: return PreviewView.Clothes;
                case Page.Boots: return PreviewView.Feet;
                case Page.Ride: return PreviewView.Bike;
                default: return PreviewView.Rider;
            }
        }

        #endregion

        #region A colour

        // Which piece's colour the page is for, and the colour as the wheel holds it: a grey or a black
        // set from the bars does not make it forget the hue
        private GearSlot _tintSlot;
        private Hsv _tint;

        private RawImage _wheel, _hueStrip, _strengthStrip, _brightStrip;
        private Texture2D _wheelTexture, _hueTexture, _strengthTexture, _brightTexture;
        private readonly byte[] _strip = new byte[ColourWheel.StripLength * 4];

        private void OpenTint(GearSlot slot)
        {
            if (IsBike(slot) && NoBikeYet()) return;
            if (IsHat(slot) && NoHatOfHisOwn()) return;
            if (slot == GearSlot.PantsTrim && NoTrim()) return;
            if (NoStyleYet(slot)) return;
            PlayUi(SoundId.UiSelect);
            _tintSlot = slot;
            StartTint();
            Show(Page.Tint);
        }

        private void StartTint()
        {
            _tint = ColourWheel.FromRgb(ColourOf(_tintSlot));
        }

        /// <summary>A point of the screen on the wheel, from its middle in shares of its radius.</summary>
        private Vector2 WheelPoint(Vector2 screen)
        {
            RectTransform wheel = _wheel.rectTransform;
            float radius = wheel.rect.width * ColourWheel.RadiusShare;
            return radius > 0f ? (LocalPoint(wheel, screen) - wheel.rect.center) / radius : Vector2.zero;
        }

        private void PickOnWheel(Vector2 point)
        {
            SetTint(ColourWheel.Pick(point.x, point.y, _tint.V), true, false);
        }

        private void SetHue(float degrees) => SetTint(new Hsv(degrees, _tint.S, _tint.V), true, true);

        private void SetStrength(float share) => SetTint(new Hsv(_tint.H, share, _tint.V), true, false);

        private void SetBrightness(float share) => SetTint(new Hsv(_tint.H, _tint.S, share), false, false);

        /// <summary>
        /// Wear this colour, from now on and while it is still being dragged. lift for a change that would
        /// not show on the near black some pieces come in (ColourWheel.LiftFirst).
        /// </summary>
        private void SetTint(Hsv tint, bool lift, bool liftStrength)
        {
            if (lift && !GearSettings.HasColor(_tintSlot)) tint = ColourWheel.LiftFirst(tint, liftStrength);
            _tint = tint;
            GearSettings.SetColor(_tintSlot, ColourWheel.ToRgb(tint));
            RefreshTint();
        }

        private void RefreshTint()
        {
            UiView view = _views[Page.Tint];
            MakeTintTextures();

            view.SetText(MenuLayout.TintTitle, GearText.ColourTitle(_tintSlot));
            view.SetText(MenuLayout.TintHue + MenuLayout.ValueSuffix, GearText.Hue(_tint.H));
            view.SetText(MenuLayout.TintStrength + MenuLayout.ValueSuffix, UiText.Percent(_tint.S));
            view.SetText(MenuLayout.TintBright + MenuLayout.ValueSuffix, UiText.Percent(_tint.V));
            view.SetTextColor(MenuLayout.TintOriginal, UiFactory.ToColor(GearSettings.HasColor(_tintSlot) ? UiColors.White : UiColors.Dim));

            ColourWheel.StrengthStrip(_tint, _strip);
            Fill(_strengthTexture, _strip);
            ColourWheel.BrightnessStrip(_tint, _strip);
            Fill(_brightTexture, _strip);
            float shown = ColourWheel.Shown(_tint.V);
            _wheel.color = new Color(shown, shown, shown, 1f);
            view.SetColor(MenuLayout.TintMarkerFace, UiFactory.ToColor(CosmeticColor.FromHex(ColourWheel.ToRgb(_tint))));

            PlaceTint();
            RefreshGearHint();
        }

        /// <summary>The marker on the wheel and the marks on the bars, by anchors, so that they stay right in a box of any size.</summary>
        private void PlaceTint()
        {
            UiView view = _views[Page.Tint];
            ColourWheel.Place(_tint, out float x, out float y);
            RectTransform marker = view.Rect(MenuLayout.TintMarker);
            var at = new Vector2(0.5f + x * ColourWheel.RadiusShare, 0.5f + y * ColourWheel.RadiusShare);
            marker.anchorMin = at;
            marker.anchorMax = at;
            marker.anchoredPosition = Vector2.zero;

            PlaceMark(view, MenuLayout.TintHue, _tint.H / 360f);
            PlaceMark(view, MenuLayout.TintStrength, _tint.S);
            PlaceMark(view, MenuLayout.TintBright, _tint.V);
        }

        private static void PlaceMark(UiView view, string id, float share)
        {
            RectTransform mark = view.Rect(id + MenuLayout.MarkSuffix);
            share = Mathf.Clamp01(share);
            mark.anchorMin = new Vector2(share, mark.anchorMin.y);
            mark.anchorMax = new Vector2(share, mark.anchorMax.y);
            mark.pivot = new Vector2(share, mark.pivot.y);
            mark.anchoredPosition = Vector2.zero;
        }

        /// <summary>The wheel and the strips, made when the page is first opened.</summary>
        private void MakeTintTextures()
        {
            if (_wheelTexture != null) return;

            _wheelTexture = NewPicture("Colour Wheel", ColourWheel.Size, ColourWheel.Size, true);
            Fill(_wheelTexture, ColourWheel.Render());
            _wheel.texture = _wheelTexture;

            _hueTexture = NewPicture("Hues", ColourWheel.StripLength, 1, false);
            ColourWheel.HueStrip(_strip);
            Fill(_hueTexture, _strip);
            _hueStrip.texture = _hueTexture;
            _strengthTexture = NewPicture("Strengths", ColourWheel.StripLength, 1, false);
            _strengthStrip.texture = _strengthTexture;
            _brightTexture = NewPicture("Brightnesses", ColourWheel.StripLength, 1, false);
            _brightStrip.texture = _brightTexture;
        }

        private static Texture2D NewPicture(string name, int width, int height, bool mipmaps)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, mipmaps)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                ignoreMipmapLimit = true
            };
        }

        private static void Fill(Texture2D texture, byte[] pixels)
        {
            texture.SetPixelData(pixels, 0);
            texture.Apply(texture.mipmapCount > 1, false);
        }

        #endregion
    }
}
