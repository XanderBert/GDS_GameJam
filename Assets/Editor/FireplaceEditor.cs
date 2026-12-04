using UnityEditor;
using UnityEngine;

namespace Editor
{
    [CustomEditor(typeof(Fireplace))]
    public class FireplaceEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            // Draw normal stuff for this object
            DrawDefaultInspector();

            var fireplace = (Fireplace)target;
        
            // Add debug field
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Debug", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Lit", fireplace.IsLit ? $"Yes ({fireplace.Burning.Count} burning)" : "No");

            // Add button to test adding debug fuel only when running
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                if (GUILayout.Button("Add Debug Fuel")) fireplace.DebugAddFuel();
            }
        
            // Let know when we are not running the game 
            if (!Application.isPlaying) EditorGUILayout.HelpBox("Enter Play mode to use the debug button.", MessageType.Info);
        
            // Redraw on play
            if (Application.isPlaying) Repaint();
        }
    }
}
