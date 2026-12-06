using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Burnables that come to rest in its trigger are ignited and tracked until consumed.
// Fast ones fly or bounce straight through, so a sloppy throw can miss.
[RequireComponent(typeof(Collider2D))]
public class Fireplace : MonoBehaviour
{
    [Tooltip("Looping fire sound, plays while the fire is lit.")]
    [SerializeField] AudioSource fireLoop;

    [Tooltip("Bigger fire loops, smallest first. Each fades in on top of the base loop as the fire gets hotter.")]
    [SerializeField] AudioClip[] heatLoops;
    [Range(0f, 1f)] [SerializeField] float heatLoopVolume = 0.7f;

    [Tooltip("Played when the last fuel burns out and the fire drops to embers.")]
    [SerializeField] AudioClip extinguishClip;

    [Header("Sprites")]
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] Sprite unlitSprite;
    [SerializeField] Sprite lowLitSprite;
    [SerializeField] Sprite litSprite;
    [Tooltip("Below this warmth the low lit sprite is shown.")]
    [Min(0f)] [SerializeField] float lowLightThreshold = 5f;
    [SerializeField] Sprite burnedOutSprite;

    [Tooltip("Full screen picture shown when the fire dies and you freeze.")]
    [SerializeField] Sprite fireOutScreen;
    [Tooltip("Lose sound played with the freeze screen.")]
    [SerializeField] AudioClip fireOutSound;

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

    [Header("Starter Fuel")]
    [Tooltip("Dropped into the fire at the start of the night, so the player sees how fuel works.")]
    [SerializeField] Burnable starterFuel;
    [Min(0)] [SerializeField] int starterCount = 3;
    [Tooltip("Starter pieces burn this much longer than normal ones, to be forgiving early on.")]
    [Min(0.1f)] [SerializeField] float starterBurnMultiplier = 1.6f;
    [Tooltip("How far above the top of the screen the starter pieces appear. Keep it under the play area's ceiling margin.")]
    [SerializeField] float starterDropAboveScreen = 1f;
    [Tooltip("Seconds before the first drop, and between drops.")]
    [SerializeField] Vector2 starterDropDelay = new Vector2(0.6f, 0.45f);

    [Header("Embers")]
    [Tooltip("Seconds the embers glow after the last fuel burns out. Fuel that catches in this time relights the fire.")]
    [Min(0f)] [SerializeField] float emberTime = 4f;
    [Tooltip("Part of the ember time (from the end) in which the embers blink to warn they are dying.")]
    [Range(0f, 1f)] [SerializeField] float emberWarning = 0.5f;
    [Tooltip("Blinks per second when the warning starts, and right before the embers die.")]
    [SerializeField] Vector2 emberBlinkRate = new Vector2(2f, 7f);
    [Tooltip("How dark the embers get at the bottom of a blink. 1 = no change.")]
    [Range(0f, 1f)] [SerializeField] float emberBlinkBrightness = 0.7f;

#if UNITY_EDITOR
    [Header("Debug Mode")]
    [Tooltip("Each one gets a button in the inspector that spawns it into the fire.")]
    [SerializeField] Burnable[] debugFuelPrefabs;
