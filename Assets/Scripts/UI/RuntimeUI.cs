using System;
using System.Collections.Generic;
using Elsaidy.Sro.Controls;
using Elsaidy.Sro.Core;
using Elsaidy.Sro.Net;
using Elsaidy.Sro.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Elsaidy.Sro.UI
{
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rt;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreen;

        private void Awake() { _rt = GetComponent<RectTransform>(); Apply(); }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea || Screen.width != _lastScreen.x || Screen.height != _lastScreen.y)
                Apply();
        }

        public void Apply()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_rt == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);
            Vector2 min = new Vector2(Mathf.Clamp01(safe.xMin / Screen.width), Mathf.Clamp01(safe.yMin / Screen.height));
            Vector2 max = new Vector2(Mathf.Clamp01(safe.xMax / Screen.width), Mathf.Clamp01(safe.yMax / Screen.height));
            _rt.anchorMin = min;
            _rt.anchorMax = max;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }

    public class JoystickPointerHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform Background;
        public RectTransform Handle;
        public float MaxRadiusFraction = 0.34f;
        public Action<Vector2, bool> OnInputChanged;

        public void OnPointerDown(PointerEventData eventData) => UpdateHandle(eventData);
        public void OnDrag(PointerEventData eventData) => UpdateHandle(eventData);
        public void OnPointerUp(PointerEventData eventData)
        {
            if (Handle != null) Handle.anchoredPosition = Vector2.zero;
            OnInputChanged?.Invoke(Vector2.zero, false);
        }

        private void UpdateHandle(PointerEventData eventData)
        {
            if (Background == null || Handle == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Background, eventData.position, eventData.pressEventCamera, out Vector2 lp))
                return;
            float r = Mathf.Max(24f, Mathf.Min(Background.rect.width, Background.rect.height) * MaxRadiusFraction);
            Vector2 clamped = Vector2.ClampMagnitude(lp, r);
            Handle.anchoredPosition = clamped;
            OnInputChanged?.Invoke(clamped / r, true);
        }
    }

    /// <summary>
    /// Run #15 Performance Overhaul & SROM Arabia HUD (3-Canvas Split):
    /// - StaticHudCanvas (joystick, action buttons, static frames — never dirtied per frame)
    /// - DynamicHudCanvas (HP/MP bars, coords, minimap dots, cooldowns, nameplates, floating dmg — no GraphicRaycaster)
    /// - ModalCanvas (SKL, INV, CHAR 3D, F10, NPC, Drawer, Auto Config, Map, Settings, Loading/Fade/Error)
    /// 100% normalized percentage anchors inside SafeAreaFitter + ScreenMatchMode.Expand.
    /// ZERO layout groups, ContentSizeFitter, ScrollRect, or Mask components.
    /// Split across RuntimeUI.cs, RuntimeModals.cs, and RuntimeSromPanels.cs (partial class).
    /// </summary>
    public partial class RuntimeUI : MonoBehaviour
    {
        // Authentic PC vSRO 1.188 Joymax Bronze / Gold palette (zero flat navy)
        private static readonly Color ColBg = new Color(0.078f, 0.067f, 0.051f, 1f);
        private static readonly Color ColPanel = new Color(0.110f, 0.090f, 0.067f, 0.94f);
        private static readonly Color ColInput = new Color(0.141f, 0.114f, 0.082f, 0.96f);
        private static readonly Color ColGold = new Color(0.784f, 0.635f, 0.290f, 1f);
        private static readonly Color ColGoldBright = new Color(1.00f, 0.843f, 0.439f, 1f);
        private static readonly Color ColGoldDim = new Color(0.48f, 0.37f, 0.20f, 0.88f);
        private static readonly Color ColText = new Color(0.949f, 0.902f, 0.788f, 1f);
        private static readonly Color ColMuted = new Color(0.74f, 0.68f, 0.56f, 1f);
        private static readonly Color ColHp = new Color(0.84f, 0.15f, 0.14f, 1f);
        private static readonly Color ColMp = new Color(0.14f, 0.44f, 0.86f, 1f);
        private static readonly Color ColBarBg = new Color(0.07f, 0.055f, 0.038f, 0.95f);

        private SroApiClient _api;
        private SroWsClient _ws;
        private WorldManager _world;
        private TouchControls _controls;
        private JanganWorldLoader _janganLoader;
        private AssetCacheManager _cache;
        private CharacterPreview3D _preview3D;

        private Font _font;
        private Sprite _circleSprite;
        private Sprite _ringSprite;
        private Sprite _thinRingSprite;
        private Canvas _canvas;
        private RectTransform _safeRoot;
        private RectTransform _staticHudRoot;
        private RectTransform _dynamicHudRoot;
        private RectTransform _modalCanvasRoot;
        private GameObject _backdrop;
        private Image _lobbyArtImg;
        private RectTransform _lobbyArtRt;
        private Image _enteringArtImg;

        // Core screens
        private GameObject _loginPanel;
        private GameObject _patcherPanel;
        private GameObject _charPanel;
        private GameObject _createCharPanel;
        private GameObject _hudPanel;
        private GameObject _sleepOverlay;

        // Entering Jangan fade overlay (prevents white ground flash)
        private GameObject _enteringFadeOverlay;
        private CanvasGroup _enteringFadeGroup;
        private Image _enteringBarFill;
        private Image _enteringBarBgImg;
        private Image _enteringTopBar;
        private Image _enteringBotBar;
        private Image _csInfoCardImg;
        private Image _ccCardImg;
        private Button _csStartBtn;
        private Button _csCreateBtn;
        private Image _minimapRingImg;
        private bool _waitingForCenterChunk;
        private bool _enteringFadingOut;
        private float _enteringFadeHold;
        private float _enteringFadeAlpha;
        private float _enteringFakeProgress;

        // Patcher widgets
        private Text _patcherStatusText;
        private Image _patcherFill;
        private bool _patcherCancelled;
        private bool _patcherRunning;

        // Login widgets (Run #48: matched to Media/resinfo/pstitle.txt)
        private GameObject _loginCardGo;
        private Text _loginTitle;
        private Text _loginIdLbl;
        private Text _loginPwLbl;
        private Text _loginSrvLbl;
        private GameObject _loginBleedBars;
        private Text _loginHeaderFallbackText;
        private Image _loginTitleConnectImg;
        private Image _loginTitleBannerImg;
        private Image _loginDecoImg;
        private RectTransform _loginDecoRt;
        private GameObject _loginServerBadge;
        private Button _loginServerBtn;
        private Text _loginServerBtnText;
        private GameObject _loginServerPopup;
        private Image _loginServerPopupBg;
        private Button _loginServerRowBtn;
        private Button _loginServerAcceptBtn;
        private Button _loginServerCancelBtn;
        private InputField _userInput;
        private InputField _passInput;
        private InputField _emailInput;
        private InputField _answerInput;
        private Toggle _rememberToggle;
        private Button _modeToggleBtn;
        private Text _modeToggleText;
        private Button _submitBtn;
        private Text _submitText;
        private Button _loginExitBtn;
        private Button _resumeBtn;
        private Text _serverStatusText;
        private Text _loginStatusText;
        private Button _loginClearCacheBtn;
        private Button _loginUpdateBtn;
        private Text _loginUpdateBtnText;
        private GameObject _loginUpdateBarRoot;
        private Image _loginUpdateBarFill;
        private Text _loginUpdateStatus;
        private AppVersionDto _availableUpdate;
        private bool _updateDownloading;
        private bool _updateChecking;
        private Text _settingsUpdateStatus;
        private Image _settingsUpdateBarFill;
        private Button _settingsUpdateBtn;
        private Text _settingsUpdateBtnText;
        private bool _registerMode;
        private int _defaultQuestionId = 1;

        // Run #30 global Media.pk2 skin registry (auto-updates every window/header/slot/button/input/close [X] when v30 sprites load!)
        private readonly List<(Image img, string role, Text txt, Button btn)> _skinnedUi = new List<(Image, string, Text, Button)>();
        private GameObject _csFallbackBox;
        private GameObject _ccFallbackBox;

        // Char select widgets (Live 3D Jangan Stage!)
        private RawImage _csPreviewRaw;
        private Text _csInfoName;
        private Text _csInfoMeta;
        private Text _csInfoIdx;
        private Image _csHpFill;
        private Image _csMpFill;
        private Text _csHpText;
        private Text _csMpText;
        private Image _csArrowLeftImg;
        private Image _csArrowRightImg;
        private Text _csArrowLeftLbl;
        private Text _csArrowRightLbl;
        private Text _charStatusText;
        private string _selectedCharId;
        private string _selectedCharName;
        private string _pendingDeleteConfirmId;
        private int _selectedCharIndex;
        private readonly List<CharacterSummary> _loadedChars = new List<CharacterSummary>();

        // Create Character widgets (with Live 3D Preview RawImage)
        private RawImage _ccPreviewRaw;
        private InputField _ccNameInput;
        private Text _ccRaceText;
        private Text _ccGenderText;
        private Text _ccStyleText;
        private Text _ccArmorText;
        private Text _ccWeaponText;
        private Text _ccStatusText;
        private string _ccRace = "chinese";
        private string _ccGender = "male";
        private int _ccStyleIdx;
        private int _ccArmorIdx;
        private int _ccWeaponIdx;
        private static readonly string[] ArmorClasses = { "heavy", "light", "clothes" };
        private static readonly string[] ChWeapons = { "sword", "blade", "glavie", "spear", "bow" };
        private static readonly string[] EuWeapons = { "eu_sword", "eu_tsword", "eu_axe", "eu_dagger", "eu_crossbow", "eu_darkstaff", "eu_tstaff", "eu_staff", "eu_harp" };

        // Top-Left HUD (exact vSRO pmi_window 220x76 aspect-locked layout)
        private Image _playerFrameBg;
        private Image _chatBgImg;
        private readonly Image[] _miniChatTabImgs = new Image[4];
        private Image _goldBadgeImg;
        private Image _csTitleRibbonImg;
        private Image _hudPortraitImg;
        private Text _camModeText;
        private Text _zerkBtnText;
        private readonly Image[] _zerkOrbImgs = new Image[5];
        private Text _hudNameText;
        private Text _hudLvText;
        private Text _hudGoldText;
        private long _lastDisplayedGold = -1L;
        private float _goldSyncTimer;
        private Text _hudNameLv;
        private Image _hudHpFill;
        private Text _hudHpText;
        private Image _hudMpFill;
        private Text _hudMpText;
        private RectTransform _buffRowArea;
        private readonly List<GameObject> _buffIcons = new List<GameObject>();

        // Run #38 Modular Extensibility Hooks (plug Fortress/DPS/Action/Inventory features cleanly!)
        public RectTransform RightOverlayAnchor { get; private set; }
        public RectTransform ActionBarHookRoot { get; private set; }
        private int _actionHookCount;
        private readonly List<(string id, Func<int, InvItemDto, bool> interceptor)> _invTapHooks = new List<(string, Func<int, InvItemDto, bool>)>();
        private readonly List<(string label, Func<int, InvItemDto, bool> match, Action<int, InvItemDto> onClick)> _invTipHooks = new List<(string, Func<int, InvItemDto, bool>, Action<int, InvItemDto>)>();

        public void RegisterActionBarHook(string id, string label, string iconPath, Action onClick, bool goldRim = false)
        {
            if (ActionBarHookRoot == null) return;
            int idx = _actionHookCount++;
            float x0 = Mathf.Clamp01(0.84f - idx * 0.16f);
            CreateVividCircleButton(ActionBarHookRoot, "Hook_" + id, label, x0, 0.08f, x0 + 0.15f, 0.92f, iconPath, onClick, goldRim, 8, out _, out _);
        }

        public void RegisterInventoryActionHook(string id, Func<int, InvItemDto, bool> interceptor)
        {
            if (string.IsNullOrEmpty(id) || interceptor == null) return;
            _invTapHooks.RemoveAll(h => h.id == id);
            _invTapHooks.Add((id, interceptor));
        }

        public void RegisterInventoryTooltipAction(string label, Func<int, InvItemDto, bool> match, Action<int, InvItemDto> onClick)
        {
            if (string.IsNullOrEmpty(label) || match == null || onClick == null) return;
            _invTipHooks.Add((label, match, onClick));
        }

        // Run #38 Active Pet portrait + Transport/Mount bar + Top-Center Announcement strip
        private GameObject _petHudRoot;
        private Image _petHudIcon;
        private Image _petHudHpFill;
        private GameObject _mountBarRoot;
        private Text _mountBarLabel;
        private Image _mountBarHpFill;
        private GameObject _announceRoot;
        private Text _announceText;
        private float _announceTimer;
        private GameObject _quickBuffBarRoot;
        private GameObject _quickBuffDragHandle;
        private readonly GameObject[] _quickBuffBtnRoots = new GameObject[5];
        private readonly Image[] _quickBuffIcons = new Image[5];
        private readonly Text[] _quickBuffLabels = new Text[5];
        private readonly string[] _quickBuffGroups = new string[5];
        private bool _quickBuffCollapsed;
        private Text _quickBuffToggleText;
        private Image _enteringEmblemImg;
        private Image _imbueBtnIcon;
        private Text _imbueBtnLabel;
        private string _imbueGroupId;
        private Text _pillPotQtyText;
        private int _lastPillPotCount = -1;
        private Image _chatBubbleIcon;
        private Image _atkSwordIcon;
        private readonly List<Image> _vividRimImgs = new List<Image>();
        private readonly List<Image> _vividGoldRimImgs = new List<Image>();
        private readonly List<Image> _vividDiscImgs = new List<Image>();
        private readonly List<Image> _edgeCircleBtnBgs = new List<Image>();
        private readonly Image[] _pageRimImgs = new Image[4];
        private readonly List<(Image img, Func<Sprite> getter)> _edgeIconUpdaters = new List<(Image, Func<Sprite>)>();
        private float _lastStatusRefresh;
        private int _lastPingDisplay = -1;
        private readonly float[] _lastSlotCdTenths = new float[8] { -1f, -1f, -1f, -1f, -1f, -1f, -1f, -1f };

        private struct ActiveBuffSlot
        {
            public GameObject Root;
            public Image Icon;
            public Text Timer;
            public BuffDto Data;
        }
        private readonly List<ActiveBuffSlot> _buffSlots = new List<ActiveBuffSlot>();
        private float _buffTickTimer;
        private int _lastBuffCount = -1;

        // Target frame (exact vSRO tw_type1 200x72 layout) + Ornate Zone Banner + Berserk Vignette
        private GameObject _targetBar;
        private Image _targetFrameBg;
        private Image _targetIconImg;
        private Text _targetHpText;
        private Text _targetMetaText;
        private Image _loginCardBg;
        private GameObject _zoneBannerRoot;
        private CanvasGroup _zoneBannerGroup;
        private Text _zoneBannerTitle;
        private Text _zoneBannerSub;
        private float _zoneBannerTimer;
        private Image[] _zerkEdgeImgs;
        private float _fpsSmooth = 60f;
        private float _fpsDisplayTimer;
        private string _lastFpsText = "60";
        private Text _targetName;
        private GameObject _targetHpBarRoot;
        private Image _targetHpFill;
        private Text _pingText;
        private GameObject _reconnectBanner;
        private Text _reconnectBannerText;
        private int _reconnectAttempts;
        private bool _reconnectPending;
        private float _reconnectTimer;
        private bool _userRequestedLogout;
        private static readonly float[] ReconnectBackoffs = { 2f, 4f, 6f, 8f, 10f };
        private GameObject _npcTalkBtn;
        private GameObject _autoWalkPill;
        private Text _autoWalkText;
        private GameObject _actionsPanel;
        private sealed class StallSignEntry
        {
            public GameObject Root;
            public RectTransform Rt;
            public Image Bg;
            public Image Icon;
            public Text Label;
            public int OwnerId;
        }
        private const int MaxStallSigns = 12;
        private readonly List<StallSignEntry> _stallSigns = new List<StallSignEntry>();
        private readonly string[] _lastStallSignTexts = new string[MaxStallSigns];

        // Minimap + right utilities (real-time circular scrolling Silkroad map — zero Mask!)
        private Text _hudZoneCoords;
        private RectTransform _minimapArea;
        private Image _minimapMapImg;
        private RectTransform _minimapSelfArrow;
        private Color32[] _miniTownSrc;
        private int _miniTownW, _miniTownH;
        private Color32[] _townSrc;
        private int _townW, _townH;
        private Color32[] _dwMiniSrc;
        private int _dwMiniW, _dwMiniH;
        private Text _enteringSubText;
        private Texture2D _minimapLiveTex;
        private Color32[] _minimapLivePx;
        private byte[] _minimapCircleAlpha;
        private Vector3 _lastMinimapCenter = new Vector3(float.MinValue, 0f, float.MinValue);
        private const int LiveMinimapPx = 128;
        private readonly List<Image> _minimapDots = new List<Image>();
        private const int MaxMinimapDots = 28;
        private const float MinimapRangeMeters = 150f;
        private Image _autoBtnBg;
        private Image _autoBtnRing;
        private Image _joyBgImg;
        private Image _joyOuterRingImg;
        private Image _joyInnerRingImg;
        private Image _joyThumbImg;
        private Image _joyThumbRingImg;
        private Text _sfxBtnText;
        private Image _zerkBtnBg;
        private Image _zerkBtnRing;

        // Bottom-left EXP + Bottom-right hotbar (4 pages x 8 slots persisted in PlayerPrefs)
        private Text _hudExpLabel;
        private Image _expBarBgImg;
        private readonly List<Image> _skillWheelRings = new List<Image>();
        private Text _hpPotQtyText;
        private Text _mpPotQtyText;
        private Text _hpPotCdText;
        private Text _mpPotCdText;
        private int _activeHotbarPage;
        private readonly string[,] _hotbarSlots = new string[4, 8];
        private readonly Image[] _pageTabBgs = new Image[4];
        private readonly Image[] _pageTabRings = new Image[4];
        private readonly Image[] _skillSlotIcons = new Image[8];
        private readonly Text[] _skillSlotLabels = new Text[8];
        private readonly Text[] _skillSlotCds = new Text[8];

        // Chat (4-line color-coded mini log + drawer)
        private Text _chatMiniLog;
        private GameObject _chatDrawer;
        private Text _chatDrawerLog;
        private InputField _chatInput;
        private InputField _whisperToInput;
        private string _chatChannel = "global";
        private string _chatActiveTab = "world";
        private readonly List<string> _chatAll = new List<string>();
        private readonly List<string> _chatSys = new List<string>();
        private readonly List<string> _chatPm = new List<string>();

        // World nameplates & floating damage
        private RectTransform _worldUiLayer;
        private readonly List<NameplateEntry> _nameplates = new List<NameplateEntry>();
        private const int MaxNameplates = 14;
        private readonly List<FloatingDmgEntry> _floatingDmgs = new List<FloatingDmgEntry>();
        private const int MaxFloatingDmgs = 12;
        private Text _toastText;
        private float _toastTimer;

        // Loading + Error overlays
        private GameObject _loadingOverlay;
        private Image _loadingFill;
        private Text _loadingText;
        private GameObject _errorOverlay;
        private Text _errorOverlayText;
        private string _pendingErrorMsg;

        private float _hudTickTimer;
        private float _cdTickTimer;
        private const float DynamicHudRefreshSec = 0.18f;

        // Change-checked string caches (zero per-frame string GC)
        private string _lastCoordsText = string.Empty;
        private string _lastNameLvText = string.Empty;
        private string _lastHpText = string.Empty;
        private string _lastMpText = string.Empty;
        private string _lastExpText = string.Empty;
        private string _lastSfxText = string.Empty;
        private string _lastCamLabel = string.Empty;
        private string _lastAutoWalkLabel = string.Empty;
        private int _lastHpPotCount = -1;
        private int _lastMpPotCount = -1;
        private readonly int[] _lastSlotCdSec = new int[8] { -1, -1, -1, -1, -1, -1, -1, -1 };
        private readonly string[] _lastNameplateTexts = new string[MaxNameplates];

        private class NameplateEntry
        {
            public GameObject Root;
            public RectTransform Rt;
            public Text Label;
            public GameObject HpBg;
            public Image HpFill;
        }

        private class FloatingDmgEntry
        {
            public Text Label;
            public RectTransform Rt;
            public Vector3 WorldPos;
            public float Age;
            public float Duration;
            public Color BaseColor;
            public bool Active;
        }

        public void Initialize(
            SroApiClient api,
            SroWsClient ws,
            WorldManager world,
            TouchControls controls,
            JanganWorldLoader janganLoader = null,
            AssetCacheManager cache = null,
            CharacterPreview3D preview3D = null)
        {
            _api = api;
            _ws = ws;
            _world = world;
            _controls = controls;
            _janganLoader = janganLoader;
            _cache = cache;
            _preview3D = preview3D;

            LoadHotbarPrefs();

            SilkroadTheme.EnsureInitialized();
            _font = LoadSafeFont();
            _circleSprite = SilkroadTheme.CrispCircleSprite;
            _ringSprite = SilkroadTheme.OrnateCircleMedallionSprite;
            _thinRingSprite = SilkroadTheme.ThinRingSprite;

            BuildCanvasAndSafeArea();
            BuildLoginPanel();
            BuildPatcherPanel();
            BuildCharSelectPanel();
            BuildCreateCharPanel();
            BuildHudPanel();
            BuildAllModals();
            BuildSleepOverlay();
            BuildEnteringFadeOverlay();
            BuildLoadingOverlay();
            BuildErrorOverlay();

            Application.logMessageReceived += HandleLogMessage;

            if (_world != null)
            {
                _world.OnWorldStateChanged += RefreshHud;
                _world.OnStatusMessage += ShowToast;
                _world.OnFloatingDamage += SpawnFloatingDamage;
                _world.OnNpcInteractRequested += OpenNpcModal;
                _world.OnZoneBannerRequested += ShowZoneBanner;
                _world.OnAlchemyResult += HandleAlchemyAnnouncement;
            }
            if (_controls != null)
                _controls.OnCameraModeChanged += HandleCameraModeChanged;
            if (_janganLoader != null)
            {
                _janganLoader.OnLoadingProgress += HandleLoadingProgress;
                _janganLoader.OnCenterChunkReady += HandleCenterChunkReady;
            }
            if (_ws != null)
            {
                _ws.OnAuthOk += _ =>
                {
                    CancelAutoReconnect();
                    ShowToast("Authenticated — loading Jangan...");
                };
                _ws.OnZoneInit += dto =>
                {
                    CancelAutoReconnect();
                    ShowScreen(ScreenMode.Hud);
                    if (dto != null && _janganLoader != null && _janganLoader.SupportsZone(dto.zoneId))
                    {
                        BeginEnteringFade();
                        bool isDw = !string.IsNullOrEmpty(dto.zoneId) && dto.zoneId.IndexOf("donwhang", StringComparison.OrdinalIgnoreCase) >= 0;
                        ShowZoneBanner(isDw ? "DONWHANG" : "JANGAN", isDw ? "Stone Cave Province" : "Capital of China");
                    }
                    else if (dto != null)
                    {
                        ShowZoneBanner(string.IsNullOrEmpty(dto.zoneId) ? "SILKROAD" : dto.zoneId.Replace("_province", "").ToUpperInvariant(), "Silkroad Realm");
                    }
                    _lastMinimapCenter = new Vector3(float.MinValue, 0f, float.MinValue);
                    RefreshHud();
                };
                _ws.OnPingUpdated += UpdatePingDisplay;
                _ws.OnChatRecv += HandleChatRecv;
                _ws.OnChatPm += HandleChatPm;
                _ws.OnDisconnected += reason =>
                {
                    if (_hudPanel != null && _hudPanel.activeSelf && !_userRequestedLogout && !string.IsNullOrEmpty(_ws.LastResumeToken))
                    {
                        BeginAutoReconnect(reason);
                    }
                    else if (_hudPanel != null && _hudPanel.activeSelf)
                    {
                        CancelAutoReconnect();
                        ShowScreen(ScreenMode.CharSelect);
                        SetCharStatus($"Disconnected: {reason}");
                    }
                };
            }
            BuildSocialModals();
            BuildPvpModals();

            LoadLobbyArtAsync();
            SilkroadTheme.LoadMediaPk2SpritesAsync(_cache, ApplyMediaPk2Skins);
            LoadLoginV48SkinsAsync();
            _ = GameCatalogs.EnsureItemTooltipCatalogLoadedAsync(_cache);
            _ = GameCatalogs.EnsureSkillNamesCatalogLoadedAsync(_cache);
            LoadMinimapSourceMapsAsync();
            _world?.StartLobbyMusic();
            ShowScreen(ScreenMode.Login);
            CheckServerStatus();
            CheckForAppUpdateAsync(false);
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= HandleLogMessage;
            if (_world != null)
            {
                _world.OnWorldStateChanged -= RefreshHud;
                _world.OnStatusMessage -= ShowToast;
                _world.OnFloatingDamage -= SpawnFloatingDamage;
                _world.OnNpcInteractRequested -= OpenNpcModal;
                _world.OnZoneBannerRequested -= ShowZoneBanner;
                _world.OnSocialStateChanged -= HandleSocialStateChanged;
                _world.OnAlchemyResult -= HandleAlchemyAnnouncement;
            }
            if (_ws != null)
            {
                _ws.OnPingUpdated -= UpdatePingDisplay;
                _ws.OnChatRecv -= HandleChatRecv;
                _ws.OnChatPm -= HandleChatPm;
            }
            if (_controls != null)
                _controls.OnCameraModeChanged -= HandleCameraModeChanged;
            if (_janganLoader != null)
            {
                _janganLoader.OnLoadingProgress -= HandleLoadingProgress;
                _janganLoader.OnCenterChunkReady -= HandleCenterChunkReady;
            }
            if (_minimapLiveTex != null)
            {
                Destroy(_minimapLiveTex);
                _minimapLiveTex = null;
            }
        }

        public void ShowFatalError(string message) { _pendingErrorMsg = message; ApplyPendingError(); }

        private void HandleLogMessage(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            string line = string.Empty;
            if (!string.IsNullOrEmpty(stackTrace))
            {
                int nl = stackTrace.IndexOf('\n');
                line = nl > 0 ? stackTrace.Substring(0, nl).Trim() : stackTrace.Trim();
            }
            string msg = string.IsNullOrEmpty(line) ? condition : $"{condition}\n{line}";
            if (msg.Length > 260) msg = msg.Substring(0, 260) + "...";
            _pendingErrorMsg = $"[{type}] {msg}";
        }

        private void ApplyPendingError()
        {
            if (string.IsNullOrEmpty(_pendingErrorMsg) || _errorOverlay == null || _errorOverlayText == null) return;
            _errorOverlayText.text = _pendingErrorMsg;
            _errorOverlay.SetActive(true);
            _pendingErrorMsg = null;
        }

        private void Update()
        {
            ApplyPendingError();

            float dt = Time.unscaledDeltaTime;

            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f && _toastText != null)
                    _toastText.text = string.Empty;
            }

            if (_waitingForCenterChunk)
            {
                _enteringFadeHold -= dt;
                bool worldReady = _janganLoader == null || _janganLoader.CenterChunkReady;
                bool heroReady = _world == null || _world.SelfHeroReady;
                _enteringFakeProgress = Mathf.MoveTowards(_enteringFakeProgress, (worldReady && heroReady) ? 1f : 0.88f, dt * 0.48f);
                SetBarFill(_enteringBarFill, _enteringFakeProgress);
                if ((worldReady && heroReady && _enteringFadeHold <= 4.75f) || _enteringFadeHold <= 0f)
                {
                    _enteringFakeProgress = 1f;
                    SetBarFill(_enteringBarFill, 1f);
                    _waitingForCenterChunk = false;
                    _enteringFadingOut = true;
                }
            }
            else if (_enteringFadingOut && _enteringFadeGroup != null)
            {
                _enteringFadeAlpha -= dt * 2.4f;
                if (_enteringFadeAlpha <= 0f)
                {
                    _enteringFadingOut = false;
                    _enteringFadeGroup.alpha = 0f;
                    _enteringFadeOverlay.SetActive(false);
                }
                else
                {
                    _enteringFadeGroup.alpha = _enteringFadeAlpha;
                }
            }

            if (_lobbyArtRt != null && _backdrop != null && _backdrop.activeSelf)
            {
                float t = Time.unscaledTime;
                float zoom = 1.08f + Mathf.Sin(t * 0.08f) * 0.04f;
                _lobbyArtRt.localScale = new Vector3(zoom, zoom, 1f);
                _lobbyArtRt.anchoredPosition = new Vector2(Mathf.Sin(t * 0.055f) * 16f, Mathf.Cos(t * 0.042f) * 8f);
            }

            // Seamlessly drop the 2D silkroad backdrop the instant the live 3D Jangan plaza finishes streaming
            if (_backdrop != null && _world != null && !_world.InWorld && _world.LobbyStage != WorldManager.LobbyStageMode.Off)
            {
                bool show2d = !_world.IsLobby3DReady;
                if (_backdrop.activeSelf != show2d) _backdrop.SetActive(show2d);
            }

            UpdateSystemsOverlays();
            UpdateSocialOverlays();
            UpdatePvpOverlays();
            TickAutoReconnect(dt);

            if (_hudPanel != null && _hudPanel.activeSelf)
            {
                TickSkillScrollInertia(dt);
                UpdateFloatingDamage(dt);
                UpdateZoneBannerAndZerkAura(dt);

                if (dt > 0.0001f)
                    _fpsSmooth = Mathf.Lerp(_fpsSmooth, 1f / dt, 0.08f);
                _fpsDisplayTimer += dt;
                if (_fpsDisplayTimer >= 0.5f)
                {
                    _fpsDisplayTimer = 0f;
                    _lastFpsText = Mathf.Clamp(Mathf.RoundToInt(_fpsSmooth), 1, 120).ToString();
                    UpdateBottomLeftStatusLine();
                }

                if (_announceTimer > 0f && _announceRoot != null)
                {
                    _announceTimer -= dt;
                    if (_announceTimer <= 0f) _announceRoot.SetActive(false);
                }

                _cdTickTimer += dt;
                if (_cdTickTimer >= 0.12f)
                {
                    _cdTickTimer = 0f;
                    UpdateSkillCooldownTexts();
                }

                _goldSyncTimer += dt;
                if (_goldSyncTimer >= 0.5f)
                {
                    _goldSyncTimer = 0f;
                    if (_world != null)
                    {
                        long dispGold = _world.GetDisplayGold();
                        if (dispGold != _lastDisplayedGold)
                        {
                            _lastDisplayedGold = dispGold;
                            if (_hudGoldText != null) _hudGoldText.text = $"Gold {dispGold:N0}";
                            if (_invModal != null && _invModal.activeSelf) RefreshInvModal();
                        }
                    }
                }

                _buffTickTimer += dt;
                if (_buffTickTimer >= 0.5f)
                {
                    _buffTickTimer = 0f;
                    UpdateActiveBuffTimers();
                }

                _hudTickTimer += dt;
                if (_hudTickTimer >= DynamicHudRefreshSec)
                {
                    _hudTickTimer = 0f;
                    RefreshHudCoords();
                    UpdateMinimapDots();
                    UpdateNameplates();
                    if (_zoneMapModal != null && _zoneMapModal.activeSelf)
                        UpdateZoneMapPlayerMarker();
                }
            }
        }

        private enum ScreenMode { Login, Patcher, CharSelect, CreateChar, Hud }

        private void ShowScreen(ScreenMode mode)
        {
            bool isHud = mode == ScreenMode.Hud;
            bool hasBasePack = _cache != null && _cache.HasAnyBasePackInstalled();
            bool useLive3D = !isHud && hasBasePack && (mode == ScreenMode.Login || mode == ScreenMode.CharSelect || mode == ScreenMode.CreateChar);

            if (_backdrop != null)
                _backdrop.SetActive(!isHud && !(useLive3D && _world != null && _world.IsLobby3DReady));

            _loginBleedBars?.SetActive(mode == ScreenMode.Login);
            _loginPanel.SetActive(mode == ScreenMode.Login);
            if (_patcherPanel != null) _patcherPanel.SetActive(mode == ScreenMode.Patcher);
            _charPanel.SetActive(mode == ScreenMode.CharSelect);
            if (_createCharPanel != null) _createCharPanel.SetActive(mode == ScreenMode.CreateChar);
            if (_staticHudRoot != null) _staticHudRoot.gameObject.SetActive(isHud);
            if (_dynamicHudRoot != null) _dynamicHudRoot.gameObject.SetActive(isHud);

            if (_csFallbackBox != null) _csFallbackBox.SetActive(mode == ScreenMode.CharSelect && !hasBasePack);
            if (_ccFallbackBox != null) _ccFallbackBox.SetActive(mode == ScreenMode.CreateChar && !hasBasePack);

            if (!isHud)
            {
                if (!hasBasePack || !(_world != null && _world.IsLobby3DReady))
                {
                    LoadLobbyArtAsync(mode == ScreenMode.CharSelect || mode == ScreenMode.CreateChar
                        ? "ui/sro_art/charselect_bg.jpg"
                        : "ui/sro_art/login_bg.jpg");
                }
                if (useLive3D && _world != null)
                {
                    var stage = mode == ScreenMode.Login
                        ? WorldManager.LobbyStageMode.LoginOrbit
                        : mode == ScreenMode.CreateChar
                            ? WorldManager.LobbyStageMode.CreateHero
                            : WorldManager.LobbyStageMode.CharHero;
                    _world.EnterLobby3DStage(stage);
                }
                CloseOtherModals(null);
                if (_chatDrawer != null) _chatDrawer.SetActive(false);
                if (_sleepOverlay != null) _sleepOverlay.SetActive(false);
                if (_enteringFadeOverlay != null) _enteringFadeOverlay.SetActive(false);
                _waitingForCenterChunk = false;
                _enteringFadingOut = false;
            }
            SyncPreview3DState();

            if (mode == ScreenMode.Login) UpdateResumeButtonVisibility();
            if (mode == ScreenMode.CreateChar) RefreshCreateCharUi();
            if (isHud)
            {
                _userRequestedLogout = false;
                SilkroadTheme.LoadMediaPk2SpritesAsync(_cache, ApplyMediaPk2Skins);
            LoadLoginV48SkinsAsync();
                EnsureSkillCatalogLoadedAsync();
                _ = GameCatalogs.EnsureItemTooltipCatalogLoadedAsync(_cache);
                _ = GameCatalogs.EnsureSkillNamesCatalogLoadedAsync(_cache);
                _ = GameCatalogs.EnsureQuestPreviewCatalogLoadedAsync(_cache);
                AutoPopulateHotbarIfEmpty();
                if (_miniTownSrc == null || _townSrc == null)
                    LoadMinimapSourceMapsAsync();
                RefreshHotbarVisuals();
                RefreshActiveBuffBar(true);
                if (_quickBuffBarRoot != null)
                {
                    // Run #39 Bug 3b: Always keep Quick-Buff bar clamped above skill cluster (never drifting mid-screen!)
                    var qbRt = _quickBuffBarRoot.GetComponent<RectTransform>();
                    if (qbRt != null && (qbRt.anchoredPosition.y < -30f || qbRt.anchoredPosition.y > 120f))
                        qbRt.anchoredPosition = Vector2.zero;
                }
                RefreshHud();
            }
        }

        private void CheckServerStatus()
        {
            if (_api == null) return;
            _serverStatusText.text = "ELSAIDY  (CHECKING...)";
            _api.GetServerStatus((ok, res, _) =>
            {
                _serverStatusText.text = (ok && res != null)
                    ? $"ELSAIDY  ({res.status.ToUpperInvariant()})  •  {res.online} Playing"
                    : "ELSAIDY  (OFFLINE)";
            });
            _api.GetSecurityQuestions((ok, list, _) =>
            {
                if (ok && list != null && list.Length > 0) _defaultQuestionId = list[0].id;
            });
        }

        private async void CheckForAppUpdateAsync(bool interactive)
        {
            if (_updateChecking || _updateDownloading) return;
            _updateChecking = true;
            if (interactive && _settingsUpdateStatus != null)
                _settingsUpdateStatus.text = "Checking for updates...";

            AppVersionDto found = null;
            try
            {
                found = await AppUpdater.CheckForUpdateAsync();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[RuntimeUI] Update check error: {ex.Message}");
            }
            finally
            {
                _updateChecking = false;
            }

            _availableUpdate = found;
            RefreshUpdateUiWidgets();

            if (interactive)
            {
                string msg = found != null
                    ? $"Update available: v{found.versionName}"
                    : AppUpdater.LastCheckStatus;
                if (_settingsUpdateStatus != null) _settingsUpdateStatus.text = msg;
                ShowToast(msg);
            }
        }

        private async void StartAppUpdateDownloadAsync()
        {
            if (_updateDownloading || _availableUpdate == null) return;
            _updateDownloading = true;
            AppVersionDto target = _availableUpdate;

            if (_loginUpdateBarRoot != null) _loginUpdateBarRoot.SetActive(true);
            if (_loginUpdateBtn != null) _loginUpdateBtn.interactable = false;
            if (_settingsUpdateBtn != null) _settingsUpdateBtn.interactable = false;
            if (_loginUpdateStatus != null) _loginUpdateStatus.text = $"Preparing v{target.versionName}...";
            if (_settingsUpdateStatus != null) _settingsUpdateStatus.text = $"Preparing v{target.versionName}...";

            bool ok = await AppUpdater.DownloadAndInstallAsync(target, (pct, msg) =>
            {
                if (_loginUpdateBarFill != null) SetBarFill(_loginUpdateBarFill, pct);
                if (_loginUpdateStatus != null) _loginUpdateStatus.text = msg;
                if (_settingsUpdateBarFill != null) SetBarFill(_settingsUpdateBarFill, pct);
                if (_settingsUpdateStatus != null) _settingsUpdateStatus.text = msg;
            });

            _updateDownloading = false;
            if (_loginUpdateBtn != null) _loginUpdateBtn.interactable = true;
            if (_settingsUpdateBtn != null) _settingsUpdateBtn.interactable = true;
            RefreshUpdateUiWidgets();
            if (!ok) ShowToast("Update fallback opened in browser");
        }

        private void RefreshUpdateUiWidgets()
        {
            bool hasUpdate = _availableUpdate != null && !string.IsNullOrEmpty(_availableUpdate.apkUrl);
            if (_loginUpdateBtn != null)
            {
                _loginUpdateBtn.gameObject.SetActive(hasUpdate);
                if (hasUpdate && _loginUpdateBtnText != null)
                    _loginUpdateBtnText.text = _updateDownloading
                        ? "DOWNLOADING..."
                        : $"UPDATE AVAILABLE (v{_availableUpdate.versionName})";
            }
            if (_settingsUpdateBtn != null && _settingsUpdateBtnText != null)
            {
                _settingsUpdateBtnText.text = _updateDownloading
                    ? "DOWNLOADING..."
                    : (hasUpdate ? $"UPDATE v{_availableUpdate.versionName}" : "CHECK FOR UPDATE");
                var img = _settingsUpdateBtn.GetComponent<Image>();
                if (img != null)
                    img.sprite = hasUpdate ? SilkroadTheme.GoldButtonSprite : SilkroadTheme.DarkButtonSprite;
                _settingsUpdateBtnText.color = hasUpdate ? new Color(0.10f, 0.07f, 0.03f) : SilkroadTheme.GoldBright;
            }
        }

        #region Core Screens & HUD Builders

        private void BuildCanvasAndSafeArea()
        {
            var go = new GameObject("ElsaidyCanvas");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 5;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();

            _backdrop = new GameObject("Backdrop");
            _backdrop.transform.SetParent(go.transform, false);
            var bgImg = _backdrop.AddComponent<Image>();
            bgImg.color = ColBg;
            bgImg.raycastTarget = false;
            SetAnchors(_backdrop.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f);

            var artGo = new GameObject("LobbyArt");
            artGo.transform.SetParent(_backdrop.transform, false);
            _lobbyArtImg = artGo.AddComponent<Image>();
            _lobbyArtImg.color = Color.clear;
            _lobbyArtImg.preserveAspect = false;
            _lobbyArtImg.raycastTarget = false;
            _lobbyArtRt = artGo.GetComponent<RectTransform>();
            SetAnchors(_lobbyArtRt, 0f, 0f, 1f, 1f);
            var lobbyAsp = artGo.AddComponent<AspectRatioFitter>();
            lobbyAsp.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            lobbyAsp.aspectRatio = 16f / 9f;

            var vig = CreateNormBox("Vignette", _backdrop.transform, 0f, 0f, 1f, 1f, new Color(0.06f, 0.045f, 0.03f, 0.56f));
            vig.GetComponent<Image>().raycastTarget = false;

            var safeGo = new GameObject("SafeArea");
            safeGo.transform.SetParent(go.transform, false);
            _safeRoot = safeGo.AddComponent<RectTransform>();
            SetAnchors(_safeRoot, 0f, 0f, 1f, 1f);
            safeGo.AddComponent<SafeAreaFitter>();

            // 3-Canvas Split inside SafeArea (isolates mesh rebuilds for zero-lag HUD)
            _staticHudRoot = CreateSubCanvas("StaticHudCanvas", _safeRoot, 10, true);
            _dynamicHudRoot = CreateSubCanvas("DynamicHudCanvas", _safeRoot, 11, false);
            _modalCanvasRoot = CreateSubCanvas("ModalCanvas", _safeRoot, 15, true);
            _hudPanel = _staticHudRoot.gameObject;
        }

        private static RectTransform CreateSubCanvas(string name, Transform parent, int sortOrder, bool withRaycaster)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            SetAnchors(rt, 0f, 0f, 1f, 1f);
            var c = go.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = sortOrder;
            if (withRaycaster) go.AddComponent<GraphicRaycaster>();
            return rt;
        }

        private void BuildLoginPanel()
        {
            // Phase 1 (Run #49): Login / Server Select driven by ResInfoLayoutRenderer (pstitle.txt + exe_only_overrides.json).
            // Strictly zero copyright PNGs, zero Vietnamese baked sprites, full-bleed notch bars, >= 48x48 touch targets.
            _loginBleedBars = CreateNormBox("LoginBleedBars", _canvas.transform, 0f, 0f, 1f, 1f, Color.clear);
            _loginBleedBars.GetComponent<Image>().raycastTarget = false;
            _loginBleedBars.transform.SetSiblingIndex(_safeRoot.GetSiblingIndex());
            var topBleed = CreateNormBox("LoginTopBleed", _loginBleedBars.transform, 0f, 0.90f, 1f, 1f, new Color(0.03f, 0.025f, 0.02f, 0.78f));
            topBleed.GetComponent<Image>().raycastTarget = false;
            CreateNormBox("LoginTopTrim", topBleed.transform, 0f, 0f, 1f, 0.035f, new Color(0.72f, 0.59f, 0.29f, 0.85f))
                .GetComponent<Image>().raycastTarget = false;
            var botBleed = CreateNormBox("LoginBotBleed", _loginBleedBars.transform, 0f, 0f, 1f, 0.095f, new Color(0.03f, 0.025f, 0.02f, 0.78f));
            botBleed.GetComponent<Image>().raycastTarget = false;
            CreateNormBox("LoginBotTrim", botBleed.transform, 0f, 0.965f, 1f, 1f, new Color(0.72f, 0.59f, 0.29f, 0.85f))
                .GetComponent<Image>().raycastTarget = false;

            _loginPanel = CreateNormBox("LoginPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);
            _loginPanel.GetComponent<Image>().raycastTarget = false;

            // GDR_STA_TITLE: Clean English "CONNECT" (Vietnamese text-connect.png intentionally skipped)
            _loginTitleConnectImg = CreateNormBox("TitleConnect", _loginPanel.transform, 0.028f, 0.904f, 0.156f, 0.970f, Color.clear).GetComponent<Image>();
            _loginTitleConnectImg.preserveAspect = true;
            _loginTitleConnectImg.raycastTarget = false;
            _loginTitleConnectImg.gameObject.SetActive(false);
            _loginHeaderFallbackText = CreateNormText(_loginPanel.transform, "CONNECT", 0.028f, 0.904f, 0.340f, 0.972f,
                18, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 13, 22);
            SilkroadTheme.ApplyHudTextStyle(_loginHeaderFallbackText, true);

            CreateNormText(_loginPanel.transform, $"v{BuildInfo.VersionName}", 0.85f, 0.905f, 0.97f, 0.970f,
                12, SilkroadTheme.MutedText, TextAnchor.MiddleRight, FontStyle.Normal, 9, 15);
            _loginUpdateBtn = CreateThemedButton(_loginPanel.transform, "UPDATE AVAILABLE", 0.54f, 0.900f, 0.835f, 0.970f,
                SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _loginUpdateBtnText, 12);
            _loginUpdateBtn.onClick.AddListener(StartAppUpdateDownloadAsync);
            _loginUpdateBtn.gameObject.SetActive(false);

            _loginUpdateBarRoot = CreateOrnateSlot("LoginUpdateBar", _loginPanel.transform, 0.26f, 0.015f, 0.74f, 0.092f, true);
            _loginUpdateStatus = CreateNormText(_loginUpdateBarRoot.transform, string.Empty, 0.03f, 0.44f, 0.97f, 0.96f,
                11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);
            SilkroadTheme.ApplyHudTextStyle(_loginUpdateStatus, false);
            (_loginUpdateBarFill, _) = CreateNormBar(_loginUpdateBarRoot.transform, SilkroadTheme.GoldMain, string.Empty, 0.03f, 0.10f, 0.97f, 0.40f);
            SetBarFill(_loginUpdateBarFill, 0f);
            _loginUpdateBarRoot.SetActive(false);

            // >= 48px tall touch target (157x50 px @ 1280x720)
            _loginClearCacheBtn = CreateThemedButton(_loginPanel.transform, "CLEAR CACHE", 0.855f, 0.018f, 0.978f, 0.088f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.MutedText, out _, 10);
            _loginClearCacheBtn.onClick.AddListener(() => { _cache?.ClearAllCache(); SetLoginStatus("Local cache cleared."); });

            // GDR_STA_LOGO: ELSAIDY emblem directly above Login window (Vietnamese logo.png intentionally skipped)
            _loginTitleBannerImg = CreateNormBox("ElsaidyTitle", _loginPanel.transform, 0.29f, 0.615f, 0.71f, 0.865f, Color.clear).GetComponent<Image>();
            _loginTitleBannerImg.preserveAspect = true;
            _loginTitleBannerImg.raycastTarget = false;
            if (SilkroadTheme.ElsaidyTitleSprite != null) { _loginTitleBannerImg.sprite = SilkroadTheme.ElsaidyTitleSprite; _loginTitleBannerImg.color = Color.white; }

            // GDR_STA_LOGINWINDOW (pstitle.txt 288x140 = 2.06:1 -> 499x252 px @ 1280x720, 4 rows x 49px!)
            _loginCardGo = CreateOrnatePanel("Card", _loginPanel.transform, 0.305f, 0.245f, 0.695f, 0.595f, true);
            _loginCardBg = _loginCardGo.GetComponent<Image>();
            _loginCardBg.color = Color.white;
            _loginTitle = CreateOrnateHeader(_loginCardGo.transform, "CREATE  ACCOUNT", 0.055f, 0.865f, 0.945f, 0.968f);

            // Row 1: ID + GDR_EDIT_ID (49px tall)
            _loginIdLbl = CreateNormText(_loginCardGo.transform, "ID", 0.070f, 0.720f, 0.205f, 0.915f, 13, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 10, 16);
            SilkroadTheme.ApplyHudTextStyle(_loginIdLbl, true);
            _userInput = CreateNormInputField(_loginCardGo.transform, "User ID", false, 0.215f, 0.720f, 0.925f, 0.915f);

            // Row 2: PW + GDR_EDIT_PASS (49px tall)
            _loginPwLbl = CreateNormText(_loginCardGo.transform, "PW", 0.070f, 0.485f, 0.205f, 0.680f, 13, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 10, 16);
            SilkroadTheme.ApplyHudTextStyle(_loginPwLbl, true);
            _passInput = CreateNormInputField(_loginCardGo.transform, "Password", true, 0.215f, 0.485f, 0.925f, 0.680f);
            _passInput.onEndEdit.AddListener(HandlePasswordEndEdit);

            // Register-only fields (Email & Security Answer)
            _emailInput = CreateNormInputField(_loginCardGo.transform, "Email", false, 0.075f, 0.350f, 0.925f, 0.500f);
            _answerInput = CreateNormInputField(_loginCardGo.transform, "Security Answer", false, 0.075f, 0.175f, 0.925f, 0.325f);

            // Row 3: Server + GDR_STA_SERVER + GDR_BTN_SERVER (clean 4-state outer button + crisp centered "▼", zero VN text!)
            _loginSrvLbl = CreateNormText(_loginCardGo.transform, "Server", 0.070f, 0.250f, 0.205f, 0.445f, 12, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 15);
            SilkroadTheme.ApplyHudTextStyle(_loginSrvLbl, true);
            _loginServerBadge = CreateOrnateSlot("ServerBadge", _loginCardGo.transform, 0.215f, 0.250f, 0.790f, 0.445f, false);
            _loginServerBadge.GetComponent<Image>().raycastTarget = true;
            _loginServerBadge.AddComponent<Button>().onClick.AddListener(ToggleLoginServerPopup);
            _serverStatusText = CreateNormText(_loginServerBadge.transform, "ELSAIDY  (ONLINE)", 0.06f, 0.08f, 0.94f, 0.92f,
                12, SilkroadTheme.NpcGreen, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 15);
            SilkroadTheme.ApplyHudTextStyle(_serverStatusText, false);

            _loginServerBtn = CreateThemedButton(_loginCardGo.transform, "▼", 0.805f, 0.250f, 0.925f, 0.445f,
                SilkroadTheme.OuterBtnSprite ?? SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _loginServerBtnText, 14);
            if (_loginServerBtnText != null)
            {
                _loginServerBtnText.alignment = TextAnchor.MiddleCenter;
                _loginServerBtnText.fontStyle = FontStyle.Bold;
                SilkroadTheme.ApplyHudTextStyle(_loginServerBtnText, true);
            }
            ResInfoLayoutRenderer.ApplyTouchFloor(_loginServerBtn.GetComponent<RectTransform>(), 1280f, 720f, 48f);
            _loginServerBtn.onClick.AddListener(ToggleLoginServerPopup);

            // Row 4: Bright "Remember me" toggle with crisp gold checkmark (full 427x49px tappable row!)
            _rememberToggle = CreateLoginRememberToggle(_loginCardGo.transform, "Remember me", true, 0.070f, 0.025f, 0.925f, 0.220f);
            _resumeBtn = CreateThemedButton(_loginCardGo.transform, "RESUME", 0.64f, 0.025f, 0.925f, 0.220f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10);
            _resumeBtn.onClick.AddListener(OnResumeSessionClicked);
            _resumeBtn.gameObject.SetActive(false);

            // GDR_BTN_OK / Sign Up / GDR_BTN_CANCEL placed cleanly BELOW login_window (pstitle.txt order, 50px tall!)
            _submitBtn = CreateThemedButton(_loginPanel.transform, "Connect", 0.305f, 0.155f, 0.447f, 0.225f,
                SilkroadTheme.OuterBtnSprite ?? SilkroadTheme.GoldButtonSprite, SilkroadTheme.IvoryText, out _submitText, 13);
            _submitBtn.onClick.AddListener(OnSubmitAuthClicked);
            _modeToggleBtn = CreateThemedButton(_loginPanel.transform, "Sign Up", 0.457f, 0.155f, 0.583f, 0.225f,
                SilkroadTheme.OuterBtnSprite ?? SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _modeToggleText, 13);
            _modeToggleBtn.onClick.AddListener(ToggleAuthMode);
            _loginExitBtn = CreateThemedButton(_loginPanel.transform, "Exit", 0.593f, 0.155f, 0.695f, 0.225f,
                SilkroadTheme.OuterBtnSprite ?? SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 13);
            _loginExitBtn.onClick.AddListener(() => Application.Quit());

            // GDR_STA_CHANNELMESSAGE: hidden when empty so no blank dark strip appears on Login!
            var decoGo = CreateNormBox("LoginStatusDeco", _loginPanel.transform, 0.275f, 0.088f, 0.725f, 0.144f, new Color(0f, 0f, 0f, 0.62f));
            _loginDecoRt = decoGo.GetComponent<RectTransform>();
            _loginDecoImg = decoGo.GetComponent<Image>();
            _loginDecoImg.raycastTarget = false;
            _loginStatusText = CreateNormText(decoGo.transform, string.Empty, 0.04f, 0.06f, 0.96f, 0.94f,
                12, new Color(1f, 1f, 0.514f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold, 9, 15);
            SilkroadTheme.ApplyHudTextStyle(_loginStatusText, true);
            decoGo.SetActive(false);

            // GDR_STA_SERVERWINDOW: clean text-free Silkroad frame + English "SELECT SERVER" (VN server_window.png skipped)
            _loginServerPopup = CreateOrnatePanel("ServerSelectPopup", _loginPanel.transform, 0.710f, 0.165f, 0.910f, 0.635f, true);
            _loginServerPopupBg = _loginServerPopup.GetComponent<Image>();
            _loginServerPopupBg.color = Color.white;
            var srvTitle = CreateNormText(_loginServerPopup.transform, "SELECT SERVER", 0.08f, 0.88f, 0.92f, 0.97f,
                13, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 15);
            SilkroadTheme.ApplyHudTextStyle(srvTitle, true);
            _loginServerRowBtn = CreateThemedButton(_loginServerPopup.transform, "ELSAIDY   •   ONLINE", 0.07f, 0.68f, 0.93f, 0.83f,
                SilkroadTheme.OrnateSlotSelectedSprite ?? SilkroadTheme.DarkButtonSprite, SilkroadTheme.NpcGreen, out _, 11);
            _loginServerRowBtn.onClick.AddListener(() => { SetLoginStatus("Selected server: ELSAIDY"); CheckServerStatus(); });
            var srvInfo = CreateNormText(_loginServerPopup.transform, "Region: China & Donwhang\nCap: 80  •  CH 1\nStatus: Live Open Beta",
                0.08f, 0.25f, 0.92f, 0.62f, 11, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Normal, 9, 14);
            SilkroadTheme.ApplyHudTextStyle(srvInfo, false);
            _loginServerAcceptBtn = CreateThemedButton(_loginServerPopup.transform, "Select", 0.07f, 0.05f, 0.485f, 0.195f,
                SilkroadTheme.OuterBtnSprite ?? SilkroadTheme.GoldButtonSprite, SilkroadTheme.IvoryText, out _, 12);
            _loginServerAcceptBtn.onClick.AddListener(() => { _loginServerPopup.SetActive(false); SetLoginStatus("Server: ELSAIDY"); });
            _loginServerCancelBtn = CreateThemedButton(_loginServerPopup.transform, "Cancel", 0.515f, 0.05f, 0.93f, 0.195f,
                SilkroadTheme.OuterBtnSprite ?? SilkroadTheme.DarkButtonSprite, SilkroadTheme.IvoryText, out _, 12);
            _loginServerCancelBtn.onClick.AddListener(() => _loginServerPopup.SetActive(false));
            _loginServerPopup.SetActive(false);

            ApplyLoginModeLayout();
        }

        private Toggle CreateLoginRememberToggle(Transform parent, string label, bool initial, float minX, float minY, float maxX, float maxY)
        {
            var go = new GameObject("Toggle_LoginRemember");
            go.transform.SetParent(parent, false);
            SetAnchors(go.AddComponent<RectTransform>(), minX, minY, maxX, maxY);
            var hit = go.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;

            var toggle = go.AddComponent<Toggle>();
            toggle.isOn = initial;

            var box = CreateOrnateSlot("Box", go.transform, 0f, 0.16f, 0.09f, 0.84f, false);
            var boxImg = box.GetComponent<Image>();
            boxImg.color = new Color(0.08f, 0.06f, 0.04f, 0.95f);
            boxImg.raycastTarget = false;
            var boxRt = box.GetComponent<RectTransform>();
            boxRt.pivot = new Vector2(0f, 0.5f);
            var asp = box.AddComponent<AspectRatioFitter>();
            asp.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            asp.aspectRatio = 1f;
            var outline = box.AddComponent<Outline>();
            outline.effectColor = SilkroadTheme.GoldBright;
            outline.effectDistance = new Vector2(1.4f, -1.4f);

            var checkImg = CreateNormBox("Check", box.transform, 0.10f, 0.10f, 0.90f, 0.90f, SilkroadTheme.GoldBright).GetComponent<Image>();
            checkImg.sprite = ResInfoLayoutRenderer.GetCheckmarkSprite();
            checkImg.type = Image.Type.Simple;
            checkImg.preserveAspect = true;
            checkImg.raycastTarget = false;

            var lbl = CreateNormText(go.transform, label, 0.105f, 0f, 1f, 1f, 14, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 11, 18);
            SilkroadTheme.ApplyHudTextStyle(lbl, true);
            lbl.raycastTarget = false;

            toggle.targetGraphic = hit;
            toggle.graphic = checkImg;
            return toggle;
        }

        private void ToggleLoginServerPopup()
        {
            if (_loginServerPopup == null) return;
            _loginServerPopup.SetActive(!_loginServerPopup.activeSelf);
            if (_loginServerPopup.activeSelf) CheckServerStatus();
        }

        private void SetLoginStatus(string msg)
        {
            if (_loginStatusText == null) return;
            bool hasMsg = !string.IsNullOrEmpty(msg);
            _loginStatusText.text = hasMsg ? ArabicFixer.Fix(msg) : string.Empty;
            if (_loginDecoRt != null) _loginDecoRt.gameObject.SetActive(hasMsg);
        }

        private void SetLoginButtonsInteractable(bool interactable)
        {
            if (_submitBtn != null) _submitBtn.interactable = interactable;
            if (_modeToggleBtn != null) _modeToggleBtn.interactable = interactable;
            if (_loginExitBtn != null) _loginExitBtn.interactable = interactable;
            if (_loginServerBtn != null) _loginServerBtn.interactable = interactable;
        }

        private void ApplyLoginModeLayout()
        {
            if (!_registerMode)
            {
                var mob = ResInfoLayoutRenderer.GetMobileRects("pstitle");
                if (_loginCardGo != null)
                {
                    if (mob != null && mob.loginCardFrac != null && mob.loginCardFrac.Length >= 4)
                        ResInfoLayoutRenderer.ApplyAnchors(_loginCardGo.GetComponent<RectTransform>(), mob.loginCardFrac);
                    else
                        SetAnchors(_loginCardGo.GetComponent<RectTransform>(), 0.305f, 0.245f, 0.695f, 0.595f);
                }
                if (_loginTitle != null) _loginTitle.transform.parent.gameObject.SetActive(false);
                if (_loginCardBg != null)
                {
                    Sprite lw = ResInfoSkinLoader.TryGet("v48_login_window");
                    if (lw != null) { _loginCardBg.sprite = lw; _loginCardBg.type = Image.Type.Simple; _loginCardBg.color = Color.white; }
                    else if (SilkroadTheme.ResInfoWinMainSprite != null) { _loginCardBg.sprite = SilkroadTheme.ResInfoWinMainSprite; _loginCardBg.type = Image.Type.Sliced; _loginCardBg.pixelsPerUnitMultiplier = SilkroadSlicePpuMult; _loginCardBg.color = new Color(1f, 1f, 1f, 0.96f); }
                }
                _loginIdLbl.gameObject.SetActive(true);
                _loginPwLbl.gameObject.SetActive(true);
                if (_loginSrvLbl != null) _loginSrvLbl.gameObject.SetActive(true);
                _loginServerBadge.SetActive(true);
                if (_loginServerBtn != null) _loginServerBtn.gameObject.SetActive(true);
                _loginExitBtn.gameObject.SetActive(true);
                SetAnchors(_userInput.GetComponent<RectTransform>(), 0.215f, 0.720f, 0.925f, 0.915f);
                SetAnchors(_passInput.GetComponent<RectTransform>(), 0.215f, 0.485f, 0.925f, 0.680f);
                _emailInput.gameObject.SetActive(false);
                _answerInput.gameObject.SetActive(false);
                _rememberToggle.gameObject.SetActive(true);
                UpdateResumeButtonVisibility();
                if (mob != null && mob.btnConnectFrac != null && mob.btnConnectFrac.Length >= 4)
                    ResInfoLayoutRenderer.ApplyAnchors(_submitBtn.GetComponent<RectTransform>(), mob.btnConnectFrac);
                else
                    SetAnchors(_submitBtn.GetComponent<RectTransform>(), 0.305f, 0.155f, 0.447f, 0.225f);
                if (mob != null && mob.btnSignUpFrac != null && mob.btnSignUpFrac.Length >= 4)
                    ResInfoLayoutRenderer.ApplyAnchors(_modeToggleBtn.GetComponent<RectTransform>(), mob.btnSignUpFrac);
                else
                    SetAnchors(_modeToggleBtn.GetComponent<RectTransform>(), 0.457f, 0.155f, 0.583f, 0.225f);
                if (mob != null && mob.btnExitFrac != null && mob.btnExitFrac.Length >= 4)
                    ResInfoLayoutRenderer.ApplyAnchors(_loginExitBtn.GetComponent<RectTransform>(), mob.btnExitFrac);
                else
                    SetAnchors(_loginExitBtn.GetComponent<RectTransform>(), 0.593f, 0.155f, 0.695f, 0.225f);
                if (_loginDecoRt != null)
                {
                    if (mob != null && mob.statusStripFrac != null && mob.statusStripFrac.Length >= 4)
                        ResInfoLayoutRenderer.ApplyAnchors(_loginDecoRt, mob.statusStripFrac);
                    else
                        SetAnchors(_loginDecoRt, 0.275f, 0.088f, 0.725f, 0.144f);
                }
                _submitText.text = "Connect";
                _modeToggleText.text = "Sign Up";
            }
            else
            {
                var mob = ResInfoLayoutRenderer.GetMobileRects("pstitle");
                if (_loginServerPopup != null) _loginServerPopup.SetActive(false);
                if (_loginCardGo != null)
                {
                    if (mob != null && mob.registerCardFrac != null && mob.registerCardFrac.Length >= 4)
                        ResInfoLayoutRenderer.ApplyAnchors(_loginCardGo.GetComponent<RectTransform>(), mob.registerCardFrac);
                    else
                        SetAnchors(_loginCardGo.GetComponent<RectTransform>(), 0.305f, 0.145f, 0.695f, 0.600f);
                }
                if (_loginTitle != null) { _loginTitle.transform.parent.gameObject.SetActive(true); _loginTitle.text = "CREATE  ACCOUNT"; }
                if (_loginCardBg != null && SilkroadTheme.ResInfoWinMainSprite != null)
                {
                    _loginCardBg.sprite = SilkroadTheme.ResInfoWinMainSprite;
                    _loginCardBg.type = Image.Type.Sliced;
                    _loginCardBg.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                    _loginCardBg.color = new Color(1f, 1f, 1f, 0.96f);
                }
                _loginIdLbl.gameObject.SetActive(false);
                _loginPwLbl.gameObject.SetActive(false);
                if (_loginSrvLbl != null) _loginSrvLbl.gameObject.SetActive(false);
                _loginServerBadge.SetActive(false);
                if (_loginServerBtn != null) _loginServerBtn.gameObject.SetActive(false);
                _loginExitBtn.gameObject.SetActive(false);
                SetAnchors(_userInput.GetComponent<RectTransform>(), 0.075f, 0.700f, 0.925f, 0.850f);
                SetAnchors(_passInput.GetComponent<RectTransform>(), 0.075f, 0.525f, 0.925f, 0.675f);
                SetAnchors(_emailInput.GetComponent<RectTransform>(), 0.075f, 0.350f, 0.925f, 0.500f);
                SetAnchors(_answerInput.GetComponent<RectTransform>(), 0.075f, 0.175f, 0.925f, 0.325f);
                _emailInput.gameObject.SetActive(true);
                _answerInput.gameObject.SetActive(true);
                _rememberToggle.gameObject.SetActive(false);
                _resumeBtn.gameObject.SetActive(false);
                if (mob != null && mob.regBtnCreateFrac != null && mob.regBtnCreateFrac.Length >= 4)
                    ResInfoLayoutRenderer.ApplyAnchors(_submitBtn.GetComponent<RectTransform>(), mob.regBtnCreateFrac);
                else
                    SetAnchors(_submitBtn.GetComponent<RectTransform>(), 0.305f, 0.062f, 0.495f, 0.132f);
                if (mob != null && mob.regBtnBackFrac != null && mob.regBtnBackFrac.Length >= 4)
                    ResInfoLayoutRenderer.ApplyAnchors(_modeToggleBtn.GetComponent<RectTransform>(), mob.regBtnBackFrac);
                else
                    SetAnchors(_modeToggleBtn.GetComponent<RectTransform>(), 0.505f, 0.062f, 0.695f, 0.132f);
                if (_loginDecoRt != null)
                {
                    if (mob != null && mob.regStatusStripFrac != null && mob.regStatusStripFrac.Length >= 4)
                        ResInfoLayoutRenderer.ApplyAnchors(_loginDecoRt, mob.regStatusStripFrac);
                    else
                        SetAnchors(_loginDecoRt, 0.275f, 0.008f, 0.725f, 0.056f);
                }
                _submitText.text = "Create";
                _modeToggleText.text = "Back";
            }
        }

        private void UpdateResumeButtonVisibility()
        {
            // Keep Login card cleanly aligned: Connect / Sign Up / Exit / Remember me
            if (_resumeBtn != null) _resumeBtn.gameObject.SetActive(false);
        }

        private void BuildPatcherPanel()
        {
            _patcherPanel = CreateNormBox("PatcherPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);
            // Cinematic dark brush bars top & bottom
            CreateNormBox("TopBar", _patcherPanel.transform, 0f, 0.86f, 1f, 1f, new Color(0.04f, 0.03f, 0.02f, 0.92f));
            CreateNormBox("BotBar", _patcherPanel.transform, 0f, 0f, 1f, 0.18f, new Color(0.04f, 0.03f, 0.02f, 0.92f));

            var emblem = CreateNormText(_patcherPanel.transform, "ELSAIDY", 0.20f, 0.58f, 0.80f, 0.80f,
                52, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 28, 64);
            SilkroadTheme.ApplyHudTextStyle(emblem, true);
            var sub = CreateNormText(_patcherPanel.transform, "— SILKROAD ONLINE MOBILE —", 0.20f, 0.51f, 0.80f, 0.59f,
                14, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 10, 18);
            SilkroadTheme.ApplyHudTextStyle(sub, true);

            _patcherStatusText = CreateNormText(_patcherPanel.transform, "Now Loading...", 0.12f, 0.095f, 0.78f, 0.165f,
                13, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 10, 16);
            SilkroadTheme.ApplyHudTextStyle(_patcherStatusText, true);
            (_patcherFill, _) = CreateNormBar(_patcherPanel.transform, SilkroadTheme.GoldMain, string.Empty, 0.12f, 0.045f, 0.78f, 0.090f);
            SetBarFill(_patcherFill, 0f);
            var skipBtn = CreateThemedButton(_patcherPanel.transform, "SKIP", 0.81f, 0.045f, 0.94f, 0.145f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 11);
            skipBtn.onClick.AddListener(() => { _patcherCancelled = true; ShowScreen(ScreenMode.CharSelect); LoadCharacters(); });
            _patcherPanel.SetActive(false);
        }

        private void BuildCharSelectPanel()
        {
            // Full-Screen 3D Character Select over clean Silkroad backdrop!
            _charPanel = CreateNormBox("CharSelectPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);

            // Top bar: ornate title ribbon + "CHARACTER SELECT" left, [Log out] right
            _csTitleRibbonImg = CreateNormBox("TitleRibbon", _charPanel.transform, 0.02f, 0.892f, 0.36f, 0.982f,
                SilkroadTheme.TitleRibbonSprite != null ? Color.white : Color.clear).GetComponent<Image>();
            _csTitleRibbonImg.preserveAspect = false;
            if (SilkroadTheme.TitleRibbonSprite != null) _csTitleRibbonImg.sprite = SilkroadTheme.TitleRibbonSprite;
            var csTitle = CreateNormText(_charPanel.transform, "CHARACTER SELECT", 0.035f, 0.90f, 0.35f, 0.975f,
                18, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 12, 22);
            SilkroadTheme.ApplyHudTextStyle(csTitle, true);
            var logoutBtn = CreateThemedButton(_charPanel.transform, "Log out", 0.86f, 0.905f, 0.97f, 0.972f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.IvoryText, out _, 12);
            logoutBtn.onClick.AddListener(OnLogoutClicked);

            // Transparent open-center drag surface rotating the live 3D hero standing DIRECTLY on Jangan Plaza!
            var csDragZone = CreateNormBox("CenterDrag3D", _charPanel.transform, 0.20f, 0.18f, 0.76f, 0.90f, Color.clear);
            csDragZone.GetComponent<Image>().raycastTarget = true;
            var csDrag = csDragZone.AddComponent<LobbyHeroDragHandler>();
            csDrag.World = _world;
            csDrag.FallbackPreview = _preview3D;
            var csHint = CreateNormText(_charPanel.transform, "Drag to rotate  •  Use < > to switch", 0.25f, 0.172f, 0.75f, 0.212f,
                10, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Italic, 8, 12);
            SilkroadTheme.ApplyHudTextStyle(csHint, true);

            // First-launch fallback preview ONLY when base pack is not yet downloaded
            _csFallbackBox = CreateOrnateSlot("CsFallback3D", _charPanel.transform, 0.28f, 0.19f, 0.72f, 0.87f, true);
            var csRawGo = new GameObject("CsPreviewRaw");
            csRawGo.transform.SetParent(_csFallbackBox.transform, false);
            _csPreviewRaw = csRawGo.AddComponent<RawImage>();
            _csPreviewRaw.raycastTarget = true;
            if (_preview3D != null && _preview3D.Texture != null)
                _csPreviewRaw.texture = _preview3D.Texture;
            SetAnchors(_csPreviewRaw.rectTransform, 0.02f, 0.02f, 0.98f, 0.98f);
            var fbDrag = csRawGo.AddComponent<PreviewDragHandler>();
            fbDrag.Preview = _preview3D;
            _csFallbackBox.SetActive(false);

            // Left / Right "<" and ">" arrows cycling characters smoothly
            var prevBtn = CreateThemedButton(_charPanel.transform, "<", 0.12f, 0.44f, 0.20f, 0.58f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _csArrowLeftLbl, 24);
            prevBtn.onClick.AddListener(() => CycleSelectedChar(-1));
            _csArrowLeftImg = CreateNormBox("ArrowL", prevBtn.transform, 0.15f, 0.15f, 0.85f, 0.85f, Color.clear).GetComponent<Image>();
            _csArrowLeftImg.preserveAspect = true;
            if (SilkroadTheme.OuterArrowLeftSprite != null) { _csArrowLeftImg.sprite = SilkroadTheme.OuterArrowLeftSprite; _csArrowLeftImg.color = Color.white; _csArrowLeftLbl.text = ""; }

            var nextBtn = CreateThemedButton(_charPanel.transform, ">", 0.80f, 0.44f, 0.88f, 0.58f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _csArrowRightLbl, 24);
            nextBtn.onClick.AddListener(() => CycleSelectedChar(1));
            _csArrowRightImg = CreateNormBox("ArrowR", nextBtn.transform, 0.15f, 0.15f, 0.85f, 0.85f, Color.clear).GetComponent<Image>();
            _csArrowRightImg.preserveAspect = true;
            if (SilkroadTheme.OuterArrowRightSprite != null) { _csArrowRightImg.sprite = SilkroadTheme.OuterArrowRightSprite; _csArrowRightImg.color = Color.white; _csArrowRightLbl.text = ""; }

            // Top-right compact semi-transparent Character Info Card
            var infoCard = CreateOrnatePanel("CharInfoCard", _charPanel.transform, 0.785f, 0.665f, 0.975f, 0.885f, true);
            _csInfoCardImg = infoCard.GetComponent<Image>();
            _csInfoCardImg.color = new Color(1f, 1f, 1f, 0.90f);
            _csInfoName = CreateNormText(infoCard.transform, "—", 0.07f, 0.74f, 0.76f, 0.94f,
                15, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 11, 18);
            _csInfoIdx = CreateNormText(infoCard.transform, "0/0", 0.76f, 0.74f, 0.93f, 0.94f,
                11, SilkroadTheme.MutedText, TextAnchor.MiddleRight, FontStyle.Bold, 8, 13);
            _csInfoMeta = CreateNormText(infoCard.transform, "Lv.1 • Chinese", 0.07f, 0.54f, 0.93f, 0.74f,
                11, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Normal, 8, 13);
            (_csHpFill, _csHpText) = CreateNormBar(infoCard.transform, SilkroadTheme.CrimsonHp, "HP", 0.07f, 0.30f, 0.93f, 0.48f);
            (_csMpFill, _csMpText) = CreateNormBar(infoCard.transform, SilkroadTheme.SapphireMp, "MP", 0.07f, 0.09f, 0.93f, 0.27f);

            // Sleek compact PC vSRO action bar anchored bottom-right: [DELETE] | [START] | [CREATE]
            CreateThemedButton(_charPanel.transform, "DELETE", 0.625f, 0.052f, 0.725f, 0.112f,
                SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 11)
                .onClick.AddListener(OnDeleteCharClicked);
            _csStartBtn = CreateThemedButton(_charPanel.transform, "START", 0.735f, 0.048f, 0.855f, 0.118f,
                SilkroadTheme.GoldButtonSprite, SilkroadTheme.IvoryText, out _, 13);
            _csStartBtn.onClick.AddListener(OnEnterWorldClicked);
            _csCreateBtn = CreateThemedButton(_charPanel.transform, "CREATE", 0.865f, 0.052f, 0.970f, 0.112f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 11);
            _csCreateBtn.onClick.AddListener(() => ShowScreen(ScreenMode.CreateChar));

            _charStatusText = CreateNormText(_charPanel.transform, string.Empty, 0.58f, 0.010f, 0.98f, 0.044f,
                10, SilkroadTheme.GoldBright, TextAnchor.MiddleRight, FontStyle.Normal, 8, 13);
            SilkroadTheme.ApplyHudTextStyle(_charStatusText, true);
        }

        private void BuildCreateCharPanel()
        {
            // Live 3D Create Character: hero stands directly on the left side of sunlit Jangan Plaza!
            _createCharPanel = CreateNormBox("CreateCharPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);

            // Transparent drag-to-rotate zone over the live 3D hero (NO grey box!)
            var ccDragZone = CreateNormBox("CcDragZone", _createCharPanel.transform, 0.02f, 0.06f, 0.46f, 0.92f, Color.clear);
            ccDragZone.GetComponent<Image>().raycastTarget = true;
            var ccDrag = ccDragZone.AddComponent<LobbyHeroDragHandler>();
            ccDrag.World = _world;
            ccDrag.FallbackPreview = _preview3D;
            var ccHint = CreateNormText(_createCharPanel.transform, "Drag character to rotate", 0.04f, 0.04f, 0.44f, 0.095f,
                10, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Italic, 8, 12);
            SilkroadTheme.ApplyHudTextStyle(ccHint, true);

            // First-launch fallback preview ONLY when base pack is not yet cached
            _ccFallbackBox = CreateOrnateSlot("Preview3DBox", _createCharPanel.transform, 0.05f, 0.14f, 0.44f, 0.86f, true);
            var rawGo = new GameObject("PreviewRaw");
            rawGo.transform.SetParent(_ccFallbackBox.transform, false);
            _ccPreviewRaw = rawGo.AddComponent<RawImage>();
            _ccPreviewRaw.raycastTarget = true;
            if (_preview3D != null && _preview3D.Texture != null)
                _ccPreviewRaw.texture = _preview3D.Texture;
            SetAnchors(_ccPreviewRaw.rectTransform, 0.03f, 0.03f, 0.97f, 0.97f);
            var fbDrag = rawGo.AddComponent<PreviewDragHandler>();
            fbDrag.Preview = _preview3D;
            _ccFallbackBox.SetActive(false);

            // Right-side compact Media.pk2-skinned customization panel
            var card = CreateOrnatePanel("Card", _createCharPanel.transform, 0.48f, 0.09f, 0.96f, 0.91f, true);
            _ccCardImg = card.GetComponent<Image>();
            CreateOrnateHeader(card.transform, "CREATE CHARACTER", 0.03f, 0.875f, 0.97f, 0.972f);

            _ccNameInput = CreateNormInputField(card.transform, "Character Name", false, 0.06f, 0.72f, 0.94f, 0.84f);
            var raceBtn = CreateThemedButton(card.transform, "RACE: CHINESE", 0.06f, 0.58f, 0.48f, 0.69f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _ccRaceText, 12);
            raceBtn.onClick.AddListener(() => { _ccRace = _ccRace == "chinese" ? "european" : "chinese"; _ccStyleIdx = 0; _ccWeaponIdx = 0; RefreshCreateCharUi(); });
            var genderBtn = CreateThemedButton(card.transform, "GENDER: MALE", 0.52f, 0.58f, 0.94f, 0.69f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _ccGenderText, 12);
            genderBtn.onClick.AddListener(() => { _ccGender = _ccGender == "male" ? "female" : "male"; _ccStyleIdx = 0; RefreshCreateCharUi(); });

            CreateThemedButton(card.transform, "<", 0.06f, 0.44f, 0.16f, 0.55f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _)
                .onClick.AddListener(() => { _ccStyleIdx--; RefreshCreateCharUi(); });
            _ccStyleText = CreateNormText(card.transform, "Style", 0.18f, 0.44f, 0.82f, 0.55f, 13, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 16);
            CreateThemedButton(card.transform, ">", 0.84f, 0.44f, 0.94f, 0.55f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _)
                .onClick.AddListener(() => { _ccStyleIdx++; RefreshCreateCharUi(); });

            var armorBtn = CreateThemedButton(card.transform, "ARMOR: HEAVY", 0.06f, 0.30f, 0.48f, 0.41f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.IvoryText, out _ccArmorText, 12);
            armorBtn.onClick.AddListener(() => { _ccArmorIdx = (_ccArmorIdx + 1) % ArmorClasses.Length; RefreshCreateCharUi(); });
            CreateThemedButton(card.transform, "<", 0.52f, 0.30f, 0.60f, 0.41f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _)
                .onClick.AddListener(() => { _ccWeaponIdx--; RefreshCreateCharUi(); });
            _ccWeaponText = CreateNormText(card.transform, "sword", 0.61f, 0.30f, 0.85f, 0.41f, 11, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 14);
            CreateThemedButton(card.transform, ">", 0.86f, 0.30f, 0.94f, 0.41f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _)
                .onClick.AddListener(() => { _ccWeaponIdx++; RefreshCreateCharUi(); });

            CreateThemedButton(card.transform, "CREATE", 0.06f, 0.13f, 0.48f, 0.25f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _)
                .onClick.AddListener(OnSubmitCreateCharClicked);
            CreateThemedButton(card.transform, "BACK", 0.52f, 0.13f, 0.94f, 0.25f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => { ShowScreen(ScreenMode.CharSelect); LoadCharacters(); });

            _ccStatusText = CreateNormText(card.transform, string.Empty, 0.06f, 0.03f, 0.94f, 0.11f,
                12, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Normal, 9, 15);
            _createCharPanel.SetActive(false);
        }

        private void BuildHudPanel()
        {
            // World-projected layer on DynamicHudCanvas (nameplates & floating combat numbers — zero GraphicRaycaster)
            var wl = CreateNormBox("WorldUiLayer", _dynamicHudRoot, 0f, 0f, 1f, 1f, Color.clear);
            _worldUiLayer = wl.GetComponent<RectTransform>();
            BuildNameplateAndDamagePools();

            // 1. EXACT vSRO TOP-LEFT PLAYER UNIT FRAME (pmi_window 220x76 aspect-locked, zero stretch!)
            var pfZone = CreateNormBox("PlayerFrameZone", _staticHudRoot, 0.008f, 0.805f, 0.305f, 0.985f, Color.clear);
            var frameGo = CreateNormBox("PlayerUnitFrame", pfZone.transform, 0f, 0f, 1f, 1f, Color.white);
            _playerFrameBg = frameGo.GetComponent<Image>();
            _playerFrameBg.sprite = SilkroadTheme.MediaPlayerFrameSprite != null ? SilkroadTheme.MediaPlayerFrameSprite : SilkroadTheme.OrnatePanelSprite;
            _playerFrameBg.type = SilkroadTheme.MediaPlayerFrameSprite != null ? Image.Type.Simple : Image.Type.Sliced;
            var pfAsp = frameGo.AddComponent<AspectRatioFitter>();
            pfAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            pfAsp.aspectRatio = 220f / 76f;
            frameGo.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);

            // Portrait strictly INSIDE pmi_window's left circular hole (NO AspectRatioFitter!
            // Frame is already 220:76, so 0.218*220 x 0.632*76 = EXACT 48x48 1:1 square inside the left black circle!)
            var pCirc = CreateNormBox("Portrait", frameGo.transform, 0.068f, 0.276f, 0.286f, 0.908f, Color.clear);
            var pCircRt = pCirc.GetComponent<RectTransform>();
            pCircRt.offsetMin = Vector2.zero;
            pCircRt.offsetMax = Vector2.zero;
            var pImg = pCirc.GetComponent<Image>();
            pImg.raycastTarget = true;
            var pBtn = pCirc.AddComponent<Button>();
            pBtn.targetGraphic = pImg;
            pBtn.onClick.AddListener(ToggleChar3dModal);
            _hudPortraitImg = CreateNormBox("Img", pCirc.transform, 0f, 0f, 1f, 1f, Color.clear).GetComponent<Image>();
            _hudPortraitImg.preserveAspect = true;
            _hudPortraitImg.raycastTarget = false;

            // Name (left) & gold Lv (right) strictly INSIDE top header bar of pmi_window
            _hudNameText = CreateNormText(frameGo.transform, "Elsaidy", 0.34f, 0.72f, 0.77f, 0.96f,
                11, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 14);
            SilkroadTheme.ApplyHudTextStyle(_hudNameText, true);
            _hudLvText = CreateNormText(frameGo.transform, "Lv.1", 0.76f, 0.72f, 0.94f, 0.96f,
                11, SilkroadTheme.GoldBright, TextAnchor.MiddleRight, FontStyle.Bold, 7, 14);
            SilkroadTheme.ApplyHudTextStyle(_hudLvText, true);
            _hudNameLv = _hudNameText; // legacy guard reference

            // HP & MP bars strictly INSIDE the EXACT recessed slots of pmi_window (measured from PNG)
            (_hudHpFill, _hudHpText) = CreateNormBar(frameGo.transform, SilkroadTheme.CrimsonHp, "0 / 0", 0.364f, 0.500f, 0.918f, 0.684f);
            (_hudMpFill, _hudMpText) = CreateNormBar(frameGo.transform, SilkroadTheme.SapphireMp, "0 / 0", 0.364f, 0.289f, 0.918f, 0.474f);

            // 5 Zerk crystal orbs dead-center INSIDE the 5 recessed sockets on pmi_window (exact pixel centers!)
            (float x0, float y0, float x1, float y1)[] orbBoxes =
            {
                (0.027f, 0.724f, 0.068f, 0.842f), // Socket 0 (top-left)
                (0.014f, 0.526f, 0.055f, 0.645f), // Socket 1 (mid-left)
                (0.027f, 0.329f, 0.068f, 0.447f), // Socket 2 (lower-left)
                (0.073f, 0.184f, 0.114f, 0.303f), // Socket 3 (bottom-left)
                (0.136f, 0.105f, 0.177f, 0.224f), // Socket 4 (bottom)
            };
            for (int i = 0; i < 5; i++)
            {
                var orb = CreateNormBox($"ZerkOrb_{i}", frameGo.transform, orbBoxes[i].x0, orbBoxes[i].y0, orbBoxes[i].x1, orbBoxes[i].y1, Color.white).GetComponent<Image>();
                orb.sprite = SilkroadTheme.ZerkOrbEmptySprite;
                orb.preserveAspect = true;
                _zerkOrbImgs[i] = orb;
            }

            // Run #38B: Floating top-left Gold box removed (Gold lives cleanly in Inventory & Storage)
            _goldBadgeImg = null;
            _hudGoldText = null;

            // Multi-row crisp square Buff Icons (2 rows x 6 icons) to the RIGHT of pmi_window
            _buffRowArea = CreateNormBox("BuffRow", _staticHudRoot, 0.308f, 0.785f, 0.506f, 0.960f, Color.clear).GetComponent<RectTransform>();

            // Active Pet circular portrait directly underneath Hero portrait (tap opens Pets modal)
            var petZone = CreateNormBox("PetHudZone", _staticHudRoot, 0.012f, 0.692f, 0.072f, 0.794f, Color.clear);
            _petHudRoot = petZone;
            var petBtnGo = CreateNormBox("PetBtn", petZone.transform, 0f, 0.18f, 1f, 1f, Color.white);
            var petBg = petBtnGo.GetComponent<Image>();
            petBg.sprite = SilkroadTheme.CircleDiscSprite ?? SilkroadTheme.OrnateCirclePlateSprite;
            petBg.raycastTarget = true;
            var pAsp = petBtnGo.AddComponent<AspectRatioFitter>(); pAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; pAsp.aspectRatio = 1f;
            petBtnGo.AddComponent<Button>().onClick.AddListener(TogglePetsModal);
            _petHudIcon = CreateNormBox("Ico", petBtnGo.transform, 0.10f, 0.10f, 0.90f, 0.90f, Color.clear).GetComponent<Image>();
            _petHudIcon.preserveAspect = true;
            var petRim = CreateNormBox("Rim", petBtnGo.transform, 0f, 0f, 1f, 1f, Color.white).GetComponent<Image>();
            petRim.sprite = SilkroadTheme.CircleRingSprite ?? SilkroadTheme.ThinRingSprite;
            _vividRimImgs.Add(petRim);
            (_petHudHpFill, _) = CreateNormBar(petZone.transform, SilkroadTheme.CrimsonHp, string.Empty, 0.04f, 0f, 0.96f, 0.17f);
            _petHudRoot.SetActive(false);

            // Top-center translucent gold Alchemy / Unique / System Announcement Strip
            _announceRoot = CreateNormBox("AnnounceStrip", _dynamicHudRoot, 0.28f, 0.905f, 0.72f, 0.968f, new Color(0.32f, 0.22f, 0.05f, 0.72f));
            var annLineT = CreateNormBox("LineT", _announceRoot.transform, 0.02f, 0.94f, 0.98f, 1f, new Color(1f, 0.84f, 0.44f, 0.85f));
            var annLineB = CreateNormBox("LineB", _announceRoot.transform, 0.02f, 0f, 0.98f, 0.06f, new Color(1f, 0.84f, 0.44f, 0.85f));
            annLineT.GetComponent<Image>().raycastTarget = false;
            annLineB.GetComponent<Image>().raycastTarget = false;
            _announceText = CreateNormText(_announceRoot.transform, string.Empty, 0.03f, 0.08f, 0.97f, 0.92f,
                11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);
            _announceText.supportRichText = true;
            SilkroadTheme.ApplyHudTextStyle(_announceText, true);
            _announceRoot.SetActive(false);

            // Compact Transport / Mount Pet bar (visible when mounted or Growth Pet active)
            _mountBarRoot = CreateNormBox("MountPetBar", _staticHudRoot, 0.365f, 0.818f, 0.635f, 0.896f, new Color(0.05f, 0.07f, 0.10f, 0.84f));
            _mountBarRoot.GetComponent<Image>().sprite = SilkroadTheme.BlackSilverFrameSprite ?? SilkroadTheme.TranslucentPillSprite;
            _mountBarRoot.GetComponent<Image>().type = Image.Type.Sliced;
            _mountBarLabel = CreateNormText(_mountBarRoot.transform, "Mount / Pet", 0.04f, 0.56f, 0.50f, 0.94f, 9, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 11);
            (_mountBarHpFill, _) = CreateNormBar(_mountBarRoot.transform, SilkroadTheme.CrimsonHp, string.Empty, 0.04f, 0.16f, 0.49f, 0.50f);
            CreateThemedButton(_mountBarRoot.transform, "Abandon", 0.51f, 0.16f, 0.67f, 0.84f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 8)
                .onClick.AddListener(() => { if (_world.ActiveMount != null) _world.Dismount(); else if (_world.ActiveGrowthPet != null && _world.ActiveGrowthPet.active) _world.DismissGrowthPet(); });
            CreateThemedButton(_mountBarRoot.transform, "Cancel", 0.68f, 0.16f, 0.83f, 0.84f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.IvoryText, out _, 8)
                .onClick.AddListener(() => { if (_world.ActivePet != null && _world.ActivePet.active) _world.DismissPet(); else if (_world.ActiveGrowthPet != null && _world.ActiveGrowthPet.active) _world.DismissGrowthPet(); });
            CreateThemedButton(_mountBarRoot.transform, "Pet", 0.84f, 0.16f, 0.97f, 0.84f, SilkroadTheme.BtnGoldSlimSprite ?? SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 8)
                .onClick.AddListener(TogglePetsModal);
            _mountBarRoot.SetActive(false);

            // Keep _pingText null (Ping now renders inside bottom-left EXP / FPS / signal-bar status line!)
            _pingText = null;

            // Subtle non-blocking Reconnecting banner
            _reconnectBanner = CreateNormBox("ReconnectBanner", _staticHudRoot, 0.36f, 0.665f, 0.64f, 0.715f, new Color(0.18f, 0.06f, 0.04f, 0.88f));
            var rbImg = _reconnectBanner.GetComponent<Image>();
            rbImg.sprite = SilkroadTheme.TranslucentPillSprite;
            rbImg.type = Image.Type.Sliced;
            rbImg.raycastTarget = false;
            _reconnectBannerText = CreateNormText(_reconnectBanner.transform, "Reconnecting...", 0.04f, 0.08f, 0.96f, 0.92f,
                11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);
            SilkroadTheme.ApplyHudTextStyle(_reconnectBannerText, true);
            _reconnectBanner.SetActive(false);

            // 2. EXACT vSRO TOP-CENTER TARGET WINDOW (tw_type1 200x72 aspect-locked, cleanly below AnnounceStrip!)
            var tZone = CreateNormBox("TargetFrameZone", _dynamicHudRoot, 0.382f, 0.725f, 0.618f, 0.855f, Color.clear);
            _targetBar = CreateNormBox("TargetBar", tZone.transform, 0f, 0f, 1f, 1f, Color.white);
            _targetFrameBg = _targetBar.GetComponent<Image>();
            _targetFrameBg.sprite = SilkroadTheme.MediaTargetFrameSprite != null ? SilkroadTheme.MediaTargetFrameSprite : SilkroadTheme.OrnatePanelSprite;
            _targetFrameBg.type = SilkroadTheme.MediaTargetFrameSprite != null ? Image.Type.Simple : Image.Type.Sliced;
            var tAsp = _targetBar.AddComponent<AspectRatioFitter>();
            tAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            tAsp.aspectRatio = 200f / 72f;

            _targetIconImg = CreateNormBox("TargetIco", _targetBar.transform, 0.045f, 0.46f, 0.195f, 0.89f, Color.clear).GetComponent<Image>();
            _targetIconImg.preserveAspect = true;
            _targetName = CreateNormText(_targetBar.transform, "Target", 0.22f, 0.64f, 0.94f, 0.93f,
                11, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 14);
            SilkroadTheme.ApplyHudTextStyle(_targetName, true);
            (_targetHpFill, _targetHpText) = CreateNormBar(_targetBar.transform, SilkroadTheme.CrimsonHp, "0 / 0", 0.22f, 0.41f, 0.94f, 0.62f);
            _targetHpBarRoot = _targetHpFill.transform.parent.gameObject;
            _targetMetaText = CreateNormText(_targetBar.transform, "Lv.1  General", 0.06f, 0.12f, 0.94f, 0.36f,
                9, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 11);
            SilkroadTheme.ApplyHudTextStyle(_targetMetaText, true);
            _targetBar.SetActive(false);

            var talkBtn = CreateThemedButton(_staticHudRoot, "TALK / OPEN", 0.42f, 0.660f, 0.58f, 0.720f,
                SilkroadTheme.BtnGoldSlimSprite ?? SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 11);
            talkBtn.onClick.AddListener(() => { if (_world.SelectedTarget != null) _world.RequestOpenNpc(_world.SelectedTarget); });
            _npcTalkBtn = talkBtn.gameObject;
            _npcTalkBtn.SetActive(false);

            _autoWalkPill = CreateNormBox("AutoWalkPill", _dynamicHudRoot, 0.37f, 0.600f, 0.63f, 0.648f, Color.white);
            var awImg = _autoWalkPill.GetComponent<Image>();
            awImg.sprite = SilkroadTheme.TranslucentPillSprite;
            awImg.type = Image.Type.Sliced;
            _autoWalkText = CreateNormText(_autoWalkPill.transform, string.Empty, 0.04f, 0.06f, 0.96f, 0.94f,
                11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);
            SilkroadTheme.ApplyHudTextStyle(_autoWalkText, false);
            _autoWalkPill.SetActive(false);

            // 3. TOP-RIGHT: Minimap + Far-Right Vertical Edge Icons + 3 Square Utilities + "CH 1 · Classic"
            var coordPill = CreateNormBox("CoordPill", _staticHudRoot, 0.790f, 0.920f, 0.930f, 0.986f, new Color(0.05f, 0.07f, 0.10f, 0.78f));
            var cpImg = coordPill.GetComponent<Image>();
            cpImg.sprite = SilkroadTheme.BlackSilverFrameSprite ?? SilkroadTheme.TranslucentPillSprite;
            cpImg.type = Image.Type.Sliced;
            _hudZoneCoords = CreateNormText(_dynamicHudRoot, "Jangan\nX:0 Y:0", 0.794f, 0.922f, 0.926f, 0.984f,
                8, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 10);
            SilkroadTheme.ApplyHudTextStyle(_hudZoneCoords, false);

            var mapZone = CreateNormBox("MinimapZone", _staticHudRoot, 0.806f, 0.710f, 0.928f, 0.916f, Color.clear);
            var mapCircle = CreateNormBox("Minimap", mapZone.transform, 0f, 0f, 1f, 1f, new Color(0.10f, 0.09f, 0.07f, 0.94f));
            var mapImg = mapCircle.GetComponent<Image>();
            mapImg.sprite = SilkroadTheme.CrispCircleSprite;
            mapImg.raycastTarget = true;
            var mapAsp = mapCircle.AddComponent<AspectRatioFitter>();
            mapAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; mapAsp.aspectRatio = 1f;
            var mapBtn = mapCircle.AddComponent<Button>();
            mapBtn.targetGraphic = mapImg;
            mapBtn.onClick.AddListener(ToggleZoneMapModal);

            var mapDynZone = CreateNormBox("MinimapDynZone", _dynamicHudRoot, 0.806f, 0.710f, 0.928f, 0.916f, Color.clear);
            var mapDynCircle = CreateNormBox("MinimapDyn", mapDynZone.transform, 0f, 0f, 1f, 1f, Color.clear);
            var mapDynAsp = mapDynCircle.AddComponent<AspectRatioFitter>();
            mapDynAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; mapDynAsp.aspectRatio = 1f;
            _minimapArea = mapDynCircle.GetComponent<RectTransform>();

            _minimapMapImg = CreateNormBox("LiveMapTex", mapDynCircle.transform, 0.04f, 0.04f, 0.96f, 0.96f, Color.clear).GetComponent<Image>();
            _minimapMapImg.preserveAspect = true;

            for (int i = 0; i < MaxMinimapDots; i++)
            {
                var dHolder = CreateNormBox($"DotZone_{i}", mapDynCircle.transform, 0.47f, 0.47f, 0.53f, 0.53f, Color.clear);
                var di = CreateNormBox($"Dot_{i}", dHolder.transform, 0f, 0f, 1f, 1f, Color.red).GetComponent<Image>();
                di.sprite = SilkroadTheme.CrispCircleSprite;
                var dAsp = di.gameObject.AddComponent<AspectRatioFitter>();
                dAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; dAsp.aspectRatio = 1f;
                dHolder.SetActive(false);
                _minimapDots.Add(di);
            }

            var arrowGo = CreateNormBox("SelfArrow", mapDynCircle.transform, 0.44f, 0.44f, 0.56f, 0.56f, Color.white);
            var arrowImg = arrowGo.GetComponent<Image>();
            arrowImg.sprite = SilkroadTheme.PlayerArrowSprite;
            _minimapSelfArrow = arrowGo.GetComponent<RectTransform>();

            var mapRing = CreateNormBox("Bezel", mapDynCircle.transform, 0f, 0f, 1f, 1f, Color.white).GetComponent<Image>();
            mapRing.sprite = SilkroadTheme.ResInfoMinimapBezelSprite ?? SilkroadTheme.CircleRingSprite ?? SilkroadTheme.OrnateCircleMedallionSprite;
            _minimapRingImg = mapRing;
            _vividRimImgs.Add(mapRing);

            var nLbl = CreateNormText(mapDynCircle.transform, "N", 0.42f, 0.84f, 0.58f, 0.98f, 8, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 10);
            var sLbl = CreateNormText(mapDynCircle.transform, "S", 0.42f, 0.02f, 0.58f, 0.16f, 8, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 10);
            var eLbl = CreateNormText(mapDynCircle.transform, "E", 0.84f, 0.42f, 0.98f, 0.58f, 8, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 10);
            var wLbl = CreateNormText(mapDynCircle.transform, "W", 0.02f, 0.42f, 0.16f, 0.58f, 8, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 10);
            SilkroadTheme.ApplyHudTextStyle(nLbl, true); SilkroadTheme.ApplyHudTextStyle(sLbl, true);
            SilkroadTheme.ApplyHudTextStyle(eLbl, true); SilkroadTheme.ApplyHudTextStyle(wLbl, true);

            // Below minimap: 3 small square utility icons (Auto-Hunt, Quests, Settings) + sleek dark "CH 1 · Classic" pill
            var autoBtn = CreateEdgeSquareUtility(_staticHudRoot, "BtnAUTO", "AUTO", 0.798f, 0.642f, 0.836f, 0.698f, "icons/act_autopotion.png", () => _world.ToggleAutoHunt());
            _autoBtnBg = autoBtn.GetComponent<Image>();
            _autoBtnRing = autoBtn.transform.Find("Ring")?.GetComponent<Image>();
            CreateEdgeSquareUtility(_staticHudRoot, "BtnQST", "QST", 0.842f, 0.642f, 0.880f, 0.698f, "ui/sro_ui/v38_ico_quest.png", ToggleQuestsModal);
            CreateEdgeSquareUtility(_staticHudRoot, "BtnCFG", "CFG", 0.886f, 0.642f, 0.924f, 0.698f, "ui/sro_menu/menu_settings.png", ToggleSettingsModal);

            var chPill = CreateNormBox("ChannelPill", _staticHudRoot, 0.798f, 0.598f, 0.924f, 0.634f, new Color(0.05f, 0.07f, 0.10f, 0.80f));
            var chImg = chPill.GetComponent<Image>();
            chImg.sprite = SilkroadTheme.BlackSilverFrameSprite ?? SilkroadTheme.TranslucentPillSprite;
            chImg.type = Image.Type.Sliced;
            var chTxt = CreateNormText(chPill.transform, "CH 1 · Classic", 0.04f, 0.04f, 0.96f, 0.96f, 8, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 10);
            SilkroadTheme.ApplyHudTextStyle(chTxt, true);

            // Down the far-right screen edge: 5 large clean circular Joymax icon buttons (Char, Bag, Skill, Mall, Menu)
            CreateEdgeCircleButton("EdgeCHAR", "C", 0.938f, 0.888f, 0.990f, 0.978f, () => SilkroadTheme.IcoCharV38 ?? SilkroadTheme.MenuCharacterSprite, "ui/sro_ui/v38_ico_char.png", ToggleChar3dModal);
            CreateEdgeCircleButton("EdgeBAG", "I", 0.938f, 0.790f, 0.990f, 0.880f, () => SilkroadTheme.IcoInvV38 ?? SilkroadTheme.MenuInventorySprite, "ui/sro_ui/v38_ico_inv.png", ToggleInvModal);
            CreateEdgeCircleButton("EdgeSKL", "S", 0.938f, 0.692f, 0.990f, 0.782f, () => SilkroadTheme.IcoSkillV38 ?? SilkroadTheme.MenuSkillSprite, "ui/sro_ui/v38_ico_skill.png", ToggleSkillModal);
            CreateEdgeCircleButton("EdgeMALL", "M", 0.938f, 0.594f, 0.990f, 0.684f, () => SilkroadTheme.IcoMallV38 ?? SilkroadTheme.MenuMallSprite, "ui/sro_ui/v38_ico_mall.png", ToggleMallModal);
            CreateEdgeCircleButton("EdgeMENU", "≡", 0.938f, 0.496f, 0.990f, 0.586f, () => SilkroadTheme.IcoMenuV38 ?? SilkroadTheme.MenuSettingsSprite, "ui/sro_ui/v38_ico_menu.png", ToggleMenuDrawer);

            // Modular Extension Hook: Reserved empty right-side overlay anchor (Fortress War / DPS meter)
            RightOverlayAnchor = CreateNormBox("RightOverlayAnchor", _staticHudRoot, 0.70f, 0.42f, 0.92f, 0.585f, Color.clear).GetComponent<RectTransform>();
            RightOverlayAnchor.GetComponent<Image>().raycastTarget = false;

            _camModeText = null;
            _sfxBtnText = null;

            // 4. BOTTOM-LEFT: Ornate Golden "E" Elsaidy Joystick + ONE crisp boxless status line (EXP / FPS / Signal / Ping)
            var joyZone = CreateNormBox("JoystickZone", _staticHudRoot, 0.018f, 0.056f, 0.166f, 0.320f, Color.clear);
            var joyBg = CreateNormBox("Joystick", joyZone.transform, 0f, 0f, 1f, 1f,
                SilkroadTheme.JoystickRingV40Sprite != null ? Color.white : new Color(0.12f, 0.095f, 0.065f, 0.30f));
            _joyBgImg = joyBg.GetComponent<Image>();
            _joyBgImg.sprite = SilkroadTheme.JoystickRingV40Sprite ?? SilkroadTheme.OrnateCirclePlateSprite;
            _joyBgImg.raycastTarget = true;
            joyBg.GetComponent<RectTransform>().pivot = new Vector2(0f, 0f);
            var joyAsp = joyBg.AddComponent<AspectRatioFitter>();
            joyAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; joyAsp.aspectRatio = 1f;

            _joyOuterRingImg = CreateNormBox("OuterRing", joyBg.transform, 0f, 0f, 1f, 1f, new Color(0.95f, 0.80f, 0.44f, 0.68f)).GetComponent<Image>();
            _joyOuterRingImg.sprite = SilkroadTheme.ThinRingSprite;
            _joyOuterRingImg.gameObject.SetActive(SilkroadTheme.JoystickRingV40Sprite == null);
            _joyInnerRingImg = CreateNormBox("InnerGuide", joyBg.transform, 0.22f, 0.22f, 0.78f, 0.78f, new Color(0.95f, 0.80f, 0.44f, 0.24f)).GetComponent<Image>();
            _joyInnerRingImg.sprite = SilkroadTheme.ThinRingSprite;
            _joyInnerRingImg.gameObject.SetActive(SilkroadTheme.JoystickRingV40Sprite == null);

            var joyThumb = CreateNormBox("Handle", joyBg.transform, 0.27f, 0.27f, 0.73f, 0.73f,
                SilkroadTheme.JoystickEV40Sprite != null ? Color.white : new Color(0.96f, 0.85f, 0.56f, 0.28f));
            _joyThumbImg = joyThumb.GetComponent<Image>();
            _joyThumbImg.sprite = SilkroadTheme.JoystickEV40Sprite ?? SilkroadTheme.CrispCircleSprite;
            _joyThumbRingImg = CreateNormBox("ThumbRing", joyThumb.transform, 0f, 0f, 1f, 1f, new Color(0.98f, 0.85f, 0.52f, 0.88f)).GetComponent<Image>();
            _joyThumbRingImg.sprite = SilkroadTheme.ThinRingSprite;
            _joyThumbRingImg.gameObject.SetActive(SilkroadTheme.JoystickEV40Sprite == null);

            var joyH = joyBg.AddComponent<JoystickPointerHandler>();
            joyH.Background = joyBg.GetComponent<RectTransform>();
            joyH.Handle = joyThumb.GetComponent<RectTransform>();
            joyH.OnInputChanged = (vec, active) => _controls.SetJoystickInput(vec, active);

            // Bottom-left status line with subtle dark translucent pill (alpha 0.40) + crisp Outline/Shadow
            var blPill = CreateNormBox("BottomLeftStatusBg", _staticHudRoot, 0.008f, 0.008f, 0.246f, 0.044f, new Color(0.02f, 0.03f, 0.05f, 0.40f));
            var blImg = blPill.GetComponent<Image>();
            blImg.sprite = SilkroadTheme.TranslucentPillSprite;
            blImg.type = Image.Type.Sliced;
            blImg.raycastTarget = false;
            _hudExpLabel = CreateNormText(_dynamicHudRoot, "EXP 0.0%   FPS 30   <color=#55f078>▂▄▆</color> --ms",
                0.015f, 0.009f, 0.242f, 0.043f, 9, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 11);
            _hudExpLabel.supportRichText = true;
            SilkroadTheme.ApplyHudTextStyle(_hudExpLabel, true);
            var blSh = _hudExpLabel.gameObject.AddComponent<Shadow>();
            blSh.effectColor = new Color(0f, 0f, 0f, 0.90f);
            blSh.effectDistance = new Vector2(1f, -1f);

            // 5. BOTTOM-CENTER: Compacted Translucent Chat Overlay (alpha 0.58) + Circular Chat Bubble Icon
            CreateVividCircleButton(_staticHudRoot, "BtnChatBubble", "💬", 0.248f, 0.016f, 0.282f, 0.076f,
                "ui/sro_ui/v38_chat_bubble.png", ToggleChatDrawer, false, 10, out _chatBubbleIcon, out _, true);

            var chatBg = CreateNormBox("ChatFadeBg", _staticHudRoot, 0.288f, 0.014f, 0.638f, 0.148f, new Color(0.03f, 0.05f, 0.08f, 0.58f));
            _chatBgImg = chatBg.GetComponent<Image>();
            _chatBgImg.raycastTarget = true;
            chatBg.AddComponent<Button>().onClick.AddListener(ToggleChatDrawer);

            _chatMiniLog = CreateNormText(_dynamicHudRoot, "<color=#FFD770>[Notice]</color> <color=#F5F7FA>Welcome to Elsaidy.</color>",
                0.296f, 0.020f, 0.630f, 0.142f, 9, SilkroadTheme.IvoryText, TextAnchor.LowerLeft, FontStyle.Normal, 7, 11);
            _chatMiniLog.supportRichText = true;
            _chatMiniLog.horizontalOverflow = HorizontalWrapMode.Wrap;
            _chatMiniLog.verticalOverflow = VerticalWrapMode.Truncate;
            SilkroadTheme.ApplyHudTextStyle(_chatMiniLog, true);
            var chSh = _chatMiniLog.gameObject.AddComponent<Shadow>();
            chSh.effectColor = new Color(0f, 0f, 0f, 0.92f);
            chSh.effectDistance = new Vector2(1f, -1f);

            _toastText = CreateNormText(_dynamicHudRoot, string.Empty, 0.25f, 0.162f, 0.62f, 0.214f,
                14, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 10, 20);
            SilkroadTheme.ApplyHudTextStyle(_toastText, true);

            // 6. BOTTOM-RIGHT: COMPACTED (~15% tighter) CIRCULAR SKILL CLUSTER w/ Drag & Drop + Circular Masks
            float[] colX = { 0.674f, 0.724f, 0.774f, 0.824f };
            float[] rowY = { 0.062f, 0.148f };
            const float cHw = 0.022f, cHh = 0.039f;
            for (int s = 0; s < 8; s++)
            {
                int slotIdx = s;
                float cx = colX[s % 4];
                float cy = rowY[s / 4];
                var sb = CreateVividCircleButton(_staticHudRoot, $"SkillSlot_{s}", $"{s + 1}",
                    cx - cHw, cy - cHh, cx + cHw, cy + cHh, null,
                    () => OnHotbarSlotClicked(slotIdx), false, 9, out Image ico, out _, true);
                _skillSlotIcons[s] = ico;
                _skillSlotLabels[s] = sb.GetComponentInChildren<Text>();
                _skillSlotCds[s] = CreateNormText(_dynamicHudRoot, string.Empty, cx - cHw, cy - cHh, cx + cHw, cy + cHh,
                    13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, 10, 16);
                SilkroadTheme.ApplyHudTextStyle(_skillSlotCds[s], true);

                // Wire Touch Drag & Drop onto every HUD circular slot (receive from SKILLS or swap HUD slots)
                var dragSrc = sb.gameObject.AddComponent<TouchDragSource>();
                dragSrc.OnTap = () => OnHotbarSlotClicked(slotIdx);
                dragSrc.ResolveIcon = () => _skillSlotIcons[slotIdx] != null ? _skillSlotIcons[slotIdx].sprite : null;
                dragSrc.BuildPayload = () =>
                {
                    string grp = _hotbarSlots[_activeHotbarPage, slotIdx];
                    if (string.IsNullOrEmpty(grp)) return null;
                    return new TouchDragPayload
                    {
                        Kind = "hud_slot",
                        IntIndex = slotIdx,
                        StringId = grp,
                        DisplayName = ResolveSkillDisplayName(grp),
                        IconSprite = _skillSlotIcons[slotIdx] != null ? _skillSlotIcons[slotIdx].sprite : null
                    };
                };
                // Disable duplicate Button onClick so TouchDragSource cleanly owns tap vs drag
                sb.onClick.RemoveAllListeners();
                var dropTgt = sb.gameObject.AddComponent<TouchDropTarget>();
                dropTgt.HighlightCircle = true;
                dropTgt.AcceptKinds = new[] { "skill", "hud_slot" };
                dropTgt.OnDropPayload = payload =>
                {
                    if (payload == null) return;
                    if (payload.Kind == "skill" && !string.IsNullOrEmpty(payload.StringId))
                    {
                        AssignSkillToActiveSlot(slotIdx, payload.StringId, payload.DisplayName);
                    }
                    else if (payload.Kind == "hud_slot" && payload.IntIndex >= 0 && payload.IntIndex != slotIdx)
                    {
                        SwapHotbarSlots(payload.IntIndex, slotIdx);
                    }
                };
            }

            // Row 3 above: 4 circular potion/elixir/pick slots with REAL Media.pk2 Universal Pill icon
            const float potCy = 0.234f;
            CreateVividCircleButton(_staticHudRoot, "BtnHpPot", "HP", colX[0] - cHw, potCy - cHh, colX[0] + cHw, potCy + cHh,
                "icons/sro_item_hp_potion_02.png", () => _world.UseQuickHpPotion(), false, 8, out _, out _, true);
            _hpPotQtyText = CreateNormText(_dynamicHudRoot, "0", colX[0] - 0.004f, potCy - cHh, colX[0] + cHw, potCy - 0.010f, 8, Color.white, TextAnchor.LowerRight, FontStyle.Bold, 6, 10);
            SilkroadTheme.ApplyHudTextStyle(_hpPotQtyText, true);
            _hpPotCdText = CreateNormText(_dynamicHudRoot, string.Empty, colX[0] - cHw, potCy - cHh, colX[0] + cHw, potCy + cHh, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);
            SilkroadTheme.ApplyHudTextStyle(_hpPotCdText, true);

            CreateVividCircleButton(_staticHudRoot, "BtnMpPot", "MP", colX[1] - cHw, potCy - cHh, colX[1] + cHw, potCy + cHh,
                "icons/sro_item_mp_potion_02.png", () => _world.UseQuickMpPotion(), false, 8, out _, out _, true);
            _mpPotQtyText = CreateNormText(_dynamicHudRoot, "0", colX[1] - 0.004f, potCy - cHh, colX[1] + cHw, potCy - 0.010f, 8, Color.white, TextAnchor.LowerRight, FontStyle.Bold, 6, 10);
            SilkroadTheme.ApplyHudTextStyle(_mpPotQtyText, true);
            _mpPotCdText = CreateNormText(_dynamicHudRoot, string.Empty, colX[1] - cHw, potCy - cHh, colX[1] + cHw, potCy + cHh, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);
            SilkroadTheme.ApplyHudTextStyle(_mpPotCdText, true);

            CreateVividCircleButton(_staticHudRoot, "BtnPillPot", "PILL", colX[2] - cHw, potCy - cHh, colX[2] + cHw, potCy + cHh,
                "icons/sro_item_pill_universal_01.png", () => _world.UseQuickUniversalPill(), false, 7, out _, out _, true);
            _pillPotQtyText = CreateNormText(_dynamicHudRoot, "0", colX[2] - 0.004f, potCy - cHh, colX[2] + cHw, potCy - 0.010f, 8, Color.white, TextAnchor.LowerRight, FontStyle.Bold, 6, 10);
            SilkroadTheme.ApplyHudTextStyle(_pillPotQtyText, true);

            CreateVividCircleButton(_staticHudRoot, "BtnLOOT", "PICK", colX[3] - cHw, potCy - cHh, colX[3] + cHw, potCy + cHh,
                "ui/cursors/pick.png", () => _world.LootNearest(), false, 7, out _, out _, true);

            // Top row above potions: smaller semi-transparent F1–F4 circles (alpha ~0.55) with labels cleanly above
            const float pageCy = 0.298f;
            const float pHw = 0.0155f, pHh = 0.027f;
            for (int p = 0; p < 4; p++)
            {
                int pageIdx = p;
                var pb = CreateVividCircleButton(_staticHudRoot, $"Page_{p}", string.Empty,
                    colX[p] - pHw, pageCy - pHh, colX[p] + pHw, pageCy + pHh, null,
                    () => { _activeHotbarPage = pageIdx; PlayerPrefs.SetInt("elsaidy_hb_page", pageIdx); RefreshHotbarVisuals(); },
                    p == _activeHotbarPage, 7, out _, out Image pRim, true);
                var pBg = pb.GetComponent<Image>();
                pBg.color = new Color(1f, 1f, 1f, p == _activeHotbarPage ? 0.85f : 0.55f);
                _pageTabBgs[p] = pBg;
                _pageRimImgs[p] = pRim;
                _pageTabRings[p] = pRim;
                var fLbl = CreateNormText(_staticHudRoot, $"F{p + 1}", colX[p] - pHw, pageCy + pHh - 0.002f, colX[p] + pHw, pageCy + pHh + 0.022f,
                    7, p == _activeHotbarPage ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 5, 9);
                SilkroadTheme.ApplyHudTextStyle(fLbl, true);
            }

            // 2 glowing circular buttons stacked above Basic Attack: Imbue (lower) + Berserk (upper)
            var imbBtn = CreateVividCircleButton(_staticHudRoot, "BtnImbue", string.Empty, 0.880f, 0.204f, 0.934f, 0.298f,
                "icons/sro_mastery_fire.png", OnImbueQuickClicked, true, 8, out _imbueBtnIcon, out _, true);
            _imbueBtnLabel = imbBtn.GetComponentInChildren<Text>();

            var zerkZone = CreateNormBox("BtnZERK_Zone", _staticHudRoot, 0.880f, 0.308f, 0.934f, 0.402f, Color.clear);
            var zerkGo = CreateNormBox("BtnZERK", zerkZone.transform, 0f, 0f, 1f, 1f, Color.white);
            _zerkBtnBg = zerkGo.GetComponent<Image>();
            _zerkBtnBg.sprite = SilkroadTheme.ZerkOrbEmptySprite;
            _zerkBtnBg.raycastTarget = true;
            var zAsp = zerkGo.AddComponent<AspectRatioFitter>(); zAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; zAsp.aspectRatio = 1f;
            var zBtn = zerkGo.AddComponent<Button>(); zBtn.targetGraphic = _zerkBtnBg;
            zBtn.onClick.AddListener(() => _world.ActivateZerk());
            _zerkBtnRing = CreateNormBox("Ring", zerkGo.transform, -0.02f, -0.02f, 1.02f, 1.02f, Color.white).GetComponent<Image>();
            _zerkBtnRing.sprite = SilkroadTheme.CircleRingGoldSprite ?? SilkroadTheme.ThinRingSprite;
            _vividGoldRimImgs.Add(_zerkBtnRing);
            _zerkBtnText = CreateNormText(zerkGo.transform, "0/5", 0.10f, 0.14f, 0.90f, 0.86f, 8, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 11);
            SilkroadTheme.ApplyHudTextStyle(_zerkBtnText, true);

            // Run #44 Fix 3 (41197.mp4): Target Assist button locks onto nearest hostile mob or PvP player within 30m
            CreateVividCircleButton(_staticHudRoot, "BtnTargetAssist", "TGT", 0.880f, 0.412f, 0.934f, 0.506f,
                "ui/sro_menu/menu_npc.png", () => _world.TargetNearestHostile(30f), true, 8, out _, out _, true);

            // Big circular crossed-swords Basic Attack button in bottom-right corner
            var atkBtn = CreateVividCircleButton(_staticHudRoot, "AttackButton", "ATK", 0.868f, 0.024f, 0.980f, 0.194f,
                "ui/sro_ui/v38_atk_swords.png", () => _world.AttackCurrentOrNearest(), true, 12, out _atkSwordIcon, out _, true);
            atkBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);

            // Run #39 Bug 3b: Default Quick-Buff bar elevated to Y 0.685..0.750 (never spawns in the middle of the screen!)
            _quickBuffBarRoot = CreateNormBox("QuickBuffBar", _staticHudRoot, 0.560f, 0.685f, 0.875f, 0.750f, Color.clear);
            _quickBuffBarRoot.GetComponent<Image>().raycastTarget = false;
            var qbHandle = CreateNormBox("DragHandle", _quickBuffBarRoot.transform, 0.0f, 0.12f, 0.072f, 0.88f, new Color(0.08f, 0.10f, 0.14f, 0.45f));
            _quickBuffDragHandle = qbHandle;
            qbHandle.GetComponent<Image>().sprite = SilkroadTheme.CrispCircleSprite;
            qbHandle.GetComponent<Image>().raycastTarget = true;
            var qbDrag = qbHandle.AddComponent<ModalWindowDragHandler>();
            qbDrag.WindowRt = _quickBuffBarRoot.GetComponent<RectTransform>();
            qbDrag.BoundsRt = _staticHudRoot;
            CreateNormText(qbHandle.transform, "⋮", 0f, 0f, 1f, 1f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 13);
            for (int q = 0; q < 5; q++)
            {
                int qIdx = q;
                float qx0 = 0.082f + q * 0.166f;
                var qb = CreateVividCircleButton(_quickBuffBarRoot.transform, $"QB_{q}", $"{q + 1}",
                    qx0, 0.04f, qx0 + 0.154f, 0.96f, null, () => OnQuickBuffClicked(qIdx), false, 7, out Image qIco, out _, true);
                _quickBuffBtnRoots[q] = qb.transform.parent != null ? qb.transform.parent.gameObject : qb.gameObject;
                _quickBuffIcons[q] = qIco;
                _quickBuffLabels[q] = qb.GetComponentInChildren<Text>();
            }
            var qbToggle = CreateNormBox("QuickBuffToggle", _quickBuffBarRoot.transform, 0.916f, 0.16f, 0.996f, 0.84f, new Color(0.06f, 0.08f, 0.12f, 0.52f));
            var qbTImg = qbToggle.GetComponent<Image>();
            qbTImg.sprite = SilkroadTheme.CrispCircleSprite;
            qbTImg.raycastTarget = true;
            _quickBuffToggleText = CreateNormText(qbToggle.transform, "»", 0f, 0f, 1f, 1f, 10, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 12);
            qbToggle.AddComponent<Button>().onClick.AddListener(ToggleQuickBuffCollapsed);

            // Modular Extension Hook: ActionBarHookRoot (plug extra circular action buttons cleanly above skill cluster!)
            ActionBarHookRoot = CreateNormBox("ActionBarHookRoot", _staticHudRoot, 0.560f, 0.420f, 0.875f, 0.486f, Color.clear).GetComponent<RectTransform>();
            ActionBarHookRoot.GetComponent<Image>().raycastTarget = false;

            // Subtle pulsing purple-crimson Berserk screen edge-glow vignette (active only when ZerkActive)
            _zerkEdgeImgs = new Image[4];
            _zerkEdgeImgs[0] = CreateNormBox("ZerkGlowT", _dynamicHudRoot, 0f, 0.94f, 1f, 1f, new Color(0.75f, 0.14f, 0.65f, 0f)).GetComponent<Image>();
            _zerkEdgeImgs[1] = CreateNormBox("ZerkGlowB", _dynamicHudRoot, 0f, 0f, 1f, 0.06f, new Color(0.75f, 0.14f, 0.65f, 0f)).GetComponent<Image>();
            _zerkEdgeImgs[2] = CreateNormBox("ZerkGlowL", _dynamicHudRoot, 0f, 0f, 0.04f, 1f, new Color(0.75f, 0.14f, 0.65f, 0f)).GetComponent<Image>();
            _zerkEdgeImgs[3] = CreateNormBox("ZerkGlowR", _dynamicHudRoot, 0.96f, 0f, 1f, 1f, new Color(0.75f, 0.14f, 0.65f, 0f)).GetComponent<Image>();

            // Ornate Silkroad Zone / Gate / Notice Entry Banner (uses real Media.pk2 com_notice_*!)
            _zoneBannerRoot = CreateNormBox("ZoneBanner", _dynamicHudRoot, 0.28f, 0.62f, 0.72f, 0.74f,
                SilkroadTheme.NoticeBgSprite != null ? Color.white : new Color(0.05f, 0.04f, 0.03f, 0.72f));
            var zbImg = _zoneBannerRoot.GetComponent<Image>();
            if (SilkroadTheme.NoticeBgSprite != null) { zbImg.sprite = SilkroadTheme.NoticeBgSprite; zbImg.type = Image.Type.Sliced; }
            _zoneBannerGroup = _zoneBannerRoot.AddComponent<CanvasGroup>();
            _zoneBannerGroup.alpha = 0f;
            CreateNormBox("BannerLineT", _zoneBannerRoot.transform, 0.08f, 0.90f, 0.92f, 0.95f, SilkroadTheme.GoldBright);
            CreateNormBox("BannerLineB", _zoneBannerRoot.transform, 0.08f, 0.05f, 0.92f, 0.10f, SilkroadTheme.GoldBright);
            _zoneBannerTitle = CreateNormText(_zoneBannerRoot.transform, "— JANGAN —", 0.05f, 0.42f, 0.95f, 0.88f, 20, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 12, 26);
            SilkroadTheme.ApplyHudTextStyle(_zoneBannerTitle, true);
            _zoneBannerSub = CreateNormText(_zoneBannerRoot.transform, "Jangan South Gate", 0.05f, 0.12f, 0.95f, 0.42f, 12, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Italic, 9, 15);
            SilkroadTheme.ApplyHudTextStyle(_zoneBannerSub, true);
            _zoneBannerRoot.SetActive(false);

            // Legacy EXP bar removed per Run #38 (EXP% now renders in bottom-left boxless status line)
            _expBarBgImg = null;

            BuildChatDrawer();
        }

        private void BuildSleepOverlay()
        {
            _sleepOverlay = CreateNormBox("SleepOverlay", _modalCanvasRoot, 0f, 0f, 1f, 1f, new Color(0f, 0f, 0f, 0.88f));
            _sleepOverlay.GetComponent<Image>().raycastTarget = true;
            var btn = _sleepOverlay.AddComponent<Button>();
            btn.onClick.AddListener(() => _sleepOverlay.SetActive(false));
            CreateNormText(_sleepOverlay.transform, "SLEEP MODE\nTap anywhere to wake\n(Auto-Hunt stays active)",
                0.20f, 0.35f, 0.80f, 0.65f, 22, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold, 14, 28);
            _sleepOverlay.SetActive(false);
        }

        private void BuildEnteringFadeOverlay()
        {
            // Parent directly to FULL-SCREEN root _canvas (OUTSIDE SafeArea!) so loading_jangan.jpg
            // stretches edge-to-edge with cinematic dark brush bars, gold ELSAIDY emblem & bottom progress bar!
            Transform rootParent = _canvas != null ? _canvas.transform : _modalCanvasRoot;
            var overlayRt = CreateSubCanvas("EnteringJanganOverlayCanvas", rootParent, 90, true);
            _enteringFadeOverlay = overlayRt.gameObject;
            var bg = _enteringFadeOverlay.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.045f, 0.03f, 1f);
            bg.raycastTarget = true;
            _enteringFadeGroup = _enteringFadeOverlay.AddComponent<CanvasGroup>();
            _enteringFadeGroup.alpha = 1f;

            var artGo = CreateNormBox("LoadingArt", _enteringFadeOverlay.transform, 0f, 0f, 1f, 1f, Color.clear);
            _enteringArtImg = artGo.GetComponent<Image>();
            _enteringArtImg.preserveAspect = false;
            _enteringArtImg.raycastTarget = false;
            var artAsp = artGo.AddComponent<AspectRatioFitter>();
            artAsp.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            artAsp.aspectRatio = 16f / 9f;

            var shade = CreateNormBox("LoadingShade", _enteringFadeOverlay.transform, 0f, 0f, 1f, 1f, new Color(0.05f, 0.035f, 0.02f, 0.24f));
            shade.GetComponent<Image>().raycastTarget = false;

            // Cinematic brush top & bottom letterbox bars (authentic Media.pk2 outer_blackbar_up/down)
            var topBarGo = CreateNormBox("TopBrushBar", _enteringFadeOverlay.transform, 0f, 0.85f, 1f, 1f, new Color(0.04f, 0.03f, 0.02f, 0.90f));
            _enteringTopBar = topBarGo.GetComponent<Image>();
            _enteringTopBar.raycastTarget = false;
            if (SilkroadTheme.OuterBlackbarUpSprite != null) { _enteringTopBar.sprite = SilkroadTheme.OuterBlackbarUpSprite; _enteringTopBar.color = Color.white; }

            // Opaque lower mask hides old Joymax/VDCNet2E copyright strip 100% cleanly on loading_jangan.jpg
            var maskBarGo = CreateNormBox("CopyrightMaskBar", _enteringFadeOverlay.transform, 0f, 0f, 1f, 0.165f, new Color(0.03f, 0.025f, 0.02f, 1.0f));
            maskBarGo.GetComponent<Image>().raycastTarget = false;

            // Run #39 Bug 2: NEVER use OuterBlackbarDownSprite (contains baked-in Joymax/VDC-Net2E copyright text!).
            // Load clean cropped v39_clean_bottom_bar.png asynchronously (zero copyright text!).
            var botBarGo = CreateNormBox("BotBrushBar", _enteringFadeOverlay.transform, 0f, 0f, 1f, 0.19f, new Color(0.03f, 0.025f, 0.02f, 1.0f));
            _enteringBotBar = botBarGo.GetComponent<Image>();
            _enteringBotBar.raycastTarget = false;

            var emblemGo = CreateNormBox("ElsaidyTitleEmblem", _enteringFadeOverlay.transform, 0.24f, 0.855f, 0.76f, 0.985f, Color.clear);
            _enteringEmblemImg = emblemGo.GetComponent<Image>();
            _enteringEmblemImg.preserveAspect = true;
            _enteringEmblemImg.raycastTarget = false;
            if (SilkroadTheme.ElsaidyTitleSprite != null)
            {
                _enteringEmblemImg.sprite = SilkroadTheme.ElsaidyTitleSprite;
                _enteringEmblemImg.color = Color.white;
            }

            _enteringSubText = CreateNormText(_enteringFadeOverlay.transform, "Now Loading...",
                0.15f, 0.092f, 0.85f, 0.155f, 13, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 10, 17);
            SilkroadTheme.ApplyHudTextStyle(_enteringSubText, true);

            (_enteringBarFill, _) = CreateNormBar(_enteringFadeOverlay.transform, SilkroadTheme.GoldMain, string.Empty, 0.15f, 0.042f, 0.85f, 0.086f);
            _enteringBarBgImg = _enteringBarFill != null && _enteringBarFill.transform.parent != null
                ? _enteringBarFill.transform.parent.GetComponent<Image>()
                : null;
            SetBarFill(_enteringBarFill, 0.08f);
            _enteringFadeOverlay.SetActive(false);
        }

        private void BeginEnteringFade()
        {
            if (_enteringFadeOverlay == null || _enteringFadeGroup == null) return;
            _enteringFadeOverlay.SetActive(true);
            _enteringFadeGroup.alpha = 1f;
            _enteringFadeAlpha = 1f;
            _enteringFadeHold = 6.0f;
            _enteringFakeProgress = 0.08f;
            SetBarFill(_enteringBarFill, 0.08f);
            _waitingForCenterChunk = true;
            if (_enteringSubText != null)
            {
                string zid = _world != null ? (_world.ZoneId ?? string.Empty) : string.Empty;
                string zDisp = zid.IndexOf("donwhang", StringComparison.OrdinalIgnoreCase) >= 0 ? "Donwhang"
                    : zid.IndexOf("jangan", StringComparison.OrdinalIgnoreCase) >= 0 ? "Jangan"
                    : !string.IsNullOrEmpty(zid) ? GameCatalogs.GetZoneDisplayName(zid) : "Jangan";
                _enteringSubText.text = $"Now Loading...  {zDisp}";
            }
            LoadEnteringArtAsync();
            _enteringFadingOut = false;
        }

        private void HandleCenterChunkReady()
        {
            if (_waitingForCenterChunk && (_world == null || _world.SelfHeroReady))
            {
                _waitingForCenterChunk = false;
                _enteringFadingOut = true;
            }
        }

        private void HandleCameraModeChanged(CameraMode _)
        {
            if (_camModeText == null || _controls == null) return;
            string lbl = _controls.GetCameraModeLabel();
            if (lbl != _lastCamLabel)
            {
                _lastCamLabel = lbl;
                _camModeText.text = lbl;
            }
        }

        private void BuildLoadingOverlay()
        {
            _loadingOverlay = CreateOrnatePanel("LoadingOverlay", _modalCanvasRoot, 0.30f, 0.24f, 0.70f, 0.33f, false);
            _loadingText = CreateNormText(_loadingOverlay.transform, "Loading Jangan...", 0.06f, 0.48f, 0.94f, 0.88f,
                13, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 17);
            SilkroadTheme.ApplyHudTextStyle(_loadingText, false);
            (_loadingFill, _) = CreateNormBar(_loadingOverlay.transform, SilkroadTheme.GoldMain, string.Empty, 0.07f, 0.16f, 0.93f, 0.40f);
            SetBarFill(_loadingFill, 0f);
            _loadingOverlay.SetActive(false);
        }

        private void BuildErrorOverlay()
        {
            _errorOverlay = CreateOrnatePanel("ErrorOverlay", _modalCanvasRoot, 0.16f, 0.74f, 0.84f, 0.97f, true);
            _errorOverlay.GetComponent<Image>().color = new Color(1f, 0.72f, 0.72f, 1f);
            _errorOverlayText = CreateNormText(_errorOverlay.transform, string.Empty, 0.04f, 0.28f, 0.96f, 0.92f,
                13, new Color(1f, 0.88f, 0.85f), TextAnchor.UpperLeft, FontStyle.Normal, 9, 16);
            _errorOverlayText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _errorOverlayText.verticalOverflow = VerticalWrapMode.Truncate;
            CreateThemedButton(_errorOverlay.transform, "DISMISS", 0.38f, 0.06f, 0.62f, 0.24f,
                SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _).onClick.AddListener(() => _errorOverlay.SetActive(false));
            _errorOverlay.SetActive(false);
        }

        private void BuildNameplateAndDamagePools()
        {
            for (int i = 0; i < MaxNameplates; i++)
            {
                var root = new GameObject($"NP_{i}");
                root.transform.SetParent(_worldUiLayer, false);
                var rt = root.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(196f, 52f);
                var lbl = CreateNormText(root.transform, string.Empty, 0f, 0.28f, 1f, 1f, 12, Color.white, TextAnchor.LowerCenter, FontStyle.Bold, 8, 14);
                lbl.supportRichText = true;
                lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
                lbl.verticalOverflow = VerticalWrapMode.Overflow;
                SilkroadTheme.ApplyHudTextStyle(lbl, true);
                var hpBg = CreateNormBox("HpBg", root.transform, 0.20f, 0.06f, 0.80f, 0.24f, Color.white);
                var hpBgImg = hpBg.GetComponent<Image>(); hpBgImg.sprite = SilkroadTheme.GlossyBarTrackSprite; hpBgImg.type = Image.Type.Sliced;
                var hpFill = CreateNormBox("Fill", hpBg.transform, 0.02f, 0.12f, 0.98f, 0.88f, SilkroadTheme.CrimsonHp).GetComponent<Image>();
                hpFill.sprite = SilkroadTheme.GlossyBarSprite; hpFill.type = Image.Type.Sliced;
                root.SetActive(false);
                _nameplates.Add(new NameplateEntry { Root = root, Rt = rt, Label = lbl, HpBg = hpBg, HpFill = hpFill });
            }
            for (int i = 0; i < MaxFloatingDmgs; i++)
            {
                var go = new GameObject($"Dmg_{i}");
                go.transform.SetParent(_worldUiLayer, false);
                var rt = go.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(120f, 34f);
                var txt = go.AddComponent<Text>();
                txt.font = _font; txt.fontSize = 22; txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleCenter; txt.raycastTarget = false;
                SilkroadTheme.ApplyHudTextStyle(txt, true);
                go.SetActive(false);
                _floatingDmgs.Add(new FloatingDmgEntry { Label = txt, Rt = rt });
            }
            // Clickable Overhead vSRO Stall Signboards (on _staticHudRoot so taps open Stall Browse!)
            for (int i = 0; i < MaxStallSigns; i++)
            {
                int slotIdx = i;
                var go = new GameObject($"StallSign_{i}");
                go.transform.SetParent(_staticHudRoot, false);
                var rt = go.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(168f, 30f);
                var bg = go.AddComponent<Image>();
                bg.sprite = SilkroadTheme.StallBannerSprite != null ? SilkroadTheme.StallBannerSprite : SilkroadTheme.OrnateHeaderSprite;
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
                bg.raycastTarget = true;
                var btn = go.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.onClick.AddListener(() =>
                {
                    if (slotIdx < _stallSigns.Count && _stallSigns[slotIdx].OwnerId != 0)
                    {
                        int oid = _stallSigns[slotIdx].OwnerId;
                        if (_world != null && oid == _world.SelfEntityId && _world.OwnStall != null)
                        {
                            CloseOtherModals(_stallModal);
                            _stallTab = "own";
                            _stallModal.SetActive(true);
                            _stallModal.transform.SetAsLastSibling();
                            RefreshStallModal();
                        }
                        else
                            _ws?.SendStallEnter(oid);
                    }
                });
                var ico = CreateNormBox("Icon", go.transform, 0.03f, 0.14f, 0.17f, 0.86f, Color.white).GetComponent<Image>();
                ico.sprite = SilkroadTheme.StallTitleIconSprite;
                ico.preserveAspect = true;
                ico.raycastTarget = false;
                var lbl = CreateNormText(go.transform, string.Empty, 0.18f, 0.10f, 0.96f, 0.90f, 10, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 12);
                SilkroadTheme.ApplyPcTextCrisp(lbl, true);
                go.SetActive(false);
                _stallSigns.Add(new StallSignEntry { Root = go, Rt = rt, Bg = bg, Icon = ico, Label = lbl, OwnerId = 0 });
            }
        }

        private void BuildActionsPanel()
        {
            if (_actionsPanel != null) return;
            _actionsPanel = CreateOrnatePanel("ActionsPanel", _staticHudRoot, 0.61f, 0.36f, 0.78f, 0.52f, true);
            CreateOrnateHeader(_actionsPanel.transform, "ACTIONS", 0.03f, 0.79f, 0.97f, 0.96f);
            CreateThemedButton(_actionsPanel.transform, "X", 0.80f, 0.80f, 0.95f, 0.95f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 9)
                .onClick.AddListener(() => _actionsPanel.SetActive(false));
            (string lbl, string key)[] acts =
            {
                ("SIT / STAND", "sit"),
                ("GREET", "greet"),
                ("BOW", "bow"),
                ("LAUGH", "laugh"),
                ("JOY", "joy"),
                ("ANGRY", "angry"),
                ("SAD", "sad"),
                ("RUSH", "rush"),
            };
            for (int i = 0; i < acts.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float x0 = 0.04f + col * 0.47f;
                float y1 = 0.75f - row * 0.18f;
                string k = acts[i].key;
                CreateThemedButton(_actionsPanel.transform, acts[i].lbl, x0, y1 - 0.155f, x0 + 0.45f, y1,
                    k == "sit" ? SilkroadTheme.GoldButtonSprite : SilkroadTheme.DarkButtonSprite,
                    SilkroadTheme.IvoryText, out _, 8)
                    .onClick.AddListener(() =>
                    {
                        if (k == "sit") _world?.ToggleSit();
                        else _world?.PlayEmote(k);
                    });
            }
            _actionsPanel.SetActive(false);
        }

        private void ToggleActionsPanel()
        {
            if (_actionsPanel == null) BuildActionsPanel();
            if (_actionsPanel != null) _actionsPanel.SetActive(!_actionsPanel.activeSelf);
        }

        private void BuildChatDrawer()
        {
            _chatDrawer = CreateOrnatePanel("ChatDrawer", _modalCanvasRoot, 0.04f, 0.18f, 0.44f, 0.64f, true);
            CreateThemedButton(_chatDrawer.transform, "WORLD", 0.03f, 0.87f, 0.31f, 0.965f, SilkroadTheme.TabActiveSprite, SilkroadTheme.GoldBright, out _, 12)
                .onClick.AddListener(() => { _chatActiveTab = "world"; _chatChannel = "global"; RefreshChatViews(); });
            CreateThemedButton(_chatDrawer.transform, "WHISPER", 0.33f, 0.87f, 0.61f, 0.965f, SilkroadTheme.TabIdleSprite, SilkroadTheme.IvoryText, out _, 12)
                .onClick.AddListener(() => { _chatActiveTab = "whisper"; RefreshChatViews(); });
            CreateThemedButton(_chatDrawer.transform, "SYSTEM", 0.63f, 0.87f, 0.86f, 0.965f, SilkroadTheme.TabIdleSprite, SilkroadTheme.IvoryText, out _, 12)
                .onClick.AddListener(() => { _chatActiveTab = "system"; RefreshChatViews(); });
            CreateThemedButton(_chatDrawer.transform, "X", 0.88f, 0.87f, 0.97f, 0.965f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 12)
                .onClick.AddListener(() => _chatDrawer.SetActive(false));

            var logBg = CreateOrnateSlot("Log", _chatDrawer.transform, 0.03f, 0.24f, 0.97f, 0.84f, false);
            _chatDrawerLog = CreateNormText(logBg.transform, string.Empty, 0.03f, 0.04f, 0.97f, 0.96f,
                12, SilkroadTheme.IvoryText, TextAnchor.LowerLeft, FontStyle.Normal, 9, 14);
            _chatDrawerLog.supportRichText = true;
            _chatDrawerLog.horizontalOverflow = HorizontalWrapMode.Wrap;
            _chatDrawerLog.verticalOverflow = VerticalWrapMode.Truncate;
            SilkroadTheme.ApplyHudTextStyle(_chatDrawerLog, false);

            _whisperToInput = CreateNormInputField(_chatDrawer.transform, "To", false, 0.03f, 0.04f, 0.25f, 0.20f);
            _chatInput = CreateNormInputField(_chatDrawer.transform, "Message...", false, 0.27f, 0.04f, 0.78f, 0.20f);
            CreateThemedButton(_chatDrawer.transform, "SEND", 0.80f, 0.04f, 0.97f, 0.20f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 12)
                .onClick.AddListener(OnSendChatClicked);
            _chatDrawer.SetActive(false);
        }

        #endregion

        #region Hotbar Persistence & Actions

        private void LoadHotbarPrefs()
        {
            _activeHotbarPage = Mathf.Clamp(PlayerPrefs.GetInt("elsaidy_hb_page", 0), 0, 3);
            for (int p = 0; p < 4; p++)
            {
                for (int s = 0; s < 8; s++)
                    _hotbarSlots[p, s] = PlayerPrefs.GetString($"elsaidy_hb_{p}_{s}", string.Empty);
            }
            // Keep F1 empty if never saved so AutoPopulateHotbarIfEmpty() fills slots 1-8 with the player's REAL learned skills & buffs!
        }

        private void AssignSkillToActiveSlot(int slotIdx, string groupId, string displayName = null)
        {
            if (slotIdx < 0 || slotIdx >= 8) return;
            _hotbarSlots[_activeHotbarPage, slotIdx] = groupId ?? string.Empty;
            PlayerPrefs.SetString($"elsaidy_hb_{_activeHotbarPage}_{slotIdx}", _hotbarSlots[_activeHotbarPage, slotIdx]);
            PlayerPrefs.Save();
            RefreshHotbarVisuals();
            string label = !string.IsNullOrEmpty(displayName)
                ? displayName
                : ResolveSkillDisplayName(groupId);
            ShowToast($"Assigned {label} to F{_activeHotbarPage + 1} Slot {slotIdx + 1}");
        }

        private void OnHotbarSlotClicked(int slotIdx)
        {
            string grp = _hotbarSlots[_activeHotbarPage, slotIdx];
            if (!string.IsNullOrEmpty(grp))
                _world.CastSkillGroup(grp);
            else
                ToggleSkillModal();
        }

        private void SwapHotbarSlots(int fromSlot, int toSlot)
        {
            if (fromSlot < 0 || fromSlot >= 8 || toSlot < 0 || toSlot >= 8 || fromSlot == toSlot) return;
            string tmp = _hotbarSlots[_activeHotbarPage, toSlot];
            _hotbarSlots[_activeHotbarPage, toSlot] = _hotbarSlots[_activeHotbarPage, fromSlot];
            _hotbarSlots[_activeHotbarPage, fromSlot] = tmp;
            PlayerPrefs.SetString($"elsaidy_hb_{_activeHotbarPage}_{fromSlot}", _hotbarSlots[_activeHotbarPage, fromSlot]);
            PlayerPrefs.SetString($"elsaidy_hb_{_activeHotbarPage}_{toSlot}", _hotbarSlots[_activeHotbarPage, toSlot]);
            PlayerPrefs.Save();
            RefreshHotbarVisuals();
            ShowToast($"Swapped Slot {fromSlot + 1} ↔ Slot {toSlot + 1}");
        }

        private void ToggleQuickBuffCollapsed()
        {
            _quickBuffCollapsed = !_quickBuffCollapsed;
            if (_quickBuffDragHandle != null) _quickBuffDragHandle.SetActive(!_quickBuffCollapsed);
            for (int q = 0; q < 5; q++)
                if (_quickBuffBtnRoots[q] != null) _quickBuffBtnRoots[q].SetActive(!_quickBuffCollapsed);
            if (_quickBuffToggleText != null) _quickBuffToggleText.text = _quickBuffCollapsed ? "«" : "»";
        }

        private void RefreshHotbarVisuals()
        {
            for (int p = 0; p < 4; p++)
            {
                bool active = p == _activeHotbarPage;
                if (_pageTabBgs[p] != null)
                    _pageTabBgs[p].color = new Color(1f, 1f, 1f, active ? 0.86f : 0.55f);
                if (_pageRimImgs[p] != null)
                {
                    _pageRimImgs[p].sprite = active
                        ? (SilkroadTheme.CircleRingGoldSprite ?? SilkroadTheme.ThinRingSprite)
                        : (SilkroadTheme.CircleRingSprite ?? SilkroadTheme.ThinRingSprite);
                    _pageRimImgs[p].color = active ? Color.white : new Color(0.86f, 0.90f, 0.96f, 0.58f);
                }
            }
            for (int s = 0; s < 8; s++)
            {
                string grp = _hotbarSlots[_activeHotbarPage, s];
                if (_skillSlotLabels[s] != null)
                {
                    _skillSlotLabels[s].gameObject.SetActive(true);
                    _skillSlotLabels[s].text = $"{s + 1}";
                }
                if (_skillSlotIcons[s] != null)
                {
                    string iconPath = ResolveSkillIconPath(grp);
                    if (string.IsNullOrEmpty(iconPath))
                    {
                        _skillSlotIcons[s].sprite = null;
                        _skillSlotIcons[s].color = Color.clear;
                    }
                    else
                    {
                        ApplyIconAsync(_skillSlotIcons[s], iconPath, _skillSlotLabels[s], true);
                    }
                }
            }
            RefreshImbueAndQuickBuffBar();
        }

        private void RefreshImbueAndQuickBuffBar()
        {
            if (_world == null) return;
            // Pick strongest learned elemental imbue (Fire / Lightning / Cold)
            string[] imbueCandidates = { "fire_imbue", "ch_fire_imbue", "lightning_imbue", "ch_lightning_imbue", "cold_imbue", "ch_cold_imbue" };
            _imbueGroupId = null;
            for (int i = 0; i < imbueCandidates.Length; i++)
            {
                if (_world.GetLearnedSkillLevel(imbueCandidates[i]) > 0) { _imbueGroupId = imbueCandidates[i]; break; }
            }
            if (string.IsNullOrEmpty(_imbueGroupId) && _world.KnownSkills != null)
            {
                foreach (string sk in _world.KnownSkills)
                {
                    if (string.IsNullOrEmpty(sk)) continue;
                    string low = sk.ToLowerInvariant();
                    if (low.Contains("imbue") || low.Contains("ganggip") || low.Contains("fire_hand") || low.Contains("force_hand"))
                    {
                        int u = sk.LastIndexOf('_');
                        _imbueGroupId = (u > 0 && int.TryParse(sk.Substring(u + 1), out _)) ? sk.Substring(0, u) : sk;
                        break;
                    }
                }
            }
            if (_imbueBtnIcon != null)
            {
                string ip = !string.IsNullOrEmpty(_imbueGroupId) ? ResolveSkillIconPath(_imbueGroupId) : "icons/sro_mastery_fire.png";
                if (!string.IsNullOrEmpty(ip)) ApplyIconAsync(_imbueBtnIcon, ip, _imbueBtnLabel, true);
            }

            // Fill 5-slot draggable Quick-Buff bar with top learned buff skills (fallback: F1 slots 4..7)
            var picks = new List<string>();
            if (_world.KnownSkills != null)
            {
                foreach (string sk in _world.KnownSkills)
                {
                    if (string.IsNullOrEmpty(sk)) continue;
                    string low = sk.ToLowerInvariant();
                    if (low.Contains("speed") || low.Contains("walk") || low.Contains("shield") || low.Contains("body") || low.Contains("force") || low.Contains("wall") || low.Contains("buff"))
                    {
                        int u = sk.LastIndexOf('_');
                        string grp = (u > 0 && int.TryParse(sk.Substring(u + 1), out _)) ? sk.Substring(0, u) : sk;
                        if (!picks.Contains(grp)) picks.Add(grp);
                        if (picks.Count >= 5) break;
                    }
                }
            }
            for (int q = 0; q < 5; q++)
            {
                string g = q < picks.Count ? picks[q] : _hotbarSlots[0, Mathf.Min(7, 3 + q)];
                _quickBuffGroups[q] = g;
                if (_quickBuffIcons[q] == null) continue;
                string ip = ResolveSkillIconPath(g);
                if (!string.IsNullOrEmpty(ip)) ApplyIconAsync(_quickBuffIcons[q], ip, _quickBuffLabels[q], true);
                else { _quickBuffIcons[q].sprite = null; _quickBuffIcons[q].color = Color.clear; }
            }
        }

        private void OnImbueQuickClicked()
        {
            if (_world == null) return;
            if (!string.IsNullOrEmpty(_imbueGroupId))
                _world.CastSkillGroup(_imbueGroupId);
            else
                ShowToast("Learn Fire/Lightning/Cold imbue in SKILLS");
        }

        private void OnQuickBuffClicked(int idx)
        {
            if (_world == null || idx < 0 || idx >= 5) return;
            string grp = _quickBuffGroups[idx];
            if (!string.IsNullOrEmpty(grp)) _world.CastSkillGroup(grp);
            else ShowToast("Assign buffs in SKILLS (S)");
        }

        private void UpdateSkillCooldownTexts()
        {
            if (_world == null) return;
            for (int s = 0; s < 8; s++)
            {
                if (_skillSlotCds[s] == null) continue;
                string grp = _hotbarSlots[_activeHotbarPage, s];
                float rem = 0f;
                if (!string.IsNullOrEmpty(grp) && _world.SkillCooldowns.TryGetValue(grp, out float r) && r > 0.05f)
                    rem = r;
                float tenths = rem > 0.05f ? Mathf.Round(rem * 10f) : 0f;
                if (Mathf.Abs(tenths - _lastSlotCdTenths[s]) >= 0.5f)
                {
                    _lastSlotCdTenths[s] = tenths;
                    _skillSlotCds[s].text = rem >= 10f ? $"{Mathf.CeilToInt(rem)}" : (rem > 0.05f ? $"{rem:0.0}" : string.Empty);
                }
            }
            if (_hpPotCdText != null)
            {
                float hc = _world.HpPotCooldownRemaining;
                _hpPotCdText.text = hc > 0.05f ? $"{hc:0.0}" : string.Empty;
            }
            if (_mpPotCdText != null)
            {
                float mc = _world.MpPotCooldownRemaining;
                _mpPotCdText.text = mc > 0.05f ? $"{mc:0.0}" : string.Empty;
            }
        }

        #endregion

        #region Login / Char / HUD Refresh

        private void HandlePasswordEndEdit(string _)
        {
            if (_registerMode || _loginPanel == null || !_loginPanel.activeSelf) return;
            if (string.IsNullOrEmpty(_userInput.text) || string.IsNullOrEmpty(_passInput.text)) return;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter) || !Application.isEditor)
                OnSubmitAuthClicked();
        }

        private void ToggleAuthMode() { _registerMode = !_registerMode; ApplyLoginModeLayout(); SetLoginStatus(string.Empty); }

        private void OnSubmitAuthClicked()
        {
            string u = _userInput.text?.Trim(); string pw = _passInput.text;
            if (string.IsNullOrEmpty(u) || string.IsNullOrEmpty(pw)) { SetLoginStatus("Enter User ID and Password."); return; }
            if (_registerMode)
            {
                string em = _emailInput.text?.Trim(); string ans = _answerInput.text?.Trim();
                if (string.IsNullOrEmpty(em) || string.IsNullOrEmpty(ans)) { SetLoginStatus("Enter Email and Security Answer."); return; }
                SetLoginStatus("Registering...");
                SetLoginButtonsInteractable(false);
                _api.Register(u, pw, em, _defaultQuestionId, ans, (ok, _, err) =>
                {
                    if (!ok) { SetLoginButtonsInteractable(true); SetLoginStatus(err ?? "Registration failed."); return; }
                    _registerMode = false; ApplyLoginModeLayout(); DoLogin(u, pw);
                });
            }
            else DoLogin(u, pw);
        }

        private void DoLogin(string u, string pw)
        {
            SetLoginStatus("Signing in...");
            SetLoginButtonsInteractable(false);
            _api.Login(u, pw, _rememberToggle.isOn, (ok, _, err) =>
            {
                SetLoginButtonsInteractable(true);
                if (!ok) { SetLoginStatus(err ?? "Login failed."); return; }
                SetLoginStatus(string.Empty); ProceedAfterAuth();
            });
        }

        private void OnResumeSessionClicked()
        {
            SetLoginStatus("Resuming session...");
            SetLoginButtonsInteractable(false);
            _api.RefreshSession(null, (ok, _, err) =>
            {
                SetLoginButtonsInteractable(true);
                if (!ok) { SetLoginStatus(err ?? "Session expired."); UpdateResumeButtonVisibility(); return; }
                SetLoginStatus(string.Empty); ProceedAfterAuth();
            });
        }

        private void ProceedAfterAuth()
        {
            // Smart Base + Delta Patcher: skips 350 MB base pack if v2/v3/v4/v5 already installed, pulls ONLY tiny delta patches!
            bool needInstall = _cache != null && (!_cache.HasAnyBasePackInstalled() || !_cache.HasStamp(JanganWorldLoader.LatestDeltaStampName) || !_cache.HasStamp(ResInfoSkinLoader.LoginV48StampName));
            if (_janganLoader != null && needInstall)
                StartFirstLaunchPatcher();
            else { ShowScreen(ScreenMode.CharSelect); LoadCharacters(); }
        }

        private async void StartFirstLaunchPatcher()
        {
            if (_patcherRunning) return;
            _patcherRunning = true; _patcherCancelled = false;
            ShowScreen(ScreenMode.Patcher);
            try
            {
                await _janganLoader.RunFirstLaunchPatcherAsync((pct, label) =>
                {
                    if (_patcherFill != null) SetBarFill(_patcherFill, pct);
                    if (_patcherStatusText != null) _patcherStatusText.text = label;
                }, () => _patcherCancelled);
            }
            catch (Exception ex) { Debug.LogWarning($"[RuntimeUI] Patcher warning: {ex.Message}"); }
            finally { _patcherRunning = false; }
            if (!_patcherCancelled)
            {
                SilkroadTheme.LoadMediaPk2SpritesAsync(_cache, ApplyMediaPk2Skins, true);
                _ = GameCatalogs.EnsureItemTooltipCatalogLoadedAsync(_cache);
                _ = GameCatalogs.EnsureSkillNamesCatalogLoadedAsync(_cache);
                _ = GameCatalogs.EnsureQuestPreviewCatalogLoadedAsync(_cache);
                _ = _world?.Vfx?.EnsureVfxManifestLoadedAsync(true);
                ShowScreen(ScreenMode.CharSelect);
                LoadCharacters();
            }
        }

        private string[] GetStylesForSelection()
        {
            if (_ccRace == "chinese")
                return _ccGender == "male"
                    ? new[] { "chinaman_warrior", "chinaman_fighter", "chinaman_bogy", "chinaman_adventurer" }
                    : new[] { "chinawoman_warrior", "chinawoman_fighter", "chinawoman_adventurer", "chinawoman_kisaeng" };
            return _ccGender == "male"
                ? new[] { "europeman_knight", "europeman_warrior", "europeman_gladiator", "europeman_adventurer" }
                : new[] { "europewoman_knight", "europewoman_amazoness", "europewoman_gladiator", "europewoman_adventurer" };
        }

        private static string GetPortraitPath(string race, string gender)
        {
            string r = string.Equals(race, "european", StringComparison.OrdinalIgnoreCase) ? "eu" : "ch";
            string g = string.Equals(gender, "female", StringComparison.OrdinalIgnoreCase) ? "woman" : "man";
            return $"icons/char_{r}_{g}1.png";
        }

        private static string FormatHumanStyleName(string style)
        {
            if (string.IsNullOrEmpty(style)) return "Traveler";
            string s = style.Replace("_", " ");
            s = s.Replace("chinaman ", "Chinese ").Replace("chinawoman ", "Chinese ")
                 .Replace("europeman ", "European ").Replace("europewoman ", "European ");
            var parts = s.Split(' ');
            for (int i = 0; i < parts.Length; i++)
                if (parts[i].Length > 0)
                    parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
            return string.Join(" ", parts);
        }

        private static string FormatHumanWeaponName(string w)
        {
            if (string.IsNullOrEmpty(w)) return "Sword";
            return w.Replace("eu_", "").Replace("tsword", "2H Sword").Replace("glavie", "Glaive")
                    .Replace("tstaff", "2H Staff").Replace("darkstaff", "Dark Staff").Replace("crossbow", "Crossbow")
                    .Replace("sword", "Sword").Replace("blade", "Blade").Replace("spear", "Spear")
                    .Replace("bow", "Bow").Replace("axe", "Axe").Replace("dagger", "Dagger")
                    .Replace("staff", "Staff").Replace("harp", "Harp");
        }

        private void ShowAnnouncement(string richMsg, float durationSec = 5.0f)
        {
            if (_announceRoot == null || _announceText == null || string.IsNullOrEmpty(richMsg)) return;
            _announceText.text = richMsg;
            _announceTimer = durationSec;
            _announceRoot.SetActive(true);
        }

        private void HandleAlchemyAnnouncement(bool success, string text)
        {
            if (success && !string.IsNullOrEmpty(text))
                ShowAnnouncement($"<color=#FFD770>★ {text}</color>", 4.5f);
        }

        private Button CreateVividCircleButton(Transform parent, string name, string label,
            float minX, float minY, float maxX, float maxY, string iconRelPath, Action onClick, bool goldRim, int fontSize,
            out Image iconImg, out Image rimImg, bool circularMask = true)
        {
            var zone = CreateNormBox(name + "_Zone", parent, minX, minY, maxX, maxY, Color.clear);
            var go = CreateNormBox(name, zone.transform, 0f, 0f, 1f, 1f, Color.white);
            var disc = go.GetComponent<Image>();
            disc.sprite = SilkroadTheme.CircleDiscSprite ?? SilkroadTheme.OrnateCirclePlateSprite;
            disc.raycastTarget = true;
            _vividDiscImgs.Add(disc);
            var asp = go.AddComponent<AspectRatioFitter>(); asp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; asp.aspectRatio = 1f;
            var btn = go.AddComponent<Button>(); btn.targetGraphic = disc;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            Text lbl = CreateNormText(go.transform, label, 0.10f, 0.12f, 0.90f, 0.88f, fontSize,
                goldRim ? SilkroadTheme.GoldBright : Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, 6, fontSize + 4);
            SilkroadTheme.ApplyHudTextStyle(lbl, true);

            iconImg = CreateNormBox("Icon", go.transform, 0.06f, 0.06f, 0.94f, 0.94f, Color.clear).GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            if (!string.IsNullOrEmpty(iconRelPath)) ApplyIconAsync(iconImg, iconRelPath, lbl, circularMask);

            // Crisp thin silver or gold rim ON TOP (raycastTarget = false)
            rimImg = CreateNormBox("Rim", go.transform, 0f, 0f, 1f, 1f, Color.white).GetComponent<Image>();
            rimImg.sprite = goldRim
                ? (SilkroadTheme.CircleRingGoldSprite ?? SilkroadTheme.ThinRingSprite)
                : (SilkroadTheme.CircleRingSprite ?? SilkroadTheme.ThinRingSprite);
            rimImg.raycastTarget = false;
            if (goldRim) _vividGoldRimImgs.Add(rimImg); else _vividRimImgs.Add(rimImg);
            return btn;
        }

        private void CreateEdgeCircleButton(string name, string fallback, float x0, float y0, float x1, float y1,
            Func<Sprite> getter, string relPath, Action onClick)
        {
            var zone = CreateNormBox(name + "_Zone", _staticHudRoot, x0, y0, x1, y1, Color.clear);
            var go = CreateNormBox(name, zone.transform, 0f, 0f, 1f, 1f, Color.white);
            var bg = go.GetComponent<Image>();
            bg.sprite = SilkroadTheme.CircleRingBtnSprite ?? SilkroadTheme.OrnateCirclePlateSprite;
            bg.raycastTarget = true;
            _edgeCircleBtnBgs.Add(bg);
            var asp = go.AddComponent<AspectRatioFitter>(); asp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; asp.aspectRatio = 1f;
            var btn = go.AddComponent<Button>(); btn.targetGraphic = bg;
            btn.onClick.AddListener(() => onClick?.Invoke());
            var lbl = CreateNormText(go.transform, fallback, 0.14f, 0.14f, 0.86f, 0.86f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 14);
            var ico = CreateNormBox("Icon", go.transform, 0.16f, 0.16f, 0.84f, 0.84f, Color.clear).GetComponent<Image>();
            ico.preserveAspect = true; ico.raycastTarget = false;
            var sp = getter?.Invoke();
            if (sp != null) { ico.sprite = sp; ico.color = Color.white; lbl.gameObject.SetActive(false); }
            else
            {
                _edgeIconUpdaters.Add((ico, getter));
                if (!string.IsNullOrEmpty(relPath)) ApplyIconAsync(ico, relPath, lbl);
            }
        }

        private Button CreateEdgeSquareUtility(Transform parent, string name, string fallback, float x0, float y0, float x1, float y1, string iconPath, Action onClick)
        {
            var go = CreateNormBox(name, parent, x0, y0, x1, y1, Color.white);
            var img = go.GetComponent<Image>();
            img.sprite = SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.OrnateSlotSprite;
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;
            var btn = go.AddComponent<Button>(); btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            var ring = CreateNormBox("Ring", go.transform, 0f, 0f, 1f, 1f, Color.clear).GetComponent<Image>();
            ring.raycastTarget = false;
            var lbl = CreateNormText(go.transform, fallback, 0.06f, 0.06f, 0.94f, 0.94f, 8, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 10);
            if (!string.IsNullOrEmpty(iconPath))
            {
                var ico = CreateNormBox("Icon", go.transform, 0.12f, 0.12f, 0.88f, 0.88f, Color.clear).GetComponent<Image>();
                ico.preserveAspect = true; ico.raycastTarget = false;
                ApplyIconAsync(ico, iconPath, lbl);
            }
            return btn;
        }

        private Button CreateSquareActionIcon(Transform parent, string name, string fallback, float x0, float y0, float x1, float y1, string iconPath, Action onClick)
        {
            var go = CreateOrnateSlot(name, parent, x0, y0, x1, y1, false);
            go.GetComponent<Image>().raycastTarget = true;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            var lbl = CreateNormText(go.transform, fallback, 0.10f, 0.10f, 0.90f, 0.90f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 13);
            SilkroadTheme.ApplyHudTextStyle(lbl, true);
            if (!string.IsNullOrEmpty(iconPath))
            {
                var ico = CreateNormBox("Icon", go.transform, 0.10f, 0.10f, 0.90f, 0.90f, Color.clear).GetComponent<Image>();
                ico.preserveAspect = true;
                ApplyIconAsync(ico, iconPath, lbl);
            }
            return btn;
        }

        private void ShowZoneBanner(string title, string subtitle)
        {
            if (_zoneBannerRoot == null || _zoneBannerGroup == null) return;
            if (_zoneBannerTitle != null) _zoneBannerTitle.text = $"— {title.ToUpperInvariant()} —";
            if (_zoneBannerSub != null) _zoneBannerSub.text = subtitle ?? string.Empty;
            _zoneBannerTimer = 2.5f;
            _zoneBannerGroup.alpha = 0f;
            _zoneBannerRoot.SetActive(true);
        }

        private void UpdateZoneBannerAndZerkAura(float dt)
        {
            if (_zoneBannerTimer > 0f && _zoneBannerRoot != null && _zoneBannerGroup != null)
            {
                _zoneBannerTimer -= dt;
                float a;
                if (_zoneBannerTimer > 2.0f) a = (2.5f - _zoneBannerTimer) / 0.5f;
                else if (_zoneBannerTimer < 0.7f) a = Mathf.Clamp01(_zoneBannerTimer / 0.7f);
                else a = 1f;
                _zoneBannerGroup.alpha = a;
                if (_zoneBannerTimer <= 0f) _zoneBannerRoot.SetActive(false);
            }
            if (_zerkEdgeImgs != null)
            {
                float targetA = (_world != null && _world.ZerkActive)
                    ? 0.22f + Mathf.Sin(Time.unscaledTime * 5.2f) * 0.10f
                    : 0f;
                for (int i = 0; i < _zerkEdgeImgs.Length; i++)
                {
                    if (_zerkEdgeImgs[i] == null) continue;
                    var c = _zerkEdgeImgs[i].color;
                    c.a = targetA;
                    _zerkEdgeImgs[i].color = c;
                }
            }
        }

        private void ApplyMediaPk2Skins()
        {
            if (_playerFrameBg != null && SilkroadTheme.MediaPlayerFrameSprite != null)
            {
                _playerFrameBg.sprite = SilkroadTheme.MediaPlayerFrameSprite;
                _playerFrameBg.type = Image.Type.Simple;
                _playerFrameBg.preserveAspect = false;
            }
            if (_targetFrameBg != null && SilkroadTheme.MediaTargetFrameSprite != null)
            {
                _targetFrameBg.sprite = SilkroadTheme.MediaTargetFrameSprite;
                _targetFrameBg.type = Image.Type.Simple;
                _targetFrameBg.preserveAspect = false;
            }
            if (_enteringTopBar != null && SilkroadTheme.OuterBlackbarUpSprite != null)
            {
                _enteringTopBar.sprite = SilkroadTheme.OuterBlackbarUpSprite;
                _enteringTopBar.color = Color.white;
            }
            if (_enteringBotBar != null)
            {
                _enteringBotBar.color = new Color(0.03f, 0.025f, 0.02f, 1.0f);
            }
            if (_csArrowLeftImg != null && SilkroadTheme.OuterArrowLeftSprite != null)
            {
                _csArrowLeftImg.sprite = SilkroadTheme.OuterArrowLeftSprite;
                _csArrowLeftImg.color = Color.white;
                if (_csArrowLeftLbl != null) _csArrowLeftLbl.text = "";
            }
            if (_csArrowRightImg != null && SilkroadTheme.OuterArrowRightSprite != null)
            {
                _csArrowRightImg.sprite = SilkroadTheme.OuterArrowRightSprite;
                _csArrowRightImg.color = Color.white;
                if (_csArrowRightLbl != null) _csArrowRightLbl.text = "";
            }
            if (_chatBgImg != null)
            {
                // Run #38B: deeper dark translucent chat backing (alpha 0.58)
                _chatBgImg.sprite = null;
                _chatBgImg.color = new Color(0.03f, 0.05f, 0.08f, 0.58f);
            }
            if (_enteringEmblemImg != null && SilkroadTheme.ElsaidyTitleSprite != null)
            {
                _enteringEmblemImg.sprite = SilkroadTheme.ElsaidyTitleSprite;
                _enteringEmblemImg.color = Color.white;
            }
            if (_goldBadgeImg != null && SilkroadTheme.GoldBadgeSprite != null)
            {
                _goldBadgeImg.sprite = SilkroadTheme.GoldBadgeSprite;
                _goldBadgeImg.type = Image.Type.Sliced;
                _goldBadgeImg.color = Color.white;
            }
            if (_csTitleRibbonImg != null && SilkroadTheme.TitleRibbonSprite != null)
            {
                _csTitleRibbonImg.sprite = SilkroadTheme.TitleRibbonSprite;
                _csTitleRibbonImg.color = Color.white;
            }
            if (_char3dSpotImg != null && SilkroadTheme.EquipBgSprite != null)
            {
                _char3dSpotImg.sprite = SilkroadTheme.EquipBgSprite;
                _char3dSpotImg.color = Color.white;
            }
            if (_alcmRightBgImg != null && (SilkroadTheme.AlcmWindowV38Sprite != null || SilkroadTheme.AlchemyPlateSprite != null))
            {
                _alcmRightBgImg.sprite = SilkroadTheme.AlcmWindowV38Sprite != null ? SilkroadTheme.AlcmWindowV38Sprite : SilkroadTheme.AlchemyPlateSprite;
                _alcmRightBgImg.color = Color.white;
            }
            if (_alcmParchmentImg != null && SilkroadTheme.ParchmentHeaderSprite != null)
            {
                _alcmParchmentImg.sprite = SilkroadTheme.ParchmentHeaderSprite;
                _alcmParchmentImg.type = Image.Type.Simple;
                _alcmParchmentImg.color = Color.white;
            }
            if (_joyBgImg != null && SilkroadTheme.JoystickRingV40Sprite != null)
            {
                _joyBgImg.sprite = SilkroadTheme.JoystickRingV40Sprite;
                _joyBgImg.color = Color.white;
                if (_joyOuterRingImg != null) _joyOuterRingImg.gameObject.SetActive(false);
                if (_joyInnerRingImg != null) _joyInnerRingImg.gameObject.SetActive(false);
            }
            if (_joyThumbImg != null && SilkroadTheme.JoystickEV40Sprite != null)
            {
                _joyThumbImg.sprite = SilkroadTheme.JoystickEV40Sprite;
                _joyThumbImg.color = Color.white;
                if (_joyThumbRingImg != null) _joyThumbRingImg.gameObject.SetActive(false);
            }
            if (_zoneBannerRoot != null && SilkroadTheme.NoticeBgSprite != null)
            {
                var zb = _zoneBannerRoot.GetComponent<Image>();
                if (zb != null) { zb.sprite = SilkroadTheme.NoticeBgSprite; zb.type = Image.Type.Sliced; zb.color = Color.white; }
            }
            if (_chatBubbleIcon != null && SilkroadTheme.ChatBubbleSprite != null) { _chatBubbleIcon.sprite = SilkroadTheme.ChatBubbleSprite; _chatBubbleIcon.color = Color.white; }
            if (_atkSwordIcon != null && SilkroadTheme.AtkSwordsSprite != null) { _atkSwordIcon.sprite = SilkroadTheme.AtkSwordsSprite; _atkSwordIcon.color = Color.white; }
            if (SilkroadTheme.CircleDiscSprite != null)
            {
                for (int i = _vividDiscImgs.Count - 1; i >= 0; i--)
                    if (_vividDiscImgs[i] != null) { _vividDiscImgs[i].sprite = SilkroadTheme.CircleDiscSprite; _vividDiscImgs[i].color = Color.white; }
            }
            if (SilkroadTheme.CircleRingSprite != null)
            {
                for (int i = _vividRimImgs.Count - 1; i >= 0; i--)
                    if (_vividRimImgs[i] != null) { _vividRimImgs[i].sprite = SilkroadTheme.CircleRingSprite; _vividRimImgs[i].color = Color.white; }
            }
            if (SilkroadTheme.CircleRingGoldSprite != null)
            {
                for (int i = _vividGoldRimImgs.Count - 1; i >= 0; i--)
                    if (_vividGoldRimImgs[i] != null) { _vividGoldRimImgs[i].sprite = SilkroadTheme.CircleRingGoldSprite; _vividGoldRimImgs[i].color = Color.white; }
            }
            if (SilkroadTheme.CircleRingBtnSprite != null)
            {
                for (int i = _edgeCircleBtnBgs.Count - 1; i >= 0; i--)
                    if (_edgeCircleBtnBgs[i] != null) { _edgeCircleBtnBgs[i].sprite = SilkroadTheme.CircleRingBtnSprite; _edgeCircleBtnBgs[i].color = Color.white; }
            }
            for (int i = _edgeIconUpdaters.Count - 1; i >= 0; i--)
            {
                var u = _edgeIconUpdaters[i];
                if (u.img == null) { _edgeIconUpdaters.RemoveAt(i); continue; }
                var sp = u.getter?.Invoke();
                if (sp != null) { u.img.sprite = sp; u.img.color = Color.white; }
            }
            if (_loginTitleBannerImg != null && SilkroadTheme.ElsaidyTitleSprite != null)
            {
                _loginTitleBannerImg.sprite = SilkroadTheme.ElsaidyTitleSprite;
                _loginTitleBannerImg.color = Color.white;
            }
            if (_loginCardBg != null && SilkroadTheme.LoginCardSprite != null)
            {
                _loginCardBg.sprite = SilkroadTheme.LoginCardSprite;
                _loginCardBg.type = Image.Type.Sliced;
                _loginCardBg.color = new Color(1f, 1f, 1f, 0.88f);
            }
            if (_submitBtn != null && SilkroadTheme.OuterBtnSprite != null)
            {
                var si = _submitBtn.GetComponent<Image>();
                si.sprite = SilkroadTheme.OuterBtnSprite; si.type = Image.Type.Sliced; si.color = Color.white;
                if (SilkroadTheme.OuterBtnPressSprite != null)
                {
                    var st = _submitBtn.spriteState; st.pressedSprite = SilkroadTheme.OuterBtnPressSprite;
                    _submitBtn.transition = Selectable.Transition.SpriteSwap; _submitBtn.spriteState = st;
                }
                if (_submitText != null) { _submitText.color = SilkroadTheme.IvoryText; SilkroadTheme.ApplyPcTextCrisp(_submitText, true); }
            }
            if (_modeToggleBtn != null && SilkroadTheme.OuterBtnSprite != null)
            {
                var mi = _modeToggleBtn.GetComponent<Image>();
                mi.sprite = SilkroadTheme.OuterBtnSprite; mi.type = Image.Type.Sliced; mi.color = Color.white;
                if (SilkroadTheme.OuterBtnPressSprite != null)
                {
                    var st = _modeToggleBtn.spriteState; st.pressedSprite = SilkroadTheme.OuterBtnPressSprite;
                    _modeToggleBtn.transition = Selectable.Transition.SpriteSwap; _modeToggleBtn.spriteState = st;
                }
                if (_modeToggleText != null) { _modeToggleText.color = SilkroadTheme.GoldBright; SilkroadTheme.ApplyPcTextCrisp(_modeToggleText, true); }
            }
            if (_expBarBgImg != null && SilkroadTheme.ExpBarUnderFrameSprite != null)
            {
                _expBarBgImg.sprite = SilkroadTheme.ExpBarUnderFrameSprite;
                _expBarBgImg.type = Image.Type.Sliced;
                _expBarBgImg.color = Color.white;
            }
            if (SilkroadTheme.SkillWheelSlotSprite != null)
            {
                for (int w = _skillWheelRings.Count - 1; w >= 0; w--)
                {
                    if (_skillWheelRings[w] == null) { _skillWheelRings.RemoveAt(w); continue; }
                    _skillWheelRings[w].sprite = SilkroadTheme.SkillWheelSlotSprite;
                    _skillWheelRings[w].color = Color.white;
                    _skillWheelRings[w].raycastTarget = false;
                    // CRITICAL Run #35: Ring ALWAYS stays behind Icon (child index 0)!
                    _skillWheelRings[w].transform.SetAsFirstSibling();
                }
            }
            if (SilkroadTheme.StallBannerSprite != null)
            {
                for (int i = 0; i < _stallSigns.Count; i++)
                {
                    if (_stallSigns[i].Bg != null) { _stallSigns[i].Bg.sprite = SilkroadTheme.StallBannerSprite; _stallSigns[i].Bg.type = Image.Type.Sliced; _stallSigns[i].Bg.color = Color.white; }
                    if (_stallSigns[i].Icon != null && SilkroadTheme.StallTitleIconSprite != null) { _stallSigns[i].Icon.sprite = SilkroadTheme.StallTitleIconSprite; _stallSigns[i].Icon.color = Color.white; }
                }
            }
            if (_sklRightBgImg != null && SilkroadTheme.SkillTreeBgSprite != null)
            {
                _sklRightBgImg.sprite = SilkroadTheme.SkillTreeBgSprite;
                _sklRightBgImg.type = Image.Type.Sliced;
                _sklRightBgImg.color = new Color(1f, 1f, 1f, 0.90f);
            }
            if (_mallBannerImg != null && SilkroadTheme.MallFrameSprite != null)
            {
                _mallBannerImg.sprite = SilkroadTheme.MallFrameSprite;
                _mallBannerImg.color = new Color(1f, 1f, 1f, 0.25f);
            }
            if (_tipBgImg != null && (SilkroadTheme.NavyTooltipBgSprite != null || SilkroadTheme.TooltipBgSprite != null))
            {
                _tipBgImg.sprite = SilkroadTheme.NavyTooltipBgSprite != null ? SilkroadTheme.NavyTooltipBgSprite : SilkroadTheme.TooltipBgSprite;
                _tipBgImg.type = Image.Type.Sliced;
                _tipBgImg.color = new Color(1f, 1f, 1f, 0.94f);
            }
            // Globally apply authentic Media.pk2 9-slice window/header/slot/button/tab/close/input skins
            for (int i = _skinnedUi.Count - 1; i >= 0; i--)
            {
                var entry = _skinnedUi[i];
                if (entry.img == null) { _skinnedUi.RemoveAt(i); continue; }
                ApplyRoleSkin(entry.img, entry.role, entry.txt, entry.btn);
            }
            RefreshMenuGridIcons();
            ApplyResInfoSkins();
            ApplyLoginV48Skins();
            RefreshHud();
            RefreshOpenModals();
        }

        private const float SilkroadSlicePpuMult = 0.40f;

        private static void ApplyResInfoFrame(GameObject go, Sprite sp, float alpha = 0.96f)
        {
            if (go == null || sp == null) return;
            var img = go.GetComponent<Image>();
            if (img == null) return;
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
            img.color = new Color(1f, 1f, 1f, alpha);
        }

        private async void LoadLoginV48SkinsAsync()
        {
            if (_cache == null) return;
            await ResInfoSkinLoader.EnsureLoadedLoginV48Async(_cache);
            await ResInfoLayoutRenderer.EnsureLoadedAsync(_cache);
            var camOvr = ResInfoLayoutRenderer.GetCameraOverride("pstitle");
            if (camOvr != null && _world != null && camOvr.focusWorld != null && camOvr.focusWorld.Length >= 2)
            {
                _world.SetLoginCameraOverride(
                    camOvr.focusWorld[0], camOvr.focusWorld[1], camOvr.anchorY,
                    camOvr.orbitRadius, camOvr.camHeightAboveAnchor, camOvr.pivotHeightAboveAnchor,
                    camOvr.maxYawDeg, camOvr.yawSpeed, camOvr.minClearanceAboveGround);
            }
            ApplyLoginV48Skins();
        }

        private void ApplyLoginV48Skins()
        {
            Sprite outerN = ResInfoSkinLoader.Get("v48_outer_btn", SilkroadTheme.OuterBtnSprite);
            Sprite outerH = ResInfoSkinLoader.Get("v48_outer_btn_focus", ResInfoSkinLoader.TryGet("outer_btn_focus"));
            Sprite outerP = ResInfoSkinLoader.Get("v48_outer_btn_press", SilkroadTheme.OuterBtnPressSprite);
            Sprite outerD = ResInfoSkinLoader.TryGet("v48_outer_btn_disable");

            // GDR_BTN_OK / Sign Up / GDR_BTN_CANCEL / Server Select Accept & Cancel (ALL 4 states, verified text-free!)
            ResInfoSkinLoader.Apply4StateButton(_submitBtn, outerN, outerH, outerP, outerD, true, SilkroadSlicePpuMult);
            ResInfoSkinLoader.Apply4StateButton(_modeToggleBtn, outerN, outerH, outerP, outerD, true, SilkroadSlicePpuMult);
            ResInfoSkinLoader.Apply4StateButton(_loginExitBtn, outerN, outerH, outerP, outerD, true, SilkroadSlicePpuMult);
            ResInfoSkinLoader.Apply4StateButton(_loginServerAcceptBtn, outerN, outerH, outerP, outerD, true, SilkroadSlicePpuMult);
            ResInfoSkinLoader.Apply4StateButton(_loginServerCancelBtn, outerN, outerH, outerP, outerD, true, SilkroadSlicePpuMult);
            ResInfoSkinLoader.Apply4StateButton(_loginUpdateBtn, outerN, outerH, outerP, outerD, true, SilkroadSlicePpuMult);
            if (_submitText != null) { _submitText.color = SilkroadTheme.IvoryText; SilkroadTheme.ApplyPcTextCrisp(_submitText, true); }
            if (_modeToggleText != null) { _modeToggleText.color = SilkroadTheme.GoldBright; SilkroadTheme.ApplyPcTextCrisp(_modeToggleText, true); }

            // GDR_BTN_SERVER: clean text-free 4-state outer button + crisp centered "▼" (Vietnamese list_button.png skipped!)
            if (_loginServerBtn != null)
            {
                ResInfoSkinLoader.Apply4StateButton(_loginServerBtn, outerN, outerH, outerP, outerD, true, SilkroadSlicePpuMult);
                if (_loginServerBtnText != null)
                {
                    var btnCtrl = ResInfoLayoutRenderer.GetControl("pstitle", "Login", "GDR_BTN_SERVER");
                    _loginServerBtnText.text = (btnCtrl != null && !string.IsNullOrEmpty(btnCtrl.text)) ? btnCtrl.text : "▼";
                    _loginServerBtnText.color = SilkroadTheme.GoldBright;
                    _loginServerBtnText.alignment = TextAnchor.MiddleCenter;
                }
                ResInfoLayoutRenderer.ApplyTouchFloor(_loginServerBtn.GetComponent<RectTransform>(), 1280f, 720f, 48f);
            }

            // CLEAR CACHE button using authentic com_button 4-state (focus + disable from Media/interface/ifcommon/)
            Sprite comN = ResInfoSkinLoader.Get("com_btn", SilkroadTheme.DarkButtonSprite);
            Sprite comH = ResInfoSkinLoader.TryGet("v48_com_btn_focus");
            Sprite comP = ResInfoSkinLoader.Get("com_btn_press", SilkroadTheme.DarkButtonPressSprite);
            Sprite comD = ResInfoSkinLoader.TryGet("v48_com_btn_disable");
            ResInfoSkinLoader.Apply4StateButton(_loginClearCacheBtn, comN, comH, comP, comD, true, SilkroadSlicePpuMult);

            // GDR_STA_TITLE: keep clean English "CONNECT" text (Vietnamese text-connect.png intentionally skipped!)
            if (_loginTitleConnectImg != null) _loginTitleConnectImg.gameObject.SetActive(false);
            if (_loginHeaderFallbackText != null)
            {
                var titleCtrl = ResInfoLayoutRenderer.GetControl("pstitle", "Title", "GDR_STA_TITLE");
                _loginHeaderFallbackText.text = (titleCtrl != null && !string.IsNullOrEmpty(titleCtrl.text)) ? titleCtrl.text : "CONNECT";
                _loginHeaderFallbackText.color = SilkroadTheme.GoldBright;
                _loginHeaderFallbackText.gameObject.SetActive(true);
            }

            // GDR_STA_CHANNELMESSAGE (text-free login_deco_gradation.png, stays hidden while status text is empty!)
            Sprite deco = ResInfoSkinLoader.TryGet("v48_login_deco");
            if (deco != null && _loginDecoImg != null)
            {
                _loginDecoImg.sprite = deco;
                _loginDecoImg.type = Image.Type.Simple;
                _loginDecoImg.color = new Color(1f, 1f, 1f, 0.90f);
            }
            if (_loginDecoRt != null && _loginStatusText != null)
                _loginDecoRt.gameObject.SetActive(!string.IsNullOrEmpty(_loginStatusText.text));

            // GDR_STA_SERVERWINDOW: clean text-free 9-slice frame (Vietnamese server_window.png intentionally skipped!)
            if (_loginServerPopupBg != null && SilkroadTheme.ResInfoWinMainSprite != null)
            {
                _loginServerPopupBg.sprite = SilkroadTheme.ResInfoWinMainSprite;
                _loginServerPopupBg.type = Image.Type.Sliced;
                _loginServerPopupBg.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                _loginServerPopupBg.color = Color.white;
            }
            var mobRects = ResInfoLayoutRenderer.GetMobileRects("pstitle");
            if (mobRects != null && _loginServerPopup != null && mobRects.serverPopupFrac != null && mobRects.serverPopupFrac.Length >= 4)
                ResInfoLayoutRenderer.ApplyAnchors(_loginServerPopup.GetComponent<RectTransform>(), mobRects.serverPopupFrac);

            Sprite srvSel = ResInfoSkinLoader.TryGet("v48_server_select");
            Sprite srvHov = ResInfoSkinLoader.TryGet("v48_server_rollover");
            if (srvSel != null && _loginServerRowBtn != null)
                ResInfoSkinLoader.Apply4StateButton(_loginServerRowBtn, srvSel, srvHov, srvHov, srvSel, true, 0.55f);

            // Refresh card bg based on Login vs Register mode
            ApplyLoginModeLayout();
        }

        private void ApplyResInfoSkins()
        {
            if (!SilkroadTheme.UsingResInfoV43Skins && !SilkroadTheme.UsingResInfoV45Skins) return;

            // Entry Flow ("الداخلة"): Login, Char Select, Char Create & Loading Screen
            if (_loginCardBg != null && SilkroadTheme.ResInfoWinMainSprite != null)
            {
                Sprite lw = !_registerMode ? ResInfoSkinLoader.TryGet("v48_login_window") : null;
                if (lw != null)
                {
                    _loginCardBg.sprite = lw;
                    _loginCardBg.type = Image.Type.Simple;
                    _loginCardBg.color = Color.white;
                }
                else
                {
                    _loginCardBg.sprite = SilkroadTheme.ResInfoWinMainSprite;
                    _loginCardBg.type = Image.Type.Sliced;
                    _loginCardBg.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                    _loginCardBg.color = new Color(1f, 1f, 1f, 0.96f);
                }
            }
            if (_csInfoCardImg != null && (SilkroadTheme.ResInfoCsInfoCardSprite != null || SilkroadTheme.ResInfoWinCompactSprite != null))
            {
                _csInfoCardImg.sprite = SilkroadTheme.ResInfoCsInfoCardSprite ?? SilkroadTheme.ResInfoWinCompactSprite;
                _csInfoCardImg.type = Image.Type.Sliced;
                _csInfoCardImg.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                _csInfoCardImg.color = new Color(1f, 1f, 1f, 0.96f);
            }
            if (_ccCardImg != null && SilkroadTheme.ResInfoWinSubSprite != null)
            {
                _ccCardImg.sprite = SilkroadTheme.ResInfoWinSubSprite;
                _ccCardImg.type = Image.Type.Sliced;
                _ccCardImg.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                _ccCardImg.color = new Color(1f, 1f, 1f, 0.96f);
            }
            if (SilkroadTheme.OuterBtnSprite != null)
            {
                foreach (var b in new[] { _csStartBtn, _csCreateBtn, _submitBtn, _modeToggleBtn })
                {
                    if (b == null) continue;
                    var bi = b.GetComponent<Image>();
                    if (bi != null)
                    {
                        bi.sprite = (b == _modeToggleBtn) ? (SilkroadTheme.DarkButtonSprite ?? SilkroadTheme.OuterBtnSprite) : SilkroadTheme.OuterBtnSprite;
                        bi.type = Image.Type.Sliced;
                        bi.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                        bi.color = Color.white;
                    }
                    if (SilkroadTheme.OuterBtnPressSprite != null)
                    {
                        var st = b.spriteState;
                        st.pressedSprite = (b == _modeToggleBtn) ? (SilkroadTheme.DarkButtonPressSprite ?? SilkroadTheme.OuterBtnPressSprite) : SilkroadTheme.OuterBtnPressSprite;
                        b.transition = Selectable.Transition.SpriteSwap;
                        b.spriteState = st;
                    }
                }
            }
            if (_enteringBarBgImg != null && SilkroadTheme.ResInfoLoadingFrameSprite != null)
            {
                _enteringBarBgImg.sprite = SilkroadTheme.ResInfoLoadingFrameSprite;
                _enteringBarBgImg.type = Image.Type.Sliced;
                _enteringBarBgImg.pixelsPerUnitMultiplier = 0.65f;
                _enteringBarBgImg.color = Color.white;
            }
            if (_enteringBarFill != null && SilkroadTheme.ResInfoLoadingFillSprite != null)
            {
                _enteringBarFill.sprite = SilkroadTheme.ResInfoLoadingFillSprite;
                _enteringBarFill.type = Image.Type.Sliced;
                _enteringBarFill.pixelsPerUnitMultiplier = 0.65f;
                _enteringBarFill.color = Color.white;
            }

            // Core HUD: Ornate Minimap Bezel, Player Action Bar, Gold Badge, Tooltip & Translucent Chat Frame
            if (_minimapRingImg != null && SilkroadTheme.ResInfoMinimapBezelSprite != null)
            {
                _minimapRingImg.sprite = SilkroadTheme.ResInfoMinimapBezelSprite;
                _minimapRingImg.type = Image.Type.Simple;
                _minimapRingImg.preserveAspect = true;
                _minimapRingImg.color = Color.white;
            }
            if (_goldBadgeImg != null && SilkroadTheme.GoldBadgeSprite != null)
            {
                _goldBadgeImg.sprite = SilkroadTheme.GoldBadgeSprite;
                _goldBadgeImg.type = Image.Type.Sliced;
                _goldBadgeImg.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                _goldBadgeImg.color = Color.white;
            }
            if (_tipBgImg != null && SilkroadTheme.ResInfoWinTooltipSprite != null)
            {
                _tipBgImg.sprite = SilkroadTheme.ResInfoWinTooltipSprite;
                _tipBgImg.type = Image.Type.Sliced;
                _tipBgImg.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                _tipBgImg.color = new Color(1f, 1f, 1f, 0.96f);
            }
            ApplyResInfoFrame(_playerActionBar, SilkroadTheme.ResInfoActionBarSprite, 0.95f);
            if (_chatBgImg != null && SilkroadTheme.ResInfoChatBgSprite != null)
            {
                _chatBgImg.sprite = SilkroadTheme.ResInfoChatBgSprite;
                _chatBgImg.type = Image.Type.Sliced;
                _chatBgImg.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                _chatBgImg.color = new Color(1f, 1f, 1f, 0.78f);
            }

            // In-Game Windows (bold 0.40f 9-sliced Silkroad bronze/gold frames — keeps Alchemy parchment header dark ink!)
            ApplyResInfoFrame(_invModal, SilkroadTheme.ResInfoWinInvSprite, 0.96f);
            ApplyResInfoFrame(_storageModal, SilkroadTheme.ResInfoWinInvSprite, 0.96f);
            ApplyResInfoFrame(_mallModal, SilkroadTheme.ResInfoWinMallSprite, 0.97f);
            ApplyResInfoFrame(_sklModal, SilkroadTheme.ResInfoWinMainSprite, 0.96f);
            ApplyResInfoFrame(_guildModal, SilkroadTheme.ResInfoWinMainSprite, 0.96f);
            ApplyResInfoFrame(_questsModal, SilkroadTheme.ResInfoWinMainSprite, 0.96f);
            ApplyResInfoFrame(_char3dModal, SilkroadTheme.ResInfoWinMainSprite, 0.96f);
            ApplyResInfoFrame(_zoneMapModal, SilkroadTheme.ResInfoWinMainSprite, 0.97f);
            ApplyResInfoFrame(_settingsModal, SilkroadTheme.ResInfoWinMainSprite, 0.96f);
            ApplyResInfoFrame(_tradeModal, SilkroadTheme.ResInfoWinSubSprite, 0.96f);
            ApplyResInfoFrame(_alchemyModal, SilkroadTheme.ResInfoWinSubSprite, 0.97f);
            ApplyResInfoFrame(_stallModal, SilkroadTheme.ResInfoWinSubSprite, 0.96f);
            ApplyResInfoFrame(_npcModal, SilkroadTheme.ResInfoWinSubSprite, 0.96f);
            ApplyResInfoFrame(_autoConfigModal, SilkroadTheme.ResInfoWinSubSprite, 0.96f);
            ApplyResInfoFrame(_partyModal, SilkroadTheme.ResInfoWinCompactSprite, 0.96f);
            ApplyResInfoFrame(_petsModal, SilkroadTheme.ResInfoWinCompactSprite, 0.96f);
            ApplyResInfoFrame(_uniquesModal, SilkroadTheme.ResInfoWinCompactSprite, 0.96f);
            ApplyResInfoFrame(_inspectModal, SilkroadTheme.ResInfoWinCompactSprite, 0.96f);
            ApplyResInfoFrame(_capeModal, SilkroadTheme.ResInfoWinCompactSprite, 0.96f);
            ApplyResInfoFrame(_duelInvitePopup, SilkroadTheme.ResInfoWinMsgboxSprite, 0.97f);
            ApplyResInfoFrame(_socialInvitePopup, SilkroadTheme.ResInfoWinMsgboxSprite, 0.97f);
            ApplyResInfoFrame(_deathModal, SilkroadTheme.ResInfoWinMsgboxSprite, 0.97f);
            ApplyResInfoFrame(_itemTooltipModal, SilkroadTheme.ResInfoWinTooltipSprite, 0.96f);
        }

        private static void ApplyRoleSkin(Image img, string role, Text txt, Button btn)
        {
            if (img == null) return;
            switch (role)
            {
                case "panel":
                    img.sprite = SilkroadTheme.OrnatePanelSprite;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                    img.color = new Color(1f, 1f, 1f, 0.96f);
                    break;
                case "header":
                    img.sprite = SilkroadTheme.OrnateHeaderSprite;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                    img.color = Color.white;
                    break;
                case "slot":
                    img.sprite = SilkroadTheme.OrnateSlotSprite;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                    img.color = new Color(1f, 1f, 1f, 0.94f);
                    break;
                case "slot_sel":
                    img.sprite = SilkroadTheme.OrnateSlotSelectedSprite;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                    img.color = new Color(1f, 1f, 1f, 0.96f);
                    break;
                case "input":
                    if (SilkroadTheme.InputBoxSprite != null)
                    {
                        img.sprite = SilkroadTheme.InputBoxSprite;
                        img.type = Image.Type.Sliced;
                        img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                        img.color = Color.white;
                    }
                    break;
                case "btn_gold":
                    img.sprite = SilkroadTheme.GoldButtonSprite;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                    img.color = Color.white;
                    if (txt != null)
                    {
                        txt.color = SilkroadTheme.IvoryText;
                        SilkroadTheme.ApplyPcTextCrisp(txt, true);
                    }
                    if (btn != null && SilkroadTheme.GoldButtonPressSprite != null)
                    {
                        var st = btn.spriteState; st.pressedSprite = SilkroadTheme.GoldButtonPressSprite;
                        btn.transition = Selectable.Transition.SpriteSwap; btn.spriteState = st;
                    }
                    break;
                case "btn_dark":
                    img.sprite = SilkroadTheme.DarkButtonSprite;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                    img.color = Color.white;
                    if (txt != null) SilkroadTheme.ApplyPcTextCrisp(txt, true);
                    if (btn != null && SilkroadTheme.DarkButtonPressSprite != null)
                    {
                        var st = btn.spriteState; st.pressedSprite = SilkroadTheme.DarkButtonPressSprite;
                        btn.transition = Selectable.Transition.SpriteSwap; btn.spriteState = st;
                    }
                    break;
                case "btn_red":
                    img.sprite = SilkroadTheme.RedButtonSprite;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                    img.color = Color.white;
                    if (txt != null) SilkroadTheme.ApplyPcTextCrisp(txt, true);
                    if (btn != null && SilkroadTheme.RedButtonPressSprite != null)
                    {
                        var st = btn.spriteState; st.pressedSprite = SilkroadTheme.RedButtonPressSprite;
                        btn.transition = Selectable.Transition.SpriteSwap; btn.spriteState = st;
                    }
                    break;
                case "tab_on":
                    img.sprite = SilkroadTheme.TabActiveSprite;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                    img.color = Color.white;
                    if (txt != null) SilkroadTheme.ApplyPcTextCrisp(txt, true);
                    break;
                case "tab_off":
                    img.sprite = SilkroadTheme.TabIdleSprite;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
                    img.color = Color.white;
                    if (txt != null) SilkroadTheme.ApplyPcTextCrisp(txt, false);
                    break;
                case "btn_close":
                    if (SilkroadTheme.CloseButtonSprite != null)
                    {
                        img.sprite = SilkroadTheme.CloseButtonSprite;
                        img.type = Image.Type.Simple;
                        img.preserveAspect = true;
                        img.color = Color.white;
                        if (txt != null) txt.text = string.Empty;
                        if (btn != null && SilkroadTheme.CloseButtonPressSprite != null)
                        {
                            var st = btn.spriteState; st.pressedSprite = SilkroadTheme.CloseButtonPressSprite;
                            btn.transition = Selectable.Transition.SpriteSwap; btn.spriteState = st;
                        }
                    }
                    break;
            }
        }

        private void AddMicroLabel(Transform parent, string text, float x0, float y0, float x1, float y1)
        {
            var lbl = CreateNormText(parent, text, x0, y0, x1, y1, 8, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 10);
            SilkroadTheme.ApplyHudTextStyle(lbl, true);
        }

        private void RefreshCreateCharUi()
        {
            string[] styles = GetStylesForSelection();
            _ccStyleIdx = ((_ccStyleIdx % styles.Length) + styles.Length) % styles.Length;
            string[] weapons = _ccRace == "chinese" ? ChWeapons : EuWeapons;
            _ccWeaponIdx = ((_ccWeaponIdx % weapons.Length) + weapons.Length) % weapons.Length;

            if (_ccRaceText != null) _ccRaceText.text = $"RACE: {_ccRace.ToUpperInvariant()}";
            if (_ccGenderText != null) _ccGenderText.text = $"GENDER: {_ccGender.ToUpperInvariant()}";
            if (_ccStyleText != null) _ccStyleText.text = FormatHumanStyleName(styles[_ccStyleIdx]);
            if (_ccArmorText != null) _ccArmorText.text = $"ARMOR: {ArmorClasses[_ccArmorIdx].ToUpperInvariant()}";
            if (_ccWeaponText != null) _ccWeaponText.text = FormatHumanWeaponName(weapons[_ccWeaponIdx]);
            // Immediately dress 3D hero directly in Jangan Plaza (fallback to previewRT only before base pack downloads!)
            if (_cache != null && _cache.HasAnyBasePackInstalled() && _world != null)
                _world.ShowLobbyHeroSelection(styles[_ccStyleIdx], ArmorClasses[_ccArmorIdx], weapons[_ccWeaponIdx]);
            else if (_preview3D != null)
                _preview3D.ShowSelection(styles[_ccStyleIdx], ArmorClasses[_ccArmorIdx], weapons[_ccWeaponIdx]);
        }

        private void OnSubmitCreateCharClicked()
        {
            string name = _ccNameInput != null ? _ccNameInput.text?.Trim() : string.Empty;
            if (string.IsNullOrEmpty(name) || name.Length < 2) { _ccStatusText.text = "Enter a character name (2+ chars)."; return; }
            string[] styles = GetStylesForSelection();
            string[] weapons = _ccRace == "chinese" ? ChWeapons : EuWeapons;
            _ccStatusText.text = "Creating character...";
            _api.CreateCharacter(name, styles[_ccStyleIdx % styles.Length], ArmorClasses[_ccArmorIdx], weapons[_ccWeaponIdx % weapons.Length], (ok, _, err) =>
            {
                if (!ok) { _ccStatusText.text = err ?? "Creation failed."; return; }
                _ccNameInput.text = string.Empty; _ccStatusText.text = string.Empty;
                ShowScreen(ScreenMode.CharSelect); LoadCharacters();
            });
        }

        private void OnDeleteCharClicked()
        {
            if (string.IsNullOrEmpty(_selectedCharId) || string.IsNullOrEmpty(_selectedCharName)) { SetCharStatus("Select a character first."); return; }
            if (_pendingDeleteConfirmId != _selectedCharId)
            {
                _pendingDeleteConfirmId = _selectedCharId;
                SetCharStatus($"Tap DELETE again to delete {_selectedCharName}.");
                return;
            }
            _pendingDeleteConfirmId = null;
            _api.DeleteCharacter(_selectedCharId, _selectedCharName, (ok, err) =>
            {
                if (!ok) { SetCharStatus(err ?? "Delete failed."); return; }
                _selectedCharId = null; _selectedCharName = null; LoadCharacters();
            });
        }

        private void CycleSelectedChar(int dir)
        {
            if (_loadedChars.Count <= 1) return;
            _selectedCharIndex = (_selectedCharIndex + dir + _loadedChars.Count) % _loadedChars.Count;
            _pendingDeleteConfirmId = null;
            ApplySelectedCharPreview();
        }

        private void ApplySelectedCharPreview()
        {
            if (_loadedChars.Count == 0)
            {
                _selectedCharId = null; _selectedCharName = null;
                if (_csInfoName != null) _csInfoName.text = "No Character";
                if (_csInfoMeta != null) _csInfoMeta.text = "Tap CREATE to begin";
                if (_csInfoIdx != null) _csInfoIdx.text = "0/0";
                SetBarFill(_csHpFill, 0f); SetBarFill(_csMpFill, 0f);
                if (_csHpText != null) _csHpText.text = "HP —";
                if (_csMpText != null) _csMpText.text = "MP —";
                return;
            }
            _selectedCharIndex = Mathf.Clamp(_selectedCharIndex, 0, _loadedChars.Count - 1);
            var sel = _loadedChars[_selectedCharIndex];
            _selectedCharId = sel.id;
            _selectedCharName = sel.name;

            string raceNice = string.Equals(sel.race, "european", StringComparison.OrdinalIgnoreCase) ? "European" : "Chinese";
            string styleNice = FormatHumanStyleName(sel.style);
            WorldManager.LoadCharStatsCache(sel.name, out long cGold, out int cMaxHp, out int cMaxMp);
            long dispGold = sel.gold > 0 ? sel.gold : cGold;
            int dispHp = cMaxHp > sel.hp ? cMaxHp : sel.hp;
            int dispMp = cMaxMp > sel.mp ? cMaxMp : sel.mp;
            if (_csInfoName != null) _csInfoName.text = sel.name;
            if (_csInfoIdx != null) _csInfoIdx.text = $"{_selectedCharIndex + 1}/{_loadedChars.Count}";
            if (_csInfoMeta != null) _csInfoMeta.text = $"Lv.{sel.level}  •  {raceNice}\n{styleNice}  •  {dispGold:N0}g";
            SetBarFill(_csHpFill, 1f);
            SetBarFill(_csMpFill, 1f);
            if (_csHpText != null) _csHpText.text = $"HP  {dispHp:N0}";
            if (_csMpText != null) _csMpText.text = $"MP  {dispMp:N0}";

            bool useLive3D = _cache != null && _cache.HasAnyBasePackInstalled() && _world != null;
            var cachedEq = WorldManager.LoadEquippedLoadoutCache(sel.name);
            string gender = string.IsNullOrEmpty(sel.gender)
                ? (sel.style != null && sel.style.IndexOf("woman", StringComparison.OrdinalIgnoreCase) >= 0 ? "female" : "male")
                : sel.gender;
            string defWep = string.Equals(sel.race, "european", StringComparison.OrdinalIgnoreCase) ? "eu_sword" : "sword";

            if (useLive3D)
            {
                if (cachedEq != null) _world.ShowLobbyHero(sel.style, gender, cachedEq);
                else _world.ShowLobbyHeroSelection(sel.style, "heavy", defWep);
            }
            else if (_preview3D != null)
            {
                if (_csPreviewRaw != null && _preview3D.Texture != null)
                    _csPreviewRaw.texture = _preview3D.Texture;
                if (cachedEq != null) _preview3D.ShowEquipped(sel.style, gender, cachedEq);
                else _preview3D.ShowSelection(sel.style, "heavy", defWep);
            }
        }

        private void LoadCharacters()
        {
            SetCharStatus("Loading characters...");
            _api.ListCharacters((ok, chars, err) =>
            {
                _loadedChars.Clear();
                if (!ok) { SetCharStatus(err ?? "Failed loading characters."); ApplySelectedCharPreview(); return; }
                if (chars == null || chars.Count == 0) { SetCharStatus("No characters yet. Tap CREATE."); ApplySelectedCharPreview(); return; }
                _loadedChars.AddRange(chars);
                int idx = !string.IsNullOrEmpty(_selectedCharId) ? _loadedChars.FindIndex(c => c.id == _selectedCharId) : 0;
                _selectedCharIndex = idx >= 0 ? idx : 0;
                ApplySelectedCharPreview();
                SetCharStatus($"{_loadedChars.Count} character(s) ready. Tap START to enter.");
            });
        }

        private void OnEnterWorldClicked()
        {
            if (string.IsNullOrEmpty(_selectedCharId)) { SetCharStatus("Select a character first."); return; }
            SetCharStatus("Requesting ticket...");
            _api.EnterCharacter(_selectedCharId, (ok, enter, err) =>
            {
                if (!ok || enter == null) { SetCharStatus(err ?? "Enter failed."); return; }
                SetCharStatus("Connecting...");
                _ws.ConnectWithTicket(enter.wsUrl, enter.ticket);
            });
        }

        private void OnLogoutClicked() { _userRequestedLogout = true; CancelAutoReconnect(); _ws.Disconnect(); _world.ClearWorld(); _api.Logout(_ => { _selectedCharId = null; ShowScreen(ScreenMode.Login); }); }

        private async void LoadLobbyArtAsync(string preferredPath = "ui/sro_art/login_bg.jpg")
        {
            if (_cache == null || _lobbyArtImg == null) return;
            var sp = await _cache.LoadSpriteAsync(preferredPath);
            if (sp == null) sp = await _cache.LoadSpriteAsync("ground/baked/jangan/s_3_2.jpg");
            if (sp != null && _lobbyArtImg != null) { _lobbyArtImg.sprite = sp; _lobbyArtImg.color = Color.white; }
        }

        private async void LoadEnteringArtAsync()
        {
            if (_cache == null || _enteringArtImg == null) return;
            bool isDw = _world != null && !string.IsNullOrEmpty(_world.ZoneId) &&
                        _world.ZoneId.IndexOf("donwhang", StringComparison.OrdinalIgnoreCase) >= 0;
            var sp = await _cache.LoadSpriteAsync(isDw ? "ui/sro_art/loading_donwhang_clean.jpg" : "ui/sro_art/loading_jangan_clean.jpg");
            if (sp == null) sp = await _cache.LoadSpriteAsync("ui/sro_art/loading_jangan.jpg");
            if (sp != null && _enteringArtImg != null) { _enteringArtImg.sprite = sp; _enteringArtImg.color = Color.white; }
            if (_enteringBotBar != null)
            {
                var barSp = await _cache.LoadSpriteAsync("ui/sro_ui/v39_clean_bottom_bar.png");
                if (barSp != null && _enteringBotBar != null) { _enteringBotBar.sprite = barSp; _enteringBotBar.color = Color.white; }
            }
            if (_enteringEmblemImg != null && _enteringEmblemImg.sprite == null)
            {
                var tSp = SilkroadTheme.ElsaidyTitleSprite ?? await _cache.LoadSpriteAsync("ui/sro_ui/v36b_elsaidy_title.png");
                if (tSp != null && _enteringEmblemImg != null) { _enteringEmblemImg.sprite = tSp; _enteringEmblemImg.color = Color.white; }
            }
        }

        private void HandleLoadingProgress(bool visible, float progress, string label)
        {
            if (_loadingOverlay == null) return;
            _loadingOverlay.SetActive(visible);
            if (!visible) return;
            if (_loadingText != null) _loadingText.text = $"{label} ({Mathf.RoundToInt(progress * 100f)}%)";
            SetBarFill(_loadingFill, progress);
        }

        private string _lastPortraitPath;
        private Sprite _circularPortraitSprite;

        private async void ApplyCircularPortraitAsync(Image target, string relPath)
        {
            if (target == null || _cache == null || string.IsNullOrEmpty(relPath)) return;
            if (relPath == _lastPortraitPath && _circularPortraitSprite != null)
            {
                target.sprite = _circularPortraitSprite;
                target.color = Color.white;
                return;
            }
            _lastPortraitPath = relPath;
            byte[] bytes = await _cache.LoadBytesAsync(relPath);
            if (bytes == null || bytes.Length == 0 || target == null) return;
            // Decode & apply CPU circular alpha mask (ZERO Unity Mask component!) so portrait fits cleanly inside pmi_window ring
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!src.LoadImage(bytes, false)) { Destroy(src); return; }
            int w = src.width, h = src.height;
            var px = src.GetPixels32();
            float cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f;
            float r = Mathf.Min(cx, cy) * 0.94f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist >= r)
                        px[y * w + x].a = 0;
                    else if (dist > r - 1.5f)
                        px[y * w + x].a = (byte)(px[y * w + x].a * Mathf.Clamp01((r - dist) / 1.5f));
                }
            }
            src.SetPixels32(px);
            src.Apply(false, true);
            if (_circularPortraitSprite != null) Destroy(_circularPortraitSprite);
            _circularPortraitSprite = Sprite.Create(src, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            target.sprite = _circularPortraitSprite;
            target.color = Color.white;
        }

        private void RefreshActiveBuffBar(bool force)
        {
            if (_buffRowArea == null || _world == null) return;
            int bCount = Mathf.Min(6, _world.ActiveBuffs.Count);
            if (!force && bCount == _lastBuffCount && _buffSlots.Count == bCount)
            {
                bool same = true;
                for (int i = 0; i < bCount; i++)
                {
                    if (_buffSlots[i].Data == null || _buffSlots[i].Data.groupId != _world.ActiveBuffs[i].groupId)
                    { same = false; break; }
                }
                if (same) { UpdateActiveBuffTimers(); return; }
            }
            _lastBuffCount = bCount;
            foreach (var go in _buffIcons) Destroy(go);
            _buffIcons.Clear();
            _buffSlots.Clear();

            for (int i = 0; i < bCount && _buffSlots.Count < 12; i++)
            {
                var b = _world.ActiveBuffs[i];
                float rem = WorldManager.GetBuffRemainingSeconds(b);
                if (b.expiresAt > 0d && rem <= 0.1f) continue;

                int idx = _buffSlots.Count;
                int col = idx % 6;
                int row = idx / 6;
                float x0 = col * 0.166f;
                float yTop = 1.0f - row * 0.50f;
                var bx = CreateNormBox($"Buff_{idx}", _buffRowArea, x0, yTop - 0.34f, x0 + 0.152f, yTop, Color.white);
                var bImg = bx.GetComponent<Image>();
                bImg.sprite = SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.OrnateSlotSprite;
                bImg.type = Image.Type.Sliced;
                bImg.raycastTarget = true;
                var bCopy = b;
                bx.AddComponent<Button>().onClick.AddListener(() =>
                {
                    float r = WorldManager.GetBuffRemainingSeconds(bCopy);
                    int m = Mathf.FloorToInt(r / 60f);
                    int s = Mathf.FloorToInt(r % 60f);
                    ShowToast($"{ResolveSkillDisplayName(bCopy.groupId)} • {m:00}:{s:00} remaining");
                });
                var img = CreateNormBox("Ico", bx.transform, 0.08f, 0.08f, 0.92f, 0.92f, Color.clear).GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                string iconPath = ResolveSkillIconPath(b.groupId);
                if (!string.IsNullOrEmpty(iconPath))
                    ApplyIconAsync(img, iconPath, null);

                var tLbl = CreateNormText(_buffRowArea, FormatBuffTimer(rem), x0 - 0.008f, yTop - 0.49f, x0 + 0.160f, yTop - 0.34f,
                    7, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 9);
                SilkroadTheme.ApplyHudTextStyle(tLbl, true);

                _buffIcons.Add(bx);
                _buffIcons.Add(tLbl.gameObject);
                _buffSlots.Add(new ActiveBuffSlot { Root = bx, Icon = img, Timer = tLbl, Data = b });
            }
        }

        private void UpdateActiveBuffTimers()
        {
            bool expiredAny = false;
            for (int i = 0; i < _buffSlots.Count; i++)
            {
                var sl = _buffSlots[i];
                if (sl.Root == null || sl.Data == null) continue;
                float rem = WorldManager.GetBuffRemainingSeconds(sl.Data);
                if (sl.Data.expiresAt > 0d && rem <= 0f)
                {
                    expiredAny = true;
                    continue;
                }
                if (sl.Timer != null) sl.Timer.text = sl.Data.expiresAt > 0d ? FormatBuffTimer(rem) : string.Empty;
                if (sl.Icon != null)
                {
                    float a = (sl.Data.expiresAt > 0d && rem <= 10f)
                        ? 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f))
                        : 1f;
                    var c = sl.Icon.color;
                    if (c.a > 0.01f) { c.a = a; sl.Icon.color = c; }
                }
            }
            if (expiredAny) RefreshActiveBuffBar(true);
        }

        private static string FormatBuffTimer(float sec)
        {
            if (sec <= 0f) return string.Empty;
            if (sec >= 60f) return $"{Mathf.CeilToInt(sec / 60f)}m";
            return $"{Mathf.CeilToInt(sec)}s";
        }

        private void RefreshHud()
        {
            if (_hudNameText == null || _world == null) return;
            if (_hudNameText.text != _world.SelfName) _hudNameText.text = _world.SelfName;
            string lvStr = $"Lv.{_world.SelfLevel}";
            if (_hudLvText != null && _hudLvText.text != lvStr) _hudLvText.text = lvStr;
            long dispGold = _world.GetDisplayGold();
            _lastDisplayedGold = dispGold;
            if (_hudGoldText != null) _hudGoldText.text = $"Gold {dispGold:N0}";
            if (_hudPortraitImg != null) ApplyCircularPortraitAsync(_hudPortraitImg, GetPortraitPath(_world.SelfRace, _world.SelfGender));

            SetBarFill(_hudHpFill, Mathf.Clamp01((float)_world.SelfHp / Mathf.Max(1, _world.SelfMaxHp)));
            string hpTxt = $"{_world.SelfHp} / {_world.SelfMaxHp}";
            if (hpTxt != _lastHpText) { _lastHpText = hpTxt; _hudHpText.text = hpTxt; }

            SetBarFill(_hudMpFill, Mathf.Clamp01((float)_world.SelfMp / Mathf.Max(1, _world.SelfMaxMp)));
            string mpTxt = $"{_world.SelfMp} / {_world.SelfMaxMp}";
            if (mpTxt != _lastMpText) { _lastMpText = mpTxt; _hudMpText.text = mpTxt; }

            UpdateBottomLeftStatusLine();

            // Active Pet portrait under Hero portrait & Transport/Mount Pet bar
            if (_petHudRoot != null)
            {
                bool hasGrab = _world.ActivePet != null && _world.ActivePet.active;
                bool hasGrow = _world.ActiveGrowthPet != null && _world.ActiveGrowthPet.active;
                bool showPet = hasGrab || hasGrow;
                if (_petHudRoot.activeSelf != showPet) _petHudRoot.SetActive(showPet);
                if (showPet)
                {
                    string petId = hasGrow ? _world.ActiveGrowthPet.petId : _world.ActivePet.petId;
                    if (_petHudIcon != null && !string.IsNullOrEmpty(petId))
                        ApplyIconAsync(_petHudIcon, GameCatalogs.ResolveItemIconPath(petId, _world.SelfGender), null, true);
                    float pHp = hasGrow ? Mathf.Clamp01((float)_world.ActiveGrowthPet.hp / Mathf.Max(1, _world.ActiveGrowthPet.maxHp)) : 1f;
                    SetBarFill(_petHudHpFill, pHp);
                }
            }
            if (_mountBarRoot != null)
            {
                bool hasMnt = _world.ActiveMount != null;
                bool hasGrow = _world.ActiveGrowthPet != null && _world.ActiveGrowthPet.active;
                bool showMnt = hasMnt || hasGrow;
                if (_mountBarRoot.activeSelf != showMnt) _mountBarRoot.SetActive(showMnt);
                if (showMnt)
                {
                    if (hasMnt)
                    {
                        if (_mountBarLabel != null) _mountBarLabel.text = _world.ActiveMount.modelKey ?? "Mount";
                        SetBarFill(_mountBarHpFill, Mathf.Clamp01((float)_world.ActiveMount.hp / Mathf.Max(1, _world.ActiveMount.maxHp)));
                    }
                    else
                    {
                        if (_mountBarLabel != null) _mountBarLabel.text = $"{GameCatalogs.GetItemDisplayName(_world.ActiveGrowthPet.petId)} Lv.{_world.ActiveGrowthPet.level}";
                        SetBarFill(_mountBarHpFill, Mathf.Clamp01((float)_world.ActiveGrowthPet.hp / Mathf.Max(1, _world.ActiveGrowthPet.maxHp)));
                    }
                }
            }

            // Zerk crystal orbs + button state strictly synchronized with WorldManager.SelfZerkOrbs / ZerkActive
            // (NEVER light up 5/5 orbs when actual SelfZerkOrbs == 0!)
            int orbs = Mathf.Clamp(_world.SelfZerkOrbs, 0, 5);
            bool zerkOn = _world.ZerkActive;
            bool zerkReady = zerkOn || orbs >= 5;
            Sprite zEmpty = SilkroadTheme.MediaZerkEmptySprite != null ? SilkroadTheme.MediaZerkEmptySprite : SilkroadTheme.ZerkOrbEmptySprite;
            Sprite zLit = SilkroadTheme.MediaZerkLitSprite != null ? SilkroadTheme.MediaZerkLitSprite : SilkroadTheme.ZerkOrbLitSprite;
            for (int i = 0; i < 5; i++)
            {
                bool lit = zerkOn || (i < orbs);
                _zerkOrbImgs[i].sprite = lit ? zLit : zEmpty;
                _zerkOrbImgs[i].color = lit ? Color.white : new Color(0.65f, 0.65f, 0.72f, 0.75f);
            }
            if (_zerkBtnBg != null)
            {
                _zerkBtnBg.sprite = zerkReady ? zLit : zEmpty;
                _zerkBtnBg.color = zerkReady ? Color.white : new Color(0.68f, 0.68f, 0.75f, 0.85f);
            }
            if (_zerkBtnRing != null)
                _zerkBtnRing.color = zerkReady ? new Color(1f, 0.72f, 1f, 1f) : new Color(1f, 1f, 1f, 0.25f);
            if (_zerkBtnText != null)
            {
                _zerkBtnText.text = zerkOn ? "ON" : (orbs >= 5 ? "ZERK" : $"{orbs}/5");
                _zerkBtnText.color = zerkReady ? SilkroadTheme.GoldBright : SilkroadTheme.MutedText;
            }

            int hpQty = _world.GetPotionCount("hp_potion");
            if (_hpPotQtyText != null && hpQty != _lastHpPotCount) { _lastHpPotCount = hpQty; _hpPotQtyText.text = hpQty.ToString(); }
            int mpQty = _world.GetPotionCount("mp_potion");
            if (_mpPotQtyText != null && mpQty != _lastMpPotCount) { _lastMpPotCount = mpQty; _mpPotQtyText.text = mpQty.ToString(); }
            int pillQty = _world.GetPotionCount("universal_pill") + _world.GetPotionCount("vigor");
            if (_pillPotQtyText != null && pillQty != _lastPillPotCount) { _lastPillPotCount = pillQty; _pillPotQtyText.text = pillQty.ToString(); }

            if (_autoBtnRing != null) _autoBtnRing.color = _world.AutoHuntEnabled ? new Color(0.38f, 1f, 0.50f, 1f) : Color.white;
            if (_autoBtnBg != null) _autoBtnBg.color = _world.AutoHuntEnabled ? new Color(0.55f, 1f, 0.65f, 1f) : Color.white;
            string sfxTxt = _world.IsMuted ? "MUTE" : "SFX";
            if (_sfxBtnText != null && sfxTxt != _lastSfxText) { _lastSfxText = sfxTxt; _sfxBtnText.text = sfxTxt; }

            if (_autoWalkPill != null)
            {
                _autoWalkPill.SetActive(_world.AutoWalkActive);
                if (_world.AutoWalkActive && _autoWalkText != null)
                {
                    string aw = $"Walking to {_world.AutoWalkLabel}...";
                    if (aw != _lastAutoWalkLabel) { _lastAutoWalkLabel = aw; _autoWalkText.text = aw; }
                }
            }

            // Silkroad-style Active Buff Bar (uses unified catalog icon lookup + live countdown timers!)
            RefreshActiveBuffBar(false);

            // Target frame (tw_type1 layout) + TALK/OPEN button for friendly NPCs
            var target = _world.SelectedTarget;
            if (target != null && !target.Dead)
            {
                _targetBar.SetActive(true);
                bool isNpc = target.Kind == "npc";
                _targetHpBarRoot.SetActive(!isNpc);
                _npcTalkBtn.SetActive(isNpc);
                _targetName.text = target.Name;
                if (isNpc)
                {
                    _targetName.color = new Color(0.55f, 0.98f, 0.72f);
                    if (_targetMetaText != null) _targetMetaText.text = "Friendly NPC";
                    if (_targetIconImg != null) ApplyIconAsync(_targetIconImg, "ui/sro_ui/tw_gem_npc.png", null);
                }
                else
                {
                    _targetName.color = SilkroadTheme.IvoryText;
                    SetBarFill(_targetHpFill, Mathf.Clamp01((float)target.Hp / Mathf.Max(1, target.MaxHp)));
                    if (_targetHpText != null) _targetHpText.text = $"{target.Hp} / {target.MaxHp}";
                    string rar = string.IsNullOrEmpty(target.Rarity) ? "General" : char.ToUpperInvariant(target.Rarity[0]) + target.Rarity.Substring(1);
                    if (_targetMetaText != null) _targetMetaText.text = $"Lv.{Mathf.Max(1, target.Level)}  {rar}";
                    if (_targetIconImg != null)
                    {
                        string rLow = (target.Rarity ?? string.Empty).ToLowerInvariant();
                        Sprite rSp = rLow.Contains("unique") ? SilkroadTheme.TargetIcoUnique
                            : rLow.Contains("giant") ? SilkroadTheme.TargetIcoGiant
                            : rLow.Contains("elite") ? SilkroadTheme.TargetIcoElite
                            : rLow.Contains("champ") ? SilkroadTheme.TargetIcoChampion
                            : SilkroadTheme.TargetIcoNormal;
                        if (rSp != null) { _targetIconImg.sprite = rSp; _targetIconImg.color = Color.white; }
                        else ApplyIconAsync(_targetIconImg, "ui/sro_ui/tw_gem_normal.png", null);
                    }
                }
            }
            else
            {
                _targetBar.SetActive(false);
                _npcTalkBtn.SetActive(false);
            }

            RefreshOpenModals();
        }

        private void UpdateBottomLeftStatusLine()
        {
            if (_hudExpLabel == null || _world == null) return;
            float xpPct = Mathf.Clamp01((float)_world.SelfXp / Mathf.Max(1f, _world.SelfXpToNext)) * 100f;
            int ping = (_ws != null && _ws.HasPing) ? _ws.LatestPingMs : _lastPingDisplay;
            string sig = ping < 0 ? "<color=#aaaaaa>▂▄</color> --ms"
                : ping < 90 ? $"<color=#55f078>▂▄▆</color> {ping}ms"
                : ping <= 180 ? $"<color=#ffc84a>▂▄</color> {ping}ms"
                : $"<color=#ff5252>▂</color> {ping}ms";
            string line = $"EXP {xpPct:F1}%   FPS {_lastFpsText}   {sig}";
            if (line != _lastExpText) { _lastExpText = line; _hudExpLabel.text = line; }
        }

        private void UpdatePingDisplay(int rttMs)
        {
            _lastPingDisplay = rttMs;
            UpdateBottomLeftStatusLine();
        }

        private void BeginAutoReconnect(string reason)
        {
            if (_reconnectPending) return;
            _reconnectAttempts = 0;
            _reconnectPending = true;
            _reconnectTimer = ReconnectBackoffs[0];
            _world?.NotifyReconnecting(true);
            if (_pingText != null) _pingText.text = "<color=#ff5252>●</color> DROP";
            if (_reconnectBanner != null) _reconnectBanner.SetActive(true);
            if (_reconnectBannerText != null) _reconnectBannerText.text = $"Reconnecting (1/{ReconnectBackoffs.Length})...";
            Debug.Log($"[RuntimeUI] Scheduling silent WS reconnect ({reason})");
        }

        private void CancelAutoReconnect()
        {
            _reconnectPending = false;
            _reconnectAttempts = 0;
            _reconnectTimer = 0f;
            _world?.NotifyReconnecting(false);
            if (_reconnectBanner != null) _reconnectBanner.SetActive(false);
        }

        private void TickAutoReconnect(float dt)
        {
            if (!_reconnectPending || _ws == null) return;
            _reconnectTimer -= dt;
            if (_reconnectTimer > 0f) return;

            if (_reconnectAttempts >= ReconnectBackoffs.Length)
            {
                CancelAutoReconnect();
                ShowScreen(ScreenMode.CharSelect);
                SetCharStatus("Connection lost — please re-enter world.");
                return;
            }
            _reconnectAttempts++;
            if (_reconnectBanner != null) _reconnectBanner.SetActive(true);
            if (_reconnectBannerText != null) _reconnectBannerText.text = $"Reconnecting ({_reconnectAttempts}/{ReconnectBackoffs.Length})...";
            if (_pingText != null) _pingText.text = "<color=#ff5252>●</color> ...";
            // Run #39 Bug 6: Server resumeToken is single-use (deletes on use -> ERR_AUTH on retry!).
            // Re-authenticate cleanly via fresh REST enter ticket using the active session token!
            if (_api != null && !string.IsNullOrEmpty(_selectedCharId))
            {
                _api.EnterCharacter(_selectedCharId, (ok, enter, err) =>
                {
                    if (!_reconnectPending) return;
                    if (ok && enter != null && !string.IsNullOrEmpty(enter.ticket))
                    {
                        _ws.ConnectWithTicket(enter.wsUrl, enter.ticket);
                    }
                    else if (!string.IsNullOrEmpty(_ws.LastResumeToken) && _reconnectAttempts == 1)
                    {
                        _ws.ReconnectWithResumeToken(_ws.LastWsUrl, _ws.LastResumeToken);
                    }
                });
            }
            else if (!string.IsNullOrEmpty(_ws.LastResumeToken))
            {
                _ws.ReconnectWithResumeToken(_ws.LastWsUrl, _ws.LastResumeToken);
            }
            int nextIdx = Mathf.Min(_reconnectAttempts, ReconnectBackoffs.Length - 1);
            _reconnectTimer = ReconnectBackoffs[nextIdx];
        }

        private void RefreshHudCoords()
        {
            if (_world == null || _hudZoneCoords == null) return;
            Vector3 p = _world.SelfPosition;
            string zShort = string.IsNullOrEmpty(_world.ZoneName) ? "Jangan" : _world.ZoneName.Replace(" Province", "");
            string text = $"{zShort}\nX:{Mathf.RoundToInt(p.x)} Y:{Mathf.RoundToInt(p.z)}";
            if (text != _lastCoordsText)
            {
                _lastCoordsText = text;
                _hudZoneCoords.text = text;
            }
        }

        private async void LoadMinimapSourceMapsAsync()
        {
            if (_cache == null) return;
            InitMinimapMaskBuffer();
            byte[] miniBytes = await _cache.LoadBytesAsync("map_unity/jangan_minimap.jpg");
            if (miniBytes != null && miniBytes.Length > 0)
            {
                var tmp = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tmp.LoadImage(miniBytes, false))
                {
                    _miniTownSrc = tmp.GetPixels32();
                    _miniTownW = tmp.width;
                    _miniTownH = tmp.height;
                }
                Destroy(tmp);
            }
            byte[] townBytes = await _cache.LoadBytesAsync("map_unity/jangan_town.jpg");
            if (townBytes != null && townBytes.Length > 0)
            {
                var tmp = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tmp.LoadImage(townBytes, false))
                {
                    _townSrc = tmp.GetPixels32();
                    _townW = tmp.width;
                    _townH = tmp.height;
                }
                Destroy(tmp);
            }
            byte[] dwBytes = await _cache.LoadBytesAsync("map_unity/donwhang.jpg");
            if (dwBytes != null && dwBytes.Length > 0)
            {
                var tmp = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tmp.LoadImage(dwBytes, false))
                {
                    _dwMiniSrc = tmp.GetPixels32();
                    _dwMiniW = tmp.width;
                    _dwMiniH = tmp.height;
                }
                Destroy(tmp);
            }
            _lastMinimapCenter = new Vector3(float.MinValue, 0f, float.MinValue);
        }

        private void InitMinimapMaskBuffer()
        {
            if (_minimapLiveTex != null) return;
            _minimapLiveTex = new Texture2D(LiveMinimapPx, LiveMinimapPx, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _minimapLivePx = new Color32[LiveMinimapPx * LiveMinimapPx];
            _minimapCircleAlpha = new byte[LiveMinimapPx * LiveMinimapPx];
            float half = (LiveMinimapPx - 1) * 0.5f;
            float r = half - 1f;
            for (int y = 0; y < LiveMinimapPx; y++)
                for (int x = 0; x < LiveMinimapPx; x++)
                    _minimapCircleAlpha[y * LiveMinimapPx + x] =
                        (byte)(Mathf.Clamp01((r - Vector2.Distance(new Vector2(x, y), new Vector2(half, half))) + 0.6f) * 255f);

            if (_minimapMapImg != null)
            {
                _minimapMapImg.sprite = Sprite.Create(_minimapLiveTex, new Rect(0, 0, LiveMinimapPx, LiveMinimapPx), new Vector2(0.5f, 0.5f));
                _minimapMapImg.color = Color.clear;
            }
        }

        private void RefreshLiveMinimapTexture(Vector3 self)
        {
            if (_minimapLiveTex == null || _minimapMapImg == null) return;
            bool isDw = _world != null && !string.IsNullOrEmpty(_world.ZoneId) &&
                _world.ZoneId.IndexOf("donwhang", StringComparison.OrdinalIgnoreCase) >= 0;
            Color32[] src;
            int sw, sh;
            float minX, maxX, minZ, maxZ;
            if (isDw && _dwMiniSrc != null && _dwMiniW > 2 && _dwMiniH > 2)
            {
                src = _dwMiniSrc; sw = _dwMiniW; sh = _dwMiniH;
                minX = DwMapMinX; maxX = DwMapMaxX; minZ = DwMapMinZ; maxZ = DwMapMaxZ;
            }
            else
            {
                bool useMini = _miniTownSrc != null &&
                    self.x >= MiniTownMinX + 40f && self.x <= MiniTownMaxX - 40f &&
                    self.z >= MiniTownMinZ + 40f && self.z <= MiniTownMaxZ - 40f;
                src = useMini ? _miniTownSrc : _townSrc;
                sw = useMini ? _miniTownW : _townW;
                sh = useMini ? _miniTownH : _townH;
                minX = useMini ? MiniTownMinX : TownMapMinX;
                maxX = useMini ? MiniTownMaxX : TownMapMaxX;
                minZ = useMini ? MiniTownMinZ : TownMapMinZ;
                maxZ = useMini ? MiniTownMaxZ : TownMapMaxZ;
            }
            if (src == null || sw <= 2 || sh <= 2) return;

            float spanX = maxX - minX;
            float spanZ = maxZ - minZ;

            for (int py = 0; py < LiveMinimapPx; py++)
            {
                float ny = ((float)py / (LiveMinimapPx - 1) - 0.5f) * 2f; // -1..1
                float wz = self.z + ny * MinimapRangeMeters;
                float v = Mathf.Clamp01((wz - minZ) / spanZ);
                int sy = Mathf.Clamp(Mathf.RoundToInt(v * (sh - 1)), 0, sh - 1) * sw;
                int rowOff = py * LiveMinimapPx;

                for (int px = 0; px < LiveMinimapPx; px++)
                {
                    int idx = rowOff + px;
                    byte a = _minimapCircleAlpha[idx];
                    if (a == 0) { _minimapLivePx[idx] = new Color32(0, 0, 0, 0); continue; }
                    float nx = ((float)px / (LiveMinimapPx - 1) - 0.5f) * 2f;
                    float wx = self.x + nx * MinimapRangeMeters;
                    float u = Mathf.Clamp01((wx - minX) / spanX);
                    int sx = Mathf.Clamp(Mathf.RoundToInt(u * (sw - 1)), 0, sw - 1);
                    Color32 s = src[sy + sx];
                    s.a = a;
                    _minimapLivePx[idx] = s;
                }
            }
            _minimapLiveTex.SetPixels32(_minimapLivePx);
            _minimapLiveTex.Apply(false, false);
            _minimapMapImg.color = Color.white;
        }

        private void UpdateMinimapDots()
        {
            if (_minimapArea == null || _world == null || !_world.InWorld) return;
            Vector3 self = _world.SelfPosition;

            if ((self - _lastMinimapCenter).sqrMagnitude > 16f)
            {
                _lastMinimapCenter = self;
                RefreshLiveMinimapTexture(self);
            }

            if (_minimapSelfArrow != null)
            {
                float yaw = _controls != null ? _controls.Yaw : 0f;
                _minimapSelfArrow.localRotation = Quaternion.Euler(0f, 0f, -yaw);
            }

            // North-Up world-locked entity dots matching live circular map
            int used = 0;
            foreach (var kv in _world.Entities)
            {
                if (used >= _minimapDots.Count) break;
                var e = kv.Value;
                if (e == null || e.Dead || e.Id == _world.SelfEntityId) continue;
                float dx = e.Position.x - self.x;
                float dz = e.Position.z - self.z;
                float range = _world != null ? _world.MinimapRangeMeters : MinimapRangeMeters;
                float nx = dx / range;
                float nz = dz / range;
                if (nx * nx + nz * nz > 0.80f * 0.80f) continue;
                float u = 0.5f + nx * 0.42f;
                float v = 0.5f + nz * 0.42f;
                var dot = _minimapDots[used++];
                dot.color = e.Kind == "npc" ? new Color(0.24f, 0.96f, 0.46f)
                    : e.Kind == "player" ? new Color(0.32f, 0.68f, 1f)
                    : new Color(0.98f, 0.24f, 0.20f);
                var holder = dot.transform.parent.gameObject;
                SetAnchors(holder.GetComponent<RectTransform>(), u - 0.032f, v - 0.032f, u + 0.032f, v + 0.032f);
                holder.SetActive(true);
            }
            for (int i = used; i < _minimapDots.Count; i++)
            {
                var h = _minimapDots[i].transform.parent.gameObject;
                if (h.activeSelf) h.SetActive(false);
            }
        }

        private void SpawnFloatingDamage(Vector3 worldPos, string text, Color color)
        {
            for (int i = 0; i < _floatingDmgs.Count; i++)
            {
                var f = _floatingDmgs[i];
                if (f.Active) continue;
                bool isCrit = !string.IsNullOrEmpty(text) && text.EndsWith("!");
                bool isBlock = !string.IsNullOrEmpty(text) && text.IndexOf("BLOCK", StringComparison.OrdinalIgnoreCase) >= 0;
                f.Active = true; f.Age = 0f; f.Duration = isCrit ? 1.05f : 0.85f; f.WorldPos = worldPos;
                f.BaseColor = isCrit ? new Color(1f, 0.85f, 0.30f) : isBlock ? new Color(0.72f, 0.85f, 1f) : color;
                f.Label.text = isCrit ? $"CRIT {text}" : text;
                f.Label.fontStyle = FontStyle.Bold;
                f.Label.fontSize = isCrit ? 32 : (isBlock ? 23 : 20);
                f.Label.color = f.BaseColor;
                SilkroadTheme.ApplyHudTextStyle(f.Label, true);
                f.Label.gameObject.SetActive(true);
                return;
            }
        }

        private int PlaceNameplate(Camera cam, int npUsed, WorldEntity e, Vector3 self, bool isSelf)
        {
            if (npUsed >= _nameplates.Count || e == null || e.Dead || e.Kind == "ground_item") return npUsed;
            float distSq = isSelf ? 0f : (e.Position - self).sqrMagnitude;
            if (!isSelf && distSq > 42f * 42f) return npUsed;

            bool isPlayer = e.Kind == "player";
            string gName = !string.IsNullOrEmpty(e.GuildName)
                ? e.GuildName
                : (isSelf && _world.CurrentGuild != null ? _world.CurrentGuild.name : string.Empty);
            string cape = (isSelf && !string.IsNullOrEmpty(_world.SelfCape) ? _world.SelfCape : (e.Cape ?? "none")).ToLowerInvariant();
            bool hasCape = isPlayer && cape != "none" && !string.IsNullOrEmpty(cape);
            bool hasGuild = isPlayer && !string.IsNullOrEmpty(gName);

            // Lift smoothly so multi-line Guild / PvP Cape never overlaps the character's head
            float lift = isPlayer ? (2.55f + (hasGuild ? 0.18f : 0f) + (hasCape ? 0.18f : 0f)) : 2.85f;
            Vector3 sp = cam.WorldToScreenPoint(e.Position + Vector3.up * lift);
            if (sp.z <= 0.1f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(_worldUiLayer, sp, null, out Vector2 lp)) return npUsed;

            // Clamp floating nameplates away from BOTH top-left pmi_window AND top-right minimap/buttons
            float nx = sp.x / Mathf.Max(1f, Screen.width);
            float ny = sp.y / Mathf.Max(1f, Screen.height);
            if (!isSelf && nx < 0.34f && ny > 0.72f) return npUsed;
            if (!isSelf && nx > 0.75f && ny > 0.48f) return npUsed;

            int slot = npUsed;
            var np = _nameplates[slot];
            np.Rt.anchoredPosition = lp;
            float dist = isSelf ? 8f : Mathf.Sqrt(distSq);
            float scale = Mathf.Clamp(1.08f - dist * 0.011f, 0.74f, 1.04f);
            np.Rt.localScale = new Vector3(scale, scale, 1f);

            string dispName = e.Name;
            if (isPlayer)
            {
                string capeHex = cape == "red" ? "#FF4A4A" : cape == "blue" ? "#4DA6FF" : cape == "yellow" ? "#FFE044" : cape == "black" ? "#B8C0CE" : null;
                string pvpLine = (hasCape && capeHex != null) ? $"<color={capeHex}>⚔ [PvP {cape.ToUpperInvariant()}]</color>\n" : string.Empty;
                string guildLine = hasGuild ? $"<color=#FFD966><{gName}></color>\n" : string.Empty;
                dispName = $"{pvpLine}{guildLine}<color=#FFFFFF>{e.Name}</color>";
            }
            else if ((e.Kind == "pet" || e.Kind == "gpet" || e.Kind == "cos") && !string.IsNullOrEmpty(e.GuildName))
            {
                dispName = $"{e.Name}\n<color=#b6c2d2><{e.GuildName}></color>";
            }

            if (_lastNameplateTexts[slot] != dispName)
            {
                _lastNameplateTexts[slot] = dispName;
                np.Label.supportRichText = true;
                np.Label.text = dispName;
            }
            np.Label.color = e.Kind == "npc" ? new Color(0.55f, 0.98f, 0.72f) : isPlayer ? Color.white : new Color(1f, 0.86f, 0.72f);
            bool showHp = e.Kind == "monster" && e.MaxHp > 0;
            np.HpBg.SetActive(showHp);
            if (showHp) SetBarFill(np.HpFill, Mathf.Clamp01((float)e.Hp / Mathf.Max(1, e.MaxHp)));
            np.Root.SetActive(true);
            return npUsed + 1;
        }

        private void UpdateNameplates()
        {
            Camera cam = _world != null ? _world.MainCamera : null;
            if (cam == null || _worldUiLayer == null) return;
            Vector3 self = _world.SelfPosition;
            int npUsed = 0;

            // Run #46 Part 1: Render local player's overhead nameplate FIRST when ShowMyName is ON
            if (_world.ShowMyName && _world.Entities.TryGetValue(_world.SelfEntityId, out var selfEntNp))
            {
                npUsed = PlaceNameplate(cam, npUsed, selfEntNp, self, true);
            }

            foreach (var kv in _world.Entities)
            {
                if (npUsed >= _nameplates.Count) break;
                var e = kv.Value;
                if (e == null || e.Dead || e.Id == _world.SelfEntityId || e.Kind == "ground_item") continue;
                npUsed = PlaceNameplate(cam, npUsed, e, self, false);
            }
            for (int i = npUsed; i < _nameplates.Count; i++)
                if (_nameplates[i].Root.activeSelf) _nameplates[i].Root.SetActive(false);

            // Overhead clickable vSRO Stall Signboards (both self and nearby vendors!)
            int ssUsed = 0;
            if (_staticHudRoot != null)
            {
                if (_world.OwnStall != null && _world.Entities.TryGetValue(_world.SelfEntityId, out var selfEnt))
                {
                    ssUsed = TryPlaceStallSign(cam, ssUsed, _world.SelfEntityId, selfEnt.Position, _world.OwnStall.title);
                }
                foreach (var kv in _world.StallBoards)
                {
                    if (ssUsed >= _stallSigns.Count) break;
                    if (kv.Key == _world.SelfEntityId) continue;
                    if (!_world.Entities.TryGetValue(kv.Key, out var ve) || ve.Dead) continue;
                    if ((ve.Position - self).sqrMagnitude > 48f * 48f) continue;
                    ssUsed = TryPlaceStallSign(cam, ssUsed, kv.Key, ve.Position, kv.Value.title);
                }
            }
            for (int i = ssUsed; i < _stallSigns.Count; i++)
                if (_stallSigns[i].Root.activeSelf) _stallSigns[i].Root.SetActive(false);
        }

        private int TryPlaceStallSign(Camera cam, int slotIdx, int ownerId, Vector3 worldPos, string title)
        {
            if (slotIdx >= _stallSigns.Count) return slotIdx;
            Vector3 sp = cam.WorldToScreenPoint(worldPos + Vector3.up * 2.55f);
            if (sp.z <= 0.1f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(_staticHudRoot, sp, null, out Vector2 lp))
                return slotIdx;
            var s = _stallSigns[slotIdx];
            s.OwnerId = ownerId;
            s.Rt.anchoredPosition = lp;
            string clean = string.IsNullOrEmpty(title) ? "Player Stall" : title;
            if (_lastStallSignTexts[slotIdx] != clean)
            {
                _lastStallSignTexts[slotIdx] = clean;
                s.Label.text = clean;
            }
            if (!s.Root.activeSelf) s.Root.SetActive(true);
            return slotIdx + 1;
        }

        private void UpdateFloatingDamage(float dt)
        {
            Camera cam = _world != null ? _world.MainCamera : null;
            if (cam == null || _worldUiLayer == null) return;
            for (int i = 0; i < _floatingDmgs.Count; i++)
            {
                var f = _floatingDmgs[i];
                if (!f.Active) continue;
                f.Age += dt;
                if (f.Age >= f.Duration) { f.Active = false; f.Label.gameObject.SetActive(false); continue; }
                Vector3 sp = cam.WorldToScreenPoint(f.WorldPos + Vector3.up * (f.Age * 2f));
                if (sp.z > 0.1f && RectTransformUtility.ScreenPointToLocalPointInRectangle(_worldUiLayer, sp, null, out Vector2 lp))
                {
                    f.Rt.anchoredPosition = lp;
                    var col = f.BaseColor; col.a = Mathf.Clamp01(1f - f.Age / f.Duration);
                    f.Label.color = col; f.Label.gameObject.SetActive(true);
                }
                else f.Label.gameObject.SetActive(false);
            }
        }

        private void ToggleChatDrawer() { if (_chatDrawer != null) { _chatDrawer.SetActive(!_chatDrawer.activeSelf); if (_chatDrawer.activeSelf) RefreshChatViews(); } }

        private void HandleChatRecv(ChatRecvDto dto)
        {
            if (dto == null) return;
            string chLow = (dto.ch ?? "world").ToLowerInvariant();
            string tag = chLow == "system" || chLow == "notice" ? "<color=#FFD770>[Notice]</color>"
                : chLow == "global" || chLow == "world" ? "<color=#DF80FF>[World]</color>"
                : chLow == "party" ? "<color=#6EC6FF>[Party]</color>"
                : chLow == "guild" ? "<color=#7EF7A5>[Guild]</color>"
                : $"<color=#DF80FF>[{dto.ch}]</color>";
            string fixedText = ArabicFixer.Fix(dto.text ?? string.Empty);
            fixedText = fixedText.Replace("[SOS]", "<color=#FF5252>[SOS]</color>")
                .Replace("Seal of Star", "<color=#FF5252>Seal of Star</color>")
                .Replace("Seal of Moon", "<color=#FF5252>Seal of Moon</color>")
                .Replace("Seal of Sun", "<color=#FF5252>Seal of Sun</color>");
            string fixedFrom = ArabicFixer.Fix(dto.from ?? string.Empty);
            string line = string.IsNullOrEmpty(fixedFrom)
                ? $"{tag} <color=#F5F7FA>{fixedText}</color>"
                : $"{tag} <color=#F5F7FA>{fixedFrom}: {fixedText}</color>";
            if (chLow == "system" || chLow == "notice") { _chatSys.Add(line); if (_chatSys.Count > 30) _chatSys.RemoveAt(0); }
            _chatAll.Add(line); if (_chatAll.Count > 30) _chatAll.RemoveAt(0);
            RefreshChatViews();
            if (chLow == "system" || chLow == "notice") ShowAnnouncement(line, 4.5f);
        }

        private void HandleChatPm(ChatPmDto dto)
        {
            if (dto == null) return;
            string fixedPeer = ArabicFixer.Fix(dto.peer ?? string.Empty);
            string fixedText = ArabicFixer.Fix(dto.text ?? string.Empty);
            string pfx = dto.kind == "out" ? $"To {fixedPeer}" : $"From {fixedPeer}";
            string line = $"<color=#d98eff>[PM]</color> {pfx}: {fixedText}";
            _chatPm.Add(line); if (_chatPm.Count > 30) _chatPm.RemoveAt(0);
            _chatAll.Add(line); if (_chatAll.Count > 30) _chatAll.RemoveAt(0);
            RefreshChatViews();
        }

        private void RefreshChatViews()
        {
            if (_chatMiniLog != null)
            {
                int start = Mathf.Max(0, _chatAll.Count - 4);
                _chatMiniLog.text = string.Join("\n", _chatAll.GetRange(start, _chatAll.Count - start));
            }
            if (_chatDrawerLog != null)
            {
                var src = _chatActiveTab == "whisper" ? _chatPm : _chatActiveTab == "system" ? _chatSys : _chatAll;
                int start = Mathf.Max(0, src.Count - 12);
                _chatDrawerLog.text = string.Join("\n", src.GetRange(start, src.Count - start));
            }
        }

        private void OnSendChatClicked()
        {
            if (_ws == null || !_ws.IsConnected || _chatInput == null) return;
            string txt = _chatInput.text?.Trim();
            if (string.IsNullOrEmpty(txt)) return;
            if (_chatActiveTab == "whisper" && _whisperToInput != null && !string.IsNullOrEmpty(_whisperToInput.text?.Trim()))
                _ws.SendWhisper(_whisperToInput.text.Trim(), txt);
            else
                _ws.SendChat(_chatChannel, txt);
            _chatInput.text = string.Empty;
        }

        private void SetCharStatus(string text) { if (_charStatusText != null) _charStatusText.text = text; }
        private void ShowToast(string text) { if (_toastText != null) { _toastText.text = text; _toastTimer = 2.5f; } }

        #endregion

        #region Shared Normalized Anchor Helpers

        private static Font LoadSafeFont()
        {
            try { var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Font.CreateDynamicFontFromOSFont("Roboto", 24); if (f != null) return f; }
            catch { }
            return Font.CreateDynamicFontFromOSFont("Roboto", 24);
        }

        private static void SetAnchors(RectTransform rt, float minX, float minY, float maxX, float maxY)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private GameObject CreateNormBox(string name, Transform parent, float minX, float minY, float maxX, float maxY, Color bg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            img.raycastTarget = false; // non-interactive by default (zero wasted UI raycasts)
            SetAnchors(go.GetComponent<RectTransform>(), minX, minY, maxX, maxY);
            return go;
        }

        private Text CreateNormText(Transform parent, string content, float minX, float minY, float maxX, float maxY,
            int fontSize, Color color, TextAnchor align, FontStyle style = FontStyle.Normal, int minFont = 10, int maxFont = 26)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = _font; txt.text = content; txt.fontSize = fontSize; txt.color = color;
            txt.alignment = align; txt.fontStyle = style; txt.raycastTarget = false;
            txt.resizeTextForBestFit = true; txt.resizeTextMinSize = minFont; txt.resizeTextMaxSize = maxFont;
            SetAnchors(txt.rectTransform, minX, minY, maxX, maxY);
            return txt;
        }

        private GameObject CreateOrnatePanel(string name, Transform parent, float minX, float minY, float maxX, float maxY, bool raycastTarget)
        {
            var go = CreateNormBox(name, parent, minX, minY, maxX, maxY, Color.white);
            var img = go.GetComponent<Image>();
            img.sprite = SilkroadTheme.OrnatePanelSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
            img.raycastTarget = raycastTarget;
            _skinnedUi.Add((img, "panel", null, null));
            return go;
        }

        private Text CreateOrnateHeader(Transform parent, string title, float minX, float minY, float maxX, float maxY)
        {
            var go = CreateNormBox("Header", parent, minX, minY, maxX, maxY, Color.white);
            var img = go.GetComponent<Image>();
            img.sprite = SilkroadTheme.OrnateHeaderSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
            _skinnedUi.Add((img, "header", null, null));
            var txt = CreateNormText(go.transform, title, 0.04f, 0.06f, 0.96f, 0.94f, 13, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 16);
            SilkroadTheme.ApplyHudTextStyle(txt, true);
            return txt;
        }

        private void AttachWindowDrag(Text hdrText, GameObject modalGo)
        {
            if (hdrText == null || modalGo == null) return;
            var hdrBox = hdrText.transform.parent != null ? hdrText.transform.parent.gameObject : hdrText.gameObject;
            var hdrImg = hdrBox.GetComponent<Image>();
            if (hdrImg != null) hdrImg.raycastTarget = true;
            var drag = hdrBox.GetComponent<ModalWindowDragHandler>() ?? hdrBox.AddComponent<ModalWindowDragHandler>();
            drag.WindowRt = modalGo.GetComponent<RectTransform>();
            drag.BoundsRt = _modalCanvasRoot;
        }

        private GameObject CreateOrnateSlot(string name, Transform parent, float minX, float minY, float maxX, float maxY, bool selected)
        {
            var go = CreateNormBox(name, parent, minX, minY, maxX, maxY, Color.white);
            var img = go.GetComponent<Image>();
            img.sprite = selected ? SilkroadTheme.OrnateSlotSelectedSprite : SilkroadTheme.OrnateSlotSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
            _skinnedUi.Add((img, selected ? "slot_sel" : "slot", null, null));
            return go;
        }

        private Button CreateThemedButton(Transform parent, string label, float minX, float minY, float maxX, float maxY,
            Sprite sprite, Color fg, out Text textComp, int fontSize = 14)
        {
            var go = CreateNormBox("Btn_" + label, parent, minX, minY, maxX, maxY, Color.white);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = SilkroadSlicePpuMult;
            img.raycastTarget = true;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            textComp = CreateNormText(go.transform, label, 0.05f, 0.08f, 0.95f, 0.92f, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold, 8, fontSize + 6);
            if (fg.r + fg.g + fg.b > 1.2f) SilkroadTheme.ApplyHudTextStyle(textComp, false);

            string role = null;
            if (label == "X") role = "btn_close";
            else if (sprite == SilkroadTheme.GoldButtonSprite) role = "btn_gold";
            else if (sprite == SilkroadTheme.DarkButtonSprite) role = "btn_dark";
            else if (sprite == SilkroadTheme.RedButtonSprite) role = "btn_red";
            else if (sprite == SilkroadTheme.TabActiveSprite) role = "tab_on";
            else if (sprite == SilkroadTheme.TabIdleSprite) role = "tab_off";
            if (role != null)
            {
                _skinnedUi.Add((img, role, textComp, btn));
                ApplyRoleSkin(img, role, textComp, btn);
            }
            return btn;
        }

        private InputField CreateNormInputField(Transform parent, string placeholder, bool password, float minX, float minY, float maxX, float maxY)
        {
            var go = CreateOrnateSlot("Input_" + placeholder, parent, minX, minY, maxX, maxY, false);
            var bg = go.GetComponent<Image>();
            bg.raycastTarget = true;
            _skinnedUi.Add((bg, "input", null, null));
            if (SilkroadTheme.InputBoxSprite != null) ApplyRoleSkin(bg, "input", null, null);
            var input = go.AddComponent<InputField>();
            input.textComponent = CreateNormText(go.transform, string.Empty, 0.04f, 0.08f, 0.96f, 0.92f, 18, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Normal, 14, 24);
            input.placeholder = CreateNormText(go.transform, placeholder, 0.04f, 0.08f, 0.96f, 0.92f, 18, SilkroadTheme.MutedText, TextAnchor.MiddleLeft, FontStyle.Normal, 14, 24);
            input.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            return input;
        }

        private Toggle CreateNormToggle(Transform parent, string label, bool initial, float minX, float minY, float maxX, float maxY)
        {
            var go = new GameObject("Toggle_" + label);
            go.transform.SetParent(parent, false);
            SetAnchors(go.AddComponent<RectTransform>(), minX, minY, maxX, maxY);
            var toggle = go.AddComponent<Toggle>(); toggle.isOn = initial;
            var box = CreateOrnateSlot("Box", go.transform, 0f, 0.14f, 0.12f, 0.86f, false);
            box.GetComponent<Image>().raycastTarget = true;
            box.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            var asp = box.AddComponent<AspectRatioFitter>(); asp.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth; asp.aspectRatio = 1f;
            var check = CreateNormBox("Check", box.transform, 0.22f, 0.22f, 0.78f, 0.78f, SilkroadTheme.GoldBright).GetComponent<Image>();
            check.raycastTarget = false;
            CreateNormText(go.transform, label, 0.16f, 0f, 1f, 1f, 14, SilkroadTheme.MutedText, TextAnchor.MiddleLeft, FontStyle.Normal, 10, 18);
            toggle.targetGraphic = box.GetComponent<Image>(); toggle.graphic = check;
            return toggle;
        }

        private Button CreateNormButton(Transform parent, string label, float minX, float minY, float maxX, float maxY, Color bg, Color fg, out Text textComp)
        {
            Sprite chosen = bg.r > 0.55f && bg.g > 0.45f
                ? SilkroadTheme.GoldButtonSprite
                : bg.r > bg.b + 0.12f
                    ? SilkroadTheme.RedButtonSprite
                    : SilkroadTheme.DarkButtonSprite;
            return CreateThemedButton(parent, label, minX, minY, maxX, maxY, chosen, fg, out textComp, 15);
        }

        private (Image fill, Text label) CreateNormBar(Transform parent, Color fillColor, string text, float minX, float minY, float maxX, float maxY)
        {
            var bg = CreateNormBox("Bar", parent, minX, minY, maxX, maxY, Color.white);
            var bgImg = bg.GetComponent<Image>();
            bgImg.sprite = SilkroadTheme.GlossyBarTrackSprite;
            bgImg.type = Image.Type.Sliced;
            var fillImg = CreateNormBox("Fill", bg.transform, 0.01f, 0.08f, 0.99f, 0.92f, fillColor).GetComponent<Image>();
            fillImg.sprite = SilkroadTheme.GlossyBarSprite;
            fillImg.type = Image.Type.Sliced;
            Text lbl = string.IsNullOrEmpty(text) ? null : CreateNormText(bg.transform, text, 0.02f, 0f, 0.98f, 1f, 11, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 14);
            if (lbl != null) SilkroadTheme.ApplyHudTextStyle(lbl, true);
            return (fillImg, lbl);
        }

        private static void SetBarFill(Image fillImg, float pct)
        {
            if (fillImg == null) return;
            var rt = fillImg.rectTransform;
            rt.anchorMin = new Vector2(0.01f, 0.08f);
            rt.anchorMax = new Vector2(Mathf.Lerp(0.01f, 0.99f, Mathf.Clamp01(pct)), 0.92f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private async void ApplyIconAsync(Image img, string relAssetPath, Text fallbackLabel, bool circular = false)
        {
            if (_cache == null || img == null || string.IsNullOrEmpty(relAssetPath)) return;
            var sprite = await _cache.LoadSpriteAsync(relAssetPath);
            if (sprite == null || img == null) return;
            img.sprite = circular ? SilkroadTheme.MakeCircularSprite(sprite) : sprite;
            img.color = Color.white;
            if (fallbackLabel != null) fallbackLabel.gameObject.SetActive(false);
        }

        private async void ApplyTintedIconAsync(Image img, string relAssetPath, Color tint)
        {
            if (_cache == null || img == null || string.IsNullOrEmpty(relAssetPath)) return;
            var sprite = await _cache.LoadSpriteAsync(relAssetPath);
            if (sprite == null || img == null) return;
            img.sprite = sprite; img.color = tint;
        }

        private Button CreateCircularIconButton(Transform parent, string name, string label,
            float minX, float minY, float maxX, float maxY, Color bg, Color ringColor, Color fg, int fontSize, string iconRelPath, Action onClick, out Image iconImg)
        {
            var zone = CreateNormBox(name + "_Zone", parent, minX, minY, maxX, maxY, Color.clear);
            var go = CreateNormBox(name, zone.transform, 0f, 0f, 1f, 1f, bg);
            var img = go.GetComponent<Image>();
            img.sprite = SilkroadTheme.OrnateCirclePlateSprite;
            img.raycastTarget = true;
            var asp = go.AddComponent<AspectRatioFitter>(); asp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; asp.aspectRatio = 1f;
            var btn = go.AddComponent<Button>(); btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            // CRITICAL Run #35: Hollow gold ring renders BEHIND Label and Icon (sibling index 0!)
            var ring = CreateNormBox("Ring", go.transform, 0f, 0f, 1f, 1f, SilkroadTheme.SkillWheelSlotSprite != null ? Color.white : ringColor).GetComponent<Image>();
            ring.sprite = SilkroadTheme.SkillWheelSlotSprite != null ? SilkroadTheme.SkillWheelSlotSprite : SilkroadTheme.OrnateCircleMedallionSprite;
            ring.raycastTarget = false;
            ring.transform.SetAsFirstSibling();
            Text lbl = CreateNormText(go.transform, label, 0.14f, 0.16f, 0.86f, 0.84f, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold, 7, fontSize + 4);
            SilkroadTheme.ApplyHudTextStyle(lbl, true);
            iconImg = CreateNormBox("Icon", go.transform, 0.16f, 0.16f, 0.84f, 0.84f, Color.clear).GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            if (name.StartsWith("SkillSlot_") || name == "BtnHpPot" || name == "BtnMpPot" || name == "BtnLOOT" || name == "AttackButton")
                _skillWheelRings.Add(ring);
            if (!string.IsNullOrEmpty(iconRelPath)) ApplyIconAsync(iconImg, iconRelPath, lbl);
            return btn;
        }

        private static Sprite CreateCircleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float r = (size - 2) * 0.5f; Vector2 c = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01((r - Vector2.Distance(new Vector2(x, y), c)) + 0.5f) * 255f));
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateRingSprite(int size, float thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float outer = (size - 2) * 0.5f, inner = outer * (1f - Mathf.Clamp(thickness, 0.02f, 0.45f));
            Vector2 c = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01((outer - d) + 0.5f) * Mathf.Clamp01((d - inner) + 0.5f) * 255f));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite GetEquipmentSilhouetteSprite(string silKey)
        {
            switch (silKey)
            {
                case "slot_weapon": return SilkroadTheme.EqWeaponSil;
                case "slot_shield": return SilkroadTheme.EqShieldSil;
                case "slot_head": return SilkroadTheme.EqHelmSil;
                case "slot_shoulder": return SilkroadTheme.EqShoulderSil;
                case "slot_chest": return SilkroadTheme.EqMailSil;
                case "slot_gloves": return SilkroadTheme.EqGauntletSil;
                case "slot_pants": return SilkroadTheme.EqPantsSil;
                case "slot_boots": return SilkroadTheme.EqBootsSil;
                case "slot_earring": return SilkroadTheme.EqEarringSil;
                case "slot_necklace": return SilkroadTheme.EqNecklaceSil;
                case "slot_ring_l": return SilkroadTheme.EqLRingSil;
                case "slot_ring_r": return SilkroadTheme.EqRRingSil;
                case "slot_dress": return SilkroadTheme.EqDressSil;
                default: return null;
            }
        }

        private static void AddOutline(GameObject go, Color color, float thickness)
        {
            var o = go.AddComponent<Outline>(); o.effectColor = color; o.effectDistance = new Vector2(thickness, -thickness);
        }

        #endregion
    }

    /// <summary>
    /// Lightweight pointer drag handler for rotating CharacterPreview3D on Select/Create screens.
    /// </summary>
    public class PreviewDragHandler : MonoBehaviour, IDragHandler
    {
        public CharacterPreview3D Preview;
        public void OnDrag(PointerEventData eventData)
        {
            if (Preview != null)
                Preview.AddYaw(-eventData.delta.x * 0.45f);
        }
    }

    /// <summary>
    /// Rotates the live 3D hero standing directly on Jangan Town Plaza during Character Select / Create.
    /// Falls back to CharacterPreview3D before base pack finishes downloading.
    /// </summary>
    public class LobbyHeroDragHandler : MonoBehaviour, IDragHandler
    {
        public WorldManager World;
        public CharacterPreview3D FallbackPreview;
        public void OnDrag(PointerEventData eventData)
        {
            if (World != null && World.LobbyStage != WorldManager.LobbyStageMode.Off)
                World.AddLobbyHeroYaw(-eventData.delta.x * 0.45f);
            else if (FallbackPreview != null)
                FallbackPreview.AddYaw(-eventData.delta.x * 0.45f);
        }
    }
}
