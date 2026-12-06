using System.Collections.Generic;
using System.Text;
using DuckWash.Factory;
using DuckWash.Progression;
using DuckWash.Upgrades;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Duck Wash/Simulate Pacing: plays the economy for a regular player and logs the day the 1,000,000th duck is washed.
/// A day is two 15-minute sessions (9:00 and 21:00) with up to 8 hours offline between them (the offline cap).
/// In a session the player hand-washes one duck every 12 s while the glass has one, and buys greedily: the purchase
/// with the shortest payback (cost ÷ coins-per-minute gained) once it is affordable. Machines run through FactoryMath,
/// the same code the game uses live and offline. Showcase income and boosts are left out (the plan's "regular player").
/// </summary>
public static class PacingSimulator
{
    const double SessionSeconds = 15 * 60;
    const double HandSecondsPerDuck = 12;
    const double OfflineSeconds = 8 * 3600; // 11 h 45 min between sessions, capped at 8 h
    const int MaxDays = 120;
    const string MachineDir = "Assets/Data/Machines/";

    [MenuItem("Duck Wash/Simulate Pacing")]
    public static void Run()
    {
        Debug.Log(Simulate(out int day));
        if (day < 0) Debug.LogWarning("PacingSimulator: goal not reached in " + MaxDays + " days.");
    }

    class Track
    {
        public UpgradeDefinition definition;
        public int level;
        public bool Maxed => level >= definition.MaxLevel;
        public int Cost => definition.CostAt(level);
    }

    /// <summary>Runs the simulation; <paramref name="dayReached"/> is the 1-based day of the goal, or -1.</summary>
    public static string Simulate(out int dayReached) => Simulate(out dayReached, null, 0f, 0f);

