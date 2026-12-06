using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Keeps tossing fresh burnables out of a pile so there is always something to grab.
public class FuelPile : MonoBehaviour
{
    [Serializable]
    public class FuelOption
    {
        public Burnable prefab;
        [Min(0f)] public float weight = 1f;
        [Tooltip("Weight at the start of the night. Fades to the normal weight over the intro.")]
        [Min(0f)] public float introWeight = 1f;
    }

    [SerializeField] List<FuelOption> fuel = new List<FuelOption>();

    [Tooltip("Seconds over which the intro weights fade to the normal weights.")]
    [Min(0f)] [SerializeField] float introDuration = 60f;

    [Tooltip("Random seconds between new loot guys.")]
    [SerializeField] Vector2 spawnInterval = new Vector2(1.5f, 3f);

    [Tooltip("Stops spawning while this many pieces from the pile are still lying around.")]
    [Min(1)] [SerializeField] int maxLoose = 4;

    [Tooltip("Pieces spawned right away at the start.")]
    [Min(0)] [SerializeField] int startCount = 1;

    [Header("Toss")]
    [Tooltip("Applied velocity on spawning")]
    [SerializeField] Vector2 tossVelocity = new Vector2(2.5f, 6f);
    [Range(0f, 1f)] [SerializeField] float tossRandomness = 0.4f;
    [SerializeField] float tossSpin = 400f;

    readonly List<Burnable> _loose = new List<Burnable>();
    float _nextSpawn;

    void Start()
    {
        // Spawn for starting count // TODO: This needs to change for the intro
        for (int i = 0; i < startCount; i++) Spawn();
        
        // Calculate next spawntime
        _nextSpawn = Time.time + Random.Range(spawnInterval.x, spawnInterval.y);
    }

    void Update()
    {   
        // Remove all burnables that are actually burning from the loose vectoer
        _loose.RemoveAll(b => b == null || b.IsBurning);

        // if nothing needs to be spawned return
        if (Time.time < _nextSpawn) return;
        
        // Calculate next spawn time
        _nextSpawn = Time.time + Random.Range(spawnInterval.x, spawnInterval.y);

        //if we are under the max spawned items, spawn a new one
        if (_loose.Count < maxLoose) Spawn();
    }

    public Burnable Spawn()
    {
        // Select a prefab to spawn
        var prefab = PickPrefab();
        if (prefab == null) return null;

        // Make a instance of this burnable
        var burnable = Instantiate(prefab, transform.position, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
        
        // Add it to the loose list
        _loose.Add(burnable);

        // Add the random spawn velocity
        Vector2 velocity = tossVelocity * Random.Range(1f - tossRandomness, 1f + tossRandomness);
        velocity.x *= Random.Range(-0.3f, 1f); // mostly toward the fire, sometimes a little back
        burnable.Body.linearVelocity = velocity;
        burnable.Body.angularVelocity = Random.Range(-tossSpin, tossSpin);
        
        burnable.PopIn();

        burnable.Data.PlaySound(burnable.Data.spawnClips, Juice.Instance != null ? Juice.Instance.SpawnClip : null, 0.6f);
        Juice.Emit(Juice.Burst.Dust, transform.position, 8, Vector2.up);

        return burnable;
    }

    Burnable PickPrefab()
    {
        // Calculate all weights
        float total = 0f;
        
        foreach (var option in fuel)
            if (option.prefab != null) total += Weight(option);
        if (total <= 0f) return null;

        // Select a random number from 0 tototal weight
        float roll = Random.Range(0f, total);
        
        
        foreach (var option in fuel)
        {
            if (option.prefab == null) continue;
            roll -= Weight(option);
            
            // Select this prefab
            if (roll <= 0f) return option.prefab;
        }
        return null;
    }

    // Intro weight at the start of the night, easing into the normal weight.
    float Weight(FuelOption option)
    {
        float intro = introDuration > 0f ? Mathf.Clamp01(Time.timeSinceLevelLoad / introDuration) : 1f;
        return Mathf.Lerp(option.introWeight, option.weight, intro);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, 0.4f);
        Gizmos.DrawLine(transform.position, transform.position + (Vector3)tossVelocity * 0.3f);
    }
}
