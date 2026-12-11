using System;
using Hauntscope.AR;
using Hauntscope.Gameplay.Ads;
using Hauntscope.Gameplay.Analytics;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Environment;
using Hauntscope.Gameplay.Feedback;
using Hauntscope.Gameplay.Ghosts;
using Hauntscope.Gameplay.Holiday;
using Hauntscope.Gameplay.Hunt;
using Hauntscope.Gameplay.Iap;
using Hauntscope.Gameplay.Onboarding;
using Hauntscope.Gameplay.Hunt.Tips;
using Hauntscope.Gameplay.Hunt.States;
using Hauntscope.Gameplay.Photo;
using Hauntscope.Gameplay.Pickups;
using Hauntscope.Gameplay.Season;
using Hauntscope.Gameplay.Shift;
using Hauntscope.Gameplay.Store;
using Hauntscope.Gameplay.Tools;
using Hauntscope.Infrastructure.Rendering;
using Hauntscope.Infrastructure.Vfx;
using Hauntscope.UI.Common;
using Hauntscope.UI.Hunt;
using Hauntscope.VirtualRoom;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using VContainer;
using VContainer.Unity;

namespace Hauntscope.Bootstrap
{
    public sealed class HuntLifetimeScope : LifetimeScope
    {
        [SerializeField] private GameObject _arRig;
        [SerializeField] private GameObject _virtualRig;
        [SerializeField] private Camera _virtualCamera;
        [SerializeField] private Collider _virtualFloor;
        [SerializeField] private VirtualPointerInput _virtualInput;
        [SerializeField] private VirtualJoystick _virtualJoystick;
        [SerializeField] private GameObject _studioRoom;
        [SerializeField] private GameObject _festiveRoom;
        [SerializeField] private Collider _festiveFloor;
        [SerializeField] private Transform _festiveCameraStart;
        [SerializeField] private Light _virtualIlluminator;

