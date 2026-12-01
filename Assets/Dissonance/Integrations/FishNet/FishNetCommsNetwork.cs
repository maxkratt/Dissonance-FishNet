using System;
using System.Runtime.CompilerServices;
using Dissonance.Networking;
using FishNet;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;

namespace Dissonance.Integrations.FishNet
{
    /// <summary>
    /// Dissonance network integration for FishNet. Place this next to a DissonanceComms component.
    /// The voice session follows the FishNet session: it starts as host, client or dedicated server
    /// whenever FishNet does, and stops when FishNet stops.
    /// </summary>
    public class FishNetCommsNetwork
        : BaseCommsNetwork<FishNetServer, FishNetClient, FishNetPeer, Unit, Unit>
    {
        [SerializeField, Tooltip("NetworkManager to run voice over. Leave empty to use InstanceFinder.NetworkManager.")]
        private NetworkManager _networkManager;

        public NetworkManager NetworkManager => _networkManager != null ? _networkManager : InstanceFinder.NetworkManager;

        // On a host the local client and server exchange packets directly, bypassing FishNet.
        internal FishNetServer LocalServer => Server;
        internal FishNetClient LocalClient => Client;

        protected override FishNetServer CreateServer(Unit connectionParameters) => new FishNetServer(this, NetworkManager);

        protected override FishNetClient CreateClient(Unit connectionParameters) => new FishNetClient(this, NetworkManager);

        protected override void Update()
        {
            if (IsInitialized)
            {
                var desired = GetDesiredMode();
                if (desired != Mode)
                {
                    switch (desired)
                    {
                        case NetworkMode.Host:
                            RunAsHost(Unit.None, Unit.None);
                            break;
                        case NetworkMode.Client:
                            RunAsClient(Unit.None);
                            break;
                        case NetworkMode.DedicatedServer:
                            RunAsDedicatedServer(Unit.None);
                            break;
                        default:
                            Stop();
                            break;
                    }
                }
            }

            base.Update();
        }

        private NetworkMode GetDesiredMode()
        {
            var nm = NetworkManager;
            if (nm == null)
                return NetworkMode.None;

            // IsClientStarted is only true once the client is authenticated, which our broadcasts require.
            var server = nm.IsServerStarted;
            var client = nm.IsClientStarted;

            // A host's local client is still connecting: wait, rather than starting a dedicated server and restarting it as host a moment later.
            if (server && !client && nm.TransportManager.Transport.GetConnectionState(false) != LocalConnectionState.Stopped)
                return Mode;

            if (server && client)
                return NetworkMode.Host;
            if (server)
                return NetworkMode.DedicatedServer;
            if (client)
                return NetworkMode.Client;
            return NetworkMode.None;
        }
    }

    /// <summary>
    /// A FishNet connection as seen by Dissonance.
    /// Compared by reference: FishNet's own equality uses ClientId, which is reset to -1 when the client disconnects.
    /// </summary>
    public readonly struct FishNetPeer : IEquatable<FishNetPeer>
    {
        public readonly NetworkConnection Connection;

        public FishNetPeer(NetworkConnection connection) => Connection = connection;

        public bool Equals(FishNetPeer other) => ReferenceEquals(Connection, other.Connection);

        public override bool Equals(object obj) => obj is FishNetPeer other && Equals(other);

        public override int GetHashCode() => RuntimeHelpers.GetHashCode(Connection);

        public override string ToString() => Connection == null ? "null" : Connection.ToString();
    }

    /// <summary>
    /// Carries a raw Dissonance packet in either direction.
    /// </summary>
    public struct DissonanceBroadcast : IBroadcast
    {
        public ArraySegment<byte> Data;
    }
}
