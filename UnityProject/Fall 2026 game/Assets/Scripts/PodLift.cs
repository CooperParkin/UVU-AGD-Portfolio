using System.Collections;
using UnityEngine;

/// <summary>
/// Raises a physics object (a "pod") along world Y, holds it there, and
/// lets it fall again when released.
///
/// Lift(): turns gravity off, makes the pod kinematic, and moves it up by
/// Lift Amount over Lift Duration seconds, then holds it there.
/// Release(): restores the pod's original kinematic setting and turns
/// gravity back on, so it falls.
///
/// Safe to call from several sources at once: every Lift() must be matched
/// by a Release(), and the pod only falls once the last one has been
/// released. The lift is relative to wherever the pod is when Lift() is
/// first called.
///
/// Capture: once an enemy bites this pod while its character is on their
/// last heart, it can't be lifted out of the enemy's mouth any more. If the
/// pod was already in the air when the killing hit landed, the enemy grabs
/// it and carries it off (see CarryOff, called by CharacterZone).
///
/// Put this on a GameObject that has a 3D Rigidbody, then assign it to the
/// matching slot (Pod Up or Pod Down) on PickupWaypointRegistry.
/// </summary>
public class PodLift : MonoBehaviour
{
    private static readonly WaitForFixedUpdate WaitForFixed = new WaitForFixedUpdate();

    [Header("Lift")]
    [Tooltip("How far the pod rises along world Y. Use a negative value to move it down instead.")]
    [SerializeField] private float liftAmount = 0.82f;
    [Tooltip("Seconds the rise takes.")]
    [SerializeField] private float liftDuration = 0.2f;
    [Tooltip("Easing for the rise. Left to right is progress through the lift, bottom to top is how far along it is.")]
    [SerializeField] private AnimationCurve easeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Capture")]
    [Tooltip("Seconds it takes to move into the enemy's mouth, when an enemy kills the character while the pod is lifted.")]
    [SerializeField, Min(0.01f)] private float grabSeconds = 0.12f;

