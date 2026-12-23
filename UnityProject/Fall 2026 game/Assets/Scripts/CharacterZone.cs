using UnityEngine;

/// <summary>
/// Marks the end of a lane. For Top/Bottom, damages the corresponding
/// character when an Enemy reaches it (the enemy is NOT destroyed here —
/// place a DespawnZone further along the lane to remove it). For Middle,
/// triggers game over when
/// a HazardPickup reaches it (i.e. the player let a hazard get all the way
/// through without hitting it), and starts the princess moving, using the
/// hazard's princess settings. The hazard keeps moving (it isn't
/// destroyed). Automatic on contact — no player input involved, unlike
/// HitZone.
///
/// Setup: put this on a GameObject with a 3D Collider set to "Is Trigger",
/// positioned at the far end of the lane. Set Target Character to match
/// which lane it's on. As with any trigger detection against a
/// transform.Translate-moved object, either this GameObject or the
/// spawned prefab needs a Rigidbody (Is Kinematic is fine) for
/// OnTriggerEnter to fire at all.
/// </summary>
[RequireComponent(typeof(Collider))]
public class CharacterZone : MonoBehaviour
{
    public enum CharacterSlot { Top, Bottom, Middle }

    [Tooltip("Which zone this is. Top/Bottom damage that character on Enemy contact. Middle triggers game over on HazardPickup contact.")]
    [SerializeField] private CharacterSlot targetCharacter;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (targetCharacter == CharacterSlot.Middle)
        {
            HandleHazardCollision(other);
        }
        else
        {
            HandleEnemyCollision(other);
        }
    }

    private void HandleEnemyCollision(Collider other)
    {
        Enemy enemy = other.GetComponent<Enemy>();
        if (enemy == null || enemy.HasDealtDamage) return;

        CharacterHealth target = GetTargetCharacter();
        if (target != null)
        {
            bool wasAlive = !target.IsDead;
            target.TakeDamage(enemy.DamageAmount);

            // If a battery had just lifted them out of the enemy's reach,
            // this makes sure they still get dragged away.
            if (wasAlive && target.IsDead)
            {
                PodLift pod = GetPod();
                if (pod != null) pod.CarryOff(enemy, other);
            }
        }
        else
        {
            Debug.LogWarning("CharacterZone: No target CharacterHealth found via CharacterRegistry.");
        }

        // The enemy keeps moving after the hit; a separate DespawnZone
        // removes it. Mark it so it can't deal damage a second time.
        enemy.MarkDamageDealt();
    }

    private void HandleHazardCollision(Collider other)
    {
        HazardPickup hazard = other.GetComponent<HazardPickup>();

        // A hazard the player already acted on is just flying to its exit
        // point, so it shouldn't count as one that slipped through.
        if (hazard == null || hazard.HasBeenUsed) return;

        if (GameOverManager.Instance == null)
        {
            Debug.LogWarning("CharacterZone: No GameOverManager found in scene.");
            return;
        }

        // A second hazard arriving during the slowdown shouldn't restart the
        // princess.
        bool alreadyGameOver = GameOverManager.Instance.IsGameOver;

        GameOverManager.Instance.TriggerGameOver("A hazard reached the end of the middle lane.");

        if (!alreadyGameOver)
        {
            hazard.StartPrincessMove();
        }

        // The hazard is NOT destroyed here. It keeps moving and is slowed
        // down along with everything else by the game over slowdown.
    }

    private PodLift GetPod()
    {
        PickupWaypointRegistry waypoints = PickupWaypointRegistry.Instance;
        if (waypoints == null) return null;

        return targetCharacter == CharacterSlot.Top ? waypoints.PodUp : waypoints.PodDown;
    }

    private CharacterHealth GetTargetCharacter()
    {
        if (CharacterRegistry.Instance == null) return null;

        return targetCharacter == CharacterSlot.Top
            ? CharacterRegistry.Instance.Character1
            : CharacterRegistry.Instance.Character2;
    }
}