using FishNet.Object;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Dissonance.Integrations.FishNet.Demo
{
    /// <summary>
    /// Moves the locally owned demo player with WASD or the arrow keys, so positional audio and proximity chat can be heard
    /// changing. The movement is synced by the player's NetworkTransform.
    /// </summary>
    public class FishNetDemoPlayerController : NetworkBehaviour
    {
        /// <summary>
        /// The movement speed, in units per second.
        /// </summary>
        [SerializeField]
        [Tooltip("Movement speed in units per second.")]
        private float _speed = 4f;
        /// <summary>
        /// The colour the locally owned player is drawn in, so it stands out from the remote players.
        /// </summary>
        [SerializeField]
        [Tooltip("Colour of your own player, so it stands out from the others.")]
        private Color _localColor = new(0.2f, 0.6f, 1f);

        /// <summary>
        /// Enables movement and recolours the player when this client owns it.
        /// </summary>
        public override void OnStartClient()
        {
            base.OnStartClient();

            enabled = IsOwner;

            if (IsOwner && TryGetComponent(out Renderer playerRenderer))
                playerRenderer.material.color = _localColor;
        }

        /// <summary>
        /// Disables movement until ownership is known.
        /// </summary>
        private void Awake()
        {
            enabled = false;
        }

        /// <summary>
        /// Reads the movement keys and moves the player on the ground plane.
        /// </summary>
        private void Update()
        {
            Vector3 direction = ReadDirection();
            if (direction == Vector3.zero)
                return;

            transform.position += direction.normalized * (_speed * Time.deltaTime);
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
