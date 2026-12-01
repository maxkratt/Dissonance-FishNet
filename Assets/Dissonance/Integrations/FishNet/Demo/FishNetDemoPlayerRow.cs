using UnityEngine;
using UnityEngine.UI;

namespace Dissonance.Integrations.FishNet.Demo
{
    /// <summary>
    /// One row of the connection panel's player list: the player's Dissonance name, a YOU badge for the local player and a
    /// dot that lights while the player speaks.
    /// </summary>
    public class FishNetDemoPlayerRow : MonoBehaviour
    {
        /// <summary>
        /// The label the player's name is written to.
        /// </summary>
        [SerializeField]
        [Tooltip("Label the player's name is written to.")]
        private Text _nameLabel;
        /// <summary>
        /// The badge shown on the local player's row.
        /// </summary>
        [SerializeField]
        [Tooltip("Badge shown on your own row.")]
        private GameObject _localBadge;
        /// <summary>
        /// The dot that lights while the player speaks.
        /// </summary>
        [SerializeField]
        [Tooltip("Dot that lights while the player speaks.")]
        private Graphic _speakingIndicator;
        /// <summary>
        /// The colour of the speaking dot while the player speaks.
        /// </summary>
        [SerializeField]
        [Tooltip("Colour of the dot while the player speaks.")]
        private Color _speakingColor = new(0.45f, 0.85f, 0.2f);
        /// <summary>
        /// The colour of the speaking dot while the player is quiet.
        /// </summary>
        [SerializeField]
        [Tooltip("Colour of the dot while the player is quiet.")]
        private Color _quietColor = new(0.56f, 0.6f, 0.63f, 0.35f);

        /// <summary>
        /// Shows <paramref name="playerName"/>, whether it is the local player, and whether it is speaking.
        /// </summary>
        /// <param name="playerName">The player's Dissonance name.</param>
        /// <param name="isLocal">True for the local player.</param>
        /// <param name="isSpeaking">True while the player speaks.</param>
        public void Set(string playerName, bool isLocal, bool isSpeaking)
        {
            _nameLabel.text = playerName;
            _localBadge.SetActive(isLocal);
            _speakingIndicator.color = isSpeaking ? _speakingColor : _quietColor;
        }
    }
}
