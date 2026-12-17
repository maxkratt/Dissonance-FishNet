using UnityEditor;

namespace Dissonance.Integrations.FishNet.Demo.Editor
{
    /// <summary>
    /// The inspector for <see cref="FishNetDemoNameTag"/>.
    /// </summary>
    [CustomEditor(typeof(FishNetDemoNameTag))]
    public class FishNetDemoNameTagEditor : UnityEditor.Editor
    {
        /// <summary>
        /// Draws the player, its name text and its body colours.
        /// </summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_player"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_textMesh"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_bodyRenderer"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_localColor"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_remoteColor"));
            serializedObject.ApplyModifiedProperties();
        }
    }
}
