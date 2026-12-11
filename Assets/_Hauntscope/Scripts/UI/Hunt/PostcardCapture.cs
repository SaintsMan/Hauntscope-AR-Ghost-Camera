using System;
using System.Globalization;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Analytics;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Ghosts;
using Hauntscope.Gameplay.Holiday;
using Hauntscope.Gameplay.Hunt;
using Hauntscope.UI.Common;
using UnityEngine;
using VContainer.Unity;

namespace Hauntscope.UI.Hunt
{
    // «A postcard with a ghost» (GDD 5.45): while Holiday Nights runs, the very moment a ghost is caught is grabbed with
    // the festive frame, its name and the date, and kept for the result card to share through the system sheet.
    public sealed class PostcardCapture : ITickable, IDisposable
    {
        private const string TitleKey = "postcard.title";
        private const string ShareTextKey = "postcard.share_text";
        private const string ShareTitleKey = "postcard.share_title";
        private const string DateFormat = "dd.MM.yyyy";

        private readonly HuntSession _session;
        private readonly PostcardFrameView _frame;
        private readonly IPhotoStorage _storage;
        private readonly IShareService _share;
        private readonly PhotoConfig _photo;
        private readonly ILocalizationService _localization;
        private readonly PhotoSharing _sharing;
        private readonly HolidayCollection _holiday;
        private readonly HolidayAnalytics _analytics;
        private readonly IClock _clock;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private Ghost _watched;
        private bool _taken;

        public PostcardCapture(HuntSession session, PostcardFrameView frame, IPhotoStorage storage, IShareService share, PhotoConfig photo,
            ILocalizationService localization, PhotoSharing sharing, HolidayCollection holiday, HolidayAnalytics analytics, IClock clock)
        {
            _session = session;
            _frame = frame;
            _storage = storage;
            _share = share;
            _photo = photo;
            _localization = localization;
            _sharing = sharing;
            _holiday = holiday;
            _analytics = analytics;
            _clock = clock;
        }

        // The postcard of the last catch is stored and can be shared.
        public event Action Ready;

        public string FileName { get; private set; } = string.Empty;

        public string GhostId { get; private set; } = string.Empty;

        public bool HasPostcard => !string.IsNullOrEmpty(FileName);

        public void Tick()
        {
            var ghost = _session.Ghost.Value;
            if (!ReferenceEquals(ghost, _watched))
            {
                _watched = ghost;
                _taken = false;
                if (ghost != null)
                {
                    // Only the last postcard is kept: an unshared one from the hunt before is dropped.
                    if (HasPostcard)
                        _storage.Delete(FileName);
                    FileName = string.Empty;
                    GhostId = string.Empty;
                }
            }

            if (ghost == null || _taken || !ghost.IsCaptured || !_holiday.IsRunning)
                return;

            _taken = true;
            CaptureAsync(_session.GhostData, _lifetime.Token).Forget();
        }

        public void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        public void Share()
        {
            if (!HasPostcard || !_storage.Exists(FileName))
                return;

            var name = _sharing.GhostName(GhostId);
            _share.ShareImage(_storage.GetFullPath(FileName), Ui(ShareTextKey, name, _photo.StoreUrl), Ui(ShareTitleKey));
            _analytics.PostcardShared(GhostId);
        }

        private async UniTaskVoid CaptureAsync(GhostData ghost, CancellationToken cancellationToken)
        {
            if (ghost == null)
                return;

            var date = _clock.LocalNow.ToString(DateFormat, CultureInfo.InvariantCulture);
            _frame.Show(Ui(TitleKey), _sharing.GhostName(ghost.Id), date);
            Texture2D screen;
            try
            {
                await UniTask.WaitForEndOfFrame(cancellationToken);
                screen = ScreenCapture.CaptureScreenshotAsTexture();
            }
            finally
            {
                _frame.Hide();
            }

            try
            {
                FileName = _storage.Save(ScreenJpeg.Encode(screen, _photo.Width, _photo.JpegQuality));
                GhostId = ghost.Id;
            }
            finally
            {
                UnityEngine.Object.Destroy(screen);
            }

            Ready?.Invoke();
        }

        private string Ui(string key, params object[] args)
        {
            return _localization.Get(LocalizationTable.Ui, key, args);
        }
    }
}
