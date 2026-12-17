using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dissonance.Integrations.FishNet.Demo
{
    /// <summary>
    /// A keyboard check shared by the demo's scripts.
    /// </summary>
    internal static class FishNetDemoInput
    {
        /// <summary>
        /// Returns whether a text field has focus, in which case the movement and chat keys are ignored.
        /// </summary>
        /// <returns>True while a text field has focus.</returns>
        public static bool IsTyping()
        {
            EventSystem eventSystem = EventSystem.current;

            if (eventSystem == null)
                return false;

            GameObject selectedGameObject = eventSystem.currentSelectedGameObject;

            return selectedGameObject != null && selectedGameObject.TryGetComponent(out InputField inputField) && inputField.isFocused;
        }
    }
}