    private Rigidbody rb;
    private Enemy bittenBy;
    private bool isCarried;
    private float restingY;
    private bool originalKinematic;
    private int holdCount;
    private Coroutine liftRoutine;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            originalKinematic = rb.isKinematic;
        }
    }

    /// <summary>True once an enemy has this pod. It can't be lifted or healed from then on.</summary>
    public bool IsCaptured => isCarried || bittenBy != null;

    private void OnCollisionEnter(Collision collision)
    {
        if (IsCaptured) return;

        Enemy enemy = collision.collider.GetComponentInParent<Enemy>();

        // An enemy that has already done its damage took a battery, not the
        // character. The pod can still bump into it while dropping down.
        if (enemy == null || enemy.HasDealtDamage) return;

        // Only a bite from the side counts, not landing on top of an enemy.
        if (collision.contactCount == 0 || Mathf.Abs(collision.GetContact(0).normal.y) > 0.7f) return;

        CharacterHealth character = FindCharacter();
        if (character != null && character.CurrentHearts == 1)
        {
            // Physics does the dragging from here, as usual.
            bittenBy = enemy;
        }
    }

    // The character this pod belongs to, going by which slot it fills in the
    // waypoint registry.
    private CharacterHealth FindCharacter()
    {
        PickupWaypointRegistry waypoints = PickupWaypointRegistry.Instance;
        CharacterRegistry characters = CharacterRegistry.Instance;
        if (waypoints == null || characters == null) return null;

        if (waypoints.PodUp == this) return characters.Character1;
        if (waypoints.PodDown == this) return characters.Character2;
        return null;
    }

    /// <summary>
    /// Called when an enemy kills the character. If the enemy is already
    /// dragging the pod this does nothing. Otherwise the pod was lifted out
    /// of reach, so it's moved into the enemy's mouth and carried off.
    /// </summary>
    public void CarryOff(Enemy enemy, Collider enemyCollider)
    {
        if (IsCaptured || enemy == null || !isActiveAndEnabled) return;

        // Not lifted: the enemy is about to push it away by itself.
        if (holdCount <= 0) return;

        isCarried = true;
        if (liftRoutine != null)
        {
            StopCoroutine(liftRoutine);
            liftRoutine = null;
        }
        StartCoroutine(CarryRoutine(enemy, enemyCollider));
    }

    private IEnumerator CarryRoutine(Enemy enemy, Collider enemyCollider)
    {
        Rigidbody enemyBody = enemy.GetComponentInParent<Rigidbody>();
        Vector3 enemyPosition = enemyBody != null ? enemyBody.position : enemy.transform.position;
        Vector3 podPosition = rb != null ? rb.position : transform.position;
        Vector3 startOffset = podPosition - enemyPosition;

        // Just in front of the enemy, back at the height it was lifted from.
        Vector3 mouthOffset = startOffset;
        mouthOffset.y = restingY - enemyPosition.y;
        if (TryGetFrontEdge(out float podRightEdge) && enemyCollider != null)
        {
            mouthOffset.x += enemyCollider.bounds.min.x - podRightEdge;
        }

        float elapsed = 0f;
        while (enemy != null)
        {
            yield return WaitForFixed;
            if (enemy == null) break;

            elapsed += Time.fixedDeltaTime;
            enemyPosition = enemyBody != null ? enemyBody.position : enemy.transform.position;
            MoveTo(enemyPosition + Vector3.Lerp(startOffset, mouthOffset, elapsed / grabSeconds));
        }

        // The enemy was removed off screen, so this goes with it.
        Destroy(gameObject);
    }

    // The side of the pod that faces oncoming enemies.
    private bool TryGetFrontEdge(out float x)
    {
        x = float.MinValue;
        foreach (Collider col in GetComponentsInChildren<Collider>())
        {
            if (!col.isTrigger) x = Mathf.Max(x, col.bounds.max.x);
        }
        return x > float.MinValue;
    }

    /// <summary>Raises the pod and holds it. Must be matched by a Release().</summary>
    public void Lift()
    {
        holdCount++;

        // Already raised, or already rising for an earlier caller.
        if (holdCount > 1 || IsCaptured) return;

        restingY = transform.position.y;

        if (rb != null)
        {
            // Velocity is zeroed first because Unity warns if you set it on
            // a kinematic body.
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        liftRoutine = StartCoroutine(LiftRoutine());
    }

    /// <summary>Lets go of one Lift(). Once none are left, the pod falls under gravity.</summary>
    public void Release()
    {
        if (holdCount <= 0) return;

        holdCount--;

        // Another caller still needs the pod raised.
        if (holdCount > 0) return;

        // An enemy has it now, so it no longer drops back down.
        if (isCarried) return;

        if (liftRoutine != null)
        {
            StopCoroutine(liftRoutine);
            liftRoutine = null;
        }

        if (rb != null)
        {
            rb.isKinematic = originalKinematic;
            rb.useGravity = true;

            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }

    private IEnumerator LiftRoutine()
    {
        Vector3 start = transform.position;
        Vector3 end = start + Vector3.up * liftAmount;
        float duration = Mathf.Max(0.01f, liftDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            yield return WaitForFixed;

            elapsed += Time.fixedDeltaTime;
            float progress = easeCurve.Evaluate(Mathf.Clamp01(elapsed / duration));
            MoveTo(Vector3.LerpUnclamped(start, end, progress));
        }

        MoveTo(end);
        liftRoutine = null;
    }

    private void MoveTo(Vector3 position)
    {
        // MovePosition on a kinematic body carries anything resting on it,
        // instead of teleporting out from under it.
        if (rb != null)
        {
            rb.MovePosition(position);
        }
        else
        {
            transform.position = position;
        }
    }
}