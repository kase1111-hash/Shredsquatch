using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The page that puts a picture of the player's own on the top or the base of the board: choosing
    /// it (PicturePicker), fitting it under the board's outline by hand or with the bars, with the board
    /// itself beside it showing every movement, and keeping it (GearPictures).
    /// </summary>
    public partial class GameFlowUI
    {
        // What the board shows while a picture is moved: a quarter of a face each way, quick to draw
        private const int FitWidth = 128;
        private const int FitHeight = 640;

        // The mask with the board's outline: its longer side
        private const int FrameSize = 512;
        private const float WheelZoom = 1.12f;

        private bool _picTop;
        private bool _picOpen;
        private bool _hadFocus = true;
        private BoardPicture _picture;
        private BoardFit _fit;
        private bool _fitDirty;
        private PictureState _pictureState;     // what was last said about a picture on its way

        private RectTransform _stage;
        private RawImage _stagePicture, _stageFrame;
        private Texture2D _pictureTexture, _frameTexture;
        private readonly byte[] _fitFace = new byte[FitWidth * FitHeight * 4];
        private readonly Vector3[] _corners = new Vector3[4];

        private void BuildPicturePage()
        {
            UiView view = _views[Page.Picture];
            _stage = view.Rect(MenuLayout.PicStage);
            _stage.gameObject.AddComponent<RectMask2D>();
            _stagePicture = AddPicture(_stage, "Picture");
            _stagePicture.rectTransform.anchorMin = _stagePicture.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _stageFrame = AddPicture(_stage, "Board");
            _stageFrame.raycastTarget = true;
            _stagePicture.gameObject.SetActive(false);
            _stageFrame.gameObject.SetActive(false);

            var drag = _stage.gameObject.AddComponent<UiDraggable>();
            drag.Dragged = (at, was) => MovePicture(at, was, 1f);
            drag.Pinched = MovePicture;
            drag.Scrolled = (at, notches) => MovePicture(at, at, Mathf.Pow(WheelZoom, notches));

            AddBar(Page.Picture, MenuLayout.PicZoom, share => SetPictureBar(MenuLayout.PicZoom, share));
            AddBar(Page.Picture, MenuLayout.PicAcross, share => SetPictureBar(MenuLayout.PicAcross, share));
            AddBar(Page.Picture, MenuLayout.PicAlong, share => SetPictureBar(MenuLayout.PicAlong, share));

            // Only a game with a folder of pictures has a row for it
            if (!PicturePicker.Source.HasFolder) _items[Page.Picture].Remove(MenuLayout.PicFolder);
        }

        #region Coming and going

        // Decoding a picture takes a moment, so it waits for the first frames to be on the screen, and
        // each face has a frame of its own
        private const int FirstFrames = 3;
        private int _framesUp;

        /// <summary>The kept pictures onto the board, once, soon after the start.</summary>
        private void LoadPicturesOnce()
        {
            if (_framesUp > FirstFrames) return;
            _framesUp++;
            if (_framesUp == FirstFrames - 1)
            {
                // Without its file (a browser that cleared its storage) the choice would name what is not there
                if (GearSettings.Top == BoardTop.Picture && !GearPictures.Load(true)) GearSettings.Top = BoardTop.Alibi;
            }
            else if (_framesUp == FirstFrames)
            {
                if (GearSettings.Base == BoardBase.Picture && !GearPictures.Load(false)) GearSettings.Base = BoardBase.Alibi;
            }
        }

        private void OpenPicture(bool top)
        {
            _picTop = top;
            _picOpen = true;
            _pictureState = PictureState.Idle;
            PicturePicker.Source.Refresh();

            // The one there is, as it was fitted, to push about again
            BoardPicture kept = GearPictures.Open(top);
            LayPicture(kept, kept != null ? GearPictures.Fit(top, kept) : default);
            Show(Page.Picture, kept != null ? MenuLayout.PicZoom : null);
        }

        /// <summary>
        /// The page is left, by whatever road: the board shows what the settings say again, and no picture
        /// is wanted any more. Safe to call any time.
        /// </summary>
        private void EndPicture()
        {
            if (!_picOpen) return;
            _picOpen = false;
            PicturePicker.Source.Disarm();
            GearLook.EndShowFace();
            LayPicture(null, default);
        }

        private void DestroyPictureTextures()
        {
            Destroy(_pictureTexture);
            Destroy(_frameTexture);
            _pictureTexture = null;
            _frameTexture = null;
        }

        /// <summary>Put a picture on the page, or none.</summary>
        private void LayPicture(BoardPicture picture, BoardFit fit)
        {
            _picture = picture;
            _fit = fit;
            _fitDirty = picture != null;
            if (_pictureTexture != null) Destroy(_pictureTexture);
            _pictureTexture = picture != null ? picture.ToTexture() : null;
            _stagePicture.texture = _pictureTexture;
            _stagePicture.gameObject.SetActive(picture != null);
            _stageFrame.gameObject.SetActive(picture != null);
        }

        private void KeepPicture()
        {
            if (_picture == null)
            {
                NeedsPicture();
                return;
            }
            PlayUi(SoundId.UiSelect);
            bool top = _picTop;
            bool kept = GearPictures.Use(top, _picture, _fit);
            Show(Page.Gear, top ? MenuLayout.GearTopPicture : MenuLayout.GearBasePicture);
            if (!kept) Note(GearText.NotKept, true);
        }

        private bool ActivatePicture(string id)
        {
            switch (id)
            {
                case MenuLayout.PicPick:
                    ChoosePicture();
                    return true;
                case MenuLayout.PicFolder:
                    PlayUi(SoundId.UiSelect);
                    PicturePicker.Source.OpenFolder();
                    return true;
                case MenuLayout.PicTurn:
                    ChangeFit(_fit.Turned);
                    return true;
                case MenuLayout.PicFlip:
                    ChangeFit(_fit.Flipped);
                    return true;
                case MenuLayout.PicUse:
                    KeepPicture();
                    return true;
                case MenuLayout.PicCancel:
                    BackFromGear();
                    return true;
                default:
                    return false;
            }
        }

        #endregion

        #region Choosing

        private void ChoosePicture()
        {
            IPictureSource source = PicturePicker.Source;
            PlayUi(SoundId.UiSelect);
            if (source.OpensItself)
            {
                // The page has opened its window by now, unless the press came from a gamepad, which
                // no browser takes for one
                Gamepad pad = Gamepad.current;
                if (pad != null && pad.buttonSouth.wasPressedThisFrame) Note(GearText.BrowserPadHint, true);
                return;
            }
            source.Open();
            if (source.HasFolder && source.Name == null) Note(GearText.NoFilesHint, true);
        }

        private void StepPictureFile(int direction)
        {
            IPictureSource source = PicturePicker.Source;
            if (!source.HasFolder) return;
            PlayUi(SoundId.UiMove);
            source.Step(direction);
            if (source.Name == null) Note(GearText.NoFilesHint, true);
        }

        /// <summary>Each frame while the page is up: the button's place for the browser, a picture that has come, and the board.</summary>
        private void UpdatePicture()
        {
            IPictureSource source = PicturePicker.Source;
            WatchFolder(source);
            source.Arm(ScreenShares(_views[Page.Picture].Rect(MenuLayout.PicPick)), CurrentItem() == MenuLayout.PicPick);

            PictureState state = source.State;
            if (state == PictureState.Ready)
            {
                BoardPicture picture = null;
                if (source.TryTake(out byte[] file)) picture = BoardPicture.Read(file, source.Clean, out state);
                else state = PictureState.Failed;
                if (picture != null)
                {
                    LayPicture(picture, BoardFit.Default(picture.Width, picture.Height));
                    _pictureState = PictureState.Idle;
                    _hintFlash = 0f;
                    RefreshPicture();
                    PlayUi(SoundId.UiSelect);
                }
                else
                {
                    SayPicture(state);
                }
            }
            else if (state != PictureState.Idle && state != _pictureState)
            {
                SayPicture(state);
            }

            if (!_fitDirty || _picture == null) return;
            _fitDirty = false;
            _fit.Render(_picture.Pixels, _picture.Width, _picture.Height, _fitFace, FitWidth, FitHeight);
            GearLook.ShowFace(_picTop, _fitFace);
        }

        private void SayPicture(PictureState state)
        {
            _pictureState = state;
            if (GearText.IsTrouble(state)) Note(GearText.State(state), true);
            else RefreshPicture();
        }

        /// <summary>A part's box in shares of the screen from its bottom left.</summary>
        private Rect ScreenShares(RectTransform rect)
        {
            rect.GetWorldCorners(_corners);
            float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height);
            return Rect.MinMaxRect(_corners[0].x / w, _corners[0].y / h, _corners[2].x / w, _corners[2].y / h);
        }

        /// <summary>The player is back from another window, where he may have put pictures in the folder: look again.</summary>
        private void WatchFolder(IPictureSource source)
        {
            bool focused = Application.isFocused;
            bool back = focused && !_hadFocus;
            _hadFocus = focused;
            if (!back || !source.HasFolder) return;
            source.Refresh();
            RefreshPicture();
        }

        #endregion

        #region Fitting

        private void NeedsPicture()
        {
            PlayUi(SoundId.UiBack);
            Note(GearText.NeedPicture, true);
        }

        private void ChangeFit(Func<int, int, BoardFit> change)
        {
            if (_picture == null)
            {
                NeedsPicture();
                return;
            }
            PlayUi(SoundId.UiMove);
            SetFit(change(_picture.Width, _picture.Height));
        }

        private void SetFit(BoardFit fit)
        {
            _fit = fit;
            _fitDirty = true;
            RefreshPicture();
        }

        /// <summary>The picture follows the fingers: moved from was to at, and spread about the point between them.</summary>
        private void MovePicture(Vector2 at, Vector2 was, float spread)
        {
            if (_picture == null || (at == was && spread == 1f)) return;
            float width = BoardWidthOnStage();
            if (width <= 0f) return;

            Vector2 from = (LocalPoint(_stage, was) - _stage.rect.center) / width;
            Vector2 to = (LocalPoint(_stage, at) - _stage.rect.center) / width;
            SetFit(_fit.Moved(_picture.Width, _picture.Height, to.x - from.x, to.y - from.y, spread, from.x, from.y));
        }

        private float BoardWidthOnStage()
        {
            Vector2 box = _stage.rect.size;
            return FitFrame.BoardLength(box.x, box.y) / BoardFit.FaceAspect;
        }

        private float PictureBar(string id)
        {
            if (_picture == null) return 0f;
            switch (id)
            {
                case MenuLayout.PicZoom: return _fit.ZoomShare;
                case MenuLayout.PicAcross: return _fit.AcrossShare(_picture.Width, _picture.Height);
                default: return _fit.AlongShare(_picture.Width, _picture.Height);
            }
        }

        private void SetPictureBar(string id, float share)
        {
            if (_picture == null)
            {
                Note(GearText.NeedPicture, true);
                return;
            }
            int w = _picture.Width, h = _picture.Height;
            switch (id)
            {
                case MenuLayout.PicZoom:
                    SetFit(_fit.WithZoomShare(w, h, share));
                    break;
                case MenuLayout.PicAcross:
                    SetFit(_fit.WithAcrossShare(w, h, share));
                    break;
                default:
                    SetFit(_fit.WithAlongShare(w, h, share));
                    break;
            }
        }

        private void StepPictureBar(string id, int direction, bool repeat)
        {
            if (_picture == null)
            {
                if (!repeat) NeedsPicture();
                return;
            }
            SetPictureBar(id, BoardFit.StepShare(PictureBar(id), direction, repeat));
            if (!repeat) PlayUi(SoundId.UiMove);
        }

        #endregion

        #region What it says

        private void RefreshPicture()
        {
            UiView view = _views[Page.Picture];
            IPictureSource source = PicturePicker.Source;
            bool there = _picture != null;

            view.SetText(MenuLayout.PicTitle, GearText.PictureTitle(_picTop));
            RefreshPickRow(view, source, there);
            view.SetText(MenuLayout.PicEmpty, there ? string.Empty : GearText.Empty);

            SetSlider(view, MenuLayout.PicZoom, PictureBar(MenuLayout.PicZoom), there ? GearText.Zoom(_fit.Zoom) : string.Empty);
            SetSlider(view, MenuLayout.PicAcross, PictureBar(MenuLayout.PicAcross), there ? UiText.Percent(PictureBar(MenuLayout.PicAcross)) : string.Empty);
            SetSlider(view, MenuLayout.PicAlong, PictureBar(MenuLayout.PicAlong), there ? UiText.Percent(PictureBar(MenuLayout.PicAlong)) : string.Empty);

            bool across = false, along = false;
            if (there) _fit.Room(_picture.Width, _picture.Height, out across, out along);
            Ink(view, MenuLayout.PicZoom, there);
            Ink(view, MenuLayout.PicAcross, across);
            Ink(view, MenuLayout.PicAlong, along);
            Ink(view, MenuLayout.PicTurn, there);
            Ink(view, MenuLayout.PicFlip, there);
            Ink(view, MenuLayout.PicUse, there);

            PlacePicture();
            RefreshGearHint();
        }

        private static void Ink(UiView view, string id, bool works)
        {
            view.SetTextColor(id, UiFactory.ToColor(works ? UiColors.White : UiColors.Dim));
        }

        /// <summary>The first row: the folder's picture by name, or the button that opens the file window.</summary>
        private static void RefreshPickRow(UiView view, IPictureSource source, bool there)
        {
            string value = MenuLayout.PicPick + MenuLayout.ValueSuffix;
            if (source.HasFolder)
            {
                string name = source.Name != null ? GearText.FileName(source.Name) : there ? "KEPT" : "NONE YET";
                view.SetText(value, SettingsText.Choice(name, source.HasMore));
                return;
            }
            view.SetText(MenuLayout.PicPick, there ? GearText.ChooseAgain : GearText.Choose);
            view.SetText(value, string.Empty);
            Text label = view.Label(MenuLayout.PicPick);
            if (label != null) label.alignment = TextAnchor.MiddleCenter;
        }

        private void RefreshPictureHint()
        {
            SetGearLine(Page.Picture, MenuLayout.PicHint, PictureHintFor(CurrentItem()));
        }

        private string PictureHintFor(string id)
        {
            IPictureSource source = PicturePicker.Source;
            if (_pictureState == PictureState.Reading) return GearText.Reading;
            if (id == MenuLayout.PicPick)
            {
                if (GearText.IsTrouble(_pictureState)) return GearText.State(_pictureState);
                if (source.OpensItself) return GearText.BrowserHint;
                if (!source.HasFolder) return GearText.FileHint;
                return source.HasMore || source.Name != null ? GearText.FilesHint : GearText.NoFilesHint;
            }
            if (id == MenuLayout.PicFolder) return GearText.FolderHint;
            if (id == MenuLayout.PicCancel) return GearText.CancelHint;
            if (_picture == null) return GearText.NeedPicture;

            _fit.Room(_picture.Width, _picture.Height, out bool across, out bool along);
            switch (id)
            {
                case MenuLayout.PicAcross when !across: return GearText.AcrossFullHint;
                case MenuLayout.PicAlong when !along: return GearText.AlongFullHint;
                case MenuLayout.PicTurn: return GearText.TurnHint;
                case MenuLayout.PicFlip: return GearText.FlipHint;
                case MenuLayout.PicUse: return GearText.UseHint;
                default: return ControlScheme.Touch ? GearText.FitTouchHint : GearText.FitHint;
            }
        }

        /// <summary>The picture under the outline, as big, as far over, as turned and mirrored as the fit has it.</summary>
        private void PlacePicture()
        {
            // The browser's button is centred: a layout placed again sets it to the left
            if (!PicturePicker.Source.HasFolder)
            {
                Text label = _views[Page.Picture].Label(MenuLayout.PicPick);
                if (label != null) label.alignment = TextAnchor.MiddleCenter;
            }
            if (_picture == null) return;

            FitFrameTexture();
            float board = BoardWidthOnStage();
            _fit.Window(_picture.Width, _picture.Height, out float across, out float along);
            var size = new Vector2(board / across, board * BoardFit.FaceAspect / along);

            RectTransform rect = _stagePicture.rectTransform;
            bool side = (_fit.Turn & 1) != 0;
            rect.sizeDelta = side ? new Vector2(size.y, size.x) : size;
            rect.anchoredPosition = new Vector2((0.5f - _fit.X) * size.x, (0.5f - _fit.Y) * size.y);
            // Mirrored on the page after it was turned, which is mirrored first and then turned the other way
            rect.localScale = new Vector3(_fit.Flip ? -1f : 1f, 1f, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, (_fit.Flip ? 90f : -90f) * _fit.Turn);
        }

        /// <summary>The mask with the board's outline, drawn for the stage's shape.</summary>
        private void FitFrameTexture()
        {
            Vector2 box = _stage.rect.size;
            if (box.x <= 0f || box.y <= 0f) return;
            float scale = FrameSize / Mathf.Max(box.x, box.y);
            int width = Mathf.Max(8, Mathf.RoundToInt(box.x * scale)), height = Mathf.Max(8, Mathf.RoundToInt(box.y * scale));
            if (_frameTexture != null && _frameTexture.width == width && _frameTexture.height == height) return;

            if (_frameTexture != null) Destroy(_frameTexture);
            _frameTexture = NewPicture("Board Outline", width, height, false);
            Fill(_frameTexture, FitFrame.Render(width, height, t => Art.BoardArt.HalfWidth(t * Art.BoardArt.HalfLength) / (Art.RiderProportions.BoardWidth * 0.5f)));
            _stageFrame.texture = _frameTexture;
        }

        #endregion
    }
}
