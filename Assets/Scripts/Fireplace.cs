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

    void Awake()
    {
        SetSprite(unlitSprite);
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
        if (fireLoop != null && !fireLoop.isPlaying) fireLoop.Play();
        burnable.OnConsumed += HandleConsumed;
        burnable.Ignite();
        UpdateLitSprite();

        OnFuelAdded?.Invoke(burnable);
    }

    void HandleConsumed(Burnable burnable)
    {
        burnable.OnConsumed -= HandleConsumed;
        _burning.Remove(burnable);

        if (IsLit)
        {
            UpdateLitSprite();
            return;
        }

        if (fireLoop != null) fireLoop.Stop();
        SetSprite(burnedOutSprite);
        OnFireOut?.Invoke();
    }

    void UpdateLitSprite()
    {
        SetSprite(TotalLightPower < lowLightThreshold ? lowLitSprite : litSprite);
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