        protected override void Configure(IContainerBuilder builder)
        {
            // The only place that knows which environment is live: everything below talks to the same interfaces.
            var options = Parent.Container.Resolve<HuntLaunchOptions>();
            var environment = options.Environment;
            _arRig.SetActive(environment == HuntEnvironment.Ar);
            _virtualRig.SetActive(environment == HuntEnvironment.Virtual);
            _virtualJoystick.gameObject.SetActive(environment == HuntEnvironment.Virtual);
            if (environment == HuntEnvironment.Ar)
                RegisterArEnvironment(builder);
            else
                RegisterVirtualEnvironment(builder, options.IsFestive && _festiveRoom != null);
            builder.RegisterEntryPoint<OcclusionSync>();
            RegisterHoliday(builder);

            builder.Register<RoomCalibration>(Lifetime.Singleton);
            builder.Register<SpawnPointSelector>(Lifetime.Singleton);
            builder.Register<GhostSelector>(Lifetime.Singleton);
            builder.Register<GhostFactory>(Lifetime.Singleton);
            builder.Register<ScarePolicy>(Lifetime.Singleton);

            builder.Register<HuntModifiers>(Lifetime.Singleton);
            RegisterShift(builder);
            builder.Register<HuntLoadout>(Lifetime.Singleton);
            builder.Register<RookieAssist>(Lifetime.Singleton);
            builder.RegisterEntryPoint<OfferMomentRecorder>();
            builder.Register<SpareBatteries>(Lifetime.Singleton);
            builder.Register<HuntSession>(Lifetime.Singleton);
            builder.RegisterEntryPoint<HuntAnalytics>();
            builder.RegisterEntryPoint<HuntPhaseFunnel>();
            builder.Register<HuntLoot>(Lifetime.Singleton);
            builder.RegisterEntryPoint<HuntReportBuilder>().AsSelf();
            builder.Register<RewardDoubler>(Lifetime.Singleton);
            builder.Register<SecondChance>(Lifetime.Singleton);
            builder.Register<ResultCardAnalytics>(Lifetime.Singleton);
            builder.Register<PickupFactory>(Lifetime.Singleton).As<IPickupFactory>();
            builder.Register<PickupSpotSelector>(Lifetime.Singleton);
            builder.Register<PickupField>(Lifetime.Singleton);
            builder.RegisterEntryPoint<PickupFeedback>();
            builder.RegisterEntryPoint<EmergencyCharge>().AsSelf();
            builder.RegisterEntryPoint<HuntPause>().AsSelf();
            builder.Register<HuntExit>(Lifetime.Singleton);
            builder.Register<GhostLens>(Lifetime.Singleton).As<ILensSight>().AsSelf();
            builder.RegisterEntryPoint<CandyPayout>().AsSelf();
            builder.Register<SpiritBox>(Lifetime.Singleton);
            builder.Register<NightVision>(Lifetime.Singleton).As<IViewMode>().AsSelf();
            builder.Register<ThermalVision>(Lifetime.Singleton).As<IViewMode>().AsSelf();
            builder.Register<UvFlashlight>(Lifetime.Singleton).As<IViewMode>().As<IRevealingLight>().AsSelf();
            builder.RegisterComponentInHierarchy<UvTrailView>().As<IUvTrailView>();
            builder.RegisterEntryPoint<UvTrailFeedback>();
            builder.Register<ViewSelector>(Lifetime.Singleton);
            builder.Register<EvpRecorder>(Lifetime.Singleton);
            builder.RegisterEntryPoint<UrpViewFilter>().As<IViewFilter>();
            builder.Register<CaptureRateCalculator>(Lifetime.Singleton);
            builder.Register<CaptureBeam>(Lifetime.Singleton);
            builder.Register<Toolbelt>(Lifetime.Singleton);
            builder.Register<Battery>(Lifetime.Singleton);
            builder.Register<EmfRadar>(Lifetime.Singleton);
            builder.RegisterEntryPoint<EmfFeedback>();
            builder.RegisterEntryPoint<SpiritBoxFeedback>();
            builder.RegisterEntryPoint<EvpFeedback>();
            builder.RegisterEntryPoint<ViewModeFeedback>();
            builder.RegisterEntryPoint<HuntFeedback>();
            builder.RegisterEntryPoint<ColdSpotFeedback>();
            builder.RegisterComponentInHierarchy<CaptureBeamView>().As<IBeamView>();
            builder.RegisterEntryPoint<BeamFeedback>();
            builder.RegisterEntryPoint<HuntAmbience>().AsSelf();
            builder.Register<HuntMusicMix>(Lifetime.Singleton);
            builder.RegisterEntryPoint<HuntMusic>();
            builder.RegisterEntryPoint<PooledVfxPlayer>();

            builder.Register<ScanState>(Lifetime.Singleton);
            builder.Register<HuntingState>(Lifetime.Singleton);
            builder.Register<ResultState>(Lifetime.Singleton);
            builder.Register<ShiftBreakState>(Lifetime.Singleton);
            builder.RegisterEntryPoint<HuntFlow>();
            builder.RegisterEntryPoint<TutorialFlow>().AsSelf();
            builder.RegisterEntryPoint<OnboardingAnalytics>();
            builder.RegisterEntryPoint<ToolFeatureReporter>();
            RegisterTips(builder);

            builder.RegisterComponentInHierarchy<CameraFrameView>();
            builder.RegisterEntryPoint<CameraFramePresenter>();
            builder.RegisterComponentInHierarchy<ScanHudView>();
            builder.RegisterEntryPoint<ScanHudPresenter>();
            builder.RegisterComponentInHierarchy<HuntHudView>();
            builder.RegisterEntryPoint<HuntHudPresenter>();
            builder.RegisterComponentInHierarchy<SpiritBoxView>();
            builder.RegisterEntryPoint<SpiritBoxPresenter>();
            builder.RegisterComponentInHierarchy<EvpView>();
            builder.RegisterEntryPoint<EvpPresenter>();
            builder.RegisterComponentInHierarchy<ViewModeView>();
            builder.RegisterEntryPoint<ViewModePresenter>();
            builder.RegisterComponentInHierarchy<EmfBlipsView>();
            builder.RegisterEntryPoint<EmfBlipsPresenter>();
            builder.RegisterComponentInHierarchy<CarveFaceView>();
            builder.RegisterEntryPoint<CarveFacePresenter>();
            builder.RegisterComponentInHierarchy<SupplyHudView>();
            builder.RegisterEntryPoint<SupplyHudPresenter>();
            builder.RegisterComponentInHierarchy<EmergencyChargeView>();
            builder.RegisterEntryPoint<EmergencyChargePresenter>();
            builder.RegisterComponentInHierarchy<ResultView>();
            builder.RegisterEntryPoint<ResultPresenter>();
            builder.RegisterComponentInHierarchy<CrossPromoView>();
            builder.RegisterEntryPoint<CrossPromoPresenter>();
            builder.RegisterComponentInHierarchy<ShiftSummaryView>();
            builder.RegisterEntryPoint<ShiftSummaryPresenter>();
            builder.RegisterComponentInHierarchy<ShiftBreakView>();
            builder.RegisterEntryPoint<ShiftBreakPresenter>();
            builder.RegisterComponentInHierarchy<ShiftHudView>();
            builder.RegisterEntryPoint<ShiftHudPresenter>();
            builder.RegisterComponentInHierarchy<ContractToastView>();
            builder.RegisterEntryPoint<ContractToastPresenter>();
            builder.RegisterComponentInHierarchy<TapeToastView>();
            builder.RegisterEntryPoint<TapeToastPresenter>();
            builder.RegisterComponentInHierarchy<TrackingLostView>();
            builder.RegisterEntryPoint<TrackingLostPresenter>();
            builder.RegisterComponentInHierarchy<PauseView>();
            builder.RegisterEntryPoint<PausePresenter>();
            builder.RegisterComponentInHierarchy<TutorialView>();
            RegisterPhotos(builder);
            builder.RegisterEntryPoint<TutorialPresenter>();
        }

