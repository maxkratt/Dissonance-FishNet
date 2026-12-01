using Dissonance.Editor;
using UnityEditor;

namespace Dissonance.Integrations.FishNet.Editor
{
    /// <summary>
    /// The inspector for <see cref="FishNetPlayer"/>.
    /// </summary>
    /// <remarks>
    /// The base editor shows, while playing, the player's Dissonance name, whether it is local and whether it is tracked.
    /// </remarks>
    [CustomEditor(typeof(FishNetPlayer))]
    public class FishNetPlayerEditor
        : BaseIDissonancePlayerEditor
    {
    }
}
