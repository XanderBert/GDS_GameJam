using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Full screen picture of how the night ended (eaten, frozen, survived). Builds its own canvas, so nothing has to be set up in the scene.
public class EndScreen : MonoBehaviour
{
    const float FadeTime = 0.6f;
    // Loaded from a Resources folder, so the end screen needs nothing set up in the scene.
    const string PlayAgainButton = "PlayAgainButton";

    Image _image;
    float _alpha;

    public static EndScreen Show(Sprite sprite, AudioClip sound = null)
    {
        var screen = new GameObject("EndScreen").AddComponent<EndScreen>();
        screen.BuildCanvas();
        if (sprite != null) screen.BuildPicture(sprite);
        screen.AddPlayAgainButton();

        // Its own source, so the win/loss music plays at its real pitch.
        if (sound != null) screen.gameObject.AddComponent<AudioSource>().PlayOneShot(sound);
        return screen;
    }

    void BuildCanvas()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200; // above the cold vignette

        // Same layout space as the menu, so the button sits where it was designed.
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();
    }

    void BuildPicture(Sprite sprite)
    {
        var imageObject = new GameObject("Picture");
        imageObject.transform.SetParent(transform, false);
        _image = imageObject.AddComponent<Image>();
        _image.sprite = sprite;
        _image.raycastTarget = false;

        // Cover the whole screen whatever its aspect, cropping the edges instead of stretching.
        var fitter = imageObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = sprite.rect.width / sprite.rect.height;

        Apply();
    }

    void AddPlayAgainButton()
    {
        var prefab = Resources.Load<GameObject>(PlayAgainButton);
        if (prefab == null) return;

        Instantiate(prefab, transform, false);

        // Buttons need an event system to be clicked, and the game scene has none.
        if (EventSystem.current == null)
        {
            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();
        }
    }

    // Unscaled: the game is frozen by the time this shows.
    void Update()
    {
        if (_image == null) return;

        _alpha = Mathf.MoveTowards(_alpha, 1f, Time.unscaledDeltaTime / FadeTime);
        Apply();
    }

    void Apply()
    {
        var color = _image.color;
        color.a = _alpha;
        _image.color = color;
    }
}
