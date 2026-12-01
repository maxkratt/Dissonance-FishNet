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
        /// The transform of the text, turned to face the camera.
        /// </summary>
        private Transform _textTransform;
        /// <summary>
        /// The camera the tag faces, or <see langword="null"/> when the scene has no main camera.
        /// </summary>
        private Transform _cameraTransform;

        /// <summary>
        /// Subscribes to the player's id and shows the id it already has.
        /// </summary>
        private void Awake()
        {
            _textTransform = _textMesh.transform;
            _fishNetPlayer.PlayerIdChanged += OnPlayerIdChanged;
            OnPlayerIdChanged(_fishNetPlayer);
        }

        /// <summary>
        /// Resolves the camera the tag faces.
        /// </summary>
        private void Start()
        {
            Camera mainCamera = Camera.main;

            if (mainCamera != null)
                _cameraTransform = mainCamera.transform;
        }

        /// <summary>
        /// Keeps the tag facing the camera after the player has turned this frame.
        /// </summary>
        private void LateUpdate()
        {
            if (_cameraTransform != null)
                _textTransform.rotation = _cameraTransform.rotation;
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
