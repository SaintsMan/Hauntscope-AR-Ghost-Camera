using Hauntscope.Gameplay.Tools;

namespace Hauntscope.Gameplay.Hunt
{
    // Leaving a single hunt from the pause menu no longer drops the player in the main menu mid-hunt (47% of hunts
    // ended that way): the ghost slips away and the escape card follows, with its second chance for an ad and the way
    // back to the menu, where an offer may answer the escape. A scan without a ghost, a night shift and a prank still
    // leave straight away.
    public sealed class HuntExit
    {
        // Pauses the menu does not lift: the ghost could not leave and the card would never come.
        private const PauseReason HeldReasons = PauseReason.TrackingLost | PauseReason.Emergency;

        private readonly HuntSession _session;
        private readonly HuntPause _pause;
        private readonly HuntLaunchOptions _options;
        private readonly Toolbelt _toolbelt;

        public HuntExit(HuntSession session, HuntPause pause, HuntLaunchOptions options, Toolbelt toolbelt)
        {
            _session = session;
            _pause = pause;
            _options = options;
            _toolbelt = toolbelt;
        }

        public bool CanLeaveThroughResult
        {
            get
            {
                var ghost = _session.Ghost.Value;
                return _options.Mode == HuntMode.Single && ghost != null && _session.Result.Value == null
                    && !ghost.IsCaptured && !ghost.IsEscaped && !_pause.Has(HeldReasons);
            }
        }

        // True when the hunt goes on to its result card; false means the caller leaves the scene as before.
        public bool TryLeaveThroughResult(QuitReason reason)
        {
            if (!CanLeaveThroughResult)
                return false;

            _session.MarkLeft(reason);
            _toolbelt.DeactivateAll();
            _session.Ghost.Value.Escape();
            _pause.Resume();
            return true;
        }
    }
}
