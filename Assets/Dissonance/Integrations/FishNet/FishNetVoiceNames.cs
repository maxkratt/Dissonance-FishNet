using System.Collections.Generic;

namespace Dissonance.Integrations.FishNet
{
    /// <summary>
    /// The player name each client joined the voice session with, kept by the server.
    /// </summary>
    /// <remarks>
    /// A client holds one name and a name belongs to one client. A name in use is only given to another client
    /// after its holder is removed.
    /// </remarks>
    internal sealed class FishNetVoiceNames
    {
        /// <summary>
        /// The player names, by the client that holds them.
        /// </summary>
        private readonly Dictionary<FishNetPeer, string> _namesByPeer = new();

        /// <summary>
        /// Gives a name to a client, unless the client already holds one or another client holds the name.
        /// </summary>
        /// <param name="fishNetPeer">The client that joined.</param>
        /// <param name="playerName">The name it joined with.</param>
        /// <returns>True when the client was given the name.</returns>
        public bool TryAdd(FishNetPeer fishNetPeer, string playerName)
        {
            if (_namesByPeer.ContainsValue(playerName))
                return false;

            return _namesByPeer.TryAdd(fishNetPeer, playerName);
        }

        /// <summary>
        /// Gets the name a client holds.
        /// </summary>
        /// <param name="fishNetPeer">The client.</param>
        /// <returns>The name, or <see langword="null"/> when the client holds none.</returns>
        public string GetOrNull(FishNetPeer fishNetPeer) => _namesByPeer.TryGetValue(fishNetPeer, out string playerName) ? playerName : null;

        /// <summary>
        /// Takes a name from a client, unless the client holds a different one.
        /// </summary>
        /// <param name="fishNetPeer">The client that left the voice session.</param>
        /// <param name="playerName">The name it left.</param>
        /// <returns>True when the client held the name.</returns>
        public bool Remove(FishNetPeer fishNetPeer, string playerName) => GetOrNull(fishNetPeer) == playerName && _namesByPeer.Remove(fishNetPeer);

        /// <summary>
        /// Forgets a client that has disconnected.
        /// </summary>
        /// <param name="fishNetPeer">The client that disconnected.</param>
        /// <returns>True when the client held a name.</returns>
        public bool Remove(FishNetPeer fishNetPeer) => _namesByPeer.Remove(fishNetPeer);

        /// <summary>
        /// Forgets every name.
        /// </summary>
        public void Clear() => _namesByPeer.Clear();
    }
}
