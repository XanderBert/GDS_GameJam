using UnityEngine;

// Sizes the orthographic camera so the background sprite always fills the screen.
[RequireComponent(typeof(Camera))]
public class CameraFitBackground : MonoBehaviour
{
    [SerializeField] SpriteRenderer background;

    Camera _camera;

    void Awake()
    {
        _camera = GetComponent<Camera>();
        _camera.orthographic = true;
    }

    void LateUpdate()
    {
        if (background == null) return;

        Bounds bounds = background.bounds;
        float sizeToFitHeight = bounds.extents.y;
        float sizeToFitWidth = bounds.extents.x / _camera.aspect;
        _camera.orthographicSize = Mathf.Min(sizeToFitHeight, sizeToFitWidth);

        Vector3 position = transform.position;
        transform.position = new Vector3(bounds.center.x, bounds.center.y, position.z);
    }
}
