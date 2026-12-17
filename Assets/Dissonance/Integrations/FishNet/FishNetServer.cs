using System;
using System.Buffers;
using System.Collections.Generic;
using Dissonance.Networking;
using Dissonance.Networking.Server.Admin;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Client;
using FishNet.Managing.Server;
using FishNet.Transporting;
using UnityEngine;

namespace Dissonance.Integrations.FishNet
{
    /// <summary>
    /// The Dissonance server half of a FishNet voice session. All voice is relayed through it.
    /// </summary>
    /// <remarks>
    /// Packets and disconnects arrive on FishNet's receive path and are queued in arrival order, then handed to Dissonance
    /// from its own update so they run inside Dissonance's error handling.
    /// </remarks>
    public class FishNetServer
        : BaseServer<FishNetServer, FishNetClient, FishNetPeer>
    {
        /// <summary>
        /// The integration that owns this server, used to reach the local client on a host.
        /// </summary>
        private readonly FishNetCommsNetwork _fishNetCommsNetwork;
        /// <summary>
        /// The FishNet server that carries the broadcasts.
        /// </summary>
        private readonly ServerManager _serverManager;
        /// <summary>
        /// The local FishNet client, whose connection identifies the host's own peer.
        /// </summary>
        private readonly ClientManager _clientManager;
        /// <summary>
        /// Received packets and disconnects waiting for Dissonance, in arrival order.
        /// </summary>
        /// <remarks>
        /// Each packet's array is rented from <see cref="ArrayPool{T0}.Shared"/> and is returned once Dissonance has read it, or
        /// on <see cref="Disconnect"/>. A disconnect carries no array.
        /// </remarks>
        private readonly Queue<ReceivedPacket> _receivedPackets = new();
        /// <summary>
        /// The limits on what each client sends this server.
        /// </summary>
        private readonly FishNetVoiceLimiter _limiter = new();

        /// <summary>
        /// Creates a server that runs over <paramref name="networkManager"/>.
        /// </summary>
        /// <param name="fishNetCommsNetwork">The integration that owns this server.</param>
        /// <param name="networkManager">The FishNet manager to send and receive through.</param>
        public FishNetServer(FishNetCommsNetwork fishNetCommsNetwork, NetworkManager networkManager)
        {
            _fishNetCommsNetwork = fishNetCommsNetwork;
            _serverManager = networkManager.ServerManager;
            _clientManager = networkManager.ClientManager;
        }

        /// <inheritdoc/>
        public override void Connect()
        {
            _serverManager.RegisterBroadcast<DissonanceBroadcast>(OnBroadcast);
            _serverManager.OnRemoteConnectionState += OnRemoteConnectionState;
            ServerAdmin.ClientLeft += OnClientLeft;

            base.Connect();

            AnnounceSession();
        }

        /// <inheritdoc/>
        public override void Disconnect()
        {
            _serverManager.UnregisterBroadcast<DissonanceBroadcast>(OnBroadcast);
            _serverManager.OnRemoteConnectionState -= OnRemoteConnectionState;
            ServerAdmin.ClientLeft -= OnClientLeft;
            _fishNetCommsNetwork.ClearPlayerNames();
            _limiter.Clear();

            while (_receivedPackets.Count > 0)
                Return(_receivedPackets.Dequeue().Data);

            base.Disconnect();
        }

        /// <summary>
        /// Queues a copy of <paramref name="data"/> from <paramref name="fishNetPeer"/> for Dissonance.
        /// </summary>
        /// <remarks>
        /// The data is copied because FishNet, and the host loopback, reuse their buffers once this returns.
        /// </remarks>
        /// <param name="fishNetPeer">The peer the packet came from.</param>
        /// <param name="data">The packet.</param>
        internal void Receive(FishNetPeer fishNetPeer, ArraySegment<byte> data)
        {
            if (data.Count == 0)
                return;

            byte[] buffer = ArrayPool<byte>.Shared.Rent(data.Count);
            Buffer.BlockCopy(data.Array, data.Offset, buffer, 0, data.Count);
            _receivedPackets.Enqueue(new(fishNetPeer, new(buffer, 0, data.Count)));
        }

        /// <inheritdoc/>
        /// <remarks>
        /// The name is recorded against the connection the packet arrived on.
        /// </remarks>
        protected override void AddClient(ClientInfo<FishNetPeer> client)
        {
            base.AddClient(client);

            _fishNetCommsNetwork.AddPlayerName(client.Connection, client.PlayerName);
        }

        /// <inheritdoc/>
        protected override void ReadMessages()
        {
            while (_receivedPackets.Count > 0)
            {
                ReceivedPacket receivedPacket = _receivedPackets.Dequeue();
                if (receivedPacket.IsDisconnect)
                {
                    ClientDisconnected(receivedPacket.Peer);
                    _fishNetCommsNetwork.RemovePlayerName(receivedPacket.Peer);

                    continue;
                }

                try
                {
                    NetworkReceivedPacket(receivedPacket.Peer, receivedPacket.Data);
                }
                finally
                {
                    Return(receivedPacket.Data);
                }
            }
        }

        /// <inheritdoc/>
        protected override void SendReliable(FishNetPeer connection, ArraySegment<byte> packet) => Send(connection, packet, Channel.Reliable);

        /// <inheritdoc/>
        protected override void SendUnreliable(FishNetPeer connection, ArraySegment<byte> packet) => Send(connection, packet, Channel.Unreliable);

        /// <summary>
        /// Handles a <see cref="DissonanceBroadcast"/> from a client.
        /// </summary>
        /// <param name="networkConnection">The client that sent it.</param>
        /// <param name="dissonanceBroadcast">The received broadcast.</param>
        /// <param name="channel">The channel it arrived on.</param>
        /// <remarks>A packet past the client's limits is dropped before it is copied.</remarks>
        private void OnBroadcast(NetworkConnection networkConnection, DissonanceBroadcast dissonanceBroadcast, Channel channel)
        {
            FishNetPeer fishNetPeer = new(networkConnection);

            if (IsWithinLimits(fishNetPeer, dissonanceBroadcast.Data.Count))
                Receive(fishNetPeer, dissonanceBroadcast.Data);
        }

        /// <summary>
        /// Counts a client's packet against its limits, and logs the first one refused.
        /// </summary>
        /// <param name="fishNetPeer">The client that sent the packet.</param>
        /// <param name="packetBytes">The size of the packet in bytes.</param>
        /// <returns>True when the packet is within the limits.</returns>
        private bool IsWithinLimits(FishNetPeer fishNetPeer, int packetBytes)
        {
            int maximumPacketsPerSecond = _fishNetCommsNetwork.MaximumPacketsPerSecond;

            if (_limiter.TryAccept(fishNetPeer, packetBytes, maximumPacketsPerSecond, Time.realtimeSinceStartupAsDouble, out bool isFirstRefusal))
                return true;

            if (isFirstRefusal)
                Debug.LogWarning($"[{nameof(FishNetServer)}] dropped a voice packet of [{packetBytes}] bytes from client [{fishNetPeer}]. The limits are [{FishNetVoiceLimiter.MaximumPacketBytes}] bytes and [{maximumPacketsPerSecond}] packets a second. Later drops from this client are not logged.");

            return false;
        }

        /// <summary>
        /// Tells every authenticated remote client that this server's voice session has started.
        /// </summary>
        /// <remarks>
        /// A client still joined to an earlier session of this server restarts its voice client and joins this one.
        /// The host's own client starts with this server, so it is left out.
        /// </remarks>
        private void AnnounceSession()
        {
            NetworkConnection localClientConnection = _clientManager.Connection;

            foreach (NetworkConnection networkConnection in _serverManager.Clients.Values)
            {
                if (networkConnection.IsAuthenticated && !ReferenceEquals(networkConnection, localClientConnection))
                    _serverManager.Broadcast(networkConnection, new DissonanceSessionStartedBroadcast(), requireAuthenticated: true, Channel.Reliable);
            }
        }

        /// <summary>
        /// Takes the name from a client that Dissonance dropped from the voice session.
        /// </summary>
        /// <remarks>
        /// Dissonance drops the holder of a name before it lets another connection join with it, so a player who reconnects
        /// gets their name back even while the old connection has not timed out.
        /// </remarks>
        /// <param name="serverClientState">The client that left.</param>
        private void OnClientLeft(IServerClientState serverClientState)
        {
            if (serverClientState is IServerClientState<FishNetPeer> { Peer: ClientInfo<FishNetPeer> client })
                _fishNetCommsNetwork.RemovePlayerName(client.Connection, client.PlayerName);
        }

        /// <summary>
        /// Queues a disconnect for Dissonance when a remote client stops, and forgets its packet limits.
        /// </summary>
        /// <param name="networkConnection">The client whose state changed.</param>
        /// <param name="remoteConnectionStateArgs">The client's new state.</param>
        private void OnRemoteConnectionState(NetworkConnection networkConnection, RemoteConnectionStateArgs remoteConnectionStateArgs)
        {
            if (remoteConnectionStateArgs.ConnectionState is not RemoteConnectionState.Stopped)
                return;

            FishNetPeer fishNetPeer = new(networkConnection);
            _receivedPackets.Enqueue(new(fishNetPeer, data: default));
            _limiter.Remove(fishNetPeer);
        }

        /// <summary>
        /// Sends <paramref name="packet"/> to <paramref name="fishNetPeer"/>.
        /// </summary>
        /// <remarks>
        /// On a host FishNet uses the same connection object for the local client on both sides, so a packet for that peer
        /// goes straight to the local client.
        /// </remarks>
        /// <param name="fishNetPeer">The client to send to.</param>
        /// <param name="packet">The packet to send.</param>
        /// <param name="channel">The FishNet channel to send it on.</param>
        private void Send(FishNetPeer fishNetPeer, ArraySegment<byte> packet, Channel channel)
        {
            // Dissonance sends its goodbyes while disconnecting, which can be after FishNet has already stopped the server.
            NetworkConnection networkConnection = fishNetPeer.Connection;
            if (!_serverManager.Started || !networkConnection.IsActive)
                return;

            if (ReferenceEquals(networkConnection, _clientManager.Connection))
            {
                _fishNetCommsNetwork.LocalClient?.Receive(packet);

                return;
            }

            _serverManager.Broadcast(networkConnection, new DissonanceBroadcast { Data = packet }, requireAuthenticated: true, channel);
        }

        /// <summary>
        /// Returns the rented array behind <paramref name="data"/> to <see cref="ArrayPool{T0}.Shared"/>, if it has one.
        /// </summary>
        /// <param name="data">The packet whose array to return.</param>
        private static void Return(ArraySegment<byte> data)
        {
            if (data.Array != null)
                ArrayPool<byte>.Shared.Return(data.Array);
        }

        /// <summary>
        /// A packet or disconnect from a client, waiting for Dissonance.
        /// </summary>
        private readonly struct ReceivedPacket
        {
            /// <summary>
            /// The client the packet came from, or that disconnected.
            /// </summary>
            public readonly FishNetPeer Peer;
            /// <summary>
            /// The packet, or a default segment with no array for a disconnect.
            /// </summary>
            public readonly ArraySegment<byte> Data;
            /// <summary>
            /// The entry is a disconnect rather than a packet.
            /// </summary>
            public bool IsDisconnect => Data.Array is null;

            /// <summary>
            /// Creates an entry for a packet, or for a disconnect when <paramref name="data"/> has no array.
            /// </summary>
            /// <param name="peer">The client the packet came from, or that disconnected.</param>
            /// <param name="data">The packet, or <see langword="default"/> for a disconnect.</param>
            public ReceivedPacket(FishNetPeer peer, ArraySegment<byte> data)
            {
                Peer = peer;
                Data = data;
            }
        }
    }
}
