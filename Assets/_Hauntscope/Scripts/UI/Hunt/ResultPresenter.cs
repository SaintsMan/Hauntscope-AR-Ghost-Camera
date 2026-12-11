using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Ads;
using Hauntscope.Gameplay.Analytics;
using Hauntscope.Gameplay.Engagement;
using Hauntscope.Gameplay.Feedback;
using Hauntscope.Gameplay.Hunt;
using Hauntscope.Gameplay.Photo;
using Hauntscope.Gameplay.Shift;
using Hauntscope.UI.Common;
using UnityEngine;
using VContainer.Unity;

namespace Hauntscope.UI.Hunt
{
    public sealed class ResultPresenter : IStartable, IDisposable
    {
        private const string CapturedKey = "result.captured";
        private const string EscapedKey = "result.escaped";
        private const string RewardKey = "result.reward";
        private const string TimeKey = "result.time";
        private const string BatteryTipKey = "result.tip.battery";
        private const string LeftTipKey = "result.tip.left";
        private const string CaptureKey = "result.breakdown.capture";
        private const string ResearchKey = "result.breakdown.research";
        private const string FoundKey = "result.breakdown.found";
        private const string PhotoKey = "result.breakdown.photo";
        private const string NightKey = "result.breakdown.night";
        private const string SeparatorKey = "result.breakdown.separator";
        private const string NewEntryKey = "result.new_entry";
        private const string DeclassifiedKey = "result.declassified";
        private const string HuntAgainKey = "result.hunt_again";
        private const string NextKey = "result.next";
        private const string NewShiftKey = "result.new_shift";
        private const string ShiftKey = "result.breakdown.shift";
        private const string CandyKey = "halloween.result.candy";
        private const int SecondsPerMinute = 60;

        private readonly ResultView _view;
        private readonly HuntSession _session;
        private readonly ILocalizationService _localization;
        private readonly ISceneLoader _sceneLoader;
        private readonly UiFeedback _ui;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private readonly Func<int, string> _formatReward;
        private readonly RewardDoubler _doubler;
        private readonly AdBreak _adBreak;
        private readonly IAdsService _ads;
        private readonly PhotoTextures _textures;
        private readonly PhotoViewer _viewer;
        private readonly PhotoSharing _sharing;
        private readonly NightShift _shift;
        private readonly HuntLoot _loot;
        private readonly SecondChance _secondChance;
        private readonly LoginCalendar _calendar;
        private readonly ResultCardAnalytics _cardAnalytics;

        private Texture2D _photo;
        private PhotoShot _shownPhoto;

        private bool _isLeaving;

        public ResultPresenter(
            ResultView view,
            HuntSession session,
            ILocalizationService localization,
            ISceneLoader sceneLoader,
            UiFeedback ui,
            RewardDoubler doubler,
            AdBreak adBreak,
            IAdsService ads,
            PhotoTextures textures,
            PhotoViewer viewer,
            PhotoSharing sharing,
            NightShift shift,
            HuntLoot loot,
            SecondChance secondChance,
            LoginCalendar calendar,
            ResultCardAnalytics cardAnalytics)
        {
            _cardAnalytics = cardAnalytics;
            _secondChance = secondChance;
            _calendar = calendar;
            _loot = loot;
            _shift = shift;
            _textures = textures;
            _viewer = viewer;
            _sharing = sharing;
            _doubler = doubler;
            _adBreak = adBreak;
            _ads = ads;
            _view = view;
            _session = session;
            _localization = localization;
            _sceneLoader = sceneLoader;
            _ui = ui;
            _formatReward = FormatReward;
        }

        public void Start()
        {
            _session.Result.Changed += OnResultChanged;
            _localization.Changed += OnLanguageChanged;
            _view.HuntAgainClicked += OnHuntAgainClicked;
            _view.MenuClicked += OnMenuClicked;
            _view.DoubleClicked += OnDoubleClicked;
            _view.SecondChanceClicked += OnSecondChanceClicked;
            _view.PhotoClicked += OnPhotoClicked;
            _view.ShareClicked += OnShareClicked;
            _ads.AvailabilityChanged += RenderAds;
            _shift.Phase.Changed += OnShiftPhaseChanged;
            Render(_session.Result.Value);
        }

