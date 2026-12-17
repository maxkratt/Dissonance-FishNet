using Dissonance.Networking;

namespace Dissonance.Integrations.FishNet
{
    /// <summary>
    /// Works out the Dissonance mode that matches this peer's FishNet roles.
    /// </summary>
    internal static class FishNetVoiceRoles
    {
        /// <summary>
        /// Returns the Dissonance mode for the FishNet roles this peer holds.
        /// </summary>
        /// <param name="isServerStarted">True when the local server has started.</param>
        /// <param name="isClientStarted">True when the local client has started and authenticated.</param>
        /// <param name="isLocalClientConnecting">True when the local client is starting but has not authenticated.</param>
        /// <returns>
        /// The mode voice should run in, or <see langword="null"/> while a server's own client is still connecting, in which case the running mode is kept.
        /// </returns>
        /// <remarks>Waiting avoids starting a dedicated server and restarting it as a host a moment later.</remarks>
        public static NetworkMode? Resolve(bool isServerStarted, bool isClientStarted, bool isLocalClientConnecting)
        {
            if (isServerStarted && isClientStarted)
                return NetworkMode.Host;

            if (isServerStarted)
                return isLocalClientConnecting ? null : NetworkMode.DedicatedServer;

            return isClientStarted ? NetworkMode.Client : NetworkMode.None;
        }
    }
}
