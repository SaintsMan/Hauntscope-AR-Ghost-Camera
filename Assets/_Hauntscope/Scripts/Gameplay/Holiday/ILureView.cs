namespace Hauntscope.Gameplay.Holiday
{
    public interface ILureView
    {
        // A ghost played with it: the tree jingles, the candle gutters, the gift rustles.
        void Disturb();

        // A catch beside a gift unwrapped it.
        void Open();

        void Remove();
    }
}
