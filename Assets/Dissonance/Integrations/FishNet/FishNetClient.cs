using System;
using System.Buffers;
using System.Collections.Generic;
using Dissonance.Networking;
using Dissonance.Networking.Client;
using FishNet.Managing;
using FishNet.Managing.Client;
using FishNet.Transporting;

namespace Dissonance.Integrations.FishNet
{
    /// <summary>
    /// The Dissonance client half of a FishNet voice session.
    /// </summary>
    /// <remarks>
    /// Packets arrive on FishNet's receive path and are copied into a queue, then handed to Dissonance from its own update so
    /// they run inside Dissonance's error handling.
    /// </remarks>
    public class FishNetClient
        : BaseClient<FishNetServer, FishNetClient, FishNetPeer>
    {
        /// <summary>
        /// The integration that owns this client, used to reach the local server on a host.
        /// </summary>
        private readonly FishNetCommsNetwork _fishNetCommsNetwork;
        /// <summary>
        /// The FishNet client that carries the broadcasts.
        /// </summary>
        private readonly ClientManager _clientManager;
        /// <summary>
        /// Received packets waiting for Dissonance, in arrival order.
        /// </summary>
        /// <remarks>
        /// Each segment's array is rented from <see cref="ArrayPool{T0}.Shared"/> and is returned once Dissonance has read it,
        /// or on <see cref="Disconnect"/>.
        /// </remarks>
        private readonly Queue<ArraySegment<byte>> _receivedPackets = new();
        /// <summary>
        /// True once the server has announced a new voice session, which this client then leaves on its next update.
        /// </summary>
        private bool _isSessionReplaced;

        /// <summary>
        /// Creates a client that runs over <paramref name="networkManager"/>.
        /// </summary>
        /// <param name="fishNetCommsNetwork">The integration that owns this client.</param>
        /// <param name="networkManager">The FishNet manager to send and receive through.</param>
        public FishNetClient(FishNetCommsNetwork fishNetCommsNetwork, NetworkManager networkManager)
            : base(fishNetCommsNetwork)
        {
            _fishNetCommsNetwork = fishNetCommsNetwork;
            _clientManager = networkManager.ClientManager;
        }

        /// <inheritdoc/>
        public override void Connect()
        {
            _clientManager.RegisterBroadcast<DissonanceBroadcast>(OnBroadcast);
            _clientManager.RegisterBroadcast<DissonanceSessionStartedBroadcast>(OnSessionStartedBroadcast);
            Connected();
        }

        /// <inheritdoc/>
        public override void Disconnect()
        {
            _clientManager.UnregisterBroadcast<DissonanceBroadcast>(OnBroadcast);
            _clientManager.UnregisterBroadcast<DissonanceSessionStartedBroadcast>(OnSessionStartedBroadcast);

            while (_receivedPackets.Count > 0)
                ArrayPool<byte>.Shared.Return(_receivedPackets.Dequeue().Array);

            base.Disconnect();
        }

        /// <summary>
        /// Queues a copy of <paramref name="data"/> for Dissonance.
        /// </summary>
        /// <remarks>
        /// The data is copied because FishNet, and the host loopback, reuse their buffers once this returns.
        /// </remarks>
        /// <param name="data">The packet received from the server.</param>
        internal void Receive(ArraySegment<byte> data)
        {
            if (data.Count == 0)
                return;

            byte[] buffer = ArrayPool<byte>.Shared.Rent(data.Count);
            Buffer.BlockCopy(data.Array, data.Offset, buffer, 0, data.Count);
            _receivedPackets.Enqueue(new(buffer, 0, data.Count));
        }

        /// <inheritdoc/>
        /// <remarks>
        /// A client whose server announced a new voice session disconnects here and reports an error, so Dissonance starts a new client that joins that session.
        /// </remarks>
        public override ClientStatus Update()
        {
            if (!_isSessionReplaced)
                return base.Update();

            Disconnect();

            return ClientStatus.Error;
        }

        /// <inheritdoc/>
        protected override void ReadMessages()
        {
            while (_receivedPackets.Count > 0)
            {
                ArraySegment<byte> packet = _receivedPackets.Dequeue();

                try
                {
                    NetworkReceivedPacket(packet);
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(packet.Array);
                }
            }
        }

        /// <inheritdoc/>
        protected override void SendReliable(ArraySegment<byte> packet) => Send(packet, Channel.Reliable);

        /// <inheritdoc/>
        protected override void SendUnreliable(ArraySegment<byte> packet) => Send(packet, Channel.Unreliable);

        /// <summary>
        /// Handles a <see cref="DissonanceBroadcast"/> from the server.
        /// </summary>
        /// <param name="dissonanceBroadcast">The received broadcast.</param>
        /// <param name="channel">The channel it arrived on.</param>
        private void OnBroadcast(DissonanceBroadcast dissonanceBroadcast, Channel channel) => Receive(dissonanceBroadcast.Data);

        /// <summary>
        /// Marks this client to leave on its next update when the server starts a new voice session.
        /// </summary>
        /// <param name="dissonanceSessionStartedBroadcast">The received broadcast.</param>
        /// <param name="channel">The channel it arrived on.</param>
        /// <remarks>A client that joined the new session just before the broadcast arrived rejoins it once, which is harmless.</remarks>
        private void OnSessionStartedBroadcast(DissonanceSessionStartedBroadcast dissonanceSessionStartedBroadcast, Channel channel) => _isSessionReplaced = true;

        /// <summary>
        /// Sends <paramref name="packet"/> to the server.
        /// </summary>
        /// <remarks>
        /// On a host the packet goes straight to the local server. FishNet uses the same connection object for the local
        /// client on the server side, so the server sees the same peer it would for a broadcast.
        /// </remarks>
        /// <param name="packet">The packet to send.</param>
        /// <param name="channel">The FishNet channel to send it on.</param>
        private void Send(ArraySegment<byte> packet, Channel channel)
        {
            FishNetServer localServer = _fishNetCommsNetwork.LocalServer;
            if (localServer != null)
            {
                localServer.Receive(new(_clientManager.Connection), packet);

                return;
            }

            // Dissonance sends its goodbyes while disconnecting, which can be after FishNet has already stopped the client.
            if (_clientManager.Started)
                _clientManager.Broadcast(new DissonanceBroadcast { Data = packet }, channel);
        }
    }
}
