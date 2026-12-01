using System;

namespace S.Core
{
    [Serializable]
    public sealed class SpawnRules
    {
        public int startCount = 2, endCount = 9;
        public int startCap = 14, endCap = 72;
        public float startInterval = 2.4f, endInterval = 1.0f;
        public float rampSeconds = 480f, firstElite = 240f, eliteInterval = 90f, bossAt = 480f;
        public float nearRadius = 12f, farRadius = 21f;
    }

    public sealed class RunDirector
    {
        readonly SpawnRules rules;
        float waveLeft, nextElite;
        bool bossIssued;
        public float Elapsed { get; private set; }
        public float Pressure => Math.Min(1f, Elapsed / Math.Max(1f, rules.rampSeconds));
        public int Cap => BlendCount(rules.startCap, rules.endCap);
        public int WaveSize => BlendCount(rules.startCount, rules.endCount);
        public float Interval => Math.Max(.1f, rules.startInterval + (rules.endInterval - rules.startInterval) * Pressure);
        public float SpawnHealth(bool boss, bool elite, bool bomber)
        {
            float baseHealth = boss ? 1250f : elite ? 145f : bomber ? 64f : 84f;
            return baseHealth * (1f + .8f * Pressure);
        }

        public RunDirector(SpawnRules rules)
        {
            this.rules = rules;
            nextElite = rules.firstElite;
        }
        int BlendCount(int a, int b) => Math.Max(1, (int)Math.Round(a + (b - a) * Pressure));
        public void Tick(float dt, int regularAlive, out int regular, out int elites, out bool boss)
        {
            regular = elites = 0;
            boss = false;
            if (dt <= 0) return;
            Elapsed += dt;
            while (nextElite < rules.bossAt && nextElite <= Elapsed)
            {
                elites++;
                nextElite += Math.Max(1f, rules.eliteInterval);
            }
            if (!bossIssued && Elapsed >= rules.bossAt) boss = bossIssued = true;
            waveLeft -= dt;
            if (waveLeft > 0) return;
            regular = Math.Min(WaveSize, Math.Max(0, Cap - regularAlive));
            waveLeft = Interval;
        }
    }
}
