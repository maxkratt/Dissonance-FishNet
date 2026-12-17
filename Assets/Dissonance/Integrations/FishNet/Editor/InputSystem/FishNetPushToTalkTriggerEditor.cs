using Dissonance.Editor;
using UnityEditor;

namespace Dissonance.Integrations.FishNet.Editor
{
    /// <summary>
    /// Draws Dissonance's broadcast trigger inspector for <see cref="FishNetPushToTalkTrigger"/>, with the push to talk key below it.
    /// </summary>
    [CustomEditor(typeof(FishNetPushToTalkTrigger), editorForChildClasses: true)]
    public class FishNetPushToTalkTriggerEditor : VoiceBroadcastTriggerEditor
    {
        /// <inheritdoc/>
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            serializedObject.Update();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Input System", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Push To Talk mode reads the key below and ignores the input axis above.", MessageType.Info);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_pushToTalkKey"));

            serializedObject.ApplyModifiedProperties();
        }
    }
}