        // Always registered: in a single hunt the night shift simply stays off.
        // Rules are asked in this order, so it is also their priority when two come up at once.
        private static void RegisterTips(IContainerBuilder builder)
        {
            builder.Register<FieldTipContext>(Lifetime.Singleton);
            builder.Register<ShiftBreakTipRule>(Lifetime.Singleton).As<IFieldTipRule>();
            RegisterGhostTip(builder, FieldTipId.Cat, tips => tips.CatGhostId);
            RegisterGhostTip(builder, FieldTipId.Negative, tips => tips.NegativeGhostId);
            RegisterGhostTip(builder, FieldTipId.Mara, tips => tips.MaraGhostId);
            RegisterGhostTip(builder, FieldTipId.JackOLantern, tips => tips.JackGhostId);
            RegisterGhostTip(builder, FieldTipId.Kaidannyk, tips => tips.KaidannykGhostId);
            RegisterGhostTip(builder, FieldTipId.Domovyk, tips => tips.DomovykGhostId);
            builder.Register<WitchingHourTipRule>(Lifetime.Singleton).As<IFieldTipRule>();
            builder.Register<SpiritBoxTipRule>(Lifetime.Singleton).As<IFieldTipRule>();
            builder.Register<IFieldTipRule>(resolver => new ViewModeTipRule(FieldTipId.NightVision, resolver.Resolve<NightVision>()), Lifetime.Scoped);
            builder.Register<IFieldTipRule>(resolver => new ViewModeTipRule(FieldTipId.Thermal, resolver.Resolve<ThermalVision>()), Lifetime.Scoped);
            builder.Register<IFieldTipRule>(resolver => new ViewModeTipRule(FieldTipId.Uv, resolver.Resolve<UvFlashlight>()), Lifetime.Scoped);
            builder.Register<EvpTipRule>(Lifetime.Singleton).As<IFieldTipRule>();
            builder.Register<StaggerTipRule>(Lifetime.Singleton).As<IFieldTipRule>();
            builder.Register<ColdSpotTipRule>(Lifetime.Singleton).As<IFieldTipRule>();
            builder.Register<CloseInTipRule>(Lifetime.Singleton).As<IFieldTipRule>();
            builder.Register<PhotoTipRule>(Lifetime.Singleton).As<IFieldTipRule>();
            builder.RegisterEntryPoint<FieldTips>().AsSelf();
            builder.RegisterComponentInHierarchy<FieldTipView>();
            builder.RegisterEntryPoint<FieldTipPresenter>();
        }

