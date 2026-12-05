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

            // One button per debug fuel prefab, only usable when running
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                if (fireplace.DebugFuelPrefabs == null || fireplace.DebugFuelPrefabs.Count == 0)
                    EditorGUILayout.HelpBox("Add prefabs to Debug Fuel Prefabs to get spawn buttons.", MessageType.None);
                else
                    foreach (var prefab in fireplace.DebugFuelPrefabs)
                        if (prefab != null && GUILayout.Button($"Add {prefab.name}")) fireplace.DebugAddFuel(prefab);
            }
        
            // Let know when we are not running the game 
            if (!Application.isPlaying) EditorGUILayout.HelpBox("Enter Play mode to use the debug buttons.", MessageType.Info);
        
            // Redraw on play
            if (Application.isPlaying) Repaint();
        }
    }
}
