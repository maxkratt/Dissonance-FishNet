using System;
using System.Buffers;
using System.Collections.Generic;
using Dissonance.Networking;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Client;
using FishNet.Managing.Server;
using FishNet.Transporting;

namespace Dissonance.Integrations.FishNet
{
    public class FishNetServer
        : BaseServer<FishNetServer, FishNetClient, FishNetPeer>
    {
        private readonly FishNetCommsNetwork _network;
        private readonly ServerManager _serverManager;
        private readonly ClientManager _clientManager;

        // Packets and disconnects are queued in arrival order and handed to Dissonance in ReadMessages, so they run
        // inside Dissonance's update (and its error handling). A default Data segment marks a disconnect.
        private readonly Queue<(FishNetPeer Peer, ArraySegment<byte> Data)> _received = new Queue<(FishNetPeer, ArraySegment<byte>)>();

        public FishNetServer(FishNetCommsNetwork network, NetworkManager networkManager)
        {
            _network = network;
            _serverManager = networkManager.ServerManager;
            _clientManager = networkManager.ClientManager;
        }

        public override void Connect()
        {
            _serverManager.RegisterBroadcast<DissonanceBroadcast>(OnBroadcast);
            _serverManager.OnRemoteConnectionState += OnRemoteConnectionState;

            base.Connect();
        }

        public override void Disconnect()
        {
            _serverManager.UnregisterBroadcast<DissonanceBroadcast>(OnBroadcast);
            _serverManager.OnRemoteConnectionState -= OnRemoteConnectionState;

            while (_received.Count > 0)
                Return(_received.Dequeue().Data);

            base.Disconnect();
        }

        private void OnBroadcast(NetworkConnection conn, DissonanceBroadcast msg, Channel channel) => Receive(new FishNetPeer(conn), msg.Data);

        /// <summary>
        /// Queue a packet for Dissonance. The data is copied, since FishNet (and the host loopback) reuse their buffers.
        /// </summary>
        internal void Receive(FishNetPeer peer, ArraySegment<byte> data)
        {
            if (data.Count == 0)
                return;

            var buffer = ArrayPool<byte>.Shared.Rent(data.Count);
            Buffer.BlockCopy(data.Array, data.Offset, buffer, 0, data.Count);
            _received.Enqueue((peer, new ArraySegment<byte>(buffer, 0, data.Count)));
        }

        private void OnRemoteConnectionState(NetworkConnection conn, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState == RemoteConnectionState.Stopped)
                _received.Enqueue((new FishNetPeer(conn), default));
        }

        protected override void ReadMessages()
        {
            while (_received.Count > 0)
            {
                var (peer, data) = _received.Dequeue();
                if (data.Array == null)
                {
                    ClientDisconnected(peer);
                    continue;
                }

                try
                {
                    NetworkReceivedPacket(peer, data);
                }
                finally
                {
                    Return(data);
                }
            }
        }

        protected override void SendReliable(FishNetPeer connection, ArraySegment<byte> packet) => Send(connection, packet, Channel.Reliable);

        protected override void SendUnreliable(FishNetPeer connection, ArraySegment<byte> packet) => Send(connection, packet, Channel.Unreliable);

        private void Send(FishNetPeer peer, ArraySegment<byte> packet, Channel channel)
        {
            if (!peer.Connection.IsActive)
                return;

            // On a host FishNet uses the same connection object for the local client on both sides.
            if (ReferenceEquals(peer.Connection, _clientManager.Connection))
            {
                _network.LocalClient?.Receive(packet);
                return;
            }

            _serverManager.Broadcast(peer.Connection, new DissonanceBroadcast { Data = packet }, true, channel);
        }

        private static void Return(ArraySegment<byte> data)
        {
            if (data.Array != null)
                ArrayPool<byte>.Shared.Return(data.Array);
        }
    }
}
