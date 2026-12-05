using UnityEditor;
using UnityEngine;

namespace Editor
{
    [CustomEditor(typeof(EnemyDirector))]
    public class EnemyDirectorEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var director = (EnemyDirector)target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Debug", EditorStyles.boldLabel);

            if (Application.isPlaying)
            {
                // Show Game State
                EditorGUILayout.LabelField("State", director.IsGameOver ? "GAME OVER" : director.IsInDanger ? "IN DANGER" : "Safe");
                
                // Show threat level for each enemy
                foreach (var enemy in director.Active)
                    EditorGUILayout.LabelField(enemy.name, $"Threat {enemy.Threat:P0}{(enemy.IsRetreating ? " (retreating)" : "")}");
            }

            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                // Spawn Random 
                if (GUILayout.Button("Spawn Random Enemy") && director.TrySpawnRandom() == null)
                    Debug.LogWarning("EnemyDirector: nothing could spawn (no prefab, locked, or no free spawn point).", director);
                
                // Call all repell
                if (GUILayout.Button("Repel All")) director.RepelAll();
            }

            if (!Application.isPlaying) EditorGUILayout.HelpBox("Enter Play mode to use the debug buttons.", MessageType.Info);
            if (Application.isPlaying) Repaint();
        }
    }
}
