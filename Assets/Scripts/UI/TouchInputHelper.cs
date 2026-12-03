using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ARInteriorDesigner
{
    public static class TouchInputHelper
    {
        private static readonly List<RaycastResult> RaycastResults = new List<RaycastResult>(16);

        /// <summary>
        /// Reliably checks whether a screen coordinate hits any UI Graphic using EventSystem.RaycastAll.
        /// Works consistently across multi-touch and Unity Input System on mobile.
        /// </summary>
        public static bool IsPointOverUI(Vector2 screenPosition)
        {
            if (EventSystem.current == null)
                return false;

            var eventData = new PointerEventData(EventSystem.current)
            {
                position = screenPosition
            };

            RaycastResults.Clear();
            EventSystem.current.RaycastAll(eventData, RaycastResults);
            return RaycastResults.Count > 0;
        }
    }
}
