using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// A piece of fuel. Tuning lives in a BurnableData asset.
public class Burnable : MonoBehaviour
{
    [SerializeField] BurnableData data;
    [SerializeField] SpriteRenderer visual;

    [Tooltip("Optional. If empty, a 2D point light is created as a child.")]
    [SerializeField] Light2D burnLight;

    [Header("Impacts")]
    [Tooltip("Hits slower than this make no sound or dust.")]
    [SerializeField] float minImpactSpeed = 1.5f;
    
    [Tooltip("Hit speed for full volume, full squash and screen shake.")]
    [SerializeField] float hardImpactSpeed = 12f;

    [Header("Trail")]
    [Tooltip("Pieces only break off above this speed.")]
    [SerializeField] float trailSpeed = 7f;
    [Tooltip("Pieces dropped per second at full speed.")]
    [SerializeField] float trailRate = 3f;
    [Tooltip("Speed at which the full trail rate is reached.")]
    [SerializeField] float trailFullSpeed = 15f;

    [Header("Sorting")]
    [SerializeField] int lyingSortingOrder = 5;
    [SerializeField] int heldSortingOrder = 20;
    
    [Tooltip("Behind the flames, in front of the sticks.")]
    [SerializeField] int burningSortingOrder = 1;

    public BurnableData Data => data;
    public Rigidbody2D Body { get; private set; }
    public bool IsBurning { get; private set; }
    public bool IsHeld { get; private set; }
    public bool CanBeGrabbed => !IsBurning && !IsHeld;
    public float LightPower => IsBurning ? data.lightPower : 0f;
    public float TimeUntilConsumed { get; private set; }
    // Seconds this piece burns for in total. Usually the data's duration, longer for special pieces.
    public float BurnDuration => data.burnDuration * _burnMultiplier;

    public event Action<Burnable> OnIgnited;
    public event Action<Burnable> OnConsumed;
    public event Action<Burnable> OnGrabbed;
    public event Action<Burnable> OnReleased;

    Collider2D _collider;
    float _burnMultiplier = 1f;
    ParticleSystem _trail;
    ParticleSystemRenderer _trailRenderer;
    Color _baseColor;

    // Visual spring: scale wobbles back to its target after punches.
    Vector3 _visualBaseScale;
    Vector2 _squash = Vector2.one;
    Vector2 _squashVelocity;
    float _hoverAmount;
    bool _hovered;

    // Burning: slide into the fire, flare up, flicker, char and shrink.
    Vector3 _settlePoint;
    bool _hasSettlePoint;
    float _flare;
    float _flickerSeed;

    void Awake()
    {
        Body = GetComponent<Rigidbody2D>();
        if (Body == null) Body = gameObject.AddComponent<Rigidbody2D>();
        Body.mass = data.mass;
        Body.linearDamping = data.linearDamping;
        Body.angularDamping = data.angularDamping;
        Body.interpolation = RigidbodyInterpolation2D.Interpolate;
        Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        Body.sharedMaterial = data.PhysicsMaterial;
        Body.sleepMode = RigidbodySleepMode2D.NeverSleep; // keeps fire triggers reporting resting fuel

        _collider = GetComponent<Collider2D>();
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        _visualBaseScale = visual.transform.localScale;
        _baseColor = visual.color;
        visual.sortingOrder = lyingSortingOrder;

        if (burnLight == null)
        {
            var lightObject = new GameObject("BurnLight");
            lightObject.transform.SetParent(transform, false);
            burnLight = lightObject.AddComponent<Light2D>();
            burnLight.lightType = Light2D.LightType.Point;
        }
        burnLight.enabled = false;
        TimeUntilConsumed = BurnDuration;
        _flickerSeed = UnityEngine.Random.value * 100f;

        CreateTrail();
    }

