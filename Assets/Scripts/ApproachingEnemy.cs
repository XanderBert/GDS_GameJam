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

    Sprite[] _approachSprites;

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
    }
}
