using System.Collections.Generic;
using UnityEngine;

// A handful of looping sparkle animations that hop to a new random spot every loop, so whatever they surround keeps glittering.
public class SparkleSwarm : MonoBehaviour
{
    readonly List<Animator> _sparkles = new List<Animator>();
    readonly List<int> _loops = new List<int>();
    Vector2 _radius;

    public static SparkleSwarm Create(Transform parent, GameObject prefab, int count, float scale, Vector2 radius, int sortingOrder)
    {
        var swarm = new GameObject("Sparkles").AddComponent<SparkleSwarm>();
        swarm.transform.SetParent(parent, false);
        // World sized, whatever the scale of the thing it follows.
        Vector3 parentScale = parent.lossyScale;
        swarm.transform.localScale = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f);
        swarm._radius = radius;

        for (int i = 0; i < count; i++)
        {
            var sparkle = Instantiate(prefab, swarm.transform);
            sparkle.transform.localScale *= scale;
            foreach (var spriteRenderer in sparkle.GetComponentsInChildren<SpriteRenderer>())
                spriteRenderer.sortingOrder = sortingOrder;

            var animator = sparkle.GetComponentInChildren<Animator>();
            // Start each one somewhere else in its loop so they don't blink in sync.
            if (animator != null) animator.Play(0, 0, Random.value);

            swarm._sparkles.Add(animator);
            swarm._loops.Add(0);
            swarm.Hop(sparkle.transform);
        }
        return swarm;
    }

    void Update()
    {
        for (int i = 0; i < _sparkles.Count; i++)
        {
            var animator = _sparkles[i];
            if (animator == null) continue;

            int loop = Mathf.FloorToInt(animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
            if (loop == _loops[i]) continue;

            _loops[i] = loop;
            Hop(animator.transform);
        }
    }

    void Hop(Transform sparkle)
    {
        Vector2 offset = Random.insideUnitCircle;
        sparkle.localPosition = new Vector3(offset.x * _radius.x, offset.y * _radius.y, 0f);
        sparkle.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-30f, 30f));
    }
}
