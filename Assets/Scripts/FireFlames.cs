using System.Collections.Generic;
using UnityEngine;

// Stacks flame layers over the fireplace
// Layers grow in and shrink out, and their size follows how bright the fire is.
public class FireFlames : MonoBehaviour
{
    [SerializeField] SpriteRenderer layerTemplate;
    [Min(1)] [SerializeField] int maxLayers = 5;

    [Tooltip("How far the outermost layers sit from the center.")]
    [Min(0f)] [SerializeField] float horizontalSpread = 0.1f;

    [Tooltip("Outer layers are this much smaller than the center one.")]
    [Range(0f, 1f)] [SerializeField] float outerLayerShrink = 0.25f;

    [Header("Size")]
    [Tooltip("Total light power at which the flames reach max scale.")]
    [Min(0.01f)] [SerializeField] float fullLightPower = 10f;
    [SerializeField] float minScale = 0.25f;
    [SerializeField] float maxScale = 0.45f;
    [Tooltip("Scale change per second when growing in or shrinking out.")]
    [Min(0.01f)] [SerializeField] float scaleSpeed = 1f;

    readonly List<Transform> _layers = new List<Transform>();
    int _activeCount;
    float _targetScale;

    void Awake()
    {
        layerTemplate.gameObject.SetActive(false);

        for (int i = 0; i < maxLayers; i++)
        {
            var layer = Instantiate(layerTemplate, transform);
            layer.name = $"FlameLayer{i}";

            // Layer 0 in the center, then alternate left/right moving outward.
            int ring = (i + 1) / 2;
            float side = i % 2 == 1 ? -1f : 1f;
            int rings = Mathf.Max(1, maxLayers / 2);
            layer.transform.localPosition = new Vector3(side * horizontalSpread * ring / rings, 0f, 0f);

            // Center layer drawn in front of the outer ones. ( This works somehow? )
            layer.sortingOrder = layerTemplate.sortingOrder + (maxLayers - ring);

            layer.transform.localScale = Vector3.zero;
            _layers.Add(layer.transform);
        }
    }

    // Called by the Fireplace whenever the fuel changes.
    public void SetFire(int fuelCount, float lightPower)
    {
        _activeCount = Mathf.Min(fuelCount, maxLayers);
        _targetScale = Mathf.Lerp(minScale, maxScale, Mathf.Clamp01(lightPower / fullLightPower));
    }

    void Update()
    {
        for (int i = 0; i < _layers.Count; i++)
        {
            var layer = _layers[i];
            int ring = (i + 1) / 2;
            float layerFactor = 1f - outerLayerShrink * ring / Mathf.Max(1, maxLayers / 2);
            float target = i < _activeCount ? _targetScale * layerFactor : 0f;

            float scale = Mathf.MoveTowards(layer.localScale.x, target, scaleSpeed * Time.deltaTime);
            layer.localScale = new Vector3(scale, scale, 1f);

            bool visible = scale > 0f;
            if (layer.gameObject.activeSelf != visible) layer.gameObject.SetActive(visible);
        }
    }
}
