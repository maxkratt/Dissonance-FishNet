using System.Collections.Generic;
using FishNet.Connection;
using NUnit.Framework;

namespace Dissonance.Integrations.FishNet.Tests
{
    /// <summary>
    /// Checks that peers are compared by the connection object alone.
    /// </summary>
    public class FishNetPeerTests
    {
        /// <summary>
        /// Two peers of one connection are equal and hash alike.
        /// </summary>
        [Test]
        public void SameConnection_IsEqualWithEqualHash()
        {
            NetworkConnection networkConnection = new();
            FishNetPeer firstPeer = new(networkConnection);
            FishNetPeer secondPeer = new(networkConnection);

            Assert.IsTrue(firstPeer.Equals(secondPeer));
            Assert.IsTrue(firstPeer.Equals((object)secondPeer));
            Assert.AreEqual(firstPeer.GetHashCode(), secondPeer.GetHashCode());
        }

        /// <summary>
        /// Peers of two connections are not equal, even when FishNet would call the connections equal.
        /// </summary>
        [Test]
        public void DifferentConnection_IsNotEqual()
        {
            FishNetPeer firstPeer = new(new NetworkConnection());
            FishNetPeer secondPeer = new(new NetworkConnection());

            Assert.IsFalse(firstPeer.Equals(secondPeer));
        }

        /// <summary>
        /// A peer is never equal to something that is not a peer.
        /// </summary>
        [Test]
        public void NonPeerObject_IsNotEqual()
        {
            FishNetPeer fishNetPeer = new(new NetworkConnection());

            Assert.IsFalse(fishNetPeer.Equals(new object()));
            Assert.IsFalse(fishNetPeer.Equals(null));
        }

        /// <summary>
        /// A dictionary keyed by peer finds an entry through another peer of the same connection.
        /// </summary>
        [Test]
        public void EqualPeer_FindsDictionaryEntry()
        {
            NetworkConnection networkConnection = new();
            Dictionary<FishNetPeer, string> namesByPeer = new() { [new(networkConnection)] = "first" };

            Assert.IsTrue(namesByPeer.TryGetValue(new(networkConnection), out string playerName));
            Assert.AreEqual("first", playerName);
        }
    }
}
