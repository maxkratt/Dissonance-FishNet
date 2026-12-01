using System;
using System.Buffers;
using System.Collections.Generic;
using Dissonance.Networking;
using FishNet.Managing;
using FishNet.Managing.Client;
using FishNet.Transporting;

namespace Dissonance.Integrations.FishNet
{
    public class FishNetClient
        : BaseClient<FishNetServer, FishNetClient, FishNetPeer>
    {
        private readonly FishNetCommsNetwork _network;
        private readonly ClientManager _clientManager;

        // See FishNetServer: packets are copied and handed to Dissonance during its own update.
        private readonly Queue<ArraySegment<byte>> _received = new Queue<ArraySegment<byte>>();

        public FishNetClient(FishNetCommsNetwork network, NetworkManager networkManager)
            : base(network)
        {
            _network = network;
            _clientManager = networkManager.ClientManager;
        }

        public override void Connect()
        {
            _clientManager.RegisterBroadcast<DissonanceBroadcast>(OnBroadcast);
            Connected();
        }

        public override void Disconnect()
        {
            _clientManager.UnregisterBroadcast<DissonanceBroadcast>(OnBroadcast);

            while (_received.Count > 0)
                ArrayPool<byte>.Shared.Return(_received.Dequeue().Array);

            base.Disconnect();
        }

        private void OnBroadcast(DissonanceBroadcast msg, Channel channel) => Receive(msg.Data);

        /// <summary>
        /// Queue a packet for Dissonance. The data is copied, since FishNet (and the host loopback) reuse their buffers.
        /// </summary>
        internal void Receive(ArraySegment<byte> data)
        {
            if (data.Count == 0)
                return;

            var buffer = ArrayPool<byte>.Shared.Rent(data.Count);
            Buffer.BlockCopy(data.Array, data.Offset, buffer, 0, data.Count);
            _received.Enqueue(new ArraySegment<byte>(buffer, 0, data.Count));
        }

        protected override void ReadMessages()
        {
            while (_received.Count > 0)
            {
                var data = _received.Dequeue();
                try
                {
                    NetworkReceivedPacket(data);
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(data.Array);
                }
            }
        }

        protected override void SendReliable(ArraySegment<byte> packet) => Send(packet, Channel.Reliable);

        protected override void SendUnreliable(ArraySegment<byte> packet) => Send(packet, Channel.Unreliable);

        private void Send(ArraySegment<byte> packet, Channel channel)
        {
            // On a host, hand the packet straight to the local server. FishNet uses the same connection object for the
            // local client on the server side, so the server sees the same peer it would for a broadcast.
            var server = _network.LocalServer;
            if (server != null)
            {
                server.Receive(new FishNetPeer(_clientManager.Connection), packet);
                return;
            }

            _clientManager.Broadcast(new DissonanceBroadcast { Data = packet }, channel);
        }
    }
}
