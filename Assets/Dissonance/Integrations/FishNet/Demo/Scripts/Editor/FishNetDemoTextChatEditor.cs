using UnityEditor;

namespace Dissonance.Integrations.FishNet.Demo.Editor
{
    /// <summary>
    /// The inspector for <see cref="FishNetDemoTextChat"/>.
    /// </summary>
    [CustomEditor(typeof(FishNetDemoTextChat))]
    public class FishNetDemoTextChatEditor : UnityEditor.Editor
    {
        /// <summary>
        /// Draws the comms, the channels and the chat's parts.
        /// </summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_dissonanceComms"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_channels"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_messageGroup"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_messagePrompt"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_messageField"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_logLabel"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_maximumLines"));
            serializedObject.ApplyModifiedProperties();
        }
    }
}
