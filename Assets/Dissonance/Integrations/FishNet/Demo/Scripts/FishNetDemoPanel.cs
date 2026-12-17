using System.Collections.Generic;
using Dissonance.Networking;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using UnityEngine.UI;

namespace Dissonance.Integrations.FishNet.Demo
{
    /// <summary>
    /// The demo's connection panel. It hosts, runs a dedicated server, joins an address and leaves, and lists the voice
    /// session's players with a dot that lights while they speak.
    /// </summary>
    /// <remarks>
    /// <see cref="FishNetCommsNetwork"/> sets the Dissonance mode, and the panel only shows it.
    /// The panel changes on FishNet's connection events, the comms network's mode changes and Dissonance's player events, never on a clock.
    /// </remarks>
    [DisallowMultipleComponent]
    [HelpURL("https://github.com/maxkratt/Dissonance-FishNet#demos")]
    public class FishNetDemoPanel : MonoBehaviour
    {
        /// <summary>
        /// The rows shown in the player list, one per player, reused as players come and go.
        /// </summary>
        private readonly List<FishNetDemoPlayerRow> _playerRows = new();
        /// <summary>
        /// The players who are speaking.
        /// </summary>
        /// <remarks>They are collected from events because <see cref="VoicePlayerState.IsSpeaking"/> is still false for a remote player when its started event is raised.</remarks>
        private readonly HashSet<VoicePlayerState> _speakingPlayers = new();
        /// <summary>
        /// The comms of the session, whose players are listed.
        /// </summary>
        private DissonanceComms _dissonanceComms;
        /// <summary>
        /// The status line shown while no session is running, kept from the last thing that happened.
        /// </summary>
        private string _idleStatus = "Host, join an address, or run a dedicated server.";

        /// <summary>
        /// The scene's NetworkManager.
        /// </summary>
        [SerializeField]
        [Tooltip("The scene's NetworkManager.")]
        private NetworkManager _networkManager;
        /// <summary>
        /// The Dissonance network of the scene, beside its <see cref="DissonanceComms"/>.
        /// </summary>
        [SerializeField]
        [Tooltip("The scene's FishNet Comms Network, beside the Dissonance Comms.")]
        private FishNetCommsNetwork _fishNetCommsNetwork;
        /// <summary>
        /// The line under the title saying what the session is doing.
        /// </summary>
        [SerializeField]
        [Tooltip("The status line under the title.")]
        private Text _statusLabel;
        /// <summary>
        /// The line naming the FishNet roles this peer holds and the Dissonance mode that follows them.
        /// </summary>
        [SerializeField]
        [Tooltip("The line naming the FishNet roles and the Dissonance mode.")]
        private Text _modeLabel;
        /// <summary>
        /// The part shown before hosting, joining or serving.
        /// </summary>
        [SerializeField]
        [Tooltip("The part shown before hosting, joining or serving.")]
        private GameObject _startGroup;
        /// <summary>
        /// The part shown while in a session.
        /// </summary>
        [SerializeField]
        [Tooltip("The part shown while in a session.")]
        private GameObject _sessionGroup;
        /// <summary>
        /// The field holding the address to join.
        /// </summary>
        [SerializeField]
        [Tooltip("The field holding the address to join.")]
        private InputField _addressField;
        /// <summary>
        /// The field holding the port to host on or join.
        /// </summary>
        [SerializeField]
        [Tooltip("The field holding the port to host on or join.")]
        private InputField _portField;
        /// <summary>
        /// The button that starts a host.
        /// </summary>
        [SerializeField]
        [Tooltip("Starts a host.")]
        private Button _hostButton;
        /// <summary>
        /// The button that joins the typed address.
        /// </summary>
        [SerializeField]
        [Tooltip("Joins the typed address.")]
        private Button _joinButton;
        /// <summary>
        /// The button that starts a dedicated server.
        /// </summary>
        [SerializeField]
        [Tooltip("Starts a dedicated server.")]
        private Button _serverButton;
        /// <summary>
        /// The button that leaves the session.
        /// </summary>
        [SerializeField]
        [Tooltip("Leaves the session.")]
        private Button _leaveButton;
        /// <summary>
        /// The label of <see cref="_leaveButton"/>.
        /// </summary>
        [SerializeField]
        [Tooltip("Label of the leave button.")]
        private Text _leaveButtonLabel;
        /// <summary>
        /// The header above the player list.
        /// </summary>
        [SerializeField]
        [Tooltip("Header above the player list.")]
        private Text _playerListHeader;
        /// <summary>
        /// The hidden row copied for each player.
        /// </summary>
        [SerializeField]
        [Tooltip("Hidden row copied for each player.")]
        private FishNetDemoPlayerRow _playerRowTemplate;
        /// <summary>
        /// The trigger whose activation the voice activation toggle switches, or <see langword="null"/> when the scene has no such toggle.
        /// </summary>
        [SerializeField]
        [Tooltip("Optional. The push to talk trigger the voice activation toggle switches.")]
        private FishNetPushToTalkTrigger _pushToTalkTrigger;
        /// <summary>
        /// The toggle that switches <see cref="_pushToTalkTrigger"/> between push to talk and voice activation.
        /// </summary>
        [SerializeField]
        [Tooltip("Optional. Switches the push to talk trigger to voice activation while ticked.")]
        private Toggle _voiceActivationToggle;

