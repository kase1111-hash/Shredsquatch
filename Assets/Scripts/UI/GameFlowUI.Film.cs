using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Film;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The page of the closing film (SasquatchFilmDirector): the camera is the player's, with the mouse, a finger,
    /// the keys or the pad, and so is the moment to go. Nothing pauses it, for there is nothing to lose. And
    /// ENCORE on the title, there from the day it can have been seen.
    /// </summary>
    public partial class GameFlowUI
    {
        private const float FilmInputDelay = 0.9f;          // they were skipping credits a moment ago

        // The buttons step back after so long without a touch, and the line at the foot goes
        private const float FilmRestAfter = 4f, FilmRest = 0.35f, FilmFade = 2.5f;

        private const float FilmDegreesPerScreen = 210f;    // a drag right across the shorter side
        private const float FilmStick = 110f, FilmKeys = 90f;
        private const float FilmZoomSpeed = 7f;             // notches a second
        private const float FilmStickDead = 0.15f;

        private CanvasGroup _filmButtons, _filmFoot;
        private float _filmTouched;                         // when, in unscaled time
        private bool _filmSeen;                             // the first card has lifted: the wait begins with the picture
        private bool _encoreShown;

        /// <summary>What the page has beyond its layout: the pad that is dragged, pinched and scrolled, and what fades.</summary>
        private void BuildFilmPage()
        {
            UiView view = _views[Page.Film];

            // No key goes from the one button to the other: they are clicked and never selected
            _items[Page.Film].Clear();
            view.Clickable(MenuLayout.FilmView).Clicked = SwapFilmView;
            view.Clickable(MenuLayout.FilmLeave).Clicked = LeaveFilm;

            view.Graphic(MenuLayout.FilmPad).raycastTarget = true;
            var pad = view.Rect(MenuLayout.FilmPad).gameObject.AddComponent<UiDraggable>();
            pad.Dragged = TurnFilm;
            pad.Pinched = (at, was, spread) =>
            {
                TurnFilm(at, was);
                if (spread > 0f) ZoomFilm(Mathf.Log(spread) * 7.8f);    // twice as far apart, twice as near
            };
            pad.Scrolled = (at, notches) => ZoomFilm(notches);

            _filmButtons = view.Rect(MenuLayout.FilmButtons).gameObject.AddComponent<CanvasGroup>();
            _filmFoot = view.Rect(MenuLayout.FilmFoot).gameObject.AddComponent<CanvasGroup>();
            _filmFoot.blocksRaycasts = false;
        }

        private void RefreshFilm()
        {
            // Whatever was on the screen a frame ago is gone at once, behind the card
            _groups[Page.Film].alpha = 1f;
            _filmTouched = Time.unscaledTime;
            _filmSeen = false;
            ShowFilmCard(1f);
        }

        /// <summary>Start the film from the results' place or the title's. False when there is none to be had.</summary>
        private bool OpenFilm(GameManager gm)
        {
            try
            {
                return SasquatchFilmDirector.Play(gm);
            }
            catch (System.Exception ex)
            {
                // Nobody is ever held up by it, or left without their results
                Debug.LogWarning("[GameFlowUI] There is no showing it: " + ex.Message);
                return false;
            }
        }

        private void UpdateFilm(GameManager gm, Keyboard keyboard, Gamepad gamepad, bool pausePressed, float now, float dt)
        {
            SasquatchFilmDirector film = SasquatchFilmDirector.Instance;
            if (film == null)
            {
                // Nothing to see: never leave anybody in front of an empty page
                gm.EndFilm();
                return;
            }

            ShowFilmCard(film.Card);
            if (!_filmSeen)
            {
                _filmTouched = now;
                _filmSeen = film.Card < 0.5f;
            }
            float away = now - _filmTouched;
            float rest = Mathf.Clamp01((away - FilmRestAfter) * FilmFade);
            _filmButtons.alpha = Mathf.Lerp(1f, FilmRest, rest);
            _filmFoot.alpha = 1f - rest;

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 1f) _filmTouched = now;
            if (now < _inputLockedUntil) return;

            if (pausePressed || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame))
            {
                LeaveFilm();
                return;
            }
            if ((keyboard != null && keyboard[Key.V].wasPressedThisFrame) || (gamepad != null && gamepad.buttonNorth.wasPressedThisFrame))
            {
                SwapFilmView();
            }

            Vector2 turn = Vector2.zero;
            float zoom = 0f;
            if (keyboard != null)
            {
                turn.x += Held(keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed, keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed) * FilmKeys;
                turn.y += Held(keyboard.upArrowKey.isPressed, keyboard.downArrowKey.isPressed) * FilmKeys * 0.6f;
                zoom += Held(keyboard.wKey.isPressed, keyboard.sKey.isPressed);
            }
            if (gamepad != null)
            {
                turn += Stick(gamepad.rightStick.ReadValue()) * FilmStick + Stick(gamepad.leftStick.ReadValue()) * FilmStick;
                zoom += gamepad.rightTrigger.ReadValue() - gamepad.leftTrigger.ReadValue()
                    + Held(gamepad.dpad.up.isPressed, gamepad.dpad.down.isPressed);
            }

            // A long step is not a long push
            float step = Mathf.Min(dt, 0.1f);
            if (turn != Vector2.zero) TurnFilmBy(turn * (step * GameSettings.LookSensitivity));
            if (Mathf.Abs(zoom) > 0.05f) ZoomFilm(Mathf.Clamp(zoom, -1f, 1f) * FilmZoomSpeed * step);
        }

        private static float Held(bool more, bool less) => more == less ? 0f : more ? 1f : -1f;

        // Gently round the middle, so a picture can be framed with it
        private static Vector2 Stick(Vector2 at)
        {
            float far = Mathf.Clamp01((at.magnitude - FilmStickDead) / (1f - FilmStickDead));
            return far > 0f ? at.normalized * (far * far) : Vector2.zero;
        }

        // The same drag turns as far on any screen
        private void TurnFilm(Vector2 at, Vector2 was)
        {
            // A tap turns nothing, and brings the buttons back all the same
            _filmTouched = Time.unscaledTime;
            if (at == was) return;
            float side = Mathf.Max(1, Mathf.Min(Screen.width, Screen.height));
            TurnFilmBy((at - was) * (FilmDegreesPerScreen / side * GameSettings.LookSensitivity));
        }

        private void TurnFilmBy(Vector2 degrees)
        {
            _filmTouched = Time.unscaledTime;
            if (SasquatchFilmDirector.Instance != null) SasquatchFilmDirector.Instance.Turn(degrees.x, degrees.y);
        }

        private void ZoomFilm(float notches)
        {
            _filmTouched = Time.unscaledTime;
            if (SasquatchFilmDirector.Instance != null) SasquatchFilmDirector.Instance.Zoom(notches);
        }

        private void SwapFilmView()
        {
            _filmTouched = Time.unscaledTime;
            if (SasquatchFilmDirector.Instance == null) return;
            PlayUi(SoundId.UiMove);
            SasquatchFilmDirector.Instance.SwapView();
        }

        /// <summary>LEAVE, Esc or B: the results of the run it followed, or the title it was asked for from.</summary>
        private void LeaveFilm()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || _screen != Page.Film || Time.unscaledTime < _inputLockedUntil) return;
            PlayUi(SoundId.UiBack);
            gm.EndFilm();
        }

        private void ShowFilmCard(float alpha)
        {
            UnityEngine.UI.Image card = _views[Page.Film].Graphic(MenuLayout.FilmCard);
            Color white = card.color;
            if (white.a == alpha) return;
            white.a = alpha;
            card.color = white;
            card.enabled = alpha > 0f;
        }

        #region ENCORE

        /// <summary>
        /// The title's button for it as things stand; call it before the cursor is put on a row. The page is laid
        /// out again only when it comes or goes.
        /// </summary>
        private void PlaceEncore()
        {
            GameManager gm = GameManager.Instance;
            bool show = gm != null && gm.Progress.BeatenExtreme;
            if (show == _encoreShown) return;
            _encoreShown = show;

            List<string> items = _items[Page.Title];
            if (show) items.Insert(items.IndexOf(MenuLayout.TitleRide) + 1, MenuLayout.TitleEncore);
            else items.Remove(MenuLayout.TitleEncore);
            UiView view = _views[Page.Title];
            view.SetActive(MenuLayout.TitleEncore, show);
            UiFactory.Relayout(view, PageLayout(Page.Title, _format, _phone));
        }

        private UiScreen TitleLayout(UiFormat format, bool phone)
        {
            UiScreen title = MenuLayout.BuildTitle(format, phone, _continueShown);
#if UNITY_WEBGL && !UNITY_EDITOR
            const bool Quit = false;
            title = MenuLayout.WithoutQuit(title);
#else
            const bool Quit = true;
#endif
            return _encoreShown ? MenuLayout.WithEncore(title, Quit) : title;
        }

        /// <summary>Across the row that ENCORE shares, one button at a time and round again. False for any other row.</summary>
        private bool StepAcrossEncore(string id, int direction, bool repeat)
        {
            if (!_encoreShown || _screen != Page.Title) return false;
            if (id != MenuLayout.TitleRide && id != MenuLayout.TitleEncore && id != MenuLayout.TitleQuit) return false;
            if (repeat) return true;

            // The three, or the two of them in a browser, are the last of the title's items
            List<string> items = _items[Page.Title];
            int first = items.IndexOf(MenuLayout.TitleRide), count = items.Count - first;
            _selected = first + (items.IndexOf(id) - first + direction + count) % count;
            RefreshSelection();
            PlayUi(SoundId.UiMove);
            return true;
        }

        private void PlayEncore(GameManager gm)
        {
            PlayUi(SoundId.UiSelect);
            if (gm.Progress.BeatenExtreme) OpenFilm(gm);
        }

        #endregion
    }
}
