using FishNet.Connection;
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
    /// The server syncs the name the owner joined the voice session with to every client, and each client tracks the object
    /// under that name.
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

                return IsOwner ? NetworkPlayerType.Local : NetworkPlayerType.Remote;
            }
        }
        /// <inheritdoc/>
        public bool IsTracking { get; private set; }
        /// <summary>
        /// The name the owner joined the voice session with, or <see langword="null"/> while it has not joined.
        /// </summary>
        /// <remarks>
        /// Only the server writes it, from the name Dissonance holds for the owner's connection.
        /// </remarks>
        private readonly SyncVar<string> _playerName = new();
        /// <summary>
        /// The scene's <see cref="FishNetCommsNetwork"/>, resolved when the object starts on either side.
        /// </summary>
        private FishNetCommsNetwork _fishNetCommsNetwork;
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
        /// Resolves the <see cref="FishNetCommsNetwork"/> before the server and client halves start.
        /// </summary>
        public override void OnStartNetwork()
        {
            base.OnStartNetwork();

            _fishNetCommsNetwork = FindAnyObjectByType<FishNetCommsNetwork>();

            if (_fishNetCommsNetwork == null)
                Debug.LogError($"[{nameof(FishNetPlayer)}] could not find a [{nameof(FishNetCommsNetwork)}] in the scene, so this player will not be tracked.", this);
        }

        /// <summary>
        /// Follows the voice session's player names, and applies the owner's if it has already joined.
        /// </summary>
        public override void OnStartServer()
        {
            base.OnStartServer();

            if (_fishNetCommsNetwork == null)
                return;

            _fishNetCommsNetwork.PlayerNamesChanged += ApplyPlayerName;
            ApplyPlayerName();
        }

        /// <summary>
        /// Stops following the voice session's player names.
        /// </summary>
        public override void OnStopServer()
        {
            base.OnStopServer();

            if (_fishNetCommsNetwork != null)
                _fishNetCommsNetwork.PlayerNamesChanged -= ApplyPlayerName;
        }

        /// <summary>
        /// Applies the new owner's name.
        /// </summary>
        /// <param name="prevOwner">The previous owner.</param>
        public override void OnOwnershipServer(NetworkConnection prevOwner)
        {
            base.OnOwnershipServer(prevOwner);

            ApplyPlayerName();
        }

        /// <summary>
        /// Resolves the <see cref="DissonanceComms"/> and tracks any name already synced.
        /// </summary>
        public override void OnStartClient()
        {
            base.OnStartClient();

            if (_fishNetCommsNetwork == null)
                return;

            _dissonanceComms = _fishNetCommsNetwork.GetComponent<DissonanceComms>();

            // A late joiner already holds the synced name, and OnChange may have been raised before the comms was resolved.
            SetTrackedPlayerName(_playerName.Value);
        }

        /// <summary>
        /// Stops tracking this player.
        /// </summary>
        public override void OnStopClient()
        {
            base.OnStopClient();

            SetTrackedPlayerName(null);
            _dissonanceComms = null;
        }

        /// <summary>
        /// Subscribes to changes of the synced player name.
        /// </summary>
        private void Awake()
        {
            _playerName.OnChange += OnPlayerNameChanged;
        }

        /// <summary>
        /// Writes the name the owner joined the voice session with into the synced name.
        /// </summary>
        private void ApplyPlayerName()
        {
            if (_fishNetCommsNetwork == null)
                return;

            string playerName = _fishNetCommsNetwork.GetPlayerNameOrNull(new(Owner));

            if (_playerName.Value != playerName)
                _playerName.Value = playerName;
        }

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
                _fishNetCommsNetwork.StopTracking(_dissonanceComms, this);
                IsTracking = false;
            }

            _trackedPlayerName = playerName;

            if (!string.IsNullOrEmpty(playerName))
            {
                _fishNetCommsNetwork.StartTracking(_dissonanceComms, this);
                IsTracking = true;
            }

            PlayerIdChanged?.Invoke(this);
        }
    }
}
