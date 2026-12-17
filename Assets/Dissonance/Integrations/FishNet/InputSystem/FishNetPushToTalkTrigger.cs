using UnityEngine;
using UnityEngine.InputSystem;
#if DISSONANCE_FISHNET_UGUI
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#endif

namespace Dissonance.Integrations.FishNet
{
    /// <summary>
    /// A <see cref="VoiceBroadcastTrigger"/> whose push to talk reads a key through the Input System.
    /// </summary>
    /// <remarks>
    /// Dissonance's own push to talk calls <c>Input.GetAxis</c>, which throws in a project set to the Input System only. Other activation modes are unchanged.
    /// The key is ignored while a text field has focus, so typing a chat message does not open the microphone.
    /// </remarks>
    [HelpURL("https://github.com/maxkratt/Dissonance-FishNet#push-to-talk")]
    public class FishNetPushToTalkTrigger : VoiceBroadcastTrigger
    {
        /// <summary>
        /// The key held to talk while the trigger is in push to talk mode.
        /// </summary>
        public Key PushToTalkKey
        {
            get => _pushToTalkKey;
            set => _pushToTalkKey = value;
        }

        /// <summary>
        /// The key held to talk while the trigger is in push to talk mode.
        /// </summary>
        [SerializeField]
        [Tooltip("The key held to talk while the activation mode is Push To Talk.")]
        private Key _pushToTalkKey = Key.V;

        /// <inheritdoc/>
        protected override bool IsUserActivated()
        {
            if (Mode is not CommActivationMode.PushToTalk)
                return base.IsUserActivated();

            return IsTalkHeld() && !IsTyping();
        }

        /// <summary>
        /// Returns whether the player is holding the push to talk control. Override it to read something other than <see cref="PushToTalkKey"/>.
        /// </summary>
        /// <returns>True while the control is held.</returns>
        protected virtual bool IsTalkHeld()
        {
            Keyboard keyboard = Keyboard.current;

            return keyboard is not null && _pushToTalkKey is not Key.None && keyboard[_pushToTalkKey].isPressed;
        }

        /// <summary>
        /// Returns whether the player is typing, in which case push to talk is ignored. Override it for a UI other than uGUI and TextMesh Pro.
        /// </summary>
        /// <returns>True while a text field has focus.</returns>
        protected virtual bool IsTyping()
        {
#if DISSONANCE_FISHNET_UGUI
            EventSystem eventSystem = EventSystem.current;

            if (eventSystem == null)
                return false;

            GameObject selectedGameObject = eventSystem.currentSelectedGameObject;

            if (selectedGameObject == null)
                return false;

            if (selectedGameObject.TryGetComponent(out InputField inputField))
                return inputField.isFocused;

            return selectedGameObject.TryGetComponent(out TMP_InputField textMeshProInputField) && textMeshProInputField.isFocused;
#else
            return false;
#endif
        }
    }
}
