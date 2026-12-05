using UnityEngine;

// Loops through sprites as a frame animation while enabled.
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFlipbook : MonoBehaviour
{
    [SerializeField] Sprite[] frames;
    [Min(0.1f)] [SerializeField] float framesPerSecond = 10f;
    [Tooltip("Start on a random frame")]
    [SerializeField] bool randomStartFrame = true;

    SpriteRenderer _spriteRenderer;
    float _time;

    void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        _time = randomStartFrame && frames != null
            ? Random.value * frames.Length / framesPerSecond
            : 0f;
    }

    void Update()
    {
        if (frames == null || frames.Length == 0) return;

        _time += Time.deltaTime;
        int frame = (int)(_time * framesPerSecond) % frames.Length;
        _spriteRenderer.sprite = frames[frame];
    }
}
