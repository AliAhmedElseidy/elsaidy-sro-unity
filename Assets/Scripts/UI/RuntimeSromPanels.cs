using System;
using System.Collections.Generic;
using Elsaidy.Sro.Core;
using Elsaidy.Sro.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Elsaidy.Sro.UI
{
    public class MapSurfaceClickHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        public RectTransform MapRect;
        public Action<Vector2> OnNormalizedClick;
        public Action<Vector2> OnPanDeltaNorm;
        public Action<float, Vector2> OnPinchZoom;
        public Action OnGestureEnd;

        private readonly Dictionary<int, Vector2> _pointers = new Dictionary<int, Vector2>();
        private Vector2 _downPos;
        private bool _dragged;
        private float _prevPinchDist;
        private const float TapThresholdPx = 14f;

        public void OnPointerDown(PointerEventData eventData)
        {
            _pointers[eventData.pointerId] = eventData.position;
            if (_pointers.Count == 1)
            {
                _downPos = eventData.position;
                _dragged = false;
                _prevPinchDist = 0f;
            }
            else if (_pointers.Count >= 2)
            {
                _dragged = true;
                _prevPinchDist = MeasureTwoFingerDist();
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_pointers.ContainsKey(eventData.pointerId))
                _pointers[eventData.pointerId] = eventData.position;
            else
                _pointers[eventData.pointerId] = eventData.position;

            if (_pointers.Count >= 2)
            {
                _dragged = true;
                float dist = MeasureTwoFingerDist();
                if (_prevPinchDist > 12f && dist > 12f && OnPinchZoom != null)
                {
                    float factor = dist / _prevPinchDist;
                    Vector2 mid = MeasureTwoFingerMid();
                    OnPinchZoom.Invoke(factor, ScreenToNorm(mid));
                }
                _prevPinchDist = dist;
                return;
            }

            if (!_dragged && (eventData.position - _downPos).magnitude >= TapThresholdPx)
                _dragged = true;
            if (_dragged && OnPanDeltaNorm != null && MapRect != null)
            {
                Rect r = MapRect.rect;
                if (r.width > 1f && r.height > 1f)
                    OnPanDeltaNorm.Invoke(new Vector2(-eventData.delta.x / r.width, -eventData.delta.y / r.height));
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            bool wasSingleTap = _pointers.Count == 1 && !_dragged &&
                                (eventData.position - _downPos).magnitude < TapThresholdPx;
            _pointers.Remove(eventData.pointerId);
            if (_pointers.Count < 2) _prevPinchDist = 0f;

            if (wasSingleTap && MapRect != null && OnNormalizedClick != null)
                OnNormalizedClick.Invoke(ScreenToNorm(eventData.position, eventData.pressEventCamera));
            else if (_dragged && _pointers.Count == 0)
                OnGestureEnd?.Invoke();
        }

        private void OnDisable()
        {
            _pointers.Clear();
            _prevPinchDist = 0f;
            _dragged = false;
        }

        private Vector2 ScreenToNorm(Vector2 screenPos, Camera cam = null)
        {
            if (MapRect == null) return new Vector2(0.5f, 0.5f);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(MapRect, screenPos, cam, out Vector2 lp))
                return new Vector2(0.5f, 0.5f);
            Rect r = MapRect.rect;
            if (r.width <= 1f || r.height <= 1f) return new Vector2(0.5f, 0.5f);
            return new Vector2(Mathf.Clamp01((lp.x - r.xMin) / r.width), Mathf.Clamp01((lp.y - r.yMin) / r.height));
        }

        private float MeasureTwoFingerDist()
        {
            Vector2 a = Vector2.zero, b = Vector2.zero;
            int idx = 0;
            foreach (var kv in _pointers)
            {
                if (idx == 0) a = kv.Value;
                else if (idx == 1) { b = kv.Value; break; }
                idx++;
            }
            return Vector2.Distance(a, b);
        }

        private Vector2 MeasureTwoFingerMid()
        {
            Vector2 a = Vector2.zero, b = Vector2.zero;
            int idx = 0;
            foreach (var kv in _pointers)
            {
                if (idx == 0) a = kv.Value;
                else if (idx == 1) { b = kv.Value; break; }
                idx++;
            }
            return (a + b) * 0.5f;
        }
    }

    /// <summary>
    /// Run #16 Ornate Silkroad UI Panels (partial class RuntimeUI):
    /// 1. Right-side Ornate Hamburger Menu Drawer (≡) — GROWTH / WORLD & AUTO / SYSTEM
    /// 2. 3D Character Profile & STR/INT Stat Allocation (atmospheric spotlight + vSRO equip silhouettes)
    /// 3. Auto-Hunt & Auto-Potion Config Modal (COMBAT / RECOVERY tabs)
    /// 4. 2-Column Interactive REAL Jangan & World Parchment Map + Auto-Walk (square crisp pins!)
    /// 5. Settings Modal (AUDIO / GRAPHICS / PACKS v2 / ACCOUNT)
    /// 100% normalized anchors on ModalCanvas — ZERO LayoutGroups, ScrollRect, ContentSizeFitter, or Mask.
    /// </summary>
    public partial class RuntimeUI
    {
        // Exact vSRO world bounds of stitched map_unity/jangan_town.jpg (163..173 x 91..101 = 11x11 square!)
        private const float TownMapMinX = 8064f;
        private const float TownMapMaxX = 11232f;
        private const float TownMapMinZ = -288f;
        private const float TownMapMaxZ = 2880f;

        // Exact vSRO world bounds of map_unity/jangan_minimap.jpg (166..170 x 95..99 = 5x5 square!)
        private const float MiniTownMinX = 8928f;
        private const float MiniTownMaxX = 10368f;
        private const float MiniTownMinZ = 864f;
        private const float MiniTownMaxZ = 2304f;

        // Parchment world projection from manifest.json (originGx=46, northGz=114, w=4224, h=1408, pxPerSector=32)
        // worldX = gx*288 - 38880, worldZ = gz*288 - 26496
        private const float ParchMinGx = 46f;
        private const float ParchMaxGx = 178f;  // 46 + 4224/32
        private const float ParchMinGz = 70f;   // 114 - 1408/32
        private const float ParchMaxGz = 114f;

        // 1. Hamburger Menu Drawer
        private GameObject _menuDrawer;

        // 2. 3D Character + STR/INT Allocation modal
        private GameObject _char3dModal;
        private Image _char3dSpotImg;
        private RawImage _char3dRaw;
        private Text _char3dStatsText;
        private RectTransform _char3dLeftEquip;
        private RectTransform _char3dRightEquip;
        private RectTransform _char3dAvatarEquip;
        private bool _previewReadyHooked;
        private GameObject _statAllocBox;
        private Text _statAllocSummary;
        private Text _statAllocStrText;
        private Text _statAllocIntText;
        private int _pendingAddStr;
        private int _pendingAddInt;
        private readonly List<GameObject> _char3dDynamic = new List<GameObject>();

        // 3. Pro 4-Tab Macro modal (SETTINGS | ATTACK | BUFF | POTION)
        private GameObject _autoConfigModal;
        private string _autoConfigTab = "settings";
        private readonly Image[] _macroTabImgs = new Image[4];
        private int _macroAtkPage;
        private int _macroBufPage;
        private RectTransform _autoConfigBody;
        private readonly List<GameObject> _autoConfigDynamic = new List<GameObject>();

        // Exact vSRO world bounds of donwhang_province (verified from heights.bin & npcshops.json!)
        private const float DwMapMinX = 2016f;
        private const float DwMapMaxX = 7776f;
        private const float DwMapMinZ = -1152f;
        private const float DwMapMaxZ = 4320f;

        // 4. Jangan & Donwhang Real Parchment Map + Auto-Walk
        private GameObject _zoneMapModal;
        private string _mapTab = "monsters";
        private Image _mapTabMobImg;
        private Image _mapTabNpcImg;
        private Image _mapTabDwImg;
        private Image _mapTabWorldImg;
        private RectTransform _mapSidebarArea;
        private RectTransform _mapSquareFrame;
        private AspectRatioFitter _mapAspectFitter;
        private RawImage _mapBgRaw;
        private Image _mapBgImage;
        private Image _mapPlayerMarker;
        private Sprite _janganTownMapSprite;
        private Sprite _donwhangMapSprite;
        private Sprite _worldParchmentSprite;
        private float _mapZoom = 1f;
        private Vector2 _mapCenterUv = new Vector2(0.5f, 0.5f);
        private float _mapRebuildNextTime;
        private GameObject _mapRevConfirmBar;
        private Text _mapRevConfirmText;
        private GameObject _mapRevDrawer;
        private string _pendingRevPresetId;
        private string _pendingRevLabel;
        private readonly List<GameObject> _mapDynamic = new List<GameObject>();

        // 5. Settings modal
        private GameObject _settingsModal;
        private string _settingsTab = "audio";
        private readonly Image[] _settingsTabImgs = new Image[4];
        private RectTransform _settingsBody;
        private readonly List<GameObject> _settingsDynamic = new List<GameObject>();
        private Image _settingsPackBarFill;
        private Text _settingsPackStatus;
        private bool _settingsPackDownloading;
        private bool _clearCacheConfirm;
        private PacksManifestDto _cachedManifest;

        private void BuildSromPanels()
        {
            BuildMenuDrawer();
            BuildChar3dModal();
            BuildAutoConfigModal();
            BuildZoneMapModal();
            BuildSettingsModal();
        }

        private void CloseOtherSromPanels(GameObject keep)
        {
            if (_menuDrawer != null && _menuDrawer != keep) _menuDrawer.SetActive(false);
            if (_char3dModal != null && _char3dModal != keep) _char3dModal.SetActive(false);
            if (_autoConfigModal != null && _autoConfigModal != keep) _autoConfigModal.SetActive(false);
            if (_zoneMapModal != null && _zoneMapModal != keep) _zoneMapModal.SetActive(false);
            if (_settingsModal != null && _settingsModal != keep) _settingsModal.SetActive(false);
        }

        private void RefreshOpenSromPanels()
        {
            if (_char3dModal != null && _char3dModal.activeSelf) RefreshChar3dModal();
            if (_autoConfigModal != null && _autoConfigModal.activeSelf) RefreshAutoConfigModal();
            if (_zoneMapModal != null && _zoneMapModal.activeSelf) UpdateZoneMapPlayerMarker();
            if (_settingsModal != null && _settingsModal.activeSelf && !_settingsPackDownloading) RefreshSettingsModal();
        }

        private void SyncPreview3DState()
        {
            if (_preview3D == null) return;
            bool needSelectFallback = _charPanel != null && _charPanel.activeSelf && (_cache == null || !_cache.HasAnyBasePackInstalled());
            bool needCreateFallback = _createCharPanel != null && _createCharPanel.activeSelf && (_cache == null || !_cache.HasAnyBasePackInstalled());
            bool needInvModal = _invModal != null && _invModal.activeSelf;
            bool needMallModal = _mallModal != null && _mallModal.activeSelf;
            _preview3D.SetActive(needSelectFallback || needCreateFallback || needInvModal || needMallModal);
        }

        #region 1. Centered Ornate 4x4 Silkroad Icon Menu Grid

        private void BuildMenuDrawer()
        {
            _menuDrawer = CreateNormBox("MenuDrawerRoot", _modalCanvasRoot, 0f, 0f, 1f, 1f, new Color(0f, 0f, 0f, 0.08f));
            _menuDrawer.GetComponent<Image>().raycastTarget = true;
            _menuDrawer.AddComponent<Button>().onClick.AddListener(() => _menuDrawer.SetActive(false));

            var panel = CreateOrnatePanel("MenuGridPanel", _menuDrawer.transform, 0.27f, 0.19f, 0.73f, 0.81f, true);
            var mHdr = CreateOrnateHeader(panel.transform, "ELSAIDY  •  MENU", 0.02f, 0.895f, 0.98f, 0.978f);
            AttachWindowDrag(mHdr, panel);
            CreateThemedButton(panel.transform, "X", 0.905f, 0.904f, 0.974f, 0.970f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 11)
                .onClick.AddListener(() => _menuDrawer.SetActive(false));

            // Authentic 5x4 Silkroad Icon Grid (Media.pk2 ui/sro_menu/ + Run #32 social/quest icons)
            var tiles = new (string label, Func<Sprite> iconFn, Action onClick, bool gold)[]
            {
                // Row 1 — Core Character & Crafting
                ("CHARACTER", () => SilkroadTheme.MenuCharacterSprite, () => ToggleChar3dModal(), false),
                ("INVENTORY", () => SilkroadTheme.MenuInventorySprite, () => ToggleInvModal(), false),
                ("SKILLS (S)", () => SilkroadTheme.MenuSkillSprite, () => ToggleSkillModal(), false),
                ("ALCHEMY (++)", () => SilkroadTheme.MenuAlchemySprite, () => ToggleAlchemyModal(), true),
                ("STORAGE", () => SilkroadTheme.MenuStorageSprite, () => OpenStorageModal("npc_ch_warehouse"), false),
                // Row 2 — World & Automation
                ("PETS & MOUNT", () => SilkroadTheme.MenuPetsSprite ?? SilkroadTheme.MenuHorseSprite, () => TogglePetsModal(), false),
                ("UNIQUES", () => SilkroadTheme.MenuUniqueSprite, () => ToggleUniquesModal(), false),
                ("ITEM MALL", () => SilkroadTheme.MenuMallSprite, () => ToggleMallModal(), true),
                ("MACRO AUTO", () => SilkroadTheme.IcoMacroSprite ?? SilkroadTheme.MenuAutoSprite, () => ToggleAutoConfigModal(), false),
                ("JANGAN MAP", () => SilkroadTheme.MenuMapSprite, () => ToggleZoneMapModal(), false),
                // Row 3 — Run #33 Live Social & Quest Systems (v32 Media.pk2 icons)
                ("GUILD", () => SilkroadTheme.IcoGuildSprite ?? SilkroadTheme.MenuCharacterSprite, () => ToggleGuildModal(), true),
                ("PARTY", () => SilkroadTheme.IcoPartySprite ?? SilkroadTheme.MenuCharacterSprite, () => TogglePartyModal(), true),
                ("TRADE", () => SilkroadTheme.IcoTradeSprite ?? SilkroadTheme.MenuInventorySprite, () => ToggleTradeModal(), true),
                ("STALL", () => SilkroadTheme.IcoStallSprite ?? SilkroadTheme.MenuMallSprite, () => ToggleStallModal(), true),
                ("QUESTS", () => SilkroadTheme.IcoQuestSprite ?? SilkroadTheme.MenuMapSprite, () => ToggleQuestsModal(), true),
                // Row 4 — Utility & System
                ("RETURN", () => SilkroadTheme.MenuReturnSprite, () => _world?.StartReturnScroll(), false),
                ("BERSERK", () => SilkroadTheme.MenuBerserkSprite ?? SilkroadTheme.MediaZerkLitSprite, () => _world?.ActivateZerk(), false),
                ("NEARBY NPC", () => SilkroadTheme.MenuNpcSprite, () =>
                {
                    var npc = _world?.FindNearestNpc(45f);
                    if (npc != null) OpenNpcModal(npc);
                    else ShowToast("No NPC nearby");
                }, false),
                ("SETTINGS", () => SilkroadTheme.MenuSettingsSprite, () => ToggleSettingsModal(), false),
                ("SWITCH CHAR", () => SilkroadTheme.MenuLogoutSprite, () =>
                {
                    _userRequestedLogout = true;
                    CancelAutoReconnect();
                    _world?.SwitchCharacter();
                    ShowScreen(ScreenMode.CharSelect);
                    LoadCharacters();
                }, false),
            };

            const float padX = 0.03f;
            const float padTop = 0.865f;
            const float padBot = 0.115f;
            float cellW = (1f - padX * 2f) / 5f;
            float cellH = (padTop - padBot) / 4f;

            for (int i = 0; i < tiles.Length; i++)
            {
                int col = i % 5;
                int row = i / 5;
                float x0 = padX + col * cellW + 0.006f;
                float x1 = padX + (col + 1) * cellW - 0.006f;
                float y1 = padTop - row * cellH - 0.009f;
                float y0 = padTop - (row + 1) * cellH + 0.009f;

                var t = tiles[i];
                // Clean subtle Joymax tile framing (zero garish thick yellow box borders)
                var btnGo = CreateOrnateSlot($"MTile_{i}", panel.transform, x0, y0, x1, y1, false);
                var btnImg = btnGo.GetComponent<Image>();
                btnImg.raycastTarget = true;
                var btn = btnGo.AddComponent<Button>();
                Action cb = t.onClick;
                btn.onClick.AddListener(() => { _menuDrawer.SetActive(false); cb?.Invoke(); });

                var icoGo = CreateNormBox("Icon", btnGo.transform, 0.24f, 0.30f, 0.76f, 0.88f, Color.clear);
                var ico = icoGo.GetComponent<Image>();
                ico.preserveAspect = true;
                ico.raycastTarget = false;
                var sp = t.iconFn?.Invoke();
                if (sp != null) { ico.sprite = sp; ico.color = Color.white; }
                else { _menuTileFallbackIcons.Add((ico, t.iconFn)); }

                var lbl = CreateNormText(btnGo.transform, t.label, 0.02f, 0.04f, 0.98f, 0.29f,
                    8, t.gold ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 10);
                lbl.raycastTarget = false;
                SilkroadTheme.ApplyHudTextStyle(lbl, false);
            }

            // Bottom bar: SIT / ACTIONS + SLEEP MODE + LOGOUT TO LOGIN
            CreateThemedButton(panel.transform, "SIT / EMOTES", 0.06f, 0.025f, 0.34f, 0.095f,
                SilkroadTheme.GoldButtonSprite, SilkroadTheme.IvoryText, out _, 10)
                .onClick.AddListener(() => { _menuDrawer.SetActive(false); ToggleActionsPanel(); });
            CreateThemedButton(panel.transform, "SLEEP MODE", 0.36f, 0.025f, 0.64f, 0.095f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => { _menuDrawer.SetActive(false); _sleepOverlay?.SetActive(true); });
            CreateThemedButton(panel.transform, "LOGOUT", 0.66f, 0.025f, 0.94f, 0.095f,
                SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 10)
                .onClick.AddListener(() => { _menuDrawer.SetActive(false); OnLogoutClicked(); });

            _menuDrawer.SetActive(false);
        }

        private readonly List<(Image img, Func<Sprite> getter)> _menuTileFallbackIcons = new List<(Image, Func<Sprite>)>();

        private void RefreshMenuGridIcons()
        {
            for (int i = 0; i < _menuTileFallbackIcons.Count; i++)
            {
                var pair = _menuTileFallbackIcons[i];
                if (pair.img == null) continue;
                var sp = pair.getter?.Invoke();
                if (sp != null) { pair.img.sprite = sp; pair.img.color = Color.white; }
            }
        }

        private void ToggleMenuDrawer()
        {
            if (_menuDrawer == null) return;
            bool next = !_menuDrawer.activeSelf;
            CloseOtherModals(next ? _menuDrawer : null);
            if (next) RefreshMenuGridIcons();
            _menuDrawer.SetActive(next);
        }

        #endregion

        #region 2. 3D Character Profile & STR/INT Stat Allocation

        private void BuildChar3dModal()
        {
            // Unified with split Inventory + 3D Character Window (_invModal) in Run #38!
            // Keep lightweight +PTS Stat Allocation popup anchored to _invModal when available.
            Transform statParent = _invModal != null ? _invModal.transform : _modalCanvasRoot;
            _char3dModal = _invModal;
            _statAllocBox = CreateNormBox("StatAllocBox", statParent, 0.56f, 0.24f, 0.94f, 0.64f, Color.white);
            var sabImg = _statAllocBox.GetComponent<Image>();
            sabImg.sprite = SilkroadTheme.BlackSilverFrameSprite ?? SilkroadTheme.OrnatePanelSprite;
            sabImg.type = Image.Type.Sliced;
            sabImg.raycastTarget = true;
            _statAllocSummary = CreateNormText(_statAllocBox.transform, "Available: 0", 0.05f, 0.78f, 0.95f, 0.95f,
                11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);
            SilkroadTheme.ApplyHudTextStyle(_statAllocSummary, false);

            CreateNormText(_statAllocBox.transform, "STR", 0.08f, 0.54f, 0.28f, 0.74f, 11, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold);
            CreateThemedButton(_statAllocBox.transform, "-", 0.30f, 0.54f, 0.48f, 0.74f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => AdjustPendingStat(true, -1));
            _statAllocStrText = CreateNormText(_statAllocBox.transform, "+0", 0.50f, 0.54f, 0.72f, 0.74f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateThemedButton(_statAllocBox.transform, "+", 0.74f, 0.54f, 0.92f, 0.74f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => AdjustPendingStat(true, 1));

            CreateNormText(_statAllocBox.transform, "INT", 0.08f, 0.30f, 0.28f, 0.50f, 11, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold);
            CreateThemedButton(_statAllocBox.transform, "-", 0.30f, 0.30f, 0.48f, 0.50f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => AdjustPendingStat(false, -1));
            _statAllocIntText = CreateNormText(_statAllocBox.transform, "+0", 0.50f, 0.30f, 0.72f, 0.50f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateThemedButton(_statAllocBox.transform, "+", 0.74f, 0.30f, 0.92f, 0.50f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => AdjustPendingStat(false, 1));

            CreateThemedButton(_statAllocBox.transform, "CONFIRM", 0.06f, 0.06f, 0.48f, 0.24f, SilkroadTheme.BtnGoldSlimSprite ?? SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 10)
                .onClick.AddListener(ConfirmStatAlloc);
            CreateThemedButton(_statAllocBox.transform, "CANCEL", 0.52f, 0.06f, 0.94f, 0.24f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.MutedText, out _, 10)
                .onClick.AddListener(() => { _pendingAddStr = 0; _pendingAddInt = 0; _statAllocBox.SetActive(false); });

            _statAllocBox.SetActive(false);
        }

        private void HandlePreviewOutfitReady(bool ready)
        {
            if (_char3dRaw != null)
                _char3dRaw.color = ready ? Color.white : Color.clear;
        }

        private void EnsurePreviewReadyHook()
        {
            if (_previewReadyHooked || _preview3D == null) return;
            _preview3D.OnOutfitReadyChanged += HandlePreviewOutfitReady;
            _previewReadyHooked = true;
        }

        private void ToggleChar3dModal()
        {
            ToggleInvModal();
        }

        private void OpenStatAllocBox()
        {
            _pendingAddStr = 0;
            _pendingAddInt = 0;
            if (_statAllocBox != null) _statAllocBox.SetActive(true);
            RefreshStatAllocLabels();
        }

        private void AdjustPendingStat(bool isStr, int delta)
        {
            int avail = _world != null ? _world.SelfStatPoints : 0;
            int rem = avail - (_pendingAddStr + _pendingAddInt);
            if (delta > 0 && rem <= 0)
            {
                ShowToast("No stat points remaining");
                return;
            }
            if (isStr) _pendingAddStr = Mathf.Max(0, _pendingAddStr + delta);
            else _pendingAddInt = Mathf.Max(0, _pendingAddInt + delta);
            RefreshStatAllocLabels();
        }

        private void ConfirmStatAlloc()
        {
            if (_pendingAddStr <= 0 && _pendingAddInt <= 0)
            {
                _statAllocBox.SetActive(false);
                return;
            }
            _world.AllocateStats(_pendingAddStr, _pendingAddInt);
            _pendingAddStr = 0;
            _pendingAddInt = 0;
            _statAllocBox.SetActive(false);
        }

        private void RefreshStatAllocLabels()
        {
            int avail = _world != null ? _world.SelfStatPoints : 0;
            int rem = Mathf.Max(0, avail - _pendingAddStr - _pendingAddInt);
            if (_statAllocSummary != null) _statAllocSummary.text = $"Available: {rem}";
            if (_statAllocStrText != null) _statAllocStrText.text = $"+{_pendingAddStr}";
            if (_statAllocIntText != null) _statAllocIntText.text = $"+{_pendingAddInt}";
        }

        private void RefreshChar3dModal()
        {
            RefreshInvModal();
            if (_statAllocBox != null && _statAllocBox.activeSelf)
                RefreshStatAllocLabels();
        }

        private void SpawnEquipSlotCell(RectTransform parent, string label, Net.InvItemDto item, string silhouetteName, int equipIdx, float x0, float y0, float x1, float y1)
        {
            bool has = item != null && !string.IsNullOrEmpty(item.itemId);
            var cell = CreateOrnateSlot("EqCell_" + label, parent, x0, y0, x1, y1, has);
            var slotLblTxt = CreateNormText(cell.transform, label, 0.04f, 0.04f, 0.96f, 0.30f, 9, has ? SilkroadTheme.GoldBright : SilkroadTheme.MutedText, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 10);
            var ico = CreateNormBox("Ico", cell.transform, 0.08f, 0.08f, 0.92f, 0.92f, Color.clear).GetComponent<Image>();
            ico.preserveAspect = true; ico.raycastTarget = false;
            if (has)
            {
                SetAnchors(ico.rectTransform, 0.14f, 0.30f, 0.86f, 0.93f);
                var eqItem = item;
                string eqLbl = label;
                int eqIdx = equipIdx;
                cell.GetComponent<Image>().raycastTarget = true;
                cell.AddComponent<Button>().onClick.AddListener(() => ShowItemTooltip(eqItem, eqItem.itemId, $"Equipped ({eqLbl})", "UNEQUIP", () =>
                {
                    if (_world.UnequipSlot(eqIdx))
                        ShowToast($"Unequipped {GameCatalogs.GetItemDisplayName(eqItem.itemId)}");
                }));
                ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(eqItem.itemId, _world.SelfGender), null);
                if (eqItem.plus > 0)
                {
                    var pTxt = CreateNormText(cell.transform, $"+{eqItem.plus}", 0.48f, 0.66f, 0.96f, 0.96f, 9, SilkroadTheme.GoldBright, TextAnchor.UpperRight, FontStyle.Bold, 7, 11);
                    SilkroadTheme.ApplyHudTextStyle(pTxt, true);
                }
            }
            else if (!string.IsNullOrEmpty(silhouetteName))
            {
                Sprite eqSil = GetEquipmentSilhouetteSprite(silhouetteName);
                if (eqSil != null)
                {
                    ico.sprite = eqSil;
                    ico.color = new Color(1f, 1f, 1f, 0.88f);
                    slotLblTxt.gameObject.SetActive(false);
                }
                else
                {
                    SetAnchors(ico.rectTransform, 0.14f, 0.30f, 0.86f, 0.93f);
                    ApplyTintedIconAsync(ico, $"ui/equip/{silhouetteName}.png", new Color(1f, 1f, 1f, 0.55f));
                }
            }
            _char3dDynamic.Add(cell);
        }

        #endregion

        #region 3. Pro 4-Tab Macro System (SETTINGS | ATTACK | BUFF | POTION — PC sBot / phBot Style)

        private void BuildAutoConfigModal()
        {
            _autoConfigModal = CreateOrnatePanel("AutoConfigModal", _modalCanvasRoot, 0.19f, 0.14f, 0.81f, 0.86f, true);
            var aHdr = CreateOrnateHeader(_autoConfigModal.transform, "PRO MACRO  —  AUTO HUNT", 0.015f, 0.89f, 0.985f, 0.975f);
            AttachWindowDrag(aHdr, _autoConfigModal);
            CreateThemedButton(_autoConfigModal.transform, "X", 0.915f, 0.90f, 0.975f, 0.968f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => _autoConfigModal.SetActive(false));

            string[] tabs = { "SETTINGS", "ATTACK", "BUFF", "POTION" };
            string[] keys = { "settings", "attack", "buff", "potion" };
            for (int i = 0; i < 4; i++)
            {
                string k = keys[i];
                float x0 = 0.025f + i * 0.242f;
                var tb = CreateThemedButton(_autoConfigModal.transform, tabs[i], x0, 0.79f, x0 + 0.228f, 0.875f,
                    i == 0 ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite,
                    i == 0 ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, out _, 12);
                _macroTabImgs[i] = tb.GetComponent<Image>();
                tb.onClick.AddListener(() => { _autoConfigTab = k; RefreshAutoConfigModal(); });
            }

            _autoConfigBody = CreateOrnateSlot("Body", _autoConfigModal.transform, 0.025f, 0.045f, 0.975f, 0.772f, false).GetComponent<RectTransform>();
            _autoConfigModal.SetActive(false);
        }

        private void ToggleAutoConfigModal()
        {
            if (_autoConfigModal == null) return;
            bool next = !_autoConfigModal.activeSelf;
            CloseOtherModals(next ? _autoConfigModal : null);
            _autoConfigModal.SetActive(next);
            if (next)
            {
                _autoConfigModal.transform.SetAsLastSibling();
                _ = GameCatalogs.EnsureSkillNamesCatalogLoadedAsync(_cache);
                RefreshAutoConfigModal();
            }
        }

        private void RefreshAutoConfigModal()
        {
            foreach (var g in _autoConfigDynamic) Destroy(g);
            _autoConfigDynamic.Clear();
            if (_world == null || _autoConfigBody == null) return;

            string[] keys = { "settings", "attack", "buff", "potion" };
            for (int i = 0; i < 4; i++)
                if (_macroTabImgs[i] != null)
                    _macroTabImgs[i].sprite = _autoConfigTab == keys[i] ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;

            if (_autoConfigTab == "settings")
            {
                float r = _world.AutoHuntRadius;
                AddConfigRow("Hunt Radius", $"{r:F0}m", 0.80f, 0.95f, () =>
                {
                    float nextR = r < 26f ? 35f : r < 42f ? 50f : r < 60f ? 70f : 20f;
                    _world.SetMacroSettings(_world.AutoTargetEnabled, _world.AutoLootEnabled, _world.AutoZerkEnabled, _world.AutoReturnNoPots, nextR);
                }, true);
                AddConfigRow("Auto-Target Nearest Monster", _world.AutoTargetEnabled ? "ON" : "OFF", 0.63f, 0.78f,
                    () => _world.SetMacroSettings(!_world.AutoTargetEnabled, _world.AutoLootEnabled, _world.AutoZerkEnabled, _world.AutoReturnNoPots, _world.AutoHuntRadius),
                    _world.AutoTargetEnabled);
                AddConfigRow("Auto-Loot Drops & Gold", _world.AutoLootEnabled ? "ON" : "OFF", 0.46f, 0.61f,
                    () => _world.SetMacroSettings(_world.AutoTargetEnabled, !_world.AutoLootEnabled, _world.AutoZerkEnabled, _world.AutoReturnNoPots, _world.AutoHuntRadius),
                    _world.AutoLootEnabled);
                AddConfigRow("Auto-Berserk (at 5 Orbs)", _world.AutoZerkEnabled ? "ON" : "OFF", 0.29f, 0.44f,
                    () => _world.SetMacroSettings(_world.AutoTargetEnabled, _world.AutoLootEnabled, !_world.AutoZerkEnabled, _world.AutoReturnNoPots, _world.AutoHuntRadius),
                    _world.AutoZerkEnabled);
                AddConfigRow("Auto-Return When Potions = 0", _world.AutoReturnNoPots ? "ON" : "OFF", 0.12f, 0.27f,
                    () => _world.SetMacroSettings(_world.AutoTargetEnabled, _world.AutoLootEnabled, _world.AutoZerkEnabled, !_world.AutoReturnNoPots, _world.AutoHuntRadius),
                    _world.AutoReturnNoPots);

                bool running = _world.AutoHuntEnabled;
                var startBtn = CreateThemedButton(_autoConfigBody, running ? "■ STOP MACRO" : "▶ START MACRO",
                    0.26f, 0.015f, 0.74f, 0.105f,
                    running ? SilkroadTheme.RedButtonSprite : SilkroadTheme.GoldButtonSprite,
                    running ? SilkroadTheme.IvoryText : new Color(0.10f, 0.07f, 0.03f), out _, 13);
                startBtn.onClick.AddListener(() => { _world.ToggleAutoHunt(); RefreshAutoConfigModal(); });
                _autoConfigDynamic.Add(startBtn.gameObject);
            }
            else if (_autoConfigTab == "attack")
            {
                BuildMacroSkillSplitTab(false);
            }
            else if (_autoConfigTab == "buff")
            {
                BuildMacroSkillSplitTab(true);
            }
            else
            {
                // POTION tab
                int hpT = _world.AutoHpThreshold;
                AddConfigRow("Auto HP Potion Threshold", (_world.AutoHpPotEnabled && hpT > 0) ? $"< {hpT}%" : "OFF", 0.76f, 0.93f, () =>
                {
                    int next = (!_world.AutoHpPotEnabled || hpT <= 0) ? 30 : hpT < 40 ? 50 : hpT < 60 ? 65 : hpT < 75 ? 80 : 0;
                    _world.SetMacroPotions(next > 0, next > 0 ? next : 50, _world.AutoMpPotEnabled, _world.AutoMpThreshold, _world.AutoUniPillEnabled, _world.AutoPetRecoveryEnabled);
                }, _world.AutoHpPotEnabled && hpT > 0);
                int mpT = _world.AutoMpThreshold;
                AddConfigRow("Auto MP Potion Threshold", (_world.AutoMpPotEnabled && mpT > 0) ? $"< {mpT}%" : "OFF", 0.54f, 0.71f, () =>
                {
                    int next = (!_world.AutoMpPotEnabled || mpT <= 0) ? 20 : mpT < 35 ? 40 : mpT < 55 ? 60 : mpT < 75 ? 80 : 0;
                    _world.SetMacroPotions(_world.AutoHpPotEnabled, _world.AutoHpThreshold, next > 0, next > 0 ? next : 40, _world.AutoUniPillEnabled, _world.AutoPetRecoveryEnabled);
                }, _world.AutoMpPotEnabled && mpT > 0);
                AddConfigRow("Auto Universal Pill (Abnormal / Low HP)", _world.AutoUniPillEnabled ? "ON" : "OFF", 0.32f, 0.49f,
                    () => _world.SetMacroPotions(_world.AutoHpPotEnabled, _world.AutoHpThreshold, _world.AutoMpPotEnabled, _world.AutoMpThreshold, !_world.AutoUniPillEnabled, _world.AutoPetRecoveryEnabled),
                    _world.AutoUniPillEnabled);
                AddConfigRow("Auto Pet Recovery (When Active)", _world.AutoPetRecoveryEnabled ? "ON" : "OFF", 0.10f, 0.27f,
                    () => _world.SetMacroPotions(_world.AutoHpPotEnabled, _world.AutoHpThreshold, _world.AutoMpPotEnabled, _world.AutoMpThreshold, _world.AutoUniPillEnabled, !_world.AutoPetRecoveryEnabled),
                    _world.AutoPetRecoveryEnabled);
            }
        }

        private List<string> CollectLearnedSkillsByKind(bool wantBuffs)
        {
            var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var list = new List<string>();
            if (_world == null) return list;
            foreach (string raw in _world.KnownSkills)
            {
                if (string.IsNullOrEmpty(raw)) continue;
                string grp = WorldManager.StripSkillRankSuffix(raw);
                string kind = GameCatalogs.GetSkillKind(grp);
                if (kind == "passive") continue;
                bool match = wantBuffs ? (kind == "buff" || kind == "imbue") : (kind == "attack" || kind == "imbue");
                if (match && unique.Add(grp)) list.Add(grp);
            }
            list.Sort((a, b) => string.Compare(GameCatalogs.GetSkillDisplayName(a), GameCatalogs.GetSkillDisplayName(b), StringComparison.OrdinalIgnoreCase));
            return list;
        }

        private void BuildMacroSkillSplitTab(bool isBuffTab)
        {
            var leftBox = CreateOrnateSlot("MacroLeft", _autoConfigBody, 0.015f, 0.025f, 0.49f, 0.975f, false);
            var rightBox = CreateOrnateSlot("MacroRight", _autoConfigBody, 0.51f, 0.025f, 0.985f, 0.975f, true);
            _autoConfigDynamic.Add(leftBox);
            _autoConfigDynamic.Add(rightBox);

            var learned = CollectLearnedSkillsByKind(isBuffTab);
            const int perPage = 5;
            int maxPage = Mathf.Max(0, (learned.Count - 1) / perPage);
            int curPage = isBuffTab ? Mathf.Clamp(_macroBufPage, 0, maxPage) : Mathf.Clamp(_macroAtkPage, 0, maxPage);
            if (isBuffTab) _macroBufPage = curPage; else _macroAtkPage = curPage;

            CreateNormText(leftBox.transform, $"{(isBuffTab ? "LEARNED BUFFS" : "LEARNED SKILLS")} ({learned.Count})  •  P{curPage + 1}/{maxPage + 1}",
                0.03f, 0.90f, 0.97f, 0.98f, 10, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 13);

            int start = curPage * perPage;
            int end = Mathf.Min(learned.Count, start + perPage);
            for (int i = start; i < end; i++)
            {
                int r = i - start;
                string gid = learned[i];
                string disp = GameCatalogs.GetSkillDisplayName(gid);
                string kind = GameCatalogs.GetSkillKind(gid);
                float y1 = 0.88f - r * 0.155f;
                var row = CreateOrnateSlot($"MS_{i}", leftBox.transform, 0.02f, y1 - 0.14f, 0.98f, y1, false);
                var ico = CreateNormBox("Ico", row.transform, 0.02f, 0.12f, 0.15f, 0.88f, Color.clear).GetComponent<Image>();
                ico.preserveAspect = true;
                string ip = ResolveSkillIconPath(gid);
                if (!string.IsNullOrEmpty(ip)) ApplyIconAsync(ico, ip, null);

                float txtMaxX = (!isBuffTab && kind == "imbue") ? 0.64f : 0.79f;
                CreateNormText(row.transform, disp, 0.17f, 0.08f, txtMaxX, 0.92f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 12);

                string capGid = gid;
                if (!isBuffTab && kind == "imbue")
                {
                    CreateThemedButton(row.transform, "IMB", 0.65f, 0.14f, 0.82f, 0.86f, SilkroadTheme.TabActiveSprite, SilkroadTheme.GoldBright, out _, 9)
                        .onClick.AddListener(() => { _world.SetMacroImbue(capGid); RefreshAutoConfigModal(); });
                    CreateThemedButton(row.transform, "+", 0.84f, 0.14f, 0.98f, 0.86f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 11)
                        .onClick.AddListener(() => { _world.AddMacroAttackSkill(capGid); RefreshAutoConfigModal(); });
                }
                else
                {
                    CreateThemedButton(row.transform, "+", 0.81f, 0.14f, 0.97f, 0.86f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 12)
                        .onClick.AddListener(() =>
                        {
                            if (isBuffTab) _world.AddMacroBuffSkill(capGid);
                            else _world.AddMacroAttackSkill(capGid);
                            RefreshAutoConfigModal();
                        });
                }
            }

            CreateThemedButton(leftBox.transform, "▲ PREV", 0.05f, 0.015f, 0.47f, 0.095f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() =>
                {
                    if (isBuffTab) { if (_macroBufPage > 0) _macroBufPage--; }
                    else { if (_macroAtkPage > 0) _macroAtkPage--; }
                    RefreshAutoConfigModal();
                });
            CreateThemedButton(leftBox.transform, "▼ NEXT", 0.53f, 0.015f, 0.95f, 0.095f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() =>
                {
                    if (isBuffTab) _macroBufPage++; else _macroAtkPage++;
                    RefreshAutoConfigModal();
                });

            // RIGHT COLUMN: Imbue slot (ATTACK) + Ordered Queue (up to 8)
            float qTop = 0.88f;
            if (!isBuffTab)
            {
                string imbId = _world.MacroImbueSkill;
                string imbTxt = string.IsNullOrEmpty(imbId) ? "AUTO-IMBUE: (None — tap IMB)" : $"AUTO-IMBUE: {GameCatalogs.GetSkillDisplayName(imbId)}";
                var imbBox = CreateOrnateSlot("ImbSlot", rightBox.transform, 0.025f, 0.83f, 0.975f, 0.975f, !string.IsNullOrEmpty(imbId));
                if (!string.IsNullOrEmpty(imbId))
                {
                    var ii = CreateNormBox("Ico", imbBox.transform, 0.02f, 0.14f, 0.14f, 0.86f, Color.clear).GetComponent<Image>();
                    ii.preserveAspect = true;
                    string ip = ResolveSkillIconPath(imbId);
                    if (!string.IsNullOrEmpty(ip)) ApplyIconAsync(ii, ip, null);
                }
                CreateNormText(imbBox.transform, imbTxt, string.IsNullOrEmpty(imbId) ? 0.04f : 0.16f, 0.10f, 0.78f, 0.90f, 10, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 12);
                if (!string.IsNullOrEmpty(imbId))
                    CreateThemedButton(imbBox.transform, "CLR", 0.80f, 0.16f, 0.97f, 0.84f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 9)
                        .onClick.AddListener(() => { _world.SetMacroImbue(string.Empty); RefreshAutoConfigModal(); });
                qTop = 0.74f;
                CreateNormText(rightBox.transform, $"ATTACK ROTATION ({_world.MacroAttackQueue.Count}/8)", 0.03f, 0.75f, 0.97f, 0.82f, 9, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 11);
            }
            else
            {
                CreateNormText(rightBox.transform, $"AUTO-BUFF QUEUE ({_world.MacroBuffQueue.Count}/8)", 0.03f, 0.895f, 0.97f, 0.975f, 10, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 13);
            }

            var queue = isBuffTab ? _world.MacroBuffQueue : _world.MacroAttackQueue;
            if (queue.Count == 0)
            {
                var empty = CreateNormText(rightBox.transform,
                    isBuffTab ? "Tap + on buffs (Snow Shield, Flame Body,\nGrass Walk) to auto-cast & rebuff." : "Tap + on attack skills to build\nan ordered combo rotation.",
                    0.06f, 0.25f, 0.94f, 0.65f, 11, SilkroadTheme.MutedText, TextAnchor.MiddleCenter);
                empty.horizontalOverflow = HorizontalWrapMode.Wrap;
                return;
            }

            float rowH = isBuffTab ? 0.106f : 0.088f;
            for (int i = 0; i < queue.Count && i < 8; i++)
            {
                string qg = queue[i];
                float y1 = qTop - i * rowH;
                var row = CreateOrnateSlot($"MQ_{i}", rightBox.transform, 0.025f, y1 - (rowH - 0.010f), 0.975f, y1, false);
                var qi = CreateNormBox("Ico", row.transform, 0.02f, 0.10f, 0.13f, 0.90f, Color.clear).GetComponent<Image>();
                qi.preserveAspect = true;
                string ip = ResolveSkillIconPath(qg);
                if (!string.IsNullOrEmpty(ip)) ApplyIconAsync(qi, ip, null);
                CreateNormText(row.transform, $"{i + 1}. {GameCatalogs.GetSkillDisplayName(qg)}",
                    0.15f, 0.06f, 0.66f, 0.94f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 12);

                int idx = i;
                if (!isBuffTab)
                {
                    CreateThemedButton(row.transform, "▲", 0.67f, 0.12f, 0.76f, 0.88f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 8)
                        .onClick.AddListener(() => { _world.MoveMacroAttack(idx, -1); RefreshAutoConfigModal(); });
                    CreateThemedButton(row.transform, "▼", 0.77f, 0.12f, 0.86f, 0.88f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 8)
                        .onClick.AddListener(() => { _world.MoveMacroAttack(idx, 1); RefreshAutoConfigModal(); });
                    CreateThemedButton(row.transform, "X", 0.87f, 0.12f, 0.97f, 0.88f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 8)
                        .onClick.AddListener(() => { _world.RemoveMacroAttackAt(idx); RefreshAutoConfigModal(); });
                }
                else
                {
                    CreateThemedButton(row.transform, "REMOVE", 0.73f, 0.12f, 0.97f, 0.88f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 8)
                        .onClick.AddListener(() => { _world.RemoveMacroBuffAt(idx); RefreshAutoConfigModal(); });
                }
            }
        }

        private void AddConfigRow(string label, string valText, float y0, float y1, Action onTap, bool highlight)
        {
            var row = CreateOrnateSlot("CfgRow", _autoConfigBody, 0.04f, y0, 0.96f, y1, highlight);
            CreateNormText(row.transform, label, 0.04f, 0.10f, 0.66f, 0.90f, 13, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 16);
            var b = CreateThemedButton(row.transform, valText, 0.70f, 0.14f, 0.96f, 0.86f,
                highlight ? SilkroadTheme.GoldButtonSprite : SilkroadTheme.DarkButtonSprite,
                highlight ? new Color(0.10f, 0.07f, 0.03f) : SilkroadTheme.MutedText, out _, 12);
            b.onClick.AddListener(() => { onTap?.Invoke(); RefreshAutoConfigModal(); });
            _autoConfigDynamic.Add(row);
        }

        #endregion

        #region 4. Clean JOB SRO World Map Window (Full Edge-to-Edge + Purple Unique Pins + 4 Slim Bottom Buttons)

        private void BuildZoneMapModal()
        {
            _zoneMapModal = CreateNormBox("ZoneMapModal", _modalCanvasRoot, 0.12f, 0.08f, 0.88f, 0.92f, Color.white);
            var zmImg = _zoneMapModal.GetComponent<Image>();
            zmImg.sprite = SilkroadTheme.BlackSilverFrameSprite ?? SilkroadTheme.OrnatePanelSprite;
            zmImg.type = Image.Type.Sliced;
            zmImg.raycastTarget = true;

            var hdrBox = CreateNormBox("MapHdr", _zoneMapModal.transform, 0.008f, 0.925f, 0.992f, 0.990f, new Color(0.06f, 0.08f, 0.12f, 0.92f));
            var zHdr = CreateNormText(hdrBox.transform, "World Map", 0.03f, 0.05f, 0.80f, 0.95f, 14, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, 10, 16);
            AttachWindowDrag(zHdr, _zoneMapModal);
            CreateThemedButton(_zoneMapModal.transform, "X", 0.935f, 0.932f, 0.986f, 0.984f, SilkroadTheme.RedButtonSprite, Color.white, out _, 10)
                .onClick.AddListener(() => _zoneMapModal.SetActive(false));

            // Full edge-to-edge map container (zero bulky sidebar!)
            var mapHost = CreateNormBox("MapHost", _zoneMapModal.transform, 0.015f, 0.095f, 0.985f, 0.916f, new Color(0.04f, 0.05f, 0.08f, 0.92f));
            var sqGo = CreateNormBox("MapAspectBox", mapHost.transform, 0f, 0f, 1f, 1f, Color.clear);
            _mapSquareFrame = sqGo.GetComponent<RectTransform>();
            _mapAspectFitter = sqGo.AddComponent<AspectRatioFitter>();
            _mapAspectFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            _mapAspectFitter.aspectRatio = 1024f / 768f;

            var mapTexGo = new GameObject("MapTex", typeof(RectTransform), typeof(RawImage));
            mapTexGo.transform.SetParent(sqGo.transform, false);
            var mtRt = mapTexGo.GetComponent<RectTransform>();
            mtRt.anchorMin = Vector2.zero; mtRt.anchorMax = Vector2.one;
            mtRt.offsetMin = Vector2.zero; mtRt.offsetMax = Vector2.zero;
            _mapBgRaw = mapTexGo.GetComponent<RawImage>();
            _mapBgRaw.color = new Color(0.22f, 0.20f, 0.16f, 1f);
            _mapBgRaw.raycastTarget = true;
            _mapBgImage = null;

            var click = mapTexGo.AddComponent<MapSurfaceClickHandler>();
            click.MapRect = _mapSquareFrame;
            click.OnPanDeltaNorm = delta =>
            {
                if (_mapZoom <= 1.01f) return;
                float span = 1f / _mapZoom;
                _mapCenterUv.x = Mathf.Clamp(_mapCenterUv.x + delta.x * span, span * 0.5f, 1f - span * 0.5f);
                _mapCenterUv.y = Mathf.Clamp(_mapCenterUv.y + delta.y * span, span * 0.5f, 1f - span * 0.5f);
                if (_mapBgRaw != null) _mapBgRaw.uvRect = GetMapUvRect();
                UpdateZoneMapPlayerMarker();
                if (Time.unscaledTime >= _mapRebuildNextTime)
                {
                    _mapRebuildNextTime = Time.unscaledTime + 0.06f;
                    RefreshZoneMapModal();
                }
            };
            click.OnGestureEnd = () => RefreshZoneMapModal();
            click.OnPinchZoom = (factor, anchorScreenUv) =>
            {
                SetMapZoom(_mapZoom * factor, anchorScreenUv);
            };
            click.OnNormalizedClick = localUv =>
            {
                if (_mapTab == "world") return;
                Vector2 worldUv = LocalToFullMapUv(localUv);
                bool isDw = _mapTab == "donwhang";
                float wx = Mathf.Lerp(isDw ? DwMapMinX : TownMapMinX, isDw ? DwMapMaxX : TownMapMaxX, worldUv.x);
                float wz = Mathf.Lerp(isDw ? DwMapMinZ : TownMapMinZ, isDw ? DwMapMaxZ : TownMapMaxZ, worldUv.y);
                _zoneMapModal.SetActive(false);
                _world.StartAutoWalk(wx, wz, $"({wx:F0}, {wz:F0})");
            };

            // Crisp fixed 24x24 yellow player arrow
            var markerGo = new GameObject("PlayerArrow");
            markerGo.transform.SetParent(sqGo.transform, false);
            _mapPlayerMarker = markerGo.AddComponent<Image>();
            _mapPlayerMarker.sprite = SilkroadTheme.PlayerArrowSprite;
            _mapPlayerMarker.color = SilkroadTheme.GoldBright;
            _mapPlayerMarker.raycastTarget = false;
            var mrt = _mapPlayerMarker.rectTransform;
            mrt.anchorMin = new Vector2(0.5f, 0.5f);
            mrt.anchorMax = new Vector2(0.5f, 0.5f);
            mrt.pivot = new Vector2(0.5f, 0.5f);
            mrt.sizeDelta = new Vector2(24f, 24f);
            mrt.anchoredPosition = Vector2.zero;

            // Keep _mapSidebarArea null (edge-to-edge map mode)
            _mapSidebarArea = null;

            // Quick [-] [+] Zoom pills tucked neatly top-right of map viewport
            CreateThemedButton(_zoneMapModal.transform, "−", 0.878f, 0.842f, 0.926f, 0.902f,
                SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.DarkButtonSprite, Color.white, out _, 13)
                .onClick.AddListener(() => SetMapZoom(_mapZoom - 0.5f, new Vector2(0.5f, 0.5f)));
            CreateThemedButton(_zoneMapModal.transform, "+", 0.932f, 0.842f, 0.980f, 0.902f,
                SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 13)
                .onClick.AddListener(() => SetMapZoom(_mapZoom + 0.5f, new Vector2(0.5f, 0.5f)));

            // Bottom slim strip: [Mini] [Jangan] [Donwhang] [World] [Reverse] [Center]
            var bMini = CreateThemedButton(_zoneMapModal.transform, "Mini", 0.025f, 0.018f, 0.145f, 0.078f,
                SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.DarkButtonSprite, Color.white, out _, 9);
            _mapTabMobImg = bMini.GetComponent<Image>();
            bMini.onClick.AddListener(() => { _mapTab = "monsters"; _mapZoom = 1f; _mapCenterUv = new Vector2(0.5f, 0.5f); RefreshZoneMapModal(); });

            var bTown = CreateThemedButton(_zoneMapModal.transform, "Jangan", 0.158f, 0.018f, 0.305f, 0.078f,
                SilkroadTheme.SlotSilverSelSprite ?? SilkroadTheme.TabActiveSprite, SilkroadTheme.GoldBright, out _, 9);
            _mapTabNpcImg = bTown.GetComponent<Image>();
            bTown.onClick.AddListener(() => { _mapTab = "npcs"; _mapZoom = 1f; _mapCenterUv = new Vector2(0.5f, 0.5f); RefreshZoneMapModal(); });

            var bDw = CreateThemedButton(_zoneMapModal.transform, "Donwhang", 0.318f, 0.018f, 0.485f, 0.078f,
                SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.DarkButtonSprite, Color.white, out _, 9);
            _mapTabDwImg = bDw.GetComponent<Image>();
            bDw.onClick.AddListener(() => { _mapTab = "donwhang"; _mapZoom = 1f; _mapCenterUv = new Vector2(0.5f, 0.5f); RefreshZoneMapModal(); });

            var bWorld = CreateThemedButton(_zoneMapModal.transform, "World", 0.498f, 0.018f, 0.628f, 0.078f,
                SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.DarkButtonSprite, Color.white, out _, 9);
            _mapTabWorldImg = bWorld.GetComponent<Image>();
            bWorld.onClick.AddListener(() => { _mapTab = "world"; _mapZoom = 1f; _mapCenterUv = new Vector2(0.5f, 0.5f); RefreshZoneMapModal(); });

            CreateThemedButton(_zoneMapModal.transform, "Reverse", 0.641f, 0.018f, 0.805f, 0.078f,
                SilkroadTheme.DarkButtonSprite, new Color(0.55f, 0.90f, 1.0f), out _, 10)
                .onClick.AddListener(ToggleReverseDrawer);

            CreateThemedButton(_zoneMapModal.transform, "Center", 0.80f, 0.018f, 0.97f, 0.078f,
                SilkroadTheme.BtnGoldSlimSprite ?? SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 10)
                .onClick.AddListener(() =>
                {
                    if (_world != null)
                    {
                        float pu = _mapTab == "world"
                            ? Mathf.InverseLerp(ParchMinGx, ParchMaxGx, (_world.SelfPosition.x + 38880f) / 288f)
                            : _mapTab == "donwhang"
                                ? Mathf.InverseLerp(DwMapMinX, DwMapMaxX, _world.SelfPosition.x)
                                : Mathf.InverseLerp(TownMapMinX, TownMapMaxX, _world.SelfPosition.x);
                        float pv = _mapTab == "world"
                            ? Mathf.InverseLerp(ParchMinGz, ParchMaxGz, (_world.SelfPosition.z + 26496f) / 288f)
                            : _mapTab == "donwhang"
                                ? Mathf.InverseLerp(DwMapMinZ, DwMapMaxZ, _world.SelfPosition.z)
                                : Mathf.InverseLerp(TownMapMinZ, TownMapMaxZ, _world.SelfPosition.z);
                        _mapCenterUv = new Vector2(pu, pv);
                        ClampMapCenter();
                        RefreshZoneMapModal();
                        ShowToast($"Centered on {_world.SelfPosition.x:0}, {_world.SelfPosition.z:0}");
                    }
                });

            // Reverse Return Scroll Quick-Picker Drawer (hidden by default)
            _mapRevDrawer = CreateOrnatePanel("MapRevDrawer", _zoneMapModal.transform, 0.60f, 0.10f, 0.975f, 0.82f, false);
            CreateNormText(_mapRevDrawer.transform, "REVERSE RETURN POINTS", 0.04f, 0.91f, 0.86f, 0.985f, 9, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 11);
            CreateThemedButton(_mapRevDrawer.transform, "X", 0.86f, 0.918f, 0.97f, 0.980f, SilkroadTheme.RedButtonSprite, Color.white, out _, 8)
                .onClick.AddListener(() => _mapRevDrawer.SetActive(false));
            _mapRevDrawer.SetActive(false);

            // Compact Reverse Teleport Confirmation Bar (slides over bottom inside map modal)
            _mapRevConfirmBar = CreateOrnatePanel("MapRevConfirm", _zoneMapModal.transform, 0.06f, 0.095f, 0.94f, 0.195f, false);
            _mapRevConfirmText = CreateNormText(_mapRevConfirmBar.transform, "Reverse Teleport?", 0.03f, 0.10f, 0.66f, 0.90f, 10, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 12);
            CreateThemedButton(_mapRevConfirmBar.transform, "REVERSE", 0.68f, 0.16f, 0.825f, 0.84f,
                SilkroadTheme.BtnGoldSlimSprite ?? SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 9)
                .onClick.AddListener(() =>
                {
                    _mapRevConfirmBar.SetActive(false);
                    if (_mapRevDrawer != null) _mapRevDrawer.SetActive(false);
                    if (_world != null && _world.TryReverseTeleport(_pendingRevPresetId, _pendingRevLabel))
                        _zoneMapModal.SetActive(false);
                });
            CreateThemedButton(_mapRevConfirmBar.transform, "CANCEL", 0.838f, 0.16f, 0.975f, 0.84f,
                SilkroadTheme.RedButtonSprite, Color.white, out _, 9)
                .onClick.AddListener(() => _mapRevConfirmBar.SetActive(false));
            _mapRevConfirmBar.SetActive(false);

            _zoneMapModal.SetActive(false);
        }

        private void ToggleZoneMapModal()
        {
            if (_zoneMapModal == null) return;
            bool next = !_zoneMapModal.activeSelf;
            CloseOtherModals(next ? _zoneMapModal : null);
            _zoneMapModal.SetActive(next);
            if (next)
            {
                EnsureZoneMapSpritesAsync();
                RefreshZoneMapModal();
            }
        }

        private async void EnsureZoneMapSpritesAsync()
        {
            if (_cache == null) return;
            if (_janganTownMapSprite == null)
                _janganTownMapSprite = await _cache.LoadSpriteAsync("ui/sro_ui/v36_jangan_worldmap.jpg")
                                    ?? await _cache.LoadSpriteAsync("map_unity/jangan_town.jpg");
            if (_worldParchmentSprite == null)
                _worldParchmentSprite = await _cache.LoadSpriteAsync("map_unity/world_parchment.jpg");
            if (_donwhangMapSprite == null)
                _donwhangMapSprite = await _cache.LoadSpriteAsync("map_unity/donwhang.jpg");
            if (_zoneMapModal != null && _zoneMapModal.activeSelf)
                ApplyZoneMapTexture();
        }

        private void SetMapZoom(float nextZoom, Vector2 anchorLocalUv)
        {
            float prevZoom = _mapZoom;
            _mapZoom = Mathf.Clamp(nextZoom, 1.0f, 3.5f);
            if (Mathf.Abs(_mapZoom - prevZoom) < 0.001f) return;
            Vector2 worldAtAnchor = LocalToFullMapUv(anchorLocalUv, prevZoom, _mapCenterUv);
            float newSpan = 1f / _mapZoom;
            _mapCenterUv.x = worldAtAnchor.x - (anchorLocalUv.x - 0.5f) * newSpan;
            _mapCenterUv.y = worldAtAnchor.y - (anchorLocalUv.y - 0.5f) * newSpan;
            ClampMapCenter();
            if (_mapBgRaw != null) _mapBgRaw.uvRect = GetMapUvRect();
            UpdateZoneMapPlayerMarker();
            if (Time.unscaledTime >= _mapRebuildNextTime)
            {
                _mapRebuildNextTime = Time.unscaledTime + 0.06f;
                RefreshZoneMapModal();
            }
        }

        private void ClampMapCenter()
        {
            float half = 0.5f / Mathf.Max(1f, _mapZoom);
            _mapCenterUv.x = Mathf.Clamp(_mapCenterUv.x, half, 1f - half);
            _mapCenterUv.y = Mathf.Clamp(_mapCenterUv.y, half, 1f - half);
        }

        private Rect GetMapUvRect()
        {
            float span = 1f / Mathf.Max(1f, _mapZoom);
            return new Rect(_mapCenterUv.x - span * 0.5f, _mapCenterUv.y - span * 0.5f, span, span);
        }

        private Vector2 LocalToFullMapUv(Vector2 localUv) => LocalToFullMapUv(localUv, _mapZoom, _mapCenterUv);

        private static Vector2 LocalToFullMapUv(Vector2 localUv, float zoom, Vector2 center)
        {
            float span = 1f / Mathf.Max(1f, zoom);
            return new Vector2(
                Mathf.Clamp01(center.x + (localUv.x - 0.5f) * span),
                Mathf.Clamp01(center.y + (localUv.y - 0.5f) * span));
        }

        private bool ProjectFullUvToView(float fullU, float fullV, out float viewU, out float viewV)
        {
            Rect uv = GetMapUvRect();
            viewU = (fullU - uv.xMin) / uv.width;
            viewV = (fullV - uv.yMin) / uv.height;
            return viewU >= 0.01f && viewU <= 0.99f && viewV >= 0.01f && viewV <= 0.99f;
        }

        private void OpenReverseConfirm(string presetId, string label, float x, float z)
        {
            _pendingRevPresetId = presetId;
            _pendingRevLabel = label;
            if (_mapRevConfirmText != null)
                _mapRevConfirmText.text = $"Reverse Teleport to {label} ({x:0}, {z:0})";
            if (_mapRevConfirmBar != null)
            {
                _mapRevConfirmBar.SetActive(true);
                _mapRevConfirmBar.transform.SetAsLastSibling();
            }
        }

        public void OpenReverseDrawerOnMap()
        {
            if (_zoneMapModal == null) return;
            CloseOtherModals(_zoneMapModal);
            _zoneMapModal.SetActive(true);
            _zoneMapModal.transform.SetAsLastSibling();
            _mapZoom = 1f;
            _mapCenterUv = new Vector2(0.5f, 0.5f);
            if (_world != null && string.Equals(_world.ZoneId, "donwhang_province", StringComparison.OrdinalIgnoreCase))
                _mapTab = "donwhang";
            else
                _mapTab = "monsters";
            RefreshZoneMapModal();
            if (_mapRevDrawer != null)
            {
                _mapRevDrawer.SetActive(false);
                ToggleReverseDrawer();
            }
        }

        private void ToggleReverseDrawer()
        {
            if (_mapRevDrawer == null) return;
            bool next = !_mapRevDrawer.activeSelf;
            _mapRevDrawer.SetActive(next);
            if (!next) return;
            _mapRevDrawer.transform.SetAsLastSibling();

            // Rebuild dynamic reverse landmark entries
            for (int i = _mapRevDrawer.transform.childCount - 1; i >= 0; i--)
            {
                var ch = _mapRevDrawer.transform.GetChild(i);
                if (ch.name.StartsWith("RevItem_", StringComparison.Ordinal))
                    Destroy(ch.gameObject);
            }

            var pts = new List<(string lbl, string preset, float x, float z, Color col)>();
            if (_world != null && _world.HasLastRecall)
                pts.Add(("Last Recall Point", "return_town", _world.LastRecallPos.x, _world.LastRecallPos.z, new Color(0.52f, 0.92f, 1f)));
            if (_world != null && _world.HasLastDeath)
                pts.Add(("Last Death Point", "return_town", _world.LastDeathPos.x, _world.LastDeathPos.z, new Color(1f, 0.45f, 0.45f)));
            pts.Add(("Jangan Town Center", "jangan", 9653f, 1610f, SilkroadTheme.GoldBright));
            pts.Add(("Donwhang Town", "donwhang", 5330f, 3093f, new Color(1f, 0.84f, 0.42f)));
            pts.Add(("Tarim Basin (DW)", "tarim_basin", 3485f, 688f, SilkroadTheme.IvoryText));
            pts.Add(("Southern Plains", "southern_plains", 10157f, 878f, SilkroadTheme.IvoryText));
            pts.Add(("Bandit Stronghold", "bandit_stronghold", 7316f, 145f, SilkroadTheme.IvoryText));
            pts.Add(("South Gate", "jangan", 9650f, 1295f, SilkroadTheme.IvoryText));
            pts.Add(("North Gate", "jangan", 9650f, 1875f, SilkroadTheme.IvoryText));
            pts.Add(("West Gate", "jangan", 9360f, 1600f, SilkroadTheme.IvoryText));
            pts.Add(("East Gate", "jangan", 9940f, 1600f, SilkroadTheme.IvoryText));
            pts.Add(("Tiger Mtn / Uniques", "bandit_stronghold", 8420f, 1590f, new Color(0.88f, 0.62f, 1f)));

            float rowH = 0.86f / Mathf.Max(1, pts.Count);
            for (int i = 0; i < pts.Count; i++)
            {
                var pt = pts[i];
                float y1 = 0.89f - i * rowH;
                var b = CreateThemedButton(_mapRevDrawer.transform, pt.lbl, 0.04f, y1 - rowH + 0.010f, 0.96f, y1,
                    SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.DarkButtonSprite, pt.col, out _, 9);
                b.gameObject.name = $"RevItem_{i}";
                var pCopy = pt;
                b.onClick.AddListener(() => OpenReverseConfirm(pCopy.preset, pCopy.lbl, pCopy.x, pCopy.z));
            }
        }

        private void ApplyZoneMapTexture()
        {
            if (_mapAspectFitter == null) return;
            Sprite useMap;
            if (_mapTab == "world")
            {
                _mapAspectFitter.aspectRatio = 3f; // 1024x341 parchment
                useMap = _worldParchmentSprite;
            }
            else if (_mapTab == "donwhang")
            {
                _mapAspectFitter.aspectRatio = 1024f / 973f;
                useMap = _donwhangMapSprite ?? _janganTownMapSprite;
            }
            else
            {
                _mapAspectFitter.aspectRatio = SilkroadTheme.JanganWorldMapSprite != null ? (1024f / 768f) : 1f;
                useMap = SilkroadTheme.JanganWorldMapSprite != null ? SilkroadTheme.JanganWorldMapSprite : _janganTownMapSprite;
            }
            if (_mapBgRaw != null)
            {
                if (useMap != null && useMap.texture != null)
                {
                    _mapBgRaw.texture = useMap.texture;
                    _mapBgRaw.color = Color.white;
                    _mapBgRaw.uvRect = GetMapUvRect();
                }
            }
            else if (_mapBgImage != null && useMap != null)
            {
                _mapBgImage.sprite = useMap;
                _mapBgImage.color = Color.white;
            }
        }

        private void RefreshZoneMapModal()
        {
            foreach (var g in _mapDynamic) Destroy(g);
            _mapDynamic.Clear();

            if (_mapTabMobImg != null) _mapTabMobImg.sprite = _mapTab == "monsters" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;
            if (_mapTabNpcImg != null) _mapTabNpcImg.sprite = _mapTab == "npcs" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;
            if (_mapTabDwImg != null) _mapTabDwImg.sprite = _mapTab == "donwhang" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;
            if (_mapTabWorldImg != null) _mapTabWorldImg.sprite = _mapTab == "world" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;

            ApplyZoneMapTexture();

            MapPinDef[] list = _mapTab == "npcs"
                ? GameCatalogs.JanganNpcPins
                : _mapTab == "world"
                    ? GameCatalogs.WorldZones
                    : GameCatalogs.JanganMonsterPins;

            if (_mapSidebarArea != null)
            {
                int n = Mathf.Min(10, list.Length);
                float h = Mathf.Min(0.11f, 0.96f / Mathf.Max(1, n));
                for (int i = 0; i < n; i++)
                {
                    var pin = list[i];
                    float y1 = 0.98f - i * h;
                    string txt = pin.Kind == "monster" ? $"{pin.Label} (Lv.{pin.Level})" : pin.Label;
                    Sprite sp = pin.Kind == "npc" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.DarkButtonSprite;
                    Color fg = pin.Kind == "npc" ? SilkroadTheme.NpcGreen : pin.Kind == "zone" ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText;
                    var b = CreateThemedButton(_mapSidebarArea, txt, 0.02f, y1 - h + 0.008f, 0.98f, y1, sp, fg, out _, 11);
                    var pCopy = pin;
                    b.onClick.AddListener(() =>
                    {
                        if (pCopy.Kind == "zone" && !string.Equals(pCopy.Id, "jangan_province", StringComparison.OrdinalIgnoreCase))
                        {
                            ShowToast($"{pCopy.Label} — use Jangan Gate TP");
                            return;
                        }
                        _zoneMapModal.SetActive(false);
                        _world.StartAutoWalk(pCopy.X, pCopy.Z, pCopy.Label);
                    });
                    _mapDynamic.Add(b.gameObject);
                }
            }

            if (_mapTab == "world")
            {
                // Parchment sector pins for Jangan, Donwhang, Hotan, Samarkand, Constantinople
                (string name, float gx, float gz)[] cityPins =
                {
                    ("Jangan", 167.85f, 99.09f),
                    ("Donwhang", 153.07f, 102.77f),
                    ("Hotan", 135.86f, 93.55f),
                    ("Samarkand", 107.99f, 107.05f),
                    ("Constantinople", 79.24f, 105.22f)
                };
                for (int i = 0; i < cityPins.Length; i++)
                {
                    var cp = cityPins[i];
                    float u = Mathf.Clamp(Mathf.InverseLerp(ParchMinGx, ParchMaxGx, cp.gx), 0.04f, 0.96f);
                    float v = Mathf.Clamp(Mathf.InverseLerp(ParchMinGz, ParchMaxGz, cp.gz), 0.08f, 0.92f);
                    AddSquareMapPin(cp.name, u, v, cp.name == "Jangan" ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, 0.018f, () =>
                    {
                        if (cp.name == "Jangan") { _mapTab = "monsters"; _mapZoom = 1f; _mapCenterUv = new Vector2(0.5f, 0.5f); RefreshZoneMapModal(); }
                        else if (cp.name == "Donwhang") { _mapTab = "donwhang"; _mapZoom = 1f; _mapCenterUv = new Vector2(0.5f, 0.5f); RefreshZoneMapModal(); }
                        else ShowToast($"{cp.name} — use Jangan Gate TP");
                    });
                }
            }
            else if (_mapTab == "donwhang")
            {
                // Real Donwhang pins (compact crisp dots!)
                for (int i = 0; i < GameCatalogs.DonwhangMonsterPins.Length; i++)
                {
                    var pin = GameCatalogs.DonwhangMonsterPins[i];
                    float u = Mathf.Clamp(Mathf.InverseLerp(DwMapMinX, DwMapMaxX, pin.X), 0.03f, 0.97f);
                    float v = Mathf.Clamp(Mathf.InverseLerp(DwMapMinZ, DwMapMaxZ, pin.Z), 0.03f, 0.97f);
                    var pCopy = pin;
                    AddSquareMapPin(pin.Id, u, v, new Color(0.96f, 0.22f, 0.20f, 0.98f), 0.012f,
                        () => OpenReverseConfirm("donwhang", pCopy.Label, pCopy.X, pCopy.Z));
                }
                for (int i = 0; i < GameCatalogs.DonwhangNpcPins.Length; i++)
                {
                    var pin = GameCatalogs.DonwhangNpcPins[i];
                    float u = Mathf.Clamp(Mathf.InverseLerp(DwMapMinX, DwMapMaxX, pin.X), 0.03f, 0.97f);
                    float v = Mathf.Clamp(Mathf.InverseLerp(DwMapMinZ, DwMapMaxZ, pin.Z), 0.03f, 0.97f);
                    var pCopy = pin;
                    AddSquareMapPin(pin.Id, u, v, new Color(0.24f, 0.94f, 0.46f, 0.98f), 0.011f,
                        () => { _zoneMapModal.SetActive(false); _world.StartAutoWalk(pCopy.X, pCopy.Z, pCopy.Label); });
                }
                (string label, float x, float z, Color col)[] dwLm =
                {
                    ("Donwhang Town", 5330f, 3093f, SilkroadTheme.GoldBright),
                    ("Tarim Basin", 3485f, 688f, new Color(1f, 0.78f, 0.56f)),
                    ("Kya-Twee Den", 4082f, -136f, new Color(1f, 0.78f, 0.56f)),
                    ("Old Land of Huns", 6740f, 3308f, SilkroadTheme.IvoryText),
                };
                for (int i = 0; i < dwLm.Length; i++)
                {
                    var lm = dwLm[i];
                    float lu = Mathf.Clamp(Mathf.InverseLerp(DwMapMinX, DwMapMaxX, lm.x), 0.08f, 0.92f);
                    float lv = Mathf.Clamp(Mathf.InverseLerp(DwMapMinZ, DwMapMaxZ, lm.z), 0.05f, 0.95f);
                    if (!ProjectFullUvToView(lu, lv, out float vu, out float vv)) continue;
                    var lbl = CreateNormText(_mapSquareFrame, lm.label, vu - 0.12f, vv - 0.028f, vu + 0.12f, vv + 0.028f,
                        9, lm.col, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 11);
                    SilkroadTheme.ApplyHudTextStyle(lbl, true);
                    _mapDynamic.Add(lbl.gameObject);
                }
            }
            else
            {
                // Run #39 Bug 9a: Crisp small dots so green NPC markers NEVER blob/overlap over gate names!
                AddWorldPinsOnTownMap(GameCatalogs.JanganMonsterPins, new Color(0.96f, 0.22f, 0.20f, 0.98f), 0.012f);
                AddWorldPinsOnTownMap(GameCatalogs.JanganNpcPins, new Color(0.24f, 0.94f, 0.46f, 0.98f), 0.011f);

                // Crisp Jangan landmark labels
                (string label, float x, float z, Color col)[] landmarks =
                {
                    ("Jangan Town", 9650f, 1615f, SilkroadTheme.GoldBright),
                    ("South Gate", 9650f, 1295f, SilkroadTheme.IvoryText),
                    ("North Gate", 9650f, 1875f, SilkroadTheme.IvoryText),
                    ("West Gate", 9360f, 1600f, SilkroadTheme.IvoryText),
                    ("East Gate", 9940f, 1600f, SilkroadTheme.IvoryText),
                    ("Mangyang Field", 10200f, 1815f, new Color(1f, 0.72f, 0.56f, 1f)),
                    ("Tiger Mtn Path", 8420f, 1590f, new Color(1f, 0.72f, 0.56f, 1f)),
                    ("River / Ferry", 9940f, 760f, new Color(0.56f, 0.86f, 1f, 1f)),
                };
                for (int i = 0; i < landmarks.Length; i++)
                {
                    var lm = landmarks[i];
                    float lu = Mathf.Clamp(Mathf.InverseLerp(TownMapMinX, TownMapMaxX, lm.x), 0.08f, 0.92f);
                    float lv = Mathf.Clamp(Mathf.InverseLerp(TownMapMinZ, TownMapMaxZ, lm.z), 0.05f, 0.95f);
                    if (!ProjectFullUvToView(lu, lv, out float vu, out float vv)) continue;
                    var lbl = CreateNormText(_mapSquareFrame, lm.label, vu - 0.12f, vv - 0.028f, vu + 0.12f, vv + 0.028f,
                        9, lm.col, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 11);
                    SilkroadTheme.ApplyHudTextStyle(lbl, true);
                    _mapDynamic.Add(lbl.gameObject);
                }

                // Purple Unique spawn pins + live countdown labels directly on the World Map!
                if (_world != null && _world.HasLastRecall)
                {
                    float ru = Mathf.Clamp(Mathf.InverseLerp(TownMapMinX, TownMapMaxX, _world.LastRecallPos.x), 0.04f, 0.96f);
                    float rv = Mathf.Clamp(Mathf.InverseLerp(TownMapMinZ, TownMapMaxZ, _world.LastRecallPos.z), 0.04f, 0.96f);
                    float rx = _world.LastRecallPos.x, rz = _world.LastRecallPos.z;
                    AddSquareMapPin("LastRecall", ru, rv, new Color(0.32f, 0.88f, 1f, 0.98f), 0.024f,
                        () => OpenReverseConfirm("return_town", "Last Recall Point", rx, rz));
                }
                if (_world != null && _world.HasLastDeath)
                {
                    float du = Mathf.Clamp(Mathf.InverseLerp(TownMapMinX, TownMapMaxX, _world.LastDeathPos.x), 0.04f, 0.96f);
                    float dv = Mathf.Clamp(Mathf.InverseLerp(TownMapMinZ, TownMapMaxZ, _world.LastDeathPos.z), 0.04f, 0.96f);
                    float dx = _world.LastDeathPos.x, dz = _world.LastDeathPos.z;
                    AddSquareMapPin("LastDeath", du, dv, new Color(1f, 0.30f, 0.30f, 0.98f), 0.024f,
                        () => OpenReverseConfirm("return_town", "Last Death Point", dx, dz));
                }
                if (_world != null && _world.UniqueTimers != null && _world.UniqueTimers.Count > 0)
                {
                    double nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    for (int i = 0; i < _world.UniqueTimers.Count; i++)
                    {
                        var uq = _world.UniqueTimers[i];
                        if (uq == null) continue;
                        if (!string.IsNullOrEmpty(uq.zoneId) && !uq.zoneId.ToLowerInvariant().Contains("jangan")) continue;
                        float uu = Mathf.Clamp(Mathf.InverseLerp(TownMapMinX, TownMapMaxX, uq.x), 0.06f, 0.94f);
                        float uv = Mathf.Clamp(Mathf.InverseLerp(TownMapMinZ, TownMapMaxZ, uq.z), 0.06f, 0.94f);
                        if (!ProjectFullUvToView(uu, uv, out float vu, out float vv)) continue;
                        string uName = GameCatalogs.FormatItemName(uq.monsterId ?? "Unique");
                        string cdStr;
                        if (uq.live) cdStr = "<color=#ff6666>ALIVE!</color>";
                        else
                        {
                            long remSec = (long)Math.Max(0, (uq.spawnAtMs - nowMs) / 1000.0);
                            cdStr = remSec >= 60 ? $"{remSec / 60}m {remSec % 60:00}s" : $"{remSec}s";
                        }
                        var pinGo = CreateNormBox($"UqPin_{i}", _mapSquareFrame, vu - 0.025f, vv - 0.025f, vu + 0.025f, vv + 0.025f, Color.white);
                        var pImg = pinGo.GetComponent<Image>();
                        pImg.sprite = SilkroadTheme.UniquePinSprite ?? SilkroadTheme.CrispCircleSprite;
                        if (SilkroadTheme.UniquePinSprite == null) pImg.color = new Color(0.75f, 0.30f, 1f, 1f);
                        pImg.preserveAspect = true;
                        pImg.raycastTarget = true;
                        float wx = uq.x, wz = uq.z; string lblTxt = uName;
                        pinGo.AddComponent<Button>().onClick.AddListener(() => { _zoneMapModal.SetActive(false); _world.StartAutoWalk(wx, wz, lblTxt); });
                        var uLbl = CreateNormText(_mapSquareFrame, $"<color=#e09eff>{uName}</color>\n{cdStr}",
                            vu - 0.11f, vv - 0.075f, vu + 0.11f, vv - 0.022f, 7, Color.white, TextAnchor.UpperCenter, FontStyle.Bold, 5, 9);
                        uLbl.supportRichText = true;
                        SilkroadTheme.ApplyHudTextStyle(uLbl, true);
                        _mapDynamic.Add(pinGo);
                        _mapDynamic.Add(uLbl.gameObject);
                    }
                }
            }

            UpdateZoneMapPlayerMarker();
        }

        private void AddWorldPinsOnTownMap(MapPinDef[] pins, Color col, float halfSize)
        {
            for (int i = 0; i < pins.Length; i++)
            {
                var pin = pins[i];
                float u = Mathf.Clamp(Mathf.InverseLerp(TownMapMinX, TownMapMaxX, pin.X), 0.03f, 0.97f);
                float v = Mathf.Clamp(Mathf.InverseLerp(TownMapMinZ, TownMapMaxZ, pin.Z), 0.03f, 0.97f);
                var pCopy = pin;
                AddSquareMapPin(pin.Id, u, v, col, halfSize, () =>
                {
                    _zoneMapModal.SetActive(false);
                    _world.StartAutoWalk(pCopy.X, pCopy.Z, pCopy.Label);
                });
            }
        }

        private void AddSquareMapPin(string id, float u, float v, Color col, float halfSize, Action onTap)
        {
            if (!ProjectFullUvToView(u, v, out float vu, out float vv)) return;
            // Parent zone + AspectRatioFitter guarantees circular pin NEVER stretches into an oval
            var holder = CreateNormBox("PinZone_" + id, _mapSquareFrame, vu - halfSize, vv - halfSize, vu + halfSize, vv + halfSize, Color.clear);
            var dotGo = CreateNormBox("Pin_" + id, holder.transform, 0f, 0f, 1f, 1f, col);
            var img = dotGo.GetComponent<Image>();
            img.sprite = SilkroadTheme.CrispCircleSprite;
            img.raycastTarget = true;
            var asp = dotGo.AddComponent<AspectRatioFitter>();
            asp.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            asp.aspectRatio = 1f;
            var rim = CreateNormBox("Rim", dotGo.transform, -0.14f, -0.14f, 1.14f, 1.14f, new Color(0.08f, 0.06f, 0.03f, 0.92f)).GetComponent<Image>();
            rim.sprite = SilkroadTheme.ThinRingSprite;
            var btn = dotGo.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onTap?.Invoke());
            _mapDynamic.Add(holder);
        }

        private void UpdateZoneMapPlayerMarker()
        {
            if (_mapPlayerMarker == null || _world == null) return;
            float u, v;
            if (_mapTab == "world")
            {
                float gx = (_world.SelfPosition.x + 38880f) / 288f;
                float gz = (_world.SelfPosition.z + 26496f) / 288f;
                u = Mathf.Clamp(Mathf.InverseLerp(ParchMinGx, ParchMaxGx, gx), 0.03f, 0.97f);
                v = Mathf.Clamp(Mathf.InverseLerp(ParchMinGz, ParchMaxGz, gz), 0.06f, 0.94f);
            }
            else if (_mapTab == "donwhang")
            {
                u = Mathf.Clamp(Mathf.InverseLerp(DwMapMinX, DwMapMaxX, _world.SelfPosition.x), 0.03f, 0.97f);
                v = Mathf.Clamp(Mathf.InverseLerp(DwMapMinZ, DwMapMaxZ, _world.SelfPosition.z), 0.03f, 0.97f);
            }
            else
            {
                u = Mathf.Clamp(Mathf.InverseLerp(TownMapMinX, TownMapMaxX, _world.SelfPosition.x), 0.03f, 0.97f);
                v = Mathf.Clamp(Mathf.InverseLerp(TownMapMinZ, TownMapMaxZ, _world.SelfPosition.z), 0.03f, 0.97f);
            }
            bool inView = ProjectFullUvToView(u, v, out float vu, out float vv);
            _mapPlayerMarker.gameObject.SetActive(inView);
            if (!inView) return;
            var mrt = _mapPlayerMarker.rectTransform;
            mrt.anchorMin = new Vector2(vu, vv);
            mrt.anchorMax = new Vector2(vu, vv);
            mrt.pivot = new Vector2(0.5f, 0.5f);
            mrt.sizeDelta = new Vector2(24f, 24f);
            mrt.anchoredPosition = Vector2.zero;
            float yaw = _controls != null ? _controls.Yaw : 0f;
            mrt.localRotation = Quaternion.Euler(0f, 0f, -yaw);
            _mapPlayerMarker.transform.SetAsLastSibling();
        }

        #endregion

        #region 5. Settings Modal (Audio / Graphics / Packs v2 / Account)

        private void BuildSettingsModal()
        {
            _settingsModal = CreateOrnatePanel("SettingsModal", _modalCanvasRoot, 0.27f, 0.24f, 0.73f, 0.76f, true);
            var sHdr = CreateOrnateHeader(_settingsModal.transform, "SETTINGS", 0.015f, 0.885f, 0.985f, 0.975f);
            AttachWindowDrag(sHdr, _settingsModal);
            CreateThemedButton(_settingsModal.transform, "X", 0.915f, 0.895f, 0.975f, 0.965f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => { _clearCacheConfirm = false; _settingsModal.SetActive(false); });

            string[] tabs = { "AUDIO", "GRAPHICS", "PACKS", "ACCOUNT" };
            string[] keys = { "audio", "graphics", "packs", "account" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int idx = i;
                string k = keys[i];
                float x0 = 0.03f + i * 0.238f;
                var tb = CreateThemedButton(_settingsModal.transform, tabs[i], x0, 0.77f, x0 + 0.224f, 0.865f,
                    i == 0 ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite, SilkroadTheme.GoldBright, out _, 13);
                _settingsTabImgs[idx] = tb.GetComponent<Image>();
                tb.onClick.AddListener(() =>
                {
                    _settingsTab = k;
                    _clearCacheConfirm = false;
                    if (k == "packs") LoadPacksManifestForSettings();
                    RefreshSettingsModal();
                });
            }

            _settingsBody = CreateOrnateSlot("Body", _settingsModal.transform, 0.03f, 0.05f, 0.97f, 0.74f, false).GetComponent<RectTransform>();
            _settingsModal.SetActive(false);
        }

        private void ToggleSettingsModal()
        {
            if (_settingsModal == null) return;
            bool next = !_settingsModal.activeSelf;
            CloseOtherModals(next ? _settingsModal : null);
            _settingsModal.SetActive(next);
            _clearCacheConfirm = false;
            if (next)
            {
                if (_settingsTab == "packs") LoadPacksManifestForSettings();
                RefreshSettingsModal();
            }
        }

        private async void LoadPacksManifestForSettings()
        {
            if (_cache == null) return;
            _cachedManifest = await _cache.FetchPacksManifestAsync(true);
            if (_settingsModal != null && _settingsModal.activeSelf && _settingsTab == "packs" && !_settingsPackDownloading)
                RefreshSettingsModal();
        }

        private void RefreshSettingsModal()
        {
            foreach (var g in _settingsDynamic) Destroy(g);
            _settingsDynamic.Clear();
            _settingsPackBarFill = null;
            _settingsPackStatus = null;
            _settingsUpdateStatus = null;
            _settingsUpdateBarFill = null;
            _settingsUpdateBtn = null;
            _settingsUpdateBtnText = null;
            if (_world == null) return;

            string[] keys = { "audio", "graphics", "packs", "account" };
            for (int i = 0; i < 4; i++)
                if (_settingsTabImgs[i] != null)
                    _settingsTabImgs[i].sprite = _settingsTab == keys[i] ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;

            if (_settingsTab == "audio")
            {
                AddSettingsRow("Background Music (Jangan)", _world.MusicEnabled ? "ON" : "OFF", 0.64f, 0.86f,
                    () => _world.SetMusicEnabled(!_world.MusicEnabled), _world.MusicEnabled);
                AddSettingsRow("Sound Effects (SFX)", _world.SfxEnabled ? "ON" : "OFF", 0.36f, 0.58f,
                    () => _world.SetSfxEnabled(!_world.SfxEnabled), _world.SfxEnabled);
            }
            else if (_settingsTab == "graphics")
            {
                AddSettingsRow("Low  (30 FPS • 65m cull • 50% FX)", _world.GraphicsQuality == 0 ? "ACTIVE" : "SELECT", 0.855f, 0.975f,
                    () => _world.SetGraphicsQuality(0), _world.GraphicsQuality == 0);
                AddSettingsRow("Medium  (60 FPS • 105m • Full FX)", _world.GraphicsQuality == 1 ? "ACTIVE" : "SELECT", 0.715f, 0.835f,
                    () => _world.SetGraphicsQuality(1), _world.GraphicsQuality == 1);
                AddSettingsRow("High  (60 FPS • 150m • Shadows)", _world.GraphicsQuality == 2 ? "ACTIVE" : "SELECT", 0.575f, 0.695f,
                    () => _world.SetGraphicsQuality(2), _world.GraphicsQuality == 2);
                int hpT = _world.AutoHpThreshold;
                AddSettingsRow($"Auto-Pot HP ({(_world.AutoHpPotEnabled && hpT > 0 ? $"< {hpT}%" : "OFF")})", "CYCLE", 0.435f, 0.555f, () =>
                {
                    int next = (!_world.AutoHpPotEnabled || hpT <= 0) ? 50 : (hpT < 60 ? 70 : (hpT < 80 ? 85 : 0));
                    _world.SetMacroPotions(next > 0, next > 0 ? next : 70, _world.AutoMpPotEnabled, _world.AutoMpThreshold, _world.AutoUniPillEnabled, _world.AutoPetRecoveryEnabled);
                    RefreshSettingsModal();
                }, _world.AutoHpPotEnabled && hpT > 0);
                int mpT = _world.AutoMpThreshold;
                AddSettingsRow($"Auto-Pot MP ({(_world.AutoMpPotEnabled && mpT > 0 ? $"< {mpT}%" : "OFF")})", "CYCLE", 0.295f, 0.415f, () =>
                {
                    int next = (!_world.AutoMpPotEnabled || mpT <= 0) ? 40 : (mpT < 50 ? 60 : (mpT < 70 ? 80 : 0));
                    _world.SetMacroPotions(_world.AutoHpPotEnabled, _world.AutoHpThreshold, next > 0, next > 0 ? next : 60, _world.AutoUniPillEnabled, _world.AutoPetRecoveryEnabled);
                    RefreshSettingsModal();
                }, _world.AutoMpPotEnabled && mpT > 0);
                AddSettingsRow("Hide Other Players' VFX (Anti-Lag)", _world.HideOtherPlayersVfx ? "ON" : "OFF", 0.155f, 0.275f,
                    () => { _world.SetHideOtherPlayersVfx(!_world.HideOtherPlayersVfx); RefreshSettingsModal(); }, _world.HideOtherPlayersVfx);
                AddSettingsRow("Show My Name (Overhead)", _world.ShowMyName ? "ON" : "OFF", 0.015f, 0.135f,
                    () => { _world.SetShowMyName(!_world.ShowMyName); RefreshSettingsModal(); }, _world.ShowMyName);
            }
            else if (_settingsTab == "packs")
            {
                PackInfoDto basePack = FindPack("jangan_full_v5") ?? FindPack("jangan_full_v4");
                string installedBase = _cache != null ? _cache.GetInstalledBasePackLabel() : "None";
                bool baseDone = _cache != null && _cache.HasAnyBasePackInstalled();
                string baseId = basePack != null ? basePack.id : "jangan_full_v5";
                string baseSize = basePack != null ? $"{basePack.sizeBytes / (1024f * 1024f):F1} MB • {basePack.fileCount} files" : "350.0 MB";

                AddPackCard(
                    baseDone ? $"Base: {installedBase} (installed)" : $"Base: Jangan Full Pack v5 ({baseSize})",
                    baseDone ? "INSTALLED" : "DOWNLOAD",
                    0.67f, 0.93f, baseDone,
                    () => StartPackDownloadFromSettings(baseId));

                // Delta Patch card (e.g. ui_patch_v30 ~67 KB)
                PatchInfoDto latestPatch = (_cachedManifest != null && _cachedManifest.patches != null && _cachedManifest.patches.Length > 0)
                    ? _cachedManifest.patches[_cachedManifest.patches.Length - 1]
                    : null;
                if (latestPatch != null)
                {
                    bool pDone = _cache != null && _cache.IsPatchInstalled(latestPatch);
                    string pSize = $"{Mathf.Max(1f, latestPatch.sizeBytes / 1024f):F0} KB • {latestPatch.fileCount} files";
                    AddPackCard($"Delta: {latestPatch.name} ({pSize})", pDone ? "INSTALLED" : "UPDATE",
                        0.37f, 0.63f, pDone,
                        () => StartDeltaPatchFromSettings(latestPatch));
                }
                else
                {
                    bool pDone = _cache != null && _cache.HasStamp(JanganWorldLoader.LatestDeltaStampName);
                    AddPackCard("Delta: vSRO Lobby, Zero-Blur UI, Real Stall/Cow/Camel & Town BGM v36b (~2.3 MB)", pDone ? "INSTALLED" : "UPDATE",
                        0.37f, 0.63f, pDone,
                        async () =>
                        {
                            _cachedManifest = await _cache.FetchPacksManifestAsync(true);
                            if (_cachedManifest?.patches != null && _cachedManifest.patches.Length > 0)
                                StartDeltaPatchFromSettings(_cachedManifest.patches[_cachedManifest.patches.Length - 1]);
                        });
                }

                long bytes = _cache != null ? _cache.GetTotalCacheBytes() : 0;
                var info = CreateNormText(_settingsBody, $"Local Cache: {bytes / (1024f * 1024f):F1} MB  |  Delta-patch ready", 0.04f, 0.22f, 0.58f, 0.33f,
                    12, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 14);
                SilkroadTheme.ApplyHudTextStyle(info, false);
                _settingsDynamic.Add(info.gameObject);

                var clrBtn = CreateThemedButton(_settingsBody, _clearCacheConfirm ? "TAP TO CONFIRM" : "CLEAR CACHE",
                    0.60f, 0.22f, 0.96f, 0.33f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 12);
                clrBtn.onClick.AddListener(() =>
                {
                    if (!_clearCacheConfirm) { _clearCacheConfirm = true; RefreshSettingsModal(); return; }
                    _clearCacheConfirm = false;
                    _cache?.ClearAllCache();
                    ShowToast("Local cache cleared");
                    RefreshSettingsModal();
                });
                _settingsDynamic.Add(clrBtn.gameObject);

                _settingsPackStatus = CreateNormText(_settingsBody, _settingsPackDownloading ? "Downloading..." : string.Empty,
                    0.04f, 0.11f, 0.96f, 0.20f, 12, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Normal, 8, 14);
                _settingsDynamic.Add(_settingsPackStatus.gameObject);

                var (fill, _) = CreateNormBar(_settingsBody, SilkroadTheme.GoldMain, string.Empty, 0.04f, 0.03f, 0.96f, 0.10f);
                _settingsPackBarFill = fill;
                SetBarFill(_settingsPackBarFill, 0f);
                _settingsDynamic.Add(_settingsPackBarFill.transform.parent.gameObject);
            }
            else
            {
                bool hasUpdate = _availableUpdate != null && !string.IsNullOrEmpty(_availableUpdate.apkUrl);
                var updCard = CreateOrnateSlot("AppUpdateCard", _settingsBody, 0.04f, 0.56f, 0.96f, 0.93f, hasUpdate);
                CreateNormText(updCard.transform, $"Elsaidy Mobile v{BuildInfo.VersionName}  (Build {BuildInfo.VersionCode})",
                    0.04f, 0.62f, 0.66f, 0.94f, 14, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 17);

                string btnLabel = _updateDownloading
                    ? "DOWNLOADING..."
                    : (hasUpdate ? $"UPDATE v{_availableUpdate.versionName}" : "CHECK FOR UPDATE");
                _settingsUpdateBtn = CreateThemedButton(updCard.transform, btnLabel, 0.68f, 0.56f, 0.96f, 0.92f,
                    hasUpdate ? SilkroadTheme.GoldButtonSprite : SilkroadTheme.DarkButtonSprite,
                    hasUpdate ? new Color(0.10f, 0.07f, 0.03f) : SilkroadTheme.GoldBright, out _settingsUpdateBtnText, 12);
                _settingsUpdateBtn.interactable = !_updateDownloading;
                _settingsUpdateBtn.onClick.AddListener(() =>
                {
                    if (_availableUpdate != null) StartAppUpdateDownloadAsync();
                    else CheckForAppUpdateAsync(true);
                });

                string statusText = _updateDownloading
                    ? "Downloading update..."
                    : (!string.IsNullOrEmpty(AppUpdater.LastCheckStatus) ? AppUpdater.LastCheckStatus : "Tap to check GitHub Releases for a newer APK.");
                _settingsUpdateStatus = CreateNormText(updCard.transform, statusText,
                    0.04f, 0.30f, 0.96f, 0.54f, 12, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Normal, 8, 14);
                var (ufill, _) = CreateNormBar(updCard.transform, SilkroadTheme.GoldMain, string.Empty, 0.04f, 0.10f, 0.96f, 0.26f);
                _settingsUpdateBarFill = ufill;
                SetBarFill(_settingsUpdateBarFill, 0f);
                _settingsDynamic.Add(updCard);

                AddSettingsRow("Switch Character", "SWITCH", 0.32f, 0.50f, () =>
                {
                    _settingsModal.SetActive(false);
                    _world.SwitchCharacter();
                    ShowScreen(ScreenMode.CharSelect);
                    LoadCharacters();
                }, true);
                AddSettingsRow("Logout Account", "LOGOUT", 0.10f, 0.28f, () =>
                {
                    _settingsModal.SetActive(false);
                    OnLogoutClicked();
                }, false);
            }
        }

        private PackInfoDto FindPack(string id)
        {
            if (_cachedManifest == null || _cachedManifest.packs == null) return null;
            for (int i = 0; i < _cachedManifest.packs.Length; i++)
                if (_cachedManifest.packs[i] != null && string.Equals(_cachedManifest.packs[i].id, id, StringComparison.OrdinalIgnoreCase))
                    return _cachedManifest.packs[i];
            return null;
        }

        private async void StartDeltaPatchFromSettings(PatchInfoDto patch)
        {
            if (_settingsPackDownloading || _cache == null || patch == null) return;
            if (_cache.IsPatchInstalled(patch))
            {
                ShowToast($"{patch.name} already installed!");
                return;
            }
            _settingsPackDownloading = true;
            if (_settingsPackStatus != null) _settingsPackStatus.text = $"Patching {patch.name}...";
            bool ok = await _cache.DownloadDeltaPatchAsync(patch, (pct, msg) =>
            {
                if (_settingsPackBarFill != null) SetBarFill(_settingsPackBarFill, pct);
                if (_settingsPackStatus != null) _settingsPackStatus.text = msg;
            }, () => false);
            _settingsPackDownloading = false;
            if (ok)
            {
                SilkroadTheme.LoadMediaPk2SpritesAsync(_cache, ApplyMediaPk2Skins, true);
                ShowToast("UI Skin Patch applied!");
            }
            else
            {
                ShowToast("Delta patch failed");
            }
            if (_settingsModal != null && _settingsModal.activeSelf) RefreshSettingsModal();
        }

        private async void StartPackDownloadFromSettings(string packId)
        {
            if (_settingsPackDownloading || _cache == null) return;
            if (_cache.IsPackInstalled(packId))
            {
                ShowToast("Already installed (Clear Cache to re-download)");
                return;
            }
            _settingsPackDownloading = true;
            if (_settingsPackStatus != null) _settingsPackStatus.text = $"Starting {packId}...";
            bool ok = await _cache.DownloadPackAsync(packId, (pct, msg) =>
            {
                if (_settingsPackBarFill != null) SetBarFill(_settingsPackBarFill, pct);
                if (_settingsPackStatus != null) _settingsPackStatus.text = msg;
            }, () => false);
            _settingsPackDownloading = false;
            ShowToast(ok ? "Resource pack installed!" : "Pack download failed");
            if (_settingsModal != null && _settingsModal.activeSelf) RefreshSettingsModal();
        }

        private void AddSettingsRow(string label, string btnLabel, float y0, float y1, Action onTap, bool highlight)
        {
            var row = CreateOrnateSlot("SetRow", _settingsBody, 0.04f, y0, 0.96f, y1, highlight);
            CreateNormText(row.transform, label, 0.04f, 0.10f, 0.68f, 0.90f, 14, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 17);
            var b = CreateThemedButton(row.transform, btnLabel, 0.72f, 0.14f, 0.96f, 0.86f,
                highlight ? SilkroadTheme.GoldButtonSprite : SilkroadTheme.DarkButtonSprite,
                highlight ? new Color(0.10f, 0.07f, 0.03f) : SilkroadTheme.MutedText, out _, 13);
            b.onClick.AddListener(() => { onTap?.Invoke(); if (_settingsModal.activeSelf) RefreshSettingsModal(); });
            _settingsDynamic.Add(row);
        }

        private void AddPackCard(string label, string btnLabel, float y0, float y1, bool installed, Action onTap)
        {
            var row = CreateOrnateSlot("PackCard", _settingsBody, 0.04f, y0, 0.96f, y1, installed);
            CreateNormText(row.transform, label, 0.04f, 0.10f, 0.68f, 0.90f, 13, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 16);
            var b = CreateThemedButton(row.transform, btnLabel, 0.72f, 0.16f, 0.96f, 0.84f,
                installed ? SilkroadTheme.DarkButtonSprite : SilkroadTheme.GoldButtonSprite,
                installed ? SilkroadTheme.NpcGreen : new Color(0.10f, 0.07f, 0.03f), out _, 12);
            b.onClick.AddListener(() => onTap?.Invoke());
            _settingsDynamic.Add(row);
        }

        #endregion
    }
}
