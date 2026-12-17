using System.Collections.Generic;
using Dissonance.Networking;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Dissonance.Integrations.FishNet.Demo
{
    /// <summary>
    /// Text chat over Dissonance rooms. Each room has a key that opens the message field, Enter sends, and a log shows the last few messages.
    /// </summary>
    /// <remarks>
    /// Messages are sent with <see cref="TextChat.Send(string, string)"/>, over the same FishNet broadcasts as voice.
    /// Only players listening to a room receive its messages, so a message to Room A reaches whoever is standing in it.
    /// The sender's own line is logged when it sends, and a copy that comes back from Dissonance is skipped.
    /// </remarks>
    [HelpURL("https://github.com/maxkratt/Dissonance-FishNet#demos")]
    public class FishNetDemoTextChat : MonoBehaviour
    {
        /// <summary>
        /// The lines of the log, oldest first, at most <see cref="_maximumLines"/> long.
        /// </summary>
        private readonly Queue<string> _lines = new();

        /// <summary>
        /// The channel the open message field sends to, or null while the field is closed.
        /// </summary>
        private FishNetDemoChatChannel _openChannel;

        /// <summary>
        /// The comms the messages are sent and received through.
        /// </summary>
        [SerializeField]
        [Tooltip("The scene's Dissonance Comms.")]
        private DissonanceComms _dissonanceComms;
        /// <summary>
        /// The channels, each opened by its own key.
        /// </summary>
        [SerializeField]
        [Tooltip("The channels, each opened by its own key.")]
        private FishNetDemoChatChannel[] _channels;
        /// <summary>
        /// The part shown while a message is being typed.
        /// </summary>
        [SerializeField]
        [Tooltip("The part shown while a message is being typed.")]
        private GameObject _messageGroup;
        /// <summary>
        /// The label in front of the message field, naming the room it sends to.
        /// </summary>
        [SerializeField]
        [Tooltip("The label naming the room the message goes to.")]
        private Text _messagePrompt;
        /// <summary>
        /// The field the message is typed into.
        /// </summary>
        [SerializeField]
        [Tooltip("The field the message is typed into.")]
        private InputField _messageField;
        /// <summary>
        /// The text the log is written to.
        /// </summary>
        [SerializeField]
        [Tooltip("The text the log is written to.")]
        private Text _logLabel;
        /// <summary>
        /// How many lines the log keeps.
        /// </summary>
        [SerializeField]
        [Tooltip("How many lines the log keeps.")]
        private int _maximumLines = 6;

        /// <summary>
        /// Checks the references, closes the message field, and listens for messages.
        /// </summary>
        private void Awake()
        {
            if (_dissonanceComms == null || _messageGroup == null || _messagePrompt == null || _messageField == null || _logLabel == null)
            {
                Debug.LogError($"[{nameof(FishNetDemoTextChat)}] needs its references set.");
                enabled = false;

                return;
            }

            _dissonanceComms.Text.MessageReceived += OnMessageReceived;
            _messageField.onSubmit.AddListener(OnMessageSubmitted);
            _messageGroup.SetActive(false);
            _logLabel.text = string.Empty;
        }

        /// <summary>
        /// Stops listening for messages.
        /// </summary>
        private void OnDestroy()
        {
            if (_dissonanceComms != null)
                _dissonanceComms.Text.MessageReceived -= OnMessageReceived;
        }

        /// <summary>
        /// Opens the message field for a channel whose key was pressed, or closes it on Escape.
        /// </summary>
        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard is null)
                return;

            if (_openChannel is not null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame)
                    Close();

                return;
            }

            if (FishNetDemoInput.IsTyping())
                return;

            foreach (FishNetDemoChatChannel channel in _channels)
            {
                /* The keyboard indexer throws for Key.None, the value a new array element starts with. */
                if (channel.Key != Key.None && keyboard[channel.Key].wasPressedThisFrame)
                {
                    Open(channel);

                    return;
                }
            }
        }

        /// <summary>
        /// Shows the message field for <paramref name="channel"/> and gives it focus.
        /// </summary>
        /// <param name="channel">The channel the message will go to.</param>
        private void Open(FishNetDemoChatChannel channel)
        {
            _openChannel = channel;
            _messagePrompt.text = $"To {channel.RoomName}:";
            _messageField.text = string.Empty;
            _messageGroup.SetActive(true);
            _messageField.ActivateInputField();
        }

        /// <summary>
        /// Hides the message field.
        /// </summary>
        private void Close()
        {
            _openChannel = null;
            _messageField.DeactivateInputField();
            _messageGroup.SetActive(false);
        }

        /// <summary>
        /// Sends the typed message to the open channel's room, logs it, and closes the field.
        /// </summary>
        /// <param name="message">The typed message.</param>
        private void OnMessageSubmitted(string message)
        {
            if (_openChannel is null)
                return;

            string trimmedMessage = message.Trim();

            if (trimmedMessage.Length > 0)
            {
                _dissonanceComms.Text.Send(_openChannel.RoomName, trimmedMessage);
                AddLine($"<color=#7fb8ff>{_dissonanceComms.LocalPlayerName}</color> to {_openChannel.RoomName}: {trimmedMessage}");
            }

            Close();
        }

        /// <summary>
        /// Logs a message another player sent to a room this player listens to.
        /// </summary>
        /// <param name="textMessage">The message that arrived.</param>
        private void OnMessageReceived(TextMessage textMessage)
        {
            if (textMessage.Sender == _dissonanceComms.LocalPlayerName)
                return;

            string recipientText = textMessage.RecipientType is ChannelType.Room ? $" to {textMessage.Recipient}" : " to you";
            AddLine($"<color=#ff9d8a>{textMessage.Sender}</color>{recipientText}: {textMessage.Message}");
        }

        /// <summary>
        /// Adds a line to the log, dropping the oldest once it holds <see cref="_maximumLines"/>.
        /// </summary>
        /// <param name="line">The line to add.</param>
        private void AddLine(string line)
        {
            _lines.Enqueue(line);

            while (_lines.Count > _maximumLines)
                _lines.Dequeue();

            _logLabel.text = string.Join("\n", _lines);
        }
    }
}
