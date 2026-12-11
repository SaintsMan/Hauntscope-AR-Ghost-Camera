using UnityEngine;

namespace Hauntscope.Gameplay.Config
{
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Hauntscope/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [SerializeField, Min(1)] private int _targetFrameRate = 60;
        [SerializeField] private RoomConfig _room = new RoomConfig();
        [SerializeField] private GhostConfig _ghost = new GhostConfig();
        [SerializeField] private EmfConfig _emf = new EmfConfig();
        [SerializeField] private HapticsConfig _haptics = new HapticsConfig();
        [SerializeField] private ToolsConfig _tools = new ToolsConfig();
        [SerializeField] private HudConfig _hud = new HudConfig();
        [SerializeField] private ScareConfig _scare = new ScareConfig();
        [SerializeField] private AudioConfig _audio = new AudioConfig();
        [SerializeField] private VfxConfig _vfx = new VfxConfig();
        [SerializeField] private TrackingConfig _tracking = new TrackingConfig();
        [SerializeField] private LaunchConfig _launch = new LaunchConfig();
        [SerializeField] private VirtualConfig _virtual = new VirtualConfig();
        [SerializeField] private TutorialConfig _tutorial = new TutorialConfig();
        [SerializeField] private BootConfig _boot = new BootConfig();
        [SerializeField] private ReviewConfig _review = new ReviewConfig();
        [SerializeField] private StoreConfig _store = new StoreConfig();
        [SerializeField] private PickupConfig _pickups = new PickupConfig();
        [SerializeField] private EmergencyConfig _emergency = new EmergencyConfig();
        [SerializeField] private ResearchConfig _research = new ResearchConfig();
        [SerializeField] private AdsConfig _ads = new AdsConfig();
        [SerializeField] private AdUnitsConfig _adUnits = new AdUnitsConfig();
        [SerializeField] private CaptureConfig _capture = new CaptureConfig();
        [SerializeField] private PhotoConfig _photo = new PhotoConfig();
        [SerializeField] private HideConfig _hide = new HideConfig();
        [SerializeField] private NightConfig _night = new NightConfig();
        [SerializeField] private ShiftConfig _shift = new ShiftConfig();
        [SerializeField] private ContractConfig _contracts = new ContractConfig();
        [SerializeField] private LoginConfig _login = new LoginConfig();
        [SerializeField] private TipsConfig _tips = new TipsConfig();
        [SerializeField] private SpiritBoxConfig _spiritBox = new SpiritBoxConfig();
        [SerializeField] private ViewConfig _view = new ViewConfig();
        [SerializeField] private EvpRecorderConfig _evp = new EvpRecorderConfig();
        [SerializeField] private PrankPhotoConfig _prank = new PrankPhotoConfig();
        [SerializeField] private MusicConfig _music = new MusicConfig();
        [SerializeField] private StoryConfig _story = new StoryConfig();
        [SerializeField] private RookieConfig _rookie = new RookieConfig();
        [SerializeField] private IapConfig _iap = new IapConfig();
        [SerializeField] private NotificationConfig _notifications = new NotificationConfig();
        [SerializeField] private LiveOpsConfig _liveOps = new LiveOpsConfig();
        [SerializeField] private OnboardingConfig _onboarding = new OnboardingConfig();
        [SerializeField] private HalloweenConfig _halloween = new HalloweenConfig();
        [SerializeField] private HolidayConfig _holiday = new HolidayConfig();
        [SerializeField] private PromoConfig _promo = new PromoConfig();
        [SerializeField] private CrossPromoConfig _crossPromo = new CrossPromoConfig();
        [SerializeField] private SecondChanceConfig _secondChance = new SecondChanceConfig();

        public int TargetFrameRate => _targetFrameRate;

        public RoomConfig Room => _room;

        public GhostConfig Ghost => _ghost;

        public EmfConfig Emf => _emf;

        public HapticsConfig Haptics => _haptics;

        public ToolsConfig Tools => _tools;

        public HudConfig Hud => _hud;

        public ScareConfig Scare => _scare;

        public AudioConfig Audio => _audio;

        public VfxConfig Vfx => _vfx;

        public TrackingConfig Tracking => _tracking;

        public LaunchConfig Launch => _launch;

        public VirtualConfig Virtual => _virtual;

        public TutorialConfig Tutorial => _tutorial;

        public BootConfig Boot => _boot;

        public ReviewConfig Review => _review;

        public StoreConfig Store => _store;

        public PickupConfig Pickups => _pickups;

        public EmergencyConfig Emergency => _emergency;

        public ResearchConfig Research => _research;

        public AdsConfig Ads => _ads;

        public AdUnitsConfig AdUnits => _adUnits;

        public CaptureConfig Capture => _capture;

        public PhotoConfig Photo => _photo;

        public HideConfig Hide => _hide;

        public NightConfig Night => _night;

        public ShiftConfig Shift => _shift;

        public ContractConfig Contracts => _contracts;

        public LoginConfig Login => _login;

        public TipsConfig Tips => _tips;

        public SpiritBoxConfig SpiritBox => _spiritBox;

        public ViewConfig View => _view;

        public EvpRecorderConfig Evp => _evp;

        public PrankPhotoConfig Prank => _prank;

        public MusicConfig Music => _music;

        public StoryConfig Story => _story;

        public RookieConfig Rookie => _rookie;

        public IapConfig Iap => _iap;

        public NotificationConfig Notifications => _notifications;

        public LiveOpsConfig LiveOps => _liveOps;

        public OnboardingConfig Onboarding => _onboarding;

        public HalloweenConfig Halloween => _halloween;

        public HolidayConfig Holiday => _holiday;

        public PromoConfig Promo => _promo;

        public CrossPromoConfig CrossPromo => _crossPromo;

        public SecondChanceConfig SecondChance => _secondChance;
    }
}
