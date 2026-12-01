using System;

namespace S.Core
{
    public sealed class RunState
    {
        public readonly ChainItem[] Equipment = new ChainItem[8], Bag = new ChainItem[15];
        readonly Random random;
        public const int MaxLevel = 20;
        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int Pending { get; private set; }
        public int Need => 2 * Level * Level + 5 * Level + 8;
        public RunState(int seed)
        {
            random = new Random(seed);
            Equipment[0] = new ChainItem(Part.Standard);
        }
        public void AddXp(int amount)
        {
            if (amount <= 0 || Level == MaxLevel) return;
            Xp += amount;
            while (Level < MaxLevel && Xp >= Need)
            {
                Xp -= Need;
                Level++;
                Pending++;
            }
            if (Level == MaxLevel) Xp = 0;
        }
        public Part[] Roll(int count = 3, Part[] preferred = null)
        {
            if (count < 1 || count > Parts.Count) throw new ArgumentOutOfRangeException(nameof(count));
            var pool = new System.Collections.Generic.List<Part>();
            if (preferred != null)
                foreach (var kind in preferred)
                    if ((uint)kind < Parts.Count && !pool.Contains(kind)) pool.Add(kind);
            var choices = new Part[count];
            for (int i = 0; i < choices.Length; i++)
            {
                if (pool.Count == 0)
                    for (int kind = 0; kind < Parts.Count; kind++)
                        if (Array.IndexOf(choices, (Part)kind, 0, i) < 0) pool.Add((Part)kind);
                int index = random.Next(pool.Count);
                choices[i] = pool[index];
                pool.RemoveAt(index);
            }
            return choices;
        }
        public bool TakeReward(Part choice)
        {
            if (Pending == 0 || !StoreReward(choice)) return false;
            Pending--;
            return true;
        }

        public bool StoreReward(Part choice)
        {
            int cell = Array.IndexOf(Bag, null);
            if (cell < 0) return false;
            Bag[cell] = new ChainItem(choice);
            return true;
        }
        public void SkipReward() { if (Pending > 0) Pending--; }

        public int Slots => Equipment.Length + Bag.Length;
        public ChainItem At(int i) => i < Equipment.Length ? Equipment[i] : Bag[i - Equipment.Length];
        void Put(int i, ChainItem item)
        {
            if (i < Equipment.Length) Equipment[i] = item;
            else Bag[i - Equipment.Length] = item;
        }
        // Moving onto a matching item fuses at the destination. Keep one usable bullet equipped.
        public bool Move(int from, int to)
        {
            if (from < 0 || to < 0 || from >= Slots || to >= Slots || from == to) return false;
            var a = At(from);
            var b = At(to);
            if (a == null) return false;
            bool fuse = ItemFusion.CanMerge(a, b);
            Put(from, fuse ? null : b);
            Put(to, fuse ? b : a);
            if (!Array.Exists(Equipment, x => x != null && Parts.IsBullet(x.Kind)))
            {
                Put(from, a); Put(to, b); return false;
            }
            if (fuse) b.Level++;
            return true;
        }
    }
}
