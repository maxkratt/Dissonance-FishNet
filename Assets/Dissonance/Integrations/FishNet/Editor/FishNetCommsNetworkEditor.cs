using Dissonance.Editor;
using Dissonance.Networking;
using UnityEditor;

namespace Dissonance.Integrations.FishNet.Editor
{
    [CustomEditor(typeof(FishNetCommsNetwork))]
    public class FishNetCommsNetworkEditor
        : BaseDissonnanceCommsNetworkEditor<FishNetCommsNetwork, FishNetServer, FishNetClient, FishNetPeer, Unit, Unit>
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_networkManager"));
            serializedObject.ApplyModifiedProperties();
        }
    }
}
