using Hauntscope.Gameplay.Environment;

namespace Hauntscope.Gameplay.Hunt
{
    public sealed class HuntLaunchOptions
    {
        public HuntEnvironment Environment { get; private set; } = HuntEnvironment.Ar;

        // A single hunt or a night shift of several in a row (GDD 5.27); the environment is chosen the same way for both.
        public HuntMode Mode { get; private set; } = HuntMode.Single;

        // The space of a Virtual Room hunt: the studio, or the festive parlor of «Holiday Nights» (GDD 5.45).
        public VirtualRoomId Room { get; private set; } = VirtualRoomId.Studio;

        public bool IsFestive => Environment == HuntEnvironment.Virtual && Room == VirtualRoomId.FestiveParlor;

        public void SelectRoom(VirtualRoomId room)
        {
            Room = room;
        }

        public void Select(HuntEnvironment environment)
        {
            Environment = environment;
        }

        public void SelectMode(HuntMode mode)
        {
            Mode = mode;
        }
    }
}
