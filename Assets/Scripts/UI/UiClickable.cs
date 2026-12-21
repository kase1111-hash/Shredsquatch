using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Shredsquatch.UI
{
    /// <summary>
    /// Mouse and touch support for a menu row without making it a Selectable: the EventSystem
    /// never "selects" it, so its own Submit handling cannot fire alongside the menu's keys.
    /// It remembers where the last click landed, so a row can tell a tap on its left from one on
    /// its right (a phone has no keys to step a value back with).
    /// </summary>
    public sealed class UiClickable : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler
    {
        public Action Clicked;
        public Action Hovered;

        /// <summary>
        /// Where the last click landed, in screen pixels from the bottom-left corner. Set before
        /// Clicked is raised.
        /// </summary>
        public Vector2 ClickPosition { get; private set; }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null) ClickPosition = eventData.position;
            Clicked?.Invoke();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            Hovered?.Invoke();
        }
    }
}
