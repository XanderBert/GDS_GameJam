using UnityEngine;
using UnityEngine.EventSystems;

// Hover and click sounds for a UI button. Plays through a player that survives scene loads,
// so a button that changes scene isn't cut off mid click.
public class ButtonSounds : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    [SerializeField] AudioClip hoverClip;
    [SerializeField] AudioClip clickClip;
    [Range(0f, 1f)] [SerializeField] float volume = 0.8f;

    static AudioSource _player;

    public void OnPointerEnter(PointerEventData e) => Play(hoverClip);
    public void OnPointerClick(PointerEventData e) => Play(clickClip);

    void Play(AudioClip clip)
    {
        if (clip == null) return;

        if (_player == null)
        {
            var playerObject = new GameObject("UISounds");
            DontDestroyOnLoad(playerObject);
            _player = playerObject.AddComponent<AudioSource>();
            _player.playOnAwake = false;
            _player.ignoreListenerPause = true;
        }
        _player.PlayOneShot(clip, volume);
    }
}
