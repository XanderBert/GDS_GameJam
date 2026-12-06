using System;
using UnityEngine;
using Random = UnityEngine.Random;

// Fades in out of the dark while stepping through its approach sprites (lion, humans, ...).
public class ApproachingEnemy : Enemy
{
    [Serializable]
    public class ApproachVariant
    {
        [Tooltip("Approach sprites from far to close. The last one is shown only when in danger.")]
        public Sprite[] sprites;
    }

    [SerializeField] SpriteRenderer spriteRenderer;

    [Tooltip("Each spawned instance picks one of these at random.")]
    [SerializeField] ApproachVariant[] variants;

    [Tooltip("Randomly mirror each spawned instance.")]
    [SerializeField] bool randomFlip;

    [Tooltip("Opacity right after spawning.")]
    [Range(0f, 1f)] [SerializeField] float minOpacity = 0f;

    [Tooltip("Opacity just before the danger phase. Danger is always fully opaque.")]
    [Range(0f, 1f)] [SerializeField] float maxApproachOpacity = 0.6f;

    [Header("Approach Sounds")]
    [Tooltip("Played as it reaches each approach sprite, far to close (same order as the sprites).")]
    [SerializeField] AudioClip[] stageClips;
    [Range(0f, 1f)] [SerializeField] float stageVolume = 1f;

    [Header("Steps")]
    [Tooltip("Footsteps heard while approaching, a random one each step. Leave empty for a silent approach.")]
    [SerializeField] AudioClip[] stepClips;

    [Tooltip("Seconds between steps when just spawned, and when about to attack.")]
    [SerializeField] Vector2 stepInterval = new Vector2(2.5f, 0.3f);

    [Tooltip("Step volume when just spawned, and when about to attack.")]
    [SerializeField] Vector2 stepVolume = new Vector2(0.55f, 1f);

    Sprite[] _approachSprites;
    int _stage = -1;
    float _nextStep;

    void Reset()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Awake()
    {
        if (variants != null && variants.Length > 0)
            _approachSprites = variants[Random.Range(0, variants.Length)].sprites;

        if (randomFlip && spriteRenderer != null) spriteRenderer.flipX = Random.value < 0.5f;
    }

    protected override void Update()
    {
        base.Update();
        UpdateSteps();
    }

    // Steps come faster and louder the closer it gets.
    void UpdateSteps()
    {
        if (stepClips == null || stepClips.Length == 0 || IsRetreating || GameManager.IsOver) return;

        _nextStep -= Time.deltaTime;
        if (_nextStep > 0f) return;

        // Steps per second climb faster the closer it gets, so the last stretch turns into a run.
        float stepsPerSecond = Mathf.Lerp(1f / stepInterval.x, 1f / stepInterval.y, Threat * Threat);
        _nextStep = Random.Range(0.8f, 1.2f) / stepsPerSecond;
        Juice.Play(stepClips[Random.Range(0, stepClips.Length)], Mathf.Lerp(stepVolume.x, stepVolume.y, Threat));
    }

    protected override void ThreatChanged()
    {
        if (spriteRenderer == null) return;

        float approach = Mathf.Clamp01(Threat / DangerThreshold);
        float opacity = IsInDanger ? 1f : Mathf.Lerp(minOpacity, maxApproachOpacity, approach);

        Color color = spriteRenderer.color;
        color.a = opacity;
        spriteRenderer.color = color;

        SetSprite(approach);
    }

    void SetSprite(float approach)
    {
        if (_approachSprites == null || _approachSprites.Length == 0) return;

        int last = _approachSprites.Length - 1;
        int index = IsInDanger || last == 0
            ? last
            : Mathf.Min(Mathf.FloorToInt(approach * last), last - 1);

        if (_approachSprites[index] != null) spriteRenderer.sprite = _approachSprites[index];

        // Only when coming closer, not when backing off again.
        if (index > _stage)
        {
            _stage = index;
            if (stageClips != null && index < stageClips.Length) PlayVoice(stageClips[index], stageVolume);
        }
    }
}
