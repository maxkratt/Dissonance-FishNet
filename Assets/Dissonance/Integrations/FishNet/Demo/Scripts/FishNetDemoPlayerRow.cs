using UnityEngine;
using UnityEngine.UI;

namespace Dissonance.Integrations.FishNet.Demo
{
    /// <summary>
    /// One row of the demo panel's player list: a dot that lights while the player speaks, and the player's name.
    /// </summary>
    [HelpURL("https://github.com/maxkratt/Dissonance-FishNet#demos")]
    public class FishNetDemoPlayerRow : MonoBehaviour
    {
        /// <summary>
        /// The dot that lights while the player speaks.
        /// </summary>
        [SerializeField]
        [Tooltip("The dot that lights while the player speaks.")]
        private Graphic _speakingDot;
        /// <summary>
        /// The text the player's name is written to.
        /// </summary>
        [SerializeField]
        [Tooltip("The text the player's name is written to.")]
        private Text _nameLabel;
        /// <summary>
        /// The colour of the dot while the player speaks.
        /// </summary>
        [SerializeField]
        [Tooltip("The colour of the dot while the player speaks.")]
        private Color _speakingColor = new(0.45f, 0.9f, 0.35f);
        /// <summary>
        /// The colour of the dot while the player is silent.
        /// </summary>
        [SerializeField]
        [Tooltip("The colour of the dot while the player is silent.")]
        private Color _silentColor = new(0.35f, 0.35f, 0.35f);

        /// <summary>
        /// Shows one player.
        /// </summary>
        /// <param name="playerName">The player's Dissonance name.</param>
        /// <param name="isLocalPlayer">True for this peer's own player, which is marked.</param>
        /// <param name="isSpeaking">True while the player speaks.</param>
        public void Show(string playerName, bool isLocalPlayer, bool isSpeaking)
        {
            _nameLabel.text = isLocalPlayer ? $"{playerName} <color=#999999>(you)</color>" : playerName;
            _speakingDot.color = isSpeaking ? _speakingColor : _silentColor;
        }
    }
}
