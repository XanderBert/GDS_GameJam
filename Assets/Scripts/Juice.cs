using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(1000)] // after CameraFitBackground so shake is applied on top
public class Juice : MonoBehaviour
{
    public enum Burst { Sparks, Dust, Embers }
    [SerializeField] Transform cameraTransform;

    [Tooltip("Unlit material for particles and trails.")]
    [SerializeField] Material effectMaterial; //TODO, this is so ugly but hey it works?

    [Header("Shake")]
    [SerializeField] float maxShakeOffset = 0.6f;
    [SerializeField] float maxShakeAngle = 3f;
    [SerializeField] float shakeFrequency = 25f;
    
    [Tooltip("Trauma (camerashake value) lost per second.")]
    [SerializeField] float traumaDecay = 1.6f;

    [Header("Danger")]
    [SerializeField] EnemyDirector director;
    [Range(0f, 1f)] [SerializeField] float dangerTrauma = 0.45f;

    [Header("Sounds")]
    [SerializeField] AudioClip grabClip;
    [SerializeField] AudioClip throwClip;
    [SerializeField] AudioClip impactClip;
    [SerializeField] AudioClip igniteClip;
    [SerializeField] AudioClip spawnClip;
    [Range(0f, 0.5f)] [SerializeField] float pitchVariation = 0.15f;
    [Min(1)] [SerializeField] int voices = 12;

    [Header("Background")]
    [SerializeField] AudioClip ambientLoop;
    [Range(0f, 1f)] [SerializeField] float ambientVolume = 0.6f;
    [SerializeField] AudioClip beatLoop;
    [Range(0f, 1f)] [SerializeField] float beatVolume = 0.4f;
    [Tooltip("Seconds the background loops take to fade out when the night ends, so the win/loss sound stands out.")]
    [Min(0.01f)] [SerializeField] float gameOverFade = 1f;

    public static Juice Instance { get; private set; } // Singleton yayayay 
    public Material EffectMaterial => effectMaterial;

    public AudioClip GrabClip => grabClip;
    public AudioClip ThrowClip => throwClip;
    public AudioClip ImpactClip => impactClip;
    public AudioClip IgniteClip => igniteClip;
    public AudioClip SpawnClip => spawnClip;

    float _trauma;
    Vector3 _appliedOffset;
    Quaternion _appliedRotation = Quaternion.identity;
    Vector3 _shakenPosition;
    bool _hitStopping;
    AudioSource[] _voices;
    readonly System.Collections.Generic.List<AudioSource> _loops = new System.Collections.Generic.List<AudioSource>();
    int _nextVoice;
    ParticleSystem _sparks, _dust, _embers;

    void Awake()
    {
        Instance = this;
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (effectMaterial == null) effectMaterial = new Material(Shader.Find("Sprites/Default"));

        _voices = new AudioSource[voices];
        for (int i = 0; i < voices; i++)
        {
            _voices[i] = gameObject.AddComponent<AudioSource>();
            _voices[i].playOnAwake = false;
        }

        StartLoop(ambientLoop, ambientVolume);
        StartLoop(beatLoop, beatVolume);

        _sparks = CreateParticles("Sparks", new Color(1f, 0.85f, 0.3f), new Color(1f, 0.3f, 0.05f),
            lifetime: new Vector2(0.3f, 0.9f), speed: new Vector2(3f, 9f), size: new Vector2(0.04f, 0.12f), gravity: 1.2f);
        _dust = CreateParticles("Dust", new Color(0.45f, 0.38f, 0.3f, 0.8f), new Color(0.3f, 0.25f, 0.2f, 0.6f),
            lifetime: new Vector2(0.3f, 0.6f), speed: new Vector2(0.8f, 2.5f), size: new Vector2(0.1f, 0.28f), gravity: -0.05f);
        _embers = CreateParticles("Embers", new Color(1f, 0.6f, 0.15f), new Color(0.9f, 0.15f, 0.02f),
            lifetime: new Vector2(0.8f, 1.8f), speed: new Vector2(0.5f, 2.5f), size: new Vector2(0.03f, 0.08f), gravity: -0.4f);
    }

    void StartLoop(AudioClip clip, float volume)
    {
        if (clip == null) return;
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.loop = true;
        source.Play();
        _loops.Add(source);
    }

