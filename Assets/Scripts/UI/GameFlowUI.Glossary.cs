using System;
using UnityEngine;
using UnityEngine.UI;
using Shredsquatch.Audio.Synth;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The MOUNTAIN GUIDE (GlossaryText): the page of words and the card of the one that was picked, from the title
    /// or from pause. Both pages are built when they are first asked for, and one picture at a time is in memory,
    /// only while a card is up.
    /// </summary>
    public partial class GameFlowUI
    {
        private Page _glossaryReturn = Page.Title;
        private int _card;                  // the word looked at last: the cursor is there when the page comes up again
        private RawImage _cardPicture;
        private Texture2D _cardTexture;
        private bool _cardFailed;

        /// <summary>For tests: where a card's picture comes from, a whole JPG or null for none. The game's own files while this is null.</summary>
        public Func<MountainTerm, byte[]> CardPictureFile { get; set; }

        private void OpenGlossary()
        {
            PlayUi(SoundId.UiSelect);
            _glossaryReturn = _screen;
            if (!_views.ContainsKey(Page.Glossary))
            {
                AddScreen(Page.Glossary, PageLayout(Page.Glossary, _format, _phone), MenuLayout.GlossaryItems);
                AddScreen(Page.Card, PageLayout(Page.Card, _format, _phone), MenuLayout.CardItems);
                BuildCardPicture(_views[Page.Card].Rect(MenuLayout.CardPicture));
            }
            Show(Page.Glossary, MenuLayout.WordItem(_card));
        }

        private void BuildCardPicture(RectTransform box)
        {
            var go = new GameObject("Picture", typeof(RectTransform));
            go.layer = box.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(box, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _cardPicture = go.AddComponent<RawImage>();
            _cardPicture.raycastTarget = false;
            _cardPicture.enabled = false;       // white without a texture
        }

        /// <summary>Confirming a row of the guide, or GUIDE itself. False for a row that is none of its own.</summary>
        private bool ActivateGlossary(string id)
        {
            switch (id)
            {
                case MenuLayout.TitleGuide:
                case MenuLayout.PauseGuide:
                    OpenGlossary();
                    return true;
                case MenuLayout.GlossaryBack:
                case MenuLayout.CardAll:
                    Back();
                    return true;
                case MenuLayout.CardPrevious:
                    TurnCard(-1);
                    return true;
                case MenuLayout.CardNext:
                    TurnCard(1);
                    return true;
            }
            int word = _screen == Page.Glossary ? Array.IndexOf(MenuLayout.GlossaryItems, id) : -1;
            if (word < 0) return false;

            PlayUi(SoundId.UiSelect);
            _card = word;
            Show(Page.Card, MenuLayout.CardNext);
            return true;
        }

        /// <summary>The keys and the pad on the guide's pages: about the words, and from card to card.</summary>
        private void StepGlossary(int across, int down, bool repeat)
        {
            if (_screen == Page.Card)
            {
                if (down != 0) MoveSelection(down);
                else if (across != 0 && !repeat) TurnCard(across);      // each card has a picture to read
                return;
            }
            if (across == 0 && down == 0) return;
            int to = GlossaryGrid.Step(_selected, MenuLayout.GlossaryColumns(_format), GlossaryText.Cards.Length, across, down);
            if (to == _selected) return;
            _selected = to;
            RefreshSelection();
            PlayUi(SoundId.UiMove);
        }

        private void TurnCard(int step)
        {
            _card = GlossaryGrid.Turn(_card, step, GlossaryText.Cards.Length);
            PlayUi(SoundId.UiMove);
            RefreshCard();
        }

        /// <summary>Back from the words to the page that opened them, and from a card to its word.</summary>
        private void BackFromGlossary()
        {
            PlayUi(SoundId.UiBack);
            if (_screen == Page.Card) Show(Page.Glossary, MenuLayout.WordItem(_card));
            else Show(_glossaryReturn, _glossaryReturn == Page.Pause ? MenuLayout.PauseGuide : MenuLayout.TitleGuide);
        }

        private void RefreshCard()
        {
            GlossaryCard card = GlossaryText.Cards[_card];
            UiView view = _views[Page.Card];
            view.SetText(MenuLayout.CardTitle, card.Name);
            view.SetText(MenuLayout.CardSay, GlossaryText.SayHead + card.Say);
            view.SetText(MenuLayout.CardWhat, card.What);
            view.SetText(MenuLayout.CardMeet, card.Meet);
            view.SetText(MenuLayout.CardCare, card.Care ?? string.Empty);
            view.SetActive(MenuLayout.CardCareHead, card.Care != null);
            view.SetActive(MenuLayout.CardCare, card.Care != null);

            DropCardPicture();
            LoadCardPicture(card.Term);
            _cardPicture.texture = _cardTexture;
            _cardPicture.enabled = _cardTexture != null;
        }

        /// <summary>The words do without their picture: should it be missing or not be read, its frame stays empty.</summary>
        private void LoadCardPicture(MountainTerm term)
        {
            try
            {
                byte[] file = CardPictureFile != null ? CardPictureFile(term) : ReadPicture(term);
                if (file == null) throw new InvalidOperationException("no picture of " + term);

                _cardTexture = new Texture2D(2, 2, TextureFormat.RGB24, false)
                {
                    name = "Glossary Picture", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
                };
                // A file it cannot read leaves a small stand-in
                if (!_cardTexture.LoadImage(file, true) || _cardTexture.width != GlossaryText.PictureWidth)
                    throw new InvalidOperationException("the picture of " + term + " cannot be read");
            }
            catch (Exception ex)
            {
                NoteFailure(ref _cardFailed, "A picture of the guide", ex);
                DropCardPicture();
            }
        }

        private static byte[] ReadPicture(MountainTerm term)
        {
            TextAsset asset = Resources.Load<TextAsset>(GlossaryText.PictureOf(term));
            if (asset == null) return null;
            byte[] file = asset.bytes;
            Resources.UnloadAsset(asset);
            return file;
        }

        /// <summary>The picture out of memory: another card's turn, or the page is left.</summary>
        private void DropCardPicture()
        {
            if (_cardPicture != null)
            {
                _cardPicture.texture = null;
                _cardPicture.enabled = false;
            }
            if (_cardTexture != null) Destroy(_cardTexture);
            _cardTexture = null;
        }
    }
}