        // Scoped, not Singleton: VContainer refuses two Singletons of one implementation type in a collection, and this
        // scope lives exactly as long as the hunt anyway.
        private static void RegisterGhostTip(IContainerBuilder builder, FieldTipId id, Func<TipsConfig, string> ghostId)
        {
            builder.Register<IFieldTipRule>(resolver => new GhostTipRule(id, ghostId(resolver.Resolve<TipsConfig>())), Lifetime.Scoped);
        }

        private static void RegisterShift(IContainerBuilder builder)
        {
            builder.Register<ShiftDifficulty>(Lifetime.Singleton);
            builder.Register<ShiftPerkPicker>(Lifetime.Singleton);
            builder.Register<ShiftPerkTarget>(Lifetime.Singleton);
            builder.Register<NightShift>(Lifetime.Singleton);
        }

        // The spirit camera's gameplay, the capture that renders the photo, and every screen that shows one.
        private static void RegisterPhotos(IContainerBuilder builder)
        {
            builder.Register<PhotoScorer>(Lifetime.Singleton);
            builder.Register<SpiritCamera>(Lifetime.Singleton).As<IShutter>().AsSelf();
            builder.Register<PhotoViewer>(Lifetime.Singleton);
            builder.RegisterComponentInHierarchy<PhotoFrameView>();
            builder.RegisterComponentInHierarchy<PhotoFlashView>();
            builder.Register<HudPhotoCapture>(Lifetime.Singleton).As<IPhotoCapture>();
            builder.RegisterEntryPoint<PhotoFeedback>();
            builder.RegisterComponentInHierarchy<ShutterView>();
            builder.RegisterEntryPoint<ShutterPresenter>();
            builder.RegisterComponentInHierarchy<PhotoToastView>();
            builder.RegisterEntryPoint<PhotoToastPresenter>();
            builder.RegisterComponentInHierarchy<PhotoViewerView>();
            builder.RegisterEntryPoint<PhotoViewerPresenter>();
            builder.RegisterEntryPoint<PhotoViewerBackHandler>();
            RegisterPrank(builder);
        }

        // The prank photo (GDD 5.33.6): the same camera and photo frame, a posed ghost instead of a hunted one.
        private static void RegisterPrank(IContainerBuilder builder)
        {
            builder.Register<GhostViewSpawner>(Lifetime.Singleton).As<IGhostViewSpawner>();
            builder.Register<PrankPhotoMode>(Lifetime.Singleton).As<IShutter>().AsSelf();
            builder.Register<PrankState>(Lifetime.Singleton);
            builder.RegisterComponentInHierarchy<PrankPhotoView>();
            builder.RegisterEntryPoint<PrankPhotoPresenter>();
        }

