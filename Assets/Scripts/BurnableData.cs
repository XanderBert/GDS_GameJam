using System.Collections.Generic;
using UnityEngine;

// Data asset describing one type of fuel
[CreateAssetMenu(fileName = "NewBurnable", menuName = "Burnables/Burnable Data")]
public class BurnableData : ScriptableObject
{
    public string displayName = "Burnable";

    [Tooltip("Seconds it takes before being burned out")]
    [Min(0.1f)] public float burnDuration = 10f;

    [Min(0f)] public float lightPower = 3f;
    [Min(0f)] public float lightRange = 8f;
    public Color lightColor = new Color(1f, 0.55f, 0.2f);

    public List<BurnEffect> effects = new List<BurnEffect>();

    [Header("Sparkles")]
    [Tooltip("Optional. Looping sparkle shown around this fuel while it burns, to make it stand out.")]
    public GameObject burningSparkle;
    [Min(0)] public int sparkleCount = 5;
    [Tooltip("Size of each sparkle compared to the prefab.")]
    [Min(0.01f)] public float sparkleScale = 0.6f;
    [Tooltip("Half width and half height of the area the sparkles hop around in.")]
    public Vector2 sparkleArea = new Vector2(1.1f, 0.9f);
    [Tooltip("Above the flames, below held fuel.")]
    public int sparkleSortingOrder = 15;

    [Header("Physics")]
    [Min(0.01f)] public float mass = 1f;
    [Range(0f, 1f)] public float bounciness = 0.3f;
    [Min(0f)] public float friction = 0.5f;
    [Tooltip("Air drag. High values make it float.")]
    [Min(0f)] public float linearDamping = 0.1f;
    [Min(0f)] public float angularDamping = 0.2f;

    [Header("Sounds")]
    [Tooltip("A random one plays each time. Leave empty to use the shared Juice sound, pitched by Sound Pitch.")]
    public AudioClip[] grabClips;
    public AudioClip[] throwClips;
    public AudioClip[] impactClips;
    [Tooltip("Played when it catches fire. Leave empty for the shared fire whoomph.")]
    public AudioClip[] igniteClips;
    [Tooltip("Played when the fuel pile tosses it out.")]
    public AudioClip[] spawnClips;

    [Header("Feel")]
    [Tooltip("Pitch of the shared sounds, used when this fuel has no clips of its own.")]
    [Range(0.3f, 2f)] public float soundPitch = 1f;
    [Tooltip("Colour this fuel chars to while burning away.")]
    public Color charredColor = new Color(0.25f, 0.08f, 0.03f);
    [Tooltip("Particle dropped along the path while dragged or flying.")]
    public Sprite trailParticle;

    // One of this fuel's own clips, or the shared one pitched to this fuel when it has none.
    public void PlaySound(AudioClip[] own, AudioClip shared, float volume, float pitch = 1f)
    {
        if (own != null && own.Length > 0) Juice.Play(own[Random.Range(0, own.Length)], volume, pitch);
        else Juice.Play(shared, volume, soundPitch * pitch);
    }

    PhysicsMaterial2D _physicsMaterial;

    // Shared between all instances of this fuel type.
    public PhysicsMaterial2D PhysicsMaterial
    {
        get
        {
            if (_physicsMaterial == null)
                _physicsMaterial = new PhysicsMaterial2D(name) { bounciness = bounciness, friction = friction };
            return _physicsMaterial;
        }
    }
}
