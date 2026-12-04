using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// A piece of fuel. Tuning lives in a BurnableData asset.
public class Burnable : MonoBehaviour
{
    [SerializeField] BurnableData data;

    [Tooltip("Optional. If empty, a 2D point light is created as a child.")]
    [SerializeField] Light2D burnLight;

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
            burnLight = lightObject.AddComponent<Light2D>();
            burnLight.lightType = Light2D.LightType.Point;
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
        burnLight.pointLightOuterRadius = data.lightRange;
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
