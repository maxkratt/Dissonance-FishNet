using FishNet.Connection;
using NUnit.Framework;

namespace Dissonance.Integrations.FishNet.Tests
{
    /// <summary>
    /// Checks the size and rate limits on what a client sends.
    /// </summary>
    public class FishNetVoiceLimiterTests
    {
        /// <summary>
        /// The first client.
        /// </summary>
        private readonly FishNetPeer _firstPeer = new(new NetworkConnection());
        /// <summary>
        /// The second client.
        /// </summary>
        private readonly FishNetPeer _secondPeer = new(new NetworkConnection());

        /// <summary>
        /// Packets past the rate are refused, and only the first refusal is reported.
        /// </summary>
        [Test]
        public void PacketsPastRate_AreRefusedAndReportedOnce()
        {
            FishNetVoiceLimiter limiter = new();

            Assert.IsTrue(limiter.TryAccept(_firstPeer, packetBytes: 100, maximumPacketsPerSecond: 2, currentTime: 10d, out _));
            Assert.IsTrue(limiter.TryAccept(_firstPeer, packetBytes: 100, maximumPacketsPerSecond: 2, currentTime: 10.1d, out _));
            Assert.IsFalse(limiter.TryAccept(_firstPeer, packetBytes: 100, maximumPacketsPerSecond: 2, currentTime: 10.2d, out bool isFirstRefusal));
            Assert.IsTrue(isFirstRefusal);
            Assert.IsFalse(limiter.TryAccept(_firstPeer, packetBytes: 100, maximumPacketsPerSecond: 2, currentTime: 10.3d, out isFirstRefusal));
            Assert.IsFalse(isFirstRefusal);
        }

        /// <summary>
        /// A client that was refused is accepted again in the next window.
        /// </summary>
        [Test]
        public void NextWindow_AcceptsAgain()
        {
            FishNetVoiceLimiter limiter = new();

            Assert.IsTrue(limiter.TryAccept(_firstPeer, packetBytes: 100, maximumPacketsPerSecond: 1, currentTime: 10d, out _));
            Assert.IsFalse(limiter.TryAccept(_firstPeer, packetBytes: 100, maximumPacketsPerSecond: 1, currentTime: 10.5d, out _));
            Assert.IsTrue(limiter.TryAccept(_firstPeer, packetBytes: 100, maximumPacketsPerSecond: 1, currentTime: 11d, out _));
        }

        /// <summary>
        /// One client reaching its limit does not affect another.
        /// </summary>
        [Test]
        public void Clients_AreCountedApart()
        {
            FishNetVoiceLimiter limiter = new();

            Assert.IsTrue(limiter.TryAccept(_firstPeer, packetBytes: 100, maximumPacketsPerSecond: 1, currentTime: 10d, out _));
            Assert.IsFalse(limiter.TryAccept(_firstPeer, packetBytes: 100, maximumPacketsPerSecond: 1, currentTime: 10d, out _));
            Assert.IsTrue(limiter.TryAccept(_secondPeer, packetBytes: 100, maximumPacketsPerSecond: 1, currentTime: 10d, out _));
        }

        /// <summary>
        /// A packet larger than Dissonance can write is refused even with no rate limit.
        /// </summary>
        [Test]
        public void OversizedPacket_IsRefused()
        {
            FishNetVoiceLimiter limiter = new();

            Assert.IsTrue(limiter.TryAccept(_firstPeer, FishNetVoiceLimiter.MaximumPacketBytes, FishNetVoiceLimiter.UnsetLimit, currentTime: 10d, out _));
            Assert.IsFalse(limiter.TryAccept(_firstPeer, FishNetVoiceLimiter.MaximumPacketBytes + 1, FishNetVoiceLimiter.UnsetLimit, currentTime: 10d, out _));
        }

        /// <summary>
        /// A client that left starts a fresh window and is reported again if it is refused.
        /// </summary>
        [Test]
        public void RemovedClient_StartsAgain()
        {
            FishNetVoiceLimiter limiter = new();

            Assert.IsTrue(limiter.TryAccept(_firstPeer, packetBytes: 100, maximumPacketsPerSecond: 1, currentTime: 10d, out _));
            Assert.IsFalse(limiter.TryAccept(_firstPeer, packetBytes: 100, maximumPacketsPerSecond: 1, currentTime: 10d, out _));

            limiter.Remove(_firstPeer);

            Assert.IsTrue(limiter.TryAccept(_firstPeer, packetBytes: 100, maximumPacketsPerSecond: 1, currentTime: 10d, out _));
            Assert.IsFalse(limiter.TryAccept(_firstPeer, packetBytes: 100, maximumPacketsPerSecond: 1, currentTime: 10d, out bool isFirstRefusal));
            Assert.IsTrue(isFirstRefusal);
        }
    }
}
