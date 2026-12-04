using System;
using UnityEngine;

// A piece of fuel. Tuning lives in a BurnableData asset.
public class Burnable : MonoBehaviour
{
    [SerializeField] BurnableData data;

    [Tooltip("Optional. If empty, a point light is created as a child.")]
    [SerializeField] Light burnLight;

    public BurnableData Data => data;
    public bool IsBurning { get; private set; }
    public float LightPower => IsBurning ? data.lightPower : 0f;
    public float TimeUntilConsumed { get; private set; }

    public event Action<Burnable> OnIgnited;
    public event Action<Burnable> OnConsumed;

    void Awake()
    {
        if (burnLight == null)
        {
            var lightObject = new GameObject("BurnLight");
            lightObject.transform.SetParent(transform, false);
            burnLight = lightObject.AddComponent<Light>();
            burnLight.type = LightType.Point;
        }
        burnLight.enabled = false;
        TimeUntilConsumed = data.burnDuration;
    }

    public void Ignite()
    {
        if (IsBurning) return;

        IsBurning = true;
        TimeUntilConsumed = data.burnDuration;

        burnLight.color = data.lightColor;
        burnLight.range = data.lightRange;
        burnLight.intensity = data.lightPower;
        burnLight.enabled = true;

        foreach (var effect in data.effects)
            if (effect != null) effect.OnIgnite(this);

        OnIgnited?.Invoke(this);
    }

    void Update()
    {
        if (!IsBurning) return;

        TimeUntilConsumed -= Time.deltaTime;
        if (TimeUntilConsumed <= 0f) BurnOut();
    }

    void BurnOut()
    {
        IsBurning = false;
        TimeUntilConsumed = 0f;
        burnLight.enabled = false;

        foreach (var effect in data.effects)
            if (effect != null) effect.OnBurnOut(this);

        OnConsumed?.Invoke(this);
        Destroy(gameObject);
    }
}
