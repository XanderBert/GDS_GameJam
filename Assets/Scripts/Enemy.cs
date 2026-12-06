using System;
using UnityEngine;

public enum EnemyKind { Lion, Humans }

// Base for any lurker. Threat creeps from 0 to 1
// past the danger threshold the player must react, at 1 the enemy attacks.
public abstract class Enemy : MonoBehaviour
{
    [Tooltip("Lets effects pick out which enemies they work on.")]
    [SerializeField] EnemyKind kind;

    [Tooltip("Seconds it takes to go from just spawned to attacking.")]
    [Min(0.1f)] [SerializeField] float timeToAttack = 20f;

    [Tooltip("Threat above which the player is in real danger.")]
    [Range(0f, 1f)] [SerializeField] float dangerThreshold = 0.75f;

    [Tooltip("Seconds it takes to fully retreat after being repelled.")]
    [Min(0.1f)] [SerializeField] float retreatDuration = 1.5f;

    [Tooltip("Full screen picture shown when this enemy gets you.")]
    [SerializeField] Sprite deathScreen;

    [Tooltip("Played when this enemy gets you.")]
    [SerializeField] AudioClip attackClip;

    [Tooltip("Lose sound played with the death screen.")]
    [SerializeField] AudioClip deathSound;

    [Header("Fire")]
    [Tooltip("Approach speed multiplier while the fire is out.")]
    [Min(0f)] [SerializeField] float speedWhenDark = 1f;

    [Tooltip("Approach speed multiplier while the fire is at full heat.")]
    [Min(0f)] [SerializeField] float speedWhenBright = 1f;

    public EnemyKind Kind => kind;
    public Sprite DeathScreen => deathScreen;
    public AudioClip DeathSound => deathSound;
    public float Threat { get; private set; }
    public bool IsInDanger => !IsRetreating && Threat >= dangerThreshold;
    public bool IsRetreating { get; private set; }
    public float DangerThreshold => dangerThreshold;

    public event Action<Enemy> OnDangerStarted;
    public event Action<Enemy> OnAttack;
    public event Action<Enemy> OnRepelled;
    public event Action<Enemy> OnDespawned;

    bool _wasInDanger;
    bool _hasAttacked;
    Fireplace _fireplace;

    // How fast threat builds right now, following the fire's heat.
    public float ApproachSpeed => _fireplace != null ? Mathf.Lerp(speedWhenDark, speedWhenBright, _fireplace.Heat) : 1f;

    protected virtual void Start()
    {
        _fireplace = FindAnyObjectByType<Fireplace>();
        ThreatChanged();
    }

    protected virtual void Update()
    {
        // Game should've ended here
        if (_hasAttacked) return;

        // Update for retreat animations + destroy
        if (IsRetreating)
        {
            Threat -= Time.deltaTime / retreatDuration;
            if (Threat <= 0f)
            {
                Threat = 0f;
                ThreatChanged();
                OnDespawned?.Invoke(this);
                Destroy(gameObject);
                return;
            }
        }
        else
        {   
            // Increase Threat count
            Threat = Mathf.Min(1f, Threat + Time.deltaTime * ApproachSpeed / timeToAttack);
        }

        ThreatChanged();

        if (IsInDanger && !_wasInDanger) OnDangerStarted?.Invoke(this);
        _wasInDanger = IsInDanger;

        if (Threat >= 1f) Attack();
    }

    // Call this from whatever scares the enemy away.
    public void Repel()
    {
        if (IsRetreating || _hasAttacked) return;

        IsRetreating = true;
        OnRepelled?.Invoke(this);
    }

    void Attack()
    {
        _hasAttacked = true;
        Juice.Play(attackClip);
        OnAttack?.Invoke(this);
    }

    // Update visuals to match Threat / IsInDanger.
    protected abstract void ThreatChanged();
}
