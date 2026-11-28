using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Shredsquatch.UI
{
    /// <summary>
    /// Mouse and touch support for a menu row without making it a Selectable: the EventSystem
    /// never "selects" it, so its own Submit handling cannot fire alongside the menu's keys.
    /// </summary>
    public sealed class UiClickable : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler
    {
        public Action Clicked;
        public Action Hovered;

        public void OnPointerClick(PointerEventData eventData)
        {
            Clicked?.Invoke();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            Hovered?.Invoke();
        }
    }
}
