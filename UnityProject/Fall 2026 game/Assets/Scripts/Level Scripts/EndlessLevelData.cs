using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A single prefab option within a lane's pool, with a relative weight
/// controlling how often it's picked compared to the pool's other options.
/// </summary>
[System.Serializable]
public class WeightedPrefab
{
    public GameObject prefab;

    [Min(0.01f)]
    [Tooltip("Relative likelihood of this prefab being picked vs. others in the same pool. E.g. a weight of 3 is picked 3x as often as a weight of 1. Not a percentage — only relative to the other weights in this pool.")]
    public float weight = 1f;
}

/// <summary>
/// Rules for one lane's random spawning in endless mode: which prefabs can
/// appear there (each with its own relative weight), and how often
/// something spawns at all.
/// </summary>
[System.Serializable]
public class LanePool
{
    [Tooltip("Weighted prefab options for this lane. Leave empty to never spawn anything here (e.g. a lane you don't want active in this endless config).")]
    public List<WeightedPrefab> prefabPool = new List<WeightedPrefab>();

    [Range(0f, 1f)]
    [Tooltip("Chance (0-1) that this lane spawns something at each spawn check. Lower values create more gaps/empty lanes.")]
    public float spawnChance = 0.5f;
}

/// <summary>
/// Config asset for endless mode: per-lane prefab pools and spawn chances,
/// plus how often (in beats) a spawn decision is made. Unlike LevelData,
/// there's no fixed chart — EndlessLevelSequencer rolls new spawns
/// procedurally for as long as the level runs.
/// </summary>
[CreateAssetMenu(fileName = "NewEndlessLevelData", menuName = "Rhythm Game/Endless Level Data")]
public class EndlessLevelData : ScriptableObject
{
    [Header("Lane Rules")]
    public LanePool topLane;
    public LanePool middleLane;
    public LanePool bottomLane;

    [Header("Timing")]
    [Tooltip("How many beats between each spawn decision (checked independently per lane).")]
    public float beatsPerSpawnCheck = 2f;

    [Header("Fair Spawning")]
    [Tooltip("Guarantees the level is always survivable for a player who uses batteries well. Turn off for the old, purely random spawning.")]
    public bool fairSpawning = true;

    [Min(1)]
    [Tooltip("The lowest health a player making good choices can be pushed to at the START of a run. Higher is more relaxed.")]
    public int lowestHealthAtStart = 3;

    [Min(1)]
    [Tooltip("Same, but at full difficulty (after Ramp Beats). 2 leaves room for one mistake at the worst moment, 1 leaves none.")]
    public int lowestHealthAtFullDifficulty = 2;

    [Min(1f)]
    [Tooltip("The health the level hovers around at the START of a run, for a player making good choices. Below this, batteries get more common and enemies ease off. Above it, the opposite.")]
    public float typicalHealthAtStart = 4f;

    [Min(1f)]
    [Tooltip("Same, but at full difficulty. Keep it above Lowest Health At Full Difficulty.")]
    public float typicalHealthAtFullDifficulty = 3.5f;

    [Range(0.05f, 1f)]
    [Tooltip("The most of the middle lane's spawn checks that batteries may take up at the START of a run. This also limits enemies, since there can only be as many as the batteries can keep up with. Lower means calmer, with more room for coins and hazards.")]
    public float maxBatteryShareAtStart = 0.45f;

    [Range(0.05f, 1f)]
    [Tooltip("Same, but at full difficulty. This is the main control for how intense the level gets.")]
    public float maxBatteryShareAtFullDifficulty = 0.65f;

    [Min(0f)]
    [Tooltip("Once the player has been behind (from wasted batteries or avoidable hits) for this many beats, they get one extra battery to catch up. Lower is more forgiving. 0 means mistakes are never forgiven.")]
    public float beatsPerForgivenMistake = 16f;

    [Min(0f)]
    [Tooltip("Extra seconds allowed for the player to react and swipe a battery, on top of its flight time.")]
    public float reactionSeconds = 0.35f;

    [Header("Difficulty Ramp")]
    [Min(0f)]
    [Tooltip("How many beats it takes to reach full difficulty. 0 means full difficulty from the start.")]
    public float rampBeats = 240f;

    [Min(0f)]
    [Tooltip("Multiplies the top and bottom Spawn Chance at full difficulty. 1 leaves it unchanged. Enemies are still limited by what the batteries can keep up with (see Max Battery Share).")]
    public float enemyChanceAtFullDifficulty = 1.5f;

    [Header("Speed Up")]
    [Min(0f)]
    [Tooltip("How much faster the whole game gets each time, song included, as a percentage of the original speed. With 3, the game runs at 103%, then 106%, then 109%... 0 turns speeding up off.")]
    public float speedUpPercent = 3f;

    [Min(0f)]
    [Tooltip("The most the game can speed up in total. With 30, it never goes above 130% speed.")]
    public float maxSpeedUpPercent = 30f;

    [Min(1f)]
    [Tooltip("Real seconds of play between speed-ups. Time spent paused doesn't count.")]
    public float secondsBetweenSpeedUps = 30f;

    [Min(0f)]
    [Tooltip("Real seconds each speed-up takes to ease in, so the song glides up instead of jumping.")]
    public float speedUpEaseSeconds = 1f;
}