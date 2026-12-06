using UnityEngine;

// Keeps a sprite a fixed distance from the left or right edge of the camera view,
// so it stays fully on screen whatever the window shape crops away.
[DefaultExecutionOrder(500)] // after CameraFitBackground, before Juice adds shake
[RequireComponent(typeof(SpriteRenderer))]
public class PinToScreenEdge : MonoBehaviour
{
    [SerializeField] Camera worldCamera;
    [SerializeField] bool rightEdge;

    [Tooltip("World units between the screen edge and the sprite's edge.")]
    [SerializeField] float margin = 0.3f;

    SpriteRenderer _renderer;

    void Awake()
    {
        if (worldCamera == null) worldCamera = Camera.main;
        _renderer = GetComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {
        if (worldCamera == null) return;

        float halfView = worldCamera.orthographicSize * worldCamera.aspect;
        float halfSprite = _renderer.bounds.extents.x;
        float centerX = worldCamera.transform.position.x;

        Vector3 position = transform.position;
        position.x = rightEdge
            ? centerX + halfView - margin - halfSprite
            : centerX - halfView + margin + halfSprite;
        transform.position = position;
    }
}
