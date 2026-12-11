namespace Hauntscope.Gameplay.Holiday
{
    // What a gift lure held: ectoplasm, or one more lure for the kit.
    public sealed class GiftReward
    {
        public GiftReward(int ectoplasm, string lureId)
        {
            Ectoplasm = ectoplasm;
            LureId = lureId ?? string.Empty;
        }

        public int Ectoplasm { get; }

        public string LureId { get; }

        public bool IsLure => !string.IsNullOrEmpty(LureId);
    }
}
