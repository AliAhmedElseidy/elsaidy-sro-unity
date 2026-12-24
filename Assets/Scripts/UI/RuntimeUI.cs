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

        private Font _font;
        private Canvas _canvas;
        private RectTransform _safeRoot;
        private GameObject _backdrop;

        // Panels
        private GameObject _loginPanel;
        private GameObject _charPanel;
        private GameObject _hudPanel;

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
        private readonly List<GameObject> _charRows = new List<GameObject>();

        // HUD widgets
        private Text _hudNameLv;
        private Text _hudZone;
        private Image _hudHpFill;
        private Text _hudHpText;
        private Image _hudMpFill;
        private Text _hudMpText;
        private Text _hudCoords;
        private Text _hudConn;
        private GameObject _targetBar;
        private Text _targetName;
        private Image _targetHpFill;
        private Text _toastText;
        private float _toastTimer;

        // Loading overlay widgets
        private GameObject _loadingOverlay;
        private Image _loadingFill;
        private Text _loadingText;

        // Error overlay widgets (hidden unless Error/Exception occurs)
        private GameObject _errorOverlay;
        private Text _errorOverlayText;
        private string _pendingErrorMsg;

        private float _coordRefreshTimer;

        public void Initialize(SroApiClient api, SroWsClient ws, WorldManager world, TouchControls controls, JanganWorldLoader janganLoader = null)
        {
            _api = api;
            _ws = ws;
            _world = world;
            _controls = controls;
            _janganLoader = janganLoader;

            _font = LoadSafeFont();
            BuildCanvasAndSafeArea();
            BuildLoginPanel();
            BuildCharSelectPanel();
            BuildHudPanel();
            BuildLoadingOverlay();
            BuildErrorOverlay();

            Application.logMessageReceived += HandleLogMessage;

            if (_world != null)
            {
                _world.OnWorldStateChanged += RefreshHud;
                _world.OnStatusMessage += ShowToast;
            }
            if (_janganLoader != null)
                _janganLoader.OnLoadingProgress += HandleLoadingProgress;
            if (_ws != null)
            {
                _ws.OnAuthOk += _ => ShowToast("Authenticated — loading zone...");
                _ws.OnZoneInit += _ => ShowScreen(ScreenMode.Hud);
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

            if (_hudPanel != null && _hudPanel.activeSelf)
            {
                _coordRefreshTimer += Time.unscaledDeltaTime;
                if (_coordRefreshTimer >= 0.12f)
                {
                    _coordRefreshTimer = 0f;
                    RefreshHudCoords();
                }
            }
        }

        private enum ScreenMode { Login, CharSelect, Hud }

        private void ShowScreen(ScreenMode mode)
        {
            if (_backdrop != null)
                _backdrop.SetActive(mode != ScreenMode.Hud);
            _loginPanel.SetActive(mode == ScreenMode.Login);
            _charPanel.SetActive(mode == ScreenMode.CharSelect);
            _hudPanel.SetActive(mode == ScreenMode.Hud);

            if (mode == ScreenMode.Login)
                UpdateResumeButtonVisibility();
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

            // Full-screen background underlay outside cutouts during Login/CharSelect (hidden in HUD!)
            _backdrop = new GameObject("Backdrop");
            _backdrop.transform.SetParent(go.transform, false);
            var bgImg = _backdrop.AddComponent<Image>();
            bgImg.color = ColBg;
            bgImg.raycastTarget = false;
            SetAnchors(_backdrop.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f);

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

            _serverStatusText = CreateNormText(card.transform, "https://hag.elsaidy.org", 0.06f, 0.76f, 0.94f, 0.84f,
                14, ColMuted, TextAnchor.MiddleCenter, FontStyle.Normal, 10, 20);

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

        private void BuildCharSelectPanel()
        {
            _charPanel = CreateNormBox("CharSelectPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);

            // Character Select Card: anchorMin = (0.20, 0.10), anchorMax = (0.80, 0.90)
            var card = CreateNormBox("Card", _charPanel.transform, 0.20f, 0.10f, 0.80f, 0.90f, ColPanel);
            AddOutline(card, ColGold, 1.5f);

            CreateNormText(card.transform, "SELECT CHARACTER", 0.05f, 0.86f, 0.95f, 0.96f,
                24, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold, 14, 34);

            var listBox = CreateNormBox("ListBox", card.transform, 0.05f, 0.22f, 0.95f, 0.84f, ColInput);
            _charListBox = listBox.GetComponent<RectTransform>();

            var enterBtn = CreateNormButton(card.transform, "ENTER WORLD", 0.05f, 0.06f, 0.46f, 0.18f,
                ColGold, new Color(0.08f, 0.09f, 0.11f), out _);
            enterBtn.onClick.AddListener(OnEnterWorldClicked);

            var refreshBtn = CreateNormButton(card.transform, "REFRESH", 0.49f, 0.06f, 0.72f, 0.18f,
                ColInput, ColText, out _);
            refreshBtn.onClick.AddListener(LoadCharacters);

            var logoutBtn = CreateNormButton(card.transform, "LOGOUT", 0.75f, 0.06f, 0.95f, 0.18f,
                new Color(0.28f, 0.14f, 0.16f), ColText, out _);
            logoutBtn.onClick.AddListener(OnLogoutClicked);

            _charStatusText = CreateNormText(card.transform, string.Empty, 0.05f, 0.01f, 0.95f, 0.055f,
                13, ColMuted, TextAnchor.MiddleCenter, FontStyle.Normal, 9, 16);
        }

        private void BuildHudPanel()
        {
            _hudPanel = CreateNormBox("HudPanel", _safeRoot, 0f, 0f, 1f, 1f, Color.clear);
            var bgImg = _hudPanel.GetComponent<Image>();
            if (bgImg != null) bgImg.raycastTarget = false;

            // TOP-LEFT: Player Name/Lv + HP/MP bars + Zone
            var topLeft = CreateNormBox("TopLeft", _hudPanel.transform, 0.015f, 0.80f, 0.255f, 0.98f, ColPanel);
            AddOutline(topLeft, ColGoldDim, 1.2f);
            _hudNameLv = CreateNormText(topLeft.transform, "Player  Lv.1", 0.05f, 0.72f, 0.95f, 0.95f,
                16, ColGold, TextAnchor.MiddleLeft, FontStyle.Bold, 10, 22);
            (_hudHpFill, _hudHpText) = CreateNormBar(topLeft.transform, ColHp, "HP 0/0", 0.05f, 0.46f, 0.95f, 0.69f);
            (_hudMpFill, _hudMpText) = CreateNormBar(topLeft.transform, ColMp, "MP 0/0", 0.05f, 0.22f, 0.95f, 0.43f);
            _hudZone = CreateNormText(topLeft.transform, "Zone", 0.05f, 0.03f, 0.95f, 0.20f,
                12, ColMuted, TextAnchor.MiddleLeft, FontStyle.Normal, 9, 16);

            // TOP-CENTER: Selected Target bar
            _targetBar = CreateNormBox("TargetBar", _hudPanel.transform, 0.36f, 0.88f, 0.64f, 0.98f, ColPanel);
            AddOutline(_targetBar, ColGold, 1.2f);
            _targetName = CreateNormText(_targetBar.transform, "Target", 0.05f, 0.48f, 0.95f, 0.92f,
                14, ColText, TextAnchor.MiddleCenter, FontStyle.Bold, 10, 20);
            (_targetHpFill, _) = CreateNormBar(_targetBar.transform, ColHp, string.Empty, 0.05f, 0.12f, 0.95f, 0.42f);
            _targetBar.SetActive(false);

            // TOP-RIGHT: Coordinates + Connection dot
            var topRight = CreateNormBox("TopRight", _hudPanel.transform, 0.775f, 0.855f, 0.985f, 0.98f, ColPanel);
            AddOutline(topRight, ColGoldDim, 1.2f);
            _hudConn = CreateNormText(topRight.transform, "● Online", 0.05f, 0.64f, 0.95f, 0.94f,
                12, ColGold, TextAnchor.MiddleRight, FontStyle.Normal, 9, 16);
            _hudCoords = CreateNormText(topRight.transform, "X: 0  Z: 0", 0.05f, 0.06f, 0.95f, 0.62f,
                13, ColText, TextAnchor.MiddleRight, FontStyle.Normal, 9, 18);

            // BOTTOM-LEFT: Aspect-locked Virtual Joystick
            var joyZone = CreateNormBox("JoystickZone", _hudPanel.transform, 0.02f, 0.03f, 0.18f, 0.31f, Color.clear);
            var joyZoneImg = joyZone.GetComponent<Image>();
            if (joyZoneImg != null) joyZoneImg.raycastTarget = false;

            var joyBg = CreateNormBox("Joystick", joyZone.transform, 0f, 0f, 1f, 1f, new Color(0.10f, 0.13f, 0.18f, 0.62f));
            joyBg.GetComponent<RectTransform>().pivot = new Vector2(0f, 0f);
            var joyAspect = joyBg.AddComponent<AspectRatioFitter>();
            joyAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            joyAspect.aspectRatio = 1f;
            AddOutline(joyBg, ColGold, 2f);

            var handleGo = CreateNormBox("Handle", joyBg.transform, 0.30f, 0.30f, 0.70f, 0.70f, ColGold);
            var handleImg = handleGo.GetComponent<Image>();
            if (handleImg != null) handleImg.raycastTarget = false;

            var joyHandler = joyBg.AddComponent<JoystickPointerHandler>();
            joyHandler.Background = joyBg.GetComponent<RectTransform>();
            joyHandler.Handle = handleGo.GetComponent<RectTransform>();
            joyHandler.MaxRadiusFraction = 0.36f;
            joyHandler.OnInputChanged = (vec, active) => _controls.SetJoystickInput(vec, active);

            // BOTTOM-RIGHT: Aspect-locked Attack Button
            var atkZone = CreateNormBox("AttackZone", _hudPanel.transform, 0.84f, 0.04f, 0.98f, 0.28f, Color.clear);
            var atkZoneImg = atkZone.GetComponent<Image>();
            if (atkZoneImg != null) atkZoneImg.raycastTarget = false;

            var atkGo = CreateNormBox("AttackButton", atkZone.transform, 0f, 0f, 1f, 1f, ColGold);
            atkGo.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);
            var atkAspect = atkGo.AddComponent<AspectRatioFitter>();
            atkAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            atkAspect.aspectRatio = 1f;
            AddOutline(atkGo, new Color(0.95f, 0.88f, 0.68f, 0.9f), 2f);
            var atkBtn = atkGo.AddComponent<Button>();
            atkBtn.onClick.AddListener(() => _world.AttackCurrentOrNearest());
            CreateNormText(atkGo.transform, "ATTACK", 0.08f, 0.15f, 0.92f, 0.85f,
                18, new Color(0.08f, 0.09f, 0.11f), TextAnchor.MiddleCenter, FontStyle.Bold, 12, 26);

            // BOTTOM-CENTER: Toast feedback
            var toastGo = CreateNormBox("Toast", _hudPanel.transform, 0.26f, 0.02f, 0.74f, 0.08f, Color.clear);
            var toastBg = toastGo.GetComponent<Image>();
            if (toastBg != null) toastBg.raycastTarget = false;
            _toastText = CreateNormText(toastGo.transform, string.Empty, 0f, 0f, 1f, 1f,
                15, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold, 10, 22);
        }

        private void BuildLoadingOverlay()
        {
            _loadingOverlay = CreateNormBox("LoadingOverlay", _safeRoot, 0.30f, 0.10f, 0.70f, 0.19f, ColPanel);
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
                ShowScreen(ScreenMode.CharSelect);
                LoadCharacters();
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
                ShowScreen(ScreenMode.CharSelect);
                LoadCharacters();
            });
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
                    btn.onClick.AddListener(() =>
                    {
                        _selectedCharId = capturedId;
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

            float hpPct = Mathf.Clamp01((float)_world.SelfHp / Mathf.Max(1, _world.SelfMaxHp));
            float mpPct = Mathf.Clamp01((float)_world.SelfMp / Mathf.Max(1, _world.SelfMaxMp));
            SetBarFill(_hudHpFill, hpPct);
            _hudHpText.text = $"HP {_world.SelfHp}/{_world.SelfMaxHp}";
            SetBarFill(_hudMpFill, mpPct);
            _hudMpText.text = $"MP {_world.SelfMp}/{_world.SelfMaxMp}";

            var target = _world.SelectedTarget;
            if (target != null && !target.Dead)
            {
                _targetBar.SetActive(true);
                _targetName.text = $"{target.Name}  Lv.{target.Level}";
                SetBarFill(_targetHpFill, Mathf.Clamp01((float)target.Hp / Mathf.Max(1, target.MaxHp)));
            }
            else
            {
                _targetBar.SetActive(false);
            }
        }

        private void RefreshHudCoords()
        {
            Vector3 p = _world.SelfPosition;
            var vsro = ProtocolConfig.GameToVsro(p.x, p.z);
            _hudCoords.text = $"X:{p.x:F1}  Z:{p.z:F1}  Y:{p.y:F1}\nR:{vsro.regionX},{vsro.regionZ}";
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

        private static void AddOutline(GameObject go, Color color, float thickness)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(thickness, -thickness);
        }

        #endregion
    }
}
