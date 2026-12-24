using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A wall that only blocks one way: objects moving in the negative X
/// direction pass through, and objects moving in the positive X direction are
/// stopped. Tick Flip Direction for the opposite.
///
/// Put this on an object with a Box Collider (Is Trigger off). At startup it
/// adds a slightly wider trigger around the wall, which notices objects just
/// before they touch it and decides whether to let them through.
///
/// Affected Layers and Excluded Tags limit what it acts on. Anything left out
/// passes through both ways, as if the wall weren't there.
///
/// Like any collider, it can only stop objects with a non-kinematic
/// Rigidbody. Kinematic ones, and ones moved by their transform, pass both
/// ways.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class OneWayCollider : MonoBehaviour
{
    [Tooltip("Off: things pass toward negative X and are blocked toward positive X. On: the other way around.")]
    [SerializeField] private bool flipDirection = false;
    [Tooltip("How far out, in units, objects are noticed before they reach the wall. Raise it if fast objects bump into the side they should pass through.")]
    [SerializeField, Min(0.01f)] private float detectionDistance = 0.5f;

    [Header("What It Affects")]
    [Tooltip("Only colliders on these layers can be blocked. Everything else passes through both ways. Goes by the layer of the object the collider is on, which may be a child.")]
    [SerializeField] private LayerMask affectedLayers = ~0;
    [Tooltip("Optional. Anything with one of these tags passes through both ways, even if its layer is affected. The tag can be on the collider's object or on the one with the Rigidbody.")]
    [SerializeField] private string[] excludedTags = new string[0];

    private BoxCollider wall;

    // Excluded colliders currently near the wall.
    private readonly HashSet<Collider> excluded = new HashSet<Collider>();

    private void Awake()
    {
        wall = GetComponent<BoxCollider>();
        if (wall.isTrigger)
        {
            Debug.LogWarning($"OneWayCollider on '{name}': turn off Is Trigger on the Box Collider, or it can't block anything.", this);
        }

        // The size is in local units, so the object's scale is divided out.
        Vector3 scale = transform.lossyScale;
        Vector3 margin = new Vector3(
            2f * detectionDistance / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
            2f * detectionDistance / Mathf.Max(0.0001f, Mathf.Abs(scale.y)),
            2f * detectionDistance / Mathf.Max(0.0001f, Mathf.Abs(scale.z)));

        BoxCollider detector = gameObject.AddComponent<BoxCollider>();
        detector.isTrigger = true;
        detector.center = wall.center;
        detector.size = wall.size + margin;

        // Unity skips these layers entirely, for both blocking and noticing.
        wall.excludeLayers = ~affectedLayers.value;
        detector.excludeLayers = ~affectedLayers.value;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger) return;

        if (IsExcluded(other))
        {
            excluded.Add(other);
            Physics.IgnoreCollision(wall, other, true);
            return;
        }

        // Whichever side it arrives from decides whether it may pass.
        float side = other.bounds.center.x - wall.bounds.center.x;
        bool mayPass = flipDirection ? side < 0f : side > 0f;
        Physics.IgnoreCollision(wall, other, mayPass);
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.isTrigger || excluded.Contains(other)) return;

        // Solid again as soon as it's all the way through, so it can't be
        // pushed straight back.
        bool isThrough = flipDirection
            ? other.bounds.min.x > wall.bounds.max.x
            : other.bounds.max.x < wall.bounds.min.x;
        if (isThrough) Physics.IgnoreCollision(wall, other, false);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.isTrigger) return;

        excluded.Remove(other);
        Physics.IgnoreCollision(wall, other, false);
    }

    private bool IsExcluded(Collider other)
    {
        Rigidbody body = other.attachedRigidbody;
        foreach (string excludedTag in excludedTags)
        {
            if (string.IsNullOrEmpty(excludedTag)) continue;
            if (other.tag == excludedTag || (body != null && body.tag == excludedTag)) return true;
        }
        return false;
    }
}