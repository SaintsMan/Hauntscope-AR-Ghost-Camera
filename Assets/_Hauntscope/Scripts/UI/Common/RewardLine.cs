using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Engagement;

namespace Hauntscope.UI.Common
{
    // A reward spelled out in one line, for the places that promise it rather than hand it over.
    public static class RewardLine
    {
        private const string EctoplasmKey = "result.reward";
        private const string GearKey = "ration.gear";
        private const string SeparatorKey = "result.breakdown.separator";
        private const string TomorrowKey = "ration.next";
        private const char NoBreakSpace = '\u00A0';

        // "TOMORROW: ..." with the next frame of the ration; empty when the ration has no frames.
        public static string Tomorrow(LoginCalendar calendar, ILocalizationService localization)
        {
            var reward = calendar.TomorrowReward;
            return reward == null ? string.Empty
                : localization.Get(LocalizationTable.Ui, TomorrowKey, Format(reward.ToBundle(), localization));
        }

        private static string Format(RewardBundle bundle, ILocalizationService localization)
        {
            var text = bundle.Ectoplasm > 0 ? Whole(localization.Get(LocalizationTable.Ui, EctoplasmKey, bundle.Ectoplasm)) : string.Empty;
            foreach (var item in bundle.Items)
            {
                if (text.Length > 0)
                    text += localization.Get(LocalizationTable.Ui, SeparatorKey);
                text += Whole(localization.Get(LocalizationTable.Store, item.Gear.NameKey) + " "
                    + localization.Get(LocalizationTable.Ui, GearKey, item.Count));
            }

            return text;
        }

        private static string Whole(string part) => part.Replace(' ', NoBreakSpace);
    }
}
