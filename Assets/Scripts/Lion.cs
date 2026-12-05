using UnityEngine;

// Fades in out of the dark while stepping through its approach sprites.
public class Lion : Enemy
{
    [SerializeField] SpriteRenderer spriteRenderer;

    [Tooltip("Approach sprites from far to close. The last one is shown only when in danger.")]
    [SerializeField] Sprite[] approachSprites;

    [Tooltip("Opacity right after spawning.")]
    [Range(0f, 1f)] [SerializeField] float minOpacity = 0f;

    [Tooltip("Opacity just before the danger phase. Danger is always fully opaque.")]
    [Range(0f, 1f)] [SerializeField] float maxApproachOpacity = 0.6f;

    void Reset()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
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
        if (approachSprites == null || approachSprites.Length == 0) return;

        int last = approachSprites.Length - 1;
        int index = IsInDanger || last == 0
            ? last
            : Mathf.Min(Mathf.FloorToInt(approach * last), last - 1);

        if (approachSprites[index] != null) spriteRenderer.sprite = approachSprites[index];
    }
}
