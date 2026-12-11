using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hauntscope.Core.Observables;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Analytics;
using Hauntscope.Gameplay.Environment;
using Hauntscope.Gameplay.Onboarding;
using Hauntscope.Gameplay.Progress;
using VContainer.Unity;

namespace Hauntscope.Gameplay.Hunt
{
    public sealed class HuntLauncher : IInitializable, IDisposable
    {
        private readonly IArAvailability _arAvailability;
        private readonly ICameraPermission _cameraPermission;
        private readonly IApplicationLifecycle _lifecycle;
        private readonly PlayerProgress _progress;
        private readonly PlayerProgressRepository _progressRepository;
        private readonly GameSettings _settings;
        private readonly SettingsRepository _settingsRepository;
        private readonly HuntLaunchOptions _options;
        private readonly ISceneLoader _sceneLoader;
        private readonly OnboardingFunnel _funnel;
        private readonly FirstHunt _firstHunt;
        private readonly ObservableValue<LaunchPrompt> _prompt = new ObservableValue<LaunchPrompt>(LaunchPrompt.None);
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();

        private bool _isBusy;
        private bool _festive;

        public HuntLauncher(
            IArAvailability arAvailability,
            ICameraPermission cameraPermission,
            IApplicationLifecycle lifecycle,
            PlayerProgress progress,
            PlayerProgressRepository progressRepository,
            GameSettings settings,
            SettingsRepository settingsRepository,
            HuntLaunchOptions options,
            ISceneLoader sceneLoader,
            OnboardingFunnel funnel,
            FirstHunt firstHunt)
        {
            _funnel = funnel;
            _firstHunt = firstHunt;
            _settings = settings;
            _settingsRepository = settingsRepository;
            _arAvailability = arAvailability;
            _cameraPermission = cameraPermission;
            _lifecycle = lifecycle;
            _progress = progress;
            _progressRepository = progressRepository;
            _options = options;
            _sceneLoader = sceneLoader;
        }

        public IReadOnlyObservableValue<LaunchPrompt> Prompt => _prompt;

        public void Initialize()
        {
            _lifecycle.Resumed += OnResumed;
        }

