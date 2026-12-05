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

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play mode to use the debug buttons.", MessageType.Info);
                return;
            }

            // Show Game State
            EditorGUILayout.LabelField("State", GameManager.IsOver ? $"GAME OVER ({GameManager.Instance.Reason})" : director.IsInDanger ? "IN DANGER" : "Safe");

            // Spawn buttons, one per enemy type
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Spawn", EditorStyles.miniBoldLabel);
            if (GUILayout.Button("Random")) WarnIfNotSpawned(director, director.TrySpawnRandom());
            foreach (var entry in director.Enemies)
            {
                if (entry.prefab == null) continue;
                if (GUILayout.Button(entry.prefab.name)) WarnIfNotSpawned(director, director.TrySpawn(entry));
            }

            // Active enemies with their threat and a repel button each
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Active ({director.Active.Count})", EditorStyles.miniBoldLabel);
            foreach (var enemy in director.Active)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    string state = enemy.IsRetreating ? " (retreating)" : enemy.IsInDanger ? " DANGER" : "";
                    EditorGUILayout.LabelField(enemy.name, $"Threat {enemy.Threat:P0}{state}");

                    using (new EditorGUI.DisabledScope(enemy.IsRetreating))
                    {
                        if (GUILayout.Button("Repel", GUILayout.Width(60))) enemy.Repel();
                    }
                }
            }

            if (director.Active.Count > 1 && GUILayout.Button("Repel All")) director.RepelAll();

            Repaint();
        }

        static void WarnIfNotSpawned(EnemyDirector director, Enemy spawned)
        {
            if (spawned == null)
                Debug.LogWarning("EnemyDirector: nothing could spawn (no prefab, or no free spawn point).", director);
        }
    }
}
