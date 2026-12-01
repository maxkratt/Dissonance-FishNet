using System;
using System.Runtime.CompilerServices;
using FishNet.Connection;

namespace Dissonance.Integrations.FishNet
{
    /// <summary>
    /// A FishNet connection as seen by Dissonance.
    /// </summary>
    /// <remarks>
    /// Peers compare by reference, because FishNet's own equality uses <see cref="NetworkConnection.ClientId"/>, which is reset
    /// when the client disconnects, so a disconnecting peer would no longer match the peer Dissonance registered.
    /// </remarks>
    public readonly struct FishNetPeer : IEquatable<FishNetPeer>
    {
        /// <summary>
        /// The FishNet connection this peer wraps.
        /// </summary>
        public readonly NetworkConnection Connection;

        /// <summary>
        /// Creates a peer for <paramref name="connection"/>.
        /// </summary>
        /// <param name="connection">The FishNet connection to wrap.</param>
        public FishNetPeer(NetworkConnection connection) => Connection = connection;

        /// <inheritdoc/>
        public bool Equals(FishNetPeer other) => ReferenceEquals(Connection, other.Connection);

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is FishNetPeer fishNetPeer && Equals(fishNetPeer);

        /// <inheritdoc/>
        public override int GetHashCode() => RuntimeHelpers.GetHashCode(Connection);

        /// <inheritdoc/>
        public override string ToString() => Connection is null ? "null" : Connection.ToString();
    }
}
