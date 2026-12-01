using UnityEngine;

namespace Dissonance.Integrations.FishNet.Demo
{
    /// <summary>
    /// Shows a demo player's Dissonance name above its head, the same name the connection panel lists.
    /// </summary>
    public class FishNetDemoNameTag : MonoBehaviour
    {
        /// <summary>
        /// The player whose name is shown.
        /// </summary>
        [SerializeField]
        [Tooltip("The player whose Dissonance name is shown.")]
        private FishNetPlayer _fishNetPlayer;
        /// <summary>
        /// The text the name is written to.
        /// </summary>
        [SerializeField]
        [Tooltip("The text the name is written to.")]
        private TextMesh _textMesh;

        /// <summary>
        /// Subscribes to the player's id and shows the id it already has.
        /// </summary>
        private void Awake()
        {
            _fishNetPlayer.PlayerIdChanged += OnPlayerIdChanged;
            OnPlayerIdChanged(_fishNetPlayer);
        }

        /// <summary>
        /// Turns the tag to face the camera, which the demo world keeps still.
        /// </summary>
        private void Start()
        {
            Camera mainCamera = Camera.main;

            if (mainCamera != null)
                _textMesh.transform.rotation = mainCamera.transform.rotation;
        }

        /// <summary>
        /// Unsubscribes from the player.
        /// </summary>
        private void OnDestroy()
        {
            _fishNetPlayer.PlayerIdChanged -= OnPlayerIdChanged;
        }

        /// <summary>
        /// Writes the player's name, marking the local player.
        /// </summary>
        /// <param name="fishNetPlayer">The player whose id changed.</param>
        private void OnPlayerIdChanged(FishNetPlayer fishNetPlayer)
        {
            // The player stops tracking as it is torn down, which can be after the text is gone.
            if (_textMesh == null)
                return;

            string playerId = fishNetPlayer.PlayerId;

            if (string.IsNullOrEmpty(playerId))
            {
                _textMesh.text = string.Empty;

                return;
            }

            _textMesh.text = fishNetPlayer.Type is NetworkPlayerType.Local ? $"{playerId} (you)" : playerId;
        }
    }
}
