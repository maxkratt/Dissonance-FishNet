using System.Collections.Generic;

namespace Dissonance.Integrations.FishNet
{
    /// <summary>
    /// Limits the size and rate of the Dissonance packets each client sends the server.
    /// </summary>
    /// <remarks>The rate is counted over one-second windows, per client.</remarks>
    internal sealed class FishNetVoiceLimiter
    {
        /// <summary>
        /// The current window of each client.
        /// </summary>
        private readonly Dictionary<FishNetPeer, Window> _windows = new();

        /// <summary>
        /// The largest packet accepted, in bytes.
        /// </summary>
        /// <remarks>Dissonance writes every packet into a buffer of this size.</remarks>
        public const int MaximumPacketBytes = 1024;
        /// <summary>
        /// The value that leaves the packet rate unlimited.
        /// </summary>
        public const int UnsetLimit = 0;

        /// <summary>
        /// Counts a packet and decides whether the server should read it.
        /// </summary>
        /// <param name="fishNetPeer">The client that sent the packet.</param>
        /// <param name="packetBytes">The size of the packet in bytes.</param>
        /// <param name="maximumPacketsPerSecond">The most packets to accept in a second, or <see cref="UnsetLimit"/> for no limit.</param>
        /// <param name="currentTime">The current time in seconds.</param>
        /// <param name="isFirstRefusal">True when this is the first packet refused from the client.</param>
        /// <returns>True when the packet is within the limits.</returns>
        public bool TryAccept(FishNetPeer fishNetPeer, int packetBytes, int maximumPacketsPerSecond, double currentTime, out bool isFirstRefusal)
        {
            if (!_windows.TryGetValue(fishNetPeer, out Window window))
                window.StartTime = currentTime;

            if (currentTime - window.StartTime >= 1d)
            {
                window.StartTime = currentTime;
                window.PacketCount = 0;
            }

            bool isWithinRate = maximumPacketsPerSecond <= UnsetLimit || window.PacketCount < maximumPacketsPerSecond;
            bool isAccepted = isWithinRate && packetBytes <= MaximumPacketBytes;

            if (isAccepted)
                window.PacketCount++;

            isFirstRefusal = !isAccepted && !window.IsRefusalReported;
            window.IsRefusalReported |= !isAccepted;
            _windows[fishNetPeer] = window;

            return isAccepted;
        }

        /// <summary>
        /// Forgets a client that has left.
        /// </summary>
        /// <param name="fishNetPeer">The client that left.</param>
        public void Remove(FishNetPeer fishNetPeer) => _windows.Remove(fishNetPeer);

        /// <summary>
        /// Forgets every client, as the voice session they belong to has stopped.
        /// </summary>
        public void Clear() => _windows.Clear();

        /// <summary>
        /// The packets one client has sent in its current window.
        /// </summary>
        private struct Window
        {
            /// <summary>
            /// When the window started, in seconds.
            /// </summary>
            public double StartTime;
            /// <summary>
            /// The packets accepted since the window started.
            /// </summary>
            public int PacketCount;
            /// <summary>
            /// True once a packet from this client has been refused.
            /// </summary>
            public bool IsRefusalReported;
        }
    }
}
