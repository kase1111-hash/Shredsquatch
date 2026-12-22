using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Shredsquatch.UI
{
    /// <summary>
    /// A part of a page that follows a pointer from the moment it goes down: a bar, the colour wheel, the
    /// picture being fitted. One finger or the mouse drags; a second finger, where Pinched is set, moves
    /// and spreads what lies under the two. Positions are screen pixels from the bottom left.
    /// </summary>
    public sealed class UiDraggable : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler,
        IPointerUpHandler, IScrollHandler
    {
        private const int None = int.MinValue;

        /// <summary>Asked where a pointer goes down: whether to follow it from there.</summary>
        public Func<Vector2, bool> Begun;

        /// <summary>Where the one pointer is now, and where it was.</summary>
        public Action<Vector2, Vector2> Dragged;

        /// <summary>Two fingers: the point between them now, where it was, and how much further apart they are (1 the same).</summary>
        public Action<Vector2, Vector2, float> Pinched;

        /// <summary>The mouse's wheel over the part: where, and how many notches, up positive.</summary>
        public Action<Vector2, float> Scrolled;

        /// <summary>The last pointer let go.</summary>
        public Action Ended;

        private int _first = None, _second = None;
        private Vector2 _firstAt, _secondAt;

        public void OnPointerDown(PointerEventData eventData)
        {
            // A pointer that goes down again cannot still be down: its letting go was never heard of
            if (eventData.pointerId == _first || eventData.pointerId == _second) Forget();

            Vector2 at = eventData.position;
            if (_first == None)
            {
                if (Begun != null && !Begun(at)) return;
                _first = eventData.pointerId;
                _firstAt = at;
                Dragged?.Invoke(at, at);
            }
            else if (_second == None && Pinched != null && eventData.pointerId != _first)
            {
                _second = eventData.pointerId;
                _secondAt = at;
            }
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            // From the first pixel: a colour is picked in small moves
            eventData.useDragThreshold = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            Vector2 at = eventData.position;
            bool first = eventData.pointerId == _first && _first != None;
            if (!first && (_second == None || eventData.pointerId != _second)) return;

            if (_second == None)
            {
                Vector2 was = _firstAt;
                _firstAt = at;
                Dragged?.Invoke(at, was);
                return;
            }

            Vector2 middle = (_firstAt + _secondAt) * 0.5f;
            float apart = Vector2.Distance(_firstAt, _secondAt);
            if (first) _firstAt = at;
            else _secondAt = at;
            float now = Vector2.Distance(_firstAt, _secondAt);
            // Fingers on top of one another say nothing about a size
            float spread = apart > 1f && now > 1f ? now / apart : 1f;
            Pinched?.Invoke((_firstAt + _secondAt) * 0.5f, middle, spread);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_first != None && eventData.pointerId == _first)
            {
                // The other finger drags on from where it is
                _first = _second;
                _firstAt = _secondAt;
                _second = None;
                if (_first == None) Ended?.Invoke();
            }
            else if (_second != None && eventData.pointerId == _second)
            {
                _second = None;
            }
        }

        public void OnScroll(PointerEventData eventData)
        {
            float notches = Mathf.Clamp(eventData.scrollDelta.y, -3f, 3f);
            if (notches != 0f) Scrolled?.Invoke(eventData.position, notches);
        }

        // Without the focus the game is not told of a finger that lifts, so none counts as down
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) Forget();
        }

        private void OnDisable() => Forget();

        private void Forget()
        {
            _first = None;
            _second = None;
        }
    }
}
