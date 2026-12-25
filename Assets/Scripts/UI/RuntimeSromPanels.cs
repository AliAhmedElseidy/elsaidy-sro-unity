using System;
using System.Collections.Generic;
using Elsaidy.Sro.Core;
using Elsaidy.Sro.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Elsaidy.Sro.UI
{
    public class MapSurfaceClickHandler : MonoBehaviour, IPointerClickHandler
    {
        public RectTransform MapRect;
        public Action<Vector2> OnNormalizedClick;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (MapRect == null || OnNormalizedClick == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(MapRect, eventData.position, eventData.pressEventCamera, out Vector2 lp))
                return;
            Rect r = MapRect.rect;
            if (r.width <= 1f || r.height <= 1f) return;
            float u = Mathf.Clamp01((lp.x - r.xMin) / r.width);
            float v = Mathf.Clamp01((lp.y - r.yMin) / r.height);
            OnNormalizedClick.Invoke(new Vector2(u, v));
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

        // 4. Jangan 2-Column Real Parchment Map + Auto-Walk
        private GameObject _zoneMapModal;
        private string _mapTab = "monsters";
        private Image _mapTabMobImg;
        private Image _mapTabNpcImg;
        private Image _mapTabWorldImg;
        private RectTransform _mapSidebarArea;
        private RectTransform _mapSquareFrame;
        private AspectRatioFitter _mapAspectFitter;
        private Image _mapBgImage;
        private Image _mapPlayerMarker;
        private Sprite _janganTownMapSprite;
        private Sprite _worldParchmentSprite;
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
            bool needCharModal = _char3dModal != null && _char3dModal.activeSelf;
            bool needMallModal = _mallModal != null && _mallModal.activeSelf;
            _preview3D.SetActive(needSelectFallback || needCreateFallback || needCharModal || needMallModal);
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
            // Compact left-side PC vSRO Character Window (~40% x ~74%, side-by-side with right-side BAG!)
            _char3dModal = CreateOrnatePanel("Char3dModal", _modalCanvasRoot, 0.03f, 0.13f, 0.43f, 0.87f, true);
            var cHdr = CreateOrnateHeader(_char3dModal.transform, "CHARACTER  (C)", 0.02f, 0.905f, 0.98f, 0.98f);
            AttachWindowDrag(cHdr, _char3dModal);
            CreateThemedButton(_char3dModal.transform, "X", 0.90f, 0.912f, 0.974f, 0.973f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 11)
                .onClick.AddListener(() => { _statAllocBox.SetActive(false); _char3dModal.SetActive(false); SyncPreview3DState(); });

            // Left vertical column: 6 carved-stone equip slots
            var leftEq = CreateOrnateSlot("LeftEquip", _char3dModal.transform, 0.025f, 0.285f, 0.195f, 0.89f, false);
            _char3dLeftEquip = leftEq.GetComponent<RectTransform>();

            // Center 3D Hero Preview (hidden until ApplyEquipmentAsync completes — ZERO naked flash!)
            var pBox = CreateOrnateSlot("PreviewCenter", _char3dModal.transform, 0.21f, 0.405f, 0.79f, 0.89f, true);
            _char3dSpotImg = CreateNormBox("Spotlight", pBox.transform, 0.02f, 0.02f, 0.98f, 0.98f, Color.white).GetComponent<Image>();
            _char3dSpotImg.sprite = SilkroadTheme.EquipBgSprite != null ? SilkroadTheme.EquipBgSprite : SilkroadTheme.SpotlightBgSprite;
            var rawGo = new GameObject("Char3dRaw");
            rawGo.transform.SetParent(pBox.transform, false);
            _char3dRaw = rawGo.AddComponent<RawImage>();
            _char3dRaw.raycastTarget = true;
            _char3dRaw.color = Color.clear;
            if (_preview3D != null && _preview3D.Texture != null)
                _char3dRaw.texture = _preview3D.Texture;
            SetAnchors(_char3dRaw.rectTransform, 0.02f, 0.02f, 0.98f, 0.98f);
            var cDrag = rawGo.AddComponent<PreviewDragHandler>();
            cDrag.Preview = _preview3D;

            // 3 Avatar slots directly beneath the 3D hero
            var avEq = CreateOrnateSlot("AvatarEquip", _char3dModal.transform, 0.21f, 0.285f, 0.79f, 0.395f, false);
            _char3dAvatarEquip = avEq.GetComponent<RectTransform>();

            // Right vertical column: 6 carved-stone equip slots
            var rightEq = CreateOrnateSlot("RightEquip", _char3dModal.transform, 0.805f, 0.285f, 0.975f, 0.89f, false);
            _char3dRightEquip = rightEq.GetComponent<RectTransform>();

            // Compact full-width stats strip underneath (zero wasted blank right void!)
            var statsPanel = CreateOrnateSlot("StatsPanel", _char3dModal.transform, 0.025f, 0.028f, 0.975f, 0.270f, false);
            _char3dStatsText = CreateNormText(statsPanel.transform, "Stats", 0.03f, 0.06f, 0.71f, 0.94f,
                10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Normal, 8, 12);
            _char3dStatsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _char3dStatsText.verticalOverflow = VerticalWrapMode.Truncate;
            SilkroadTheme.ApplyHudTextStyle(_char3dStatsText, false);

            CreateThemedButton(statsPanel.transform, "+PTS", 0.73f, 0.52f, 0.97f, 0.88f,
                SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 10)
                .onClick.AddListener(OpenStatAllocBox);
            CreateThemedButton(statsPanel.transform, "BAG", 0.73f, 0.12f, 0.97f, 0.46f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(ToggleInvModal);

            // Compact inline +PTS allocation overlay
            _statAllocBox = CreateOrnatePanel("StatAllocBox", _char3dModal.transform, 0.20f, 0.04f, 0.80f, 0.38f, true);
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

            CreateThemedButton(_statAllocBox.transform, "CONFIRM", 0.06f, 0.06f, 0.48f, 0.24f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 10)
                .onClick.AddListener(ConfirmStatAlloc);
            CreateThemedButton(_statAllocBox.transform, "CANCEL", 0.52f, 0.06f, 0.94f, 0.24f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.MutedText, out _, 10)
                .onClick.AddListener(() => { _pendingAddStr = 0; _pendingAddInt = 0; _statAllocBox.SetActive(false); });

            _statAllocBox.SetActive(false);
            _char3dModal.SetActive(false);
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
            if (_char3dModal == null) return;
            bool next = !_char3dModal.activeSelf;
            CloseOtherModals(next ? _char3dModal : null);
            _char3dModal.SetActive(next);
            if (!next) _statAllocBox.SetActive(false);
            SyncPreview3DState();
            if (next)
            {
                EnsurePreviewReadyHook();
                if (_preview3D != null)
                {
                    if (_char3dRaw != null)
                    {
                        if (_char3dRaw.texture == null && _preview3D.Texture != null)
                            _char3dRaw.texture = _preview3D.Texture;
                        // Hide preview until ApplyEquipmentAsync completes — ZERO naked flash!
                        _char3dRaw.color = Color.clear;
                    }
                    _preview3D.ShowEquipped(_world.SelfStyle, _world.SelfGender, _world.EquippedSlots);
                }
                RefreshChar3dModal();
            }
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
            if (_world == null) return;
            if (_preview3D != null && _char3dModal != null && _char3dModal.activeSelf)
                _preview3D.ShowEquipped(_world.SelfStyle, _world.SelfGender, _world.EquippedSlots);
            float xpPct = Mathf.Clamp01((float)_world.SelfXp / Mathf.Max(1f, _world.SelfXpToNext)) * 100f;
            if (_char3dStatsText != null)
            {
                _char3dStatsText.text =
                    $"<color=#f5d67a><b>{_world.SelfName}</b></color>  Lv.{_world.SelfLevel}  (EXP {xpPct:F1}%)\n" +
                    $"HP: <color=#ff8a8a>{_world.SelfHp}/{_world.SelfMaxHp}</color>   MP: <color=#82b8ff>{_world.SelfMp}/{_world.SelfMaxMp}</color>\n" +
                    $"STR: {_world.SelfStr}   INT: {_world.SelfInt}   PTS: <color=#f5d67a>{_world.SelfStatPoints}</color>\n" +
                    $"SP: {_world.SelfSp:N0}   Silk: {_world.SelfSilk:N0}\n" +
                    $"Gold: <color=#f5d67a>{_world.GetDisplayGold():N0}</color>";
            }
            if (_statAllocBox != null && _statAllocBox.activeSelf)
                RefreshStatAllocLabels();

            foreach (var g in _char3dDynamic) Destroy(g);
            _char3dDynamic.Clear();

            var eq = _world.EquippedSlots;
            // 6 carved-stone left slots
            (string lbl, Net.InvItemDto it, string sil, int eqIdx)[] left =
            {
                ("WPN", eq?.weapon, "slot_weapon", 0), ("HEAD", eq?.head, "slot_head", 2),
                ("SHLD", eq?.shoulder, "slot_shoulder", 3), ("CHST", eq?.chest, "slot_chest", 4),
                ("GLOV", eq?.gloves, "slot_gloves", 5), ("PANT", eq?.pants, "slot_pants", 6)
            };
            for (int i = 0; i < left.Length; i++)
            {
                float y1 = 0.985f - i * 0.163f;
                SpawnEquipSlotCell(_char3dLeftEquip, left[i].lbl, left[i].it, left[i].sil, left[i].eqIdx, 0.08f, y1 - 0.150f, 0.92f, y1);
            }

            // 6 carved-stone right slots
            (string lbl, Net.InvItemDto it, string sil, int eqIdx)[] right =
            {
                ("SHD", eq?.shield, "slot_shield", 1), ("BOOT", eq?.boots, "slot_boots", 7),
                ("EAR", eq?.earring, "slot_earring", 11), ("NECK", eq?.necklace, "slot_necklace", 12),
                ("RINGL", eq?.ringL, "slot_ring_l", 13), ("RINGR", eq?.ringR, "slot_ring_r", 14)
            };
            for (int i = 0; i < right.Length; i++)
            {
                float y1 = 0.985f - i * 0.163f;
                SpawnEquipSlotCell(_char3dRightEquip, right[i].lbl, right[i].it, right[i].sil, right[i].eqIdx, 0.08f, y1 - 0.150f, 0.92f, y1);
            }

            // 3 Avatar slots below the 3D hero
            (string lbl, Net.InvItemDto it, string sil, int eqIdx)[] avs =
            {
                ("AVDR", eq?.avatarDress, "slot_dress", 8), ("AVHT", eq?.avatarHat, "slot_dress", 9), ("AVAT", eq?.avatarAttach, "slot_dress", 10)
            };
            if (_char3dAvatarEquip != null)
            {
                for (int i = 0; i < avs.Length; i++)
                {
                    float x0 = 0.04f + i * 0.32f;
                    SpawnEquipSlotCell(_char3dAvatarEquip, avs[i].lbl, avs[i].it, avs[i].sil, avs[i].eqIdx, x0, 0.08f, x0 + 0.28f, 0.92f);
                }
            }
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

        #region 4. Interactive 2-Column REAL Jangan & World Parchment Map + Auto-Walk

        private void BuildZoneMapModal()
        {
            _zoneMapModal = CreateOrnatePanel("ZoneMapModal", _modalCanvasRoot, 0.19f, 0.14f, 0.81f, 0.86f, true);
            var zHdr = CreateOrnateHeader(_zoneMapModal.transform, "SILKROAD MAP  —  Tap Pin or Map to Auto-Walk", 0.015f, 0.895f, 0.985f, 0.98f);
            AttachWindowDrag(zHdr, _zoneMapModal);
            CreateThemedButton(_zoneMapModal.transform, "X", 0.92f, 0.905f, 0.975f, 0.97f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => _zoneMapModal.SetActive(false));

            // Left sidebar (28%)
            var side = CreateOrnateSlot("MapSidebar", _zoneMapModal.transform, 0.02f, 0.04f, 0.29f, 0.875f, false);
            var mTab = CreateThemedButton(side.transform, "MOBS", 0.03f, 0.90f, 0.34f, 0.98f, SilkroadTheme.TabActiveSprite, SilkroadTheme.GoldBright, out _, 11);
            _mapTabMobImg = mTab.GetComponent<Image>();
            mTab.onClick.AddListener(() => { _mapTab = "monsters"; RefreshZoneMapModal(); });
            var nTab = CreateThemedButton(side.transform, "NPCs", 0.35f, 0.90f, 0.65f, 0.98f, SilkroadTheme.TabIdleSprite, SilkroadTheme.IvoryText, out _, 11);
            _mapTabNpcImg = nTab.GetComponent<Image>();
            nTab.onClick.AddListener(() => { _mapTab = "npcs"; RefreshZoneMapModal(); });
            var wTab = CreateThemedButton(side.transform, "WORLD", 0.66f, 0.90f, 0.97f, 0.98f, SilkroadTheme.TabIdleSprite, SilkroadTheme.IvoryText, out _, 11);
            _mapTabWorldImg = wTab.GetComponent<Image>();
            wTab.onClick.AddListener(() => { _mapTab = "world"; RefreshZoneMapModal(); });
            _mapSidebarArea = CreateNormBox("ListArea", side.transform, 0.02f, 0.02f, 0.98f, 0.88f, Color.clear).GetComponent<RectTransform>();

            // Right map holder (70% width), holding aspect-locked map frame so pins are NEVER ovals!
            var rightFrame = CreateOrnateSlot("MapRightHolder", _zoneMapModal.transform, 0.305f, 0.04f, 0.98f, 0.875f, true);
            var mapHost = CreateNormBox("MapHost", rightFrame.transform, 0.02f, 0.025f, 0.98f, 0.975f, Color.clear);

            var sqGo = CreateNormBox("MapAspectBox", mapHost.transform, 0f, 0f, 1f, 1f, Color.clear);
            _mapSquareFrame = sqGo.GetComponent<RectTransform>();
            _mapAspectFitter = sqGo.AddComponent<AspectRatioFitter>();
            _mapAspectFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            _mapAspectFitter.aspectRatio = 1f;

            _mapBgImage = CreateNormBox("MapTex", sqGo.transform, 0f, 0f, 1f, 1f, new Color(0.22f, 0.20f, 0.16f, 1f)).GetComponent<Image>();
            _mapBgImage.raycastTarget = true;
            _mapBgImage.preserveAspect = false;
            var click = _mapBgImage.gameObject.AddComponent<MapSurfaceClickHandler>();
            click.MapRect = _mapSquareFrame;
            click.OnNormalizedClick = uv =>
            {
                if (_mapTab == "world") return;
                float wx = Mathf.Lerp(TownMapMinX, TownMapMaxX, uv.x);
                float wz = Mathf.Lerp(TownMapMinZ, TownMapMaxZ, uv.y);
                _zoneMapModal.SetActive(false);
                _world.StartAutoWalk(wx, wz, $"({wx:F0}, {wz:F0})");
            };

            // Crisp fixed 24x24 player arrow (NO AspectRatioFitter here — prevents stretching over entire map!)
            var markerGo = new GameObject("PlayerArrow");
            markerGo.transform.SetParent(sqGo.transform, false);
            _mapPlayerMarker = markerGo.AddComponent<Image>();
            _mapPlayerMarker.sprite = SilkroadTheme.PlayerArrowSprite;
            _mapPlayerMarker.raycastTarget = false;
            var mrt = _mapPlayerMarker.rectTransform;
            mrt.anchorMin = new Vector2(0.5f, 0.5f);
            mrt.anchorMax = new Vector2(0.5f, 0.5f);
            mrt.pivot = new Vector2(0.5f, 0.5f);
            mrt.sizeDelta = new Vector2(24f, 24f);
            mrt.anchoredPosition = Vector2.zero;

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
            if (_zoneMapModal != null && _zoneMapModal.activeSelf)
                ApplyZoneMapTexture();
        }

        private void ApplyZoneMapTexture()
        {
            if (_mapBgImage == null || _mapAspectFitter == null) return;
            if (_mapTab == "world")
            {
                _mapAspectFitter.aspectRatio = 3f; // 1024x341 parchment
                if (_worldParchmentSprite != null) { _mapBgImage.sprite = _worldParchmentSprite; _mapBgImage.color = Color.white; }
            }
            else
            {
                _mapAspectFitter.aspectRatio = SilkroadTheme.JanganWorldMapSprite != null ? (1024f / 768f) : 1f;
                Sprite useMap = SilkroadTheme.JanganWorldMapSprite != null ? SilkroadTheme.JanganWorldMapSprite : _janganTownMapSprite;
                if (useMap != null) { _mapBgImage.sprite = useMap; _mapBgImage.color = Color.white; }
            }
        }

        private void RefreshZoneMapModal()
        {
            foreach (var g in _mapDynamic) Destroy(g);
            _mapDynamic.Clear();

            if (_mapTabMobImg != null) _mapTabMobImg.sprite = _mapTab == "monsters" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;
            if (_mapTabNpcImg != null) _mapTabNpcImg.sprite = _mapTab == "npcs" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;
            if (_mapTabWorldImg != null) _mapTabWorldImg.sprite = _mapTab == "world" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;

            ApplyZoneMapTexture();

            MapPinDef[] list = _mapTab == "npcs"
                ? GameCatalogs.JanganNpcPins
                : _mapTab == "world"
                    ? GameCatalogs.WorldZones
                    : GameCatalogs.JanganMonsterPins;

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
                    AddSquareMapPin(cp.name, u, v, cp.name == "Jangan" ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, 0.022f, () =>
                    {
                        if (cp.name == "Jangan") { _mapTab = "monsters"; RefreshZoneMapModal(); }
                        else ShowToast($"{cp.name} — use Jangan Gate TP");
                    });
                }
            }
            else
            {
                // Exact square Jangan town pins (1:1 aspect ratio -> ALWAYS crisp circles!)
                AddWorldPinsOnTownMap(GameCatalogs.JanganMonsterPins, new Color(0.96f, 0.22f, 0.20f, 0.98f), 0.022f);
                AddWorldPinsOnTownMap(GameCatalogs.JanganNpcPins, new Color(0.24f, 0.94f, 0.46f, 0.98f), 0.024f);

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
                    var lbl = CreateNormText(_mapSquareFrame, lm.label, lu - 0.12f, lv - 0.028f, lu + 0.12f, lv + 0.028f,
                        9, lm.col, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 11);
                    SilkroadTheme.ApplyHudTextStyle(lbl, true);
                    _mapDynamic.Add(lbl.gameObject);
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
            // Parent zone + AspectRatioFitter guarantees circular pin NEVER stretches into an oval
            var holder = CreateNormBox("PinZone_" + id, _mapSquareFrame, u - halfSize, v - halfSize, u + halfSize, v + halfSize, Color.clear);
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
            else
            {
                u = Mathf.Clamp(Mathf.InverseLerp(TownMapMinX, TownMapMaxX, _world.SelfPosition.x), 0.03f, 0.97f);
                v = Mathf.Clamp(Mathf.InverseLerp(TownMapMinZ, TownMapMaxZ, _world.SelfPosition.z), 0.03f, 0.97f);
            }
            var mrt = _mapPlayerMarker.rectTransform;
            mrt.anchorMin = new Vector2(u, v);
            mrt.anchorMax = new Vector2(u, v);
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
                AddSettingsRow("Low  (30 FPS  •  75m draw distance)", _world.GraphicsQuality == 0 ? "ACTIVE" : "SELECT", 0.72f, 0.92f,
                    () => _world.SetGraphicsQuality(0), _world.GraphicsQuality == 0);
                AddSettingsRow("Medium  (45 FPS  •  120m draw distance)", _world.GraphicsQuality == 1 ? "ACTIVE" : "SELECT", 0.49f, 0.69f,
                    () => _world.SetGraphicsQuality(1), _world.GraphicsQuality == 1);
                AddSettingsRow("High  (60 FPS  •  165m draw distance)", _world.GraphicsQuality == 2 ? "ACTIVE" : "SELECT", 0.26f, 0.46f,
                    () => _world.SetGraphicsQuality(2), _world.GraphicsQuality == 2);
                AddSettingsRow("Hide Other Players' VFX  (Anti-Lag)", _world.HideOtherPlayersVfx ? "ON" : "OFF", 0.03f, 0.23f,
                    () => _world.SetHideOtherPlayersVfx(!_world.HideOtherPlayersVfx), _world.HideOtherPlayersVfx);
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
