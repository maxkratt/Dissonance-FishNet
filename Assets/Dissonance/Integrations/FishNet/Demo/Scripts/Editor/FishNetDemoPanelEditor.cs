using UnityEditor;

namespace Dissonance.Integrations.FishNet.Demo.Editor
{
    /// <summary>
    /// The inspector for <see cref="FishNetDemoPanel"/>.
    /// </summary>
    [CustomEditor(typeof(FishNetDemoPanel))]
    public class FishNetDemoPanelEditor : UnityEditor.Editor
    {
        /// <summary>
        /// Draws the scene references, the panel's parts and the voice activation toggle.
        /// </summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_networkManager"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_fishNetCommsNetwork"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_statusLabel"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_modeLabel"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_startGroup"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_sessionGroup"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_addressField"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_portField"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_hostButton"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_joinButton"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_serverButton"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_leaveButton"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_leaveButtonLabel"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_playerListHeader"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_playerRowTemplate"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_pushToTalkTrigger"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_voiceActivationToggle"));
            serializedObject.ApplyModifiedProperties();
        }
    }
}