    // Unscaled: time is frozen once the game is over.
    void FadeOutLoops()
    {
        foreach (var loop in _loops)
            loop.volume = Mathf.MoveTowards(loop.volume, 0f, Time.unscaledDeltaTime / gameOverFade);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------- static helpers ----------

    public static void Shake(float trauma)
    {
        if (Instance != null) Instance._trauma = Mathf.Clamp01(Instance._trauma + trauma);
    }

    public static void HitStop(float seconds)
    {
        if (Instance != null && !Instance._hitStopping && Time.timeScale > 0f)
            Instance.StartCoroutine(Instance.HitStopRoutine(seconds));
    }

    public static void Emit(Burst burst, Vector3 position, int count, Vector2? direction = null)
    {
        if (Instance == null) return;

        ParticleSystem system = burst switch
        {
            Burst.Sparks => Instance._sparks,
            Burst.Dust => Instance._dust,
            _ => Instance._embers,
        };

        var emit = new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true };
        for (int i = 0; i < count; i++)
        {
            if (direction.HasValue)
            {
                // Bias each particle along the given direction with some spread.
                float speed = Random.Range(system.main.startSpeed.constantMin, system.main.startSpeed.constantMax);
                Vector2 dir = Quaternion.Euler(0f, 0f, Random.Range(-35f, 35f)) * direction.Value.normalized;
                emit.velocity = dir * speed;
            }
            system.Emit(emit, 1);
        }
    }

    public static void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (Instance == null || clip == null || volume <= 0.01f) return;

        var voice = Instance._voices[Instance._nextVoice];
        Instance._nextVoice = (Instance._nextVoice + 1) % Instance._voices.Length;

        voice.pitch = pitch + Random.Range(-Instance.pitchVariation, Instance.pitchVariation);
        voice.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    // ---------- internals ----------

    void LateUpdate()
    {
        if (GameManager.IsOver) FadeOutLoops();

        if (cameraTransform == null) return;

        // Undo last frame's shake, unless somethingelsealready reset the position.
        if (cameraTransform.position == _shakenPosition) cameraTransform.position -= _appliedOffset;
        cameraTransform.rotation *= Quaternion.Inverse(_appliedRotation);

        float floor = director != null && director.IsInDanger && !GameManager.IsOver ? dangerTrauma : 0f;
        _trauma = Mathf.Max(floor, _trauma - traumaDecay * Time.unscaledDeltaTime);

        float shake = _trauma * _trauma;
        
        // thanks klaude kloot for this nice perlin noise function!
        float t = Time.unscaledTime * shakeFrequency;
        _appliedOffset = new Vector3(
            (Mathf.PerlinNoise(t, 0.1f) * 2f - 1f) * maxShakeOffset * shake,
            (Mathf.PerlinNoise(0.2f, t) * 2f - 1f) * maxShakeOffset * shake,
            0f);
        
        _appliedRotation = Quaternion.Euler(0f, 0f, (Mathf.PerlinNoise(t, t * 0.5f) * 2f - 1f) * maxShakeAngle * shake);

        cameraTransform.position += _appliedOffset;
        cameraTransform.rotation *= _appliedRotation;
        _shakenPosition = cameraTransform.position;
    }

    IEnumerator HitStopRoutine(float seconds)
    {
        _hitStopping = true;
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(seconds);
        
        // Don't undo a pause / game over that happened meanwhile.
        if (Mathf.Approximately(Time.timeScale, 0.05f)) Time.timeScale = 1f;
        _hitStopping = false;
    }

    ParticleSystem CreateParticles(string name, Color colorA, Color colorB, Vector2 lifetime, Vector2 speed, Vector2 size, float gravity)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = system.main;
        main.playOnAwake = false;
        main.loop = false;
        main.maxParticles = 600;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.gravityModifier = gravity;

        var emission = system.emission;
        emission.enabled = false;

        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.15f;

        var sizeOverLifetime = system.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var colorOverLifetime = system.colorOverLifetime;
        colorOverLifetime.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        colorOverLifetime.color = fade;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = effectMaterial;
        renderer.sortingOrder = 50;

        system.Play();
        return system;
    }
}
