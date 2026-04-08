namespace FeltHat.Spirecraft.Scripts.Rewards
{
    public readonly struct EnchantedBookItem
    {
        public EnchantedBookKind Kind { get; }
        public int Level { get; }

        public EnchantedBookItem(EnchantedBookKind kind, int level)
        {
            Kind = kind;
            Level = level;
        }
    }
}
