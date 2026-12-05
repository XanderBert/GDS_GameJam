using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Grab burnables with the mouse, drag them around on a springy tingy bingy joint and fling flang flung them on release.
public class FuelGrabber : MonoBehaviour
{
    [SerializeField] Camera worldCamera;

    [Tooltip("How far from the cursor a burnable can still be grabbed.")]
    [Min(0f)] [SerializeField] float grabRadius = 0.30f;

    [Header("Drag spring")]
    [Tooltip("How snappy the held burnable follows the cursor.")]
    [SerializeField] float frequency = 6f;
    [Range(0f, 1f)] [SerializeField] float dampingRatio = 0.6f;
    
    [Tooltip("Pulling force per kg of the burnable.")]
    [SerializeField] float maxForcePerMass = 600f;

    [Header("Throw")]
    [Tooltip("Release velocity multiplier, makes flicks feel strong.")]
    [SerializeField] float throwBoost = 1.25f;
    [SerializeField] float maxThrowSpeed = 28f;
    [Tooltip("Extra spin given on release")]
    [SerializeField] float throwSpin = 25f;

    readonly List<Collider2D> _hits = new List<Collider2D>();
    Burnable _hovered;
    Burnable _held;
    TargetJoint2D _joint;

    void Awake()
    {
        if (worldCamera == null) worldCamera = Camera.main;
    }

    void Update()
    {
        // Get mouse
        var mouse = Mouse.current;
        
        // if oopsie, drop it
        if (mouse == null || worldCamera == null || Time.timeScale == 0f)
        {
            if (_held != null) Drop();
            return;
        }
        
        // Get world position
        Vector2 cursor = worldCamera.ScreenToWorldPoint(mouse.position.ReadValue());

        // if we are not holding anything check what is the closest thing in our mouse radius
        if (_held == null) UpdateHover(cursor);

        // Grab the cloesest thing if we press the mouse
        if (mouse.leftButton.wasPressedThisFrame && _hovered != null) Grab(_hovered, cursor);
        
        // If we grabbed or already holding something
        if (_held != null)
        {
            // The fire might have taken it out of our hands.
            if (!_held || _held.IsBurning) { Drop(); return; }

            // attach to our cursor pos
            _joint.target = cursor;
            if (!mouse.leftButton.isPressed) Throw();
        }
    }

    void UpdateHover(Vector2 cursor)
    {
        Burnable best = null;
        float bestDistance = float.MaxValue;

        // get objects around cursor.
        int count = Physics2D.OverlapCircle(cursor, grabRadius, ContactFilter2D.noFilter, _hits);
        for (int i = 0; i < count; i++)
        {
            // Check if its a burnable 
            var burnable = _hits[i].GetComponentInParent<Burnable>();
            if (burnable == null || !burnable.CanBeGrabbed) continue;
            
            // Get the closest object
            float distance = _hits[i].OverlapPoint(cursor) ? 0f : Vector2.Distance(cursor, _hits[i].ClosestPoint(cursor));
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = burnable;
            }
        }
        
        
        // Set hovered
        if (best == _hovered) return;
        if (_hovered != null) _hovered.SetHovered(false);
        _hovered = best;
        if (_hovered != null) _hovered.SetHovered(true);
    }

    void Grab(Burnable burnable, Vector2 cursor)
    {
        // Setup what we hold
        _held = burnable;
        _hovered.SetHovered(false);
        _hovered = null;
        
        // Create a new joint
        _joint = burnable.gameObject.AddComponent<TargetJoint2D>();
        _joint.autoConfigureTarget = false;
        
        // Hold it where it was clicked, so it swings naturally around that point.
        _joint.anchor = burnable.transform.InverseTransformPoint(cursor);
        _joint.target = cursor;
        _joint.frequency = frequency;
        _joint.dampingRatio = dampingRatio;
        _joint.maxForce = maxForcePerMass * burnable.Body.mass;

        burnable.Grab();
    }

    void Throw()
    {
        var body = _held.Body;
        Vector2 velocity = Vector2.ClampMagnitude(body.linearVelocity * throwBoost, maxThrowSpeed);
        body.linearVelocity = velocity;
        body.angularVelocity += -Mathf.Sign(velocity.x) * velocity.magnitude * throwSpin;

        Drop();
    }

    void Drop()
    {
        // Destroy joint!!!! joint is bad for you!
        if (_joint != null) Destroy(_joint);
        if (_held != null) _held.Release();
        _joint = null;
        _held = null;
    }
}
