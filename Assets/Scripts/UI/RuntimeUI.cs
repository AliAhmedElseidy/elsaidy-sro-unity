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
    /// <summary>
    /// Keeps its RectTransform aligned with Screen.safeArea so notches, camera cutouts,
    /// and gesture bars never obscure UI on any Android device or orientation.
    /// </summary>
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rt;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreen;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea || Screen.width != _lastScreen.x || Screen.height != _lastScreen.y)
            {
                Apply();
            }
        }

        public void Apply()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_rt == null || Screen.width <= 0 || Screen.height <= 0) return;

            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);

            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;
            min.x = Mathf.Clamp01(min.x / Screen.width);
            min.y = Mathf.Clamp01(min.y / Screen.height);
            max.x = Mathf.Clamp01(max.x / Screen.width);
            max.y = Mathf.Clamp01(max.y / Screen.height);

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
        public float MaxRadiusFraction = 0.36f;
        public Action<Vector2, bool> OnInputChanged;

        public void OnPointerDown(PointerEventData eventData) => UpdateHandle(eventData);

        public void OnDrag(PointerEventData eventData) => UpdateHandle(eventData);

        public void OnPointerUp(PointerEventData eventData)
        {
            if (Handle != null)
                Handle.anchoredPosition = Vector2.zero;
            OnInputChanged?.Invoke(Vector2.zero, false);
        }

        private void UpdateHandle(PointerEventData eventData)
        {
            if (Background == null || Handle == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Background, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
                return;

            float radius = Mathf.Max(24f, Mathf.Min(Background.rect.width, Background.rect.height) * MaxRadiusFraction);
            Vector2 clamped = Vector2.ClampMagnitude(localPoint, radius);
            Handle.anchoredPosition = clamped;
            Vector2 normalized = clamped / radius;
            OnInputChanged?.Invoke(normalized, true);
        }
    }

    /// <summary>
    /// 100% responsive programmatic dark-slate + antique gold (#b89858) uGUI.
    /// Uses CanvasScaler.ScreenMatchMode.Expand + SafeAreaFitter + pure normalized
    /// percentage anchors (zero Vertical/HorizontalLayoutGroup, ContentSizeFitter, or Mask).
    /// </summary>
    public class RuntimeUI : MonoBehaviour
    {
        private static readonly Color ColBg = new Color(0.06f, 0.08f, 0.11f, 0.92f);
        private static readonly Color ColPanel = new Color(0.10f, 0.13f, 0.18f, 0.94f);
        private static readonly Color ColInput = new Color(0.14f, 0.18f, 0.24f, 1f);
        private static readonly Color ColGold = new Color(0.722f, 0.596f, 0.345f, 1f); // #b89858
        private static readonly Color ColGoldDim = new Color(0.45f, 0.37f, 0.22f, 0.85f);
        private static readonly Color ColText = new Color(0.93f, 0.92f, 0.88f, 1f);
        private static readonly Color ColMuted = new Color(0.65f, 0.68f, 0.72f, 1f);
        private static readonly Color ColHp = new Color(0.76f, 0.20f, 0.22f, 1f);
        private static readonly Color ColMp = new Color(0.20f, 0.44f, 0.82f, 1f);
        private static readonly Color ColBarBg = new Color(0.07f, 0.09f, 0.12f, 0.95f);

        private SroApiClient _api;
        private SroWsClient _ws;
        private WorldManager _world;
        private TouchControls _controls;
        private JanganWorldLoader _janganLoader;
        private AssetCacheManager _cache;

        private Font _font;
        private Sprite _circleSprite;
        private Sprite _ringSprite;
        private Canvas _canvas;
        private RectTransform _safeRoot;
        private GameObject _backdrop;
        private Image _lobbyArtImg;
        private RectTransform _lobbyArtRt;

        // Panels
        private GameObject _loginPanel;
        private GameObject _patcherPanel;
        private GameObject _charPanel;
        private GameObject _createCharPanel;
        private GameObject _hudPanel;

        // Patcher widgets
        private Text _patcherStatusText;
        private Image _patcherFill;
        private bool _patcherCancelled;
        private bool _patcherRunning;

        // Create Character widgets
        private InputField _ccNameInput;
        private Text _ccRaceText;
        private Text _ccGenderText;
        private Text _ccStyleText;
        private Text _ccArmorText;
        private Text _ccWeaponText;
        private Text _ccStatusText;
        private Image _ccPortraitImg;
        private string _ccRace = "chinese";
        private string _ccGender = "male";
        private int _ccStyleIdx;
        private int _ccArmorIdx;
        private int _ccWeaponIdx;
        private static readonly string[] ArmorClasses = { "heavy", "light", "clothes" };
        private static readonly string[] ChWeapons = { "sword", "blade", "glavie", "spear", "bow" };
        private static readonly string[] EuWeapons = { "eu_sword", "eu_tsword", "eu_axe", "eu_dagger", "eu_crossbow", "eu_darkstaff", "eu_tstaff", "eu_staff", "eu_harp" };

        // Login widgets (stored with RectTransforms for clean Login <-> Register anchor shifting)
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

        // Character select widgets
        private RectTransform _charListBox;
        private Text _charStatusText;
        private string _selectedCharId;
        private string _selectedCharName;
        private string _pendingDeleteConfirmId;
        private readonly List<GameObject> _charRows = new List<GameObject>();

        // HUD widgets
        private Image _hudPortraitImg;
        private Text _hudNameLv;
        private Text _hudZone;
        private Image _hudHpFill;
        private Text _hudHpText;
        private Image _hudMpFill;
        private Text _hudMpText;
        private Image _hudExpFill;
        private Text _hudExpText;
        private Text _hudCoords;
        private Text _hudConn;
        private GameObject _targetBar;
        private Text _targetName;
        private GameObject _targetHpBarRoot;
        private Image _targetHpFill;
        private Text _toastText;
        private float _toastTimer;
        private Image _autoBtnBg;
        private Image _autoBtnRing;
        private Text _sfxBtnText;

        // Circular Minimap widgets
        private RectTransform _minimapArea;
        private readonly List<Image> _minimapDots = new List<Image>();
        private const int MaxMinimapDots = 28;
        private const float MinimapRangeMeters = 90f;

        // World Nameplates & Floating Combat Damage
        private RectTransform _worldUiLayer;
        private readonly List<NameplateEntry> _nameplates = new List<NameplateEntry>();
        private const int MaxNameplates = 14;
        private readonly List<FloatingDmgEntry> _floatingDmgs = new List<FloatingDmgEntry>();
        private const int MaxFloatingDmgs = 12;

        // Chat log + drawer
        private Text _chatMiniLog;
        private GameObject _chatDrawer;
        private Text _chatDrawerLog;
        private InputField _chatInput;
        private InputField _whisperToInput;
        private string _chatChannel = "global";
        private readonly List<string> _chatHistory = new List<string>();
        private readonly List<string> _chatSystemHistory = new List<string>();
        private readonly List<string> _chatWhisperHistory = new List<string>();
        private string _chatActiveTab = "world";

        // Inventory / Character modal
        private GameObject _invModal;
        private Text _invStatsText;
        private RectTransform _invEquipArea;
        private RectTransform _invBagArea;
        private readonly List<GameObject> _invDynamicItems = new List<GameObject>();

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

        // Loading overlay widgets
        private GameObject _loadingOverlay;
        private Image _loadingFill;
        private Text _loadingText;

        // Error overlay widgets (hidden unless Error/Exception occurs)
        private GameObject _errorOverlay;
        private Text _errorOverlayText;
        private string _pendingErrorMsg;

        private float _coordRefreshTimer;

        public void Initialize(SroApiClient api, SroWsClient ws, WorldManager world, TouchControls controls, JanganWorldLoader janganLoader = null, AssetCacheManager cache = null)
        {
            _api = api;
            _ws = ws;
            _world = world;
            _controls = controls;
            _janganLoader = janganLoader;
            _cache = cache;

            _font = LoadSafeFont();
            _circleSprite = CreateCircleSprite(128);
            _ringSprite = CreateRingSprite(128, 0.075f);
            BuildCanvasAndSafeArea();
            BuildLoginPanel();
            BuildPatcherPanel();
            BuildCharSelectPanel();
            BuildCreateCharPanel();
            BuildHudPanel();
            BuildLoadingOverlay();
            BuildErrorOverlay();

            // Load authentic Silkroad Jangan artwork & lobby music on startup
            LoadLobbyArtAsync();
            _world?.StartLobbyMusic();

            Application.logMessageReceived += HandleLogMessage;

            if (_world != null)
            {
                _world.OnWorldStateChanged += RefreshHud;
                _world.OnStatusMessage += ShowToast;
                _world.OnFloatingDamage += SpawnFloatingDamage;
            }
            if (_janganLoader != null)
                _janganLoader.OnLoadingProgress += HandleLoadingProgress;
            if (_ws != null)
            {
                _ws.OnAuthOk += _ => ShowToast("Authenticated — loading zone...");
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
            }
            if (_ws != null)
            {
                _ws.OnChatRecv -= HandleChatRecv;
                _ws.OnChatPm -= HandleChatPm;
            }
            if (_janganLoader != null)
            {
                _janganLoader.OnLoadingProgress -= HandleLoadingProgress;
            }
        }

        public void ShowFatalError(string message)
        {
            _pendingErrorMsg = message;
            ApplyPendingError();
        }

        private void HandleLogMessage(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert)
                return;

            string firstStack = string.Empty;
            if (!string.IsNullOrEmpty(stackTrace))
            {
                int nl = stackTrace.IndexOf('\n');
                firstStack = nl > 0 ? stackTrace.Substring(0, nl).Trim() : stackTrace.Trim();
            }

            string msg = string.IsNullOrEmpty(firstStack) ? condition : $"{condition}\n{firstStack}";
            if (msg.Length > 260) msg = msg.Substring(0, 260) + "...";
            _pendingErrorMsg = $"[{type}] {msg}";
        }

        private void ApplyPendingError()
        {
            if (string.IsNullOrEmpty(_pendingErrorMsg) || _errorOverlay == null || _errorOverlayText == null)
                return;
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
                // Subtle slow Ken Burns breathe on the Silkroad Jangan backdrop
                float zoom = 1.06f + Mathf.Sin(Time.unscaledTime * 0.08f) * 0.04f;
                _lobbyArtRt.localScale = new Vector3(zoom, zoom, 1f);
            }

            if (_hudPanel != null && _hudPanel.activeSelf)
            {
                UpdateNameplatesAndDamage(Time.unscaledDeltaTime);

                _coordRefreshTimer += Time.unscaledDeltaTime;
                if (_coordRefreshTimer >= 0.12f)
                {
                    _coordRefreshTimer = 0f;
                    RefreshHudCoords();
                    UpdateMinimapDots();
                }
            }
        }

        private enum ScreenMode { Login, Patcher, CharSelect, CreateChar, Hud }

        private void ShowScreen(ScreenMode mode)
        {
            if (_backdrop != null)
                _backdrop.SetActive(mode != ScreenMode.Hud);
            _loginPanel.SetActive(mode == ScreenMode.Login);
            if (_patcherPanel != null) _patcherPanel.SetActive(mode == ScreenMode.Patcher);
            _charPanel.SetActive(mode == ScreenMode.CharSelect);
            if (_createCharPanel != null) _createCharPanel.SetActive(mode == ScreenMode.CreateChar);
            _hudPanel.SetActive(mode == ScreenMode.Hud);

            if (mode == ScreenMode.Login)
                UpdateResumeButtonVisibility();
            if (mode == ScreenMode.CreateChar)
                RefreshCreateCharUi();
            if (mode == ScreenMode.Hud)
                RefreshHud();
        }

        private void CheckServerStatus()
        {
            if (_api == null) return;
            _serverStatusText.text = "Checking server...";
            _api.GetServerStatus((ok, res, _) =>
            {
                if (ok && res != null)
                    _serverStatusText.text = $"● {res.status.ToUpperInvariant()}  |  {res.online} online";
                else
                    _serverStatusText.text = "● Offline / unreachable";
            });
            _api.GetSecurityQuestions((ok, list, _) =>
            {
                if (ok && list != null && list.Length > 0)
                    _defaultQuestionId = list[0].id;
            });
        }

        #region UI Builders (100% Normalized Percentage Anchors)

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

            // Full-screen background underlay outside cutouts during Login/Patcher/CharSelect (hidden in HUD!)
            _backdrop = new GameObject("Backdrop");
            _backdrop.transform.SetParent(go.transform, false);
            var bgImg = _backdrop.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.07f, 0.10f, 1f);
            bgImg.raycastTarget = false;
            SetAnchors(_backdrop.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f);

            // Authentic Silkroad Jangan aerial artwork behind vignette
            var artGo = new GameObject("LobbyArt");
            artGo.transform.SetParent(_backdrop.transform, false);
            _lobbyArtImg = artGo.AddComponent<Image>();
            _lobbyArtImg.color = Color.clear;
            _lobbyArtImg.preserveAspect = true;
            _lobbyArtImg.raycastTarget = false;
            _lobbyArtRt = artGo.GetComponent<RectTransform>();
            SetAnchors(_lobbyArtRt, -0.05f, -0.05f, 1.05f, 1.05f);

            var vignette = new GameObject("Vignette");
            vignette.transform.SetParent(_backdrop.transform, false);
            var vigImg = vignette.AddComponent<Image>();
            vigImg.color = new Color(0.04f, 0.05f, 0.08f, 0.62f);
            vigImg.raycastTarget = false;
            SetAnchors(vignette.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f);

            // SafeArea root for every single UI panel
            var safeGo = new GameObject("SafeArea");
            safeGo.transform.SetParent(go.transform, false);
            _safeRoot = safeGo.AddComponent<RectTransform>();
            SetAnchors(_safeRoot, 0f, 0f, 1f, 1f);
            safeGo.AddComponent<SafeAreaFitter>();
        }

        private void BuildLoginPanel()
        {
            _loginPanel = CreateNormBox("LoginPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);

            // Login Card: anchorMin = (0.26, 0.12), anchorMax = (0.74, 0.88) inside SafeArea
            var card = CreateNormBox("Card", _loginPanel.transform, 0.26f, 0.12f, 0.74f, 0.88f, ColPanel);
            AddOutline(card, ColGold, 1.5f);

            _loginTitle = CreateNormText(card.transform, "ELSAIDY", 0.06f, 0.84f, 0.94f, 0.96f,
                28, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold, 16, 40);

            _serverStatusText = CreateNormText(card.transform, "SILKROAD MOBILE  •  Checking...", 0.06f, 0.76f, 0.94f, 0.84f,
                14, ColMuted, TextAnchor.MiddleCenter, FontStyle.Normal, 10, 20);

            // Subtle header badge & version tag in screen corners during Login
            CreateNormText(_loginPanel.transform, "ELSAIDY — SILKROAD MOBILE", 0.03f, 0.91f, 0.55f, 0.97f,
                16, ColGold, TextAnchor.MiddleLeft, FontStyle.Bold, 11, 20);
            CreateNormText(_loginPanel.transform, "v0.1.0", 0.82f, 0.91f, 0.97f, 0.97f,
                12, ColMuted, TextAnchor.MiddleRight, FontStyle.Normal, 9, 15);
            var clearBtn = CreateNormButton(_loginPanel.transform, "CLEAR CACHE", 0.80f, 0.03f, 0.97f, 0.10f,
                new Color(0.14f, 0.14f, 0.18f, 0.85f), ColMuted, out _);
            clearBtn.onClick.AddListener(() =>
            {
                _cache?.ClearAllCache();
                _loginStatusText.text = "Local cache cleared.";
            });

            _userInput = CreateNormInputField(card.transform, "User ID", false, 0.06f, 0.58f, 0.94f, 0.72f);
            _passInput = CreateNormInputField(card.transform, "Password", true, 0.06f, 0.40f, 0.94f, 0.54f);
            _passInput.onEndEdit.AddListener(HandlePasswordEndEdit);

            _emailInput = CreateNormInputField(card.transform, "Email", false, 0.06f, 0.36f, 0.94f, 0.48f);
            _answerInput = CreateNormInputField(card.transform, "Security Answer", false, 0.06f, 0.22f, 0.94f, 0.34f);

            _rememberToggle = CreateNormToggle(card.transform, "Remember me", true, 0.06f, 0.29f, 0.56f, 0.37f);

            _resumeBtn = CreateNormButton(card.transform, "RESUME", 0.60f, 0.29f, 0.94f, 0.37f,
                ColInput, ColGold, out _);
            _resumeBtn.onClick.AddListener(OnResumeSessionClicked);

            _submitBtn = CreateNormButton(card.transform, "LOGIN", 0.06f, 0.12f, 0.48f, 0.26f,
                ColGold, new Color(0.08f, 0.09f, 0.11f), out _submitText);
            _submitBtn.onClick.AddListener(OnSubmitAuthClicked);

            _modeToggleBtn = CreateNormButton(card.transform, "REGISTER", 0.52f, 0.12f, 0.94f, 0.26f,
                ColInput, ColGold, out _modeToggleText);
            _modeToggleBtn.onClick.AddListener(ToggleAuthMode);

            _loginStatusText = CreateNormText(card.transform, string.Empty, 0.06f, 0.02f, 0.94f, 0.11f,
                14, new Color(0.95f, 0.72f, 0.42f), TextAnchor.MiddleCenter, FontStyle.Normal, 10, 18);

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
            if (_resumeBtn == null) return;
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

            var skipBtn = CreateNormButton(card.transform, "SKIP", 0.38f, 0.08f, 0.62f, 0.24f,
                ColInput, ColGold, out _);
            skipBtn.onClick.AddListener(() =>
            {
                _patcherCancelled = true;
                ShowScreen(ScreenMode.CharSelect);
                LoadCharacters();
            });
            _patcherPanel.SetActive(false);
        }

        private void BuildCharSelectPanel()
        {
            _charPanel = CreateNormBox("CharSelectPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);

            var card = CreateNormBox("Card", _charPanel.transform, 0.16f, 0.10f, 0.84f, 0.90f, ColPanel);
            AddOutline(card, ColGold, 1.5f);

            CreateNormText(card.transform, "SELECT CHARACTER", 0.04f, 0.86f, 0.96f, 0.96f,
                24, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold, 14, 34);

            var listBox = CreateNormBox("ListBox", card.transform, 0.04f, 0.22f, 0.96f, 0.84f, ColInput);
            _charListBox = listBox.GetComponent<RectTransform>();

            var enterBtn = CreateNormButton(card.transform, "ENTER WORLD", 0.04f, 0.06f, 0.34f, 0.18f,
                ColGold, new Color(0.08f, 0.09f, 0.11f), out _);
            enterBtn.onClick.AddListener(OnEnterWorldClicked);

            var createBtn = CreateNormButton(card.transform, "CREATE", 0.36f, 0.06f, 0.56f, 0.18f,
                ColInput, ColGold, out _);
            createBtn.onClick.AddListener(() => ShowScreen(ScreenMode.CreateChar));

            var delBtn = CreateNormButton(card.transform, "DELETE", 0.58f, 0.06f, 0.74f, 0.18f,
                new Color(0.32f, 0.14f, 0.16f), ColText, out _);
            delBtn.onClick.AddListener(OnDeleteCharClicked);

            var refreshBtn = CreateNormButton(card.transform, "REFRESH", 0.76f, 0.06f, 0.87f, 0.18f,
                ColInput, ColText, out _);
            refreshBtn.onClick.AddListener(LoadCharacters);

            var logoutBtn = CreateNormButton(card.transform, "EXIT", 0.88f, 0.06f, 0.96f, 0.18f,
                new Color(0.24f, 0.12f, 0.14f), ColMuted, out _);
            logoutBtn.onClick.AddListener(OnLogoutClicked);

            _charStatusText = CreateNormText(card.transform, string.Empty, 0.04f, 0.01f, 0.96f, 0.055f,
                13, ColMuted, TextAnchor.MiddleCenter, FontStyle.Normal, 9, 16);
        }

        private void BuildCreateCharPanel()
        {
            _createCharPanel = CreateNormBox("CreateCharPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);
            var card = CreateNormBox("Card", _createCharPanel.transform, 0.18f, 0.10f, 0.82f, 0.90f, ColPanel);
            AddOutline(card, ColGold, 1.5f);

            CreateNormText(card.transform, "CREATE CHARACTER", 0.04f, 0.87f, 0.96f, 0.96f,
                22, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold, 14, 30);

            // Portrait preview on the left
            var portBox = CreateNormBox("PortraitBox", card.transform, 0.04f, 0.42f, 0.28f, 0.83f, ColInput);
            AddOutline(portBox, ColGold, 1.2f);
            var portGo = CreateNormBox("Portrait", portBox.transform, 0.06f, 0.06f, 0.94f, 0.94f, Color.clear);
            _ccPortraitImg = portGo.GetComponent<Image>();
            _ccPortraitImg.preserveAspect = true;
            _ccPortraitImg.raycastTarget = false;

            // Right-hand selectors (all normalized Y bands)
            _ccNameInput = CreateNormInputField(card.transform, "Character Name", false, 0.32f, 0.72f, 0.96f, 0.83f);

            var raceBtn = CreateNormButton(card.transform, "RACE: CHINESE", 0.32f, 0.59f, 0.63f, 0.69f, ColInput, ColGold, out _ccRaceText);
            raceBtn.onClick.AddListener(() => { _ccRace = _ccRace == "chinese" ? "european" : "chinese"; _ccStyleIdx = 0; _ccWeaponIdx = 0; RefreshCreateCharUi(); });

            var genderBtn = CreateNormButton(card.transform, "GENDER: MALE", 0.65f, 0.59f, 0.96f, 0.69f, ColInput, ColGold, out _ccGenderText);
            genderBtn.onClick.AddListener(() => { _ccGender = _ccGender == "male" ? "female" : "male"; _ccStyleIdx = 0; RefreshCreateCharUi(); });

            var stylePrev = CreateNormButton(card.transform, "<", 0.32f, 0.46f, 0.40f, 0.56f, ColInput, ColGold, out _);
            stylePrev.onClick.AddListener(() => { _ccStyleIdx--; RefreshCreateCharUi(); });
            _ccStyleText = CreateNormText(card.transform, "Style", 0.41f, 0.46f, 0.87f, 0.56f, 13, ColText, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 16);
            var styleNext = CreateNormButton(card.transform, ">", 0.88f, 0.46f, 0.96f, 0.56f, ColInput, ColGold, out _);
            styleNext.onClick.AddListener(() => { _ccStyleIdx++; RefreshCreateCharUi(); });

            var armorBtn = CreateNormButton(card.transform, "ARMOR: HEAVY", 0.32f, 0.33f, 0.63f, 0.43f, ColInput, ColText, out _ccArmorText);
            armorBtn.onClick.AddListener(() => { _ccArmorIdx = (_ccArmorIdx + 1) % ArmorClasses.Length; RefreshCreateCharUi(); });

            var wpnPrev = CreateNormButton(card.transform, "<", 0.65f, 0.33f, 0.71f, 0.43f, ColInput, ColGold, out _);
            wpnPrev.onClick.AddListener(() => { _ccWeaponIdx--; RefreshCreateCharUi(); });
            _ccWeaponText = CreateNormText(card.transform, "sword", 0.72f, 0.33f, 0.89f, 0.43f, 12, ColText, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 15);
            var wpnNext = CreateNormButton(card.transform, ">", 0.90f, 0.33f, 0.96f, 0.43f, ColInput, ColGold, out _);
            wpnNext.onClick.AddListener(() => { _ccWeaponIdx++; RefreshCreateCharUi(); });

            var submitCreate = CreateNormButton(card.transform, "CREATE", 0.24f, 0.12f, 0.54f, 0.25f, ColGold, new Color(0.08f, 0.09f, 0.11f), out _);
            submitCreate.onClick.AddListener(OnSubmitCreateCharClicked);

            var backBtn = CreateNormButton(card.transform, "BACK", 0.58f, 0.12f, 0.78f, 0.25f, ColInput, ColText, out _);
            backBtn.onClick.AddListener(() => { ShowScreen(ScreenMode.CharSelect); LoadCharacters(); });

            _ccStatusText = CreateNormText(card.transform, string.Empty, 0.04f, 0.02f, 0.96f, 0.10f,
                13, new Color(0.95f, 0.72f, 0.42f), TextAnchor.MiddleCenter, FontStyle.Normal, 9, 16);

            _createCharPanel.SetActive(false);
        }

        private void BuildHudPanel()
        {
            _hudPanel = CreateNormBox("HudPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);
            var bgImg = _hudPanel.GetComponent<Image>();
            if (bgImg != null) bgImg.raycastTarget = false;

            // World-projected layer sits behind all HUD panels/buttons
            var wLayerGo = CreateNormBox("WorldUiLayer", _hudPanel.transform, 0f, 0f, 1f, 1f, Color.clear);
            wLayerGo.GetComponent<Image>().raycastTarget = false;
            _worldUiLayer = wLayerGo.GetComponent<RectTransform>();
            BuildNameplateAndDamagePools();

            // TOP-LEFT: Circular Character Portrait + Name/Lv + HP/MP bars + Zone
            var topLeft = CreateNormBox("TopLeft", _hudPanel.transform, 0.015f, 0.795f, 0.305f, 0.98f, ColPanel);
            AddOutline(topLeft, ColGoldDim, 1.2f);

            var portZone = CreateNormBox("PortraitZone", topLeft.transform, 0.025f, 0.14f, 0.265f, 0.86f, Color.clear);
            portZone.GetComponent<Image>().raycastTarget = false;
            var portCircle = CreateNormBox("PortraitCircle", portZone.transform, 0f, 0f, 1f, 1f, ColInput);
            portCircle.GetComponent<Image>().sprite = _circleSprite;
            var portAsp = portCircle.AddComponent<AspectRatioFitter>();
            portAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            portAsp.aspectRatio = 1f;
            var pImgGo = CreateNormBox("Img", portCircle.transform, 0.08f, 0.08f, 0.92f, 0.92f, Color.clear);
            _hudPortraitImg = pImgGo.GetComponent<Image>();
            _hudPortraitImg.preserveAspect = true;
            _hudPortraitImg.raycastTarget = false;
            var portRing = CreateNormBox("Ring", portCircle.transform, 0f, 0f, 1f, 1f, ColGold);
            var portRingImg = portRing.GetComponent<Image>();
            portRingImg.sprite = _ringSprite;
            portRingImg.raycastTarget = false;

            _hudNameLv = CreateNormText(topLeft.transform, "Player  Lv.1", 0.29f, 0.72f, 0.95f, 0.95f,
                14, ColGold, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 19);
            (_hudHpFill, _hudHpText) = CreateNormBar(topLeft.transform, ColHp, "HP 0/0", 0.29f, 0.45f, 0.95f, 0.69f);
            (_hudMpFill, _hudMpText) = CreateNormBar(topLeft.transform, ColMp, "MP 0/0", 0.29f, 0.21f, 0.95f, 0.43f);
            _hudZone = CreateNormText(topLeft.transform, "Zone", 0.29f, 0.03f, 0.95f, 0.19f,
                11, ColMuted, TextAnchor.MiddleLeft, FontStyle.Normal, 8, 14);

            // TOP-CENTER: Selected Target bar (hides HP bar & Lv.0 for friendly NPCs)
            _targetBar = CreateNormBox("TargetBar", _hudPanel.transform, 0.36f, 0.88f, 0.64f, 0.98f, ColPanel);
            AddOutline(_targetBar, ColGold, 1.2f);
            _targetName = CreateNormText(_targetBar.transform, "Target", 0.06f, 0.48f, 0.94f, 0.92f,
                14, ColText, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 19);
            (_targetHpFill, _) = CreateNormBar(_targetBar.transform, ColHp, string.Empty, 0.06f, 0.12f, 0.94f, 0.42f);
            _targetHpBarRoot = _targetHpFill.transform.parent.gameObject;
            _targetBar.SetActive(false);

            // TOP-RIGHT: Zone Coords Header + Circular Gold-Rimmed Radar Minimap
            var coordBox = CreateNormBox("TopRightCoords", _hudPanel.transform, 0.76f, 0.91f, 0.985f, 0.985f, ColPanel);
            AddOutline(coordBox, ColGoldDim, 1f);
            _hudConn = CreateNormText(coordBox.transform, "● Online", 0.05f, 0.52f, 0.95f, 0.96f,
                10, ColGold, TextAnchor.MiddleRight, FontStyle.Bold, 8, 13);
            _hudCoords = CreateNormText(coordBox.transform, "X:0 Z:0", 0.05f, 0.04f, 0.95f, 0.54f,
                10, ColText, TextAnchor.MiddleRight, FontStyle.Normal, 8, 13);

            var mapZone = CreateNormBox("MinimapZone", _hudPanel.transform, 0.825f, 0.64f, 0.945f, 0.90f, Color.clear);
            mapZone.GetComponent<Image>().raycastTarget = false;
            var mapCircle = CreateNormBox("Minimap", mapZone.transform, 0f, 0f, 1f, 1f, new Color(0.06f, 0.10f, 0.13f, 0.88f));
            var mapImg = mapCircle.GetComponent<Image>();
            mapImg.sprite = _circleSprite;
            mapImg.raycastTarget = false;
            var mapAspect = mapCircle.AddComponent<AspectRatioFitter>();
            mapAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            mapAspect.aspectRatio = 1f;
            _minimapArea = mapCircle.GetComponent<RectTransform>();

            var mapRing = CreateNormBox("MinimapRing", mapCircle.transform, 0f, 0f, 1f, 1f, ColGold);
            var mapRingImg = mapRing.GetComponent<Image>();
            mapRingImg.sprite = _ringSprite;
            mapRingImg.raycastTarget = false;

            // Center player indicator dot
            var selfDot = CreateNormBox("SelfDot", mapCircle.transform, 0.44f, 0.44f, 0.56f, 0.56f, ColGold);
            var selfDotImg = selfDot.GetComponent<Image>();
            selfDotImg.sprite = _circleSprite;
            selfDotImg.raycastTarget = false;

            // Pre-allocate pooled minimap radar dots
            for (int i = 0; i < MaxMinimapDots; i++)
            {
                var d = CreateNormBox($"Dot_{i}", mapCircle.transform, 0.47f, 0.47f, 0.53f, 0.53f, Color.red);
                var di = d.GetComponent<Image>();
                di.sprite = _circleSprite;
                di.raycastTarget = false;
                d.SetActive(false);
                _minimapDots.Add(di);
            }

            // Right-edge compact circular utility buttons: INV, CHAR, AUTO, SFX (real Silkroad underbar icons!)
            CreateCircularIconButton(_hudPanel.transform, "BtnINV", "INV", 0.946f, 0.825f, 0.990f, 0.895f,
                ColPanel, ColGoldDim, ColGold, 9, "ui/underbar/ub_new_inventory.png", ToggleInvModal, out _);
            CreateCircularIconButton(_hudPanel.transform, "BtnCHAR", "CHAR", 0.946f, 0.742f, 0.990f, 0.812f,
                ColPanel, ColGoldDim, ColText, 9, "ui/underbar/ub_new_character.png", ToggleInvModal, out _);
            var autoBtn = CreateCircularIconButton(_hudPanel.transform, "BtnAUTO", "AUTO", 0.946f, 0.659f, 0.990f, 0.729f,
                ColPanel, ColGoldDim, ColText, 9, "icons/act_autopotion.png", () => _world.ToggleAutoHunt(), out _);
            _autoBtnBg = autoBtn.GetComponent<Image>();
            _autoBtnRing = autoBtn.transform.Find("Ring")?.GetComponent<Image>();
            var sfxBtn = CreateCircularIconButton(_hudPanel.transform, "BtnSFX", "SFX", 0.946f, 0.576f, 0.990f, 0.646f,
                ColPanel, ColGoldDim, ColMuted, 9, null, () => _world.ToggleMute(), out _);
            _sfxBtnText = sfxBtn.GetComponentInChildren<Text>();

            // BOTTOM-LEFT: Sleek Circular Gold-Trimmed Virtual Joystick
            var joyZone = CreateNormBox("JoystickZone", _hudPanel.transform, 0.02f, 0.045f, 0.19f, 0.34f, Color.clear);
            joyZone.GetComponent<Image>().raycastTarget = false;

            var joyBg = CreateNormBox("Joystick", joyZone.transform, 0f, 0f, 1f, 1f, new Color(0.08f, 0.11f, 0.16f, 0.56f));
            joyBg.GetComponent<Image>().sprite = _circleSprite;
            joyBg.GetComponent<RectTransform>().pivot = new Vector2(0f, 0f);
            var joyAspect = joyBg.AddComponent<AspectRatioFitter>();
            joyAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            joyAspect.aspectRatio = 1f;

            var joyRing = CreateNormBox("JoystickRing", joyBg.transform, 0f, 0f, 1f, 1f, ColGold);
            var joyRingImg = joyRing.GetComponent<Image>();
            joyRingImg.sprite = _ringSprite;
            joyRingImg.raycastTarget = false;

            var handleGo = CreateNormBox("Handle", joyBg.transform, 0.30f, 0.30f, 0.70f, 0.70f, new Color(0.722f, 0.596f, 0.345f, 0.88f));
            var handleImg = handleGo.GetComponent<Image>();
            handleImg.sprite = _circleSprite;
            handleImg.raycastTarget = false;

            var joyHandler = joyBg.AddComponent<JoystickPointerHandler>();
            joyHandler.Background = joyBg.GetComponent<RectTransform>();
            joyHandler.Handle = handleGo.GetComponent<RectTransform>();
            joyHandler.MaxRadiusFraction = 0.34f;
            joyHandler.OnInputChanged = (vec, active) => _controls.SetJoystickInput(vec, active);

            // BOTTOM-RIGHT: Large Circular Attack Button + Real Icon Arc (Skills 1-4, TGT, LOOT, POT)
            var atkBtn = CreateCircularIconButton(_hudPanel.transform, "AttackButton", "ATK",
                0.855f, 0.055f, 0.980f, 0.285f, new Color(0.10f, 0.13f, 0.18f, 0.88f), ColGold, ColGold, 18,
                "icons/sro_item_sword01.png", () => _world.AttackCurrentOrNearest(), out _);
            atkBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);

            CreateCircularIconButton(_hudPanel.transform, "Skill1", "1", 0.765f, 0.065f, 0.835f, 0.19f, ColPanel, ColGoldDim, ColText, 14,
                "icons/sro_sword_chain_a.png", () => _world.AttackCurrentOrNearest(), out _);
            CreateCircularIconButton(_hudPanel.transform, "Skill2", "2", 0.775f, 0.205f, 0.845f, 0.33f, ColPanel, ColGoldDim, ColText, 14,
                "icons/sro_sword_geomgi_a.png", () => _world.AttackCurrentOrNearest(), out _);
            CreateCircularIconButton(_hudPanel.transform, "Skill3", "3", 0.825f, 0.315f, 0.895f, 0.44f, ColPanel, ColGoldDim, ColText, 14,
                "icons/sro_fire_descry_a.png", () => _world.AttackCurrentOrNearest(), out _);
            CreateCircularIconButton(_hudPanel.transform, "Skill4", "4", 0.905f, 0.325f, 0.975f, 0.45f, ColPanel, ColGoldDim, ColText, 14,
                "icons/sro_lightning_chundung_a.png", () => _world.AttackCurrentOrNearest(), out _);

            CreateCircularIconButton(_hudPanel.transform, "BtnTGT", "TGT", 0.688f, 0.065f, 0.752f, 0.175f, ColInput, ColGold, ColGold, 10,
                null, () => _world.SelectNearestMonster(), out _);
            CreateCircularIconButton(_hudPanel.transform, "BtnLOOT", "LOOT", 0.696f, 0.195f, 0.760f, 0.305f, ColInput, ColGoldDim, ColMuted, 9,
                "ui/cursors/pick.png", () => _world.LootNearest(), out _);
            CreateCircularIconButton(_hudPanel.transform, "BtnPOT", "POT", 0.908f, 0.470f, 0.972f, 0.568f, new Color(0.28f, 0.12f, 0.14f, 0.90f), ColGoldDim, ColText, 10,
                "icons/sro_item_hp_potion_02.png", () => _world.UseQuickHpPotion(), out _);

            // BOTTOM-CENTER: Slim 3-line translucent Chat log + Chat icon toggle
            CreateCircularIconButton(_hudPanel.transform, "BtnChat", "CHAT", 0.215f, 0.042f, 0.268f, 0.132f,
                ColPanel, ColGold, ColGold, 9, "icons/act_party.png", ToggleChatDrawer, out _);

            var chatBg = CreateNormBox("ChatMiniLog", _hudPanel.transform, 0.275f, 0.036f, 0.675f, 0.145f, new Color(0.05f, 0.07f, 0.10f, 0.58f));
            AddOutline(chatBg, new Color(0.722f, 0.596f, 0.345f, 0.38f), 1f);
            _chatMiniLog = CreateNormText(chatBg.transform, "Welcome to Elsaidy.", 0.025f, 0.06f, 0.975f, 0.94f,
                12, ColText, TextAnchor.LowerLeft, FontStyle.Normal, 9, 14);
            _chatMiniLog.horizontalOverflow = HorizontalWrapMode.Wrap;
            _chatMiniLog.verticalOverflow = VerticalWrapMode.Truncate;

            // TOAST feedback above chat bar
            var toastGo = CreateNormBox("Toast", _hudPanel.transform, 0.28f, 0.155f, 0.66f, 0.205f, Color.clear);
            toastGo.GetComponent<Image>().raycastTarget = false;
            _toastText = CreateNormText(toastGo.transform, string.Empty, 0f, 0f, 1f, 1f,
                15, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold, 10, 22);

            // BOTTOM FULL-WIDTH EXP BAR
            var expBg = CreateNormBox("ExpBar", _hudPanel.transform, 0f, 0f, 1f, 0.028f, new Color(0.04f, 0.05f, 0.07f, 0.95f));
            _hudExpFill = CreateNormBox("Fill", expBg.transform, 0f, 0.08f, 0f, 0.92f, new Color(0.32f, 0.72f, 0.32f, 0.95f)).GetComponent<Image>();
            _hudExpFill.raycastTarget = false;
            _hudExpText = CreateNormText(expBg.transform, "EXP 0.0%", 0.02f, 0f, 0.98f, 1f,
                10, ColText, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 12);

            BuildChatDrawer();
            BuildInvModal();
        }

        private void BuildNameplateAndDamagePools()
        {
            for (int i = 0; i < MaxNameplates; i++)
            {
                var root = new GameObject($"NP_{i}");
                root.transform.SetParent(_worldUiLayer, false);
                var rt = root.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(128f, 28f);

                var lbl = CreateNormText(root.transform, string.Empty, 0f, 0.36f, 1f, 1f,
                    11, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);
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
                txt.font = _font;
                txt.fontSize = 22;
                txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.raycastTarget = false;
                go.SetActive(false);
                _floatingDmgs.Add(new FloatingDmgEntry { Label = txt, Rt = rt });
            }
        }

        private void BuildChatDrawer()
        {
            _chatDrawer = CreateNormBox("ChatDrawer", _hudPanel.transform, 0.04f, 0.16f, 0.44f, 0.62f, ColPanel);
            AddOutline(_chatDrawer, ColGold, 1.4f);

            var tWorld = CreateNormButton(_chatDrawer.transform, "WORLD", 0.03f, 0.87f, 0.31f, 0.97f, ColGoldDim, ColText, out _);
            tWorld.onClick.AddListener(() => { _chatActiveTab = "world"; _chatChannel = "global"; RefreshChatViews(); });
            var tPm = CreateNormButton(_chatDrawer.transform, "WHISPER", 0.33f, 0.87f, 0.61f, 0.97f, ColInput, ColText, out _);
            tPm.onClick.AddListener(() => { _chatActiveTab = "whisper"; RefreshChatViews(); });
            var tSys = CreateNormButton(_chatDrawer.transform, "SYSTEM", 0.63f, 0.87f, 0.86f, 0.97f, ColInput, ColText, out _);
            tSys.onClick.AddListener(() => { _chatActiveTab = "system"; RefreshChatViews(); });
            var tClose = CreateNormButton(_chatDrawer.transform, "X", 0.88f, 0.87f, 0.97f, 0.97f, new Color(0.32f, 0.14f, 0.14f), ColText, out _);
            tClose.onClick.AddListener(() => _chatDrawer.SetActive(false));

            var logBg = CreateNormBox("Log", _chatDrawer.transform, 0.03f, 0.24f, 0.97f, 0.84f, ColInput);
            _chatDrawerLog = CreateNormText(logBg.transform, string.Empty, 0.03f, 0.04f, 0.97f, 0.96f,
                12, ColText, TextAnchor.LowerLeft, FontStyle.Normal, 9, 14);
            _chatDrawerLog.horizontalOverflow = HorizontalWrapMode.Wrap;
            _chatDrawerLog.verticalOverflow = VerticalWrapMode.Truncate;

            _whisperToInput = CreateNormInputField(_chatDrawer.transform, "To", false, 0.03f, 0.04f, 0.25f, 0.20f);
            _chatInput = CreateNormInputField(_chatDrawer.transform, "Message...", false, 0.27f, 0.04f, 0.78f, 0.20f);
            var sendBtn = CreateNormButton(_chatDrawer.transform, "SEND", 0.80f, 0.04f, 0.97f, 0.20f, ColGold, new Color(0.08f, 0.09f, 0.11f), out _);
            sendBtn.onClick.AddListener(OnSendChatClicked);

            _chatDrawer.SetActive(false);
        }

        private void BuildInvModal()
        {
            _invModal = CreateNormBox("InvCharModal", _hudPanel.transform, 0.14f, 0.12f, 0.86f, 0.88f, ColPanel);
            AddOutline(_invModal, ColGold, 1.8f);

            CreateNormText(_invModal.transform, "CHARACTER & INVENTORY", 0.03f, 0.89f, 0.88f, 0.97f,
                20, ColGold, TextAnchor.MiddleLeft, FontStyle.Bold, 12, 24);
            var closeBtn = CreateNormButton(_invModal.transform, "X", 0.91f, 0.89f, 0.97f, 0.97f,
                new Color(0.32f, 0.14f, 0.14f), ColText, out _);
            closeBtn.onClick.AddListener(() => _invModal.SetActive(false));

            var statsBox = CreateNormBox("StatsBox", _invModal.transform, 0.03f, 0.61f, 0.44f, 0.87f, ColInput);
            AddOutline(statsBox, ColGoldDim, 1f);
            _invStatsText = CreateNormText(statsBox.transform, "Stats", 0.05f, 0.06f, 0.95f, 0.94f,
                13, ColText, TextAnchor.MiddleLeft, FontStyle.Normal, 9, 15);
            _invStatsText.horizontalOverflow = HorizontalWrapMode.Wrap;

            var equipBox = CreateNormBox("EquipBox", _invModal.transform, 0.03f, 0.05f, 0.44f, 0.59f, ColInput);
            AddOutline(equipBox, ColGoldDim, 1f);
            _invEquipArea = equipBox.GetComponent<RectTransform>();

            var bagBox = CreateNormBox("BagBox", _invModal.transform, 0.46f, 0.05f, 0.97f, 0.87f, ColInput);
            AddOutline(bagBox, ColGoldDim, 1f);
            _invBagArea = bagBox.GetComponent<RectTransform>();

            _invModal.SetActive(false);
        }

        private void BuildLoadingOverlay()
        {
            // Raised to y 0.19..0.27 so it never overlaps the TGT button
            _loadingOverlay = CreateNormBox("LoadingOverlay", _safeRoot, 0.30f, 0.19f, 0.70f, 0.27f, ColPanel);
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

            var dismissBtn = CreateNormButton(_errorOverlay.transform, "DISMISS", 0.38f, 0.05f, 0.62f, 0.23f,
                new Color(0.35f, 0.14f, 0.14f), ColText, out _);
            dismissBtn.onClick.AddListener(() => _errorOverlay.SetActive(false));

            _errorOverlay.SetActive(false);
        }

        private void HandleLoadingProgress(bool visible, float progress, string label)
        {
            if (_loadingOverlay == null) return;
            _loadingOverlay.SetActive(visible);
            if (!visible) return;
            if (_loadingText != null && !string.IsNullOrEmpty(label))
                _loadingText.text = $"{label} ({Mathf.RoundToInt(progress * 100f)}%)";
            SetBarFill(_loadingFill, progress);
        }

        #endregion

        #region Actions

        private void HandlePasswordEndEdit(string _)
        {
            if (_registerMode || _loginPanel == null || !_loginPanel.activeSelf) return;
            if (string.IsNullOrEmpty(_userInput.text) || string.IsNullOrEmpty(_passInput.text)) return;

            // Submit on Return/Enter or mobile Done button
            if (UnityEngine.Input.GetKeyDown(KeyCode.Return) ||
                UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter) ||
                !Application.isEditor)
            {
                OnSubmitAuthClicked();
            }
        }

        private void ToggleAuthMode()
        {
            _registerMode = !_registerMode;
            ApplyLoginModeLayout();
            _loginStatusText.text = string.Empty;
        }

        private void OnSubmitAuthClicked()
        {
            string userId = _userInput.text?.Trim();
            string pass = _passInput.text;

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(pass))
            {
                _loginStatusText.text = "Enter User ID and Password.";
                return;
            }

            if (_registerMode)
            {
                string email = _emailInput.text?.Trim();
                string answer = _answerInput.text?.Trim();
                if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(answer))
                {
                    _loginStatusText.text = "Enter Email and Security Answer.";
                    return;
                }

                _loginStatusText.text = "Registering...";
                _api.Register(userId, pass, email, _defaultQuestionId, answer, (ok, _, err) =>
                {
                    if (!ok)
                    {
                        _loginStatusText.text = err ?? "Registration failed.";
                        return;
                    }
                    _loginStatusText.text = "Account created! Signing in...";
                    _registerMode = false;
                    ApplyLoginModeLayout();
                    DoLogin(userId, pass);
                });
            }
            else
            {
                DoLogin(userId, pass);
            }
        }

        private void DoLogin(string userId, string pass)
        {
            _loginStatusText.text = "Signing in...";
            _api.Login(userId, pass, _rememberToggle.isOn, (ok, _, err) =>
            {
                if (!ok)
                {
                    _loginStatusText.text = err ?? "Login failed.";
                    return;
                }
                _loginStatusText.text = string.Empty;
                ProceedAfterAuth();
            });
        }

        private void OnResumeSessionClicked()
        {
            _loginStatusText.text = "Resuming session...";
            _api.RefreshSession(null, (ok, _, err) =>
            {
                if (!ok)
                {
                    _loginStatusText.text = err ?? "Session expired. Please login.";
                    UpdateResumeButtonVisibility();
                    return;
                }
                _loginStatusText.text = string.Empty;
                ProceedAfterAuth();
            });
        }

        private void ProceedAfterAuth()
        {
            if (_janganLoader != null && _cache != null && !_cache.HasStamp(JanganWorldLoader.PatchStampName))
            {
                StartFirstLaunchPatcher();
            }
            else
            {
                ShowScreen(ScreenMode.CharSelect);
                LoadCharacters();
            }
        }

        private async void StartFirstLaunchPatcher()
        {
            if (_patcherRunning) return;
            _patcherRunning = true;
            _patcherCancelled = false;
            ShowScreen(ScreenMode.Patcher);

            try
            {
                await _janganLoader.RunFirstLaunchPatcherAsync(
                    (pct, label) =>
                    {
                        if (_patcherFill != null) SetBarFill(_patcherFill, pct);
                        if (_patcherStatusText != null) _patcherStatusText.text = label;
                    },
                    () => _patcherCancelled);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[RuntimeUI] Patcher warning: {ex.Message}");
            }
            finally
            {
                _patcherRunning = false;
            }

            if (!_patcherCancelled)
            {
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
            if (_ccPortraitImg != null) ApplyIconAsync(_ccPortraitImg, GetPortraitPath(_ccRace, _ccGender), null);
        }

        private void OnSubmitCreateCharClicked()
        {
            string name = _ccNameInput != null ? _ccNameInput.text?.Trim() : string.Empty;
            if (string.IsNullOrEmpty(name) || name.Length < 2)
            {
                if (_ccStatusText != null) _ccStatusText.text = "Enter a valid character name (2+ chars).";
                return;
            }

            string[] styles = GetStylesForSelection();
            string[] weapons = _ccRace == "chinese" ? ChWeapons : EuWeapons;
            string style = styles[_ccStyleIdx % styles.Length];
            string armor = ArmorClasses[_ccArmorIdx % ArmorClasses.Length];
            string weapon = weapons[_ccWeaponIdx % weapons.Length];

            if (_ccStatusText != null) _ccStatusText.text = "Creating character...";
            _api.CreateCharacter(name, style, armor, weapon, (ok, _, err) =>
            {
                if (!ok)
                {
                    if (_ccStatusText != null) _ccStatusText.text = err ?? "Character creation failed.";
                    return;
                }
                if (_ccStatusText != null) _ccStatusText.text = string.Empty;
                if (_ccNameInput != null) _ccNameInput.text = string.Empty;
                ShowScreen(ScreenMode.CharSelect);
                LoadCharacters();
            });
        }

        private void OnDeleteCharClicked()
        {
            if (string.IsNullOrEmpty(_selectedCharId) || string.IsNullOrEmpty(_selectedCharName))
            {
                SetCharStatus("Select a character to delete.");
                return;
            }

            if (_pendingDeleteConfirmId != _selectedCharId)
            {
                _pendingDeleteConfirmId = _selectedCharId;
                SetCharStatus($"Tap DELETE again to permanently delete {_selectedCharName}.");
                return;
            }

            _pendingDeleteConfirmId = null;
            SetCharStatus($"Deleting {_selectedCharName}...");
            _api.DeleteCharacter(_selectedCharId, _selectedCharName, (ok, err) =>
            {
                if (!ok)
                {
                    SetCharStatus(err ?? "Delete failed.");
                    return;
                }
                _selectedCharId = null;
                _selectedCharName = null;
                LoadCharacters();
            });
        }

        private async void LoadLobbyArtAsync()
        {
            if (_cache == null || _lobbyArtImg == null) return;
            var sp = await _cache.LoadSpriteAsync("ground/baked/jangan/s_3_2.jpg");
            if (sp == null || _lobbyArtImg == null) return;
            _lobbyArtImg.sprite = sp;
            _lobbyArtImg.color = Color.white;
        }

        private void LoadCharacters()
        {
            SetCharStatus("Loading characters...");
            _api.ListCharacters((ok, chars, err) =>
            {
                foreach (var go in _charRows) Destroy(go);
                _charRows.Clear();

                if (!ok)
                {
                    SetCharStatus(err ?? "Failed to load characters.");
                    return;
                }

                if (chars == null || chars.Count == 0)
                {
                    _selectedCharId = null;
                    SetCharStatus("No characters on this account.");
                    return;
                }

                if (string.IsNullOrEmpty(_selectedCharId) || !chars.Exists(c => c.id == _selectedCharId))
                    _selectedCharId = chars[0].id;
                var selObj = chars.Find(c => c.id == _selectedCharId);
                _selectedCharName = selObj?.name;

                int count = chars.Count;
                float padY = 0.04f;
                float gapY = count <= 1 ? 0f : Mathf.Min(0.03f, 0.12f / count);
                float usable = 1f - padY * 2f - gapY * (count - 1);
                float slotH = Mathf.Min(0.22f, usable / count);

                for (int i = 0; i < count; i++)
                {
                    var ch = chars[i];
                    bool selected = ch.id == _selectedCharId;
                    float yMax = 1f - padY - i * (slotH + gapY);
                    float yMin = yMax - slotH;

                    string label = $"{ch.name}   —   Lv.{ch.level}  ({ch.race} / {ch.style})";
                    var btn = CreateNormButton(_charListBox, label, 0.03f, yMin, 0.97f, yMax,
                        selected ? ColGoldDim : ColPanel, ColText, out _);
                    string capturedId = ch.id;
                    string capturedName = ch.name;
                    btn.onClick.AddListener(() =>
                    {
                        _selectedCharId = capturedId;
                        _selectedCharName = capturedName;
                        _pendingDeleteConfirmId = null;
                        LoadCharacters();
                    });
                    _charRows.Add(btn.gameObject);
                }

                SetCharStatus($"{count} character(s) found.");
            });
        }

        private void OnEnterWorldClicked()
        {
            if (string.IsNullOrEmpty(_selectedCharId))
            {
                SetCharStatus("Select a character first.");
                return;
            }

            SetCharStatus("Requesting world ticket...");
            _api.EnterCharacter(_selectedCharId, (ok, enter, err) =>
            {
                if (!ok || enter == null)
                {
                    SetCharStatus(err ?? "Enter failed.");
                    return;
                }

                SetCharStatus("Connecting WebSocket...");
                _ws.ConnectWithTicket(enter.wsUrl, enter.ticket);
            });
        }

        private void OnLogoutClicked()
        {
            _ws.Disconnect();
            _world.ClearWorld();
            _api.Logout(_ =>
            {
                _selectedCharId = null;
                ShowScreen(ScreenMode.Login);
            });
        }

        private void RefreshHud()
        {
            if (_hudNameLv == null) return;
            _hudNameLv.text = $"{_world.SelfName}   Lv.{_world.SelfLevel}";
            _hudZone.text = _world.ZoneName;
            if (_hudPortraitImg != null)
                ApplyIconAsync(_hudPortraitImg, GetPortraitPath(_world.SelfRace, _world.SelfGender), null);

            float hpPct = Mathf.Clamp01((float)_world.SelfHp / Mathf.Max(1, _world.SelfMaxHp));
            float mpPct = Mathf.Clamp01((float)_world.SelfMp / Mathf.Max(1, _world.SelfMaxMp));
            SetBarFill(_hudHpFill, hpPct);
            _hudHpText.text = $"HP {_world.SelfHp}/{_world.SelfMaxHp}";
            SetBarFill(_hudMpFill, mpPct);
            _hudMpText.text = $"MP {_world.SelfMp}/{_world.SelfMaxMp}";

            if (_hudExpFill != null && _hudExpText != null)
            {
                float xpPct = Mathf.Clamp01((float)_world.SelfXp / Mathf.Max(1f, _world.SelfXpToNext));
                _hudExpFill.rectTransform.anchorMax = new Vector2(xpPct, 0.92f);
                _hudExpText.text = $"EXP {xpPct * 100f:F1}%";
            }

            if (_autoBtnRing != null)
                _autoBtnRing.color = _world.AutoHuntEnabled ? new Color(0.32f, 0.95f, 0.45f, 1f) : ColGoldDim;
            if (_autoBtnBg != null)
                _autoBtnBg.color = _world.AutoHuntEnabled ? new Color(0.14f, 0.34f, 0.18f, 0.95f) : ColPanel;
            if (_sfxBtnText != null)
                _sfxBtnText.text = _world.IsMuted ? "MUTE" : "SFX";

            var target = _world.SelectedTarget;
            if (target != null && !target.Dead)
            {
                _targetBar.SetActive(true);
                bool isNpc = target.Kind == "npc";
                if (_targetHpBarRoot != null)
                    _targetHpBarRoot.SetActive(!isNpc);
                if (isNpc)
                {
                    _targetName.text = target.Name;
                    _targetName.color = new Color(0.55f, 0.98f, 0.72f);
                    SetAnchors(_targetName.rectTransform, 0.06f, 0.12f, 0.94f, 0.88f);
                }
                else
                {
                    _targetName.text = target.Level > 0 ? $"{target.Name}  Lv.{target.Level}" : target.Name;
                    _targetName.color = ColText;
                    SetAnchors(_targetName.rectTransform, 0.06f, 0.48f, 0.94f, 0.92f);
                    SetBarFill(_targetHpFill, Mathf.Clamp01((float)target.Hp / Mathf.Max(1, target.MaxHp)));
                }
            }
            else
            {
                _targetBar.SetActive(false);
            }

            if (_invModal != null && _invModal.activeSelf)
                RefreshInvModal();
        }

        private void ToggleChatDrawer()
        {
            if (_chatDrawer == null) return;
            _chatDrawer.SetActive(!_chatDrawer.activeSelf);
            if (_chatDrawer.activeSelf) RefreshChatViews();
        }

        private void HandleChatRecv(ChatRecvDto dto)
        {
            if (dto == null) return;
            string line = $"[{dto.ch}] {dto.from}: {dto.text}";
            if (string.Equals(dto.ch, "system", StringComparison.OrdinalIgnoreCase))
            {
                _chatSystemHistory.Add(line);
                if (_chatSystemHistory.Count > 30) _chatSystemHistory.RemoveAt(0);
            }
            _chatHistory.Add(line);
            if (_chatHistory.Count > 30) _chatHistory.RemoveAt(0);
            RefreshChatViews();
        }

        private void HandleChatPm(ChatPmDto dto)
        {
            if (dto == null) return;
            string prefix = dto.kind == "out" ? $"To {dto.peer}" : $"From {dto.peer}";
            string line = $"[PM] {prefix}: {dto.text}";
            _chatWhisperHistory.Add(line);
            if (_chatWhisperHistory.Count > 30) _chatWhisperHistory.RemoveAt(0);
            _chatHistory.Add(line);
            if (_chatHistory.Count > 30) _chatHistory.RemoveAt(0);
            RefreshChatViews();
        }

        private void RefreshChatViews()
        {
            if (_chatMiniLog != null)
            {
                int start = Mathf.Max(0, _chatHistory.Count - 3);
                _chatMiniLog.text = string.Join("\n", _chatHistory.GetRange(start, _chatHistory.Count - start));
            }
            if (_chatDrawerLog != null)
            {
                var src = _chatActiveTab == "whisper" ? _chatWhisperHistory
                    : _chatActiveTab == "system" ? _chatSystemHistory
                    : _chatHistory;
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
            {
                _ws.SendWhisper(_whisperToInput.text.Trim(), txt);
            }
            else
            {
                _ws.SendChat(_chatChannel, txt);
            }
            _chatInput.text = string.Empty;
        }

        private void ToggleInvModal()
        {
            if (_invModal == null) return;
            _invModal.SetActive(!_invModal.activeSelf);
            if (_invModal.activeSelf) RefreshInvModal();
        }

        private void RefreshInvModal()
        {
            if (_invStatsText != null)
            {
                _invStatsText.text =
                    $"{_world.SelfName}  Lv.{_world.SelfLevel}\n" +
                    $"HP: {_world.SelfHp}/{_world.SelfMaxHp}   MP: {_world.SelfMp}/{_world.SelfMaxMp}\n" +
                    $"STR: {_world.SelfStr}   INT: {_world.SelfInt}   SP: {_world.SelfSp}\n" +
                    $"Gold: {_world.SelfGold:N0}";
            }

            foreach (var go in _invDynamicItems) Destroy(go);
            _invDynamicItems.Clear();

            // 15 fixed equipment slots (3x5 normalized grid)
            var eq = _world.EquippedSlots;
            (string label, InvItemDto item)[] slots =
            {
                ("WPN", eq?.weapon), ("SHD", eq?.shield), ("HEAD", eq?.head),
                ("SHLD", eq?.shoulder), ("CHST", eq?.chest), ("GLOV", eq?.gloves),
                ("PANT", eq?.pants), ("BOOT", eq?.boots), ("EAR", eq?.earring),
                ("NECK", eq?.necklace), ("RINGL", eq?.ringL), ("RINGR", eq?.ringR),
                ("AVDR", eq?.avatarDress), ("AVHT", eq?.avatarHat), ("AVAT", eq?.avatarAttach)
            };

            for (int i = 0; i < slots.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float x0 = 0.03f + col * 0.32f;
                float y1 = 0.96f - row * 0.188f;
                var cell = CreateNormBox($"Eq_{slots[i].label}", _invEquipArea, x0, y1 - 0.165f, x0 + 0.29f, y1, ColPanel);
                AddOutline(cell, slots[i].item != null && !string.IsNullOrEmpty(slots[i].item.itemId) ? ColGold : ColGoldDim, 1f);
                CreateNormText(cell.transform, slots[i].label, 0.06f, 0.05f, 0.94f, 0.38f, 9, ColMuted, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 11);
                if (slots[i].item != null && !string.IsNullOrEmpty(slots[i].item.itemId))
                {
                    var icoGo = CreateNormBox("Icon", cell.transform, 0.16f, 0.36f, 0.84f, 0.94f, Color.clear);
                    var icoImg = icoGo.GetComponent<Image>();
                    icoImg.preserveAspect = true;
                    icoImg.raycastTarget = false;
                    ApplyIconAsync(icoImg, $"icons/sro_item_{slots[i].item.itemId}.png", null);
                }
                _invDynamicItems.Add(cell);
            }

            // 32-slot bag grid (8x4 normalized)
            var bag = _world.InventoryBag;
            int maxSlots = bag != null ? Mathf.Min(32, bag.Length) : 32;
            for (int i = 0; i < maxSlots; i++)
            {
                int col = i % 8;
                int row = i / 8;
                float x0 = 0.02f + col * 0.121f;
                float y1 = 0.96f - row * 0.23f;
                var item = (bag != null && i < bag.Length) ? bag[i] : null;
                var cell = CreateNormBox($"Bag_{i}", _invBagArea, x0, y1 - 0.20f, x0 + 0.11f, y1, ColPanel);
                AddOutline(cell, item != null && !string.IsNullOrEmpty(item.itemId) ? ColGold : ColGoldDim, 0.8f);
                int capturedSlot = i;
                var btn = cell.AddComponent<Button>();
                btn.onClick.AddListener(() =>
                {
                    if (item != null && !string.IsNullOrEmpty(item.itemId))
                    {
                        _world.UseBagSlot(capturedSlot);
                        ShowToast($"Using {item.itemId}");
                    }
                });
                if (item != null && !string.IsNullOrEmpty(item.itemId))
                {
                    var icoGo = CreateNormBox("Icon", cell.transform, 0.10f, 0.16f, 0.90f, 0.90f, Color.clear);
                    var icoImg = icoGo.GetComponent<Image>();
                    icoImg.preserveAspect = true;
                    icoImg.raycastTarget = false;
                    ApplyIconAsync(icoImg, $"icons/sro_item_{item.itemId}.png", null);
                    if (item.qty > 1)
                        CreateNormText(cell.transform, item.qty.ToString(), 0.05f, 0.02f, 0.95f, 0.34f, 10, ColGold, TextAnchor.LowerRight, FontStyle.Bold, 7, 12);
                }
                _invDynamicItems.Add(cell);
            }
        }

        private void UpdateMinimapDots()
        {
            if (_minimapArea == null || _world == null || !_world.InWorld) return;
            Vector3 self = _world.SelfPosition;
            float yawRad = (_controls != null ? _controls.Yaw : 0f) * Mathf.Deg2Rad;
            float cos = Mathf.Cos(yawRad);
            float sin = Mathf.Sin(yawRad);

            int used = 0;
            foreach (var kv in _world.Entities)
            {
                if (used >= _minimapDots.Count) break;
                var e = kv.Value;
                if (e == null || e.Dead || e.Id == _world.SelfEntityId) continue;
                float dx = e.Position.x - self.x;
                float dz = e.Position.z - self.z;
                if (dx * dx + dz * dz > MinimapRangeMeters * MinimapRangeMeters) continue;

                // Rotate relative to camera yaw so forward is UP on radar
                float rx = (dx * cos - dz * sin) / MinimapRangeMeters;
                float ry = (dx * sin + dz * cos) / MinimapRangeMeters;
                float u = 0.5f + rx * 0.42f;
                float v = 0.5f + ry * 0.42f;

                var dot = _minimapDots[used++];
                dot.color = e.Kind == "npc" ? new Color(0.25f, 0.90f, 0.45f)
                    : e.Kind == "player" ? new Color(0.32f, 0.62f, 1f)
                    : new Color(0.95f, 0.25f, 0.22f);
                SetAnchors(dot.rectTransform, u - 0.032f, v - 0.032f, u + 0.032f, v + 0.032f);
                dot.gameObject.SetActive(true);
            }

            for (int i = used; i < _minimapDots.Count; i++)
                _minimapDots[i].gameObject.SetActive(false);
        }

        private void SpawnFloatingDamage(Vector3 worldPos, string text, Color color)
        {
            for (int i = 0; i < _floatingDmgs.Count; i++)
            {
                var f = _floatingDmgs[i];
                if (f.Active) continue;
                f.Active = true;
                f.Age = 0f;
                f.Duration = 1.1f;
                f.WorldPos = worldPos;
                f.BaseColor = color;
                f.Label.text = text;
                f.Label.color = color;
                f.Label.gameObject.SetActive(true);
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
                if (sp.z <= 0.1f) continue;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_worldUiLayer, sp, null, out Vector2 lp))
                    continue;

                var np = _nameplates[npUsed++];
                np.Rt.anchoredPosition = lp;
                np.Label.text = e.Name;
                np.Label.color = e.Kind == "npc" ? new Color(0.55f, 0.98f, 0.72f)
                    : e.Kind == "player" ? new Color(0.65f, 0.85f, 1f)
                    : new Color(1f, 0.86f, 0.72f);
                bool showHp = e.Kind == "monster" && e.MaxHp > 0;
                np.HpBg.SetActive(showHp);
                if (showHp)
                    SetBarFill(np.HpFill, Mathf.Clamp01((float)e.Hp / Mathf.Max(1, e.MaxHp)));
                np.Root.SetActive(true);
            }
            for (int i = npUsed; i < _nameplates.Count; i++)
                _nameplates[i].Root.SetActive(false);

            for (int i = 0; i < _floatingDmgs.Count; i++)
            {
                var f = _floatingDmgs[i];
                if (!f.Active) continue;
                f.Age += dt;
                if (f.Age >= f.Duration)
                {
                    f.Active = false;
                    f.Label.gameObject.SetActive(false);
                    continue;
                }
                Vector3 wp = f.WorldPos + Vector3.up * (f.Age * 2.0f);
                Vector3 sp = cam.WorldToScreenPoint(wp);
                if (sp.z > 0.1f && RectTransformUtility.ScreenPointToLocalPointInRectangle(_worldUiLayer, sp, null, out Vector2 lp))
                {
                    f.Rt.anchoredPosition = lp;
                    var col = f.BaseColor;
                    col.a = Mathf.Clamp01(1f - (f.Age / f.Duration));
                    f.Label.color = col;
                    f.Label.gameObject.SetActive(true);
                }
                else
                {
                    f.Label.gameObject.SetActive(false);
                }
            }
        }

        private async void ApplyIconAsync(Image img, string relAssetPath, Text fallbackLabel)
        {
            if (_cache == null || img == null || string.IsNullOrEmpty(relAssetPath)) return;
            var sprite = await _cache.LoadSpriteAsync(relAssetPath);
            if (sprite == null || img == null) return;
            img.sprite = sprite;
            img.color = Color.white;
            if (fallbackLabel != null) fallbackLabel.gameObject.SetActive(false);
        }

        private Button CreateCircularIconButton(Transform parent, string name, string label,
            float minX, float minY, float maxX, float maxY,
            Color bg, Color ringColor, Color fg, int fontSize, string iconRelPath, Action onClick, out Image iconImg)
        {
            var zone = CreateNormBox(name + "_Zone", parent, minX, minY, maxX, maxY, Color.clear);
            zone.GetComponent<Image>().raycastTarget = false;

            var go = CreateNormBox(name, zone.transform, 0f, 0f, 1f, 1f, bg);
            var img = go.GetComponent<Image>();
            img.sprite = _circleSprite;
            var aspect = go.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;

            var ring = CreateNormBox("Ring", go.transform, 0f, 0f, 1f, 1f, ringColor);
            var ringImg = ring.GetComponent<Image>();
            ringImg.sprite = _ringSprite;
            ringImg.raycastTarget = false;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null)
                btn.onClick.AddListener(() => onClick());

            Text lbl = CreateNormText(go.transform, label, 0.14f, 0.16f, 0.86f, 0.84f,
                fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold, 7, fontSize + 4);

            iconImg = null;
            if (!string.IsNullOrEmpty(iconRelPath))
            {
                var icoGo = CreateNormBox("Icon", go.transform, 0.18f, 0.18f, 0.82f, 0.82f, Color.clear);
                iconImg = icoGo.GetComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                ApplyIconAsync(iconImg, iconRelPath, lbl);
            }
            return btn;
        }

        private void RefreshHudCoords()
        {
            Vector3 p = _world.SelfPosition;
            var vsro = ProtocolConfig.GameToVsro(p.x, p.z);
            _hudCoords.text = $"X:{p.x:F0} Z:{p.z:F0}\nY:{p.y:F0} R:{vsro.regionX},{vsro.regionZ}";
            _hudConn.text = _ws.IsConnected ? "● Online" : "○ Offline";
        }

        private void SetCharStatus(string text)
        {
            if (_charStatusText != null) _charStatusText.text = text;
        }

        private void ShowToast(string text)
        {
            if (_toastText == null) return;
            _toastText.text = text;
            _toastTimer = 2.6f;
        }

        #endregion

        #region Normalized Anchor UI Helpers

        private static Font LoadSafeFont()
        {
            try
            {
                var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                    ?? Font.CreateDynamicFontFromOSFont("Roboto", 24);
                if (f != null) return f;
            }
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
            SetAnchors(go.GetComponent<RectTransform>(), minX, minY, maxX, maxY);
            return go;
        }

        private Text CreateNormText(Transform parent, string content, float minX, float minY, float maxX, float maxY,
            int fontSize, Color color, TextAnchor align, FontStyle style = FontStyle.Normal,
            int minFont = 10, int maxFont = 26)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = _font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = align;
            txt.fontStyle = style;
            txt.raycastTarget = false;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = minFont;
            txt.resizeTextMaxSize = maxFont;
            SetAnchors(txt.rectTransform, minX, minY, maxX, maxY);
            return txt;
        }

        private InputField CreateNormInputField(Transform parent, string placeholder, bool password,
            float minX, float minY, float maxX, float maxY)
        {
            var go = CreateNormBox("Input_" + placeholder, parent, minX, minY, maxX, maxY, ColInput);
            AddOutline(go, ColGoldDim, 1f);

            var input = go.AddComponent<InputField>();
            var text = CreateNormText(go.transform, string.Empty, 0.04f, 0.08f, 0.96f, 0.92f,
                18, ColText, TextAnchor.MiddleLeft, FontStyle.Normal, 14, 24);
            var ph = CreateNormText(go.transform, placeholder, 0.04f, 0.08f, 0.96f, 0.92f,
                18, ColMuted, TextAnchor.MiddleLeft, FontStyle.Normal, 14, 24);

            input.textComponent = text;
            input.placeholder = ph;
            input.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            return input;
        }

        private Toggle CreateNormToggle(Transform parent, string label, bool initial,
            float minX, float minY, float maxX, float maxY)
        {
            var go = new GameObject("Toggle_" + label);
            go.transform.SetParent(parent, false);
            SetAnchors(go.AddComponent<RectTransform>(), minX, minY, maxX, maxY);

            var toggle = go.AddComponent<Toggle>();
            toggle.isOn = initial;

            var box = CreateNormBox("Box", go.transform, 0f, 0.14f, 0.12f, 0.86f, ColInput);
            box.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            var boxAspect = box.AddComponent<AspectRatioFitter>();
            boxAspect.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            boxAspect.aspectRatio = 1f;
            AddOutline(box, ColGoldDim, 1f);

            var check = CreateNormBox("Check", box.transform, 0.22f, 0.22f, 0.78f, 0.78f, ColGold);
            var checkImg = check.GetComponent<Image>();
            checkImg.raycastTarget = false;

            CreateNormText(go.transform, label, 0.16f, 0f, 1f, 1f,
                14, ColMuted, TextAnchor.MiddleLeft, FontStyle.Normal, 10, 18);

            toggle.targetGraphic = box.GetComponent<Image>();
            toggle.graphic = checkImg;
            return toggle;
        }

        private Button CreateNormButton(Transform parent, string label, float minX, float minY, float maxX, float maxY,
            Color bg, Color fg, out Text textComp)
        {
            var go = CreateNormBox("Btn_" + label, parent, minX, minY, maxX, maxY, bg);
            if (bg.a > 0.05f) AddOutline(go, ColGoldDim, 1f);

            var btn = go.AddComponent<Button>();
            textComp = CreateNormText(go.transform, label, 0.05f, 0.08f, 0.95f, 0.92f,
                16, fg, TextAnchor.MiddleCenter, FontStyle.Bold, 11, 24);
            return btn;
        }

        private (Image fill, Text label) CreateNormBar(Transform parent, Color fillColor, string text,
            float minX, float minY, float maxX, float maxY)
        {
            var bg = CreateNormBox("Bar", parent, minX, minY, maxX, maxY, ColBarBg);
            var bgImg = bg.GetComponent<Image>();
            if (bgImg != null) bgImg.raycastTarget = false;

            var fillGo = CreateNormBox("Fill", bg.transform, 0.01f, 0.08f, 0.99f, 0.92f, fillColor);
            var fillImg = fillGo.GetComponent<Image>();
            fillImg.raycastTarget = false;

            Text lbl = null;
            if (!string.IsNullOrEmpty(text))
            {
                lbl = CreateNormText(bg.transform, text, 0.02f, 0f, 0.98f, 1f,
                    12, ColText, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 16);
            }
            return (fillImg, lbl);
        }

        private static void SetBarFill(Image fillImg, float pct)
        {
            if (fillImg == null) return;
            var rt = fillImg.rectTransform;
            rt.anchorMin = new Vector2(0.01f, 0.08f);
            rt.anchorMax = new Vector2(Mathf.Lerp(0.01f, 0.99f, Mathf.Clamp01(pct)), 0.92f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private Button CreateCircularButton(Transform parent, string name, string label,
            float minX, float minY, float maxX, float maxY,
            Color bg, Color ringColor, Color fg, int fontSize, Action onClick)
        {
            var zone = CreateNormBox(name + "_Zone", parent, minX, minY, maxX, maxY, Color.clear);
            var zoneImg = zone.GetComponent<Image>();
            if (zoneImg != null) zoneImg.raycastTarget = false;

            var go = CreateNormBox(name, zone.transform, 0f, 0f, 1f, 1f, bg);
            var img = go.GetComponent<Image>();
            img.sprite = _circleSprite;
            var aspect = go.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;

            var ring = CreateNormBox("Ring", go.transform, 0f, 0f, 1f, 1f, ringColor);
            var ringImg = ring.GetComponent<Image>();
            ringImg.sprite = _ringSprite;
            ringImg.raycastTarget = false;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null)
                btn.onClick.AddListener(() => onClick());

            CreateNormText(go.transform, label, 0.14f, 0.16f, 0.86f, 0.84f,
                fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold, 8, fontSize + 4);
            return btn;
        }

        private static Sprite CreateCircleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float r = (size - 2) * 0.5f;
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    float a = Mathf.Clamp01((r - d) + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateRingSprite(int size, float thicknessFraction)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float outer = (size - 2) * 0.5f;
            float inner = outer * (1f - Mathf.Clamp(thicknessFraction, 0.02f, 0.45f));
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    float aOuter = Mathf.Clamp01((outer - d) + 0.5f);
                    float aInner = Mathf.Clamp01((d - inner) + 0.5f);
                    float a = aOuter * aInner;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static void AddOutline(GameObject go, Color color, float thickness)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(thickness, -thickness);
        }

        #endregion
    }
}
