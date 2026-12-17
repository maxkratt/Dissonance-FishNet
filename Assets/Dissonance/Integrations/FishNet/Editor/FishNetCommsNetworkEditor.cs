using Dissonance.Editor;
using Dissonance.Networking;
using UnityEditor;

namespace Dissonance.Integrations.FishNet.Editor
{
    /// <summary>
    /// The inspector for <see cref="FishNetCommsNetwork"/>.
    /// </summary>
    /// <remarks>
    /// The base editor draws the Dissonance logo and, while playing, the live session state.
    /// </remarks>
    [CustomEditor(typeof(FishNetCommsNetwork))]
    public class FishNetCommsNetworkEditor
        : BaseDissonnanceCommsNetworkEditor<FishNetCommsNetwork, FishNetServer, FishNetClient, FishNetPeer, Unit, Unit>
    {
        /// <summary>
        /// Draws the Dissonance session state, then the FishNet settings.
        /// </summary>
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            serializedObject.Update();

            using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
                EditorGUILayout.PropertyField(serializedObject.FindProperty("_networkManager"));

            EditorGUILayout.PropertyField(serializedObject.FindProperty("_maximumPacketsPerSecond"));

            serializedObject.ApplyModifiedProperties();
        }
    }
}
