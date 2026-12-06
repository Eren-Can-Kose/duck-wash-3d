using System;
using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>The camera areas of the bathroom. Order matches AreaView's pose array.</summary>
    public enum Area { Overview, Hand, Collector, Washer }

    /// <summary>Machine levels and stock, the input of <see cref="FactoryMath.Simulate"/>.</summary>
    public struct FactoryState
    {
        public bool collectorUnlocked;
        public int collectorSpeed, collectorBatch, glassLevel;
        public bool washerUnlocked;
        public int washerSpeed, washerSlots, washerValue, washerQueue;
        public int glassCount, queueCount;
        /// <summary>Coins a classic duck pays by hand (duck value, boosts included).</summary>
        public int coinsPerDuck;

        public int GlassCapacity => FactoryMath.GlassCapacity(glassLevel);
        public int QueueCapacity => FactoryMath.WasherQueueCapacity(washerQueue);
    }

    /// <summary>What a stretch of machine time produced. glassAdded and queueAdded are net changes.</summary>
    public struct FactoryResult
    {
        public int washed, produced, glassAdded, queueAdded;
        public long coins;
    }

    /// <summary>
    /// Every machine and pacing number in one place, so the live machines, offline earnings and the pacing simulator agree.
    /// Levels start at 0 (shown as "Sv.1").
    /// </summary>
    public static class FactoryMath
    {
        public static float CollectorInterval(int speedLevel) => 6f * Mathf.Pow(0.93f, speedLevel);
        public static int CollectorBatch(int batchLevel) => 1 + batchLevel;
        public static int GlassCapacity(int level) => 6 + 2 * level;
        public static float WasherTime(int speedLevel) => 8f * Mathf.Pow(0.93f, speedLevel);
        public static int WasherSlots(int level) => Mathf.Min(7, 1 + level);
        public static int WasherQueueCapacity(int level) => 10 + 5 * level;
        public static float WasherValue(int level) => 1f + 0.15f * level;

        public static float CollectorPerMinute(int speedLevel, int batchLevel) => 60f / CollectorInterval(speedLevel) * CollectorBatch(batchLevel);
        public static float WasherPerMinute(int speedLevel, int slotLevel) => 60f / WasherTime(speedLevel) * WasherSlots(slotLevel);

        /// <summary>Coins one classic duck pays in the washer.</summary>
        public static int WasherReward(int coinsPerDuck, int valueLevel) => Mathf.RoundToInt(coinsPerDuck * WasherValue(valueLevel));

        /// <summary>
        /// Runs the collector and washer for <paramref name="seconds"/> without a player: the collector fills the glass first,
        /// then the washer queue, and stops while both are full; the washer works its queue (a locked washer only collects a queue,
        /// a locked collector brings nothing).
        /// Zero or negative time returns all zeros.
        /// </summary>
        public static FactoryResult Simulate(FactoryState s, double seconds)
        {
            var result = new FactoryResult();
            if (!(seconds > 0)) return result;

            int glass = Math.Max(0, s.glassCount), queue = Math.Max(0, s.queueCount);
            int glassCap = s.GlassCapacity, queueCap = s.QueueCapacity;
            double interval = CollectorInterval(s.collectorSpeed);
            int batch = CollectorBatch(s.collectorBatch);
            double washRate = s.washerUnlocked ? WasherSlots(s.washerSlots) / (double)WasherTime(s.washerSpeed) : 0;
            int reward = WasherReward(s.coinsPerDuck, s.washerValue);

            long ticks = (long)(seconds / interval);
            double rest = seconds - ticks * interval;
            double budget = 0;
            for (long i = 0; i <= ticks; i++)
            {
                double dt = i < ticks ? interval : rest;
                budget += washRate * dt;
                int capacity = (int)budget;
                int washed = Math.Min(capacity, queue);
                queue -= washed;
                result.washed += washed;
                budget -= capacity; // idle capacity is lost, the fraction carries over
                if (i == ticks || !s.collectorUnlocked) continue;

                for (int b = 0; b < batch; b++)
                {
                    if (glass < glassCap) glass++;
                    else if (queue < queueCap) queue++;
                    else break;
                    result.produced++;
                }
            }

            result.coins = (long)result.washed * reward;
            result.glassAdded = glass - Math.Max(0, s.glassCount);
            result.queueAdded = queue - Math.Max(0, s.queueCount);
            return result;
        }
    }
}
