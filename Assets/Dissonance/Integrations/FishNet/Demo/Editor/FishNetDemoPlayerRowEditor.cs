using UnityEditor;

namespace Dissonance.Integrations.FishNet.Demo.Editor
{
    /// <summary>
    /// The inspector for <see cref="FishNetDemoPlayerRow"/>.
    /// </summary>
    [CustomEditor(typeof(FishNetDemoPlayerRow))]
    public class FishNetDemoPlayerRowEditor : UnityEditor.Editor
    {
        /// <summary>
        /// Draws the row's parts and the speaking dot's colours.
        /// </summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_nameLabel"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_localBadge"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_speakingIndicator"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_speakingColor"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_quietColor"));
            serializedObject.ApplyModifiedProperties();
        }
    }
}
