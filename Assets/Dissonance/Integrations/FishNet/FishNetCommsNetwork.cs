using System.Collections.Generic;
using Dissonance.Networking;
using FishNet;
using FishNet.Managing;
using FishNet.Managing.Client;
using FishNet.Managing.Server;
using FishNet.Transporting;
using UnityEngine;

namespace Dissonance.Integrations.FishNet
{
    /// <summary>
    /// The Dissonance network integration for FishNet. Place it next to a <see cref="DissonanceComms"/> component.
    /// </summary>
    /// <remarks>
    /// The voice session follows the FishNet session: it runs as host, client or dedicated server whenever FishNet does, and
    /// stops when FishNet stops. The mode is re-evaluated only when FishNet reports a server or client state change, or the
    /// local client authenticates.
    /// </remarks>
    public class FishNetCommsNetwork
        : BaseCommsNetwork<FishNetServer, FishNetClient, FishNetPeer, Unit, Unit>
    {
        /// <summary>
        /// The <see cref="global::FishNet.Managing.NetworkManager"/> voice runs over.
        /// </summary>
        /// <remarks>
        /// This is the assigned manager when one is set, otherwise <see cref="InstanceFinder.NetworkManager"/>. It is resolved
        /// once when Dissonance initializes this network.
        /// </remarks>
        public NetworkManager NetworkManager { get; private set; }
        /// <summary>
        /// The most Dissonance packets the server accepts from one client in a second, or <see cref="FishNetVoiceLimiter.UnsetLimit"/> for no limit.
        /// Packets past it, and packets over <see cref="FishNetVoiceLimiter.MaximumPacketBytes"/> bytes, are dropped.
        /// </summary>
        /// <remarks>Dissonance sends at most 100 voice packets a second, at its smallest frame size.</remarks>
        public int MaximumPacketsPerSecond
        {
            get => _maximumPacketsPerSecond;
            set => _maximumPacketsPerSecond = value;
        }
        /// <summary>
        /// The server's player names have changed: a client joined or left the voice session, or the session ended.
        /// </summary>
        internal event PlayerNamesChangedHandler PlayerNamesChanged;
        /// <summary>
        /// Handler for the <see cref="PlayerNamesChanged"/> event.
        /// </summary>
        internal delegate void PlayerNamesChangedHandler();
        /// <summary>
        /// The server half of the current session, or <see langword="null"/> when this peer is not a server.
        /// </summary>
        /// <remarks>
        /// On a host the local client hands packets straight to this server instead of sending them through FishNet.
        /// </remarks>
        internal FishNetServer LocalServer => Server;
        /// <summary>
        /// The client half of the current session, or <see langword="null"/> when this peer is not a client.
        /// </summary>
        /// <remarks>
        /// On a host the server hands packets for the local client straight to this client instead of sending them through
        /// FishNet.
        /// </remarks>
        internal FishNetClient LocalClient => Client;
        /// <summary>
        /// The <see cref="global::FishNet.Managing.NetworkManager"/> to run voice over.
        /// <see langword="null"/> uses <see cref="InstanceFinder.NetworkManager"/>.
        /// </summary>
        [SerializeField]
        [Tooltip("NetworkManager to run voice over. Leave empty to use InstanceFinder.NetworkManager.")]
        private NetworkManager _networkManager;
        /// <summary>
        /// The most Dissonance packets the server accepts from one client in a second, or <see cref="FishNetVoiceLimiter.UnsetLimit"/> for no limit.
        /// </summary>
        [SerializeField]
        [Tooltip("The most voice packets the server accepts from one client in a second. Packets past it are dropped. 0 sets no limit.")]
        private int _maximumPacketsPerSecond = 200;
        /// <summary>
        /// The <see cref="global::FishNet.Managing.Server.ServerManager"/> whose events this network is subscribed to, or
        /// <see langword="null"/> before Dissonance initializes this network.
        /// </summary>
        private ServerManager _serverManager;
        /// <summary>
        /// The <see cref="global::FishNet.Managing.Client.ClientManager"/> whose events this network is subscribed to, or
        /// <see langword="null"/> before Dissonance initializes this network.
        /// </summary>
        private ClientManager _clientManager;
        /// <summary>
        /// The mode most recently requested from Dissonance.
        /// </summary>
        /// <remarks>
        /// <see cref="BaseCommsNetwork{TServer,TClient,TPeer,TClientParam,TServerParam}.Mode"/> only changes once Dissonance
        /// applies a queued request on its next update, so the request is tracked here to avoid queueing it twice.
        /// </remarks>
        private NetworkMode _requestedMode = NetworkMode.None;
        /// <summary>
        /// The name each client joined the voice session with. Only a server fills it.
        /// </summary>
        private readonly FishNetVoiceNames _playerNames = new();
        /// <summary>
        /// The object Dissonance last tracked each player name by on this client.
        /// </summary>
        /// <remarks>
        /// Dissonance stops tracking by name without checking the object. When a name moves between objects, this keeps the
        /// old one from removing the new one's tracker.
        /// </remarks>
        private readonly Dictionary<string, FishNetPlayer> _trackedPlayers = new();

        /// <summary>
        /// Gets the name a client joined the voice session with.
        /// </summary>
        /// <param name="fishNetPeer">The client.</param>
        /// <returns>The name, or <see langword="null"/> when the client is not in the voice session or this peer is not a server.</returns>
        internal string GetPlayerNameOrNull(FishNetPeer fishNetPeer) => _playerNames.GetOrNull(fishNetPeer);

        /// <summary>
        /// Records the name a client joined the voice session with, unless the name is in use or the client already has one.
        /// </summary>
        /// <param name="fishNetPeer">The client that joined.</param>
        /// <param name="playerName">The name it joined with.</param>
        internal void AddPlayerName(FishNetPeer fishNetPeer, string playerName)
        {
            if (_playerNames.TryAdd(fishNetPeer, playerName))
                PlayerNamesChanged?.Invoke();
        }

        /// <summary>
        /// Forgets the name of a client that left the voice session.
        /// </summary>
        /// <param name="fishNetPeer">The client that left.</param>
        /// <param name="playerName">The name it left.</param>
        internal void RemovePlayerName(FishNetPeer fishNetPeer, string playerName)
        {
            if (_playerNames.Remove(fishNetPeer, playerName))
                PlayerNamesChanged?.Invoke();
        }

        /// <summary>
        /// Forgets the name of a client that disconnected from FishNet.
        /// </summary>
        /// <param name="fishNetPeer">The client that disconnected.</param>
        internal void RemovePlayerName(FishNetPeer fishNetPeer)
        {
            if (_playerNames.Remove(fishNetPeer))
                PlayerNamesChanged?.Invoke();
        }

        /// <summary>
        /// Forgets every name when the voice session ends.
        /// </summary>
        internal void ClearPlayerNames()
        {
            _playerNames.Clear();
            PlayerNamesChanged?.Invoke();
        }

        /// <summary>
        /// Makes <paramref name="fishNetPlayer"/> the object its player is tracked by.
        /// </summary>
        /// <param name="dissonanceComms">The comms to track it with.</param>
        /// <param name="fishNetPlayer">The object to track.</param>
        internal void StartTracking(DissonanceComms dissonanceComms, FishNetPlayer fishNetPlayer)
        {
            _trackedPlayers[fishNetPlayer.PlayerId] = fishNetPlayer;
            dissonanceComms.TrackPlayerPosition(fishNetPlayer);
        }

        /// <summary>
        /// Stops tracking <paramref name="fishNetPlayer"/>, unless its name has already moved to another object.
        /// </summary>
        /// <param name="dissonanceComms">The comms it is tracked with.</param>
        /// <param name="fishNetPlayer">The object to stop tracking.</param>
        internal void StopTracking(DissonanceComms dissonanceComms, FishNetPlayer fishNetPlayer)
        {
            if (!_trackedPlayers.TryGetValue(fishNetPlayer.PlayerId, out FishNetPlayer trackedPlayer) || !ReferenceEquals(trackedPlayer, fishNetPlayer))
                return;

            _trackedPlayers.Remove(fishNetPlayer.PlayerId);
            dissonanceComms.StopTracking(fishNetPlayer);
        }

        /// <inheritdoc/>
        protected override FishNetServer CreateServer(Unit connectionParameters) => new(this, NetworkManager);

        /// <inheritdoc/>
        protected override FishNetClient CreateClient(Unit connectionParameters) => new(this, NetworkManager);

        /// <summary>
        /// Resolves the <see cref="global::FishNet.Managing.NetworkManager"/>, subscribes to its state changes and adopts the
        /// state FishNet is already in.
        /// </summary>
        protected override void Initialize()
        {
            base.Initialize();

            NetworkManager = _networkManager != null ? _networkManager : InstanceFinder.NetworkManager;
            if (NetworkManager == null)
            {
                Debug.LogError($"[{nameof(FishNetCommsNetwork)}] found no FishNet NetworkManager. Assign one, or add one to the scene.", this);

                return;
            }

            _serverManager = NetworkManager.ServerManager;
            _clientManager = NetworkManager.ClientManager;
            _serverManager.OnServerConnectionState += OnServerConnectionState;
            _clientManager.OnClientConnectionState += OnClientConnectionState;
            _clientManager.OnAuthenticated += OnAuthenticated;

            // FishNet may have started before Dissonance initialized, which raises nothing to subscribe to.
            RequestMode(GetDesiredMode());
        }

        /// <summary>
        /// Stops the voice session while this component is disabled.
        /// </summary>
        protected override void OnDisable()
        {
            _requestedMode = NetworkMode.None;

            base.OnDisable();
        }

        /// <summary>
        /// Adopts the FishNet state again when this component is re-enabled after Dissonance initialized it.
        /// </summary>
        private void OnEnable()
        {
            if (IsInitialized && NetworkManager != null)
                RequestMode(GetDesiredMode());
        }

        /// <summary>
        /// Unsubscribes from FishNet.
        /// </summary>
        private void OnDestroy()
        {
            if (_serverManager != null)
                _serverManager.OnServerConnectionState -= OnServerConnectionState;

            if (_clientManager != null)
            {
                _clientManager.OnClientConnectionState -= OnClientConnectionState;
                _clientManager.OnAuthenticated -= OnAuthenticated;
            }
        }

        /// <summary>
        /// Re-evaluates the voice mode when the local server starts or stops.
        /// </summary>
        /// <param name="serverConnectionStateArgs">The new state of the local server.</param>
        private void OnServerConnectionState(ServerConnectionStateArgs serverConnectionStateArgs) => RequestMode(GetDesiredMode());

        /// <summary>
        /// Re-evaluates the voice mode when the local client starts or stops.
        /// </summary>
        /// <param name="clientConnectionStateArgs">The new state of the local client.</param>
        private void OnClientConnectionState(ClientConnectionStateArgs clientConnectionStateArgs) => RequestMode(GetDesiredMode());

        /// <summary>
        /// Re-evaluates the voice mode once the local client is authenticated, which the voice broadcasts require.
        /// </summary>
        private void OnAuthenticated() => RequestMode(GetDesiredMode());

        /// <summary>
        /// Works out the voice mode that matches the current FishNet state.
        /// </summary>
        /// <returns>The mode voice should run in, or the currently requested mode while a host's local client is still connecting.</returns>
        private NetworkMode GetDesiredMode()
        {
            // IsClientStarted is only true once the client is authenticated, which the voice broadcasts require.
            bool isClientStarted = NetworkManager.IsClientStarted;
            bool isLocalClientConnecting = !isClientStarted && NetworkManager.TransportManager.Transport.GetConnectionState(server: false) is not LocalConnectionState.Stopped;

            return FishNetVoiceRoles.Resolve(NetworkManager.IsServerStarted, isClientStarted, isLocalClientConnecting) ?? _requestedMode;
        }

        /// <summary>
        /// Asks Dissonance to run in <paramref name="networkMode"/>, unless that is already the requested mode.
        /// </summary>
        /// <param name="networkMode">The mode to run in.</param>
        private void RequestMode(NetworkMode networkMode)
        {
            if (networkMode == _requestedMode)
                return;

            _requestedMode = networkMode;

            switch (networkMode)
            {
                case NetworkMode.Host:
                    RunAsHost(Unit.None, Unit.None);
                    break;
                case NetworkMode.Client:
                    RunAsClient(Unit.None);
                    break;
                case NetworkMode.DedicatedServer:
                    RunAsDedicatedServer(Unit.None);
                    break;
                case NetworkMode.None:
                default:
                    Stop();
                    break;
            }
        }
    }
}
