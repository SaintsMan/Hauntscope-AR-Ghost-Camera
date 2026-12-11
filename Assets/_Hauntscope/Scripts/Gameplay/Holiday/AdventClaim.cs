namespace Hauntscope.Gameplay.Holiday
{
    // What one advent window paid: the window itself, the ectoplasm actually credited and whether it completed the streak.
    public sealed class AdventClaim
    {
        public AdventClaim(int day, AdventDay reward, int ectoplasm, int streak, bool starEarned)
        {
            Day = day;
            Reward = reward;
            Ectoplasm = ectoplasm;
            Streak = streak;
            StarEarned = starEarned;
        }

        public int Day { get; }

        public AdventDay Reward { get; }

        public int Ectoplasm { get; }

        public int Streak { get; }

        public bool StarEarned { get; }
    }
}
