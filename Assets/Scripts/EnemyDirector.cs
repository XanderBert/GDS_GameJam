using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Decides when and where every type of enemy shows up, and ends the game when one attacks.
public class EnemyDirector : MonoBehaviour
{
    [Serializable]
    public class EnemySpawn
    {
        public Enemy prefab;

        [Tooltip("Relative chance of picking this enemy over others.")]
        [Min(0f)] public float weight = 1f;

        [Tooltip("Seconds into the game before this enemy can appear.")]
        [Min(0f)] public float unlockTime = 0f;

        [Tooltip("Places this enemy can appear. Only one enemy per point at a time.")]
        public Transform[] spawnPoints;
    }

    [SerializeField] List<EnemySpawn> enemies = new List<EnemySpawn>();

    [Tooltip("Random seconds between spawn attempts.")]
    [SerializeField] Vector2 spawnInterval = new Vector2(8f, 15f);

    [Min(1)] [SerializeField] int maxActiveEnemies = 2; //TODO: Of same type? or not, i feel like this has to be playtested

    readonly List<Enemy> _active = new List<Enemy>();
    readonly Dictionary<Enemy, Transform> _occupiedPoints = new Dictionary<Enemy, Transform>();

    float _elapsed;
    float _nextSpawnTime;

    public IReadOnlyList<EnemySpawn> Enemies => enemies;
    public IReadOnlyList<Enemy> Active => _active;
    public bool IsGameOver { get; private set; } //TODO: Move to a gameManager?
    public bool IsInDanger
    {
        get
        {
            foreach (var enemy in _active)
                if (enemy.IsInDanger) return true;
            return false;
        }
    }

    public event Action<Enemy> OnEnemySpawned;
    public event Action<Enemy> OnDangerStarted;
    public event Action<Enemy> OnGameOver;

    void Start()
    {
        ScheduleNextSpawn();
    }

    void Update()
    {
        if (IsGameOver) return;

        _elapsed += Time.deltaTime;
        if (_elapsed < _nextSpawnTime) return;

        ScheduleNextSpawn();
        if (_active.Count < maxActiveEnemies) TrySpawnRandom();
    }

    void ScheduleNextSpawn()
    {
        _nextSpawnTime = _elapsed + Random.Range(spawnInterval.x, spawnInterval.y);
    }

    public Enemy TrySpawnRandom()
    {
        float totalWeight = 0f;
        foreach (var entry in enemies)
            if (CanSpawn(entry)) totalWeight += entry.weight;
        
        if (totalWeight <= 0f) return null;

        float roll = Random.Range(0f, totalWeight);
        
        foreach (var entry in enemies)
        {
            if (!CanSpawn(entry)) continue;
            roll -= entry.weight;
            if (roll <= 0f) return Spawn(entry);
        }
        
        return null;
    }

    // Spawns this type right away, ignoring its unlock time. Still needs a free spawn point.
    public Enemy TrySpawn(EnemySpawn entry)
    {
        return entry.prefab != null ? Spawn(entry) : null;
    }

    bool CanSpawn(EnemySpawn entry)
    {
        return entry.prefab != null && _elapsed >= entry.unlockTime && FreePoint(entry) != null;
    }

    Transform FreePoint(EnemySpawn entry)
    {
        if (entry.spawnPoints == null) return null;

        var free = new List<Transform>();
        foreach (var point in entry.spawnPoints)
            if (point != null && !_occupiedPoints.ContainsValue(point)) free.Add(point);

        return free.Count > 0 ? free[Random.Range(0, free.Count)] : null;
    }

    Enemy Spawn(EnemySpawn entry)
    {
        Transform point = FreePoint(entry);
        if (point == null) return null;

        Enemy enemy = Instantiate(entry.prefab, point.position, point.rotation, point);
        _active.Add(enemy);
        _occupiedPoints[enemy] = point;

        enemy.OnDangerStarted += HandleDangerStarted;
        enemy.OnAttack += HandleAttack;
        enemy.OnDespawned += HandleDespawned;

        OnEnemySpawned?.Invoke(enemy);
        return enemy;
    }

    void HandleDangerStarted(Enemy enemy)
    {
        OnDangerStarted?.Invoke(enemy);
    }

    void HandleDespawned(Enemy enemy)
    {
        enemy.OnDangerStarted -= HandleDangerStarted;
        enemy.OnAttack -= HandleAttack;
        enemy.OnDespawned -= HandleDespawned;

        _active.Remove(enemy);
        _occupiedPoints.Remove(enemy);
    }

    void HandleAttack(Enemy enemy)
    {
        if (IsGameOver) return;

        IsGameOver = true;
        Debug.Log($"Damn you killed by {enemy.name}", enemy);
        OnGameOver?.Invoke(enemy);
        Time.timeScale = 0f;
    }

    public void RepelAll()
    {
        foreach (var enemy in _active.ToArray()) enemy.Repel();
    }
}
