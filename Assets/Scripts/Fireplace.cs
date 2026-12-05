using System;
using System.Collections.Generic;
using UnityEngine;

// Burnables that come to rest in its trigger are ignited and tracked until consumed.
// Fast ones fly or bounce straight through, so a sloppy throw can miss.
[RequireComponent(typeof(Collider2D))]
public class Fireplace : MonoBehaviour
{
    [Tooltip("Looping fire sound, plays while the fire is lit.")]
    [SerializeField] AudioSource fireLoop;

    [Header("Sprites")]
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] Sprite unlitSprite;
    [SerializeField] Sprite lowLitSprite;
    [SerializeField] Sprite litSprite;
    [Tooltip("Below this warmth the low lit sprite is shown.")]
    [Min(0f)] [SerializeField] float lowLightThreshold = 5f;
    [SerializeField] Sprite burnedOutSprite;

    [Tooltip("Flame layers, stacked by fuel count and sized by heat.")]
    [SerializeField] FireFlames flames;

    [Header("Heat")]
    [Tooltip("Warmth at which the fire counts as full heat (biggest flames, no cold).")]
    [Min(0.01f)] [SerializeField] float fullWarmth = 11f;

    [Header("Catching")]
    [Tooltip("Seconds a released burnable must stay in the fire before it catches.")]
    [Min(0f)] [SerializeField] float catchTime = 0.15f;
    [Tooltip("Burnables moving faster than this don't catch yet.")]
    [Min(0f)] [SerializeField] float maxCatchSpeed = 6f;
    [Tooltip("Half width of the area burning fuel settles into.")]
    [Min(0f)] [SerializeField] float settleSpread = 0.9f;
    [SerializeField] Vector2 settleOffset = new Vector2(0f, -0.2f);

    [Header("Embers")]
    [Tooltip("Seconds the embers glow after the last fuel burns out. Fuel that catches in this time relights the fire.")]
    [Min(0f)] [SerializeField] float emberTime = 4f;

#if UNITY_EDITOR
    [Header("Debug Mode")]
    [Tooltip("Each one gets a button in the inspector that spawns it into the fire.")]
    [SerializeField] Burnable[] debugFuelPrefabs;
#endif

    readonly List<Burnable> _burning = new List<Burnable>();
    readonly Dictionary<Burnable, float> _catching = new Dictionary<Burnable, float>();

    public IReadOnlyList<Burnable> Burning => _burning;
    public bool IsLit => _burning.Count > 0;
    // Out of fuel but can still be relit.
    public bool IsSmoldering => !IsLit && _emberTimer > 0f;

    // Light power of each burning piece, scaled by how much of it is left,
    // so the fire dies down gradually instead of dropping when a piece burns out.
    public float Warmth
    {
        get
        {
            float total = 0f;
            foreach (var burnable in _burning)
                total += burnable.LightPower * Mathf.Clamp01(burnable.TimeUntilConsumed / burnable.Data.burnDuration);
            return total;
        }
    }

    // 0 = out, 1 = full fire. Flames and the cold vignette both follow this.
    public float Heat => Mathf.Clamp01(Warmth / fullWarmth);

    public event Action<Burnable> OnFuelAdded;
    public event Action OnFireOut;

    bool _hasBurned;
    bool _isOut;
    float _emberTimer;

    void Awake()
    {
        RefreshVisuals();
    }

    // Heat drops continuously as fuel burns, so the visuals follow it every frame.
    void Update()
    {
        if (IsSmoldering)
        {
            _emberTimer -= Time.deltaTime;
            if (UnityEngine.Random.value < Time.deltaTime * 6f) Juice.Emit(Juice.Burst.Embers, transform.position, 1);
            if (_emberTimer <= 0f) GoOut();
        }

        RefreshVisuals();
    }

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void OnTriggerStay2D(Collider2D other)
    {
        var burnable = other.GetComponentInParent<Burnable>();
        if (burnable == null || burnable.IsBurning) return;

        bool settling = !burnable.IsHeld && burnable.Body.linearVelocity.magnitude <= maxCatchSpeed;
        float time = settling && _catching.TryGetValue(burnable, out float t) ? t + Time.fixedDeltaTime : 0f;
        _catching[burnable] = time;

        if (settling && time >= catchTime) AddFuel(burnable);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        var burnable = other.GetComponentInParent<Burnable>();
        if (burnable != null) _catching.Remove(burnable);
    }

    public void AddFuel(Burnable burnable)
    {
        if (burnable.IsBurning || _burning.Contains(burnable)) return;

        _catching.Remove(burnable);
        _burning.Add(burnable);
        _hasBurned = true;
        _emberTimer = 0f;
        burnable.OnConsumed += HandleConsumed;
        burnable.SettleInto(transform.position + (Vector3)settleOffset + Vector3.right * UnityEngine.Random.Range(-settleSpread, settleSpread));
        burnable.Ignite();
        RefreshVisuals();

        // WHOOMPH
        if (flames != null) flames.Punch(1f);
        Juice.Shake(0.45f);
        Juice.HitStop(0.06f);
        Juice.Play(Juice.Instance != null ? Juice.Instance.IgniteClip : null, 1f, burnable.Data.soundPitch);
        Juice.Emit(Juice.Burst.Sparks, transform.position, 40, Vector2.up);

        OnFuelAdded?.Invoke(burnable);
    }

    void HandleConsumed(Burnable burnable)
    {
        burnable.OnConsumed -= HandleConsumed;
        _burning.Remove(burnable);

        if (!IsLit)
        {
            _emberTimer = emberTime;
            if (emberTime <= 0f) GoOut();
        }
        RefreshVisuals();
    }

    void GoOut()
    {
        if (_isOut) return;

        _isOut = true;
        _emberTimer = 0f;
        OnFireOut?.Invoke();
    }

    // Single place that syncs sound, sticks sprite and flames with the fire state.
    void RefreshVisuals()
    {
        if (flames != null) flames.SetFire(_burning.Count, Heat);

        if (fireLoop != null)
        {
            if (IsLit && !fireLoop.isPlaying) fireLoop.Play();
            else if (!IsLit) fireLoop.Stop();
        }

        if (IsLit) SetSprite(Warmth < lowLightThreshold ? lowLitSprite : litSprite);
        else if (IsSmoldering) SetSprite(lowLitSprite);
        else SetSprite(_hasBurned ? burnedOutSprite : unlitSprite);
    }

    void SetSprite(Sprite sprite)
    {
        if (spriteRenderer != null && sprite != null) spriteRenderer.sprite = sprite;
    }

#if UNITY_EDITOR
    public IReadOnlyList<Burnable> DebugFuelPrefabs => debugFuelPrefabs;

    public void DebugAddFuel(Burnable prefab)
    {
        if (prefab == null) return;
        AddFuel(Instantiate(prefab, transform.position, Quaternion.identity));
    }
#endif
}
