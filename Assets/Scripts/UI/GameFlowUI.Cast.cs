using UnityEngine;
using UnityEngine.UI;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Npc;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The people of the slope on the credits (CreditsCast): a card each on the roll. As one comes up the
    /// screen its rider rides into the snapshot, the picture freezes with a flash, they say their line and
    /// the card tells what they did afterwards. CastStage takes the pictures, one figure at a time; if it
    /// ever fails the cards go on without them.
    /// </summary>
    public partial class GameFlowUI
    {
        private const float CastVoiceVolume = 0.5f;
        private const float CastRoarVolume = 0.45f;

        private UiView[] _castCards;
        private RawImage[] _castPictures;
        private CanvasGroup[] _castTales;
        private CastStage _castStage;
        private bool _castFailed;
        private int _castLine;              // the roll's line the first card begins at
        private float _castLineHeight;      // what the cards are placed for; 0 when they are to be placed
        private float _castScale;           // the canvas scale their bubbles are fitted at: the font's widths go by it
        private bool[] _castTaken;          // their picture is taken, and not let go again
        private int _castTaking = -1;       // the one whose last picture is being drawn, and since when
        private int _castTakingFrame;
        private int _castHeard;             // the last one to have said their line

        private void OpenCast(int firstLine)
        {
            _castLine = firstLine;
            if (_castCards == null) BuildCast();
            _castTaken = new bool[CreditsCast.Count];
            _castTaking = -1;
            _castHeard = -1;
            _castLineHeight = 0f;
        }

        private void BuildCast()
        {
            _castCards = new UiView[CreditsCast.Count];
            _castPictures = new RawImage[CreditsCast.Count];
            _castTales = new CanvasGroup[CreditsCast.Count];
            RectTransform page = _views[Page.Credits].Rect(MenuLayout.CreditsPage);
            for (int i = 0; i < _castCards.Length; i++)
            {
                CastMember member = CreditsCast.Get(i);
                bool mirrored = CreditsCast.IsMirrored(i);
                UiView card = UiFactory.Build(MenuLayout.BuildCastCard(_format, _phone, mirrored), page);
                _castCards[i] = card;

                card.SetText(MenuLayout.CastName, member.Name);
                card.SetText(MenuLayout.CastCaption, member.Caption);
                card.SetText(MenuLayout.CastEpilogue, member.Epilogue);
                var tint = new Color(member.R, member.G, member.B);
                card.SetTextColor(MenuLayout.CastName, Color.Lerp(tint, Color.white, 0.3f));
                card.SetColor(MenuLayout.CastSky, new Color(CreditsCast.Sky(tint.r), CreditsCast.Sky(tint.g), CreditsCast.Sky(tint.b)));

                // The tail's sprite points down
                card.Rect(MenuLayout.CastTail).localRotation = Quaternion.Euler(0f, 0f, mirrored ? 90f : -90f);

                _castPictures[i] = AddPicture(card.Rect(MenuLayout.CastPicture), "Picture");
                _castPictures[i].enabled = false;
                _castTales[i] = card.Rect(MenuLayout.CastEpilogue).gameObject.AddComponent<CanvasGroup>();
            }
        }

        /// <summary>The cards in the version for the screen as it is now, open or not.</summary>
        private void LayOutCast()
        {
            _castLineHeight = 0f;
            if (_castCards == null) return;
            for (int i = 0; i < _castCards.Length; i++)
            {
                UiFactory.Relayout(_castCards[i], MenuLayout.BuildCastCard(_format, _phone, CreditsCast.IsMirrored(i)));
            }
        }

        /// <summary>Each card on its own lines of the roll, its bubble as wide as what is said in it.</summary>
        private void PlaceCast()
        {
            _castLineHeight = _creditLineHeight;
            _castScale = _canvas.scaleFactor;
            MenuLayout.CastCardSize(_format, _phone, out float width, out float height);
            MenuLayout.CastBubbleSize(_format, _phone, out float roomWide, out float roomHigh);
            for (int i = 0; i < _castCards.Length; i++)
            {
                UiView card = _castCards[i];
                RectTransform root = card.Root;
                root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 1f);
                root.sizeDelta = new Vector2(width, height);
                root.anchoredPosition = new Vector2(0f, -(_castLine + i * CreditsCast.BlockLines) * _castLineHeight);

                RectTransform bubble = card.Rect(MenuLayout.CastBubble);
                Text caption = card.Label(MenuLayout.CastCaption);
                float words = caption.preferredWidth + MenuLayout.CastCaptionPad;
                bool oneLine = words <= roomWide;
                float high = oneLine ? caption.fontSize * MenuLayout.LineHeight + MenuLayout.CastBubblePad : roomHigh;
                bubble.sizeDelta = new Vector2(Mathf.Min(words + 2f, roomWide), high);

                // What comes after follows a bubble with only one line in it up
                RectTransform tale = card.Rect(MenuLayout.CastEpilogue);
                tale.anchoredPosition = new Vector2(tale.anchoredPosition.x, bubble.anchoredPosition.y - high - MenuLayout.CastTaleGap);
            }
        }

        /// <summary>The cards where the roll has got to; half is how many of its lines there are from the middle of the screen to its edge.</summary>
        private void UpdateCast(float half)
        {
            if (_castCards == null || _castTaken == null || _screen != Page.Credits) return;
            if (_castLineHeight != _creditLineHeight || _castScale != _canvas.scaleFactor) PlaceCast();

            // It has had its frame to be drawn in
            if (_castTaking >= 0 && Time.frameCount > _castTakingFrame)
            {
                _castTaken[_castTaking] = true;
                _castTaking = -1;
            }

            int live = -1;
            float liveSeconds = 0f;
            for (int i = 0; i < _castCards.Length; i++)
            {
                int first = _castLine + i * CreditsCast.BlockLines;
                bool gone = first + CreditsCast.CardLines < _roll.Line - half;
                bool showing = !gone && first < _roll.Line + half;
                GameObject card = _castCards[i].Root.gameObject;
                if (card.activeSelf != showing) card.SetActive(showing);
                if (gone)
                {
                    // Taken again if a turned phone or a taller window brings the card back
                    _castTaken[i] = false;
                    if (_castTaking == i) _castTaking = -1;
                    if (_castPictures[i].enabled) HideCastPicture(i);
                }
                if (!showing) continue;

                float seconds = CreditsCast.SecondsSinceFreeze(_roll.Line, first);
                ShowCastCard(i, seconds);
                if (live < 0 && !_castTaken[i] && seconds >= -CreditsCast.EnterSeconds)
                {
                    live = i;
                    liveSeconds = seconds;
                }
            }
            DrawCast(live, liveSeconds);
        }

        private void ShowCastCard(int index, float seconds)
        {
            UiView card = _castCards[index];
            card.SetColor(MenuLayout.CastFlash, new Color(1f, 1f, 1f, CreditsCast.Flash(seconds)));
            card.SetActive(MenuLayout.CastShade, seconds >= 0f);

            bool talking = seconds > CreditsCast.BubbleFrom;
            card.SetActive(MenuLayout.CastBubble, talking);
            if (talking)
            {
                float size = Mathf.Max(0.01f, BubbleMotion.Scale(seconds - CreditsCast.BubbleFrom, BubbleMood.Cheer));
                card.Rect(MenuLayout.CastBubble).localScale = new Vector3(size, size, 1f);
            }
            _castTales[index].alpha = CreditsCast.Share(seconds, CreditsCast.EpilogueFrom, CreditsCast.EpilogueSeconds);

            if (!talking || index <= _castHeard) return;
            _castHeard = index;
            Speak(CreditsCast.Get(index));
        }

        private static void Speak(CastMember member)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null) return;
            if (member.IsSasquatch)
            {
                audio.Play(SoundId.SasquatchRoar, CastRoarVolume);
                return;
            }

            VoiceClip line = NpcVoices.Line(NpcArchetypes.Get(member.Kind).Voice, VoiceMood(member.Mood));
            if (!line.IsEmpty) audio.PlayPitched(line.Id, line.Pitch, CastVoiceVolume);
        }

        // The voices have moods of their own, by the same names
        private static Audio.NpcMood VoiceMood(Npc.NpcMood mood)
        {
            switch (mood)
            {
                case Npc.NpcMood.Cheer: return Audio.NpcMood.Cheer;
                case Npc.NpcMood.Angry: return Audio.NpcMood.Angry;
                case Npc.NpcMood.Scared: return Audio.NpcMood.Scared;
                default: return Audio.NpcMood.Chatter;
            }
        }

        /// <summary>Have the stage draw this one, or nobody (-1).</summary>
        private void DrawCast(int index, float seconds)
        {
            if (_castFailed) return;
            try
            {
                if (index < 0)
                {
                    if (_castStage != null) _castStage.Rest();
                    return;
                }

                if (_castStage == null) _castStage = new GameObject("CastStage").AddComponent<CastStage>();
                _castStage.Draw(index, seconds);
                _castPictures[index].texture = _castStage.PictureOf(index);
                _castPictures[index].enabled = true;
                if (seconds >= 0f && _castTaking != index)
                {
                    _castTaking = index;
                    _castTakingFrame = Time.frameCount;
                }
            }
            catch (System.Exception ex)
            {
                NoteFailure(ref _castFailed, "The credits' cast", ex);
                CloseCast();
            }
        }

        private void HideCastPicture(int index)
        {
            _castPictures[index].enabled = false;
            _castPictures[index].texture = null;
            if (_castStage != null) _castStage.LetGo(index);
        }

        /// <summary>The stage, its bodies and every picture go; the cards wait for the next credits. Safe to call any time.</summary>
        private void CloseCast()
        {
            if (_castPictures != null)
            {
                for (int i = 0; i < _castPictures.Length; i++)
                {
                    if (_castPictures[i] == null) continue;
                    _castPictures[i].enabled = false;
                    _castPictures[i].texture = null;
                }
            }
            if (_castStage != null) Destroy(_castStage.gameObject);
            _castStage = null;
            _castTaking = -1;
        }
    }
}
