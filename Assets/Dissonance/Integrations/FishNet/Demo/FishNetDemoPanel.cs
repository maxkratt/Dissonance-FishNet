using System.Collections.Generic;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using UnityEngine.UI;

namespace Dissonance.Integrations.FishNet.Demo
{
    /// <summary>
    /// The demo connection panel: host, join an address or run a dedicated server, then list the voice session's players
    /// with a dot that lights while each one speaks.
    /// </summary>
    /// <remarks>
    /// The panel is a canvas in the demo scene; this script only fills its texts, shows or hides its parts and listens to its
    /// buttons. It changes on FishNet's connection events and Dissonance's player events, never on a clock.
    /// </remarks>
    public class FishNetDemoPanel : MonoBehaviour
    {
        /// <summary>
        /// The scene's NetworkManager.
        /// </summary>
        [SerializeField]
        [Tooltip("The scene's NetworkManager.")]
        private NetworkManager _networkManager;
        /// <summary>
        /// The scene's DissonanceComms.
        /// </summary>
        [SerializeField]
        [Tooltip("The scene's DissonanceComms.")]
        private DissonanceComms _dissonanceComms;
        /// <summary>
        /// The status line under the title.
        /// </summary>
        [SerializeField]
        [Tooltip("The status line under the title.")]
        private Text _statusLabel;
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
        /// The button that starts a host.
        /// </summary>
        [SerializeField]
        [Tooltip("Starts a host.")]
        private Button _hostButton;
        /// <summary>
        /// The button that joins the address in <see cref="_addressField"/>.
        /// </summary>
        [SerializeField]
        [Tooltip("Joins the address in the field.")]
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
        /// The rows shown in the player list, one per player, reused as players come and go.
        /// </summary>
        private readonly List<FishNetDemoPlayerRow> _playerRows = new();
        /// <summary>
        /// The status line shown while no session is running, kept from the last thing that happened.
        /// </summary>
        private string _idleStatus = "Host, join a host's address, or run a dedicated server.";
        /// <summary>
        /// The lowest number the local player's demo name is given.
        /// </summary>
        private const int MinimumPlayerNumber = 1000;
        /// <summary>
        /// One past the highest number the local player's demo name is given.
        /// </summary>
        private const int MaximumPlayerNumber = 10000;

        /// <summary>
        /// Names the local player and hides the row template.
        /// </summary>
        private void Awake()
        {
            // Dissonance names players with a GUID unless told otherwise, and only before DissonanceComms starts.
            if (string.IsNullOrEmpty(_dissonanceComms.LocalPlayerName))
                _dissonanceComms.LocalPlayerName = $"Player {Random.Range(MinimumPlayerNumber, MaximumPlayerNumber)}";

            _playerRowTemplate.gameObject.SetActive(false);
        }

        /// <summary>
        /// Wires the buttons, subscribes to FishNet and Dissonance, and shows the state they are already in.
        /// </summary>
        /// <remarks>
        /// This waits for Start because the NetworkManager creates its ServerManager and ClientManager in its own Awake.
        /// </remarks>
        private void Start()
        {
            _hostButton.onClick.AddListener(Host);
            _joinButton.onClick.AddListener(Join);
            _serverButton.onClick.AddListener(Serve);
            _leaveButton.onClick.AddListener(Leave);

            _networkManager.ServerManager.OnServerConnectionState += OnServerConnectionState;
            _networkManager.ClientManager.OnClientConnectionState += OnClientConnectionState;
            _networkManager.ClientManager.OnAuthenticated += OnAuthenticated;
            _dissonanceComms.OnPlayerJoinedSession += OnPlayerChanged;
            _dissonanceComms.OnPlayerLeftSession += OnPlayerChanged;
            _dissonanceComms.OnPlayerStartedSpeaking += OnPlayerChanged;
            _dissonanceComms.OnPlayerStoppedSpeaking += OnPlayerChanged;
            _dissonanceComms.LocalPlayerNameChanged += OnLocalPlayerNameChanged;

            ShowSession();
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

            if (_dissonanceComms != null)
            {
                _dissonanceComms.OnPlayerJoinedSession -= OnPlayerChanged;
                _dissonanceComms.OnPlayerLeftSession -= OnPlayerChanged;
                _dissonanceComms.OnPlayerStartedSpeaking -= OnPlayerChanged;
                _dissonanceComms.OnPlayerStoppedSpeaking -= OnPlayerChanged;
                _dissonanceComms.LocalPlayerNameChanged -= OnLocalPlayerNameChanged;
            }
        }

        /// <summary>
        /// Starts a server and a client on this machine.
        /// </summary>
        private void Host()
        {
            _networkManager.ServerManager.StartConnection();
            _networkManager.ClientManager.StartConnection();
        }

        /// <summary>
        /// Starts a client that connects to the address in the field.
        /// </summary>
        private void Join()
        {
            string address = _addressField.text.Trim();

            if (address.Length == 0)
                address = "localhost";

            _networkManager.TransportManager.Transport.SetClientAddress(address);
            _networkManager.ClientManager.StartConnection();
            _idleStatus = $"Could not connect to {address}.";
        }

        /// <summary>
        /// Starts a server with no local player.
        /// </summary>
        private void Serve() => _networkManager.ServerManager.StartConnection();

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
        /// Lists the players again when one joins, leaves, or starts or stops speaking.
        /// </summary>
        /// <param name="voicePlayerState">The player that changed.</param>
        private void OnPlayerChanged(VoicePlayerState voicePlayerState) => ShowPlayers();

        /// <summary>
        /// Lists the players again once Dissonance has named the local player.
        /// </summary>
        /// <param name="playerName">The local player's name.</param>
        private void OnLocalPlayerNameChanged(string playerName) => ShowPlayers();

        /// <summary>
        /// Shows the start buttons or the session, and the status line for the session FishNet is in.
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

            if (!isInSession)
            {
                _statusLabel.text = _idleStatus;

                return;
            }

            if (isServerStarted && isClientStarted)
                _statusLabel.text = "Hosting. Others can join this machine's address.";
            else if (isServerStarted)
                _statusLabel.text = "Running a dedicated server. Voice is relayed, not played.";
            else if (isClientStarted)
                _statusLabel.text = "Joined. Talk to the other players.";
            else
                _statusLabel.text = "Connecting.";

            _leaveButtonLabel.text = isServerStarted ? "Stop" : "Leave";

            // A connection that never started keeps the failure Join wrote.
            if (isServerStarted || isClientStarted)
                _idleStatus = "Disconnected.";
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
                playerRow.Set(voicePlayerState.Name, voicePlayerState.IsLocalPlayer, voicePlayerState.IsSpeaking);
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
    }
}
