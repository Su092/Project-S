namespace S.Core
{
    public sealed class PlayerDef
    {
        public const float WalkSpeed = 3f, SprintSpeed = 4.35f;
        public const float MaxHp = 100f, SprintTime = .55f, SprintCooldown = 1.4f;
        public const float JumpHeight = 1.3f, HitGrace = .25f;
        public readonly float Gravity = 22f;
    }

    public enum Part { Standard, Light, Heavy, Needle, Amplifier, Accelerator, Caliber, LongRange, Magazine, QuickReload }

    public static class Parts
    {
        public const int Count = 10;
        static readonly string[] names = { "标准弹","轻弹","重弹","针弹","增伤","加速","扩径","延程","扩容","快装" };
        public static string Name(Part id) => names[(int)id];
        public static bool IsBullet(Part id) => (int)id < 4;
    }

    public sealed class ChainItem
    {
        public readonly Part Kind;
        public int Level { get; internal set; }
        public ChainItem(Part kind) { Kind = kind; Level = 1; }
        public float Strength => 1f + .5f * (Level - 1);
    }
}
