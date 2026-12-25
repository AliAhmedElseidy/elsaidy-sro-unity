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
        private static readonly Color ColBg = new Color(0.05f, 0.07f, 0.10f, 1f);
        private static readonly Color ColPanel = new Color(0.09f, 0.12f, 0.17f, 0.92f);
        private static readonly Color ColInput = new Color(0.13f, 0.17f, 0.23f, 0.96f);
        private static readonly Color ColGold = new Color(0.722f, 0.596f, 0.345f, 1f);
        private static readonly Color ColGoldBright = new Color(0.95f, 0.80f, 0.42f, 1f);
        private static readonly Color ColGoldDim = new Color(0.45f, 0.37f, 0.22f, 0.85f);
        private static readonly Color ColText = new Color(0.94f, 0.93f, 0.89f, 1f);
        private static readonly Color ColMuted = new Color(0.65f, 0.68f, 0.72f, 1f);
        private static readonly Color ColHp = new Color(0.78f, 0.20f, 0.22f, 1f);
        private static readonly Color ColMp = new Color(0.18f, 0.45f, 0.84f, 1f);
        private static readonly Color ColBarBg = new Color(0.06f, 0.08f, 0.11f, 0.95f);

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
        private bool _waitingForCenterChunk;
        private bool _enteringFadingOut;
        private float _enteringFadeHold;
        private float _enteringFadeAlpha;

        // Patcher widgets
        private Text _patcherStatusText;
        private Image _patcherFill;
        private bool _patcherCancelled;
        private bool _patcherRunning;

        // Login widgets
        private Text _loginTitle;
        private InputField _userInput;
        private InputField _passInput;
        private InputField _emailInput;
        private InputField _answerInput;
        private Toggle _rememberToggle;
        private Button _modeToggleBtn;
        private Text _modeToggleText;
        private Button _submitBtn;
        private Text _submitText;
        private Button _resumeBtn;
        private Text _serverStatusText;
        private Text _loginStatusText;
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

        // Char select widgets (with live 3D preview)
        private RawImage _csPreviewRaw;
        private RectTransform _charListBox;
        private Text _charStatusText;
        private string _selectedCharId;
        private string _selectedCharName;
        private string _pendingDeleteConfirmId;
        private readonly List<GameObject> _charRows = new List<GameObject>();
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

        // Top-Left HUD (cohesive Media.pk2-styled player unit frame)
        private Image _playerFrameBg;
        private Image _hudPortraitImg;
        private Text _camModeText;
        private Text _zerkBtnText;
        private readonly Image[] _zerkOrbImgs = new Image[5];
        private Text _hudNameLv;
        private Image _hudHpFill;
        private Text _hudHpText;
        private Image _hudMpFill;
        private Text _hudMpText;
        private RectTransform _buffRowArea;
        private readonly List<GameObject> _buffIcons = new List<GameObject>();

        // Target frame + Auto-Walk status pill
        private GameObject _targetBar;
        private Image _targetFrameBg;
        private Image _loginCardBg;
        private Text _targetName;
        private GameObject _targetHpBarRoot;
        private Image _targetHpFill;
        private GameObject _npcTalkBtn;
        private GameObject _autoWalkPill;
        private Text _autoWalkText;

        // Minimap + right utilities (real-time circular scrolling Silkroad map — zero Mask!)
        private Text _hudZoneCoords;
        private RectTransform _minimapArea;
        private Image _minimapMapImg;
        private RectTransform _minimapSelfArrow;
        private Color32[] _miniTownSrc;
        private int _miniTownW, _miniTownH;
        private Color32[] _townSrc;
        private int _townW, _townH;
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
        private Text _sfxBtnText;
        private Image _zerkBtnBg;
        private Image _zerkBtnRing;

        // Bottom-left EXP + Bottom-right hotbar (4 pages x 8 slots persisted in PlayerPrefs)
        private Text _hudExpLabel;
        private Image _hudExpFill;
        private Text _hpPotQtyText;
        private Text _mpPotQtyText;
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
                _ws.OnAuthOk += _ => ShowToast("Authenticated — loading Jangan...");
                _ws.OnZoneInit += dto =>
                {
                    ShowScreen(ScreenMode.Hud);
                    if (dto != null && _janganLoader != null && _janganLoader.SupportsZone(dto.zoneId))
                        BeginEnteringFade();
                };
                _ws.OnChatRecv += HandleChatRecv;
                _ws.OnChatPm += HandleChatPm;
                _ws.OnDisconnected += reason =>
                {
                    if (_hudPanel != null && _hudPanel.activeSelf)
                    {
                        ShowScreen(ScreenMode.CharSelect);
                        SetCharStatus($"Disconnected: {reason}");
                    }
                };
            }

            LoadLobbyArtAsync();
            SilkroadTheme.LoadMediaPk2SpritesAsync(_cache, ApplyMediaPk2Skins);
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
            }
            if (_ws != null)
            {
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
                if (_enteringFadeHold <= 0f || (_janganLoader != null && _janganLoader.CenterChunkReady))
                {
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
                float zoom = 1.06f + Mathf.Sin(Time.unscaledTime * 0.08f) * 0.04f;
                _lobbyArtRt.localScale = new Vector3(zoom, zoom, 1f);
            }

            if (_hudPanel != null && _hudPanel.activeSelf)
            {
                UpdateFloatingDamage(dt);

                _cdTickTimer += dt;
                if (_cdTickTimer >= 0.25f)
                {
                    _cdTickTimer = 0f;
                    UpdateSkillCooldownTexts();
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
            if (_backdrop != null) _backdrop.SetActive(!isHud);
            _loginPanel.SetActive(mode == ScreenMode.Login);
            if (_patcherPanel != null) _patcherPanel.SetActive(mode == ScreenMode.Patcher);
            _charPanel.SetActive(mode == ScreenMode.CharSelect);
            if (_createCharPanel != null) _createCharPanel.SetActive(mode == ScreenMode.CreateChar);
            if (_staticHudRoot != null) _staticHudRoot.gameObject.SetActive(isHud);
            if (_dynamicHudRoot != null) _dynamicHudRoot.gameObject.SetActive(isHud);
            if (!isHud)
            {
                LoadLobbyArtAsync(mode == ScreenMode.CharSelect || mode == ScreenMode.CreateChar
                    ? "ui/sro_art/charselect_bg.jpg"
                    : "ui/sro_art/login_bg.jpg");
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
                SilkroadTheme.LoadMediaPk2SpritesAsync(_cache, ApplyMediaPk2Skins);
                if (_miniTownSrc == null || _townSrc == null)
                    LoadMinimapSourceMapsAsync();
                RefreshHotbarVisuals();
                RefreshHud();
            }
        }

        private void CheckServerStatus()
        {
            if (_api == null) return;
            _serverStatusText.text = "SILKROAD MOBILE  •  Connecting...";
            _api.GetServerStatus((ok, res, _) =>
            {
                _serverStatusText.text = (ok && res != null)
                    ? $"● {res.status.ToUpperInvariant()}  |  {res.online} online"
                    : "● Offline / unreachable";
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

            var vig = CreateNormBox("Vignette", _backdrop.transform, 0f, 0f, 1f, 1f, new Color(0.04f, 0.05f, 0.08f, 0.62f));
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
            _loginPanel = CreateNormBox("LoginPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);
            _loginPanel.GetComponent<Image>().raycastTarget = false;

            CreateNormText(_loginPanel.transform, "ELSAIDY — SILKROAD MOBILE", 0.03f, 0.91f, 0.50f, 0.97f,
                16, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 11, 20);
            CreateNormText(_loginPanel.transform, $"v{BuildInfo.VersionName}", 0.85f, 0.91f, 0.97f, 0.97f,
                12, SilkroadTheme.MutedText, TextAnchor.MiddleRight, FontStyle.Normal, 9, 15);
            _loginUpdateBtn = CreateThemedButton(_loginPanel.transform, "UPDATE AVAILABLE", 0.54f, 0.905f, 0.835f, 0.975f,
                SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _loginUpdateBtnText, 12);
            _loginUpdateBtn.onClick.AddListener(StartAppUpdateDownloadAsync);
            _loginUpdateBtn.gameObject.SetActive(false);

            _loginUpdateBarRoot = CreateOrnateSlot("LoginUpdateBar", _loginPanel.transform, 0.26f, 0.025f, 0.74f, 0.105f, true);
            _loginUpdateStatus = CreateNormText(_loginUpdateBarRoot.transform, string.Empty, 0.03f, 0.44f, 0.97f, 0.96f,
                11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);
            SilkroadTheme.ApplyHudTextStyle(_loginUpdateStatus, false);
            (_loginUpdateBarFill, _) = CreateNormBar(_loginUpdateBarRoot.transform, SilkroadTheme.GoldMain, string.Empty, 0.03f, 0.10f, 0.97f, 0.40f);
            SetBarFill(_loginUpdateBarFill, 0f);
            _loginUpdateBarRoot.SetActive(false);

            var clearBtn = CreateThemedButton(_loginPanel.transform, "CLEAR CACHE", 0.80f, 0.03f, 0.97f, 0.10f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.MutedText, out _, 11);
            clearBtn.onClick.AddListener(() => { _cache?.ClearAllCache(); _loginStatusText.text = "Local cache cleared."; });

            // Classic Silkroad Login box anchored neatly in the lower-center over clean watermark-free login_bg.jpg
            var card = CreateOrnatePanel("Card", _loginPanel.transform, 0.27f, 0.04f, 0.73f, 0.58f, true);
            _loginCardBg = card.GetComponent<Image>();
            _loginTitle = CreateOrnateHeader(card.transform, "ELSAIDY • ONLINE", 0.025f, 0.82f, 0.975f, 0.965f);
            _serverStatusText = CreateNormText(card.transform, "● Connecting...", 0.06f, 0.72f, 0.94f, 0.81f,
                12, SilkroadTheme.MutedText, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 16);
            SilkroadTheme.ApplyHudTextStyle(_serverStatusText, false);

            _userInput = CreateNormInputField(card.transform, "User ID", false, 0.06f, 0.58f, 0.94f, 0.72f);
            _passInput = CreateNormInputField(card.transform, "Password", true, 0.06f, 0.40f, 0.94f, 0.54f);
            _passInput.onEndEdit.AddListener(HandlePasswordEndEdit);
            _emailInput = CreateNormInputField(card.transform, "Email", false, 0.06f, 0.36f, 0.94f, 0.48f);
            _answerInput = CreateNormInputField(card.transform, "Security Answer", false, 0.06f, 0.22f, 0.94f, 0.34f);

            _rememberToggle = CreateNormToggle(card.transform, "Remember me", true, 0.06f, 0.29f, 0.56f, 0.37f);
            _resumeBtn = CreateNormButton(card.transform, "RESUME", 0.60f, 0.29f, 0.94f, 0.37f, ColInput, ColGold, out _);
            _resumeBtn.onClick.AddListener(OnResumeSessionClicked);

            _submitBtn = CreateNormButton(card.transform, "LOGIN", 0.06f, 0.12f, 0.48f, 0.26f, ColGold, new Color(0.08f, 0.09f, 0.11f), out _submitText);
            _submitBtn.onClick.AddListener(OnSubmitAuthClicked);
            _modeToggleBtn = CreateNormButton(card.transform, "REGISTER", 0.52f, 0.12f, 0.94f, 0.26f, ColInput, ColGold, out _modeToggleText);
            _modeToggleBtn.onClick.AddListener(ToggleAuthMode);

            _loginStatusText = CreateNormText(card.transform, string.Empty, 0.06f, 0.02f, 0.94f, 0.11f,
                14, ColGoldBright, TextAnchor.MiddleCenter, FontStyle.Normal, 10, 18);
            ApplyLoginModeLayout();
        }

        private void ApplyLoginModeLayout()
        {
            if (!_registerMode)
            {
                SetAnchors(_loginTitle.rectTransform, 0.06f, 0.84f, 0.94f, 0.96f);
                SetAnchors(_serverStatusText.rectTransform, 0.06f, 0.76f, 0.94f, 0.84f);
                SetAnchors(_userInput.GetComponent<RectTransform>(), 0.06f, 0.58f, 0.94f, 0.72f);
                SetAnchors(_passInput.GetComponent<RectTransform>(), 0.06f, 0.40f, 0.94f, 0.54f);
                _emailInput.gameObject.SetActive(false);
                _answerInput.gameObject.SetActive(false);
                _rememberToggle.gameObject.SetActive(true);
                UpdateResumeButtonVisibility();
                SetAnchors(_submitBtn.GetComponent<RectTransform>(), 0.06f, 0.12f, 0.48f, 0.26f);
                SetAnchors(_modeToggleBtn.GetComponent<RectTransform>(), 0.52f, 0.12f, 0.94f, 0.26f);
                SetAnchors(_loginStatusText.rectTransform, 0.06f, 0.02f, 0.94f, 0.11f);
                _submitText.text = "LOGIN";
                _modeToggleText.text = "REGISTER";
            }
            else
            {
                SetAnchors(_loginTitle.rectTransform, 0.06f, 0.86f, 0.94f, 0.96f);
                SetAnchors(_serverStatusText.rectTransform, 0.06f, 0.79f, 0.94f, 0.85f);
                SetAnchors(_userInput.GetComponent<RectTransform>(), 0.06f, 0.65f, 0.94f, 0.77f);
                SetAnchors(_passInput.GetComponent<RectTransform>(), 0.06f, 0.51f, 0.94f, 0.63f);
                SetAnchors(_emailInput.GetComponent<RectTransform>(), 0.06f, 0.37f, 0.94f, 0.49f);
                SetAnchors(_answerInput.GetComponent<RectTransform>(), 0.06f, 0.23f, 0.94f, 0.35f);
                _emailInput.gameObject.SetActive(true);
                _answerInput.gameObject.SetActive(true);
                _rememberToggle.gameObject.SetActive(false);
                _resumeBtn.gameObject.SetActive(false);
                SetAnchors(_submitBtn.GetComponent<RectTransform>(), 0.06f, 0.09f, 0.48f, 0.20f);
                SetAnchors(_modeToggleBtn.GetComponent<RectTransform>(), 0.52f, 0.09f, 0.94f, 0.20f);
                SetAnchors(_loginStatusText.rectTransform, 0.06f, 0.02f, 0.94f, 0.08f);
                _submitText.text = "CREATE";
                _modeToggleText.text = "BACK";
            }
        }

        private void UpdateResumeButtonVisibility()
        {
            if (_resumeBtn != null)
                _resumeBtn.gameObject.SetActive(!_registerMode && _api != null && _api.HasSavedSession);
        }

        private void BuildPatcherPanel()
        {
            _patcherPanel = CreateNormBox("PatcherPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);
            var card = CreateOrnatePanel("Card", _patcherPanel.transform, 0.22f, 0.26f, 0.78f, 0.74f, true);
            CreateOrnateHeader(card.transform, "ELSAIDY — SILKROAD MOBILE", 0.025f, 0.74f, 0.975f, 0.95f);
            _patcherStatusText = CreateNormText(card.transform, "Preparing Jangan v3 data pack...", 0.06f, 0.50f, 0.94f, 0.68f,
                14, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Normal, 10, 18);
            SilkroadTheme.ApplyHudTextStyle(_patcherStatusText, false);
            (_patcherFill, _) = CreateNormBar(card.transform, SilkroadTheme.GoldMain, string.Empty, 0.08f, 0.34f, 0.92f, 0.45f);
            SetBarFill(_patcherFill, 0f);
            var skipBtn = CreateThemedButton(card.transform, "SKIP", 0.38f, 0.08f, 0.62f, 0.24f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _);
            skipBtn.onClick.AddListener(() => { _patcherCancelled = true; ShowScreen(ScreenMode.CharSelect); LoadCharacters(); });
            _patcherPanel.SetActive(false);
        }

        private void BuildCharSelectPanel()
        {
            _charPanel = CreateNormBox("CharSelectPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);
            var card = CreateOrnatePanel("Card", _charPanel.transform, 0.08f, 0.08f, 0.92f, 0.92f, true);
            CreateOrnateHeader(card.transform, "SELECT CHARACTER", 0.02f, 0.875f, 0.98f, 0.975f);

            // Left column: live 3D CharacterPreview3D (equipped look, facing camera, drag-to-rotate)
            var csPrevBox = CreateOrnateSlot("SelectPreview3D", card.transform, 0.03f, 0.20f, 0.39f, 0.855f, true);
            var csSpot = CreateNormBox("Spotlight", csPrevBox.transform, 0.02f, 0.02f, 0.98f, 0.98f, Color.white).GetComponent<Image>();
            csSpot.sprite = SilkroadTheme.SpotlightBgSprite;
            var csRawGo = new GameObject("CsPreviewRaw");
            csRawGo.transform.SetParent(csPrevBox.transform, false);
            _csPreviewRaw = csRawGo.AddComponent<RawImage>();
            _csPreviewRaw.raycastTarget = true;
            if (_preview3D != null && _preview3D.Texture != null)
                _csPreviewRaw.texture = _preview3D.Texture;
            SetAnchors(_csPreviewRaw.rectTransform, 0.03f, 0.03f, 0.97f, 0.97f);
            var csDrag = csRawGo.AddComponent<PreviewDragHandler>();
            csDrag.Preview = _preview3D;
            var csHint = CreateNormText(csPrevBox.transform, "Drag to rotate", 0.06f, 0.02f, 0.94f, 0.10f,
                10, SilkroadTheme.MutedText, TextAnchor.MiddleCenter, FontStyle.Italic, 8, 12);
            SilkroadTheme.ApplyHudTextStyle(csHint, true);

            // Right column: character list
            _charListBox = CreateOrnateSlot("ListBox", card.transform, 0.41f, 0.20f, 0.97f, 0.855f, false).GetComponent<RectTransform>();

            var enterBtn = CreateThemedButton(card.transform, "ENTER WORLD", 0.03f, 0.06f, 0.33f, 0.17f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _);
            enterBtn.onClick.AddListener(OnEnterWorldClicked);
            var createBtn = CreateThemedButton(card.transform, "CREATE", 0.35f, 0.06f, 0.54f, 0.17f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _);
            createBtn.onClick.AddListener(() => ShowScreen(ScreenMode.CreateChar));
            var delBtn = CreateThemedButton(card.transform, "DELETE", 0.56f, 0.06f, 0.72f, 0.17f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _);
            delBtn.onClick.AddListener(OnDeleteCharClicked);
            var refreshBtn = CreateThemedButton(card.transform, "REFRESH", 0.74f, 0.06f, 0.86f, 0.17f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.IvoryText, out _, 12);
            refreshBtn.onClick.AddListener(LoadCharacters);
            var logoutBtn = CreateThemedButton(card.transform, "EXIT", 0.88f, 0.06f, 0.97f, 0.17f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 12);
            logoutBtn.onClick.AddListener(OnLogoutClicked);

            _charStatusText = CreateNormText(card.transform, string.Empty, 0.03f, 0.01f, 0.97f, 0.055f,
                13, SilkroadTheme.MutedText, TextAnchor.MiddleCenter, FontStyle.Normal, 9, 16);
        }

        private void BuildCreateCharPanel()
        {
            _createCharPanel = CreateNormBox("CreateCharPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);
            var card = CreateOrnatePanel("Card", _createCharPanel.transform, 0.12f, 0.08f, 0.88f, 0.92f, true);
            CreateOrnateHeader(card.transform, "CREATE CHARACTER", 0.02f, 0.88f, 0.98f, 0.975f);

            // Live 3D rotating Character + Weapon preview with spotlight backdrop
            var previewBox = CreateOrnateSlot("Preview3DBox", card.transform, 0.04f, 0.14f, 0.40f, 0.855f, true);
            var spotImg = CreateNormBox("Spotlight", previewBox.transform, 0.02f, 0.02f, 0.98f, 0.98f, Color.white).GetComponent<Image>();
            spotImg.sprite = SilkroadTheme.SpotlightBgSprite;
            var rawGo = new GameObject("PreviewRaw");
            rawGo.transform.SetParent(previewBox.transform, false);
            _ccPreviewRaw = rawGo.AddComponent<RawImage>();
            _ccPreviewRaw.raycastTarget = true;
            if (_preview3D != null && _preview3D.Texture != null)
                _ccPreviewRaw.texture = _preview3D.Texture;
            SetAnchors(_ccPreviewRaw.rectTransform, 0.03f, 0.03f, 0.97f, 0.97f);
            var ccDrag = rawGo.AddComponent<PreviewDragHandler>();
            ccDrag.Preview = _preview3D;
            var ccHint = CreateNormText(previewBox.transform, "Drag to rotate", 0.06f, 0.02f, 0.94f, 0.10f,
                10, SilkroadTheme.MutedText, TextAnchor.MiddleCenter, FontStyle.Italic, 8, 12);
            SilkroadTheme.ApplyHudTextStyle(ccHint, true);

            _ccNameInput = CreateNormInputField(card.transform, "Character Name", false, 0.44f, 0.72f, 0.96f, 0.84f);
            var raceBtn = CreateThemedButton(card.transform, "RACE: CHINESE", 0.44f, 0.58f, 0.69f, 0.69f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _ccRaceText, 12);
            raceBtn.onClick.AddListener(() => { _ccRace = _ccRace == "chinese" ? "european" : "chinese"; _ccStyleIdx = 0; _ccWeaponIdx = 0; RefreshCreateCharUi(); });
            var genderBtn = CreateThemedButton(card.transform, "GENDER: MALE", 0.71f, 0.58f, 0.96f, 0.69f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _ccGenderText, 12);
            genderBtn.onClick.AddListener(() => { _ccGender = _ccGender == "male" ? "female" : "male"; _ccStyleIdx = 0; RefreshCreateCharUi(); });

            CreateThemedButton(card.transform, "<", 0.44f, 0.44f, 0.51f, 0.55f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _)
                .onClick.AddListener(() => { _ccStyleIdx--; RefreshCreateCharUi(); });
            _ccStyleText = CreateNormText(card.transform, "Style", 0.52f, 0.44f, 0.88f, 0.55f, 13, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 16);
            CreateThemedButton(card.transform, ">", 0.89f, 0.44f, 0.96f, 0.55f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _)
                .onClick.AddListener(() => { _ccStyleIdx++; RefreshCreateCharUi(); });

            var armorBtn = CreateThemedButton(card.transform, "ARMOR: HEAVY", 0.44f, 0.30f, 0.69f, 0.41f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.IvoryText, out _ccArmorText, 12);
            armorBtn.onClick.AddListener(() => { _ccArmorIdx = (_ccArmorIdx + 1) % ArmorClasses.Length; RefreshCreateCharUi(); });
            CreateThemedButton(card.transform, "<", 0.71f, 0.30f, 0.76f, 0.41f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _)
                .onClick.AddListener(() => { _ccWeaponIdx--; RefreshCreateCharUi(); });
            _ccWeaponText = CreateNormText(card.transform, "sword", 0.77f, 0.30f, 0.90f, 0.41f, 12, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 15);
            CreateThemedButton(card.transform, ">", 0.91f, 0.30f, 0.96f, 0.41f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _)
                .onClick.AddListener(() => { _ccWeaponIdx++; RefreshCreateCharUi(); });

            CreateThemedButton(card.transform, "CREATE", 0.44f, 0.14f, 0.69f, 0.26f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _)
                .onClick.AddListener(OnSubmitCreateCharClicked);
            CreateThemedButton(card.transform, "BACK", 0.71f, 0.14f, 0.96f, 0.26f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => { ShowScreen(ScreenMode.CharSelect); LoadCharacters(); });

            _ccStatusText = CreateNormText(card.transform, string.Empty, 0.04f, 0.03f, 0.96f, 0.11f,
                13, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Normal, 9, 16);
            _createCharPanel.SetActive(false);
        }

        private void BuildHudPanel()
        {
            // World-projected layer on DynamicHudCanvas (nameplates & floating combat numbers — zero GraphicRaycaster)
            var wl = CreateNormBox("WorldUiLayer", _dynamicHudRoot, 0f, 0f, 1f, 1f, Color.clear);
            _worldUiLayer = wl.GetComponent<RectTransform>();
            BuildNameplateAndDamagePools();

            // 1. COHESIVE TOP-LEFT PLAYER UNIT FRAME (authentic Media.pk2 pmi_window style, fallback ornate frame)
            var frameGo = CreateOrnatePanel("PlayerUnitFrame", _staticHudRoot, 0.010f, 0.775f, 0.292f, 0.980f, false);
            _playerFrameBg = frameGo.GetComponent<Image>();
            _playerFrameBg.color = new Color(1f, 1f, 1f, 0.92f);

            var pZone = CreateNormBox("PortMedallionZone", _staticHudRoot, 0.014f, 0.808f, 0.106f, 0.972f, Color.clear);
            var pCirc = CreateNormBox("Portrait", pZone.transform, 0f, 0f, 1f, 1f, Color.white);
            var pImg = pCirc.GetComponent<Image>();
            pImg.sprite = SilkroadTheme.OrnateCirclePlateSprite;
            pImg.raycastTarget = true; // interactive: tap opens 3D CHAR modal
            var pAsp = pCirc.AddComponent<AspectRatioFitter>();
            pAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            pAsp.aspectRatio = 1f;
            var pBtn = pCirc.AddComponent<Button>();
            pBtn.targetGraphic = pImg;
            pBtn.onClick.AddListener(ToggleChar3dModal);
            _hudPortraitImg = CreateNormBox("Img", pCirc.transform, 0.14f, 0.14f, 0.86f, 0.86f, Color.clear).GetComponent<Image>();
            _hudPortraitImg.preserveAspect = true;
            var pRing = CreateNormBox("Ring", pCirc.transform, 0f, 0f, 1f, 1f, Color.white).GetComponent<Image>();
            pRing.sprite = SilkroadTheme.OrnateCircleMedallionSprite;

            // 5 glowing crystal Zerk Orbs neatly nested along the bottom-left/bottom edge of the unit frame
            (float ox, float oy)[] orbOffsets =
            {
                (0.018f, 0.782f), (0.042f, 0.780f), (0.066f, 0.780f), (0.090f, 0.782f), (0.114f, 0.786f)
            };
            for (int i = 0; i < 5; i++)
            {
                var orbZone = CreateNormBox($"ZerkOrbZone_{i}", _dynamicHudRoot, orbOffsets[i].ox, orbOffsets[i].oy, orbOffsets[i].ox + 0.020f, orbOffsets[i].oy + 0.034f, Color.clear);
                var orb = CreateNormBox($"ZerkOrb_{i}", orbZone.transform, 0f, 0f, 1f, 1f, Color.white).GetComponent<Image>();
                orb.sprite = SilkroadTheme.ZerkOrbEmptySprite;
                var oAsp = orb.gameObject.AddComponent<AspectRatioFitter>();
                oAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                oAsp.aspectRatio = 1f;
                _zerkOrbImgs[i] = orb;
            }

            // Name + gold Lv badge and glossy slim HP/MP bars nested cleanly inside the unit frame
            _hudNameLv = CreateNormText(_dynamicHudRoot, "Player  Lv.1", 0.106f, 0.916f, 0.284f, 0.970f,
                13, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 17);
            SilkroadTheme.ApplyHudTextStyle(_hudNameLv, true);

            (_hudHpFill, _hudHpText) = CreateNormBar(_dynamicHudRoot, SilkroadTheme.CrimsonHp, "HP 0/0", 0.106f, 0.862f, 0.282f, 0.912f);
            (_hudMpFill, _hudMpText) = CreateNormBar(_dynamicHudRoot, SilkroadTheme.SapphireMp, "MP 0/0", 0.106f, 0.808f, 0.268f, 0.854f);

            // Active Buff icon row neatly below the unit frame
            _buffRowArea = CreateNormBox("BuffRow", _dynamicHudRoot, 0.016f, 0.718f, 0.210f, 0.770f, Color.clear).GetComponent<RectTransform>();

            // 2. TOP-CENTER TARGET FRAME (authentic Media.pk2 tw_type1 style) + NPC TALK/OPEN + Auto-Walk Pill
            _targetBar = CreateOrnatePanel("TargetBar", _dynamicHudRoot, 0.375f, 0.882f, 0.625f, 0.980f, false);
            _targetFrameBg = _targetBar.GetComponent<Image>();
            _targetName = CreateNormText(_targetBar.transform, "Target", 0.06f, 0.48f, 0.94f, 0.92f,
                13, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 17);
            SilkroadTheme.ApplyHudTextStyle(_targetName, true);
            (_targetHpFill, _) = CreateNormBar(_targetBar.transform, SilkroadTheme.CrimsonHp, string.Empty, 0.06f, 0.13f, 0.94f, 0.44f);
            _targetHpBarRoot = _targetHpFill.transform.parent.gameObject;
            _targetBar.SetActive(false);

            var talkBtn = CreateThemedButton(_staticHudRoot, "TALK / OPEN", 0.42f, 0.802f, 0.58f, 0.870f,
                SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 13);
            talkBtn.onClick.AddListener(() => { if (_world.SelectedTarget != null) _world.RequestOpenNpc(_world.SelectedTarget); });
            _npcTalkBtn = talkBtn.gameObject;
            _npcTalkBtn.SetActive(false);

            _autoWalkPill = CreateNormBox("AutoWalkPill", _dynamicHudRoot, 0.37f, 0.74f, 0.63f, 0.79f, Color.white);
            var awImg = _autoWalkPill.GetComponent<Image>();
            awImg.sprite = SilkroadTheme.TranslucentPillSprite;
            awImg.type = Image.Type.Sliced;
            _autoWalkText = CreateNormText(_autoWalkPill.transform, string.Empty, 0.04f, 0.06f, 0.96f, 0.94f,
                11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);
            SilkroadTheme.ApplyHudTextStyle(_autoWalkText, false);
            _autoWalkPill.SetActive(false);

            // 3. TOP-RIGHT: Translucent coords pill + ORNATE REAL JANGAN MINIMAP + Clean strip (≡ / F10 / INV / SKL) + AUTO / ⚙ / SLP / SFX
            var coordPill = CreateNormBox("CoordPill", _staticHudRoot, 0.758f, 0.928f, 0.930f, 0.980f, Color.white);
            var cpImg = coordPill.GetComponent<Image>();
            cpImg.sprite = SilkroadTheme.TranslucentPillSprite;
            cpImg.type = Image.Type.Sliced;
            _hudZoneCoords = CreateNormText(_dynamicHudRoot, "Jangan  X:0 Y:0", 0.762f, 0.928f, 0.926f, 0.980f,
                11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);
            SilkroadTheme.ApplyHudTextStyle(_hudZoneCoords, false);

            var mapZone = CreateNormBox("MinimapZone", _staticHudRoot, 0.775f, 0.652f, 0.928f, 0.922f, Color.clear);
            var mapCircle = CreateNormBox("Minimap", mapZone.transform, 0f, 0f, 1f, 1f, new Color(0.08f, 0.10f, 0.13f, 0.92f));
            var mapImg = mapCircle.GetComponent<Image>();
            mapImg.sprite = SilkroadTheme.CrispCircleSprite;
            mapImg.raycastTarget = true; // interactive: tap opens full parchment Silkroad Map
            var mapAsp = mapCircle.AddComponent<AspectRatioFitter>();
            mapAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; mapAsp.aspectRatio = 1f;
            var mapBtn = mapCircle.AddComponent<Button>();
            mapBtn.targetGraphic = mapImg;
            mapBtn.onClick.AddListener(ToggleZoneMapModal);

            // Live circular-masked Jangan map interior (DynamicHudCanvas so scrolling updates don't dirty StaticHudCanvas!)
            var mapDynZone = CreateNormBox("MinimapDynZone", _dynamicHudRoot, 0.775f, 0.652f, 0.928f, 0.922f, Color.clear);
            var mapDynCircle = CreateNormBox("MinimapDyn", mapDynZone.transform, 0f, 0f, 1f, 1f, Color.clear);
            var mapDynAsp = mapDynCircle.AddComponent<AspectRatioFitter>();
            mapDynAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; mapDynAsp.aspectRatio = 1f;
            _minimapArea = mapDynCircle.GetComponent<RectTransform>();

            _minimapMapImg = CreateNormBox("LiveMapTex", mapDynCircle.transform, 0.06f, 0.06f, 0.94f, 0.94f, Color.clear).GetComponent<Image>();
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

            // Gold player directional chevron at exact minimap center
            var arrowGo = CreateNormBox("SelfArrow", mapDynCircle.transform, 0.44f, 0.44f, 0.56f, 0.56f, Color.white);
            var arrowImg = arrowGo.GetComponent<Image>();
            arrowImg.sprite = SilkroadTheme.PlayerArrowSprite;
            _minimapSelfArrow = arrowGo.GetComponent<RectTransform>();

            // High-res ornate bronze-gold compass medallion bezel drawn ON TOP of the live circular map
            var mapRing = CreateNormBox("Bezel", mapDynCircle.transform, 0f, 0f, 1f, 1f, Color.white).GetComponent<Image>();
            mapRing.sprite = SilkroadTheme.OrnateCircleMedallionSprite;

            var nLbl = CreateNormText(mapDynCircle.transform, "N", 0.42f, 0.84f, 0.58f, 0.98f, 10, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 12);
            var sLbl = CreateNormText(mapDynCircle.transform, "S", 0.42f, 0.02f, 0.58f, 0.16f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 12);
            var eLbl = CreateNormText(mapDynCircle.transform, "E", 0.84f, 0.42f, 0.98f, 0.58f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 12);
            var wLbl = CreateNormText(mapDynCircle.transform, "W", 0.02f, 0.42f, 0.16f, 0.58f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 12);
            SilkroadTheme.ApplyHudTextStyle(nLbl, true);
            SilkroadTheme.ApplyHudTextStyle(sLbl, true);
            SilkroadTheme.ApplyHudTextStyle(eLbl, true);
            SilkroadTheme.ApplyHudTextStyle(wLbl, true);

            // Clean compact right-edge circular icon strip WITH crisp micro-labels below: MENU, MALL, BAG, SKL
            CreateCircularIconButton(_staticHudRoot, "BtnMENU", "≡", 0.942f, 0.896f, 0.990f, 0.974f, Color.white, SilkroadTheme.GoldBright, SilkroadTheme.GoldBright, 15, null, ToggleMenuDrawer, out _);
            AddMicroLabel(_staticHudRoot, "MENU", 0.936f, 0.874f, 0.996f, 0.898f);
            CreateCircularIconButton(_staticHudRoot, "BtnF10", "F10", 0.942f, 0.796f, 0.990f, 0.874f, new Color(1f, 0.90f, 0.70f, 1f), SilkroadTheme.GoldBright, SilkroadTheme.GoldBright, 9, "ui/underbar/ub_new_mall.png", ToggleMallModal, out _);
            AddMicroLabel(_staticHudRoot, "MALL", 0.936f, 0.774f, 0.996f, 0.798f);
            CreateCircularIconButton(_staticHudRoot, "BtnINV", "INV", 0.942f, 0.696f, 0.990f, 0.774f, Color.white, Color.white, SilkroadTheme.GoldBright, 8, "ui/underbar/ub_new_inventory.png", ToggleInvModal, out _);
            AddMicroLabel(_staticHudRoot, "BAG", 0.936f, 0.674f, 0.996f, 0.698f);
            CreateCircularIconButton(_staticHudRoot, "BtnSKL", "SKL", 0.942f, 0.596f, 0.990f, 0.674f, Color.white, Color.white, SilkroadTheme.GoldBright, 8, "ui/underbar/ub_new_skill.png", ToggleSkillModal, out _);
            AddMicroLabel(_staticHudRoot, "SKL", 0.936f, 0.574f, 0.996f, 0.598f);

            // Compact translucent utility row neatly tucked below the minimap WITH micro-labels: CAM, AUTO, CFG, SLP, SFX
            string camLbl = _controls != null ? _controls.GetCameraModeLabel() : "3D+";
            _lastCamLabel = camLbl;
            var camBtn = CreateCircularIconButton(_staticHudRoot, "BtnCAM", camLbl, 0.718f, 0.572f, 0.758f, 0.642f, Color.white, SilkroadTheme.GoldBright, SilkroadTheme.GoldBright, 9, null, () => _controls?.CycleCameraMode(), out _);
            _camModeText = camBtn.GetComponentInChildren<Text>();
            AddMicroLabel(_staticHudRoot, "CAM", 0.714f, 0.548f, 0.762f, 0.572f);

            var autoBtn = CreateCircularIconButton(_staticHudRoot, "BtnAUTO", "AUTO", 0.762f, 0.572f, 0.802f, 0.642f, Color.white, Color.white, SilkroadTheme.IvoryText, 8, "icons/act_autopotion.png", () => _world.ToggleAutoHunt(), out _);
            _autoBtnBg = autoBtn.GetComponent<Image>();
            _autoBtnRing = autoBtn.transform.Find("Ring")?.GetComponent<Image>();
            AddMicroLabel(_staticHudRoot, "AUTO", 0.758f, 0.548f, 0.806f, 0.572f);

            CreateCircularIconButton(_staticHudRoot, "BtnAUTOCFG", "⚙", 0.806f, 0.572f, 0.846f, 0.642f, Color.white, Color.white, SilkroadTheme.GoldBright, 11, null, ToggleAutoConfigModal, out _);
            AddMicroLabel(_staticHudRoot, "CFG", 0.802f, 0.548f, 0.850f, 0.572f);

            CreateCircularIconButton(_staticHudRoot, "BtnSLEEP", "SLP", 0.850f, 0.572f, 0.890f, 0.642f, Color.white, Color.white, SilkroadTheme.MutedText, 8, null, () => _sleepOverlay?.SetActive(true), out _);
            AddMicroLabel(_staticHudRoot, "SLP", 0.846f, 0.548f, 0.894f, 0.572f);

            var sfxBtn = CreateCircularIconButton(_staticHudRoot, "BtnSFX", "SFX", 0.894f, 0.572f, 0.934f, 0.642f, Color.white, Color.white, SilkroadTheme.MutedText, 8, null, () => _world.ToggleMute(), out _);
            _sfxBtnText = sfxBtn.GetComponentInChildren<Text>();
            AddMicroLabel(_staticHudRoot, "SFX", 0.890f, 0.548f, 0.938f, 0.572f);

            // 4. BOTTOM-LEFT: Sleek Translucent Glass Double-Ring Joystick + EXP label
            var joyZone = CreateNormBox("JoystickZone", _staticHudRoot, 0.022f, 0.056f, 0.178f, 0.335f, Color.clear);
            var joyBg = CreateNormBox("Joystick", joyZone.transform, 0f, 0f, 1f, 1f, new Color(0.08f, 0.10f, 0.15f, 0.28f));
            var joyImg = joyBg.GetComponent<Image>();
            joyImg.sprite = SilkroadTheme.OrnateCirclePlateSprite;
            joyImg.raycastTarget = true; // interactive joystick touch surface
            joyBg.GetComponent<RectTransform>().pivot = new Vector2(0f, 0f);
            var joyAsp = joyBg.AddComponent<AspectRatioFitter>();
            joyAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; joyAsp.aspectRatio = 1f;

            var joyOuter = CreateNormBox("OuterRing", joyBg.transform, 0f, 0f, 1f, 1f, new Color(0.90f, 0.76f, 0.44f, 0.62f)).GetComponent<Image>();
            joyOuter.sprite = SilkroadTheme.ThinRingSprite;
            var joyInnerRing = CreateNormBox("InnerGuide", joyBg.transform, 0.20f, 0.20f, 0.80f, 0.80f, new Color(0.90f, 0.76f, 0.44f, 0.22f)).GetComponent<Image>();
            joyInnerRing.sprite = SilkroadTheme.ThinRingSprite;

            var joyThumb = CreateNormBox("Handle", joyBg.transform, 0.32f, 0.32f, 0.68f, 0.68f, new Color(0.96f, 0.85f, 0.56f, 0.26f));
            joyThumb.GetComponent<Image>().sprite = SilkroadTheme.CrispCircleSprite;
            var joyThumbRing = CreateNormBox("ThumbRing", joyThumb.transform, 0f, 0f, 1f, 1f, new Color(0.98f, 0.85f, 0.52f, 0.82f)).GetComponent<Image>();
            joyThumbRing.sprite = SilkroadTheme.ThinRingSprite;

            var joyH = joyBg.AddComponent<JoystickPointerHandler>();
            joyH.Background = joyBg.GetComponent<RectTransform>();
            joyH.Handle = joyThumb.GetComponent<RectTransform>();
            joyH.OnInputChanged = (vec, active) => _controls.SetJoystickInput(vec, active);

            _hudExpLabel = CreateNormText(_dynamicHudRoot, "EXP 0.0%", 0.015f, 0.026f, 0.18f, 0.056f,
                10, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 12);
            SilkroadTheme.ApplyHudTextStyle(_hudExpLabel, true);

            // 5. BOTTOM-CENTER: Borderless Fading Chat (SROM Arabia / JOB SRO style — zero boxy rectangle!)
            CreateCircularIconButton(_staticHudRoot, "BtnChat", "CHAT", 0.204f, 0.044f, 0.250f, 0.126f,
                Color.white, Color.white, SilkroadTheme.GoldBright, 8, "icons/act_party.png", ToggleChatDrawer, out _);

            var chatBg = CreateNormBox("ChatFadeBg", _staticHudRoot, 0.254f, 0.032f, 0.605f, 0.175f, Color.white);
            chatBg.GetComponent<Image>().sprite = SilkroadTheme.ChatFadeSprite;
            _chatMiniLog = CreateNormText(_dynamicHudRoot, "<color=#f5d67a>[System]</color> Welcome to Elsaidy.", 0.264f, 0.040f, 0.592f, 0.165f,
                11, SilkroadTheme.IvoryText, TextAnchor.LowerLeft, FontStyle.Normal, 8, 13);
            _chatMiniLog.supportRichText = true;
            _chatMiniLog.horizontalOverflow = HorizontalWrapMode.Wrap;
            _chatMiniLog.verticalOverflow = VerticalWrapMode.Truncate;
            SilkroadTheme.ApplyHudTextStyle(_chatMiniLog, true);

            _toastText = CreateNormText(_dynamicHudRoot, string.Empty, 0.25f, 0.180f, 0.62f, 0.232f,
                15, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 10, 22);
            SilkroadTheme.ApplyHudTextStyle(_toastText, true);

            // 6. COMPACT ERGONOMIC METALLIC COMBAT CLUSTER (Bottom-Right, ~85% footprint)
            for (int p = 0; p < 4; p++)
            {
                int pageIdx = p;
                float x0 = 0.680f + p * 0.048f;
                var pb = CreateThemedButton(_staticHudRoot, $"F{p + 1}", x0, 0.296f, x0 + 0.043f, 0.346f,
                    p == _activeHotbarPage ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite,
                    p == _activeHotbarPage ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, out _, 10);
                pb.onClick.AddListener(() => { _activeHotbarPage = pageIdx; PlayerPrefs.SetInt("elsaidy_hb_page", pageIdx); RefreshHotbarVisuals(); });
                _pageTabBgs[p] = pb.GetComponent<Image>();
                _pageTabRings[p] = null;
            }

            CreateCircularIconButton(_staticHudRoot, "BtnHpPot", "HP", 0.680f, 0.214f, 0.724f, 0.286f,
                new Color(1f, 0.85f, 0.85f, 1f), SilkroadTheme.CrimsonHp, SilkroadTheme.IvoryText, 8, "icons/sro_item_hp_potion_02.png", () => _world.UseQuickHpPotion(), out _);
            _hpPotQtyText = CreateNormText(_dynamicHudRoot, "0", 0.692f, 0.214f, 0.724f, 0.244f, 9, SilkroadTheme.GoldBright, TextAnchor.LowerRight, FontStyle.Bold, 7, 11);
            SilkroadTheme.ApplyHudTextStyle(_hpPotQtyText, true);

            CreateCircularIconButton(_staticHudRoot, "BtnMpPot", "MP", 0.729f, 0.214f, 0.773f, 0.286f,
                new Color(0.85f, 0.92f, 1f, 1f), SilkroadTheme.SapphireMp, SilkroadTheme.IvoryText, 8, "icons/sro_item_mp_potion_02.png", () => _world.UseQuickMpPotion(), out _);
            _mpPotQtyText = CreateNormText(_dynamicHudRoot, "0", 0.741f, 0.214f, 0.773f, 0.244f, 9, SilkroadTheme.GoldBright, TextAnchor.LowerRight, FontStyle.Bold, 7, 11);
            SilkroadTheme.ApplyHudTextStyle(_mpPotQtyText, true);

            CreateCircularIconButton(_staticHudRoot, "BtnLOOT", "LOOT", 0.778f, 0.214f, 0.822f, 0.286f,
                Color.white, Color.white, SilkroadTheme.IvoryText, 7, "ui/cursors/pick.png", () => _world.LootNearest(), out _);
            CreateCircularIconButton(_staticHudRoot, "BtnTGT", "TGT", 0.827f, 0.214f, 0.871f, 0.286f,
                Color.white, Color.white, SilkroadTheme.GoldBright, 8, null, () => _world.SelectNearestMonster(), out _);

            for (int s = 0; s < 8; s++)
            {
                int slotIdx = s;
                int col = s % 4;
                int row = s / 4;
                float x0 = 0.680f + col * 0.049f;
                float y0 = row == 0 ? 0.126f : 0.044f;
                var sb = CreateCircularIconButton(_staticHudRoot, $"SkillSlot_{s}", $"{s + 1}",
                    x0, y0, x0 + 0.045f, y0 + 0.078f, Color.white, Color.white, SilkroadTheme.IvoryText, 10, null,
                    () => OnHotbarSlotClicked(slotIdx), out Image ico);
                _skillSlotIcons[s] = ico;
                _skillSlotLabels[s] = sb.GetComponentInChildren<Text>();
                _skillSlotCds[s] = CreateNormText(_dynamicHudRoot, string.Empty, x0, y0, x0 + 0.045f, y0 + 0.078f,
                    11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 15);
                SilkroadTheme.ApplyHudTextStyle(_skillSlotCds[s], true);
            }

            // Glowing Crystal ZERK orb button above ornate gold ATK medallion
            var zerkZone = CreateNormBox("BtnZERK_Zone", _staticHudRoot, 0.908f, 0.262f, 0.966f, 0.362f, Color.clear);
            var zerkGo = CreateNormBox("BtnZERK", zerkZone.transform, 0f, 0f, 1f, 1f, Color.white);
            _zerkBtnBg = zerkGo.GetComponent<Image>();
            _zerkBtnBg.sprite = SilkroadTheme.ZerkOrbEmptySprite;
            _zerkBtnBg.raycastTarget = true;
            var zAsp = zerkGo.AddComponent<AspectRatioFitter>(); zAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; zAsp.aspectRatio = 1f;
            var zBtn = zerkGo.AddComponent<Button>(); zBtn.targetGraphic = _zerkBtnBg;
            zBtn.onClick.AddListener(() => _world.ActivateZerk());
            _zerkBtnRing = CreateNormBox("Ring", zerkGo.transform, -0.06f, -0.06f, 1.06f, 1.06f, new Color(1f, 1f, 1f, 0.35f)).GetComponent<Image>();
            _zerkBtnRing.sprite = SilkroadTheme.OrnateCircleMedallionSprite;
            _zerkBtnText = CreateNormText(zerkGo.transform, "0/5", 0.12f, 0.18f, 0.88f, 0.82f, 9, SilkroadTheme.MutedText, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 12);
            SilkroadTheme.ApplyHudTextStyle(_zerkBtnText, true);

            var atkBtn = CreateCircularIconButton(_staticHudRoot, "AttackButton", "ATK", 0.882f, 0.044f, 0.986f, 0.244f,
                Color.white, Color.white, SilkroadTheme.GoldBright, 16, "icons/sro_item_sword01.png",
                () => _world.AttackCurrentOrNearest(), out _);
            atkBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);

            // Slim glossy bottom EXP bar
            var expBg = CreateNormBox("ExpBarBg", _staticHudRoot, 0f, 0f, 1f, 0.024f, Color.white).GetComponent<Image>();
            expBg.sprite = SilkroadTheme.GlossyBarTrackSprite; expBg.type = Image.Type.Sliced;
            var expDyn = CreateNormBox("ExpBarDyn", _dynamicHudRoot, 0f, 0f, 1f, 0.024f, Color.clear);
            _hudExpFill = CreateNormBox("Fill", expDyn.transform, 0f, 0.10f, 0f, 0.90f, SilkroadTheme.EmeraldExp).GetComponent<Image>();
            _hudExpFill.sprite = SilkroadTheme.GlossyBarSprite; _hudExpFill.type = Image.Type.Sliced;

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
            // stretches edge-to-edge with ZERO left-edge cutout strip or gap!
            Transform rootParent = _canvas != null ? _canvas.transform : _modalCanvasRoot;
            var overlayRt = CreateSubCanvas("EnteringJanganOverlayCanvas", rootParent, 90, true);
            _enteringFadeOverlay = overlayRt.gameObject;
            var bg = _enteringFadeOverlay.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.05f, 0.08f, 1f);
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

            var shade = CreateNormBox("LoadingShade", _enteringFadeOverlay.transform, 0f, 0f, 1f, 1f, new Color(0.02f, 0.03f, 0.06f, 0.48f));
            shade.GetComponent<Image>().raycastTarget = false;
            var tit = CreateNormText(_enteringFadeOverlay.transform, "ENTERING JANGAN...",
                0.20f, 0.14f, 0.80f, 0.25f, 28, ColGoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 16, 36);
            SilkroadTheme.ApplyHudTextStyle(tit, true);
            var sub = CreateNormText(_enteringFadeOverlay.transform, "Loading authentic Silkroad world & textures",
                0.20f, 0.07f, 0.80f, 0.14f, 14, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Normal, 10, 18);
            SilkroadTheme.ApplyHudTextStyle(sub, true);
            _enteringFadeOverlay.SetActive(false);
        }

        private void BeginEnteringFade()
        {
            if (_enteringFadeOverlay == null || _enteringFadeGroup == null) return;
            _enteringFadeOverlay.SetActive(true);
            _enteringFadeGroup.alpha = 1f;
            _enteringFadeAlpha = 1f;
            _enteringFadeHold = 2.5f;
            _waitingForCenterChunk = true;
            LoadEnteringArtAsync();
            _enteringFadingOut = false;
        }

        private void HandleCenterChunkReady()
        {
            if (_waitingForCenterChunk)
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
                rt.sizeDelta = new Vector2(128f, 28f);
                var lbl = CreateNormText(root.transform, string.Empty, 0f, 0.36f, 1f, 1f, 11, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);
                SilkroadTheme.ApplyHudTextStyle(lbl, true);
                var hpBg = CreateNormBox("HpBg", root.transform, 0.14f, 0.08f, 0.86f, 0.32f, Color.white);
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
            // Sensible starter defaults on F1 if completely empty
            if (string.IsNullOrEmpty(_hotbarSlots[0, 0]))
            {
                _hotbarSlots[0, 0] = "sword_smash_a";
                _hotbarSlots[0, 1] = "sword_chain_a";
                _hotbarSlots[0, 2] = "sword_geomgi_a";
                _hotbarSlots[0, 3] = "cold_gigongta_a";
                _hotbarSlots[0, 4] = "lightning_gigongta_a";
                _hotbarSlots[0, 5] = "fire_gigongta_a";
            }
        }

        private void AssignSkillToActiveSlot(int slotIdx, string groupId)
        {
            if (slotIdx < 0 || slotIdx >= 8) return;
            _hotbarSlots[_activeHotbarPage, slotIdx] = groupId ?? string.Empty;
            PlayerPrefs.SetString($"elsaidy_hb_{_activeHotbarPage}_{slotIdx}", _hotbarSlots[_activeHotbarPage, slotIdx]);
            PlayerPrefs.Save();
            RefreshHotbarVisuals();
            ShowToast($"Bound to F{_activeHotbarPage + 1}-{slotIdx + 1}");
        }

        private void OnHotbarSlotClicked(int slotIdx)
        {
            string grp = _hotbarSlots[_activeHotbarPage, slotIdx];
            if (!string.IsNullOrEmpty(grp))
                _world.CastSkillGroup(grp);
            else
                ToggleSkillModal();
        }

        private void RefreshHotbarVisuals()
        {
            for (int p = 0; p < 4; p++)
            {
                if (_pageTabBgs[p] != null)
                {
                    _pageTabBgs[p].sprite = p == _activeHotbarPage ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;
                    _pageTabBgs[p].color = Color.white;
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
                    _skillSlotIcons[s].color = Color.clear;
                    if (!string.IsNullOrEmpty(grp) && GameCatalogs.TryFindSkillByGroup(grp, out var def))
                        ApplyIconAsync(_skillSlotIcons[s], $"icons/{def.Icon}.png", _skillSlotLabels[s]);
                }
            }
        }

        private void UpdateSkillCooldownTexts()
        {
            if (_world == null) return;
            for (int s = 0; s < 8; s++)
            {
                if (_skillSlotCds[s] == null) continue;
                string grp = _hotbarSlots[_activeHotbarPage, s];
                int sec = 0;
                if (!string.IsNullOrEmpty(grp) && _world.SkillCooldowns.TryGetValue(grp, out float rem) && rem > 0.05f)
                    sec = Mathf.CeilToInt(rem);
                if (sec != _lastSlotCdSec[s])
                {
                    _lastSlotCdSec[s] = sec;
                    _skillSlotCds[s].text = sec > 0 ? sec.ToString() : string.Empty;
                }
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

        private void ToggleAuthMode() { _registerMode = !_registerMode; ApplyLoginModeLayout(); _loginStatusText.text = string.Empty; }

        private void OnSubmitAuthClicked()
        {
            string u = _userInput.text?.Trim(); string pw = _passInput.text;
            if (string.IsNullOrEmpty(u) || string.IsNullOrEmpty(pw)) { _loginStatusText.text = "Enter User ID and Password."; return; }
            if (_registerMode)
            {
                string em = _emailInput.text?.Trim(); string ans = _answerInput.text?.Trim();
                if (string.IsNullOrEmpty(em) || string.IsNullOrEmpty(ans)) { _loginStatusText.text = "Enter Email and Security Answer."; return; }
                _loginStatusText.text = "Registering...";
                _api.Register(u, pw, em, _defaultQuestionId, ans, (ok, _, err) =>
                {
                    if (!ok) { _loginStatusText.text = err ?? "Registration failed."; return; }
                    _registerMode = false; ApplyLoginModeLayout(); DoLogin(u, pw);
                });
            }
            else DoLogin(u, pw);
        }

        private void DoLogin(string u, string pw)
        {
            _loginStatusText.text = "Signing in...";
            _api.Login(u, pw, _rememberToggle.isOn, (ok, _, err) =>
            {
                if (!ok) { _loginStatusText.text = err ?? "Login failed."; return; }
                _loginStatusText.text = string.Empty; ProceedAfterAuth();
            });
        }

        private void OnResumeSessionClicked()
        {
            _loginStatusText.text = "Resuming session...";
            _api.RefreshSession(null, (ok, _, err) =>
            {
                if (!ok) { _loginStatusText.text = err ?? "Session expired."; UpdateResumeButtonVisibility(); return; }
                _loginStatusText.text = string.Empty; ProceedAfterAuth();
            });
        }

        private void ProceedAfterAuth()
        {
            if (_janganLoader != null && _cache != null && !_cache.HasStamp(JanganWorldLoader.PatchStampName))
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
                SilkroadTheme.LoadMediaPk2SpritesAsync(_cache, ApplyMediaPk2Skins);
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
            RefreshHud();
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
            // Immediately dress 3D preview in selected Armor (Heavy/Light/Clothes) + Weapon, facing camera!
            if (_preview3D != null) _preview3D.ShowSelection(styles[_ccStyleIdx], ArmorClasses[_ccArmorIdx], weapons[_ccWeaponIdx]);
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

        private void LoadCharacters()
        {
            SetCharStatus("Loading characters...");
            _api.ListCharacters((ok, chars, err) =>
            {
                foreach (var go in _charRows) Destroy(go);
                _charRows.Clear();
                if (!ok) { SetCharStatus(err ?? "Failed loading characters."); return; }
                if (chars == null || chars.Count == 0) { _selectedCharId = null; SetCharStatus("No characters yet. Tap CREATE."); return; }
                if (string.IsNullOrEmpty(_selectedCharId) || !chars.Exists(c => c.id == _selectedCharId)) _selectedCharId = chars[0].id;
                _selectedCharName = chars.Find(c => c.id == _selectedCharId)?.name;

                _loadedChars.Clear();
                if (chars != null) _loadedChars.AddRange(chars);

                int n = chars.Count;
                float padY = 0.04f, gapY = n <= 1 ? 0f : Mathf.Min(0.03f, 0.12f / n);
                float slotH = Mathf.Min(0.22f, (1f - padY * 2f - gapY * (n - 1)) / n);
                for (int i = 0; i < n; i++)
                {
                    var ch = chars[i];
                    float yMax = 1f - padY - i * (slotH + gapY);
                    string raceNice = string.Equals(ch.race, "european", StringComparison.OrdinalIgnoreCase) ? "European" : "Chinese";
                    string styleNice = FormatHumanStyleName(ch.style);
                    var btn = CreateNormButton(_charListBox, $"{ch.name}  —  Lv.{ch.level}\n{raceNice} • {styleNice}",
                        0.03f, yMax - slotH, 0.97f, yMax, ch.id == _selectedCharId ? ColGoldDim : ColPanel, ColText, out _);
                    string cid = ch.id, cname = ch.name;
                    btn.onClick.AddListener(() => { _selectedCharId = cid; _selectedCharName = cname; _pendingDeleteConfirmId = null; LoadCharacters(); });
                    _charRows.Add(btn.gameObject);
                }
                var sel = chars.Find(c => c.id == _selectedCharId);
                if (sel != null && _preview3D != null)
                {
                    string defWep = string.Equals(sel.race, "european", StringComparison.OrdinalIgnoreCase) ? "eu_sword" : "sword";
                    _preview3D.ShowSelection(sel.style, "heavy", defWep);
                }
                SetCharStatus($"{n} character(s) found.");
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

        private void OnLogoutClicked() { _ws.Disconnect(); _world.ClearWorld(); _api.Logout(_ => { _selectedCharId = null; ShowScreen(ScreenMode.Login); }); }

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
            var sp = await _cache.LoadSpriteAsync("ui/sro_art/loading_jangan.jpg");
            if (sp != null && _enteringArtImg != null) { _enteringArtImg.sprite = sp; _enteringArtImg.color = Color.white; }
        }

        private void HandleLoadingProgress(bool visible, float progress, string label)
        {
            if (_loadingOverlay == null) return;
            _loadingOverlay.SetActive(visible);
            if (!visible) return;
            if (_loadingText != null) _loadingText.text = $"{label} ({Mathf.RoundToInt(progress * 100f)}%)";
            SetBarFill(_loadingFill, progress);
        }

        private void RefreshHud()
        {
            if (_hudNameLv == null || _world == null) return;
            string nameLv = $"{_world.SelfName}  Lv.{_world.SelfLevel}";
            if (nameLv != _lastNameLvText) { _lastNameLvText = nameLv; _hudNameLv.text = nameLv; }
            if (_hudPortraitImg != null) ApplyIconAsync(_hudPortraitImg, GetPortraitPath(_world.SelfRace, _world.SelfGender), null);

            SetBarFill(_hudHpFill, Mathf.Clamp01((float)_world.SelfHp / Mathf.Max(1, _world.SelfMaxHp)));
            string hpTxt = $"HP {_world.SelfHp}/{_world.SelfMaxHp}";
            if (hpTxt != _lastHpText) { _lastHpText = hpTxt; _hudHpText.text = hpTxt; }

            SetBarFill(_hudMpFill, Mathf.Clamp01((float)_world.SelfMp / Mathf.Max(1, _world.SelfMaxMp)));
            string mpTxt = $"MP {_world.SelfMp}/{_world.SelfMaxMp}";
            if (mpTxt != _lastMpText) { _lastMpText = mpTxt; _hudMpText.text = mpTxt; }

            float xpPct = Mathf.Clamp01((float)_world.SelfXp / Mathf.Max(1f, _world.SelfXpToNext));
            if (_hudExpFill != null) _hudExpFill.rectTransform.anchorMax = new Vector2(xpPct, 0.92f);
            string expTxt = $"EXP {xpPct * 100f:F1}%";
            if (_hudExpLabel != null && expTxt != _lastExpText) { _lastExpText = expTxt; _hudExpLabel.text = expTxt; }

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

            // Buff icons row
            foreach (var go in _buffIcons) Destroy(go);
            _buffIcons.Clear();
            int bCount = Mathf.Min(4, _world.ActiveBuffs.Count);
            for (int i = 0; i < bCount; i++)
            {
                var b = _world.ActiveBuffs[i];
                var bx = CreateOrnateSlot($"Buff_{i}", _buffRowArea, i * 0.25f, 0f, i * 0.25f + 0.22f, 1f, true);
                var img = CreateNormBox("Ico", bx.transform, 0.12f, 0.12f, 0.88f, 0.88f, Color.clear).GetComponent<Image>();
                img.preserveAspect = true;
                if (GameCatalogs.TryFindSkillByGroup(b.groupId, out var sd))
                    ApplyIconAsync(img, $"icons/{sd.Icon}.png", null);
                _buffIcons.Add(bx);
            }

            // Target frame + TALK/OPEN button for friendly NPCs
            var target = _world.SelectedTarget;
            if (target != null && !target.Dead)
            {
                _targetBar.SetActive(true);
                bool isNpc = target.Kind == "npc";
                _targetHpBarRoot.SetActive(!isNpc);
                _npcTalkBtn.SetActive(isNpc);
                if (isNpc)
                {
                    _targetName.text = target.Name;
                    _targetName.color = new Color(0.55f, 0.98f, 0.72f);
                    SetAnchors(_targetName.rectTransform, 0.05f, 0.12f, 0.95f, 0.88f);
                }
                else
                {
                    _targetName.text = target.Level > 0 ? $"{target.Name}  Lv.{target.Level}" : target.Name;
                    _targetName.color = ColText;
                    SetAnchors(_targetName.rectTransform, 0.05f, 0.48f, 0.95f, 0.93f);
                    SetBarFill(_targetHpFill, Mathf.Clamp01((float)target.Hp / Mathf.Max(1, target.MaxHp)));
                }
            }
            else
            {
                _targetBar.SetActive(false);
                _npcTalkBtn.SetActive(false);
            }

            RefreshOpenModals();
        }

        private void RefreshHudCoords()
        {
            if (_world == null || _hudZoneCoords == null) return;
            Vector3 p = _world.SelfPosition;
            string zShort = string.IsNullOrEmpty(_world.ZoneName) ? "Jangan" : _world.ZoneName.Replace(" Province", "");
            string text = $"{zShort}  X:{Mathf.RoundToInt(p.x)} Y:{Mathf.RoundToInt(p.z)}";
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
            bool useMini = _miniTownSrc != null &&
                self.x >= MiniTownMinX + 40f && self.x <= MiniTownMaxX - 40f &&
                self.z >= MiniTownMinZ + 40f && self.z <= MiniTownMaxZ - 40f;

            Color32[] src = useMini ? _miniTownSrc : _townSrc;
            int sw = useMini ? _miniTownW : _townW;
            int sh = useMini ? _miniTownH : _townH;
            if (src == null || sw <= 2 || sh <= 2) return;

            float minX = useMini ? MiniTownMinX : TownMapMinX;
            float maxX = useMini ? MiniTownMaxX : TownMapMaxX;
            float minZ = useMini ? MiniTownMinZ : TownMapMinZ;
            float maxZ = useMini ? MiniTownMaxZ : TownMapMaxZ;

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
                float nx = dx / MinimapRangeMeters;
                float nz = dz / MinimapRangeMeters;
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
                f.Active = true; f.Age = 0f; f.Duration = 1.1f; f.WorldPos = worldPos;
                f.BaseColor = color; f.Label.text = text; f.Label.color = color; f.Label.gameObject.SetActive(true);
                return;
            }
        }

        private void UpdateNameplates()
        {
            Camera cam = _world != null ? _world.MainCamera : null;
            if (cam == null || _worldUiLayer == null) return;
            Vector3 self = _world.SelfPosition;
            int npUsed = 0;
            foreach (var kv in _world.Entities)
            {
                if (npUsed >= _nameplates.Count) break;
                var e = kv.Value;
                if (e == null || e.Dead || e.Id == _world.SelfEntityId || e.Kind == "ground_item") continue;
                if ((e.Position - self).sqrMagnitude > 42f * 42f) continue;
                Vector3 sp = cam.WorldToScreenPoint(e.Position + Vector3.up * 2.9f);
                if (sp.z <= 0.1f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(_worldUiLayer, sp, null, out Vector2 lp)) continue;
                // Clamp floating nameplates away from the top-right Minimap + right-edge icon strip
                float nx = sp.x / Mathf.Max(1f, Screen.width);
                float ny = sp.y / Mathf.Max(1f, Screen.height);
                if (nx > 0.72f && ny > 0.56f) continue;
                int slot = npUsed++;
                var np = _nameplates[slot];
                np.Rt.anchoredPosition = lp;
                if (_lastNameplateTexts[slot] != e.Name)
                {
                    _lastNameplateTexts[slot] = e.Name;
                    np.Label.text = e.Name;
                }
                np.Label.color = e.Kind == "npc" ? new Color(0.55f, 0.98f, 0.72f) : e.Kind == "player" ? new Color(0.65f, 0.85f, 1f) : new Color(1f, 0.86f, 0.72f);
                bool showHp = e.Kind == "monster" && e.MaxHp > 0;
                np.HpBg.SetActive(showHp);
                if (showHp) SetBarFill(np.HpFill, Mathf.Clamp01((float)e.Hp / Mathf.Max(1, e.MaxHp)));
                np.Root.SetActive(true);
            }
            for (int i = npUsed; i < _nameplates.Count; i++)
                if (_nameplates[i].Root.activeSelf) _nameplates[i].Root.SetActive(false);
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
            string col = string.Equals(dto.ch, "system", StringComparison.OrdinalIgnoreCase) ? "#e5c87b" : "#f0eee6";
            string fixedText = ArabicFixer.Fix(dto.text ?? string.Empty);
            string fixedFrom = ArabicFixer.Fix(dto.from ?? string.Empty);
            string line = $"<color={col}>[{dto.ch}]</color> {fixedFrom}: {fixedText}";
            if (string.Equals(dto.ch, "system", StringComparison.OrdinalIgnoreCase)) { _chatSys.Add(line); if (_chatSys.Count > 30) _chatSys.RemoveAt(0); }
            _chatAll.Add(line); if (_chatAll.Count > 30) _chatAll.RemoveAt(0);
            RefreshChatViews();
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
            img.raycastTarget = raycastTarget;
            return go;
        }

        private Text CreateOrnateHeader(Transform parent, string title, float minX, float minY, float maxX, float maxY)
        {
            var go = CreateNormBox("Header", parent, minX, minY, maxX, maxY, Color.white);
            var img = go.GetComponent<Image>();
            img.sprite = SilkroadTheme.OrnateHeaderSprite;
            img.type = Image.Type.Sliced;
            var txt = CreateNormText(go.transform, title, 0.04f, 0.06f, 0.96f, 0.94f, 18, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 11, 24);
            SilkroadTheme.ApplyHudTextStyle(txt, true);
            return txt;
        }

        private GameObject CreateOrnateSlot(string name, Transform parent, float minX, float minY, float maxX, float maxY, bool selected)
        {
            var go = CreateNormBox(name, parent, minX, minY, maxX, maxY, Color.white);
            var img = go.GetComponent<Image>();
            img.sprite = selected ? SilkroadTheme.OrnateSlotSelectedSprite : SilkroadTheme.OrnateSlotSprite;
            img.type = Image.Type.Sliced;
            return go;
        }

        private Button CreateThemedButton(Transform parent, string label, float minX, float minY, float maxX, float maxY,
            Sprite sprite, Color fg, out Text textComp, int fontSize = 14)
        {
            var go = CreateNormBox("Btn_" + label, parent, minX, minY, maxX, maxY, Color.white);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            textComp = CreateNormText(go.transform, label, 0.05f, 0.08f, 0.95f, 0.92f, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold, 8, fontSize + 6);
            if (fg.r + fg.g + fg.b > 1.2f) SilkroadTheme.ApplyHudTextStyle(textComp, false);
            return btn;
        }

        private InputField CreateNormInputField(Transform parent, string placeholder, bool password, float minX, float minY, float maxX, float maxY)
        {
            var go = CreateOrnateSlot("Input_" + placeholder, parent, minX, minY, maxX, maxY, false);
            go.GetComponent<Image>().raycastTarget = true;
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

        private async void ApplyIconAsync(Image img, string relAssetPath, Text fallbackLabel)
        {
            if (_cache == null || img == null || string.IsNullOrEmpty(relAssetPath)) return;
            var sprite = await _cache.LoadSpriteAsync(relAssetPath);
            if (sprite == null || img == null) return;
            img.sprite = sprite; img.color = Color.white;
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
            Text lbl = CreateNormText(go.transform, label, 0.14f, 0.16f, 0.86f, 0.84f, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold, 7, fontSize + 4);
            SilkroadTheme.ApplyHudTextStyle(lbl, true);
            iconImg = CreateNormBox("Icon", go.transform, 0.18f, 0.18f, 0.82f, 0.82f, Color.clear).GetComponent<Image>();
            iconImg.preserveAspect = true;
            var ring = CreateNormBox("Ring", go.transform, 0f, 0f, 1f, 1f, ringColor).GetComponent<Image>();
            ring.sprite = SilkroadTheme.OrnateCircleMedallionSprite;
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
}
