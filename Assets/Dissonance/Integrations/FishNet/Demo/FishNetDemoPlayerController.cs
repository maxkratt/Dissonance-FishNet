using FishNet.Object;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Dissonance.Integrations.FishNet.Demo
{
    /// <summary>
    /// Walks the locally owned demo player with WASD or the arrow keys, turning it to face the way it walks, so positional
    /// audio, the room triggers and proximity chat can be tried. The movement is synced by the player's NetworkTransform.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FishNetDemoPlayerController : NetworkBehaviour
    {
        /// <summary>
        /// The walking speed, in units per second.
        /// </summary>
        [SerializeField]
        [Tooltip("Walking speed in units per second.")]
        private float _speed = 5f;
        /// <summary>
        /// How fast the player turns to face the way it walks, in degrees per second.
        /// </summary>
        [SerializeField]
        [Tooltip("How fast the player turns to face the way it walks, in degrees per second.")]
        private float _turnSpeed = 720f;
        /// <summary>
        /// The colour the locally owned player's body is drawn in, so it stands out from the remote players.
        /// </summary>
        [SerializeField]
        [Tooltip("Colour of your own player's body, so it stands out from the others.")]
        private Color _localColor = new(0.4f, 0.75f, 0.96f);
        /// <summary>
        /// The renderer recoloured for the locally owned player.
        /// </summary>
        [SerializeField]
        [Tooltip("Renderer recoloured for your own player.")]
        private Renderer _bodyRenderer;
        /// <summary>
        /// The controller that moves the player and keeps it on the ground.
        /// </summary>
        private CharacterController _characterController;
        /// <summary>
        /// The height below which a fallen player is put back at the centre of the world.
        /// </summary>
        private const float FallResetHeight = -5f;

        /// <summary>
        /// Enables movement and recolours the player when this client owns it.
        /// </summary>
        /// <remarks>
        /// A remote player's character controller is turned off, since its NetworkTransform moves it and the voice triggers
        /// only need the local player's collider.
        /// </remarks>
        public override void OnStartClient()
        {
            base.OnStartClient();

            enabled = IsOwner;
            _characterController.enabled = IsOwner;

            if (IsOwner && _bodyRenderer != null)
                _bodyRenderer.material.color = _localColor;
        }

        /// <summary>
        /// Resolves the character controller and disables movement until ownership is known.
        /// </summary>
        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            enabled = false;
        }

        /// <summary>
        /// Reads the movement keys, walks and turns the player, and puts it back in the middle if it fell off the world.
        /// </summary>
        private void Update()
        {
            Vector3 direction = ReadDirection();
            if (direction != Vector3.zero)
            {
                direction.Normalize();
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), _turnSpeed * Time.deltaTime);
            }

            _characterController.SimpleMove(direction * _speed);

            if (transform.position.y < FallResetHeight)
            {
                _characterController.enabled = false;
                transform.position = Vector3.zero;
                _characterController.enabled = true;
            }
        }

        /// <summary>
        /// Reads the movement keys from whichever input backend the project has enabled.
        /// </summary>
        /// <returns>The unnormalized movement direction on the XZ plane, or <see cref="Vector3.zero"/> when no key is held.</returns>
        private static Vector3 ReadDirection()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return Vector3.zero;

            float x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
            float z = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);

            return new(x, 0f, z);
#else
            return new(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
#endif
        }
    }
}
