using UnityEngine;

// Scares away every enemy of the chosen kinds when the burnable ignites (e.g. pinecone crackle vs lions).
[CreateAssetMenu(fileName = "ScareEnemies", menuName = "Burnables/Effects/Scare Enemies")]
public class ScareEnemiesEffect : BurnEffect
{
    [SerializeField] EnemyKind[] scares = { EnemyKind.Lion };

    public override void OnIgnite(Burnable burnable)
    {
        foreach (var enemy in FindObjectsByType<Enemy>()) // Yes i called this on not awake moehaahahahaaaaaaaaa
            if (System.Array.IndexOf(scares, enemy.Kind) >= 0) enemy.Repel();
    }
}
