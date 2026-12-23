using System.Collections.Generic;

/// <summary>
/// The math behind fair endless spawning. Keeps an invisible "ghost player"
/// who uses every battery sensibly, and tracks that ghost's health in both
/// lanes. EndlessLevelSequencer asks it before every spawn, and it only
/// allows enemies the ghost can survive.
///
/// It works off the ghost instead of the real player so that wasting a
/// battery stays the player's mistake: the run is always winnable, but the
/// game doesn't rush in to undo every error.
///
/// If the player heals a different character than the ghost did, and that
/// choice also works out, the ghost copies them. There's usually more than
/// one right answer, and this stops the game from punishing the other ones.
///
/// Plain C#, not a component. Nothing to attach in the scene.
/// Lanes: 0 = top, 1 = bottom.
/// </summary>
public class FairSpawnPlanner
{
    public struct Decision
    {
        public bool spawnTop;
        public bool spawnBottom;
        /// <summary>The middle lane must be a battery this time, whatever was rolled.</summary>
        public bool forceBattery;
    }

    private const int NoLane = -1;

    private enum Kind
    {
        Hit,    // an enemy reaches its character
        Choose, // a battery is in the hit zone, so a lane must be picked
        Heal    // that battery lands
    }

    // Something already spawned that hasn't taken effect yet. A battery is
    // two of these (Choose, then Heal) sharing an id, because the choice has
    // to be made before the heal lands, just like for the real player.
    private struct Upcoming
    {
        public double time;
        public Kind kind;
        public int lane;
        public int amount;
        public int id;
    }

    private readonly int[] health = new int[2];
    private readonly int[] max = new int[2];
    private readonly bool[] alive = new bool[2];
    private int nextId;

    private readonly List<Upcoming> upcoming = new List<Upcoming>();

    // Reused every check so planning creates no garbage.
    private readonly List<Upcoming> candidate = new List<Upcoming>();
    private readonly List<Upcoming> sim = new List<Upcoming>();
    private readonly int[] simHealth = new int[2];

    public FairSpawnPlanner(int topHealth, int topMax, int bottomHealth, int bottomMax)
    {
        health[0] = topHealth;
        health[1] = bottomHealth;
        max[0] = topMax;
        max[1] = bottomMax;
        alive[0] = topHealth > 0;
        alive[1] = bottomHealth > 0;
    }

    public int GhostHealth(int lane) => health[lane];
    public bool IsAlive(int lane) => alive[lane];

    /// <summary>Plays the ghost forward to the given time.</summary>
    public void Advance(double now)
    {
        while (upcoming.Count > 0 && upcoming[0].time <= now)
        {
            Step(upcoming, 0, health);
            upcoming.RemoveAt(0);
        }
    }

    /// <summary>Stops planning for a character who died. Their lane no longer needs protecting.</summary>
    public void LaneDied(int lane)
    {
        if (!alive[lane]) return;

        alive[lane] = false;
        health[lane] = 0;
        for (int i = upcoming.Count - 1; i >= 0; i--)
        {
            if (upcoming[i].lane != lane) continue;

            if (upcoming[i].kind == Kind.Hit)
            {
                upcoming.RemoveAt(i);
            }
            else
            {
                // A battery that was meant for them is wasted.
                Upcoming e = upcoming[i];
                e.lane = NoLane;
                upcoming[i] = e;
            }
        }
    }

    /// <summary>
    /// True if the player has more health than the ghost in the given lane
    /// and less in the other, meaning they've shared out the batteries
    /// differently.
    /// </summary>
    public bool PlayerFavors(int lane, int playerTop, int playerBottom)
    {
        if (!alive[0] || !alive[1]) return false;

        int top = playerTop - health[0], bottom = playerBottom - health[1];
        return lane == 0 ? top > 0 && bottom < 0 : bottom > 0 && top < 0;
    }

    /// <summary>
    /// Moves one of the ghost's hearts to the given lane from the other, to
    /// match how the player shared theirs out. Does nothing if that wouldn't
    /// be survivable, because then it wasn't a good choice.
    /// </summary>
    public void CopyPlayer(int lane, int lowestHealth)
    {
        int other = 1 - lane;
        if (health[lane] + 1 > max[lane] || health[other] - 1 < lowestHealth) return;

        health[lane]++;
        health[other]--;
        if (!IsSafe(upcoming, lowestHealth))
        {
            health[lane]--;
            health[other]++;
        }
    }

    /// <summary>The ghost's average health per living character, once everything already on its way has landed.</summary>
    public float ProjectedHealth()
    {
        int total = 0, living = 0;
        for (int lane = 0; lane < 2; lane++)
        {
            if (!alive[lane]) continue;
            total += health[lane];
            living++;
        }
        for (int i = 0; i < upcoming.Count; i++)
        {
            if (upcoming[i].kind == Kind.Heal) total += upcoming[i].amount;
            else if (upcoming[i].kind == Kind.Hit) total -= upcoming[i].amount;
        }
        return living > 0 ? (float)total / living : 0f;
    }

