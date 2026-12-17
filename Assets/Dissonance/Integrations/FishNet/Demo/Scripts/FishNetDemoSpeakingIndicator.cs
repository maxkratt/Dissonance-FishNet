using UnityEngine;

namespace Dissonance.Integrations.FishNet.Demo
{
    /// <summary>
    /// Shows an icon above the name tag while this object's player is speaking.
    /// </summary>
    /// <remarks>
    /// It listens to <see cref="VoicePlayerState.OnStartedSpeaking"/> and <see cref="VoicePlayerState.OnStoppedSpeaking"/> of every player in the session and acts on the one whose name is this object's <see cref="FishNetPlayer.PlayerId"/>.
    /// If a player is already speaking when their name arrives, the icon first shows the next time they start.
    /// </remarks>
    [HelpURL("https://github.com/maxkratt/Dissonance-FishNet#demos")]
    public class FishNetDemoSpeakingIndicator : MonoBehaviour
    {
        /// <summary>
        /// The player object whose voice this indicator shows.
        /// </summary>
        [SerializeField]
        [Tooltip("The FishNet Player whose voice is shown. When unset, the one on this object or a parent is used.")]
        private FishNetPlayer _player;
        /// <summary>
        /// The icon object which is active only while the player speaks.
        /// </summary>
        [SerializeField]
        [Tooltip("The icon object shown only while the player speaks.")]
        private GameObject _speakingIcon;

        /// <summary>
        /// The comms of this peer's session, whose players are listened to.
        /// </summary>
        private DissonanceComms _comms;

        /// <summary>
        /// Finds the player and the scene's comms, hides the icon, then listens to every player already in the session and
        /// to those who join.
        /// </summary>
        /// <remarks>The player is spawned into a scene that already holds the comms, which a prefab cannot reference.</remarks>
        private void Awake()
        {
            if (_player == null)
                _player = GetComponentInParent<FishNetPlayer>();

            _comms = FindAnyObjectByType<DissonanceComms>();

            if (_player == null || _speakingIcon == null || _comms == null)
            {
                Debug.LogError($"[{nameof(FishNetDemoSpeakingIndicator)}] on [{name}] needs a [{nameof(FishNetPlayer)}], a speaking icon, and a [{nameof(DissonanceComms)}] in the scene.");
                enabled = false;

                return;
            }

            ShowSpeaking(isSpeaking: false);

            _comms.OnPlayerJoinedSession += OnPlayerJoinedSession;
            _comms.OnPlayerLeftSession += OnPlayerLeftSession;

            foreach (VoicePlayerState voicePlayerState in _comms.Players)
                Listen(voicePlayerState);
        }

        /// <summary>
        /// Stops listening to the session and its players.
        /// </summary>
        private void OnDestroy()
        {
            if (_comms != null)
            {
                _comms.OnPlayerJoinedSession -= OnPlayerJoinedSession;
                _comms.OnPlayerLeftSession -= OnPlayerLeftSession;

                foreach (VoicePlayerState voicePlayerState in _comms.Players)
                    StopListening(voicePlayerState);
            }
        }

        /// <summary>
        /// Listens to a player who joined the session.
        /// </summary>
        /// <param name="voicePlayerState">The player who joined.</param>
        private void OnPlayerJoinedSession(VoicePlayerState voicePlayerState) => Listen(voicePlayerState);

        /// <summary>
        /// Stops listening to a player who left the session, and hides the icon if it was this object's player.
        /// </summary>
        /// <param name="voicePlayerState">The player who left.</param>
        private void OnPlayerLeftSession(VoicePlayerState voicePlayerState)
        {
            StopListening(voicePlayerState);

            if (IsOwnPlayer(voicePlayerState))
                ShowSpeaking(isSpeaking: false);
        }

        /// <summary>
        /// Shows the icon when this object's player starts speaking.
        /// </summary>
        /// <param name="voicePlayerState">The player who started speaking.</param>
        private void OnStartedSpeaking(VoicePlayerState voicePlayerState)
        {
            if (IsOwnPlayer(voicePlayerState))
                ShowSpeaking(isSpeaking: true);
        }

        /// <summary>
        /// Hides the icon when this object's player stops speaking.
        /// </summary>
        /// <param name="voicePlayerState">The player who stopped speaking.</param>
        private void OnStoppedSpeaking(VoicePlayerState voicePlayerState)
        {
            if (IsOwnPlayer(voicePlayerState))
                ShowSpeaking(isSpeaking: false);
        }

        /// <summary>
        /// Listens to a player's speaking events, once.
        /// </summary>
        /// <param name="voicePlayerState">The player to listen to.</param>
        /// <remarks>The handlers are removed first so that they are never subscribed twice.</remarks>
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
        /// Returns whether a Dissonance player is this object's player.
        /// </summary>
        /// <param name="voicePlayerState">The player to test.</param>
        /// <returns>True when this object is tracked under the player's name.</returns>
        private bool IsOwnPlayer(VoicePlayerState voicePlayerState) => _player.IsTracking && voicePlayerState.Name == _player.PlayerId;

        /// <summary>
        /// Shows or hides the speaking icon.
        /// </summary>
        /// <param name="isSpeaking">True to show the icon.</param>
        private void ShowSpeaking(bool isSpeaking) => _speakingIcon.SetActive(isSpeaking);
    }
}
