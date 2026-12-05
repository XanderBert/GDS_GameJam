using UnityEngine;

// Enemy loses sight of the camp and leaves once the fire has been low (or out, down to embers) for a moment
[RequireComponent(typeof(Enemy))]
public class LeaveWhenFireLow : MonoBehaviour
{
    [SerializeField] Fireplace fireplace;

    [Tooltip("Fire heat below which the enemy starts losing sight.")]
    [Range(0f, 1f)] [SerializeField] float lowHeat = 0.3f;

    [Tooltip("Seconds the fire must stay low before the enemy leaves.")]
    [Min(0f)] [SerializeField] float timeToLeave = 1f;

    Enemy _enemy;
    float _lowTime;

    void Awake()
    {
        _enemy = GetComponent<Enemy>();
        if (fireplace == null) fireplace = FindAnyObjectByType<Fireplace>();
    }

    void Update()
    {
        if (fireplace == null || _enemy.IsRetreating) return;

        _lowTime = fireplace.Heat <= lowHeat ? _lowTime + Time.deltaTime : 0f;
        if (_lowTime >= timeToLeave) _enemy.Repel();
    }
}
