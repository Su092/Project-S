using System;

namespace S.Core
{
    public struct Shot
    {
        public float Damage, Speed, Radius, Range, RangeBonus;
    }

    public sealed class GunRuntime
    {
        readonly ChainItem[] slots;
        int cursor;
        public int LastFiredSlot { get; private set; }
        float cooldown;
        public int Ammo { get; private set; }
        public float ReloadDuration { get; private set; }
        public float ReloadLeft { get; private set; }
        float Bonus(Part kind)
        {
            float total = 0;
            foreach (var item in slots)
                if (item != null && item.Kind == kind) total += item.Strength;
            return total;
        }
        public int Capacity => 30 + (int)(10 * Bonus(Part.Magazine));
        public GunRuntime(ChainItem[] equipment) { slots = equipment; Ammo = Capacity; }
        public void Refresh() => Ammo = Math.Min(Ammo, Capacity);
        public void StartReload()
        {
            if (ReloadLeft <= 0 && Ammo < Capacity)
            {
                ReloadDuration = 1.5f / (1f + .35f * Bonus(Part.QuickReload));
                ReloadLeft = ReloadDuration;
            }
        }
        public void Tick(float dt)
        {
            cooldown = Math.Max(0, cooldown - dt);
            if (ReloadLeft <= 0) return;
            ReloadLeft = Math.Max(0, ReloadLeft - dt);
            if (ReloadLeft == 0) Ammo = Capacity;
        }
        public bool TryFire(out Shot shot, float cadence = 1f)
        {
            shot = default;
            if (cooldown > 0 || ReloadLeft > 0) return false;
            if (Ammo <= 0) { StartReload(); return false; }
            for (int n = 0; n < slots.Length; n++)
            {
                int i = (cursor + n) % slots.Length;
                var item = slots[i];
                if (item == null || !Parts.IsBullet(item.Kind)) continue;
                float damage = 18, speed = 64, delay = .15f, radius = .085f;
                switch (item.Kind)
                {
                    case Part.Light: damage = 12; speed = 82; delay = .09f; break;
                    case Part.Heavy: damage = 37; speed = 42; delay = .28f; radius = .13f; break;
                    case Part.Needle: damage = 23; speed = 110; delay = .18f; radius = .055f; break;
                }
                shot.Damage = damage * item.Strength * (1f + .30f * Bonus(Part.Amplifier));
                shot.Speed = speed * (1f + .25f * Bonus(Part.Accelerator));
                shot.Radius = radius * (1f + .4f * Bonus(Part.Caliber));
                shot.RangeBonus = .35f * Bonus(Part.LongRange);
                shot.Range = (item.Kind == Part.Needle ? 80f : 48f) * (1f + shot.RangeBonus);
                LastFiredSlot = i;
                cursor = (i + 1) % slots.Length;
                cooldown = delay * cadence;
                if (--Ammo == 0) StartReload();
                return true;
            }
            return false;
        }
    }
}
