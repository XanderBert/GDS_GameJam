using UnityEngine;
using UnityEngine.UI;

// Full screen frost vignette that fades in as the fire runs low, and freezes the whole screen once it is out.
public class ColdVignette : MonoBehaviour
{
    [SerializeField] Sprite coldSprite;
    [SerializeField] Fireplace fireplace;

    [Tooltip("How fast the vignette follows the fire (alpha per second).")]
    [Min(0f)] [SerializeField] float fadeSpeed = 2.5f;
    [Range(0f, 1f)] [SerializeField] float maxAlpha = 0.75f;

    Image _image;
    float _alpha;

    void Awake()
    {
        // Get them fireplace
        if (fireplace == null) fireplace = FindFirstObjectByType<Fireplace>();
        
        
        var canvasObject = new GameObject("ColdVignetteCanvas");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var imageObject = new GameObject("Cold");
        imageObject.transform.SetParent(canvasObject.transform, false);
        _image = imageObject.AddComponent<Image>();
        _image.sprite = coldSprite;
        _image.raycastTarget = false;

        var rect = _image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        _alpha = TargetAlpha();
        Apply();
    }

    void Update()
    {
        // Unscaled so it still fades in once the game is over and time is frozen.
        _alpha = Mathf.MoveTowards(_alpha, TargetAlpha(), fadeSpeed * Time.unscaledDeltaTime);
        Apply();
    }

    // Mirrors the fire's heat, the same value that sizes the flames.
    float TargetAlpha()
    {
        if (fireplace == null) return 0f;
        if (fireplace.IsOut) return 1f;

        float cold = 1f - fireplace.Heat;
        return cold * cold * maxAlpha;
    }

    void Apply()
    {
        var color = _image.color;
        color.a = _alpha;
        _image.color = color;
    }
}