#endif

    readonly List<Burnable> _burning = new List<Burnable>();
    readonly Dictionary<Burnable, float> _catching = new Dictionary<Burnable, float>();

    public IReadOnlyList<Burnable> Burning => _burning;
    public Sprite FireOutScreen => fireOutScreen;
    public AudioClip FireOutSound => fireOutSound;
    public bool IsLit => _burning.Count > 0;
    // Out of fuel but can still be relit.
    public bool IsSmoldering => !IsLit && _emberTimer > 0f;
    // Burned out for good, the game is lost.
    public bool IsOut => _isOut;

    // Light power of each burning piece, scaled by how much of it is left,
    // so the fire dies down gradually instead of dropping when a piece burns out.
    public float Warmth
    {
        get
        {
            float total = 0f;
            foreach (var burnable in _burning)
                total += burnable.LightPower * Mathf.Clamp01(burnable.TimeUntilConsumed / burnable.BurnDuration);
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
    float _emberPhase;

    readonly List<AudioSource> _heatSources = new List<AudioSource>();

    void Awake()
    {
        if (heatLoops != null)
        {
            foreach (var clip in heatLoops)
            {
                if (clip == null) continue;
                var source = gameObject.AddComponent<AudioSource>();
                source.clip = clip;
                source.loop = true;
                source.volume = 0f;
                source.playOnAwake = false;
                source.Play();
                _heatSources.Add(source);
            }
        }

        RefreshVisuals();
    }

    void Start()
    {
        if (starterFuel != null && starterCount > 0) StartCoroutine(DropStarterFuel());
    }

    float StarterDropY()
    {
        var view = Camera.main;
        if (view == null) return transform.position.y + 6f;
        return view.transform.position.y + view.orthographicSize + starterDropAboveScreen;
    }

    // Starter pieces fall in one by one and catch like any thrown fuel.
    IEnumerator DropStarterFuel()
    {
        yield return new WaitForSeconds(starterDropDelay.x);

        for (int i = 0; i < starterCount; i++)
        {
            float x = UnityEngine.Random.Range(-settleSpread, settleSpread) * 0.5f;
            Vector3 position = new Vector3(transform.position.x + x, StarterDropY(), transform.position.z);
            var piece = Instantiate(starterFuel, position, Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-25f, 25f)));
            piece.SetBurnMultiplier(starterBurnMultiplier);
            piece.Body.angularVelocity = UnityEngine.Random.Range(-90f, 90f);

            yield return new WaitForSeconds(starterDropDelay.y);
        }
    }

    // Heat drops continuously as fuel burns, so the visuals follow it every frame.
    void Update()
    {
        if (IsSmoldering)
        {
            _emberTimer -= Time.deltaTime;
            // Starts counting with the warning, so the first blink eases in from full glow.
            if (EmberWarning > 0f) _emberPhase += Time.deltaTime * Mathf.Lerp(emberBlinkRate.x, emberBlinkRate.y, EmberWarning);
            if (UnityEngine.Random.value < Time.deltaTime * 15f) Juice.Emit(Juice.Burst.Embers, transform.position, 1);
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
        burnable.Data.PlaySound(burnable.Data.igniteClips, Juice.Instance != null ? Juice.Instance.IgniteClip : null, 1f);
        Juice.Emit(Juice.Burst.Sparks, transform.position, 40, Vector2.up);

        OnFuelAdded?.Invoke(burnable);
    }

    void HandleConsumed(Burnable burnable)
    {
        burnable.OnConsumed -= HandleConsumed;
        _burning.Remove(burnable);

        if (!IsLit)
        {
            Juice.Play(extinguishClip);
            _emberTimer = emberTime;
            _emberPhase = 0f;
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
        UpdateHeatLoops();

        if (IsSmoldering)
        {
            UpdateEmberGlow();
            return;
        }

        SetColor(Color.white);
        if (IsLit) SetSprite(Warmth < lowLightThreshold ? lowLitSprite : litSprite);
        else SetSprite(_hasBurned ? burnedOutSprite : unlitSprite);
    }

    // Each bigger loop fades in over its own slice of the heat range, so a roaring fire sounds roaring.
    void UpdateHeatLoops()
    {
        int count = _heatSources.Count;
        for (int i = 0; i < count; i++)
        {
            float start = (i + 1f) / (count + 1f);
            float end = Mathf.Min(1f, start + 0.3f);
            float target = Mathf.InverseLerp(start, end, Heat) * heatLoopVolume;
            _heatSources[i].volume = Mathf.MoveTowards(_heatSources[i].volume, target, Time.deltaTime);
        }
    }

    // 0 right after going out, 1 when the embers are about to die.
    float EmberDying => emberTime > 0f ? 1f - _emberTimer / emberTime : 1f;

    // 0 until the warning starts, 1 when the embers are about to die.
    float EmberWarning => emberWarning > 0f ? Mathf.InverseLerp(1f - emberWarning, 1f, EmberDying) : 0f;

    // Embers glow steadily, then dim and brighten faster as they are about to die.
    void UpdateEmberGlow()
    {
        SetSprite(lowLitSprite);

        float dip = EmberWarning > 0f ? 0.5f - 0.5f * Mathf.Cos(_emberPhase * 2f * Mathf.PI) : 0f;
        float brightness = Mathf.Lerp(1f, emberBlinkBrightness, dip);
        SetColor(new Color(brightness, brightness, brightness));
    }

    void SetColor(Color color)
    {
        if (spriteRenderer != null) spriteRenderer.color = color;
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
