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
    public class JoystickPointerHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform Background;
        public RectTransform Handle;
        public float MaxRadius = 64f;
        public Action<Vector2, bool> OnInputChanged;

        private Vector2 _centerLocal;

        public void OnPointerDown(PointerEventData eventData)
        {
            UpdateHandle(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            UpdateHandle(eventData);
        }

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

            _centerLocal = Vector2.zero;
            Vector2 delta = localPoint - _centerLocal;
            Vector2 clamped = Vector2.ClampMagnitude(delta, MaxRadius);
            Handle.anchoredPosition = clamped;
            Vector2 normalized = MaxRadius > 0.01f ? clamped / MaxRadius : Vector2.zero;
            OnInputChanged?.Invoke(normalized, true);
        }
    }

    /// <summary>
    /// Programmatic dark-slate + antique gold (#b89858) uGUI:
    /// Login, Character Select, and minimal in-game HUD.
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

        // Panels
        private GameObject _loginPanel;
        private GameObject _charPanel;
        private GameObject _hudPanel;

        // Login widgets
        private RectTransform _loginCardRt;
        private InputField _userInput;
        private InputField _passInput;
        private InputField _emailInput;
        private InputField _answerInput;
        private Toggle _rememberToggle;
        private GameObject _registerFields;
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
        private Transform _charListContent;
        private Text _charStatusText;
        private string _selectedCharId;
        private readonly List<GameObject> _charRows = new List<GameObject>();

        // Error overlay widgets (always hidden unless Error/Exception occurs)
        private GameObject _errorOverlay;
        private Text _errorOverlayText;
        private string _pendingErrorMsg;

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

        private float _coordRefreshTimer;

        public void Initialize(SroApiClient api, SroWsClient ws, WorldManager world, TouchControls controls, JanganWorldLoader janganLoader = null)
        {
            _api = api;
            _ws = ws;
            _world = world;
            _controls = controls;
            _janganLoader = janganLoader;

            _font = LoadSafeFont();
            BuildCanvas();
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
            _loginPanel.SetActive(mode == ScreenMode.Login);
            _charPanel.SetActive(mode == ScreenMode.CharSelect);
            _hudPanel.SetActive(mode == ScreenMode.Hud);

            if (mode == ScreenMode.Login && _resumeBtn != null)
                _resumeBtn.gameObject.SetActive(_api.HasSavedSession);
            if (mode == ScreenMode.Hud)
                RefreshHud();
        }

        private void CheckServerStatus()
        {
            _serverStatusText.text = "Checking server...";
            _api.GetServerStatus((ok, res, err) =>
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

        #region UI Builders

        private void BuildCanvas()
        {
            var go = new GameObject("ElsaidyCanvas");
            go.transform.SetParent(transform, false);

            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 1f;

            go.AddComponent<GraphicRaycaster>();
        }

        private void BuildLoginPanel()
        {
            _loginPanel = CreateFullRect("LoginPanel", _canvas.transform, ColBg);

            // Simple, proven centered RectTransform card (NO ScrollRect/Mask/ContentSizeFitter)
            var card = CreatePanel("Card", _loginPanel.transform, new Vector2(460f, 390f), ColPanel);
            _loginCardRt = card.GetComponent<RectTransform>();
            AddOutline(card, ColGold, 1.5f);

            var layout = card.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 18, 16);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;

            var title = CreateText(card.transform, "ELSAIDY", 28, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetHeight(title.gameObject, 36f);

            _serverStatusText = CreateText(card.transform, "https://hag.elsaidy.org", 13, ColMuted, TextAnchor.MiddleCenter);
            SetHeight(_serverStatusText.gameObject, 20f);

            _userInput = CreateInputField(card.transform, "User ID", false);
            SetHeight(_userInput.gameObject, 44f);
            _passInput = CreateInputField(card.transform, "Password", true);
            SetHeight(_passInput.gameObject, 44f);

            _registerFields = new GameObject("RegisterFields");
            _registerFields.transform.SetParent(card.transform, false);
            var regLayout = _registerFields.AddComponent<VerticalLayoutGroup>();
            regLayout.spacing = 8f;
            regLayout.childControlWidth = true;
            regLayout.childControlHeight = false;
            regLayout.childForceExpandWidth = true;
            SetHeight(_registerFields, 96f);
            _emailInput = CreateInputField(_registerFields.transform, "Email", false);
            SetHeight(_emailInput.gameObject, 44f);
            _answerInput = CreateInputField(_registerFields.transform, "Security Answer", false);
            SetHeight(_answerInput.gameObject, 44f);
            _registerFields.SetActive(false);

            _rememberToggle = CreateToggle(card.transform, "Remember me", true);
            SetHeight(_rememberToggle.gameObject, 28f);

            // Side-by-side Login + Register buttons
            var btnRow = new GameObject("AuthButtons");
            btnRow.transform.SetParent(card.transform, false);
            var rowLayout = btnRow.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 10f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            SetHeight(btnRow, 46f);

            _submitBtn = CreateButton(btnRow.transform, "LOGIN", ColGold, new Color(0.08f, 0.09f, 0.11f), 46f, out _submitText);
            _submitBtn.onClick.AddListener(OnSubmitAuthClicked);

            _modeToggleBtn = CreateButton(btnRow.transform, "REGISTER", ColInput, ColGold, 46f, out _modeToggleText);
            _modeToggleBtn.onClick.AddListener(ToggleAuthMode);

            _resumeBtn = CreateButton(card.transform, "RESUME SAVED SESSION", ColInput, ColGold, 34f, out _);
            _resumeBtn.onClick.AddListener(OnResumeSessionClicked);
            _resumeBtn.gameObject.SetActive(_api != null && _api.HasSavedSession);

            _loginStatusText = CreateText(card.transform, string.Empty, 12, new Color(0.95f, 0.72f, 0.42f), TextAnchor.MiddleCenter);
            SetHeight(_loginStatusText.gameObject, 24f);
        }

        private void BuildErrorOverlay()
        {
            _errorOverlay = CreateAnchoredBox("ErrorOverlay", _canvas.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(720f, 118f), new Color(0.18f, 0.07f, 0.08f, 0.96f));
            AddOutline(_errorOverlay, new Color(0.90f, 0.35f, 0.32f, 1f), 1.5f);

            var layout = _errorOverlay.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 8, 8);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;

            _errorOverlayText = CreateText(_errorOverlay.transform, string.Empty, 12, new Color(1f, 0.85f, 0.82f), TextAnchor.UpperLeft);
            _errorOverlayText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _errorOverlayText.verticalOverflow = VerticalWrapMode.Truncate;
            SetHeight(_errorOverlayText.gameObject, 66f);

            var dismissBtn = CreateButton(_errorOverlay.transform, "DISMISS", new Color(0.35f, 0.14f, 0.14f), ColText, 28f, out _);
            dismissBtn.onClick.AddListener(() => _errorOverlay.SetActive(false));

            _errorOverlay.SetActive(false);
        }

        private void BuildLoadingOverlay()
        {
            _loadingOverlay = CreateAnchoredBox("LoadingOverlay", _canvas.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 68f), new Vector2(380f, 52f), ColPanel);
            AddOutline(_loadingOverlay, ColGold, 1.2f);

            var layout = _loadingOverlay.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 7, 8);
            layout.spacing = 5f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;

            _loadingText = CreateText(_loadingOverlay.transform, "Loading Jangan...", 12, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetHeight(_loadingText.gameObject, 18f);

            (_loadingFill, _) = CreateBar(_loadingOverlay.transform, ColGold, string.Empty, 12f);
            SetBarFill(_loadingFill, 0f);
            _loadingOverlay.SetActive(false);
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

        private void BuildCharSelectPanel()
        {
            _charPanel = CreateFullRect("CharSelectPanel", _canvas.transform, ColBg);

            // Simple, proven centered RectTransform card (NO ScrollRect/Mask/ContentSizeFitter)
            var card = CreatePanel("Card", _charPanel.transform, new Vector2(520f, 400f), ColPanel);
            AddOutline(card, ColGold, 1.5f);

            var layout = card.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 18, 16);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;

            var title = CreateText(card.transform, "SELECT CHARACTER", 22, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetHeight(title.gameObject, 32f);

            var listBox = new GameObject("ListBox");
            listBox.transform.SetParent(card.transform, false);
            var listBg = listBox.AddComponent<Image>();
            listBg.color = ColInput;
            SetHeight(listBox, 226f);

            var cLayout = listBox.AddComponent<VerticalLayoutGroup>();
            cLayout.padding = new RectOffset(8, 8, 8, 8);
            cLayout.spacing = 6f;
            cLayout.childControlWidth = true;
            cLayout.childControlHeight = false;
            cLayout.childForceExpandWidth = true;
            _charListContent = listBox.transform;

            var rowBtns = new GameObject("Buttons");
            rowBtns.transform.SetParent(card.transform, false);
            var rLayout = rowBtns.AddComponent<HorizontalLayoutGroup>();
            rLayout.spacing = 10f;
            rLayout.childControlWidth = true;
            rLayout.childControlHeight = true;
            rLayout.childForceExpandWidth = true;
            SetHeight(rowBtns, 46f);

            var enterBtn = CreateButton(rowBtns.transform, "ENTER WORLD", ColGold, new Color(0.08f, 0.09f, 0.11f), 46f, out _);
            enterBtn.onClick.AddListener(OnEnterWorldClicked);

            var refreshBtn = CreateButton(rowBtns.transform, "REFRESH", ColInput, ColText, 46f, out _);
            refreshBtn.onClick.AddListener(LoadCharacters);

            var logoutBtn = CreateButton(rowBtns.transform, "LOGOUT", new Color(0.28f, 0.14f, 0.16f), ColText, 46f, out _);
            logoutBtn.onClick.AddListener(OnLogoutClicked);

            _charStatusText = CreateText(card.transform, string.Empty, 13, ColMuted, TextAnchor.MiddleCenter);
            SetHeight(_charStatusText.gameObject, 28f);
        }

        private void BuildHudPanel()
        {
            _hudPanel = CreateFullRect("HudPanel", _canvas.transform, Color.clear);
            // Allow world taps through HUD root
            var bgImg = _hudPanel.GetComponent<Image>();
            if (bgImg != null) bgImg.raycastTarget = false;

            // TOP-LEFT: Player Name/Lv + HP/MP bars
            var topLeft = CreateAnchoredBox("TopLeft", _hudPanel.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -18f), new Vector2(280f, 108f), ColPanel);
            AddOutline(topLeft, ColGoldDim, 1.2f);

            var tlLayout = topLeft.AddComponent<VerticalLayoutGroup>();
            tlLayout.padding = new RectOffset(12, 12, 8, 8);
            tlLayout.spacing = 6f;
            tlLayout.childControlWidth = true;
            tlLayout.childControlHeight = false;
            tlLayout.childForceExpandWidth = true;

            _hudNameLv = CreateText(topLeft.transform, "Player  Lv.1", 16, ColGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetHeight(_hudNameLv.gameObject, 22f);

            (_hudHpFill, _hudHpText) = CreateBar(topLeft.transform, ColHp, "HP 0/0", 20f);
            (_hudMpFill, _hudMpText) = CreateBar(topLeft.transform, ColMp, "MP 0/0", 18f);

            _hudZone = CreateText(topLeft.transform, "Zone", 12, ColMuted, TextAnchor.MiddleLeft);
            SetHeight(_hudZone.gameObject, 16f);

            // TOP-CENTER: Selected Target bar
            _targetBar = CreateAnchoredBox("TargetBar", _hudPanel.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -18f), new Vector2(250f, 54f), ColPanel);
            AddOutline(_targetBar, ColGold, 1.2f);
            var tLayout = _targetBar.AddComponent<VerticalLayoutGroup>();
            tLayout.padding = new RectOffset(10, 10, 6, 6);
            tLayout.spacing = 4f;
            tLayout.childControlWidth = true;
            tLayout.childControlHeight = false;
            tLayout.childForceExpandWidth = true;
            _targetName = CreateText(_targetBar.transform, "Target", 14, ColText, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetHeight(_targetName.gameObject, 18f);
            (_targetHpFill, _) = CreateBar(_targetBar.transform, ColHp, string.Empty, 14f);
            _targetBar.SetActive(false);

            // TOP-RIGHT: Coordinates + Connection dot
            var topRight = CreateAnchoredBox("TopRight", _hudPanel.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-18f, -18f), new Vector2(220f, 64f), ColPanel);
            AddOutline(topRight, ColGoldDim, 1.2f);
            var trLayout = topRight.AddComponent<VerticalLayoutGroup>();
            trLayout.padding = new RectOffset(10, 10, 7, 7);
            trLayout.spacing = 4f;
            trLayout.childControlWidth = true;
            trLayout.childControlHeight = false;
            trLayout.childForceExpandWidth = true;
            _hudConn = CreateText(topRight.transform, "● Live", 12, ColGold, TextAnchor.MiddleRight);
            SetHeight(_hudConn.gameObject, 18f);
            _hudCoords = CreateText(topRight.transform, "X: 0  Z: 0", 13, ColText, TextAnchor.MiddleRight);
            SetHeight(_hudCoords.gameObject, 22f);

            // BOTTOM-LEFT: Floating/Virtual Joystick
            var joyBg = CreateAnchoredBox("Joystick", _hudPanel.transform,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(128f, 128f), new Vector2(160f, 160f), new Color(0.10f, 0.13f, 0.18f, 0.62f));
            AddOutline(joyBg, ColGold, 2f);

            var handleGo = new GameObject("Handle");
            handleGo.transform.SetParent(joyBg.transform, false);
            var handleImg = handleGo.AddComponent<Image>();
            handleImg.color = ColGold;
            var handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(58f, 58f);
            handleRt.anchoredPosition = Vector2.zero;

            var joyHandler = joyBg.AddComponent<JoystickPointerHandler>();
            joyHandler.Background = joyBg.GetComponent<RectTransform>();
            joyHandler.Handle = handleRt;
            joyHandler.MaxRadius = 60f;
            joyHandler.OnInputChanged = (vec, active) => _controls.SetJoystickInput(vec, active);

            // BOTTOM-RIGHT: Attack Button
            var atkGo = CreateAnchoredBox("AttackButton", _hudPanel.transform,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(-120f, 122f), new Vector2(122f, 122f), ColGold);
            AddOutline(atkGo, new Color(0.95f, 0.88f, 0.68f, 0.9f), 2f);
            var atkBtn = atkGo.AddComponent<Button>();
            atkBtn.onClick.AddListener(() => _world.AttackCurrentOrNearest());
            var atkLabel = CreateText(atkGo.transform, "ATTACK", 18, new Color(0.08f, 0.09f, 0.11f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFill(atkLabel.rectTransform);

            // BOTTOM-CENTER: Toast feedback
            var toastGo = CreateAnchoredBox("Toast", _hudPanel.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 22f), new Vector2(460f, 34f), Color.clear);
            var toastBg = toastGo.GetComponent<Image>();
            if (toastBg != null) toastBg.raycastTarget = false;
            _toastText = CreateText(toastGo.transform, string.Empty, 15, ColGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFill(_toastText.rectTransform);
        }

        #endregion

        #region Actions

        private void ToggleAuthMode()
        {
            _registerMode = !_registerMode;
            _registerFields.SetActive(_registerMode);
            if (_loginCardRt != null)
                _loginCardRt.sizeDelta = new Vector2(460f, _registerMode ? 494f : 390f);
            _submitText.text = _registerMode ? "CREATE" : "LOGIN";
            _modeToggleText.text = _registerMode ? "BACK" : "REGISTER";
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
                    _registerFields.SetActive(false);
                    if (_loginCardRt != null)
                        _loginCardRt.sizeDelta = new Vector2(460f, 390f);
                    _submitText.text = "LOGIN";
                    _modeToggleText.text = "REGISTER";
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
                    _resumeBtn.gameObject.SetActive(false);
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

                float rowH = chars.Count <= 4
                    ? 46f
                    : Mathf.Max(28f, (206f - 6f * (chars.Count - 1)) / chars.Count);
                foreach (var ch in chars)
                {
                    bool selected = ch.id == _selectedCharId;
                    string label = $"{ch.name}   —   Lv.{ch.level}  ({ch.race} / {ch.style})";
                    var btn = CreateButton(_charListContent, label,
                        selected ? ColGoldDim : ColPanel,
                        ColText, rowH, out _);
                    string capturedId = ch.id;
                    btn.onClick.AddListener(() =>
                    {
                        _selectedCharId = capturedId;
                        LoadCharacters();
                    });
                    _charRows.Add(btn.gameObject);
                }

                SetCharStatus($"{chars.Count} character(s) found.");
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

        #region Primitive UI Helpers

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

        private GameObject CreateFullRect(string name, Transform parent, Color bg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            StretchFill(go.GetComponent<RectTransform>());
            return go;
        }

        private GameObject CreatePanel(string name, Transform parent, Vector2 size, Color bg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            return go;
        }

        private GameObject CreateAnchoredBox(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color bg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private Text CreateText(Transform parent, string content, int fontSize, Color color, TextAnchor align, FontStyle style = FontStyle.Normal)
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
            return txt;
        }

        private InputField CreateInputField(Transform parent, string placeholder, bool password)
        {
            var go = new GameObject("Input_" + placeholder);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = ColInput;
            AddOutline(go, ColGoldDim, 1f);
            SetHeight(go, 42f);

            var input = go.AddComponent<InputField>();
            var text = CreateText(go.transform, string.Empty, 15, ColText, TextAnchor.MiddleLeft);
            StretchFill(text.rectTransform, 12f, 12f, 4f, 4f);

            var ph = CreateText(go.transform, placeholder, 15, ColMuted, TextAnchor.MiddleLeft);
            StretchFill(ph.rectTransform, 12f, 12f, 4f, 4f);

            input.textComponent = text;
            input.placeholder = ph;
            input.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            return input;
        }

        private Toggle CreateToggle(Transform parent, string label, bool initial)
        {
            var go = new GameObject("Toggle_" + label);
            go.transform.SetParent(parent, false);
            SetHeight(go, 26f);

            var toggle = go.AddComponent<Toggle>();
            toggle.isOn = initial;

            var box = new GameObject("Box");
            box.transform.SetParent(go.transform, false);
            var boxImg = box.AddComponent<Image>();
            boxImg.color = ColInput;
            AddOutline(box, ColGoldDim, 1f);
            var boxRt = box.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0f, 0.5f);
            boxRt.anchorMax = new Vector2(0f, 0.5f);
            boxRt.pivot = new Vector2(0f, 0.5f);
            boxRt.sizeDelta = new Vector2(20f, 20f);
            boxRt.anchoredPosition = new Vector2(0f, 0f);

            var check = new GameObject("Check");
            check.transform.SetParent(box.transform, false);
            var checkImg = check.AddComponent<Image>();
            checkImg.color = ColGold;
            StretchFill(check.GetComponent<RectTransform>(), 4f, 4f, 4f, 4f);

            var lbl = CreateText(go.transform, label, 13, ColMuted, TextAnchor.MiddleLeft);
            StretchFill(lbl.rectTransform, 28f, 0f, 0f, 0f);

            toggle.targetGraphic = boxImg;
            toggle.graphic = checkImg;
            return toggle;
        }

        private Button CreateButton(Transform parent, string label, Color bg, Color fg, float height, out Text textComp)
        {
            var go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            if (bg.a > 0.05f) AddOutline(go, ColGoldDim, 1f);
            SetHeight(go, height);

            var btn = go.AddComponent<Button>();
            textComp = CreateText(go.transform, label, 14, fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFill(textComp.rectTransform, 8f, 8f, 2f, 2f);
            return btn;
        }

        private (Image fill, Text label) CreateBar(Transform parent, Color fillColor, string text, float height)
        {
            var bg = new GameObject("Bar");
            bg.transform.SetParent(parent, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = ColBarBg;
            SetHeight(bg, height);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(bg.transform, false);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;
            var fillRt = fillImg.rectTransform;
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(1f, 1f);
            fillRt.offsetMin = new Vector2(1f, 1f);
            fillRt.offsetMax = new Vector2(-1f, -1f);

            Text lbl = null;
            if (!string.IsNullOrEmpty(text))
            {
                lbl = CreateText(bg.transform, text, 11, ColText, TextAnchor.MiddleCenter, FontStyle.Bold);
                StretchFill(lbl.rectTransform);
            }
            return (fillImg, lbl);
        }

        private static void SetBarFill(Image fillImg, float pct)
        {
            if (fillImg == null) return;
            var rt = fillImg.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(Mathf.Clamp01(pct), 1f);
            rt.offsetMin = new Vector2(1f, 1f);
            rt.offsetMax = new Vector2(-1f, -1f);
        }

        private static void AddOutline(GameObject go, Color color, float thickness)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(thickness, -thickness);
        }

        private static void SetHeight(GameObject go, float h)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
        }

        private static void StretchFill(RectTransform rt, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        #endregion
    }
}
