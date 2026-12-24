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
    /// Run #14 Showcase Silkroad Mobile / JOB SRO HUD & screens.
    /// 100% normalized percentage anchors inside SafeAreaFitter + ScreenMatchMode.Expand.
    /// ZERO layout groups, ContentSizeFitter, ScrollRect, or Mask components.
    /// Split across RuntimeUI.cs and RuntimeModals.cs (partial class).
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
        private GameObject _backdrop;
        private Image _lobbyArtImg;
        private RectTransform _lobbyArtRt;

        // Core screens
        private GameObject _loginPanel;
        private GameObject _patcherPanel;
        private GameObject _charPanel;
        private GameObject _createCharPanel;
        private GameObject _hudPanel;
        private GameObject _sleepOverlay;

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
        private bool _registerMode;
        private int _defaultQuestionId = 1;

        // Char select widgets
        private RectTransform _charListBox;
        private Text _charStatusText;
        private string _selectedCharId;
        private string _selectedCharName;
        private string _pendingDeleteConfirmId;
        private readonly List<GameObject> _charRows = new List<GameObject>();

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

        // Top-Left HUD
        private Image _hudPortraitImg;
        private readonly Image[] _zerkOrbImgs = new Image[5];
        private Text _hudNameLv;
        private Image _hudHpFill;
        private Text _hudHpText;
        private Image _hudMpFill;
        private Text _hudMpText;
        private RectTransform _buffRowArea;
        private readonly List<GameObject> _buffIcons = new List<GameObject>();

        // Target frame
        private GameObject _targetBar;
        private Text _targetName;
        private GameObject _targetHpBarRoot;
        private Image _targetHpFill;
        private GameObject _npcTalkBtn;

        // Minimap + right utilities
        private Text _hudZoneCoords;
        private RectTransform _minimapArea;
        private readonly List<Image> _minimapDots = new List<Image>();
        private const int MaxMinimapDots = 28;
        private const float MinimapRangeMeters = 90f;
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

            _font = LoadSafeFont();
            _circleSprite = CreateCircleSprite(128);
            _ringSprite = CreateRingSprite(128, 0.08f);
            _thinRingSprite = CreateRingSprite(128, 0.045f);

            BuildCanvasAndSafeArea();
            BuildLoginPanel();
            BuildPatcherPanel();
            BuildCharSelectPanel();
            BuildCreateCharPanel();
            BuildHudPanel();
            BuildAllModals();
            BuildSleepOverlay();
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
            if (_janganLoader != null)
                _janganLoader.OnLoadingProgress += HandleLoadingProgress;
            if (_ws != null)
            {
                _ws.OnAuthOk += _ => ShowToast("Authenticated — loading Jangan...");
                _ws.OnZoneInit += _ => ShowScreen(ScreenMode.Hud);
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
            _world?.StartLobbyMusic();
            ShowScreen(ScreenMode.Login);
            CheckServerStatus();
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
            if (_janganLoader != null)
                _janganLoader.OnLoadingProgress -= HandleLoadingProgress;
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

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastText != null)
                    _toastText.text = string.Empty;
            }

            if (_lobbyArtRt != null && _backdrop != null && _backdrop.activeSelf)
            {
                float zoom = 1.06f + Mathf.Sin(Time.unscaledTime * 0.08f) * 0.04f;
                _lobbyArtRt.localScale = new Vector3(zoom, zoom, 1f);
            }

            if (_hudPanel != null && _hudPanel.activeSelf)
            {
                UpdateNameplatesAndDamage(Time.unscaledDeltaTime);
                UpdateSkillCooldownTexts();

                _hudTickTimer += Time.unscaledDeltaTime;
                if (_hudTickTimer >= 0.14f)
                {
                    _hudTickTimer = 0f;
                    RefreshHudCoords();
                    UpdateMinimapDots();
                }
            }
        }

        private enum ScreenMode { Login, Patcher, CharSelect, CreateChar, Hud }

        private void ShowScreen(ScreenMode mode)
        {
            if (_backdrop != null) _backdrop.SetActive(mode != ScreenMode.Hud);
            _loginPanel.SetActive(mode == ScreenMode.Login);
            if (_patcherPanel != null) _patcherPanel.SetActive(mode == ScreenMode.Patcher);
            _charPanel.SetActive(mode == ScreenMode.CharSelect);
            if (_createCharPanel != null) _createCharPanel.SetActive(mode == ScreenMode.CreateChar);
            _hudPanel.SetActive(mode == ScreenMode.Hud);
            if (_preview3D != null) _preview3D.SetActive(mode == ScreenMode.CreateChar);
            if (_sleepOverlay != null && mode != ScreenMode.Hud) _sleepOverlay.SetActive(false);

            if (mode == ScreenMode.Login) UpdateResumeButtonVisibility();
            if (mode == ScreenMode.CreateChar) RefreshCreateCharUi();
            if (mode == ScreenMode.Hud)
            {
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

        #region Core Screens & HUD Builders

        private void BuildCanvasAndSafeArea()
        {
            var go = new GameObject("ElsaidyCanvas");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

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
            _lobbyArtImg.preserveAspect = true;
            _lobbyArtImg.raycastTarget = false;
            _lobbyArtRt = artGo.GetComponent<RectTransform>();
            SetAnchors(_lobbyArtRt, -0.05f, -0.05f, 1.05f, 1.05f);

            var vig = CreateNormBox("Vignette", _backdrop.transform, 0f, 0f, 1f, 1f, new Color(0.04f, 0.05f, 0.08f, 0.62f));
            vig.GetComponent<Image>().raycastTarget = false;

            var safeGo = new GameObject("SafeArea");
            safeGo.transform.SetParent(go.transform, false);
            _safeRoot = safeGo.AddComponent<RectTransform>();
            SetAnchors(_safeRoot, 0f, 0f, 1f, 1f);
            safeGo.AddComponent<SafeAreaFitter>();
        }

        private void BuildLoginPanel()
        {
            _loginPanel = CreateNormBox("LoginPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);
            _loginPanel.GetComponent<Image>().raycastTarget = false;

            CreateNormText(_loginPanel.transform, "ELSAIDY — SILKROAD MOBILE", 0.03f, 0.91f, 0.55f, 0.97f,
                16, ColGold, TextAnchor.MiddleLeft, FontStyle.Bold, 11, 20);
            CreateNormText(_loginPanel.transform, "v0.1.0", 0.82f, 0.91f, 0.97f, 0.97f,
                12, ColMuted, TextAnchor.MiddleRight, FontStyle.Normal, 9, 15);
            var clearBtn = CreateNormButton(_loginPanel.transform, "CLEAR CACHE", 0.80f, 0.03f, 0.97f, 0.10f,
                new Color(0.14f, 0.14f, 0.18f, 0.85f), ColMuted, out _);
            clearBtn.onClick.AddListener(() => { _cache?.ClearAllCache(); _loginStatusText.text = "Local cache cleared."; });

            var card = CreateNormBox("Card", _loginPanel.transform, 0.26f, 0.12f, 0.74f, 0.88f, ColPanel);
            AddOutline(card, ColGold, 1.5f);

            _loginTitle = CreateNormText(card.transform, "ELSAIDY", 0.06f, 0.84f, 0.94f, 0.96f,
                28, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold, 16, 40);
            _serverStatusText = CreateNormText(card.transform, "SILKROAD MOBILE", 0.06f, 0.76f, 0.94f, 0.84f,
                14, ColMuted, TextAnchor.MiddleCenter, FontStyle.Normal, 10, 20);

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
            var card = CreateNormBox("Card", _patcherPanel.transform, 0.22f, 0.26f, 0.78f, 0.74f, ColPanel);
            AddOutline(card, ColGold, 1.5f);
            CreateNormText(card.transform, "ELSAIDY — SILKROAD MOBILE", 0.06f, 0.74f, 0.94f, 0.92f,
                24, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold, 14, 30);
            _patcherStatusText = CreateNormText(card.transform, "Preparing Jangan data pack...", 0.06f, 0.50f, 0.94f, 0.68f,
                14, ColText, TextAnchor.MiddleCenter, FontStyle.Normal, 10, 18);
            (_patcherFill, _) = CreateNormBar(card.transform, ColGold, string.Empty, 0.08f, 0.34f, 0.92f, 0.45f);
            SetBarFill(_patcherFill, 0f);
            var skipBtn = CreateNormButton(card.transform, "SKIP", 0.38f, 0.08f, 0.62f, 0.24f, ColInput, ColGold, out _);
            skipBtn.onClick.AddListener(() => { _patcherCancelled = true; ShowScreen(ScreenMode.CharSelect); LoadCharacters(); });
            _patcherPanel.SetActive(false);
        }

        private void BuildCharSelectPanel()
        {
            _charPanel = CreateNormBox("CharSelectPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);
            var card = CreateNormBox("Card", _charPanel.transform, 0.16f, 0.10f, 0.84f, 0.90f, ColPanel);
            AddOutline(card, ColGold, 1.5f);
            CreateNormText(card.transform, "SELECT CHARACTER", 0.04f, 0.86f, 0.96f, 0.96f,
                24, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold, 14, 34);
            _charListBox = CreateNormBox("ListBox", card.transform, 0.04f, 0.22f, 0.96f, 0.84f, ColInput).GetComponent<RectTransform>();

            var enterBtn = CreateNormButton(card.transform, "ENTER WORLD", 0.04f, 0.06f, 0.34f, 0.18f, ColGold, new Color(0.08f, 0.09f, 0.11f), out _);
            enterBtn.onClick.AddListener(OnEnterWorldClicked);
            var createBtn = CreateNormButton(card.transform, "CREATE", 0.36f, 0.06f, 0.56f, 0.18f, ColInput, ColGold, out _);
            createBtn.onClick.AddListener(() => ShowScreen(ScreenMode.CreateChar));
            var delBtn = CreateNormButton(card.transform, "DELETE", 0.58f, 0.06f, 0.74f, 0.18f, new Color(0.32f, 0.14f, 0.16f), ColText, out _);
            delBtn.onClick.AddListener(OnDeleteCharClicked);
            var refreshBtn = CreateNormButton(card.transform, "REFRESH", 0.76f, 0.06f, 0.87f, 0.18f, ColInput, ColText, out _);
            refreshBtn.onClick.AddListener(LoadCharacters);
            var logoutBtn = CreateNormButton(card.transform, "EXIT", 0.88f, 0.06f, 0.96f, 0.18f, new Color(0.24f, 0.12f, 0.14f), ColMuted, out _);
            logoutBtn.onClick.AddListener(OnLogoutClicked);

            _charStatusText = CreateNormText(card.transform, string.Empty, 0.04f, 0.01f, 0.96f, 0.055f,
                13, ColMuted, TextAnchor.MiddleCenter, FontStyle.Normal, 9, 16);
        }

        private void BuildCreateCharPanel()
        {
            _createCharPanel = CreateNormBox("CreateCharPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);
            var card = CreateNormBox("Card", _createCharPanel.transform, 0.12f, 0.08f, 0.88f, 0.92f, ColPanel);
            AddOutline(card, ColGold, 1.5f);

            CreateNormText(card.transform, "CREATE CHARACTER", 0.04f, 0.88f, 0.96f, 0.97f,
                22, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold, 14, 30);

            // Live 3D rotating Character + Weapon preview via RenderTexture -> RawImage
            var previewBox = CreateNormBox("Preview3DBox", card.transform, 0.04f, 0.14f, 0.40f, 0.85f, new Color(0.08f, 0.10f, 0.14f, 1f));
            AddOutline(previewBox, ColGold, 1.3f);
            var rawGo = new GameObject("PreviewRaw");
            rawGo.transform.SetParent(previewBox.transform, false);
            _ccPreviewRaw = rawGo.AddComponent<RawImage>();
            _ccPreviewRaw.raycastTarget = false;
            if (_preview3D != null && _preview3D.Texture != null)
                _ccPreviewRaw.texture = _preview3D.Texture;
            SetAnchors(_ccPreviewRaw.rectTransform, 0.02f, 0.02f, 0.98f, 0.98f);

            _ccNameInput = CreateNormInputField(card.transform, "Character Name", false, 0.44f, 0.72f, 0.96f, 0.84f);
            var raceBtn = CreateNormButton(card.transform, "RACE: CHINESE", 0.44f, 0.58f, 0.69f, 0.69f, ColInput, ColGold, out _ccRaceText);
            raceBtn.onClick.AddListener(() => { _ccRace = _ccRace == "chinese" ? "european" : "chinese"; _ccStyleIdx = 0; _ccWeaponIdx = 0; RefreshCreateCharUi(); });
            var genderBtn = CreateNormButton(card.transform, "GENDER: MALE", 0.71f, 0.58f, 0.96f, 0.69f, ColInput, ColGold, out _ccGenderText);
            genderBtn.onClick.AddListener(() => { _ccGender = _ccGender == "male" ? "female" : "male"; _ccStyleIdx = 0; RefreshCreateCharUi(); });

            CreateNormButton(card.transform, "<", 0.44f, 0.44f, 0.51f, 0.55f, ColInput, ColGold, out _)
                .onClick.AddListener(() => { _ccStyleIdx--; RefreshCreateCharUi(); });
            _ccStyleText = CreateNormText(card.transform, "Style", 0.52f, 0.44f, 0.88f, 0.55f, 13, ColText, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 16);
            CreateNormButton(card.transform, ">", 0.89f, 0.44f, 0.96f, 0.55f, ColInput, ColGold, out _)
                .onClick.AddListener(() => { _ccStyleIdx++; RefreshCreateCharUi(); });

            var armorBtn = CreateNormButton(card.transform, "ARMOR: HEAVY", 0.44f, 0.30f, 0.69f, 0.41f, ColInput, ColText, out _ccArmorText);
            armorBtn.onClick.AddListener(() => { _ccArmorIdx = (_ccArmorIdx + 1) % ArmorClasses.Length; RefreshCreateCharUi(); });
            CreateNormButton(card.transform, "<", 0.71f, 0.30f, 0.76f, 0.41f, ColInput, ColGold, out _)
                .onClick.AddListener(() => { _ccWeaponIdx--; RefreshCreateCharUi(); });
            _ccWeaponText = CreateNormText(card.transform, "sword", 0.77f, 0.30f, 0.90f, 0.41f, 12, ColText, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 15);
            CreateNormButton(card.transform, ">", 0.91f, 0.30f, 0.96f, 0.41f, ColInput, ColGold, out _)
                .onClick.AddListener(() => { _ccWeaponIdx++; RefreshCreateCharUi(); });

            CreateNormButton(card.transform, "CREATE", 0.44f, 0.14f, 0.69f, 0.26f, ColGold, new Color(0.08f, 0.09f, 0.11f), out _)
                .onClick.AddListener(OnSubmitCreateCharClicked);
            CreateNormButton(card.transform, "BACK", 0.71f, 0.14f, 0.96f, 0.26f, ColInput, ColText, out _)
                .onClick.AddListener(() => { ShowScreen(ScreenMode.CharSelect); LoadCharacters(); });

            _ccStatusText = CreateNormText(card.transform, string.Empty, 0.04f, 0.03f, 0.96f, 0.11f,
                13, ColGoldBright, TextAnchor.MiddleCenter, FontStyle.Normal, 9, 16);
            _createCharPanel.SetActive(false);
        }

        private void BuildHudPanel()
        {
            _hudPanel = CreateNormBox("HudPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);
            _hudPanel.GetComponent<Image>().raycastTarget = false;

            // World-projected layer (nameplates & floating combat numbers)
            var wl = CreateNormBox("WorldUiLayer", _hudPanel.transform, 0f, 0f, 1f, 1f, Color.clear);
            wl.GetComponent<Image>().raycastTarget = false;
            _worldUiLayer = wl.GetComponent<RectTransform>();
            BuildNameplateAndDamagePools();

            // 1. TOP-LEFT UNIT FRAME (Portrait + 5 Zerk orbs + HP/MP + Buff Row)
            var unit = CreateNormBox("UnitFrame", _hudPanel.transform, 0.012f, 0.80f, 0.265f, 0.98f, ColPanel);
            AddOutline(unit, ColGoldDim, 1.2f);

            var pZone = CreateNormBox("PortZone", unit.transform, 0.02f, 0.16f, 0.28f, 0.88f, Color.clear);
            pZone.GetComponent<Image>().raycastTarget = false;
            var pCirc = CreateNormBox("Portrait", pZone.transform, 0f, 0f, 1f, 1f, ColInput);
            pCirc.GetComponent<Image>().sprite = _circleSprite;
            var pAsp = pCirc.AddComponent<AspectRatioFitter>();
            pAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            pAsp.aspectRatio = 1f;
            _hudPortraitImg = CreateNormBox("Img", pCirc.transform, 0.08f, 0.08f, 0.92f, 0.92f, Color.clear).GetComponent<Image>();
            _hudPortraitImg.preserveAspect = true;
            _hudPortraitImg.raycastTarget = false;
            var pRing = CreateNormBox("Ring", pCirc.transform, 0f, 0f, 1f, 1f, ColGold).GetComponent<Image>();
            pRing.sprite = _ringSprite; pRing.raycastTarget = false;

            // 5 Berserk/Zerk orb dots along bottom-left edge
            for (int i = 0; i < 5; i++)
            {
                float ox = 0.02f + i * 0.052f;
                var orb = CreateNormBox($"ZerkOrb_{i}", unit.transform, ox, 0.03f, ox + 0.044f, 0.15f, new Color(0.22f, 0.18f, 0.28f, 0.9f)).GetComponent<Image>();
                orb.sprite = _circleSprite; orb.raycastTarget = false;
                _zerkOrbImgs[i] = orb;
            }

            _hudNameLv = CreateNormText(unit.transform, "Player Lv.1", 0.30f, 0.68f, 0.95f, 0.95f,
                14, ColGold, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 18);
            (_hudHpFill, _hudHpText) = CreateNormBar(unit.transform, ColHp, "HP 0/0", 0.30f, 0.38f, 0.95f, 0.65f);
            (_hudMpFill, _hudMpText) = CreateNormBar(unit.transform, ColMp, "MP 0/0", 0.30f, 0.10f, 0.95f, 0.35f);

            // Active Buff icon row right of unit frame
            _buffRowArea = CreateNormBox("BuffRow", _hudPanel.transform, 0.272f, 0.895f, 0.39f, 0.975f, Color.clear).GetComponent<RectTransform>();
            _buffRowArea.GetComponent<Image>().raycastTarget = false;

            // 2. TOP-CENTER TARGET FRAME + NPC TALK/OPEN button
            _targetBar = CreateNormBox("TargetBar", _hudPanel.transform, 0.38f, 0.88f, 0.62f, 0.98f, ColPanel);
            AddOutline(_targetBar, ColGold, 1.2f);
            _targetName = CreateNormText(_targetBar.transform, "Target", 0.05f, 0.48f, 0.95f, 0.93f,
                13, ColText, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 18);
            (_targetHpFill, _) = CreateNormBar(_targetBar.transform, ColHp, string.Empty, 0.05f, 0.12f, 0.95f, 0.43f);
            _targetHpBarRoot = _targetHpFill.transform.parent.gameObject;
            _targetBar.SetActive(false);

            var talkBtn = CreateNormButton(_hudPanel.transform, "TALK / OPEN", 0.42f, 0.80f, 0.58f, 0.87f,
                ColGold, new Color(0.08f, 0.09f, 0.11f), out _);
            talkBtn.onClick.AddListener(() => { if (_world.SelectedTarget != null) _world.RequestOpenNpc(_world.SelectedTarget); });
            _npcTalkBtn = talkBtn.gameObject;
            _npcTalkBtn.SetActive(false);

            // 3. TOP-RIGHT: Header + Circular Radar Minimap (N/E/S/W) + SKL/INV/CHAR/F10 + AUTO/SLEEP/SFX
            _hudZoneCoords = CreateNormText(_hudPanel.transform, "Jangan  X:0 Y:0", 0.72f, 0.925f, 0.935f, 0.985f,
                11, ColGoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);

            var mapZone = CreateNormBox("MinimapZone", _hudPanel.transform, 0.785f, 0.65f, 0.932f, 0.92f, Color.clear);
            mapZone.GetComponent<Image>().raycastTarget = false;
            var mapCircle = CreateNormBox("Minimap", mapZone.transform, 0f, 0f, 1f, 1f, new Color(0.06f, 0.10f, 0.13f, 0.86f));
            var mapImg = mapCircle.GetComponent<Image>(); mapImg.sprite = _circleSprite; mapImg.raycastTarget = false;
            var mapAsp = mapCircle.AddComponent<AspectRatioFitter>();
            mapAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; mapAsp.aspectRatio = 1f;
            _minimapArea = mapCircle.GetComponent<RectTransform>();

            var mapRing = CreateNormBox("Ring", mapCircle.transform, 0f, 0f, 1f, 1f, ColGold).GetComponent<Image>();
            mapRing.sprite = _ringSprite; mapRing.raycastTarget = false;

            CreateNormText(mapCircle.transform, "N", 0.42f, 0.83f, 0.58f, 0.98f, 10, ColGoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 12);
            CreateNormText(mapCircle.transform, "S", 0.42f, 0.02f, 0.58f, 0.17f, 10, ColMuted, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 12);
            CreateNormText(mapCircle.transform, "E", 0.83f, 0.42f, 0.98f, 0.58f, 10, ColMuted, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 12);
            CreateNormText(mapCircle.transform, "W", 0.02f, 0.42f, 0.17f, 0.58f, 10, ColMuted, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 12);

            var selfDot = CreateNormBox("Self", mapCircle.transform, 0.44f, 0.44f, 0.56f, 0.56f, ColGoldBright).GetComponent<Image>();
            selfDot.sprite = _circleSprite; selfDot.raycastTarget = false;

            for (int i = 0; i < MaxMinimapDots; i++)
            {
                var di = CreateNormBox($"Dot_{i}", mapCircle.transform, 0.47f, 0.47f, 0.53f, 0.53f, Color.red).GetComponent<Image>();
                di.sprite = _circleSprite; di.raycastTarget = false;
                di.gameObject.SetActive(false);
                _minimapDots.Add(di);
            }

            // Right-edge stack: SKL, INV, CHAR, F10
            CreateCircularIconButton(_hudPanel.transform, "BtnSKL", "SKL", 0.942f, 0.865f, 0.990f, 0.945f, ColPanel, ColGold, ColGold, 8, "icons/sro_mastery_bicheon.png", ToggleSkillModal, out _);
            CreateCircularIconButton(_hudPanel.transform, "BtnINV", "INV", 0.942f, 0.775f, 0.990f, 0.855f, ColPanel, ColGold, ColGold, 8, "ui/underbar/ub_new_inventory.png", ToggleInvModal, out _);
            CreateCircularIconButton(_hudPanel.transform, "BtnCHAR", "CHAR", 0.942f, 0.685f, 0.990f, 0.765f, ColPanel, ColGold, ColText, 8, "ui/underbar/ub_new_character.png", ToggleInvModal, out _);
            CreateCircularIconButton(_hudPanel.transform, "BtnF10", "F10", 0.942f, 0.595f, 0.990f, 0.675f, new Color(0.24f, 0.16f, 0.08f, 0.94f), ColGoldBright, ColGoldBright, 9, null, ToggleMallModal, out _);

            // Below minimap: AUTO, SLEEP, SFX
            var autoBtn = CreateCircularIconButton(_hudPanel.transform, "BtnAUTO", "AUTO", 0.785f, 0.568f, 0.832f, 0.642f, ColPanel, ColGoldDim, ColText, 8, "icons/act_autopotion.png", () => _world.ToggleAutoHunt(), out _);
            _autoBtnBg = autoBtn.GetComponent<Image>();
            _autoBtnRing = autoBtn.transform.Find("Ring")?.GetComponent<Image>();

            CreateCircularIconButton(_hudPanel.transform, "BtnSLEEP", "SLP", 0.837f, 0.568f, 0.884f, 0.642f, ColPanel, ColGoldDim, ColMuted, 8, null, () => _sleepOverlay?.SetActive(true), out _);

            var sfxBtn = CreateCircularIconButton(_hudPanel.transform, "BtnSFX", "SFX", 0.889f, 0.568f, 0.936f, 0.642f, ColPanel, ColGoldDim, ColMuted, 8, null, () => _world.ToggleMute(), out _);
            _sfxBtnText = sfxBtn.GetComponentInChildren<Text>();

            // 4. BOTTOM-LEFT: Minimalist Double-Ring Joystick + EXP label
            var joyZone = CreateNormBox("JoystickZone", _hudPanel.transform, 0.022f, 0.055f, 0.178f, 0.335f, Color.clear);
            joyZone.GetComponent<Image>().raycastTarget = false;
            var joyBg = CreateNormBox("Joystick", joyZone.transform, 0f, 0f, 1f, 1f, new Color(0.06f, 0.09f, 0.14f, 0.25f));
            joyBg.GetComponent<Image>().sprite = _circleSprite;
            joyBg.GetComponent<RectTransform>().pivot = new Vector2(0f, 0f);
            var joyAsp = joyBg.AddComponent<AspectRatioFitter>();
            joyAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; joyAsp.aspectRatio = 1f;

            var joyOuter = CreateNormBox("OuterRing", joyBg.transform, 0f, 0f, 1f, 1f, new Color(0.85f, 0.72f, 0.44f, 0.55f)).GetComponent<Image>();
            joyOuter.sprite = _thinRingSprite; joyOuter.raycastTarget = false;

            var joyThumb = CreateNormBox("Handle", joyBg.transform, 0.32f, 0.32f, 0.68f, 0.68f, new Color(0.95f, 0.85f, 0.60f, 0.22f));
            joyThumb.GetComponent<Image>().sprite = _circleSprite; joyThumb.GetComponent<Image>().raycastTarget = false;
            var joyThumbRing = CreateNormBox("ThumbRing", joyThumb.transform, 0f, 0f, 1f, 1f, new Color(0.95f, 0.82f, 0.50f, 0.75f)).GetComponent<Image>();
            joyThumbRing.sprite = _thinRingSprite; joyThumbRing.raycastTarget = false;

            var joyH = joyBg.AddComponent<JoystickPointerHandler>();
            joyH.Background = joyBg.GetComponent<RectTransform>();
            joyH.Handle = joyThumb.GetComponent<RectTransform>();
            joyH.OnInputChanged = (vec, active) => _controls.SetJoystickInput(vec, active);

            _hudExpLabel = CreateNormText(_hudPanel.transform, "EXP 0.0%", 0.015f, 0.025f, 0.18f, 0.055f,
                10, ColGoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 12);

            // 5. BOTTOM-CENTER: Slim 4-line color-coded Chat + Chat icon
            CreateCircularIconButton(_hudPanel.transform, "BtnChat", "CHAT", 0.205f, 0.042f, 0.252f, 0.125f,
                ColPanel, ColGold, ColGold, 8, "icons/act_party.png", ToggleChatDrawer, out _);

            var chatBg = CreateNormBox("ChatMiniLog", _hudPanel.transform, 0.258f, 0.036f, 0.595f, 0.165f, new Color(0.04f, 0.06f, 0.09f, 0.56f));
            AddOutline(chatBg, new Color(0.722f, 0.596f, 0.345f, 0.34f), 1f);
            _chatMiniLog = CreateNormText(chatBg.transform, "<color=#e5c87b>[System]</color> Welcome to Elsaidy.", 0.02f, 0.04f, 0.98f, 0.96f,
                11, ColText, TextAnchor.LowerLeft, FontStyle.Normal, 8, 13);
            _chatMiniLog.supportRichText = true;
            _chatMiniLog.horizontalOverflow = HorizontalWrapMode.Wrap;
            _chatMiniLog.verticalOverflow = VerticalWrapMode.Truncate;

            var toastGo = CreateNormBox("Toast", _hudPanel.transform, 0.26f, 0.175f, 0.62f, 0.225f, Color.clear);
            toastGo.GetComponent<Image>().raycastTarget = false;
            _toastText = CreateNormText(toastGo.transform, string.Empty, 0f, 0f, 1f, 1f,
                15, ColGoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 10, 22);

            // 6. BOTTOM-RIGHT ACTION CLUSTER (F1-F4, Pots/LOOT/TGT, 2x4 Skills, ATK + ZERK)
            for (int p = 0; p < 4; p++)
            {
                int pageIdx = p;
                float x0 = 0.625f + p * 0.056f;
                var pb = CreateCircularIconButton(_hudPanel.transform, $"BtnF{p + 1}", $"F{p + 1}",
                    x0, 0.335f, x0 + 0.048f, 0.415f, ColPanel, ColGoldDim, ColText, 10, null,
                    () => { _activeHotbarPage = pageIdx; PlayerPrefs.SetInt("elsaidy_hb_page", pageIdx); RefreshHotbarVisuals(); }, out _);
                _pageTabBgs[p] = pb.GetComponent<Image>();
                _pageTabRings[p] = pb.transform.Find("Ring")?.GetComponent<Image>();
            }

            // Row 2: HP Pot (with count), MP Pot (with count), LOOT, TGT
            var hpBtn = CreateCircularIconButton(_hudPanel.transform, "BtnHpPot", "HP", 0.625f, 0.242f, 0.678f, 0.328f,
                new Color(0.28f, 0.10f, 0.12f, 0.90f), ColHp, ColText, 9, "icons/sro_item_hp_potion_02.png", () => _world.UseQuickHpPotion(), out _);
            _hpPotQtyText = CreateNormText(hpBtn.transform, "0", 0.35f, 0f, 1f, 0.42f, 9, ColGoldBright, TextAnchor.LowerRight, FontStyle.Bold, 7, 11);

            var mpBtn = CreateCircularIconButton(_hudPanel.transform, "BtnMpPot", "MP", 0.684f, 0.242f, 0.737f, 0.328f,
                new Color(0.10f, 0.16f, 0.30f, 0.90f), ColMp, ColText, 9, "icons/sro_item_mp_potion_02.png", () => _world.UseQuickMpPotion(), out _);
            _mpPotQtyText = CreateNormText(mpBtn.transform, "0", 0.35f, 0f, 1f, 0.42f, 9, ColGoldBright, TextAnchor.LowerRight, FontStyle.Bold, 7, 11);

            CreateCircularIconButton(_hudPanel.transform, "BtnLOOT", "LOOT", 0.743f, 0.242f, 0.796f, 0.328f,
                ColInput, ColGoldDim, ColMuted, 8, "ui/cursors/pick.png", () => _world.LootNearest(), out _);
            CreateCircularIconButton(_hudPanel.transform, "BtnTGT", "TGT", 0.802f, 0.242f, 0.855f, 0.328f,
                ColInput, ColGold, ColGold, 9, null, () => _world.SelectNearestMonster(), out _);

            // 2x4 Skill Grid (8 slots for active F1-F4 page)
            for (int s = 0; s < 8; s++)
            {
                int slotIdx = s;
                int col = s % 4;
                int row = s / 4; // 0 = top row, 1 = bottom row
                float x0 = 0.625f + col * 0.059f;
                float y0 = row == 0 ? 0.140f : 0.045f;
                var sb = CreateCircularIconButton(_hudPanel.transform, $"SkillSlot_{s}", $"{s + 1}",
                    x0, y0, x0 + 0.053f, y0 + 0.092f, ColPanel, ColGoldDim, ColText, 11, null,
                    () => OnHotbarSlotClicked(slotIdx), out Image ico);
                _skillSlotIcons[s] = ico;
                _skillSlotLabels[s] = sb.GetComponentInChildren<Text>();
                _skillSlotCds[s] = CreateNormText(sb.transform, string.Empty, 0f, 0f, 1f, 1f,
                    12, ColGoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 16);
            }

            // Far bottom-right: ZERK above large circular ATK
            var zerkBtn = CreateCircularIconButton(_hudPanel.transform, "BtnZERK", "ZERK", 0.892f, 0.285f, 0.962f, 0.405f,
                new Color(0.18f, 0.12f, 0.24f, 0.90f), ColGoldDim, ColMuted, 10, null, () => _world.ActivateZerk(), out _);
            _zerkBtnBg = zerkBtn.GetComponent<Image>();
            _zerkBtnRing = zerkBtn.transform.Find("Ring")?.GetComponent<Image>();

            var atkBtn = CreateCircularIconButton(_hudPanel.transform, "AttackButton", "ATK", 0.868f, 0.045f, 0.985f, 0.270f,
                new Color(0.10f, 0.13f, 0.18f, 0.90f), ColGoldBright, ColGoldBright, 20, "icons/sro_item_sword01.png",
                () => _world.AttackCurrentOrNearest(), out _);
            atkBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);

            // Slim bottom EXP bar
            var expBg = CreateNormBox("ExpBar", _hudPanel.transform, 0f, 0f, 1f, 0.022f, new Color(0.04f, 0.05f, 0.07f, 0.96f));
            _hudExpFill = CreateNormBox("Fill", expBg.transform, 0f, 0.08f, 0f, 0.92f, new Color(0.32f, 0.78f, 0.34f, 0.95f)).GetComponent<Image>();
            _hudExpFill.raycastTarget = false;

            BuildChatDrawer();
        }

        private void BuildSleepOverlay()
        {
            _sleepOverlay = CreateNormBox("SleepOverlay", _safeRoot, 0f, 0f, 1f, 1f, new Color(0f, 0f, 0f, 0.88f));
            var btn = _sleepOverlay.AddComponent<Button>();
            btn.onClick.AddListener(() => _sleepOverlay.SetActive(false));
            CreateNormText(_sleepOverlay.transform, "SLEEP MODE\nTap anywhere to wake\n(Auto-Hunt stays active)",
                0.20f, 0.35f, 0.80f, 0.65f, 22, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold, 14, 28);
            _sleepOverlay.SetActive(false);
        }

        private void BuildLoadingOverlay()
        {
            _loadingOverlay = CreateNormBox("LoadingOverlay", _safeRoot, 0.30f, 0.44f, 0.70f, 0.52f, ColPanel);
            AddOutline(_loadingOverlay, ColGold, 1.2f);
            _loadingText = CreateNormText(_loadingOverlay.transform, "Loading Jangan...", 0.04f, 0.48f, 0.96f, 0.92f,
                13, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 18);
            (_loadingFill, _) = CreateNormBar(_loadingOverlay.transform, ColGold, string.Empty, 0.05f, 0.14f, 0.95f, 0.40f);
            SetBarFill(_loadingFill, 0f);
            _loadingOverlay.SetActive(false);
        }

        private void BuildErrorOverlay()
        {
            _errorOverlay = CreateNormBox("ErrorOverlay", _safeRoot, 0.16f, 0.74f, 0.84f, 0.97f, new Color(0.18f, 0.07f, 0.08f, 0.96f));
            AddOutline(_errorOverlay, new Color(0.90f, 0.35f, 0.32f, 1f), 1.5f);
            _errorOverlayText = CreateNormText(_errorOverlay.transform, string.Empty, 0.03f, 0.28f, 0.97f, 0.93f,
                13, new Color(1f, 0.85f, 0.82f), TextAnchor.UpperLeft, FontStyle.Normal, 9, 16);
            _errorOverlayText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _errorOverlayText.verticalOverflow = VerticalWrapMode.Truncate;
            CreateNormButton(_errorOverlay.transform, "DISMISS", 0.38f, 0.05f, 0.62f, 0.23f,
                new Color(0.35f, 0.14f, 0.14f), ColText, out _).onClick.AddListener(() => _errorOverlay.SetActive(false));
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
                var hpBg = CreateNormBox("HpBg", root.transform, 0.14f, 0.08f, 0.86f, 0.32f, new Color(0.06f, 0.06f, 0.08f, 0.85f));
                hpBg.GetComponent<Image>().raycastTarget = false;
                var hpFill = CreateNormBox("Fill", hpBg.transform, 0.02f, 0.12f, 0.98f, 0.88f, ColHp).GetComponent<Image>();
                hpFill.raycastTarget = false;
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
                go.SetActive(false);
                _floatingDmgs.Add(new FloatingDmgEntry { Label = txt, Rt = rt });
            }
        }

        private void BuildChatDrawer()
        {
            _chatDrawer = CreateNormBox("ChatDrawer", _hudPanel.transform, 0.04f, 0.18f, 0.44f, 0.64f, ColPanel);
            AddOutline(_chatDrawer, ColGold, 1.4f);
            CreateNormButton(_chatDrawer.transform, "WORLD", 0.03f, 0.87f, 0.31f, 0.97f, ColGoldDim, ColText, out _)
                .onClick.AddListener(() => { _chatActiveTab = "world"; _chatChannel = "global"; RefreshChatViews(); });
            CreateNormButton(_chatDrawer.transform, "WHISPER", 0.33f, 0.87f, 0.61f, 0.97f, ColInput, ColText, out _)
                .onClick.AddListener(() => { _chatActiveTab = "whisper"; RefreshChatViews(); });
            CreateNormButton(_chatDrawer.transform, "SYSTEM", 0.63f, 0.87f, 0.86f, 0.97f, ColInput, ColText, out _)
                .onClick.AddListener(() => { _chatActiveTab = "system"; RefreshChatViews(); });
            CreateNormButton(_chatDrawer.transform, "X", 0.88f, 0.87f, 0.97f, 0.97f, new Color(0.32f, 0.14f, 0.14f), ColText, out _)
                .onClick.AddListener(() => _chatDrawer.SetActive(false));

            var logBg = CreateNormBox("Log", _chatDrawer.transform, 0.03f, 0.24f, 0.97f, 0.84f, ColInput);
            _chatDrawerLog = CreateNormText(logBg.transform, string.Empty, 0.03f, 0.04f, 0.97f, 0.96f,
                12, ColText, TextAnchor.LowerLeft, FontStyle.Normal, 9, 14);
            _chatDrawerLog.supportRichText = true;
            _chatDrawerLog.horizontalOverflow = HorizontalWrapMode.Wrap;
            _chatDrawerLog.verticalOverflow = VerticalWrapMode.Truncate;

            _whisperToInput = CreateNormInputField(_chatDrawer.transform, "To", false, 0.03f, 0.04f, 0.25f, 0.20f);
            _chatInput = CreateNormInputField(_chatDrawer.transform, "Message...", false, 0.27f, 0.04f, 0.78f, 0.20f);
            CreateNormButton(_chatDrawer.transform, "SEND", 0.80f, 0.04f, 0.97f, 0.20f, ColGold, new Color(0.08f, 0.09f, 0.11f), out _)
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
                    _pageTabBgs[p].color = p == _activeHotbarPage ? ColGold : ColPanel;
                if (_pageTabRings[p] != null)
                    _pageTabRings[p].color = p == _activeHotbarPage ? ColGoldBright : ColGoldDim;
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
                if (!string.IsNullOrEmpty(grp) && _world.SkillCooldowns.TryGetValue(grp, out float rem) && rem > 0.05f)
                    _skillSlotCds[s].text = $"{rem:F0}";
                else
                    _skillSlotCds[s].text = string.Empty;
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
            if (!_patcherCancelled) { ShowScreen(ScreenMode.CharSelect); LoadCharacters(); }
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

        private void RefreshCreateCharUi()
        {
            string[] styles = GetStylesForSelection();
            _ccStyleIdx = ((_ccStyleIdx % styles.Length) + styles.Length) % styles.Length;
            string[] weapons = _ccRace == "chinese" ? ChWeapons : EuWeapons;
            _ccWeaponIdx = ((_ccWeaponIdx % weapons.Length) + weapons.Length) % weapons.Length;

            if (_ccRaceText != null) _ccRaceText.text = $"RACE: {_ccRace.ToUpperInvariant()}";
            if (_ccGenderText != null) _ccGenderText.text = $"GENDER: {_ccGender.ToUpperInvariant()}";
            if (_ccStyleText != null) _ccStyleText.text = styles[_ccStyleIdx];
            if (_ccArmorText != null) _ccArmorText.text = $"ARMOR: {ArmorClasses[_ccArmorIdx].ToUpperInvariant()}";
            if (_ccWeaponText != null) _ccWeaponText.text = weapons[_ccWeaponIdx];
            if (_preview3D != null) _preview3D.ShowSelection(styles[_ccStyleIdx], weapons[_ccWeaponIdx]);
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

                int n = chars.Count;
                float padY = 0.04f, gapY = n <= 1 ? 0f : Mathf.Min(0.03f, 0.12f / n);
                float slotH = Mathf.Min(0.22f, (1f - padY * 2f - gapY * (n - 1)) / n);
                for (int i = 0; i < n; i++)
                {
                    var ch = chars[i];
                    float yMax = 1f - padY - i * (slotH + gapY);
                    var btn = CreateNormButton(_charListBox, $"{ch.name}  —  Lv.{ch.level}  ({ch.race} / {ch.style})",
                        0.03f, yMax - slotH, 0.97f, yMax, ch.id == _selectedCharId ? ColGoldDim : ColPanel, ColText, out _);
                    string cid = ch.id, cname = ch.name;
                    btn.onClick.AddListener(() => { _selectedCharId = cid; _selectedCharName = cname; _pendingDeleteConfirmId = null; LoadCharacters(); });
                    _charRows.Add(btn.gameObject);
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

        private async void LoadLobbyArtAsync()
        {
            if (_cache == null || _lobbyArtImg == null) return;
            var sp = await _cache.LoadSpriteAsync("ground/baked/jangan/s_3_2.jpg");
            if (sp != null && _lobbyArtImg != null) { _lobbyArtImg.sprite = sp; _lobbyArtImg.color = Color.white; }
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
            _hudNameLv.text = $"{_world.SelfName}  Lv.{_world.SelfLevel}";
            if (_hudPortraitImg != null) ApplyIconAsync(_hudPortraitImg, GetPortraitPath(_world.SelfRace, _world.SelfGender), null);

            SetBarFill(_hudHpFill, Mathf.Clamp01((float)_world.SelfHp / Mathf.Max(1, _world.SelfMaxHp)));
            _hudHpText.text = $"HP {_world.SelfHp}/{_world.SelfMaxHp}";
            SetBarFill(_hudMpFill, Mathf.Clamp01((float)_world.SelfMp / Mathf.Max(1, _world.SelfMaxMp)));
            _hudMpText.text = $"MP {_world.SelfMp}/{_world.SelfMaxMp}";

            float xpPct = Mathf.Clamp01((float)_world.SelfXp / Mathf.Max(1f, _world.SelfXpToNext));
            if (_hudExpFill != null) _hudExpFill.rectTransform.anchorMax = new Vector2(xpPct, 0.92f);
            if (_hudExpLabel != null) _hudExpLabel.text = $"EXP {xpPct * 100f:F1}%";

            // Zerk orbs + button state
            for (int i = 0; i < 5; i++)
                _zerkOrbImgs[i].color = i < _world.SelfZerkOrbs || _world.ZerkActive ? new Color(0.85f, 0.35f, 0.95f, 1f) : new Color(0.22f, 0.18f, 0.28f, 0.9f);
            if (_zerkBtnRing != null) _zerkBtnRing.color = _world.ZerkActive || _world.SelfZerkOrbs >= 5 ? new Color(0.95f, 0.35f, 1f, 1f) : ColGoldDim;
            if (_zerkBtnBg != null) _zerkBtnBg.color = _world.ZerkActive ? new Color(0.45f, 0.12f, 0.50f, 0.95f) : new Color(0.18f, 0.12f, 0.24f, 0.90f);

            if (_hpPotQtyText != null) _hpPotQtyText.text = _world.GetPotionCount("hp_potion").ToString();
            if (_mpPotQtyText != null) _mpPotQtyText.text = _world.GetPotionCount("mp_potion").ToString();

            if (_autoBtnRing != null) _autoBtnRing.color = _world.AutoHuntEnabled ? new Color(0.32f, 0.95f, 0.45f, 1f) : ColGoldDim;
            if (_autoBtnBg != null) _autoBtnBg.color = _world.AutoHuntEnabled ? new Color(0.14f, 0.34f, 0.18f, 0.95f) : ColPanel;
            if (_sfxBtnText != null) _sfxBtnText.text = _world.IsMuted ? "MUTE" : "SFX";

            // Buff icons row
            foreach (var go in _buffIcons) Destroy(go);
            _buffIcons.Clear();
            int bCount = Mathf.Min(4, _world.ActiveBuffs.Count);
            for (int i = 0; i < bCount; i++)
            {
                var b = _world.ActiveBuffs[i];
                var bx = CreateNormBox($"Buff_{i}", _buffRowArea, i * 0.25f, 0f, i * 0.25f + 0.22f, 1f, ColInput);
                AddOutline(bx, ColGold, 1f);
                var img = CreateNormBox("Ico", bx.transform, 0.10f, 0.10f, 0.90f, 0.90f, Color.clear).GetComponent<Image>();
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
            _hudZoneCoords.text = $"{zShort}  X:{p.x:F0} Y:{p.z:F0}";
        }

        private void UpdateMinimapDots()
        {
            if (_minimapArea == null || _world == null || !_world.InWorld) return;
            Vector3 self = _world.SelfPosition;
            float yawRad = (_controls != null ? _controls.Yaw : 0f) * Mathf.Deg2Rad;
            float cos = Mathf.Cos(yawRad), sin = Mathf.Sin(yawRad);
            int used = 0;
            foreach (var kv in _world.Entities)
            {
                if (used >= _minimapDots.Count) break;
                var e = kv.Value;
                if (e == null || e.Dead || e.Id == _world.SelfEntityId) continue;
                float dx = e.Position.x - self.x, dz = e.Position.z - self.z;
                if (dx * dx + dz * dz > MinimapRangeMeters * MinimapRangeMeters) continue;
                float u = 0.5f + ((dx * cos - dz * sin) / MinimapRangeMeters) * 0.42f;
                float v = 0.5f + ((dx * sin + dz * cos) / MinimapRangeMeters) * 0.42f;
                var dot = _minimapDots[used++];
                dot.color = e.Kind == "npc" ? new Color(0.25f, 0.90f, 0.45f) : e.Kind == "player" ? new Color(0.32f, 0.62f, 1f) : new Color(0.95f, 0.25f, 0.22f);
                SetAnchors(dot.rectTransform, u - 0.03f, v - 0.03f, u + 0.03f, v + 0.03f);
                dot.gameObject.SetActive(true);
            }
            for (int i = used; i < _minimapDots.Count; i++) _minimapDots[i].gameObject.SetActive(false);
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

        private void UpdateNameplatesAndDamage(float dt)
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
                var np = _nameplates[npUsed++];
                np.Rt.anchoredPosition = lp;
                np.Label.text = e.Name;
                np.Label.color = e.Kind == "npc" ? new Color(0.55f, 0.98f, 0.72f) : e.Kind == "player" ? new Color(0.65f, 0.85f, 1f) : new Color(1f, 0.86f, 0.72f);
                bool showHp = e.Kind == "monster" && e.MaxHp > 0;
                np.HpBg.SetActive(showHp);
                if (showHp) SetBarFill(np.HpFill, Mathf.Clamp01((float)e.Hp / Mathf.Max(1, e.MaxHp)));
                np.Root.SetActive(true);
            }
            for (int i = npUsed; i < _nameplates.Count; i++) _nameplates[i].Root.SetActive(false);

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
            string line = $"<color={col}>[{dto.ch}]</color> {dto.from}: {dto.text}";
            if (string.Equals(dto.ch, "system", StringComparison.OrdinalIgnoreCase)) { _chatSys.Add(line); if (_chatSys.Count > 30) _chatSys.RemoveAt(0); }
            _chatAll.Add(line); if (_chatAll.Count > 30) _chatAll.RemoveAt(0);
            RefreshChatViews();
        }

        private void HandleChatPm(ChatPmDto dto)
        {
            if (dto == null) return;
            string pfx = dto.kind == "out" ? $"To {dto.peer}" : $"From {dto.peer}";
            string line = $"<color=#d98eff>[PM]</color> {pfx}: {dto.text}";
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
            go.AddComponent<Image>().color = bg;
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

        private InputField CreateNormInputField(Transform parent, string placeholder, bool password, float minX, float minY, float maxX, float maxY)
        {
            var go = CreateNormBox("Input_" + placeholder, parent, minX, minY, maxX, maxY, ColInput);
            AddOutline(go, ColGoldDim, 1f);
            var input = go.AddComponent<InputField>();
            input.textComponent = CreateNormText(go.transform, string.Empty, 0.04f, 0.08f, 0.96f, 0.92f, 18, ColText, TextAnchor.MiddleLeft, FontStyle.Normal, 14, 24);
            input.placeholder = CreateNormText(go.transform, placeholder, 0.04f, 0.08f, 0.96f, 0.92f, 18, ColMuted, TextAnchor.MiddleLeft, FontStyle.Normal, 14, 24);
            input.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            return input;
        }

        private Toggle CreateNormToggle(Transform parent, string label, bool initial, float minX, float minY, float maxX, float maxY)
        {
            var go = new GameObject("Toggle_" + label);
            go.transform.SetParent(parent, false);
            SetAnchors(go.AddComponent<RectTransform>(), minX, minY, maxX, maxY);
            var toggle = go.AddComponent<Toggle>(); toggle.isOn = initial;
            var box = CreateNormBox("Box", go.transform, 0f, 0.14f, 0.12f, 0.86f, ColInput);
            box.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            var asp = box.AddComponent<AspectRatioFitter>(); asp.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth; asp.aspectRatio = 1f;
            AddOutline(box, ColGoldDim, 1f);
            var check = CreateNormBox("Check", box.transform, 0.22f, 0.22f, 0.78f, 0.78f, ColGold).GetComponent<Image>();
            check.raycastTarget = false;
            CreateNormText(go.transform, label, 0.16f, 0f, 1f, 1f, 14, ColMuted, TextAnchor.MiddleLeft, FontStyle.Normal, 10, 18);
            toggle.targetGraphic = box.GetComponent<Image>(); toggle.graphic = check;
            return toggle;
        }

        private Button CreateNormButton(Transform parent, string label, float minX, float minY, float maxX, float maxY, Color bg, Color fg, out Text textComp)
        {
            var go = CreateNormBox("Btn_" + label, parent, minX, minY, maxX, maxY, bg);
            if (bg.a > 0.05f) AddOutline(go, ColGoldDim, 1f);
            var btn = go.AddComponent<Button>();
            textComp = CreateNormText(go.transform, label, 0.05f, 0.08f, 0.95f, 0.92f, 15, fg, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 22);
            return btn;
        }

        private (Image fill, Text label) CreateNormBar(Transform parent, Color fillColor, string text, float minX, float minY, float maxX, float maxY)
        {
            var bg = CreateNormBox("Bar", parent, minX, minY, maxX, maxY, ColBarBg);
            bg.GetComponent<Image>().raycastTarget = false;
            var fillImg = CreateNormBox("Fill", bg.transform, 0.01f, 0.08f, 0.99f, 0.92f, fillColor).GetComponent<Image>();
            fillImg.raycastTarget = false;
            Text lbl = string.IsNullOrEmpty(text) ? null : CreateNormText(bg.transform, text, 0.02f, 0f, 0.98f, 1f, 11, ColText, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 15);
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

        private Button CreateCircularIconButton(Transform parent, string name, string label,
            float minX, float minY, float maxX, float maxY, Color bg, Color ringColor, Color fg, int fontSize, string iconRelPath, Action onClick, out Image iconImg)
        {
            var zone = CreateNormBox(name + "_Zone", parent, minX, minY, maxX, maxY, Color.clear);
            zone.GetComponent<Image>().raycastTarget = false;
            var go = CreateNormBox(name, zone.transform, 0f, 0f, 1f, 1f, bg);
            var img = go.GetComponent<Image>(); img.sprite = _circleSprite;
            var asp = go.AddComponent<AspectRatioFitter>(); asp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; asp.aspectRatio = 1f;
            var ring = CreateNormBox("Ring", go.transform, 0f, 0f, 1f, 1f, ringColor).GetComponent<Image>();
            ring.sprite = _ringSprite; ring.raycastTarget = false;
            var btn = go.AddComponent<Button>(); btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            Text lbl = CreateNormText(go.transform, label, 0.14f, 0.16f, 0.86f, 0.84f, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold, 7, fontSize + 4);
            iconImg = CreateNormBox("Icon", go.transform, 0.16f, 0.16f, 0.84f, 0.84f, Color.clear).GetComponent<Image>();
            iconImg.preserveAspect = true; iconImg.raycastTarget = false;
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
}