        /// <summary>
        /// The text the address field starts with, which reaches a server on the same machine.
        /// </summary>
        private const string DefaultAddress = "127.0.0.1";
        /// <summary>
        /// The lowest number the local player's demo name is given.
        /// </summary>
        private const int MinimumPlayerNumber = 100;
        /// <summary>
        /// One past the highest number the local player's demo name is given.
        /// </summary>
        private const int MaximumPlayerNumber = 1000;

        /// <summary>
        /// Checks the references, names the local player and hides the row template.
        /// </summary>
        private void Awake()
        {
            if (_networkManager == null || _fishNetCommsNetwork == null || _playerRowTemplate == null)
            {
                Debug.LogError($"[{nameof(FishNetDemoPanel)}] needs its references set.");
                enabled = false;

                return;
            }

            _dissonanceComms = _fishNetCommsNetwork.GetComponent<DissonanceComms>();

            // Dissonance names players with a GUID unless a name is set before DissonanceComms starts.
            if (string.IsNullOrEmpty(_dissonanceComms.LocalPlayerName))
                _dissonanceComms.LocalPlayerName = $"Player {Random.Range(MinimumPlayerNumber, MaximumPlayerNumber)}";

            _playerRowTemplate.gameObject.SetActive(false);
        }

        /// <summary>
        /// Wires the controls, subscribes to FishNet and Dissonance, and shows the state they are already in.
        /// </summary>
        /// <remarks>
        /// This waits for Start because the NetworkManager creates its ServerManager, ClientManager and transport in its own Awake.
        /// DissonanceComms also adds the local player in its own Start without a join event, so a mode change lists the players again.
        /// </remarks>
        private void Start()
        {
            if (_dissonanceComms == null)
                return;

            _addressField.text = DefaultAddress;
            _portField.text = _networkManager.TransportManager.Transport.GetPort().ToString();

            _hostButton.onClick.AddListener(Host);
            _joinButton.onClick.AddListener(Join);
            _serverButton.onClick.AddListener(Serve);
            _leaveButton.onClick.AddListener(Leave);

            if (_pushToTalkTrigger != null && _voiceActivationToggle != null)
            {
                _voiceActivationToggle.isOn = _pushToTalkTrigger.Mode is CommActivationMode.VoiceActivation;
                _voiceActivationToggle.onValueChanged.AddListener(OnVoiceActivationToggled);
            }

            _networkManager.ServerManager.OnServerConnectionState += OnServerConnectionState;
            _networkManager.ClientManager.OnClientConnectionState += OnClientConnectionState;
            _networkManager.ClientManager.OnAuthenticated += OnAuthenticated;
            _fishNetCommsNetwork.ModeChanged += OnModeChanged;
            _dissonanceComms.OnPlayerJoinedSession += OnPlayerJoinedSession;
            _dissonanceComms.OnPlayerLeftSession += OnPlayerLeftSession;
            _dissonanceComms.LocalPlayerNameChanged += OnLocalPlayerNameChanged;

            ShowSession();
            ListenToPlayers();
            ShowPlayers();
        }

        /// <summary>
        /// Unsubscribes from FishNet and Dissonance.
        /// </summary>
        private void OnDestroy()
        {
            if (_networkManager != null)
            {
                _networkManager.ServerManager.OnServerConnectionState -= OnServerConnectionState;
                _networkManager.ClientManager.OnClientConnectionState -= OnClientConnectionState;
                _networkManager.ClientManager.OnAuthenticated -= OnAuthenticated;
            }

            if (_fishNetCommsNetwork != null)
                _fishNetCommsNetwork.ModeChanged -= OnModeChanged;

            if (_dissonanceComms != null)
            {
                _dissonanceComms.OnPlayerJoinedSession -= OnPlayerJoinedSession;
                _dissonanceComms.OnPlayerLeftSession -= OnPlayerLeftSession;
                _dissonanceComms.LocalPlayerNameChanged -= OnLocalPlayerNameChanged;

                foreach (VoicePlayerState voicePlayerState in _dissonanceComms.Players)
                    StopListening(voicePlayerState);
            }
        }

