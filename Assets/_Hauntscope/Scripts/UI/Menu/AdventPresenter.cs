using System;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Feedback;
using Hauntscope.Gameplay.Holiday;
using UnityEngine;
using VContainer.Unity;

namespace Hauntscope.UI.Menu
{
    // The advent calendar screen (GDD 5.45): every window with its state, what the open one holds, and the streak that
    // brings the star ghost. A window opens on its day and can still be taken the day after.
    public sealed class AdventPresenter : IStartable, IDisposable
    {
        private const string StreakKey = "advent.streak";
        private const string StarKey = "advent.star_earned";
        private const string ClaimKey = "advent.claim";
        private const string ClaimedKey = "advent.claimed_today";
        private const string NothingKey = "advent.come_back";
        private const string EctoplasmKey = "advent.reward.ectoplasm";
        private const string LureKey = "advent.reward.lure";
        private const string SkinKey = "advent.reward.skin";
        private const string GhostKey = "advent.reward.ghost";
        private const string GearKey = "advent.reward.gear";
        private const string StarNowKey = "advent.star_now";
        private const string Source = "advent";

        private static readonly Color EctoplasmColor = new Color(0.24f, 1f, 0.43f, 1f);
        private static readonly Color GhostColor = new Color(1f, 0.82f, 0.4f, 1f);

        private readonly AdventView _view;
        private readonly HolidayCollection _collection;
        private readonly HolidayConfig _config;
        private readonly GhostConfig _ghosts;
        private readonly MenuNavigation _navigation;
        private readonly ILocalizationService _localization;
        private readonly UiFeedback _ui;
        private readonly IHaptics _haptics;
        private string _lastClaim = string.Empty;

        public AdventPresenter(AdventView view, HolidayCollection collection, HolidayConfig config, GhostConfig ghosts, MenuNavigation navigation,
            ILocalizationService localization, UiFeedback ui, IHaptics haptics)
        {
            _view = view;
            _collection = collection;
            _config = config;
            _ghosts = ghosts;
            _navigation = navigation;
            _localization = localization;
            _ui = ui;
            _haptics = haptics;
        }

        private bool IsShown => _navigation.Current.Value == MenuScreen.Advent;

        public void Start()
        {
            _navigation.Current.Changed += OnScreenChanged;
            _collection.Changed += Render;
            _localization.Changed += Render;
            _view.BackClicked += OnBackClicked;
            _view.ClaimClicked += OnClaimClicked;
            OnScreenChanged(_navigation.Current.Value);
        }

        public void Dispose()
        {
            _navigation.Current.Changed -= OnScreenChanged;
            _collection.Changed -= Render;
            _localization.Changed -= Render;
            _view.BackClicked -= OnBackClicked;
            _view.ClaimClicked -= OnClaimClicked;
        }

        private void OnScreenChanged(MenuScreen screen)
        {
            _view.SetVisible(IsShown);
            if (IsShown)
            {
                _lastClaim = string.Empty;
                _collection.Join(Source);
            }

            Render();
        }

        private void OnBackClicked()
        {
            _ui.PlayBack();
            _navigation.Back();
        }

        private void OnClaimClicked()
        {
            var day = _collection.Calendar.FirstClaimable;
            var claim = day > 0 ? _collection.ClaimAdvent(day) : null;
            if (claim == null)
            {
                _ui.PlayDenied();
                return;
            }

            _ui.PlayReward();
            _haptics.Play(HapticStrength.Medium);
            _lastClaim = claim.StarEarned ? Ui(StarNowKey, GhostName(_config.StarGhostId)) : Describe(claim.Reward);
            Render();
            if (day - 1 < _view.CellCount)
                _view.Cell(day - 1).PlayClaimed();
        }

        private void Render()
        {
            if (!IsShown)
                return;

            var calendar = _collection.Calendar;
            for (var i = 0; i < _view.CellCount; i++)
            {
                var day = i + 1;
                var cell = _view.Cell(i);
                var shown = day <= calendar.TotalDays;
                cell.gameObject.SetActive(shown);
                if (!shown)
                    continue;

                var window = calendar.RewardOf(day);
                cell.SetContent(day.ToString(), IconOf(window, out var color), color, calendar.StateOf(day));
            }

            var streak = _collection.Calendar.Streak;
            var streakText = _collection.Calendar.StreakForStar <= 0 ? string.Empty
                : StarEarned ? Ui(StarKey) : Ui(StreakKey, Math.Min(streak, calendar.StreakForStar), calendar.StreakForStar);
            var open = calendar.FirstClaimable;
            var reward = open > 0 ? Describe(calendar.RewardOf(open)) : !string.IsNullOrEmpty(_lastClaim) ? _lastClaim : Ui(NothingKey);
            _view.SetFooter(streakText, reward, open > 0 ? Ui(ClaimKey) : Ui(ClaimedKey), open > 0);
        }

        private bool StarEarned => _collection.Calendar.Streak >= _collection.Calendar.StreakForStar || IsStarInvitedOrCaught;

        private bool IsStarInvitedOrCaught => _collection.PendingInvite == _config.StarGhostId || _collection.HasCaught(_config.StarGhostId);

        private Sprite IconOf(AdventDay reward, out Color color)
        {
            color = Color.white;
            if (reward == null)
                return null;

            if (!string.IsNullOrEmpty(reward.GhostId))
            {
                color = GhostColor;
                return _view.GhostIcon;
            }

            if (!string.IsNullOrEmpty(reward.LureId))
            {
                var lure = _collection.FindLure(reward.LureId);
                if (lure != null && lure.Icon != null)
                    return lure.Icon;
            }

            var skin = FindSkin(reward.SkinId);
            if (skin != null && skin.Icon != null)
                return skin.Icon;

            var bundle = reward.ToBundle();
            if (bundle.Gear != null)
                return _view.GearIcon;

            color = EctoplasmColor;
            return _view.EctoplasmIcon;
        }

        private string Describe(AdventDay reward)
        {
            if (reward == null)
                return string.Empty;

            if (!string.IsNullOrEmpty(reward.GhostId))
                return Ui(GhostKey, GhostName(reward.GhostId));

            if (!string.IsNullOrEmpty(reward.LureId))
            {
                var lure = _collection.FindLure(reward.LureId);
                return Ui(LureKey, lure != null ? Ui(lure.NameKey) : reward.LureId, Math.Max(1, reward.LureCount));
            }

            var skin = FindSkin(reward.SkinId);
            if (skin != null)
                return Ui(SkinKey, Ui(skin.NameKey));

            var bundle = reward.ToBundle();
            if (bundle.Gear != null)
                return Ui(GearKey, _localization.Get(LocalizationTable.Store, bundle.Gear.NameKey), bundle.GearCount, bundle.Ectoplasm);

            return Ui(EctoplasmKey, reward.Ectoplasm);
        }

        private HolidaySkin FindSkin(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;

            foreach (var skin in _config.Skins)
            {
                if (skin.Id == id)
                    return skin;
            }

            return null;
        }

        private string GhostName(string id)
        {
            foreach (var ghost in _ghosts.Ghosts)
            {
                if (ghost.Id == id)
                    return _localization.Get(LocalizationTable.Ghosts, ghost.NameKey);
            }

            return id;
        }

        private string Ui(string key, params object[] args)
        {
            return _localization.Get(LocalizationTable.Ui, key, args);
        }
    }
}
