using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace Dissonance.Integrations.FishNet
{
    /// <summary>
    /// Add to your player prefab (next to its NetworkObject) to give Dissonance the player's position for
    /// positional audio and proximity chat. The owner syncs its Dissonance player name to everyone else.
    /// </summary>
    public class FishNetPlayer : NetworkBehaviour, IDissonancePlayer
    {
        private readonly SyncVar<string> _dissonanceId = new SyncVar<string>();

        private DissonanceComms _comms;

        // Dissonance looks trackers up by PlayerId, so this must still hold the old id while we stop tracking.
        private string _trackedId;

        public string PlayerId => _trackedId;
        public Vector3 Position => transform.position;
        public Quaternion Rotation => transform.rotation;
        public NetworkPlayerType Type
        {
            get
            {
                if (_comms == null || string.IsNullOrEmpty(_trackedId))
                    return NetworkPlayerType.Unknown;
                return _trackedId == _comms.LocalPlayerName ? NetworkPlayerType.Local : NetworkPlayerType.Remote;
            }
        }
        public bool IsTracking { get; private set; }

        private void Awake()
        {
            _dissonanceId.OnChange += OnDissonanceIdChanged;
        }

        public override void OnStartClient()
        {
            _comms = FindAnyObjectByType<DissonanceComms>();
            if (_comms == null)
            {
                Debug.LogError($"{nameof(FishNetPlayer)} could not find a {nameof(DissonanceComms)} in the scene.", this);
                return;
            }

            if (IsOwner)
            {
                _comms.LocalPlayerNameChanged += SendPlayerName;
                // Null until DissonanceComms has started, in which case LocalPlayerNameChanged will fire.
                if (_comms.LocalPlayerName != null)
                    SendPlayerName(_comms.LocalPlayerName);
            }

            // Late joiners already have the synced value, and OnChange may have fired before _comms was set.
            SetTrackedId(_dissonanceId.Value);
        }

        public override void OnStopClient()
        {
            if (_comms != null)
                _comms.LocalPlayerNameChanged -= SendPlayerName;

            SetTrackedId(null);
        }

        private void SendPlayerName(string playerName) => SetPlayerNameServerRpc(playerName);

        [ServerRpc]
        private void SetPlayerNameServerRpc(string playerName) => _dissonanceId.Value = playerName;

        private void OnDissonanceIdChanged(string prev, string next, bool asServer)
        {
            if (!asServer)
                SetTrackedId(next);
        }

        private void SetTrackedId(string id)
        {
            if (_comms == null || id == _trackedId)
                return;

            if (IsTracking)
            {
                _comms.StopTracking(this);
                IsTracking = false;
            }

            _trackedId = id;

            if (!string.IsNullOrEmpty(id))
            {
                _comms.TrackPlayerPosition(this);
                IsTracking = true;
            }
        }
    }
}
