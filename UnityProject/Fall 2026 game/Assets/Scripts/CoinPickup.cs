using UnityEngine;

/// <summary>
/// Coin pickup prefab. Left adds 1 coin to the universal total. The other
/// directions have no effect.
///
/// Every input makes the coin fly to the matching Coin point in
/// PickupWaypointRegistry and despawn when it arrives (see
/// FlyAndDespawnPickup). The coin is collected instantly on Left; only the
/// despawn is delayed.
/// </summary>
public class CoinPickup : FlyAndDespawnPickup, IZoneInteractable
{
    [Header("Flight Per Destination")]
    [SerializeField] private ExitFlight leftFlight = new ExitFlight();
    [SerializeField] private ExitFlight upFlight = new ExitFlight();
    [SerializeField] private ExitFlight downFlight = new ExitFlight();
    [SerializeField] private ExitFlight rightFlight = new ExitFlight();

    [Header("Sound")]
    [Tooltip("Played when the player deflects (Right) this and it actually connects. Leave empty for no sound.")]
    [SerializeField] private SfxCue deflectSfx;
    [Tooltip("Played when the player collects (Left) this coin. Leave empty for no sound.")]
    [SerializeField] private SfxCue collectSfx;
    [Tooltip("Played when the player swipes Up on this coin and it actually connects. Leave empty for no sound.")]
    [SerializeField] private SfxCue upSfx;
    [Tooltip("Played when the player swipes Down on this coin and it actually connects. Leave empty for no sound.")]
    [SerializeField] private SfxCue downSfx;

    [Header("Coins")]
    [Tooltip("Coins earned per coin while BOTH characters are alive. With only one alive, a coin is worth 1.")]
    [SerializeField, Min(1)] private int bothAliveCoins = 2;

    private static PickupWaypointRegistry Waypoints => PickupWaypointRegistry.Instance;

    public void OnLeftAction()
    {
        if (!TryBeginUse()) return;

        SfxPlayer.Play(collectSfx);

        if (CoinManager.Instance != null)
        {
            CoinManager.Instance.AddCoins(BothCharactersAlive() ? bothAliveCoins : 1);
        }
        else
        {
            Debug.LogWarning("CoinPickup: No CoinManager found in scene.");
        }

        ExitTo(Waypoints != null ? Waypoints.CoinLeftPoint : null, leftFlight);
    }

    // Both characters must exist and have hearts left. A character that
    // has been destroyed counts as not alive.
    private static bool BothCharactersAlive()
    {
        CharacterRegistry registry = CharacterRegistry.Instance;
        if (registry == null) return false;

        CharacterHealth a = registry.Character1;
        CharacterHealth b = registry.Character2;
        return a != null && b != null && !a.IsDead && !b.IsDead;
    }

    public void OnUpAction()
    {
        if (!TryBeginUse()) return;

        SfxPlayer.Play(upSfx);

        ExitTo(Waypoints != null ? Waypoints.CoinUpPoint : null, upFlight);
    }

    public void OnDownAction()
    {
        if (!TryBeginUse()) return;

        SfxPlayer.Play(downSfx);

        ExitTo(Waypoints != null ? Waypoints.CoinDownPoint : null, downFlight);
    }

    public void OnRightAction()
    {
        if (!TryBeginUse()) return;

        SfxPlayer.Play(deflectSfx);

        ExitTo(Waypoints != null ? Waypoints.CoinRightPoint : null, rightFlight);
    }
}