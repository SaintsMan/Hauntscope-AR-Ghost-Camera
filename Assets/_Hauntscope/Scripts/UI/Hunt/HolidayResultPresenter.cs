using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Ads;
using Hauntscope.Gameplay.Feedback;
using Hauntscope.Gameplay.Holiday;
using Hauntscope.Gameplay.Hunt;
using VContainer.Unity;

namespace Hauntscope.UI.Hunt
{
    // Fills the festive strip of the result card (GDD 5.45). A winter catch shows its progress toward the host, the bonus
    // and the gift, with «×2 gift» while a rewarded ad is ready; any catch during the event offers its postcard.
    public sealed class HolidayResultPresenter : IStartable, IDisposable
    {
        private const string ProgressKey = "holiday.result.progress";
        private const string BonusKey = "holiday.result.bonus";
        private const string GiftEctoKey = "holiday.result.gift_ecto";
        private const string GiftLureKey = "holiday.result.gift_lure";
        private const string TrophyKey = "holiday.result.trophy";
        private const string HostCalledKey = "holiday.result.host_called";
        private const string DoubleKey = "holiday.result.double";
        private const string DoubledKey = "holiday.result.doubled";
        private const string Separator = "  ·  ";

        private readonly HolidayResultView _view;
        private readonly HuntSession _session;
        private readonly HolidayHuntRewards _rewards;
        private readonly HolidayCollection _collection;
        private readonly PostcardCapture _postcard;
        private readonly IAdsService _ads;
        private readonly ILocalizationService _localization;
        private readonly UiFeedback _ui;
        private readonly IHaptics _haptics;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private bool _isShowingAd;

        public HolidayResultPresenter(HolidayResultView view, HuntSession session, HolidayHuntRewards rewards, HolidayCollection collection,
            PostcardCapture postcard, IAdsService ads, ILocalizationService localization, UiFeedback ui, IHaptics haptics)
        {
            _view = view;
            _session = session;
            _rewards = rewards;
            _collection = collection;
            _postcard = postcard;
            _ads = ads;
            _localization = localization;
            _ui = ui;
            _haptics = haptics;
        }

        public void Start()
        {
            _session.Result.Changed += OnResult;
            _rewards.Paid += Render;
            _postcard.Ready += Render;
            _ads.AvailabilityChanged += Render;
            _view.DoubleClicked += OnDoubleClicked;
            _view.PostcardClicked += OnPostcardClicked;
            Render();
        }

        public void Dispose()
        {
            _session.Result.Changed -= OnResult;
            _rewards.Paid -= Render;
            _postcard.Ready -= Render;
            _ads.AvailabilityChanged -= Render;
            _view.DoubleClicked -= OnDoubleClicked;
            _view.PostcardClicked -= OnPostcardClicked;
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        private void OnResult(HuntResult result)
        {
            Render();
        }

        private void OnPostcardClicked()
        {
            _ui.PlayClick();
            _postcard.Share();
        }

        private void OnDoubleClicked()
        {
            DoubleAsync().Forget();
        }

        private async UniTaskVoid DoubleAsync()
        {
            if (_isShowingAd || _rewards.IsDoubled || !_ads.IsRewardedReady)
            {
                _ui.PlayDenied();
                return;
            }

            _isShowingAd = true;
            _ui.PlayClick();
            try
            {
                if (await _ads.ShowRewardedAsync(_lifetime.Token, AdPlacements.HolidayGift) && _rewards.DoubleGift())
                {
                    _ui.PlayReward();
                    _haptics.Play(HapticStrength.Medium);
                    _view.PlayDoubled();
                }
            }
            finally
            {
                _isShowingAd = false;
                Render();
            }
        }

        private void Render()
        {
            var result = _session.Result.Value;
            var captured = result != null && result.Outcome == HuntOutcome.Captured;
            var winter = captured && _rewards.IsWinterCatch;
            var postcard = captured && _postcard.HasPostcard;
            _view.SetVisible(winter || postcard);
            if (!winter && !postcard)
                return;

            _view.SetLine(winter ? Line() : string.Empty);
            var festive = _rewards.FestiveEctoplasm;
            var canDouble = winter && festive > 0;
            _view.SetDouble(canDouble, !_rewards.IsDoubled && _ads.IsRewardedReady && !_isShowingAd,
                _rewards.IsDoubled ? Ui(DoubledKey, festive * 2) : Ui(DoubleKey));
            _view.SetPostcard(postcard);
        }

        private string Line()
        {
            string line;
            if (_rewards.IsHostCatch)
                line = Ui(TrophyKey);
            else if (_collection.IsHostCalled)
                line = Ui(HostCalledKey);
            else
                line = Ui(ProgressKey, Math.Min(_collection.WinterCatches, _collection.Goal), _collection.Goal);

            if (_rewards.Bonus > 0)
                line += Separator + Ui(BonusKey, _rewards.Bonus);

            var gift = _rewards.Gift;
            if (gift != null)
            {
                var lure = gift.IsLure ? _collection.FindLure(gift.LureId) : null;
                line += Separator + (gift.IsLure ? Ui(GiftLureKey, lure != null ? Ui(lure.NameKey) : gift.LureId) : Ui(GiftEctoKey, gift.Ectoplasm));
            }

            return line;
        }

        private string Ui(string key, params object[] args)
        {
            return _localization.Get(LocalizationTable.Ui, key, args);
        }
    }
}
