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
        /// Draws the movement settings and the recoloured body.
        /// </summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_speed"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_turnSpeed"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_localColor"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_bodyRenderer"));
            serializedObject.ApplyModifiedProperties();
        }
    }
}
