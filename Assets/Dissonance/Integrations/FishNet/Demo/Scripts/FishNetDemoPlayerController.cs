using FishNet.Object;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dissonance.Integrations.FishNet.Demo
{
    /// <summary>
    /// Moves a player with WASD or the arrow keys on the client that owns it.
    /// It can fall off the floor, and is put back once it has fallen too far.
    /// </summary>
    /// <remarks>
    /// The object's NetworkTransform replicates the motion to other peers.
    /// The ground is found by a ray cast down from the object's origin, which starts inside the object's own collider and so ignores it.
    /// Dissonance's room triggers detect that collider.
    /// </remarks>
    [HelpURL("https://github.com/maxkratt/Dissonance-FishNet#demos")]
    public class FishNetDemoPlayerController : NetworkBehaviour
    {
        /// <summary>
        /// How fast the object moves for the client driving it, in metres per second.
        /// </summary>
        [SerializeField]
        [Tooltip("How fast the object moves for the client driving it, in metres per second.")]
        private float _moveSpeed = 6f;
        /// <summary>
        /// How far the object's origin stands above the ground, in metres.
        /// </summary>
        [SerializeField]
        [Tooltip("How far the object's origin stands above the ground, in metres.")]
        private float _groundOffset = 1f;
        /// <summary>
        /// The height below which the object is put back at <see cref="_respawnPosition"/>, in metres.
        /// </summary>
        [SerializeField]
        [Tooltip("The height below which the object is put back at the respawn position, in metres.")]
        private float _respawnHeight = -20f;
        /// <summary>
        /// Where the object is put back after falling below <see cref="_respawnHeight"/>, a little above the ground so it drops onto it.
        /// </summary>
        [SerializeField]
        [Tooltip("Where the object is put back after falling too far, a little above the ground.")]
        private Vector3 _respawnPosition = new(0f, 3f, 0f);
        /// <summary>
        /// How fast the object is falling, in metres per second, positive downwards.
        /// </summary>
        private float _fallSpeed;

        /// <summary>
        /// Moves the object only on the client that owns it.
        /// </summary>
        public override void OnStartClient()
        {
            base.OnStartClient();

            _fallSpeed = 0f;
            enabled = IsOwner;
        }

        /// <summary>
        /// Stops moving the object once it leaves this client.
        /// </summary>
        public override void OnStopClient()
        {
            base.OnStopClient();

            enabled = false;
        }

        /// <summary>
        /// Keeps the object still until its owner is known.
        /// </summary>
        private void Awake() => enabled = false;

        /// <summary>
        /// Moves the object on the client that owns it.
        /// </summary>
        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Vector3 position = transform.position;
            float deltaTime = Time.deltaTime;

            if (keyboard is not null && !FishNetDemoInput.IsTyping())
            {
                float rightInput = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
                float forwardInput = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
                position += new Vector3(rightInput, 0f, forwardInput).normalized * (_moveSpeed * deltaTime);
            }

            _fallSpeed -= UnityEngine.Physics.gravity.y * deltaTime;
            float fallDistance = _fallSpeed * deltaTime;

            // The ray reaches as far as this frame's fall, so a fast fall lands on the ground instead of passing through it.
            if (UnityEngine.Physics.Raycast(position, Vector3.down, out RaycastHit raycastHit, _groundOffset + fallDistance, UnityEngine.Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                position.y = raycastHit.point.y + _groundOffset;
                _fallSpeed = 0f;
            }
            else
                position.y -= fallDistance;

            if (position.y < _respawnHeight)
            {
                position = _respawnPosition;
                _fallSpeed = 0f;
            }

            transform.position = position;
        }
    }
}
