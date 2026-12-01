using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace Dissonance.Integrations.FishNet
{
    /// <summary>
    /// Gives Dissonance a networked player's position for positional audio and proximity chat.
    /// Add it to the player prefab, next to its <see cref="NetworkObject"/>.
    /// </summary>
    /// <remarks>
    /// The owner sends its Dissonance player name to the server, which syncs it to every client. Each client then tracks
    /// the object under that name.
    /// </remarks>
    public class FishNetPlayer : NetworkBehaviour, IDissonancePlayer
    {
        /// <summary>
        /// <see cref="PlayerId"/> has changed, either to the owner's synced name or to <see langword="null"/> when tracking stops.
        /// </summary>
        public event PlayerIdChangedHandler PlayerIdChanged;
        /// <summary>
        /// Handler for the <see cref="PlayerIdChanged"/> event.
        /// </summary>
        /// <param name="fishNetPlayer">The player whose id changed.</param>
        public delegate void PlayerIdChangedHandler(FishNetPlayer fishNetPlayer);
        /// <inheritdoc/>
        public string PlayerId => _trackedPlayerName;
        /// <inheritdoc/>
        public Vector3 Position => transform.position;
        /// <inheritdoc/>
        public Quaternion Rotation => transform.rotation;
        /// <inheritdoc/>
        public NetworkPlayerType Type
        {
            get
            {
                if (_dissonanceComms == null || string.IsNullOrEmpty(_trackedPlayerName))
                    return NetworkPlayerType.Unknown;

                return _trackedPlayerName == _dissonanceComms.LocalPlayerName ? NetworkPlayerType.Local : NetworkPlayerType.Remote;
            }
        }
        /// <inheritdoc/>
        public bool IsTracking { get; private set; }
        /// <summary>
        /// The owner's Dissonance player name, set by the server and synced to every client.
        /// </summary>
        private readonly SyncVar<string> _playerName = new();
        /// <summary>
        /// The <see cref="DissonanceComms"/> this player is tracked by, resolved when the client starts.
        /// </summary>
        private DissonanceComms _dissonanceComms;
        /// <summary>
        /// The name this player is currently tracked under, or <see langword="null"/> when it is not tracked.
        /// </summary>
        /// <remarks>
        /// Dissonance looks trackers up by <see cref="PlayerId"/>, so this keeps the old name until tracking has stopped.
        /// </remarks>
        private string _trackedPlayerName;

        /// <summary>
        /// Resolves the <see cref="DissonanceComms"/>, starts sending the owner's name, and tracks any name already synced.
        /// </summary>
        public override void OnStartClient()
        {
            base.OnStartClient();

            _dissonanceComms = FindAnyObjectByType<DissonanceComms>();
            if (_dissonanceComms == null)
            {
                Debug.LogError($"[{nameof(FishNetPlayer)}] could not find a [{nameof(DissonanceComms)}] in the scene.", this);

                return;
            }

            if (IsOwner)
            {
                _dissonanceComms.LocalPlayerNameChanged += SendPlayerName;

                // The name is null until DissonanceComms starts, in which case LocalPlayerNameChanged raises it.
                if (_dissonanceComms.LocalPlayerName != null)
                    SendPlayerName(_dissonanceComms.LocalPlayerName);
            }

            // A late joiner already holds the synced name, and OnChange may have been raised before the comms was resolved.
            SetTrackedPlayerName(_playerName.Value);
        }

        /// <summary>
        /// Stops sending the owner's name and stops tracking this player.
        /// </summary>
        public override void OnStopClient()
        {
            base.OnStopClient();

            if (_dissonanceComms != null)
                _dissonanceComms.LocalPlayerNameChanged -= SendPlayerName;

            SetTrackedPlayerName(null);
        }

        /// <summary>
        /// Subscribes to changes of the synced player name.
        /// </summary>
        private void Awake()
        {
            _playerName.OnChange += OnPlayerNameChanged;
        }

        /// <summary>
        /// Sends the owner's Dissonance player name to the server.
        /// </summary>
        /// <param name="playerName">The owner's Dissonance player name.</param>
        private void SendPlayerName(string playerName) => SetPlayerNameServerRpc(playerName);

        /// <summary>
        /// Sets the synced player name on the server.
        /// </summary>
        /// <param name="playerName">The owner's Dissonance player name.</param>
        [ServerRpc]
        private void SetPlayerNameServerRpc(string playerName) => _playerName.Value = playerName;

        /// <summary>
        /// Tracks this player under the new name when the synced name changes on a client.
        /// </summary>
        /// <param name="previousPlayerName">The previous name.</param>
        /// <param name="nextPlayerName">The new name.</param>
        /// <param name="isServer">True when raised for the server side of the SyncVar.</param>
        private void OnPlayerNameChanged(string previousPlayerName, string nextPlayerName, bool isServer)
        {
            if (!isServer)
                SetTrackedPlayerName(nextPlayerName);
        }

        /// <summary>
        /// Moves position tracking to <paramref name="playerName"/>, or stops it when the name is empty.
        /// </summary>
        /// <param name="playerName">The name to track this player under, or <see langword="null"/> to stop tracking.</param>
        private void SetTrackedPlayerName(string playerName)
        {
            if (_dissonanceComms == null || playerName == _trackedPlayerName)
                return;

            if (IsTracking)
            {
                _dissonanceComms.StopTracking(this);
                IsTracking = false;
            }

            _trackedPlayerName = playerName;

            if (!string.IsNullOrEmpty(playerName))
            {
                _dissonanceComms.TrackPlayerPosition(this);
                IsTracking = true;
            }

            PlayerIdChanged?.Invoke(this);
        }
    }
}
