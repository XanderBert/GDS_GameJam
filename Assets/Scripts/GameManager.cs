using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameOverReason { Eaten, FireOut }

// Owns the game's end state. Listens to everything that can lose the game and freezes it on the first one.
public class GameManager : MonoBehaviour
{
    [SerializeField] Fireplace fireplace;
    [SerializeField] EnemyDirector director;

    public static GameManager Instance { get; private set; }
    public static bool IsOver => Instance != null && Instance.IsGameOver;

    public bool IsGameOver { get; private set; }
    public GameOverReason Reason { get; private set; }
    // Only set when the reason is Eaten.
    public Enemy Killer { get; private set; }
    // Seconds survived, frozen at game over.
    public float SurvivedTime { get; private set; }

    public event Action<GameOverReason> OnGameOver;

    void Reset()
    {
        fireplace = FindAnyObjectByType<Fireplace>();
        director = FindAnyObjectByType<EnemyDirector>();
    }

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;

        if (fireplace == null) fireplace = FindFirstObjectByType<Fireplace>();
        if (director == null) director = FindFirstObjectByType<EnemyDirector>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void OnEnable()
    {
        if (fireplace != null) fireplace.OnFireOut += HandleFireOut;
        if (director != null) director.OnEnemyAttack += HandleEnemyAttack;
    }

    void OnDisable()
    {
        if (fireplace != null) fireplace.OnFireOut -= HandleFireOut;
        if (director != null) director.OnEnemyAttack -= HandleEnemyAttack;
    }

    void Update()
    {
        if (!IsGameOver) SurvivedTime += Time.deltaTime;
    }

    void HandleFireOut()
    {
        EndGame(GameOverReason.FireOut);
    }

    void HandleEnemyAttack(Enemy enemy)
    {
        Killer = enemy;
        EndGame(GameOverReason.Eaten);
    }

    public void EndGame(GameOverReason reason)
    {
        if (IsGameOver) return;

        IsGameOver = true;
        Reason = reason;
        Debug.Log($"Game over: {reason} after {SurvivedTime:F1}s", this);
        OnGameOver?.Invoke(reason);
        Time.timeScale = 0f;
    }

    // Hook this up to a restart button once there is a game over screen.
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
