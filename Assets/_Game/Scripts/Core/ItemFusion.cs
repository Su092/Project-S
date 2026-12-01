namespace S.Core
{
    public static class ItemFusion
    {
        public const int MaxLevel = 3;
        public static bool CanMerge(ChainItem a, ChainItem b) =>
            a != null && b != null && a != b && a.Kind == b.Kind && a.Level == b.Level && a.Level < MaxLevel;
    }
}
