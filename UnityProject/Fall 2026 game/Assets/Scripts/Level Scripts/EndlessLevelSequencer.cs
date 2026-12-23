using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Drives endless mode: every Beats Per Spawn Check beats, rolls each lane's
/// spawn chance and picks a random prefab from that lane's pool. Runs
/// indefinitely for as long as it's enabled.
///
/// With Fair Spawning on (see EndlessLevelData), every roll is checked by a
/// FairSpawnPlanner before anything spawns. If the enemies rolled couldn't
/// be survived by a player making good choices, the middle lane becomes a
/// battery, or an enemy is held back. Lanes whose character has died stop
/// spawning.
///
/// It also steers the pace: how often batteries appear is worked out from
/// how much damage is coming, so battery weights in the middle lane's pool
/// only matter for choosing between several battery prefabs. All other
/// weights and spawn chances work as usual.
///
/// Finally, it speeds the whole game up in steps as the run goes on (see
/// Speed Up in EndlessLevelData). Everything speeds up together, so spawns
/// stay on the beat.
/// </summary>
public class EndlessLevelSequencer : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private EndlessLevelData levelData;

    [Header("Lane Spawn Points")]
    [SerializeField] private Transform topSpawnPoint;
    [SerializeField] private Transform middleSpawnPoint;
    [SerializeField] private Transform bottomSpawnPoint;

    [Header("Timing")]
    [Tooltip("The X position all lanes should treat as \"arrived\" — typically your HitZone's position.")]
    [SerializeField] private Transform arrivalLineTransform;
    [Tooltip("How many beats a spawned prefab takes to travel to the arrival line.")]
    [SerializeField] private int beatsLeadTime = 4;
    [Tooltip("Beat offset before the very first spawn check.")]
    [SerializeField] private float beatOffset = 4f;

    [Header("Speed Up Notice")]
    [Tooltip("Optional. A UI object (with your text and image inside) that flashes on screen each time the game speeds up. It's hidden the rest of the time. Must not be this object or a parent of it.")]
    [SerializeField] private GameObject speedUpNotice;
    [Tooltip("How many times it flashes before disappearing.")]
    [SerializeField, Min(1)] private int noticeFlashes = 2;
    [Tooltip("How see-through it gets between flashes. 0 is invisible, 1 doesn't fade at all.")]
    [SerializeField, Range(0f, 1f)] private float noticeLowAlpha = 0.5f;
    [Tooltip("Seconds each flash takes.")]
    [SerializeField, Min(0.05f)] private float noticeFlashSeconds = 0.5f;

    [Header("Debugging")]
    [Tooltip("Logs what the fair spawner is thinking at every check. Leave off in builds you ship.")]
    [SerializeField] private bool logDecisions = false;

    private double intervalSeconds;
    private double nextCheckDspTime;
    private bool isScheduled;

    // How long a difference between the player and the ghost has to last
    // before it counts as real.
    private const double SettleSeconds = 0.6;

    // Fair spawning. Index 0 is the top lane, 1 is the bottom lane.
    private FairSpawnPlanner planner;
    private readonly CharacterHealth[] characters = new CharacterHealth[2];
    private readonly int[] hearts = new int[2];
    private readonly double[] favoredSince = new double[2];
    private readonly double[] secondsToHit = new double[2];
    private double runStartDspTime;
    private double behindSince = -1.0;

    // Speeding up.
    private float playedSeconds;
    private float currentSpeed = 1f;
    private float targetSpeed = 1f;
    private Coroutine noticeRoutine;

    private void OnEnable()
    {
        playedSeconds = 0f;
        currentSpeed = 1f;
        targetSpeed = 1f;
        if (speedUpNotice != null) speedUpNotice.SetActive(false);
        isScheduled = false;
        planner = null;
        behindSince = -1.0;
        favoredSince[0] = favoredSince[1] = -1.0;
        TrySchedule();
    }

    private void Update()
    {
        if (!isScheduled)
        {
            TrySchedule();
            if (!isScheduled) return;
        }

        UpdateSpeed();

        double now = PauseManager.CurrentDspTime;
        if (planner != null)
        {
            WatchPlayer(now);
        }

        if (now >= nextCheckDspTime)
        {
            PerformSpawnCheck(now);

            // This is a repeating check (like BeatEventTrigger), so if a
            // hitch causes us to fall behind, skip the missed checks rather
            // than bursting through several spawn rolls at once.
            double missedIntervals = Math.Floor((now - nextCheckDspTime) / intervalSeconds) + 1;
            nextCheckDspTime += missedIntervals * intervalSeconds;
        }
    }

    private void UpdateSpeed()
    {
        if (levelData.speedUpPercent <= 0f || PauseManager.Instance == null || PauseManager.Instance.IsPaused) return;

        // The game over slowdown controls the speed from then on.
        if (GameOverManager.Instance != null && GameOverManager.Instance.IsGameOver) return;

        // Real time, so speed-ups don't come sooner as the game gets faster.
        // Capped so a hitch, or the app being in the background, doesn't count.
        float realSeconds = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        playedSeconds += realSeconds;

        int steps = Mathf.FloorToInt(playedSeconds / Mathf.Max(1f, levelData.secondsBetweenSpeedUps));
        float target = 1f + Mathf.Min(steps * levelData.speedUpPercent, levelData.maxSpeedUpPercent) / 100f;

        // Only when it really gets faster, so not once it's at the maximum.
        if (target > targetSpeed)
        {
            ShowNotice();
        }
        targetSpeed = target;

        if (Mathf.Approximately(currentSpeed, target)) return;

        float mostChange = levelData.speedUpEaseSeconds > 0f
            ? levelData.speedUpPercent / 100f * realSeconds / levelData.speedUpEaseSeconds
            : float.MaxValue;
        currentSpeed = Mathf.MoveTowards(currentSpeed, target, mostChange);
        PauseManager.Instance.SetGameSpeed(currentSpeed);
    }

    private void ShowNotice()
    {
        if (speedUpNotice == null) return;

        if (noticeRoutine != null) StopCoroutine(noticeRoutine);
        noticeRoutine = StartCoroutine(NoticeRoutine());
    }

    private IEnumerator NoticeRoutine()
    {
        // A CanvasGroup fades everything inside the object together.
        CanvasGroup group = speedUpNotice.GetComponent<CanvasGroup>();
        if (group == null) group = speedUpNotice.AddComponent<CanvasGroup>();

        // So it can't get in the way of the pause button.
        group.blocksRaycasts = false;
        group.alpha = noticeLowAlpha;
        speedUpNotice.SetActive(true);

        // Goes from low to full and back once per flash. Uses game time, so
        // it holds still while paused.
        float duration = noticeFlashes * noticeFlashSeconds;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            if (GameOverManager.Instance != null && GameOverManager.Instance.IsGameOver) break;

            float brightness = 0.5f - 0.5f * Mathf.Cos(elapsed / noticeFlashSeconds * 2f * Mathf.PI);
            group.alpha = Mathf.Lerp(noticeLowAlpha, 1f, brightness);
            yield return null;
        }

        speedUpNotice.SetActive(false);
        noticeRoutine = null;
    }

    private void TrySchedule()
    {
        if (BeatManager.Instance == null || !BeatManager.Instance.IsRunning || levelData == null) return;

        double secPerBeat = 60.0 / BeatManager.Instance.Bpm;
        intervalSeconds = Math.Max(0.001, levelData.beatsPerSpawnCheck * secPerBeat);

        nextCheckDspTime = BeatManager.Instance.StartDspTime + (beatOffset * secPerBeat);

        double now = PauseManager.CurrentDspTime;
        double elapsed = now - nextCheckDspTime;
        if (elapsed > 0)
        {
            double wholeIntervalsElapsed = Math.Floor(elapsed / intervalSeconds);
            nextCheckDspTime += wholeIntervalsElapsed * intervalSeconds;
        }

        runStartDspTime = nextCheckDspTime;
        if (levelData.fairSpawning)
        {
            SetUpPlanner(secPerBeat);
        }

        isScheduled = true;
    }

    private void SetUpPlanner(double secPerBeat)
    {
        CharacterRegistry registry = CharacterRegistry.Instance;
        if (registry == null || registry.Character1 == null || registry.Character2 == null)
        {
            Debug.LogWarning("EndlessLevelSequencer: Fair Spawning needs a CharacterRegistry with both characters assigned. Using plain random spawning instead.");
            return;
        }

        characters[0] = registry.Character1;
        characters[1] = registry.Character2;
        for (int lane = 0; lane < 2; lane++)
        {
            hearts[lane] = characters[lane].CurrentHearts;
        }

        double travelSeconds = beatsLeadTime * secPerBeat;
        secondsToHit[0] = FindSecondsToHit(topSpawnPoint, travelSeconds);
        secondsToHit[1] = FindSecondsToHit(bottomSpawnPoint, travelSeconds);

        planner = new FairSpawnPlanner(
            characters[0].CurrentHearts, characters[0].MaxHearts,
            characters[1].CurrentHearts, characters[1].MaxHearts);
    }

    // Enemies pass the arrival line first and reach their character a bit
    // later. Works out when, from the CharacterZone at the end of this lane.
    private double FindSecondsToHit(Transform spawnPoint, double travelSeconds)
    {
        if (spawnPoint == null || arrivalLineTransform == null) return travelSeconds;

        Collider nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (CharacterZone zone in FindObjectsByType<CharacterZone>(FindObjectsSortMode.None))
        {
            Collider col = zone.GetComponent<Collider>();
            if (col == null) continue;

            // Compared across the lanes only, ignoring X (the travel direction).
            Vector3 offset = col.bounds.center - spawnPoint.position;
            offset.x = 0f;
            if (offset.sqrMagnitude < nearestDistance)
            {
                nearestDistance = offset.sqrMagnitude;
                nearest = col;
            }
        }

        float toLine = spawnPoint.position.x - arrivalLineTransform.position.x;
        if (nearest == null || toLine <= 0f) return travelSeconds;

        float toCharacter = spawnPoint.position.x - nearest.bounds.max.x;
        return travelSeconds * Mathf.Max(0f, toCharacter / toLine);
    }

    // Keeps the planner up to date with what the player is really doing.
    private void WatchPlayer(double now)
    {
        planner.Advance(now);

        bool behind = false;
        for (int lane = 0; lane < 2; lane++)
        {
            // Also covers a character object that has been destroyed.
            hearts[lane] = characters[lane] != null ? characters[lane].CurrentHearts : 0;
            if (hearts[lane] <= 0)
            {
                planner.LaneDied(lane);
            }

            if (planner.IsAlive(lane) && hearts[lane] < planner.GhostHealth(lane))
            {
                behind = true;
            }
        }

        if (!behind)
        {
            behindSince = -1.0;
        }
        else if (behindSince < 0.0)
        {
            behindSince = now;
        }

        // The player healed a different character than the ghost did. If that
        // works too, the ghost goes along with it. Waits a moment first, since
        // the two never get hit or healed at exactly the same instant.
        for (int lane = 0; lane < 2; lane++)
        {
            if (!planner.PlayerFavors(lane, hearts[0], hearts[1]))
            {
                favoredSince[lane] = -1.0;
            }
            else if (favoredSince[lane] < 0.0)
            {
                favoredSince[lane] = now;
            }
            else if (now - favoredSince[lane] >= SettleSeconds)
            {
                planner.CopyPlayer(lane, LowestHealth(now));
                favoredSince[lane] = now;
            }
        }
    }

    // 0 at the start of the run, 1 at full difficulty.
    private float Difficulty(double now)
    {
        if (levelData.rampBeats <= 0f) return 1f;

        double beats = (now - runStartDspTime) * BeatManager.Instance.Bpm / 60.0;
        return Mathf.Clamp01((float)(beats / levelData.rampBeats));
    }

    private int LowestHealth(double now)
    {
        int lowest = Mathf.RoundToInt(Mathf.Lerp(levelData.lowestHealthAtStart, levelData.lowestHealthAtFullDifficulty, Difficulty(now)));

        // Always leaves room for at least one hit, or no enemy could ever spawn.
        for (int lane = 0; lane < 2; lane++)
        {
            if (characters[lane] != null && planner.IsAlive(lane))
            {
                lowest = Mathf.Min(lowest, characters[lane].MaxHearts - 1);
            }
        }
        return Mathf.Max(1, lowest);
    }

    private void PerformSpawnCheck(double now)
    {
        if (planner == null)
        {
            Spawn(RollLane(levelData.topLane, 1f, Batteries.Allowed), topSpawnPoint);
            Spawn(RollLane(levelData.middleLane, 1f, Batteries.Allowed), middleSpawnPoint);
            Spawn(RollLane(levelData.bottomLane, 1f, Batteries.Allowed), bottomSpawnPoint);
            return;
        }

        int lowest = LowestHealth(now);
        float difficulty = Difficulty(now);
        GameObject spareBattery = PickWeightedPrefab(levelData.middleLane, Batteries.Only);
        HeartPickup battery = GetBattery(spareBattery);

        // How far the ghost is from where we want it. Positive means low.
        float typical = Mathf.Lerp(levelData.typicalHealthAtStart, levelData.typicalHealthAtFullDifficulty, difficulty);
        float shortBy = typical - planner.ProjectedHealth();

        float enemyChance = Mathf.Lerp(1f, levelData.enemyChanceAtFullDifficulty, difficulty);
        float expectedDamage = (planner.IsAlive(0) ? ExpectedDamage(levelData.topLane, enemyChance) : 0f)
            + (planner.IsAlive(1) ? ExpectedDamage(levelData.bottomLane, enemyChance) : 0f);

        float batteryChance = 0f;
        if (battery != null)
        {
            float maxShare = Mathf.Lerp(levelData.maxBatteryShareAtStart, levelData.maxBatteryShareAtFullDifficulty, difficulty);

            // Enemies can outpace the batteries while health is good, but have
            // to slow to half their pace by the time it nears the lowest.
            float strain = Mathf.Clamp(shortBy / Mathf.Max(0.5f, typical - lowest), -1f, 1f);
            float mostDamage = maxShare * battery.HealAmount * (1f - 0.5f * strain);
            if (expectedDamage > mostDamage)
            {
                enemyChance *= mostDamage / expectedDamage;
                expectedDamage = mostDamage;
            }

            // Enough batteries to match the damage expected, plus or minus
            // some to drift back toward the typical health.
            int living = (planner.IsAlive(0) ? 1 : 0) + (planner.IsAlive(1) ? 1 : 0);
            batteryChance = Mathf.Clamp((expectedDamage + 0.25f * living * shortBy) / battery.HealAmount, 0f, maxShare);
        }

        // Roll everything. A dead character's lane stays empty.
        GameObject top = planner.IsAlive(0) ? RollLane(levelData.topLane, enemyChance, Batteries.Allowed) : null;
        GameObject bottom = planner.IsAlive(1) ? RollLane(levelData.bottomLane, enemyChance, Batteries.Allowed) : null;
        bool rolledBattery = UnityEngine.Random.value < batteryChance;
        GameObject middle = rolledBattery ? spareBattery : RollLane(levelData.middleLane, 1f, Batteries.None);

        double secPerBeat = 60.0 / BeatManager.Instance.Bpm;
        double chooseTime = now + beatsLeadTime * secPerBeat;
        double healTime = chooseTime + levelData.reactionSeconds + (battery != null ? battery.SecondsToHeal : 0f);

        int topDamage = GetDamage(top);
        int bottomDamage = GetDamage(bottom);

        FairSpawnPlanner.Decision decision = planner.Plan(
            topDamage, now + secondsToHit[0],
            bottomDamage, now + secondsToHit[1],
            rolledBattery, battery != null ? battery.HealAmount : 0, chooseTime, healTime,
            lowest, UnityEngine.Random.value < 0.5f);

        // Anything harmless in the outer lanes always spawns.
        if (topDamage > 0 && !decision.spawnTop) top = null;
        if (bottomDamage > 0 && !decision.spawnBottom) bottom = null;

        bool forgiven = false;
        if (decision.forceBattery)
        {
            middle = spareBattery;
        }
        else if (!rolledBattery && spareBattery != null && ShouldForgive(now, secPerBeat))
        {
            // An extra battery to catch up with. The planner isn't told about
            // it, so it never counts toward keeping the level fair.
            middle = spareBattery;
            behindSince = now;
            forgiven = true;
        }

        Spawn(top, topSpawnPoint);
        Spawn(middle, middleSpawnPoint);
        Spawn(bottom, bottomSpawnPoint);

        if (logDecisions)
        {
            Debug.Log($"Fair spawner: difficulty {Difficulty(now):P0}, ghost {planner.GhostHealth(0)}/{planner.GhostHealth(1)}, player {hearts[0]}/{hearts[1]}, lowest allowed {lowest}"
                + (topDamage > 0 && top == null ? ", held back top enemy" : "")
                + (bottomDamage > 0 && bottom == null ? ", held back bottom enemy" : "")
                + (decision.forceBattery ? ", battery needed" : "")
                + (forgiven ? ", catch-up battery" : ""));
        }
    }

    private bool ShouldForgive(double now, double secPerBeat)
    {
        return levelData.beatsPerForgivenMistake > 0f
            && behindSince >= 0.0
            && now - behindSince >= levelData.beatsPerForgivenMistake * secPerBeat;
    }

    private void Spawn(GameObject prefab, Transform spawnPoint)
    {
        if (prefab == null) return;
        BeatSyncUtility.SpawnSynced(prefab, spawnPoint, arrivalLineTransform, beatsLeadTime);
    }

    private static HeartPickup GetBattery(GameObject prefab)
    {
        return prefab != null ? prefab.GetComponentInChildren<HeartPickup>(true) : null;
    }

    private static int GetDamage(GameObject prefab)
    {
        if (prefab == null) return 0;
        Enemy enemy = prefab.GetComponentInChildren<Enemy>(true);
        return enemy != null ? enemy.DamageAmount : 0;
    }

    private GameObject RollLane(LanePool lane, float chanceMultiplier, Batteries batteries)
    {
        if (lane == null || lane.prefabPool == null || lane.prefabPool.Count == 0) return null;
        if (UnityEngine.Random.value > lane.spawnChance * chanceMultiplier) return null;

        return PickWeightedPrefab(lane, batteries);
    }

    private enum Batteries { Allowed, None, Only }

    // Damage a lane deals per check on average, given its pool and chance.
    private static float ExpectedDamage(LanePool lane, float chanceMultiplier)
    {
        if (lane == null || lane.prefabPool == null) return 0f;

        float totalWeight = 0f, totalDamage = 0f;
        foreach (WeightedPrefab entry in lane.prefabPool)
        {
            float weight = GetWeight(entry, Batteries.Allowed);
            totalWeight += weight;
            totalDamage += weight * GetDamage(entry.prefab);
        }
        return totalWeight > 0f ? Mathf.Clamp01(lane.spawnChance * chanceMultiplier) * totalDamage / totalWeight : 0f;
    }

    private static float GetWeight(WeightedPrefab entry, Batteries batteries)
    {
        if (entry.prefab == null) return 0f;

        if (batteries != Batteries.Allowed)
        {
            bool isBattery = GetBattery(entry.prefab) != null;
            if (isBattery != (batteries == Batteries.Only)) return 0f;
        }
        return Mathf.Max(0f, entry.weight);
    }

    private static GameObject PickWeightedPrefab(LanePool lane, Batteries batteries)
    {
        if (lane == null || lane.prefabPool == null) return null;

        float totalWeight = 0f;
        foreach (WeightedPrefab entry in lane.prefabPool)
        {
            totalWeight += GetWeight(entry, batteries);
        }
        if (totalWeight <= 0f) return null;

        float roll = UnityEngine.Random.value * totalWeight;
        GameObject last = null;
        foreach (WeightedPrefab entry in lane.prefabPool)
        {
            float weight = GetWeight(entry, batteries);
            if (weight <= 0f) continue;

            last = entry.prefab;
            roll -= weight;
            if (roll <= 0f) return last;
        }

        // Fallback for floating-point edge cases at the boundary.
        return last;
    }
}