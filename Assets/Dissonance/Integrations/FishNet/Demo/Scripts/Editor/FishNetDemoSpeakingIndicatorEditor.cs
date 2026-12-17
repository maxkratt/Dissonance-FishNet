using UnityEditor;

namespace Dissonance.Integrations.FishNet.Demo.Editor
{
    /// <summary>
    /// The inspector for <see cref="FishNetDemoSpeakingIndicator"/>.
    /// </summary>
    [CustomEditor(typeof(FishNetDemoSpeakingIndicator))]
    public class FishNetDemoSpeakingIndicatorEditor : UnityEditor.Editor
    {
        /// <summary>
        /// Draws the player and its speaking icon.
        /// </summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_player"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_speakingIcon"));
            serializedObject.ApplyModifiedProperties();
        }
    }
}