    // Little pieces of this fuel break off and fall away as it moves.
    void CreateTrail()
    {
        var trailObject = new GameObject("Trail");
        trailObject.transform.SetParent(transform, false);
        _trail = trailObject.AddComponent<ParticleSystem>();
        _trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = _trail.main;
        main.playOnAwake = false;
        main.maxParticles = 100;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.28f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
        main.gravityModifier = 2.5f;

        // Pieces keep a little of the throw, then drop.
        var inherit = _trail.inheritVelocity;
        inherit.enabled = true;
        inherit.mode = ParticleSystemInheritVelocityMode.Initial;
        inherit.curve = 0.2f;

        // Tumble while falling.
        var rotation = _trail.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

        var emission = _trail.emission;
        emission.rateOverTime = 0f;
        emission.enabled = false;

        var shape = _trail.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;

        if (data.trailParticle != null)
        {
            var sheet = _trail.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            sheet.SetSprite(0, data.trailParticle);
        }

        var sizeOverLifetime = _trail.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f)));

        var colorOverLifetime = _trail.colorOverLifetime;
        colorOverLifetime.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        colorOverLifetime.color = fade;

        _trailRenderer = trailObject.GetComponent<ParticleSystemRenderer>();
        if (Juice.Instance != null) _trailRenderer.sharedMaterial = Juice.Instance.EffectMaterial;
        _trailRenderer.sortingOrder = lyingSortingOrder - 1;

        _trail.Play();
    }

    void SetTrailEmitting(bool emitting, float speed = 0f)
    {
        var emission = _trail.emission;
        if (emission.enabled != emitting) emission.enabled = emitting;
        if (emitting) emission.rateOverTime = trailRate * Mathf.Clamp01(speed / trailFullSpeed);
    }

    // ---------- grabbing ----------

    public void SetHovered(bool hovered) => _hovered = hovered && CanBeGrabbed;

    public void Grab()
    {
        if (!CanBeGrabbed) return;

        IsHeld = true;
        
        
        // Setup proper sorting order so it shows on top!
        visual.sortingOrder = heldSortingOrder;
        _trailRenderer.sortingOrder = heldSortingOrder - 1;
        
        Punch(new Vector2(1.35f, 0.75f));
        data.PlaySound(data.grabClips, Juice.Instance != null ? Juice.Instance.GrabClip : null, 0.8f);
        Juice.Emit(Juice.Burst.Dust, transform.position, 6);
        OnGrabbed?.Invoke(this);
    }

    public void Release()
    {
        if (!IsHeld) return;

        IsHeld = false;
        visual.sortingOrder = lyingSortingOrder;
        _trailRenderer.sortingOrder = lyingSortingOrder - 1;

        float speed = Body.linearVelocity.magnitude;
        float strength = Mathf.InverseLerp(2f, 20f, speed);
        Punch(new Vector2(1f - 0.3f * strength, 1f + 0.4f * strength));
        data.PlaySound(data.throwClips, Juice.Instance != null ? Juice.Instance.ThrowClip : null, strength, 1f + 0.3f * strength);
        OnReleased?.Invoke(this);
    }

    // Grow in from nothing with an overshoot. Optional, used by spawners such as FuelPile.
    public void PopIn()
    {
        _squash = Vector2.zero;
        _squashVelocity = new Vector2(12f, 12f);
    }

    // ---------- impacts ----------

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (IsBurning) return;
        
        float speed = collision.relativeVelocity.magnitude;
        if (speed < minImpactSpeed) return;
        
        // Get how hard and where it makes contact
        float strength = Mathf.InverseLerp(minImpactSpeed, hardImpactSpeed, speed);
        Vector2 point = collision.GetContact(0).point;
        Vector2 normal = collision.GetContact(0).normal;

        // Squash along the hit normal
        float squash = 0.45f * strength;
        bool vertical = Mathf.Abs(normal.y) > Mathf.Abs(normal.x);
        Punch(vertical ? new Vector2(1f + squash, 1f - squash) : new Vector2(1f - squash, 1f + squash));

        data.PlaySound(data.impactClips, Juice.Instance != null ? Juice.Instance.ImpactClip : null, 0.2f + 0.8f * strength);
        Juice.Emit(Juice.Burst.Dust, point, Mathf.RoundToInt(2 + 10 * strength), normal);
        if (strength > 0.5f) Juice.Shake(0.25f * strength);
    }

    // ---------- burning ----------

    // Makes this piece burn longer (or shorter) than its type normally does. Call before it ignites.
    public void SetBurnMultiplier(float multiplier)
    {
        _burnMultiplier = multiplier;
        if (!IsBurning) TimeUntilConsumed = BurnDuration;
    }

    // Where to slide to once ignited (set by the fireplace before Ignite).
    public void SettleInto(Vector3 point)
    {
        _settlePoint = point;
        _hasSettlePoint = true;
    }

    public void Ignite()
    {
        if (IsBurning) return;

        if (IsHeld) Release();
        IsBurning = true;
        _hovered = false;
        TimeUntilConsumed = BurnDuration;

        // Out of the physics world, into the fire.
        Body.linearVelocity = Vector2.zero;
        Body.angularVelocity = 0f;
        Body.simulated = false;
        if (_collider != null) _collider.enabled = false;
        SetTrailEmitting(false);
        visual.sortingOrder = burningSortingOrder;

        burnLight.color = data.lightColor;
        burnLight.pointLightOuterRadius = data.lightRange;
        burnLight.enabled = true;
        _flare = 1f;

        Punch(new Vector2(1.4f, 1.4f));
        Juice.Emit(Juice.Burst.Sparks, transform.position, 35, Vector2.up);
        if (data.burningSparkle != null && data.sparkleCount > 0)
            SparkleSwarm.Create(transform, data.burningSparkle, data.sparkleCount, data.sparkleScale, data.sparkleArea, data.sparkleSortingOrder);
        Juice.Emit(Juice.Burst.Embers, transform.position, 15);

        foreach (var effect in data.effects)
            if (effect != null) effect.OnIgnite(this);

        OnIgnited?.Invoke(this);
    }

    void Update()
    {
        UpdateVisual();

        if (!IsBurning)
        {
            float speed = Body.linearVelocity.magnitude;
            SetTrailEmitting(speed > trailSpeed, speed);

            // Fell out of the world somehow.
            if (transform.position.y < -50f) Destroy(gameObject);
            return;
        }

        UpdateBurning();

        TimeUntilConsumed -= Time.deltaTime;
        if (TimeUntilConsumed <= 0f) BurnOut();
    }

    void UpdateBurning()
    {
        float burnt = 1f - TimeUntilConsumed / BurnDuration;

        if (_hasSettlePoint)
        {
            transform.position = Vector3.Lerp(transform.position, _settlePoint, 1f - Mathf.Exp(-10f * Time.deltaTime));
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.identity, 1f - Mathf.Exp(-4f * Time.deltaTime));
        }

        // Flare on ignite, then a flickering glow that dims as the fuel runs out.
        _flare = Mathf.MoveTowards(_flare, 0f, Time.deltaTime * 2.5f);
        float flicker = 1f + (Mathf.PerlinNoise(_flickerSeed, Time.time * 8f) - 0.5f) * 0.5f;
        float fade = Mathf.Lerp(1f, 0.4f, burnt * burnt);
        burnLight.intensity = data.lightPower * (1f + 2f * _flare) * flicker * fade;

        visual.color = Color.Lerp(_baseColor, data.charredColor, Mathf.SmoothStep(0f, 1f, burnt));

        // Occasional embers drifting up.
        if (UnityEngine.Random.value < Time.deltaTime * 4f) Juice.Emit(Juice.Burst.Embers, transform.position, 1);
    }

    void UpdateVisual()
    {
        // Damped spring back to 1.
        // Substepped: a single big step  makes this spring explode?
        const float stiffness = 300f, damping = 14f, maxStep = 1f / 120f;
        float remaining = Time.deltaTime;
        while (remaining > 0f)
        {
            float dt = Mathf.Min(remaining, maxStep);
            remaining -= dt;
            _squashVelocity += (Vector2.one - _squash) * (stiffness * dt) - _squashVelocity * (damping * dt);
            _squash += _squashVelocity * dt;
        }

        _hoverAmount = Mathf.MoveTowards(_hoverAmount, _hovered ? 1f : 0f, Time.deltaTime * 8f);
        float hoverScale = 1f + 0.12f * _hoverAmount + (IsHeld ? 0.1f : 0f);
        float burnShrink = IsBurning ? Mathf.Lerp(1f, 0.55f, 1f - TimeUntilConsumed / BurnDuration) : 1f;

        float s = hoverScale * burnShrink;
        visual.transform.localScale = new Vector3(_visualBaseScale.x * _squash.x * s, _visualBaseScale.y * _squash.y * s, _visualBaseScale.z);
    }

    void Punch(Vector2 scale)
    {
        _squash = scale;
        _squashVelocity = Vector2.zero;
    }

    void BurnOut()
    {
        IsBurning = false;
        TimeUntilConsumed = 0f;
        burnLight.enabled = false;

        Juice.Emit(Juice.Burst.Embers, transform.position, 20);
        Juice.Emit(Juice.Burst.Dust, transform.position, 8, Vector2.up);

        foreach (var effect in data.effects)
            if (effect != null) effect.OnBurnOut(this);

        OnConsumed?.Invoke(this);
        Destroy(gameObject);
    }
}
