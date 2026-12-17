using FishNet.Broadcast;

namespace Dissonance.Integrations.FishNet
{
    /// <summary>
    /// The FishNet broadcast a server sends its connected clients when its voice session starts.
    /// </summary>
    /// <remarks>
    /// A client still joined to an earlier session of the same server restarts its voice client on it, and joins the new session.
    /// Dissonance would only notice the change once the client sent something, which a silent client never does.
    /// </remarks>
    public struct DissonanceSessionStartedBroadcast : IBroadcast
    {
    }
}
