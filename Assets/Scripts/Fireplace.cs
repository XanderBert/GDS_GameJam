using System;
using System.Collections.Generic;
using UnityEngine;

// burnables that land in its trigger are ignited and tracked until consumed.
[RequireComponent(typeof(Collider2D))]
public class Fireplace : MonoBehaviour
{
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

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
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
        burnable.OnConsumed += HandleConsumed;
        burnable.Ignite();

        OnFuelAdded?.Invoke(burnable);
    }

    void HandleConsumed(Burnable burnable)
    {
        burnable.OnConsumed -= HandleConsumed;
        _burning.Remove(burnable);

        if (!IsLit) OnFireOut?.Invoke();
    }
}
