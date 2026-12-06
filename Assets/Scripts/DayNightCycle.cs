using System;
using UnityEngine;

// Drives the sky scroll from dusk to dawn over the length of one night. Reaching the end of the clip is daybreak.
public class DayNightCycle : MonoBehaviour
{
    [Tooltip("Animator on the sky that plays the dusk-to-dawn scroll.")]
    [SerializeField] Animator sky;

    [Tooltip("Seconds from the start of the night until daybreak.")]
    [Min(1f)] [SerializeField] float nightDuration = 90f;

    [Tooltip("Point in the sky clip (0-1) that counts as day.")]
    [Range(0f, 1f)] [SerializeField] float dayAt = 1f;

    [Tooltip("Full screen picture shown when you survive until daybreak.")]
    [SerializeField] Sprite daybreakScreen;
    [Tooltip("Win sound played with the daybreak screen.")]
    [SerializeField] AudioClip daybreakSound;

    // 0 at nightfall, 1 at daybreak.
    public float Progress { get; private set; }
    public bool IsDay { get; private set; }
    public Sprite DaybreakScreen => daybreakScreen;
    public AudioClip DaybreakSound => daybreakSound;

    public event Action OnDaybreak;

    void Reset()
    {
        sky = GetComponentInChildren<Animator>();
    }

    void Awake()
    {
        if (sky == null) sky = GetComponentInChildren<Animator>();
        // We sample the clip ourselves so the night length doesn't depend on the clip length.
        if (sky != null) sky.speed = 0f;
    }

    void Update()
    {
        if (IsDay) return;

        Progress = Mathf.Clamp01(Progress + Time.deltaTime / nightDuration);
        // Stay just short of 1 so the looping clip doesn't wrap back to the start.
        if (sky != null) sky.Play(0, 0, Mathf.Min(Progress * dayAt, 0.999f));

        if (Progress >= 1f)
        {
            IsDay = true;
            OnDaybreak?.Invoke();
        }
    }
}
