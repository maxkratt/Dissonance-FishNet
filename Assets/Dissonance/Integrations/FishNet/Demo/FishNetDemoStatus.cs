using UnityEngine;

namespace Dissonance.Integrations.FishNet.Demo
{
    /// <summary>
    /// Shows the Dissonance session state on screen: connection, players, who is speaking and who is position tracked.
    /// </summary>
    public class FishNetDemoStatus : MonoBehaviour
    {
        private DissonanceComms _comms;

        private void Awake()
        {
            _comms = GetComponent<DissonanceComms>();
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(Screen.width - 330, 10, 320, Screen.height - 20), GUI.skin.box);
            GUILayout.Label($"Dissonance: {(_comms.IsNetworkInitialized ? "Connected" : "Not connected")}");
            GUILayout.Label($"Local name: {_comms.LocalPlayerName}");
            foreach (var player in _comms.Players)
            {
                var tracked = player.Tracker != null && player.Tracker.IsTracking ? "tracked" : "untracked";
                var speaking = player.IsSpeaking ? " SPEAKING" : "";
                GUILayout.Label($"{(player.IsLocalPlayer ? "(you) " : "")}{player.Name}{tracked}{speaking}");
            }
            GUILayout.EndArea();
        }
    }
}
