using UnityEditor;

namespace Dissonance.Integrations.FishNet.Demo.Editor
{
    /// <summary>
    /// The inspector for <see cref="FishNetDemoPlayerController"/>.
    /// </summary>
    [CustomEditor(typeof(FishNetDemoPlayerController))]
    public class FishNetDemoPlayerControllerEditor : UnityEditor.Editor
    {
        /// <summary>
        /// Draws the movement settings.
        /// </summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_speed"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_localColor"));
            serializedObject.ApplyModifiedProperties();
        }
    }
}
