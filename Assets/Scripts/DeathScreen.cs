using UnityEngine;
using UnityEngine.UI;

// Full screen picture of what killed you. Builds its own canvas, so nothing has to be set up in the scene.
public class DeathScreen : MonoBehaviour
{
    const float FadeTime = 0.6f;

    Image _image;
    float _alpha;

    public static DeathScreen Show(Sprite sprite)
    {
        if (sprite == null) return null;

        var screen = new GameObject("DeathScreen").AddComponent<DeathScreen>();
        screen.Build(sprite);
        return screen;
    }

    void Build(Sprite sprite)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200; // above the cold vignette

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

    // Unscaled: the game is frozen by the time this shows.
    void Update()
    {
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
