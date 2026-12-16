using FishNet.Connection;
using NUnit.Framework;

namespace Dissonance.Integrations.FishNet.Tests
{
    /// <summary>
    /// Checks which client holds each player name.
    /// </summary>
    public class FishNetVoiceNamesTests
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
        /// A client holds no name until it joins and after it leaves.
        /// </summary>
        [Test]
        public void Name_IsHeldFromJoinToLeave()
        {
            FishNetVoiceNames names = new();
            Assert.IsNull(names.GetOrNull(_firstPeer));

            Assert.IsTrue(names.TryAdd(_firstPeer, "first"));
            Assert.AreEqual("first", names.GetOrNull(_firstPeer));

            Assert.IsTrue(names.Remove(_firstPeer));
            Assert.IsNull(names.GetOrNull(_firstPeer));
            Assert.IsFalse(names.Remove(_firstPeer));
        }

        /// <summary>
        /// A name in use is not given to a second client, and its holder keeps it.
        /// </summary>
        [Test]
        public void NameInUse_StaysWithHolder()
        {
            FishNetVoiceNames names = new();
            names.TryAdd(_firstPeer, "first");
            names.TryAdd(_secondPeer, "second");

            Assert.IsFalse(names.TryAdd(_secondPeer, "first"));
            Assert.AreEqual("first", names.GetOrNull(_firstPeer));
            Assert.AreEqual("second", names.GetOrNull(_secondPeer));
        }

        /// <summary>
        /// A client is not given a second name, which leaves that name free for another client.
        /// </summary>
        [Test]
        public void SecondName_IsRefused()
        {
            FishNetVoiceNames names = new();
            names.TryAdd(_firstPeer, "first");

            Assert.IsFalse(names.TryAdd(_firstPeer, "other"));
            Assert.IsTrue(names.TryAdd(_secondPeer, "other"));
        }

        /// <summary>
        /// A name moves to a new connection once the old one left it, and the old connection's disconnect does not take it back.
        /// </summary>
        [Test]
        public void ReconnectedName_SurvivesOldDisconnect()
        {
            FishNetVoiceNames names = new();
            names.TryAdd(_firstPeer, "first");

            Assert.IsTrue(names.Remove(_firstPeer, "first"));
            Assert.IsTrue(names.TryAdd(_secondPeer, "first"));
            Assert.IsFalse(names.Remove(_firstPeer));
            Assert.AreEqual("first", names.GetOrNull(_secondPeer));
        }

        /// <summary>
        /// Leaving a name the client was refused does not take the name it holds.
        /// </summary>
        [Test]
        public void LeavingRefusedName_KeepsHeldName()
        {
            FishNetVoiceNames names = new();
            names.TryAdd(_firstPeer, "first");

            Assert.IsFalse(names.Remove(_firstPeer, "other"));
            Assert.AreEqual("first", names.GetOrNull(_firstPeer));
        }
    }
}