        public void Dispose()
        {
            _lifecycle.Resumed -= OnResumed;
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        public UniTask LaunchAsync(CancellationToken cancellationToken)
        {
            return RunExclusiveAsync(ResolveEnvironmentAsync, cancellationToken);
        }

        // The festive parlor of Holiday Nights (GDD 5.45): a Virtual Room hunt that needs no camera, whatever the menu mode.
        public UniTask LaunchFestiveAsync(CancellationToken cancellationToken)
        {
            return RunExclusiveAsync(LoadFestiveAsync, cancellationToken);
        }

        public UniTask AllowCameraAsync(CancellationToken cancellationToken)
        {
            switch (_prompt.Value)
            {
                case LaunchPrompt.CameraPermission:
                    return RunExclusiveAsync(RequestCameraAsync, cancellationToken);
                case LaunchPrompt.CameraSettings:
                    // The result arrives through OnResumed once the player comes back from the system settings.
                    _cameraPermission.OpenAppSettings();
                    return UniTask.CompletedTask;
                default:
                    return UniTask.CompletedTask;
            }
        }

        public UniTask PlayVirtualAsync(CancellationToken cancellationToken)
        {
            if (!IsCameraPrompt(_prompt.Value))
                return UniTask.CompletedTask;

            return RunExclusiveAsync(LoadVirtualAsync, cancellationToken);
        }

        public UniTask AcknowledgeVirtualRoomNoticeAsync(CancellationToken cancellationToken)
        {
            if (_prompt.Value != LaunchPrompt.VirtualRoomNotice)
                return UniTask.CompletedTask;

            _progress.MarkVirtualRoomNoticeShown();
            _progressRepository.Save(_progress);
            return RunExclusiveAsync(LoadVirtualAsync, cancellationToken);
        }

        // Back on a launch prompt returns to the menu without choosing: no request, no Virtual Room, and the notice
        // stays unseen. Ignored while a step is in flight, when the system dialog or ARCore install is on top anyway.
        public bool CancelPrompt()
        {
            if (_isBusy || _prompt.Value == LaunchPrompt.None)
                return false;

            _prompt.Value = LaunchPrompt.None;
            _funnel.Step(OnboardingFunnel.LaunchChoice, OnboardingFunnel.ChoiceBack);
            return true;
        }

        private async UniTask RunExclusiveAsync(Func<CancellationToken, UniTask> step, CancellationToken cancellationToken)
        {
            // The permission dialog and ARCore install pause the app, so taps and Resumed can race an in-flight step.
            if (_isBusy)
                return;

            _isBusy = true;
            try
            {
                await step(cancellationToken);
            }
            finally
            {
                _isBusy = false;
            }
        }

        private async UniTask ResolveEnvironmentAsync(CancellationToken cancellationToken)
        {
            _funnel.Step(OnboardingFunnel.HuntTap);

            // The first hunt may skip the camera dialog altogether; the menu's own mode stays as the player set it.
            if (_firstHunt.StartsInVirtualRoom && _options.Mode == HuntMode.Single)
            {
                await LoadAsync(HuntEnvironment.Virtual, cancellationToken);
                return;
            }

            // A player who picked the Virtual Room needs no AR check, camera or explanation.
            if (_settings.Environment.Value == HuntEnvironment.Virtual)
            {
                await LoadAsync(HuntEnvironment.Virtual, cancellationToken);
                return;
            }

            var availability = await _arAvailability.CheckAsync(cancellationToken);
            if (availability == ArAvailabilityResult.NeedsInstall)
            {
                var installed = await _arAvailability.TryInstallAsync(cancellationToken);
                availability = installed ? ArAvailabilityResult.Supported : ArAvailabilityResult.Unsupported;
            }

            if (availability != ArAvailabilityResult.Supported)
            {
                _funnel.Step(OnboardingFunnel.ArUnavailable);
                await ContinueWithoutArAsync(cancellationToken);
                return;
            }

            if (_cameraPermission.IsGranted)
            {
                await LoadAsync(HuntEnvironment.Ar, cancellationToken);
                return;
            }

            // The system dialog is only raised from the explanation screen's button: a player who knows why the
            // camera is needed rarely denies it, and Android stops showing the dialog after the second denial.
            _prompt.Value = LaunchPrompt.CameraPermission;
            _funnel.Step(OnboardingFunnel.CameraPrompt);
        }

        private async UniTask RequestCameraAsync(CancellationToken cancellationToken)
        {
            var result = await _cameraPermission.RequestAsync(cancellationToken);
            switch (result)
            {
                case PermissionResult.Granted:
                    await LoadAsync(HuntEnvironment.Ar, cancellationToken);
                    break;
                case PermissionResult.DeniedPermanently:
                    _prompt.Value = LaunchPrompt.CameraSettings;
                    break;
                default:
                    _prompt.Value = LaunchPrompt.CameraPermission;
                    break;
            }
        }

        private UniTask ContinueWithoutArAsync(CancellationToken cancellationToken)
        {
            if (_progress.VirtualRoomNoticeShown)
                return LoadVirtualAsync(cancellationToken);

            _prompt.Value = LaunchPrompt.VirtualRoomNotice;
            return UniTask.CompletedTask;
        }

        // Choosing the Virtual Room from a prompt (no camera, or no AR) becomes the menu's mode, so the next
        // START HUNT goes straight there instead of asking again; the menu switch turns the camera back on.
        private UniTask LoadVirtualAsync(CancellationToken cancellationToken)
        {
            if (_settings.Environment.Value != HuntEnvironment.Virtual)
            {
                _settings.SetEnvironment(HuntEnvironment.Virtual);
                _settingsRepository.Save(_settings);
            }

            return LoadAsync(HuntEnvironment.Virtual, cancellationToken);
        }

        // The prompt stays on screen until the Hunt scene is up, so the screen transition switches off the popup the
        // player just tapped instead of an empty menu.
        private async UniTask LoadAsync(HuntEnvironment environment, CancellationToken cancellationToken)
        {
            _funnel.Step(OnboardingFunnel.LaunchChoice, environment == HuntEnvironment.Ar ? OnboardingFunnel.ChoiceAr : OnboardingFunnel.ChoiceVirtual);
            _options.Select(environment);
            _options.SelectRoom(environment == HuntEnvironment.Virtual && _festive ? VirtualRoomId.FestiveParlor : VirtualRoomId.Studio);
            if (_festive)
                _options.SelectMode(HuntMode.Single);
            _festive = false;
            try
            {
                await _sceneLoader.LoadAsync(SceneId.Hunt, cancellationToken);
            }
            finally
            {
                _prompt.Value = LaunchPrompt.None;
            }
        }

        private UniTask LoadFestiveAsync(CancellationToken cancellationToken)
        {
            _festive = true;
            return LoadAsync(HuntEnvironment.Virtual, cancellationToken);
        }

        private void OnResumed()
        {
            if (_isBusy || !IsCameraPrompt(_prompt.Value) || !_cameraPermission.IsGranted)
                return;

            RunExclusiveAsync(LoadArAsync, _lifetime.Token).Forget();
        }

        private UniTask LoadArAsync(CancellationToken cancellationToken)
        {
            return LoadAsync(HuntEnvironment.Ar, cancellationToken);
        }

        private static bool IsCameraPrompt(LaunchPrompt prompt)
        {
            return prompt == LaunchPrompt.CameraPermission || prompt == LaunchPrompt.CameraSettings;
        }
    }
}