    /// <summary>
    /// Decides which of the rolled enemies may spawn and whether the middle
    /// lane has to be a battery. Damage of 0 means nothing was rolled there.
    /// </summary>
    /// <param name="batteryAmount">How much a battery heals, or 0 if this level has none.</param>
    /// <param name="keepTopFirst">Which enemy to keep if only one of the two is survivable. Pass a coin flip.</param>
    public Decision Plan(int topDamage, double topHitTime, int bottomDamage, double bottomHitTime,
        bool middleIsBattery, int batteryAmount, double chooseTime, double healTime, int lowestHealth, bool keepTopFirst)
    {
        bool top = topDamage > 0 && alive[0];
        bool bottom = bottomDamage > 0 && alive[1];
        bool canForce = batteryAmount > 0 && !middleIsBattery;

        Decision result = new Decision();

        // Best case first: everything as rolled. Then the same enemies with a
        // battery added, then a single enemy, and finally no enemies.
        for (int attempt = 0; attempt < 4; attempt++)
        {
            bool t = top && (attempt == 0 || (attempt == 1 && keepTopFirst) || (attempt == 2 && !keepTopFirst));
            bool b = bottom && (attempt == 0 || (attempt == 1 && !keepTopFirst) || (attempt == 2 && keepTopFirst));
            bool droppedSomething = t != top || b != bottom;

            for (int withForced = 0; withForced < 2; withForced++)
            {
                bool force = withForced == 1;
                if (force && !canForce) continue;
                // Holding an enemy back means health is short, so a battery
                // always comes with it.
                if (!force && droppedSomething && canForce) continue;

                candidate.Clear();
                candidate.AddRange(upcoming);
                if (t) Insert(candidate, topHitTime, Kind.Hit, 0, topDamage, 0);
                if (b) Insert(candidate, bottomHitTime, Kind.Hit, 1, bottomDamage, 0);
                if ((middleIsBattery || force) && batteryAmount > 0)
                {
                    int id = ++nextId;
                    Insert(candidate, chooseTime, Kind.Choose, NoLane, 0, id);
                    Insert(candidate, healTime, Kind.Heal, NoLane, batteryAmount, id);
                }

                bool nothingLeftToDrop = !t && !b;
                if (nothingLeftToDrop || IsSafe(candidate, lowestHealth))
                {
                    result.spawnTop = t;
                    result.spawnBottom = b;
                    result.forceBattery = force;

                    upcoming.Clear();
                    upcoming.AddRange(candidate);
                    return result;
                }
            }
        }
        return result;
    }

    // Plays out the list and checks no hit takes the ghost below the limit.
    private bool IsSafe(List<Upcoming> events, int lowestHealth)
    {
        // Played on a copy, because choosing a lane writes to the list.
        sim.Clear();
        sim.AddRange(events);
        simHealth[0] = health[0];
        simHealth[1] = health[1];

        for (int i = 0; i < sim.Count; i++)
        {
            Step(sim, i, simHealth);
            if (sim[i].kind == Kind.Hit && simHealth[sim[i].lane] < lowestHealth) return false;
        }
        return true;
    }

    // Plays one event.
    private void Step(List<Upcoming> events, int index, int[] h)
    {
        Upcoming e = events[index];
        switch (e.kind)
        {
            case Kind.Hit:
                h[e.lane] = System.Math.Max(0, h[e.lane] - e.amount);
                break;

            case Kind.Choose:
                int heal = FindHeal(events, index, e.id);
                if (heal >= 0)
                {
                    Upcoming target = events[heal];
                    target.lane = ChooseLane(events, index, heal, h);
                    events[heal] = target;
                }
                break;

            case Kind.Heal:
                if (e.lane != NoLane && alive[e.lane])
                {
                    h[e.lane] = System.Math.Min(max[e.lane], h[e.lane] + e.amount);
                }
                break;
        }
    }

    private static int FindHeal(List<Upcoming> events, int from, int id)
    {
        for (int i = from + 1; i < events.Count; i++)
        {
            if (events[i].kind == Kind.Heal && events[i].id == id) return i;
        }
        return -1;
    }

    // The ghost's one rule: heal whoever would otherwise end up lowest, going
    // by the enemies and batteries already on their way. Returns NoLane if
    // nobody will have room for it.
    private int ChooseLane(List<Upcoming> events, int index, int healIndex, int[] h)
    {
        int best = NoLane, bestLowest = 0, bestAtHeal = 0;
        for (int lane = 0; lane < 2; lane++)
        {
            if (!alive[lane]) continue;

            int value = h[lane], atHeal = 0, lowest = int.MaxValue;
            for (int i = index + 1; i < events.Count; i++)
            {
                if (i == healIndex)
                {
                    atHeal = value;
                }
                else if (events[i].lane == lane)
                {
                    value = events[i].kind == Kind.Hit
                        ? value - events[i].amount
                        : System.Math.Min(max[lane], value + events[i].amount);
                }

                if (i >= healIndex) lowest = System.Math.Min(lowest, value);
            }

            if (atHeal >= max[lane]) continue;

            if (best == NoLane || lowest < bestLowest || (lowest == bestLowest && atHeal < bestAtHeal))
            {
                best = lane;
                bestLowest = lowest;
                bestAtHeal = atHeal;
            }
        }
        return best;
    }

    // Keeps the list in time order. On a tie a hit goes first, which is the
    // worse case for the ghost.
    private static void Insert(List<Upcoming> list, double time, Kind kind, int lane, int amount, int id)
    {
        int i = list.Count;
        while (i > 0 && (list[i - 1].time > time || (list[i - 1].time == time && kind == Kind.Hit)))
        {
            i--;
        }
        list.Insert(i, new Upcoming { time = time, kind = kind, lane = lane, amount = amount, id = id });
    }
}
