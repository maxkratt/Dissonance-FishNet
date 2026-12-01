using System;
using FishNet.Broadcast;

namespace Dissonance.Integrations.FishNet
{
    /// <summary>
    /// The FishNet broadcast that carries a raw Dissonance packet in either direction.
    /// </summary>
    /// <remarks>
    /// On receipt <see cref="Data"/> points into FishNet's read buffer, which is reused once the handler returns, so receivers
    /// copy it before queueing it for Dissonance.
    /// </remarks>
    public struct DissonanceBroadcast : IBroadcast
    {
        /// <summary>
        /// The Dissonance packet.
        /// </summary>
        public ArraySegment<byte> Data;
    }
}
