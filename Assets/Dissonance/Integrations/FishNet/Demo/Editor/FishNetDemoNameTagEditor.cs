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
        /// Draws the player and the text its name is written to.
        /// </summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_fishNetPlayer"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_textMesh"));
            serializedObject.ApplyModifiedProperties();
        }
    }
}
