namespace Rush.Events
{
    /// <summary>全部的平衡數值集中在這裡。</summary>
    public static class Rules
    {
        public const int StartHunger = 50, StartSpirit = 60, MaxStat = 100;
        public const int DecayHunger = 12, DecaySpirit = 8;
        public const int MaxViolation = 3, MaxBattery = 3, Periods = 8, BagSlots = 12;
        public const int SecondsPerBonus = 10, SpiritPerBonus = 2;
    }
}
