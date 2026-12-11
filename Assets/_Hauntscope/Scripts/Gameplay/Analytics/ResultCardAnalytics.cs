using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Hunt;
using Hauntscope.Gameplay.Progress;

namespace Hauntscope.Gameplay.Analytics
{
    // result_action: what the player did on the result card (choice: hunt_again / menu / second_chance) after which
    // outcome, so the card a hunt left from the pause menu now ends on shows whether it brings players back in.
    public sealed class ResultCardAnalytics
    {
        public const string HuntAgain = "hunt_again";
        public const string Menu = "menu";
        public const string SecondChance = "second_chance";

        private readonly HuntSession _session;
        private readonly PlayerProgress _progress;
        private readonly IAnalyticsService _analytics;

        public ResultCardAnalytics(HuntSession session, PlayerProgress progress, IAnalyticsService analytics)
        {
            _session = session;
            _progress = progress;
            _analytics = analytics;
        }

        public void Report(string choice)
        {
            var result = _session.Result.Value;
            if (result == null)
                return;

            _analytics.Log(AnalyticsNames.ResultAction,
                AnalyticsParameter.Of(AnalyticsNames.Choice, choice),
                AnalyticsParameter.Of(AnalyticsNames.Outcome, HuntAnalytics.OutcomeOf(result)),
                AnalyticsParameter.Of(AnalyticsNames.HuntNumber, _progress.TotalSessions));
        }
    }
}
