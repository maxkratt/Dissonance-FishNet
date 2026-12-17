using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dissonance.Integrations.FishNet.Demo
{
    /// <summary>
    /// One text chat channel of the demo: the key that opens it and the Dissonance room its messages go to.
    /// </summary>
    [Serializable]
    public class FishNetDemoChatChannel
    {
        /// <summary>
        /// The key that opens the message field for this channel.
        /// </summary>
        [SerializeField]
        [Tooltip("The key that opens the message field for this channel.")]
        private Key _key;
        /// <summary>
        /// The Dissonance room the channel's messages are sent to.
        /// </summary>
        [SerializeField]
        [Tooltip("The Dissonance room the channel's messages are sent to.")]
        private string _roomName;

        /// <summary>
        /// The key that opens the message field for this channel.
        /// </summary>
        public Key Key => _key;

        /// <summary>
        /// The Dissonance room the channel's messages are sent to.
        /// </summary>
        public string RoomName => _roomName;
    }
}
