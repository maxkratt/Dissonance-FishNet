using UnityEngine;

namespace Dissonance.Integrations.FishNet.Demo
{
    /// <summary>
    /// Shows the Dissonance session state on screen: the connection, each player, who is speaking and who is position tracked.
    /// Add it next to the <see cref="DissonanceComms"/>.
    /// </summary>
    [RequireComponent(typeof(DissonanceComms))]
    public class FishNetDemoStatus : MonoBehaviour
    {
        /// <summary>
        /// The comms whose state is shown.
        /// </summary>
        private DissonanceComms _dissonanceComms;
        /// <summary>
        /// The width of the status panel, in pixels.
        /// </summary>
        private const float PanelWidth = 320f;
        /// <summary>
        /// The gap between the status panel and the screen edges, in pixels.
        /// </summary>
        private const float PanelMargin = 10f;

        /// <summary>
        /// Resolves the <see cref="DissonanceComms"/> on this object.
        /// </summary>
        private void Awake()
        {
            _dissonanceComms = GetComponent<DissonanceComms>();
        }

        /// <summary>
        /// Draws the status panel in the top right corner.
        /// </summary>
        private void OnGUI()
        {
            GUILayout.BeginArea(new(Screen.width - PanelWidth - PanelMargin, PanelMargin, PanelWidth, Screen.height - PanelMargin * 2f), GUI.skin.box);
            GUILayout.Label($"Dissonance: {(_dissonanceComms.IsNetworkInitialized ? "Connected" : "Not connected")}");
            GUILayout.Label($"Local name: {_dissonanceComms.LocalPlayerName}");

            foreach (VoicePlayerState voicePlayerState in _dissonanceComms.Players)
            {
                string local = voicePlayerState.IsLocalPlayer ? "(you) " : string.Empty;
                string tracked = voicePlayerState.Tracker is { IsTracking: true } ? "tracked" : "untracked";
                string speaking = voicePlayerState.IsSpeaking ? ", SPEAKING" : string.Empty;
                GUILayout.Label($"{local}{voicePlayerState.Name}: {tracked}{speaking}");
            }

            GUILayout.EndArea();
        }
    }
}