        /// <summary>
        /// Starts a server and a client on this machine.
        /// </summary>
        private void Host()
        {
            if (!TryApplyPort())
                return;

            _networkManager.ServerManager.StartConnection();
            _networkManager.ClientManager.StartConnection();
            _idleStatus = "The server did not start. Is the port in use?";
        }

        /// <summary>
        /// Starts a client that connects to the typed address and port.
        /// </summary>
        private void Join()
        {
            string address = _addressField.text.Trim();

            if (address.Length == 0)
            {
                _statusLabel.text = "Type an address to join.";

                return;
            }

            if (!TryApplyPort())
                return;

            _networkManager.TransportManager.Transport.SetClientAddress(address);
            _networkManager.ClientManager.StartConnection();
            _idleStatus = $"Could not connect to {address}.";
        }

        /// <summary>
        /// Starts a server with no local player.
        /// </summary>
        private void Serve()
        {
            if (!TryApplyPort())
                return;

            _networkManager.ServerManager.StartConnection();
            _idleStatus = "The server did not start. Is the port in use?";
        }

        /// <summary>
        /// Stops the client and the server, whichever are running.
        /// </summary>
        private void Leave()
        {
            _idleStatus = _networkManager.IsServerStarted ? "Stopped." : "Left the session.";
            _networkManager.ClientManager.StopConnection();
            _networkManager.ServerManager.StopConnection(sendDisconnectMessage: true);
        }

        /// <summary>
        /// Reads the typed port and sets it on the transport, which a server binds and a client dials.
        /// </summary>
        /// <returns>True when the typed text was a port.</returns>
        private bool TryApplyPort()
        {
            if (!ushort.TryParse(_portField.text.Trim(), out ushort port))
            {
                _statusLabel.text = $"[{_portField.text}] is not a port from 0 to 65535.";

                return false;
            }

            _networkManager.TransportManager.Transport.SetPort(port);

            return true;
        }

        /// <summary>
        /// Switches the push to talk trigger between push to talk and voice activation.
        /// </summary>
        /// <param name="isVoiceActivated">True when the toggle was ticked.</param>
        private void OnVoiceActivationToggled(bool isVoiceActivated) => _pushToTalkTrigger.Mode = isVoiceActivated ? CommActivationMode.VoiceActivation : CommActivationMode.PushToTalk;

        /// <summary>
        /// Shows the session when the local server starts or stops.
        /// </summary>
        /// <param name="serverConnectionStateArgs">The new state of the local server.</param>
        private void OnServerConnectionState(ServerConnectionStateArgs serverConnectionStateArgs) => ShowSession();

        /// <summary>
        /// Shows the session when the local client starts or stops.
        /// </summary>
        /// <param name="clientConnectionStateArgs">The new state of the local client.</param>
        private void OnClientConnectionState(ClientConnectionStateArgs clientConnectionStateArgs) => ShowSession();

        /// <summary>
        /// Shows the session once the local client is authenticated.
        /// </summary>
        private void OnAuthenticated() => ShowSession();

        /// <summary>
        /// Shows the Dissonance mode the session moved to, and lists the players again.
        /// </summary>
        /// <param name="networkMode">The mode Dissonance now runs in.</param>
        private void OnModeChanged(NetworkMode networkMode)
        {
            ShowSession();
            ListenToPlayers();
            ShowPlayers();
        }

        /// <summary>
        /// Listens to a player who joined the session, and lists the players again.
        /// </summary>
        /// <param name="voicePlayerState">The player who joined.</param>
        private void OnPlayerJoinedSession(VoicePlayerState voicePlayerState)
        {
            Listen(voicePlayerState);
            ShowPlayers();
        }

        /// <summary>
        /// Forgets a player who left the session, and lists the players again.
        /// </summary>
        /// <param name="voicePlayerState">The player who left.</param>
        private void OnPlayerLeftSession(VoicePlayerState voicePlayerState)
        {
            StopListening(voicePlayerState);
            _speakingPlayers.Remove(voicePlayerState);
            ShowPlayers();
        }

        /// <summary>
        /// Lights the dot of a player who started speaking.
        /// </summary>
        /// <param name="voicePlayerState">The player who started speaking.</param>
        private void OnStartedSpeaking(VoicePlayerState voicePlayerState)
        {
            _speakingPlayers.Add(voicePlayerState);
            ShowPlayers();
        }

        /// <summary>
        /// Darkens the dot of a player who stopped speaking.
        /// </summary>
        /// <param name="voicePlayerState">The player who stopped speaking.</param>
        private void OnStoppedSpeaking(VoicePlayerState voicePlayerState)
        {
            _speakingPlayers.Remove(voicePlayerState);
            ShowPlayers();
        }

        /// <summary>
        /// Lists the players again once Dissonance has named the local player.
        /// </summary>
        /// <param name="playerName">The local player's name.</param>
        private void OnLocalPlayerNameChanged(string playerName) => ShowPlayers();