        private static void RegisterArEnvironment(IContainerBuilder builder)
        {
            // In AR the lures the agent sets down are what draws the ghosts.
            builder.Register<LureField>(Lifetime.Singleton).AsSelf().As<IHauntAnchors>();
            builder.RegisterComponentInHierarchy<ARPlaneManager>();
            builder.RegisterComponentInHierarchy<XROrigin>();
            builder.Register<ArPlaneProvider>(Lifetime.Singleton).As<IPlaneProvider>();
            builder.Register<ArCameraPose>(Lifetime.Singleton).As<ICameraPose>();
            builder.Register<ArTrackingStatus>(Lifetime.Singleton).As<ITrackingStatus>();
            builder.RegisterComponentInHierarchy<AROcclusionManager>();
            builder.Register<ArOcclusionService>(Lifetime.Singleton).As<IOcclusionService>();
            builder.Register<ArHideSpotProvider>(Lifetime.Singleton).As<IHideSpotProvider>();
            // Nothing asks for it; it listens to the static AR session from the moment the scope is built.
            builder.Register<ArSessionDiagnostics>(Lifetime.Singleton);
            builder.RegisterBuildCallback(container => container.Resolve<ArSessionDiagnostics>());
            builder.RegisterComponentInHierarchy<ARSession>();
            builder.Register<ArSessionShutdown>(Lifetime.Singleton);
            builder.RegisterBuildCallback(container => container.Resolve<ArSessionShutdown>());
        }

        // Holiday Nights in the hunt (GDD 5.45): the winter ghost draw, lures in AR and what a winter catch pays.
        private static void RegisterHoliday(IContainerBuilder builder)
        {
            builder.Register<HolidayGhostPicker>(Lifetime.Singleton);
            builder.Register<LureViewFactory>(Lifetime.Singleton).As<ILureViewFactory>();
            builder.RegisterEntryPoint<HolidayHuntRewards>().AsSelf();
            builder.RegisterComponentInHierarchy<LureHudView>();
            builder.RegisterEntryPoint<LureHudPresenter>();
            builder.RegisterComponentInHierarchy<HolidayHudView>();
            builder.RegisterEntryPoint<HolidayHudPresenter>();
            builder.RegisterComponentInHierarchy<PostcardFrameView>();
            builder.RegisterEntryPoint<PostcardCapture>().AsSelf();
            builder.RegisterComponentInHierarchy<HolidayResultView>();
            builder.RegisterEntryPoint<HolidayResultPresenter>();
        }

        // The festive parlor stands in the same place as the studio; only the one in use is switched on.
        private void RegisterVirtualEnvironment(IContainerBuilder builder, bool festive)
        {
            // The studio root carries the pointer input both rooms share, so only its parts are switched off.
            if (_studioRoom != null)
            {
                foreach (Transform part in _studioRoom.transform)
                    part.gameObject.SetActive(!festive);
            }

            // The parlor is lit by its fire, candles and tree: the camcorder lamp would flatten it.
            if (_virtualIlluminator != null)
                _virtualIlluminator.enabled = !festive;
            if (_festiveRoom != null)
                _festiveRoom.SetActive(festive);
            if (festive && _festiveCameraStart != null)
                _virtualCamera.transform.SetPositionAndRotation(_festiveCameraStart.position, _festiveCameraStart.rotation);

            var studio = _studioRoom != null ? _studioRoom.transform : _virtualRig.transform;
            var room = festive ? _festiveRoom.transform : studio;
            builder.Register<LureField>(Lifetime.Singleton);
            builder.Register<VirtualHauntAnchors>(Lifetime.Singleton).As<IHauntAnchors>().WithParameter(room);
            builder.RegisterComponent(_virtualInput);
            builder.RegisterComponent(_virtualJoystick);
            builder.Register<VirtualPlaneProvider>(Lifetime.Singleton).As<IPlaneProvider>().WithParameter(festive ? _festiveFloor : _virtualFloor);
            builder.Register<VirtualCameraPose>(Lifetime.Singleton).As<ICameraPose>().WithParameter(_virtualCamera);
            builder.Register<VirtualTrackingStatus>(Lifetime.Singleton).As<ITrackingStatus>();
            builder.Register<NullOcclusionService>(Lifetime.Singleton).As<IOcclusionService>();
            builder.RegisterEntryPoint<VirtualCameraController>().WithParameter(_virtualCamera);
            builder.Register<VirtualHideSpotProvider>(Lifetime.Singleton).As<IHideSpotProvider>().WithParameter(room);
        }
    }
}
