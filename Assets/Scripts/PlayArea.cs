using UnityEngine;

// Solid floor plus walls and ceiling around the camera view, so thrown fuel stays on screen.
// Rebuilt whenever the view changes size.
[RequireComponent(typeof(EdgeCollider2D))]
[DefaultExecutionOrder(500)] // after CameraFitBackground, before Juice adds shake
public class PlayArea : MonoBehaviour
{
    [Tooltip("Uses the main camera if empty.")]
    [SerializeField] Camera worldCamera;

    [Tooltip("World height of the floor things land on.")]
    [SerializeField] float groundY = -4.9f;

    [Tooltip("How far above the top of the screen the ceiling sits, so high throws can leave the view briefly.")]
    [Min(0f)] [SerializeField] float ceilingMargin = 3f;

    [Header("Surface")]
    [Range(0f, 1f)] [SerializeField] float bounciness = 0.2f;
    [Min(0f)] [SerializeField] float friction = 0.7f;

    EdgeCollider2D _edges;
    Rect _builtView;

    void Awake()
    {
        if (worldCamera == null) worldCamera = Camera.main;
        _edges = GetComponent<EdgeCollider2D>();
        _edges.sharedMaterial = new PhysicsMaterial2D("PlayArea") { bounciness = bounciness, friction = friction };
    }

    void LateUpdate()
    {
        if (worldCamera == null) return;

        float height = worldCamera.orthographicSize;
        float width = height * worldCamera.aspect;
        Vector2 center = worldCamera.transform.position;
        var view = new Rect(center.x - width, center.y - height, width * 2f, height * 2f);

        if (Vector2.Distance(view.min, _builtView.min) < 0.01f && Vector2.Distance(view.max, _builtView.max) < 0.01f) return;
        _builtView = view;

        float top = view.yMax + ceilingMargin;
        Vector2 offset = transform.position;
        _edges.points = new[]
        {
            new Vector2(view.xMin, top) - offset,
            new Vector2(view.xMin, groundY) - offset,
            new Vector2(view.xMax, groundY) - offset,
            new Vector2(view.xMax, top) - offset,
            new Vector2(view.xMin, top) - offset,
        };
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.4f, 1f, 0.4f);
        Gizmos.DrawLine(new Vector3(-20f, groundY), new Vector3(20f, groundY));
    }
}