        /// <summary>
        /// Listens to the speaking events of every player in the session.
        /// </summary>
        private void ListenToPlayers()
        {
            foreach (VoicePlayerState voicePlayerState in _dissonanceComms.Players)
                Listen(voicePlayerState);
        }

        /// <summary>
        /// Listens to a player's speaking events, once.
        /// </summary>
        /// <param name="voicePlayerState">The player to listen to.</param>
        /// <remarks>
        /// <see cref="DissonanceComms"/> raises its own speaking events for remote players only, so each player's events are used.
        /// The handlers are removed first so that they are never subscribed twice.
        /// </remarks>
        private void Listen(VoicePlayerState voicePlayerState)
        {
            StopListening(voicePlayerState);

            voicePlayerState.OnStartedSpeaking += OnStartedSpeaking;
            voicePlayerState.OnStoppedSpeaking += OnStoppedSpeaking;
        }

        /// <summary>
        /// Stops listening to a player's speaking events.
        /// </summary>
        /// <param name="voicePlayerState">The player to stop listening to.</param>
        private void StopListening(VoicePlayerState voicePlayerState)
        {
            voicePlayerState.OnStartedSpeaking -= OnStartedSpeaking;
            voicePlayerState.OnStoppedSpeaking -= OnStoppedSpeaking;
        }

        /// <summary>
        /// Shows the start controls or the session controls, the status line, and the roles and Dissonance mode.
        /// </summary>
        private void ShowSession()
        {
            // FishNet can report its last state change while the scene is being unloaded.
            if (_startGroup == null)
                return;

            bool isServerStarted = _networkManager.IsServerStarted;
            bool isClientStarted = _networkManager.IsClientStarted;
            bool isClientConnecting = _networkManager.TransportManager.Transport.GetConnectionState(server: false) is LocalConnectionState.Starting;
            bool isInSession = isServerStarted || isClientConnecting || _networkManager.ClientManager.Started;

            _startGroup.SetActive(!isInSession);
            _sessionGroup.SetActive(isInSession);
            _modeLabel.text = $"FishNet: {GetRolesText(isServerStarted, isClientStarted)}. Dissonance: {_fishNetCommsNetwork.Mode}.";

            if (!isInSession)
            {
                _statusLabel.text = _idleStatus;

                return;
            }

            if (isServerStarted && isClientStarted)
                _statusLabel.text = "Hosting. Others can join this machine's address.";
            else if (isServerStarted)
                _statusLabel.text = "Running a dedicated server. It relays voice but has no player.";
            else if (isClientStarted)
                _statusLabel.text = "Joined. Talk to the other players.";
            else
                _statusLabel.text = "Connecting.";

            _leaveButtonLabel.text = isServerStarted ? "Stop" : "Leave";

            // A connection that never started keeps the failure the start wrote.
            if (isServerStarted || isClientStarted)
                _idleStatus = "The server left, or the connection dropped.";
        }

        /// <summary>
        /// Fills one row per Dissonance player, hiding rows left over from players who have gone.
        /// </summary>
        private void ShowPlayers()
        {
            IReadOnlyList<VoicePlayerState> voicePlayerStates = _dissonanceComms.Players;
            _playerListHeader.text = $"Players: {voicePlayerStates.Count}";

            for (int i = 0; i < voicePlayerStates.Count; i++)
            {
                VoicePlayerState voicePlayerState = voicePlayerStates[i];
                FishNetDemoPlayerRow playerRow = GetRow(i);
                playerRow.gameObject.SetActive(true);
                playerRow.Show(voicePlayerState.Name, voicePlayerState.IsLocalPlayer, _speakingPlayers.Contains(voicePlayerState));
            }

            for (int i = voicePlayerStates.Count; i < _playerRows.Count; i++)
                _playerRows[i].gameObject.SetActive(false);
        }

        /// <summary>
        /// Returns the row at <paramref name="index"/>, copying the template when there are not enough rows yet.
        /// </summary>
        /// <param name="index">The index of the row.</param>
        /// <returns>The row at <paramref name="index"/>.</returns>
        private FishNetDemoPlayerRow GetRow(int index)
        {
            while (_playerRows.Count <= index)
                _playerRows.Add(Instantiate(_playerRowTemplate, _playerRowTemplate.transform.parent));

            return _playerRows[index];
        }

        /// <summary>
        /// Names the FishNet roles this peer holds.
        /// </summary>
        /// <param name="isServerStarted">True when the local server has started.</param>
        /// <param name="isClientStarted">True when the local client has started.</param>
        /// <returns>The roles, in words.</returns>
        private static string GetRolesText(bool isServerStarted, bool isClientStarted)
        {
            if (isServerStarted && isClientStarted)
                return "server and client";

            if (isServerStarted)
                return "server";

            return isClientStarted ? "client" : "none";
        }
    }
}