        public void Dispose()
        {
            _session.Result.Changed -= OnResultChanged;
            _localization.Changed -= OnLanguageChanged;
            _view.HuntAgainClicked -= OnHuntAgainClicked;
            _view.MenuClicked -= OnMenuClicked;
            _view.DoubleClicked -= OnDoubleClicked;
            _view.SecondChanceClicked -= OnSecondChanceClicked;
            _view.PhotoClicked -= OnPhotoClicked;
            _view.ShareClicked -= OnShareClicked;
            _ads.AvailabilityChanged -= RenderAds;
            _shift.Phase.Changed -= OnShiftPhaseChanged;
            PhotoTextures.Release(ref _photo);
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        private void OnResultChanged(HuntResult result)
        {
            Render(result);
        }

        private void OnLanguageChanged()
        {
            Render(_session.Result.Value);
        }

        // The shift hears about the result after the card has shown it, so the button catches up here.
        private void OnShiftPhaseChanged(ShiftPhase phase)
        {
            RenderHuntAgainLabel();
        }

        private void RenderHuntAgainLabel()
        {
            _view.SetHuntAgainLabel(_localization.Get(LocalizationTable.Ui, HuntAgainLabelKey()));
        }

        private void OnHuntAgainClicked()
        {
            if (_isLeaving)
                return;

            _ui.PlayClick();
            _cardAnalytics.Report(ResultCardAnalytics.HuntAgain);
            LeaveAsync(false, _lifetime.Token).Forget();
        }

        private void OnMenuClicked()
        {
            if (_isLeaving)
                return;

            _ui.PlayBack();
            _cardAnalytics.Report(ResultCardAnalytics.Menu);
            LeaveAsync(true, _lifetime.Token).Forget();
        }

        // An interstitial (when the policy allows one) plays on the way out of the card, never during a hunt, and not
        // after a hunt the player walked out of: that card is there to bring them back, not to sell an ad.
        private async UniTaskVoid LeaveAsync(bool toMenu, System.Threading.CancellationToken cancellationToken)
        {
            _isLeaving = true;
            try
            {
                // Never an ad between the rounds of a night shift, only once it is over (GDD 5.27).
                var abandoned = _session.Result.Value?.IsAbandoned ?? false;
                if (!abandoned && (toMenu || _shift.Phase.Value != ShiftPhase.BetweenRounds))
                    await _adBreak.TryShowAsync(toMenu, cancellationToken);
                if (toMenu)
                    await _sceneLoader.LoadAsync(SceneId.MainMenu, cancellationToken);
                else
                    _session.RequestHuntAgain();
            }
            finally
            {
                _isLeaving = false;
            }
        }

        private string HuntAgainLabelKey()
        {
            switch (_shift.Phase.Value)
            {
                case ShiftPhase.BetweenRounds:
                    return NextKey;
                case ShiftPhase.Ended:
                    return NewShiftKey;
                default:
                    return HuntAgainKey;
            }
        }

        private void OnPhotoClicked()
        {
            var photo = _session.Result.Value?.BestPhoto;
            if (photo == null)
                return;

            _ui.PlayClick();
            _viewer.Open(photo.Record);
        }

        private void OnShareClicked()
        {
            var photo = _session.Result.Value?.BestPhoto;
            if (photo == null)
                return;

            _ui.PlayClick();
            _sharing.Share(photo.Record);
        }

        // Decoded once per result: a language switch or a doubled reward re-renders the card with the same photo.
        private void RenderPhoto(HuntResult result)
        {
            var shot = result?.BestPhoto;
            if (shot == _shownPhoto)
                return;

            _shownPhoto = shot;
            PhotoTextures.Release(ref _photo);
            if (shot != null)
                _photo = _textures.Load(shot.Record.FileName);
            _view.SetPhoto(_photo, shot != null ? shot.Score.Stars : 0);
        }

        private void OnDoubleClicked()
        {
            _ui.PlayClick();
            DoubleAsync(_lifetime.Token).Forget();
        }

        private async UniTaskVoid DoubleAsync(System.Threading.CancellationToken cancellationToken)
        {
            RenderAds();
            if (await _doubler.DoubleAsync(cancellationToken))
                _ui.PlayReward();
            RenderAds();
        }

        private void OnSecondChanceClicked()
        {
            if (_isLeaving)
                return;

            _ui.PlayClick();
            _cardAnalytics.Report(ResultCardAnalytics.SecondChance);
            RetryAsync(_lifetime.Token).Forget();
        }

        private async UniTaskVoid RetryAsync(System.Threading.CancellationToken cancellationToken)
        {
            var retry = _secondChance.RetryAsync(cancellationToken);
            RenderAds();
            await retry;
            RenderAds();
        }

        private void RenderAds()
        {
            _view.SetDouble(_doubler.IsOffered, _doubler.CanDouble);
            _view.SetSecondChance(_secondChance.IsOffered);
            _secondChance.ReportOffered();
        }

        private string FormatReward(int amount)
        {
            return _localization.Get(LocalizationTable.Ui, RewardKey, amount);
        }

        private string Badge(HuntResult result)
        {
            if (result.IsDeclassified)
                return _localization.Get(LocalizationTable.Ui, DeclassifiedKey);
            return result.IsFirstCapture ? _localization.Get(LocalizationTable.Ui, NewEntryKey) : string.Empty;
        }

        // A ghost that was seen and still got away leaves a tip against that ghost; one never found in the lens
        // got away because the battery died, so the tip is about making a charge last.
        private string Tip(HuntResult result)
        {
            if (result.IsAbandoned)
                return _localization.Get(LocalizationTable.Ui, LeftTipKey);

            var tipKey = result.Ghost.Dossier.TipKey;
            return _session.IsSighted && !string.IsNullOrEmpty(tipKey)
                ? _localization.Get(LocalizationTable.Ghosts, tipKey)
                : _localization.Get(LocalizationTable.Ui, BatteryTipKey);
        }

        private string Breakdown(HuntResult result)
        {
            var separator = _localization.Get(LocalizationTable.Ui, SeparatorKey);
            var text = _localization.Get(LocalizationTable.Ui, CaptureKey, result.BaseReward * (result.IsDoubled ? 2 : 1));
            if (result.ResearchBonus > 0)
                text += separator + _localization.Get(LocalizationTable.Ui, ResearchKey, result.ResearchBonus);
            if (result.NightBonus > 0)
                text += separator + _localization.Get(LocalizationTable.Ui, NightKey, result.NightBonus);
            if (result.ShiftBonus > 0)
                text += separator + _localization.Get(LocalizationTable.Ui, ShiftKey, result.ShiftMultiplier, result.ShiftBonus);
            if (result.Found > 0)
                text += separator + _localization.Get(LocalizationTable.Ui, FoundKey, result.Found);
            if (result.PhotoReward > 0)
                text += separator + _localization.Get(LocalizationTable.Ui, PhotoKey, result.PhotoReward);
            if (_loot.Candy.Value > 0)
                text += separator + _localization.Get(LocalizationTable.Ui, CandyKey, _loot.Candy.Value);
            return text;
        }

        private void Render(HuntResult result)
        {
            _view.SetVisible(result != null);
            RenderPhoto(result);
            if (result == null)
                return;

            var captured = result.Outcome == HuntOutcome.Captured;
            RenderHuntAgainLabel();
            _view.SetTitle(_localization.Get(LocalizationTable.Ui, captured ? CapturedKey : EscapedKey), captured);
            _view.SetGhost(result.Ghost.Icon, result.Ghost.RimColor, captured);
            _view.SetBadge(Badge(result));
            _view.SetTip(captured ? string.Empty : Tip(result));
            _view.SetGhostName(_localization.Get(LocalizationTable.Ghosts, result.Ghost.NameKey));
            _view.SetReward(result.Reward, _formatReward);
            _view.SetBreakdown(captured ? Breakdown(result) : string.Empty);
            _view.SetTime(captured ? ThisCatchLeadsTo(result) : TimeLine(result));
            RenderAds();
        }

        private string TimeLine(HuntResult result)
        {
            var seconds = Mathf.FloorToInt(result.Duration);
            return _localization.Get(LocalizationTable.Ui, TimeKey, seconds / SecondsPerMinute, seconds % SecondsPerMinute);
        }

        // The best moment of the session is the one to say what comes tomorrow.
        private string ThisCatchLeadsTo(HuntResult result)
        {
            var tomorrow = RewardLine.Tomorrow(_calendar, _localization);
            return tomorrow.Length > 0 ? tomorrow : TimeLine(result);
        }
    }
}
