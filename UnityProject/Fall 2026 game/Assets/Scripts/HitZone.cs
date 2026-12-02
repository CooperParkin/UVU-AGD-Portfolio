using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// The single universal zone in the middle of the screen. Tracks which
/// IZoneInteractable objects are currently inside it, and routes the
/// player's Up/Down input to whatever's there via TryUp() / TryDown().
///
/// Setup: put this on a GameObject with a 3D Collider set to "Is Trigger",
/// positioned/scaled to cover the middle-of-screen zone. Only one of these
/// should exist in the scene.
/// </summary>
[RequireComponent(typeof(Collider))]
public class HitZone : MonoBehaviour
{
    [Tooltip("Only objects with this tag are considered interactable here. Leave blank to accept any object with an IZoneInteractable component.")]
    [SerializeField] private string requiredTag = "";

    private readonly List<IZoneInteractable> objectsInZone = new List<IZoneInteractable>();

    private void Reset()
    {
        // Make sure the collider is set up as a trigger by default.
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag)) return;

        IZoneInteractable interactable = other.GetComponent<IZoneInteractable>();
        if (interactable != null && !objectsInZone.Contains(interactable))
        {
            objectsInZone.Add(interactable);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        IZoneInteractable interactable = other.GetComponent<IZoneInteractable>();
        if (interactable != null)
        {
            objectsInZone.Remove(interactable);
        }
    }

    /// <summary>Calls OnUpAction() on whatever's currently in the zone. Returns true if something was there.</summary>
    public bool TryUp()
    {
        IZoneInteractable target = GetCurrentTarget();
        if (target == null) return false;

        target.OnUpAction();
        return true;
    }

    /// <summary>Calls OnDownAction() on whatever's currently in the zone. Returns true if something was there.</summary>
    public bool TryDown()
    {
        IZoneInteractable target = GetCurrentTarget();
        if (target == null) return false;

        target.OnDownAction();
        return true;
    }

    /// <summary>Calls OnLeftAction() on whatever's currently in the zone. Returns true if something was there.</summary>
    public bool TryLeft()
    {
        IZoneInteractable target = GetCurrentTarget();
        if (target == null) return false;

        target.OnLeftAction();
        return true;
    }

    /// <summary>Calls OnRightAction() on whatever's currently in the zone. Returns true if something was there.</summary>
    public bool TryRight()
    {
        IZoneInteractable target = GetCurrentTarget();
        if (target == null) return false;

        target.OnRightAction();
        return true;
    }

    /// <summary>
    /// True if something inside the zone is part of the given object (the
    /// object itself or one of its children). Used by the tutorial to know a
    /// prefab can really be acted on. Only called while a tutorial stop is
    /// active, so it costs nothing the rest of the time.
    /// </summary>
    public bool ContainsWithin(Transform root)
    {
        if (root == null) return false;

        for (int i = 0; i < objectsInZone.Count; i++)
        {
            MonoBehaviour behaviour = objectsInZone[i] as MonoBehaviour;
            if (behaviour != null && behaviour.isActiveAndEnabled && behaviour.transform.IsChildOf(root))
            {
                return true;
            }
        }
        return false;
    }

    private IZoneInteractable GetCurrentTarget()
    {
        // Clean up any destroyed entries, and any whose component has been
        // disabled. An object that has already been used but is still alive
        // (like a heart mid-flight) disables itself, and shouldn't keep
        // absorbing inputs meant for the next object in the zone.
        objectsInZone.RemoveAll(o =>
        {
            MonoBehaviour behaviour = o as MonoBehaviour;
            return behaviour == null || !behaviour.isActiveAndEnabled;
        });

        if (objectsInZone.Count == 0) return null;

        // Targets whichever object entered the zone first.
        return objectsInZone[0];
    }
}