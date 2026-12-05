using System;
using System.Collections.Generic;
using UnityEngine;

// burnables that land in its trigger are ignited and tracked until consumed.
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
    [Tooltip("Below this total light power the low lit sprite is shown.")]
    [Min(0f)] [SerializeField] float lowLightThreshold = 5f;
    [SerializeField] Sprite burnedOutSprite;

    [Tooltip("Flame layers, stacked by fuel count and sized by light power.")]
    [SerializeField] FireFlames flames;

#if UNITY_EDITOR
    [Header("Debug Mode")]
    [Tooltip("Spawned into the fire by the debug button in the inspector.")]
    [SerializeField] Burnable debugFuelPrefab;
#endif

    readonly List<Burnable> _burning = new List<Burnable>();

    public IReadOnlyList<Burnable> Burning => _burning;
    public bool IsLit => _burning.Count > 0;

    public float TotalLightPower
    {
        get
        {
            float total = 0f;
            foreach (var burnable in _burning) total += burnable.LightPower;
            return total;
        }
    }

    public event Action<Burnable> OnFuelAdded;
    public event Action OnFireOut;

    bool _hasBurned;

    void Awake()
    {
        RefreshVisuals();
    }

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var burnable = other.GetComponentInParent<Burnable>();
        if (burnable != null) AddFuel(burnable);
    }

    public void AddFuel(Burnable burnable)
    {
        if (burnable.IsBurning || _burning.Contains(burnable)) return;

        _burning.Add(burnable);
        _hasBurned = true;
        burnable.OnConsumed += HandleConsumed;
        burnable.Ignite();
        RefreshVisuals();

        OnFuelAdded?.Invoke(burnable);
    }

    void HandleConsumed(Burnable burnable)
    {
        burnable.OnConsumed -= HandleConsumed;
        _burning.Remove(burnable);

        RefreshVisuals();
        if (!IsLit) OnFireOut?.Invoke();
    }

    // Single place that syncs sound, sticks sprite and flames with the fire state.
    void RefreshVisuals()
    {
        if (flames != null) flames.SetFire(_burning.Count, TotalLightPower);

        if (fireLoop != null)
        {
            if (IsLit && !fireLoop.isPlaying) fireLoop.Play();
            else if (!IsLit) fireLoop.Stop();
        }

        if (IsLit) SetSprite(TotalLightPower < lowLightThreshold ? lowLitSprite : litSprite);
        else SetSprite(_hasBurned ? burnedOutSprite : unlitSprite);
    }

    void SetSprite(Sprite sprite)
    {
        if (spriteRenderer != null && sprite != null) spriteRenderer.sprite = sprite;
    }

#if UNITY_EDITOR
    public void DebugAddFuel()
    {
        if (debugFuelPrefab == null)
        {
            Debug.LogWarning("Fireplace: no debug fuel prefab assigned.", this);
            return;
        }
        AddFuel(Instantiate(debugFuelPrefab, transform.position, Quaternion.identity));
    }
#endif
}