    /// <param name="costOverrides">For tuning: machine file name → (base cost, cost growth, max level or 0), applied to in-memory copies.</param>
    /// <param name="duckValueGrowth">For tuning: Ördek Değeri value growth (0 = the asset's).</param>
    /// <param name="duckValueCostGrowth">For tuning: Ördek Değeri cost growth (0 = the asset's).</param>
    public static string Simulate(out int dayReached, Dictionary<string, Vector3> costOverrides, float duckValueGrowth, float duckValueCostGrowth)
    {
        var duckValue = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>("Assets/Data/Upgrades/DuckValue.asset");
        if (duckValueGrowth > 0f || duckValueCostGrowth > 0f)
        {
            duckValue = Object.Instantiate(duckValue);
            var so = new SerializedObject(duckValue);
            if (duckValueGrowth > 0f) so.FindProperty("valueGrowth").floatValue = duckValueGrowth;
            if (duckValueCostGrowth > 0f) so.FindProperty("costGrowth").floatValue = duckValueCostGrowth;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        var tracks = new Dictionary<string, Track>();
        foreach (string file in new[] { "CollectorSpeed", "CollectorBatch", "GlassCapacity", "WasherSpeed", "WasherSlots", "WasherValue", "WasherQueue" })
        {
            var definition = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(MachineDir + file + ".asset");
            if (costOverrides != null && costOverrides.TryGetValue(file, out Vector3 cost))
            {
                definition = Object.Instantiate(definition);
                var so = new SerializedObject(definition);
                so.FindProperty("baseCost").intValue = Mathf.RoundToInt(cost.x);
                so.FindProperty("costGrowth").floatValue = cost.y;
                if (cost.z > 0f) so.FindProperty("maxLevel").intValue = Mathf.RoundToInt(cost.z);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            tracks[file] = new Track { definition = definition };
        }
        tracks["DuckValue"] = new Track { definition = duckValue };

        var s = new FactoryState { glassCount = 3 };
        bool washerUnlocked = false;
        double coins = 0;
        long total = 0, hand = 0;
        int nextMilestone = 0;
        dayReached = -1;
        var log = new StringBuilder("PacingSimulator — day: total ducks (hand) • coins • collector/min • washer/min • levels\n");

        int CoinsPerDuck() => Mathf.RoundToInt(duckValue.ValueAt(tracks["DuckValue"].level));

        FactoryState State()
        {
            s.collectorSpeed = tracks["CollectorSpeed"].level;
            s.collectorBatch = tracks["CollectorBatch"].level;
            s.glassLevel = tracks["GlassCapacity"].level;
            s.washerSpeed = tracks["WasherSpeed"].level;
            s.washerSlots = tracks["WasherSlots"].level;
            s.washerValue = tracks["WasherValue"].level;
            s.washerQueue = tracks["WasherQueue"].level;
            s.collectorUnlocked = true; // 10 ducks + 150 coins: bought within the first minutes, too early to matter here
            s.washerUnlocked = washerUnlocked;
            s.coinsPerDuck = CoinsPerDuck();
            return s;
        }

        // Coins per minute the machines (all day) and the hand (two sessions a day) bring in.
        double Income(FactoryState st)
        {
            double collector = FactoryMath.CollectorPerMinute(st.collectorSpeed, st.collectorBatch);
            double washer = st.washerUnlocked ? FactoryMath.WasherPerMinute(st.washerSpeed, st.washerSlots) : 0;
            double machine = System.Math.Min(collector, washer) * FactoryMath.WasherReward(st.coinsPerDuck, st.washerValue);
            double handShare = 2 * SessionSeconds / 86400.0;
            return machine + System.Math.Min(60 / HandSecondsPerDuck, collector) * st.coinsPerDuck * handShare;
        }

        void Count(int ducks)
        {
            total += ducks;
            while (nextMilestone < GoalTracker.Milestones.Length && total >= GoalTracker.Milestones[nextMilestone])
            {
                coins += 10 * CoinsPerDuck() * (nextMilestone + 1);
                nextMilestone++;
            }
        }

        void Run(double seconds)
        {
            FactoryResult r = FactoryMath.Simulate(State(), seconds);
            s.glassCount += r.glassAdded;
            s.queueCount += r.queueAdded;
            coins += r.coins;
            Count(r.washed);
        }

        void Buy()
        {
            while (true)
            {
                FactoryState now = State();
                double baseIncome = Income(now);
                string best = null;
                double bestPayback = double.MaxValue;
                int bestCost = 0;

                if (!washerUnlocked)
                {
                    FactoryState unlocked = now;
                    unlocked.washerUnlocked = true;
                    double gain = Income(unlocked) - baseIncome;
                    if (gain > 0) { best = "unlock"; bestPayback = MachineUpgrades.WasherUnlockCost / gain; bestCost = MachineUpgrades.WasherUnlockCost; }
                }
                foreach (var pair in tracks)
                {
                    Track track = pair.Value;
                    if (track.Maxed || (!washerUnlocked && pair.Key.StartsWith("Washer"))) continue;
                    track.level++;
                    double gain = Income(State()) - baseIncome;
                    track.level--;
                    if (gain <= 0) continue;
                    double payback = track.Cost / gain;
                    if (payback < bestPayback) { best = pair.Key; bestPayback = payback; bestCost = track.Cost; }
                }
                // Collector and washer feed each other (income follows the slower one), so a single step on the faster
                // side gains nothing: also weigh one step on each side together and buy the cheaper half first.
                foreach (string c in new[] { "CollectorSpeed", "CollectorBatch" })
                    foreach (string w in new[] { "WasherSpeed", "WasherSlots" })
                    {
                        Track tc = tracks[c], tw = tracks[w];
                        if (!washerUnlocked || tc.Maxed || tw.Maxed) continue;
                        int cost = tc.Cost + tw.Cost;
                        tc.level++; tw.level++;
                        double gain = Income(State()) - baseIncome;
                        tc.level--; tw.level--;
                        if (gain <= 0 || cost / gain >= bestPayback) continue;
                        bestPayback = cost / gain;
                        best = tc.Cost <= tw.Cost ? c : w;
                        bestCost = tracks[best].Cost;
                    }
                // Storage upgrades never raise income; buy them when they cost under a minute of income.
                foreach (string storage in new[] { "GlassCapacity", "WasherQueue" })
                {
                    Track track = tracks[storage];
                    if (!track.Maxed && track.Cost < baseIncome && track.Cost <= coins) { coins -= track.Cost; track.level++; }
                }

                if (best == null || bestCost > coins) return;
                coins -= bestCost;
                if (best == "unlock") washerUnlocked = true;
                else tracks[best].level++;
            }
        }

        for (int day = 1; day <= MaxDays; day++)
        {
            for (int session = 0; session < 2; session++)
            {
                if (day > 1 || session > 0) Run(OfflineSeconds);
                Buy();
                for (double t = 0; t < SessionSeconds; t += HandSecondsPerDuck)
                {
                    Run(HandSecondsPerDuck);
                    if (s.glassCount > 0)
                    {
                        s.glassCount--;
                        hand++;
                        coins += CoinsPerDuck();
                        Count(1);
                    }
                    Buy();
                }
            }

            FactoryState st = State();
            log.AppendFormat("Gün {0}: {1:N0} ({2:N0}) • {3:N0} altın • {4:0} / {5:0} dk • {6}\n", day, total, hand, coins,
                FactoryMath.CollectorPerMinute(st.collectorSpeed, st.collectorBatch),
                washerUnlocked ? FactoryMath.WasherPerMinute(st.washerSpeed, st.washerSlots) : 0, Levels(tracks));
            if (dayReached < 0 && total >= GoalTracker.Target)
            {
                dayReached = day;
                break;
            }
        }
        log.Insert(0, dayReached > 0 ? $"PacingSimulator: 1.000.000 ördek {dayReached}. günde.\n" : "PacingSimulator: hedefe ulaşılamadı.\n");
        return log.ToString();
    }

    static string Levels(Dictionary<string, Track> tracks)
    {
        var sb = new StringBuilder();
        foreach (var pair in tracks) sb.Append(pair.Key.Replace("Collector", "C").Replace("Washer", "W")).Append(pair.Value.level).Append(' ');
        return sb.ToString();
    }
}
