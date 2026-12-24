using System;
using System.Collections.Generic;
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
    /// Run #15 SROM Arabia UX Master Pass (partial class RuntimeUI):
    /// 1. Right-side Hamburger Menu Drawer (≡) — GROWTH / WORLD & AUTO / SYSTEM
    /// 2. 3D Character & STR/INT Stat Allocation Modal (CHAR) reusing CharacterPreview3D
    /// 3. Auto-Hunt & Auto-Potion Config Modal (COMBAT / RECOVERY tabs)
    /// 4. 2-Column Interactive Jangan Zone Map + Auto-Walk (MONSTERS / NPCs / WORLD)
    /// 5. Settings Modal (AUDIO / GRAPHICS / DOWNLOAD PACKS / ACCOUNT)
    /// 100% normalized anchors on ModalCanvas — ZERO LayoutGroups, ScrollRect, ContentSizeFitter, or Mask.
    /// </summary>
    public partial class RuntimeUI
    {
        // Jangan playable world map projection bounds
        private const float MapMinX = 7800f;
        private const float MapMaxX = 11200f;
        private const float MapMinZ = 0f;
        private const float MapMaxZ = 2800f;

        // 1. Hamburger Menu Drawer
        private GameObject _menuDrawer;

        // 2. 3D Character + STR/INT Allocation modal
        private GameObject _char3dModal;
        private RawImage _char3dRaw;
        private Text _char3dStatsText;
        private RectTransform _char3dLeftEquip;
        private RectTransform _char3dRightEquip;
        private GameObject _statAllocBox;
        private Text _statAllocSummary;
        private Text _statAllocStrText;
        private Text _statAllocIntText;
        private int _pendingAddStr;
        private int _pendingAddInt;
        private readonly List<GameObject> _char3dDynamic = new List<GameObject>();

        // 3. Auto Config modal
        private GameObject _autoConfigModal;
        private string _autoConfigTab = "combat";
        private RectTransform _autoConfigBody;
        private readonly List<GameObject> _autoConfigDynamic = new List<GameObject>();

        // 4. Jangan 2-Column Map + Auto-Walk
        private GameObject _zoneMapModal;
        private string _mapTab = "monsters";
        private RectTransform _mapSidebarArea;
        private RectTransform _mapCanvasArea;
        private Image _mapBgImage;
        private Image _mapPlayerMarker;
        private readonly List<GameObject> _mapDynamic = new List<GameObject>();

        // 5. Settings modal
        private GameObject _settingsModal;
        private string _settingsTab = "audio";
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
            bool needCreate = _createCharPanel != null && _createCharPanel.activeSelf;
            bool needCharModal = _char3dModal != null && _char3dModal.activeSelf;
            _preview3D.SetActive(needCreate || needCharModal);
        }

        #region 1. Right-Side Hamburger Menu Drawer (≡)

        private void BuildMenuDrawer()
        {
            _menuDrawer = CreateNormBox("MenuDrawerRoot", _modalCanvasRoot, 0f, 0f, 1f, 1f, new Color(0f, 0f, 0f, 0.35f));
            var scrimImg = _menuDrawer.GetComponent<Image>();
            scrimImg.raycastTarget = true;
            _menuDrawer.AddComponent<Button>().onClick.AddListener(() => _menuDrawer.SetActive(false));

            var panel = CreateNormBox("Drawer", _menuDrawer.transform, 0.72f, 0.04f, 0.99f, 0.96f, new Color(0.07f, 0.09f, 0.14f, 0.97f));
            panel.GetComponent<Image>().raycastTarget = true;
            AddOutline(panel, ColGold, 1.6f);

            CreateNormText(panel.transform, "MENU", 0.06f, 0.92f, 0.76f, 0.985f, 18, ColGold, TextAnchor.MiddleLeft, FontStyle.Bold, 11, 22);
            CreateNormButton(panel.transform, "X", 0.80f, 0.925f, 0.95f, 0.98f, new Color(0.32f, 0.14f, 0.14f), ColText, out _)
                .onClick.AddListener(() => _menuDrawer.SetActive(false));

            // GROWTH
            CreateNormText(panel.transform, "GROWTH", 0.06f, 0.865f, 0.94f, 0.905f, 11, ColGoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 13);
            AddDrawerBtn(panel.transform, "SKILLS (SKL)", 0.06f, 0.795f, 0.94f, 0.860f, () => { _menuDrawer.SetActive(false); ToggleSkillModal(); });
            AddDrawerBtn(panel.transform, "INVENTORY (INV)", 0.06f, 0.722f, 0.94f, 0.787f, () => { _menuDrawer.SetActive(false); ToggleInvModal(); });
            AddDrawerBtn(panel.transform, "CHARACTER (3D)", 0.06f, 0.649f, 0.94f, 0.714f, () => { _menuDrawer.SetActive(false); ToggleChar3dModal(); });
            AddDrawerBtn(panel.transform, "ITEM MALL (F10)", 0.06f, 0.576f, 0.94f, 0.641f, () => { _menuDrawer.SetActive(false); ToggleMallModal(); }, new Color(0.24f, 0.16f, 0.08f, 0.95f), ColGoldBright);
            AddDrawerBtn(panel.transform, "BERSERK", 0.06f, 0.503f, 0.94f, 0.568f, () => { _menuDrawer.SetActive(false); _world.ActivateZerk(); });

            // WORLD & AUTO
            CreateNormText(panel.transform, "WORLD & AUTO", 0.06f, 0.448f, 0.94f, 0.488f, 11, ColGoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 13);
            AddDrawerBtn(panel.transform, "JANGAN MAP", 0.06f, 0.378f, 0.94f, 0.443f, () => { _menuDrawer.SetActive(false); ToggleZoneMapModal(); });
            AddDrawerBtn(panel.transform, "AUTO CONFIG", 0.06f, 0.305f, 0.94f, 0.370f, () => { _menuDrawer.SetActive(false); ToggleAutoConfigModal(); });
            AddDrawerBtn(panel.transform, "NEARBY NPC", 0.06f, 0.232f, 0.94f, 0.297f, () =>
            {
                _menuDrawer.SetActive(false);
                var npc = _world.FindNearestNpc(45f);
                if (npc != null) OpenNpcModal(npc);
                else ShowToast("No NPC nearby");
            });

            // SYSTEM
            CreateNormText(panel.transform, "SYSTEM", 0.06f, 0.178f, 0.94f, 0.218f, 11, ColGoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 13);
            AddDrawerBtn(panel.transform, "SETTINGS", 0.06f, 0.122f, 0.49f, 0.174f, () => { _menuDrawer.SetActive(false); ToggleSettingsModal(); });
            AddDrawerBtn(panel.transform, "SLEEP", 0.51f, 0.122f, 0.94f, 0.174f, () => { _menuDrawer.SetActive(false); _sleepOverlay?.SetActive(true); });
            AddDrawerBtn(panel.transform, "SWITCH CHAR", 0.06f, 0.042f, 0.49f, 0.104f, () =>
            {
                _menuDrawer.SetActive(false);
                _world.SwitchCharacter();
                ShowScreen(ScreenMode.CharSelect);
                LoadCharacters();
            });
            AddDrawerBtn(panel.transform, "LOGOUT", 0.51f, 0.042f, 0.94f, 0.104f, () =>
            {
                _menuDrawer.SetActive(false);
                OnLogoutClicked();
            }, new Color(0.32f, 0.14f, 0.15f, 0.95f), ColText);

            _menuDrawer.SetActive(false);
        }

        private void AddDrawerBtn(Transform parent, string label, float x0, float y0, float x1, float y1, Action onClick, Color? bg = null, Color? fg = null)
        {
            var b = CreateNormButton(parent, label, x0, y0, x1, y1, bg ?? ColInput, fg ?? ColText, out _);
            b.onClick.AddListener(() => onClick?.Invoke());
        }

        private void ToggleMenuDrawer()
        {
            if (_menuDrawer == null) return;
            bool next = !_menuDrawer.activeSelf;
            CloseOtherModals(next ? _menuDrawer : null);
            _menuDrawer.SetActive(next);
        }

        #endregion

        #region 2. 3D Character & STR/INT Stat Allocation Modal

        private void BuildChar3dModal()
        {
            _char3dModal = CreateNormBox("Char3dModal", _modalCanvasRoot, 0.08f, 0.09f, 0.92f, 0.91f, ColPanel);
            _char3dModal.GetComponent<Image>().raycastTarget = true;
            AddOutline(_char3dModal, ColGold, 1.8f);

            CreateNormText(_char3dModal.transform, "CHARACTER PROFILE", 0.03f, 0.89f, 0.86f, 0.97f, 20, ColGold, TextAnchor.MiddleLeft, FontStyle.Bold, 12, 24);
            CreateNormButton(_char3dModal.transform, "X", 0.91f, 0.89f, 0.97f, 0.97f, new Color(0.32f, 0.14f, 0.14f), ColText, out _)
                .onClick.AddListener(() => { _statAllocBox.SetActive(false); _char3dModal.SetActive(false); SyncPreview3DState(); });

            // Left equip column (8 slots)
            var leftEq = CreateNormBox("LeftEquip", _char3dModal.transform, 0.025f, 0.06f, 0.225f, 0.86f, ColInput);
            AddOutline(leftEq, ColGoldDim, 1f);
            _char3dLeftEquip = leftEq.GetComponent<RectTransform>();

            // Center 3D Preview reusing CharacterPreview3D RenderTexture
            var pBox = CreateNormBox("PreviewCenter", _char3dModal.transform, 0.24f, 0.06f, 0.515f, 0.86f, new Color(0.06f, 0.08f, 0.12f, 1f));
            AddOutline(pBox, ColGold, 1.3f);
            var rawGo = new GameObject("Char3dRaw");
            rawGo.transform.SetParent(pBox.transform, false);
            _char3dRaw = rawGo.AddComponent<RawImage>();
            _char3dRaw.raycastTarget = false;
            if (_preview3D != null && _preview3D.Texture != null)
                _char3dRaw.texture = _preview3D.Texture;
            SetAnchors(_char3dRaw.rectTransform, 0.02f, 0.02f, 0.98f, 0.98f);

            // Right-mid equip column (7 slots)
            var rightEq = CreateNormBox("RightEquip", _char3dModal.transform, 0.53f, 0.06f, 0.70f, 0.86f, ColInput);
            AddOutline(rightEq, ColGoldDim, 1f);
            _char3dRightEquip = rightEq.GetComponent<RectTransform>();

            // Stats column
            var statsPanel = CreateNormBox("StatsPanel", _char3dModal.transform, 0.715f, 0.06f, 0.975f, 0.86f, ColInput);
            AddOutline(statsPanel, ColGoldDim, 1f);

            _char3dStatsText = CreateNormText(statsPanel.transform, "Stats", 0.06f, 0.42f, 0.94f, 0.96f,
                13, ColText, TextAnchor.UpperLeft, FontStyle.Normal, 9, 15);
            _char3dStatsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _char3dStatsText.verticalOverflow = VerticalWrapMode.Truncate;

            CreateNormButton(statsPanel.transform, "+ ADD POINTS", 0.06f, 0.25f, 0.94f, 0.37f, ColGold, new Color(0.08f, 0.09f, 0.11f), out _)
                .onClick.AddListener(OpenStatAllocBox);
            CreateNormButton(statsPanel.transform, "OPEN BAG (INV)", 0.06f, 0.06f, 0.94f, 0.18f, ColPanel, ColGold, out _)
                .onClick.AddListener(ToggleInvModal);

            // Inline + ADD POINTS sub-panel
            _statAllocBox = CreateNormBox("StatAllocBox", statsPanel.transform, 0.03f, 0.03f, 0.97f, 0.46f, new Color(0.07f, 0.09f, 0.14f, 0.98f));
            _statAllocBox.GetComponent<Image>().raycastTarget = true;
            AddOutline(_statAllocBox, ColGoldBright, 1.4f);

            _statAllocSummary = CreateNormText(_statAllocBox.transform, "Available: 0", 0.05f, 0.78f, 0.95f, 0.96f,
                12, ColGoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 14);

            // STR stepper
            CreateNormText(_statAllocBox.transform, "STR", 0.06f, 0.54f, 0.28f, 0.74f, 12, ColText, TextAnchor.MiddleLeft, FontStyle.Bold);
            CreateNormButton(_statAllocBox.transform, "-", 0.30f, 0.54f, 0.48f, 0.74f, ColInput, ColGold, out _)
                .onClick.AddListener(() => AdjustPendingStat(true, -1));
            _statAllocStrText = CreateNormText(_statAllocBox.transform, "+0", 0.50f, 0.54f, 0.72f, 0.74f, 12, ColGoldBright, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateNormButton(_statAllocBox.transform, "+", 0.74f, 0.54f, 0.94f, 0.74f, ColInput, ColGold, out _)
                .onClick.AddListener(() => AdjustPendingStat(true, 1));

            // INT stepper
            CreateNormText(_statAllocBox.transform, "INT", 0.06f, 0.30f, 0.28f, 0.50f, 12, ColText, TextAnchor.MiddleLeft, FontStyle.Bold);
            CreateNormButton(_statAllocBox.transform, "-", 0.30f, 0.30f, 0.48f, 0.50f, ColInput, ColGold, out _)
                .onClick.AddListener(() => AdjustPendingStat(false, -1));
            _statAllocIntText = CreateNormText(_statAllocBox.transform, "+0", 0.50f, 0.30f, 0.72f, 0.50f, 12, ColGoldBright, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateNormButton(_statAllocBox.transform, "+", 0.74f, 0.30f, 0.94f, 0.50f, ColInput, ColGold, out _)
                .onClick.AddListener(() => AdjustPendingStat(false, 1));

            CreateNormButton(_statAllocBox.transform, "CONFIRM", 0.05f, 0.05f, 0.48f, 0.24f, ColGold, new Color(0.08f, 0.09f, 0.11f), out _)
                .onClick.AddListener(ConfirmStatAlloc);
            CreateNormButton(_statAllocBox.transform, "CANCEL", 0.52f, 0.05f, 0.95f, 0.24f, ColInput, ColMuted, out _)
                .onClick.AddListener(() => { _pendingAddStr = 0; _pendingAddInt = 0; _statAllocBox.SetActive(false); });

            _statAllocBox.SetActive(false);
            _char3dModal.SetActive(false);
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
                if (_preview3D != null)
                {
                    if (_char3dRaw != null && _char3dRaw.texture == null && _preview3D.Texture != null)
                        _char3dRaw.texture = _preview3D.Texture;
                    _preview3D.ShowSelection(_world.SelfStyle, _world.EquippedSlots?.weapon?.itemId);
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
            float xpPct = Mathf.Clamp01((float)_world.SelfXp / Mathf.Max(1f, _world.SelfXpToNext)) * 100f;
            if (_char3dStatsText != null)
            {
                _char3dStatsText.text =
                    $"<b>{_world.SelfName}</b>  Lv.{_world.SelfLevel}\n" +
                    $"EXP: {xpPct:F1}%\n" +
                    $"HP: {_world.SelfHp}/{_world.SelfMaxHp}\n" +
                    $"MP: {_world.SelfMp}/{_world.SelfMaxMp}\n" +
                    $"STR: {_world.SelfStr}   INT: {_world.SelfInt}\n" +
                    $"Points: {_world.SelfStatPoints}\n" +
                    $"SP: {_world.SelfSp:N0}\n" +
                    $"Gold: {_world.SelfGold:N0}\n" +
                    $"Silk: {_world.SelfJade / 100}";
            }
            if (_statAllocBox != null && _statAllocBox.activeSelf)
                RefreshStatAllocLabels();

            foreach (var g in _char3dDynamic) Destroy(g);
            _char3dDynamic.Clear();

            var eq = _world.EquippedSlots;
            (string lbl, Net.InvItemDto it)[] left =
            {
                ("WPN", eq?.weapon), ("SHD", eq?.shield), ("HEAD", eq?.head), ("SHLD", eq?.shoulder),
                ("CHST", eq?.chest), ("GLOV", eq?.gloves), ("PANT", eq?.pants), ("BOOT", eq?.boots)
            };
            for (int i = 0; i < left.Length; i++)
            {
                int col = i % 2, row = i / 2;
                float x0 = 0.06f + col * 0.46f, y1 = 0.96f - row * 0.235f;
                SpawnEquipSlotCell(_char3dLeftEquip, left[i].lbl, left[i].it, x0, y1 - 0.21f, x0 + 0.42f, y1);
            }

            (string lbl, Net.InvItemDto it)[] right =
            {
                ("EAR", eq?.earring), ("NECK", eq?.necklace), ("RINGL", eq?.ringL),
                ("RINGR", eq?.ringR), ("AVDR", eq?.avatarDress), ("AVHT", eq?.avatarHat), ("AVAT", eq?.avatarAttach)
            };
            for (int i = 0; i < right.Length; i++)
            {
                int col = i % 2, row = i / 2;
                float x0 = 0.06f + col * 0.46f, y1 = 0.96f - row * 0.235f;
                SpawnEquipSlotCell(_char3dRightEquip, right[i].lbl, right[i].it, x0, y1 - 0.21f, x0 + 0.42f, y1);
            }
        }

        private void SpawnEquipSlotCell(RectTransform parent, string label, Net.InvItemDto item, float x0, float y0, float x1, float y1)
        {
            var cell = CreateNormBox("EqCell_" + label, parent, x0, y0, x1, y1, ColPanel);
            bool has = item != null && !string.IsNullOrEmpty(item.itemId);
            AddOutline(cell, has ? ColGold : ColGoldDim, 1f);
            CreateNormText(cell.transform, label, 0.04f, 0.04f, 0.96f, 0.34f, 9, ColMuted, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 11);
            if (has)
            {
                var ico = CreateNormBox("Ico", cell.transform, 0.14f, 0.34f, 0.86f, 0.94f, Color.clear).GetComponent<Image>();
                ico.preserveAspect = true; ico.raycastTarget = false;
                ApplyIconAsync(ico, $"icons/sro_item_{item.itemId}.png", null);
            }
            _char3dDynamic.Add(cell);
        }

        #endregion

        #region 3. Auto-Hunt & Auto-Potion Config Modal

        private void BuildAutoConfigModal()
        {
            _autoConfigModal = CreateNormBox("AutoConfigModal", _modalCanvasRoot, 0.22f, 0.17f, 0.78f, 0.83f, ColPanel);
            _autoConfigModal.GetComponent<Image>().raycastTarget = true;
            AddOutline(_autoConfigModal, ColGold, 1.8f);

            CreateNormText(_autoConfigModal.transform, "AUTO-HUNT CONFIG", 0.04f, 0.86f, 0.86f, 0.96f, 20, ColGold, TextAnchor.MiddleLeft, FontStyle.Bold, 12, 24);
            CreateNormButton(_autoConfigModal.transform, "X", 0.90f, 0.86f, 0.97f, 0.96f, new Color(0.32f, 0.14f, 0.14f), ColText, out _)
                .onClick.AddListener(() => _autoConfigModal.SetActive(false));

            CreateNormButton(_autoConfigModal.transform, "COMBAT", 0.04f, 0.73f, 0.48f, 0.83f, ColGoldDim, ColGoldBright, out _)
                .onClick.AddListener(() => { _autoConfigTab = "combat"; RefreshAutoConfigModal(); });
            CreateNormButton(_autoConfigModal.transform, "RECOVERY", 0.52f, 0.73f, 0.96f, 0.83f, ColInput, ColText, out _)
                .onClick.AddListener(() => { _autoConfigTab = "recovery"; RefreshAutoConfigModal(); });

            _autoConfigBody = CreateNormBox("Body", _autoConfigModal.transform, 0.04f, 0.06f, 0.96f, 0.70f, ColInput).GetComponent<RectTransform>();
            AddOutline(_autoConfigBody.gameObject, ColGoldDim, 1f);
            _autoConfigModal.SetActive(false);
        }

        private void ToggleAutoConfigModal()
        {
            if (_autoConfigModal == null) return;
            bool next = !_autoConfigModal.activeSelf;
            CloseOtherModals(next ? _autoConfigModal : null);
            _autoConfigModal.SetActive(next);
            if (next) RefreshAutoConfigModal();
        }

        private void RefreshAutoConfigModal()
        {
            foreach (var g in _autoConfigDynamic) Destroy(g);
            _autoConfigDynamic.Clear();
            if (_world == null) return;

            if (_autoConfigTab == "combat")
            {
                AddConfigRow("Auto-Loot Nearby Drops", _world.AutoLootEnabled ? "ON" : "OFF", 0.70f, 0.92f,
                    () => _world.SetAutoConfig(!_world.AutoLootEnabled, _world.AutoZerkEnabled, _world.AutoHuntRadius, _world.AutoHpPotEnabled, _world.AutoHpThreshold, _world.AutoMpPotEnabled, _world.AutoMpThreshold),
                    _world.AutoLootEnabled);

                AddConfigRow("Auto-Berserk (at 5 Orbs)", _world.AutoZerkEnabled ? "ON" : "OFF", 0.42f, 0.64f,
                    () => _world.SetAutoConfig(_world.AutoLootEnabled, !_world.AutoZerkEnabled, _world.AutoHuntRadius, _world.AutoHpPotEnabled, _world.AutoHpThreshold, _world.AutoMpPotEnabled, _world.AutoMpThreshold),
                    _world.AutoZerkEnabled);

                AddConfigRow("Hunt Radius", $"{_world.AutoHuntRadius:F0}m", 0.14f, 0.36f,
                    () =>
                    {
                        float nextR = _world.AutoHuntRadius < 22f ? 30f : _world.AutoHuntRadius < 42f ? 50f : 15f;
                        _world.SetAutoConfig(_world.AutoLootEnabled, _world.AutoZerkEnabled, nextR, _world.AutoHpPotEnabled, _world.AutoHpThreshold, _world.AutoMpPotEnabled, _world.AutoMpThreshold);
                    },
                    true);
            }
            else
            {
                AddConfigRow("Auto-HP Potion", _world.AutoHpPotEnabled ? "ON" : "OFF", 0.74f, 0.93f,
                    () => _world.SetAutoConfig(_world.AutoLootEnabled, _world.AutoZerkEnabled, _world.AutoHuntRadius, !_world.AutoHpPotEnabled, _world.AutoHpThreshold, _world.AutoMpPotEnabled, _world.AutoMpThreshold),
                    _world.AutoHpPotEnabled);

                AddConfigRow("HP Threshold", $"< {_world.AutoHpThreshold}%", 0.52f, 0.71f,
                    () =>
                    {
                        int cur = _world.AutoHpThreshold;
                        int next = cur < 40 ? 50 : cur < 60 ? 70 : cur < 80 ? 85 : 30;
                        _world.SetAutoConfig(_world.AutoLootEnabled, _world.AutoZerkEnabled, _world.AutoHuntRadius, _world.AutoHpPotEnabled, next, _world.AutoMpPotEnabled, _world.AutoMpThreshold);
                    },
                    true);

                AddConfigRow("Auto-MP Potion", _world.AutoMpPotEnabled ? "ON" : "OFF", 0.28f, 0.47f,
                    () => _world.SetAutoConfig(_world.AutoLootEnabled, _world.AutoZerkEnabled, _world.AutoHuntRadius, _world.AutoHpPotEnabled, _world.AutoHpThreshold, !_world.AutoMpPotEnabled, _world.AutoMpThreshold),
                    _world.AutoMpPotEnabled);

                AddConfigRow("MP Threshold", $"< {_world.AutoMpThreshold}%", 0.06f, 0.25f,
                    () =>
                    {
                        int cur = _world.AutoMpThreshold;
                        int next = cur < 40 ? 50 : cur < 60 ? 70 : 30;
                        _world.SetAutoConfig(_world.AutoLootEnabled, _world.AutoZerkEnabled, _world.AutoHuntRadius, _world.AutoHpPotEnabled, _world.AutoHpThreshold, _world.AutoMpPotEnabled, next);
                    },
                    true);
            }
        }

        private void AddConfigRow(string label, string valText, float y0, float y1, Action onTap, bool highlight)
        {
            var row = CreateNormBox("CfgRow", _autoConfigBody, 0.04f, y0, 0.96f, y1, ColPanel);
            AddOutline(row, ColGoldDim, 1f);
            CreateNormText(row.transform, label, 0.04f, 0.10f, 0.66f, 0.90f, 14, ColText, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 18);
            var b = CreateNormButton(row.transform, valText, 0.70f, 0.14f, 0.96f, 0.86f,
                highlight ? new Color(0.18f, 0.34f, 0.20f, 0.95f) : ColInput, highlight ? ColGoldBright : ColMuted, out _);
            b.onClick.AddListener(() => { onTap?.Invoke(); RefreshAutoConfigModal(); });
            _autoConfigDynamic.Add(row);
        }

        #endregion

        #region 4. Interactive 2-Column Jangan Zone Map + Auto-Walk

        private void BuildZoneMapModal()
        {
            _zoneMapModal = CreateNormBox("ZoneMapModal", _modalCanvasRoot, 0.06f, 0.08f, 0.94f, 0.92f, ColPanel);
            _zoneMapModal.GetComponent<Image>().raycastTarget = true;
            AddOutline(_zoneMapModal, ColGold, 1.8f);

            CreateNormText(_zoneMapModal.transform, "JANGAN ZONE MAP  (Tap Pin or Map to Auto-Walk)", 0.025f, 0.90f, 0.88f, 0.975f,
                18, ColGold, TextAnchor.MiddleLeft, FontStyle.Bold, 11, 22);
            CreateNormButton(_zoneMapModal.transform, "X", 0.92f, 0.90f, 0.975f, 0.975f, new Color(0.32f, 0.14f, 0.14f), ColText, out _)
                .onClick.AddListener(() => _zoneMapModal.SetActive(false));

            // Left sidebar (28%)
            var side = CreateNormBox("MapSidebar", _zoneMapModal.transform, 0.02f, 0.04f, 0.28f, 0.88f, ColInput);
            AddOutline(side, ColGoldDim, 1f);
            CreateNormButton(side.transform, "MONSTERS", 0.03f, 0.90f, 0.36f, 0.98f, ColGoldDim, ColGoldBright, out _)
                .onClick.AddListener(() => { _mapTab = "monsters"; RefreshZoneMapModal(); });
            CreateNormButton(side.transform, "NPCs", 0.38f, 0.90f, 0.67f, 0.98f, ColPanel, ColText, out _)
                .onClick.AddListener(() => { _mapTab = "npcs"; RefreshZoneMapModal(); });
            CreateNormButton(side.transform, "WORLD", 0.69f, 0.90f, 0.97f, 0.98f, ColPanel, ColText, out _)
                .onClick.AddListener(() => { _mapTab = "world"; RefreshZoneMapModal(); });
            _mapSidebarArea = CreateNormBox("ListArea", side.transform, 0.02f, 0.02f, 0.98f, 0.88f, Color.clear).GetComponent<RectTransform>();

            // Right map panel (72% -> 0.30..0.98)
            var mapPanel = CreateNormBox("MapPanel", _zoneMapModal.transform, 0.30f, 0.04f, 0.98f, 0.88f, new Color(0.06f, 0.09f, 0.12f, 1f));
            AddOutline(mapPanel, ColGold, 1.3f);
            _mapCanvasArea = mapPanel.GetComponent<RectTransform>();

            _mapBgImage = CreateNormBox("MapTex", mapPanel.transform, 0f, 0f, 1f, 1f, new Color(0.18f, 0.22f, 0.18f, 1f)).GetComponent<Image>();
            _mapBgImage.raycastTarget = true;
            _mapBgImage.preserveAspect = false;
            var click = _mapBgImage.gameObject.AddComponent<MapSurfaceClickHandler>();
            click.MapRect = _mapCanvasArea;
            click.OnNormalizedClick = uv =>
            {
                float wx = Mathf.Lerp(MapMinX, MapMaxX, uv.x);
                float wz = Mathf.Lerp(MapMinZ, MapMaxZ, uv.y);
                _zoneMapModal.SetActive(false);
                _world.StartAutoWalk(wx, wz, $"({wx:F0}, {wz:F0})");
            };

            _mapPlayerMarker = CreateNormBox("PlayerMarker", mapPanel.transform, 0.48f, 0.48f, 0.52f, 0.52f, ColGoldBright).GetComponent<Image>();
            _mapPlayerMarker.sprite = _circleSprite;
            _mapPlayerMarker.raycastTarget = false;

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
                LoadZoneMapImageAsync();
                RefreshZoneMapModal();
            }
        }

        private async void LoadZoneMapImageAsync()
        {
            if (_cache == null || _mapBgImage == null) return;
            var sp = await _cache.LoadSpriteAsync("ground/baked/jangan/s_3_2.jpg");
            if (sp != null && _mapBgImage != null)
            {
                _mapBgImage.sprite = sp;
                _mapBgImage.color = Color.white;
            }
        }

        private void RefreshZoneMapModal()
        {
            foreach (var g in _mapDynamic) Destroy(g);
            _mapDynamic.Clear();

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
                Color btnCol = pin.Kind == "npc" ? new Color(0.12f, 0.24f, 0.18f, 0.95f) : pin.Kind == "zone" ? new Color(0.18f, 0.18f, 0.26f, 0.95f) : ColPanel;
                var b = CreateNormButton(_mapSidebarArea, txt, 0.02f, y1 - h + 0.008f, 0.98f, y1, btnCol, ColText, out _);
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

            // Draw clickable pins on Jangan map right panel (Monsters + NPCs)
            if (_mapTab != "world")
            {
                AddPinsOnMap(GameCatalogs.JanganMonsterPins, new Color(0.95f, 0.24f, 0.20f, 0.95f), 0.018f);
                AddPinsOnMap(GameCatalogs.JanganNpcPins, new Color(0.24f, 0.92f, 0.44f, 0.95f), 0.020f);
            }

            UpdateZoneMapPlayerMarker();
        }

        private void AddPinsOnMap(MapPinDef[] pins, Color col, float halfSize)
        {
            for (int i = 0; i < pins.Length; i++)
            {
                var pin = pins[i];
                float u = Mathf.Clamp(Mathf.InverseLerp(MapMinX, MapMaxX, pin.X), 0.05f, 0.95f);
                float v = Mathf.Clamp(Mathf.InverseLerp(MapMinZ, MapMaxZ, pin.Z), 0.05f, 0.95f);
                var dotGo = CreateNormBox("Pin_" + pin.Id, _mapCanvasArea, u - halfSize, v - halfSize, u + halfSize, v + halfSize, col);
                var img = dotGo.GetComponent<Image>();
                img.sprite = _circleSprite;
                img.raycastTarget = true;
                var pCopy = pin;
                dotGo.AddComponent<Button>().onClick.AddListener(() =>
                {
                    _zoneMapModal.SetActive(false);
                    _world.StartAutoWalk(pCopy.X, pCopy.Z, pCopy.Label);
                });
                _mapDynamic.Add(dotGo);
            }
        }

        private void UpdateZoneMapPlayerMarker()
        {
            if (_mapPlayerMarker == null || _world == null) return;
            float u = Mathf.Clamp(Mathf.InverseLerp(MapMinX, MapMaxX, _world.SelfPosition.x), 0.03f, 0.97f);
            float v = Mathf.Clamp(Mathf.InverseLerp(MapMinZ, MapMaxZ, _world.SelfPosition.z), 0.03f, 0.97f);
            SetAnchors(_mapPlayerMarker.rectTransform, u - 0.022f, v - 0.026f, u + 0.022f, v + 0.026f);
            _mapPlayerMarker.transform.SetAsLastSibling();
        }

        #endregion

        #region 5. Settings Modal (Audio / Graphics / Download Packs / Account)

        private void BuildSettingsModal()
        {
            _settingsModal = CreateNormBox("SettingsModal", _modalCanvasRoot, 0.14f, 0.11f, 0.86f, 0.89f, ColPanel);
            _settingsModal.GetComponent<Image>().raycastTarget = true;
            AddOutline(_settingsModal, ColGold, 1.8f);

            CreateNormText(_settingsModal.transform, "SETTINGS", 0.03f, 0.89f, 0.86f, 0.97f, 20, ColGold, TextAnchor.MiddleLeft, FontStyle.Bold, 12, 24);
            CreateNormButton(_settingsModal.transform, "X", 0.91f, 0.89f, 0.97f, 0.97f, new Color(0.32f, 0.14f, 0.14f), ColText, out _)
                .onClick.AddListener(() => { _clearCacheConfirm = false; _settingsModal.SetActive(false); });

            string[] tabs = { "AUDIO", "GRAPHICS", "PACKS", "ACCOUNT" };
            string[] keys = { "audio", "graphics", "packs", "account" };
            for (int i = 0; i < tabs.Length; i++)
            {
                string k = keys[i];
                float x0 = 0.03f + i * 0.238f;
                CreateNormButton(_settingsModal.transform, tabs[i], x0, 0.77f, x0 + 0.224f, 0.865f, ColInput, ColGold, out _)
                    .onClick.AddListener(() =>
                    {
                        _settingsTab = k;
                        _clearCacheConfirm = false;
                        if (k == "packs") LoadPacksManifestForSettings();
                        RefreshSettingsModal();
                    });
            }

            _settingsBody = CreateNormBox("Body", _settingsModal.transform, 0.03f, 0.05f, 0.97f, 0.74f, ColInput).GetComponent<RectTransform>();
            AddOutline(_settingsBody.gameObject, ColGoldDim, 1f);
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
            _cachedManifest = await _cache.FetchPacksManifestAsync(false);
            if (_settingsModal != null && _settingsModal.activeSelf && _settingsTab == "packs" && !_settingsPackDownloading)
                RefreshSettingsModal();
        }

        private void RefreshSettingsModal()
        {
            foreach (var g in _settingsDynamic) Destroy(g);
            _settingsDynamic.Clear();
            _settingsPackBarFill = null;
            _settingsPackStatus = null;
            if (_world == null) return;

            if (_settingsTab == "audio")
            {
                AddSettingsRow("Background Music (Jangan)", _world.MusicEnabled ? "ON" : "OFF", 0.64f, 0.86f,
                    () => _world.SetMusicEnabled(!_world.MusicEnabled), _world.MusicEnabled);
                AddSettingsRow("Sound Effects (SFX)", _world.SfxEnabled ? "ON" : "OFF", 0.36f, 0.58f,
                    () => _world.SetSfxEnabled(!_world.SfxEnabled), _world.SfxEnabled);
            }
            else if (_settingsTab == "graphics")
            {
                AddSettingsRow("Low  (30 FPS  •  75m draw distance)", _world.GraphicsQuality == 0 ? "ACTIVE" : "SELECT", 0.68f, 0.90f,
                    () => _world.SetGraphicsQuality(0), _world.GraphicsQuality == 0);
                AddSettingsRow("Medium  (45 FPS  •  110m draw distance)", _world.GraphicsQuality == 1 ? "ACTIVE" : "SELECT", 0.40f, 0.62f,
                    () => _world.SetGraphicsQuality(1), _world.GraphicsQuality == 1);
                AddSettingsRow("High  (60 FPS  •  150m draw distance)", _world.GraphicsQuality == 2 ? "ACTIVE" : "SELECT", 0.12f, 0.34f,
                    () => _world.SetGraphicsQuality(2), _world.GraphicsQuality == 2);
            }
            else if (_settingsTab == "packs")
            {
                PackInfoDto core = FindPack("jangan_core_v1");
                PackInfoDto full = FindPack("jangan_full_v1");
                bool coreDone = _cache != null && _cache.IsPackInstalled("jangan_core_v1");
                bool fullDone = _cache != null && _cache.IsPackInstalled("jangan_full_v1");

                string coreSize = core != null ? $"{core.sizeBytes / (1024f * 1024f):F1} MB • {core.fileCount} files" : "58.8 MB";
                string fullSize = full != null ? $"{full.sizeBytes / (1024f * 1024f):F1} MB • {full.fileCount} files" : "287.3 MB";

                AddPackCard($"Jangan Core Pack ({coreSize})", coreDone ? "INSTALLED" : "DOWNLOAD", 0.66f, 0.93f, coreDone,
                    () => StartPackDownloadFromSettings("jangan_core_v1"));
                AddPackCard($"Jangan Full HD Pack ({fullSize})", fullDone ? "INSTALLED" : "DOWNLOAD", 0.36f, 0.63f, fullDone,
                    () => StartPackDownloadFromSettings("jangan_full_v1"));

                long bytes = _cache != null ? _cache.GetTotalCacheBytes() : 0;
                var info = CreateNormText(_settingsBody, $"Local Cache: {bytes / (1024f * 1024f):F1} MB", 0.04f, 0.22f, 0.56f, 0.33f,
                    13, ColGoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 15);
                _settingsDynamic.Add(info.gameObject);

                var clrBtn = CreateNormButton(_settingsBody, _clearCacheConfirm ? "TAP TO CONFIRM" : "CLEAR CACHE",
                    0.60f, 0.22f, 0.96f, 0.33f, new Color(0.36f, 0.14f, 0.14f), ColText, out _);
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
                    0.04f, 0.11f, 0.96f, 0.20f, 12, ColText, TextAnchor.MiddleCenter, FontStyle.Normal, 8, 14);
                _settingsDynamic.Add(_settingsPackStatus.gameObject);

                var (fill, _) = CreateNormBar(_settingsBody, ColGold, string.Empty, 0.04f, 0.03f, 0.96f, 0.10f);
                _settingsPackBarFill = fill;
                SetBarFill(_settingsPackBarFill, 0f);
                _settingsDynamic.Add(_settingsPackBarFill.transform.parent.gameObject);
            }
            else
            {
                AddSettingsRow("Switch Character", "SWITCH", 0.58f, 0.82f, () =>
                {
                    _settingsModal.SetActive(false);
                    _world.SwitchCharacter();
                    ShowScreen(ScreenMode.CharSelect);
                    LoadCharacters();
                }, true);
                AddSettingsRow("Logout Account", "LOGOUT", 0.28f, 0.52f, () =>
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
            var row = CreateNormBox("SetRow", _settingsBody, 0.04f, y0, 0.96f, y1, ColPanel);
            AddOutline(row, ColGoldDim, 1f);
            CreateNormText(row.transform, label, 0.04f, 0.10f, 0.68f, 0.90f, 14, ColText, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 17);
            var b = CreateNormButton(row.transform, btnLabel, 0.72f, 0.14f, 0.96f, 0.86f,
                highlight ? new Color(0.18f, 0.34f, 0.20f, 0.95f) : new Color(0.28f, 0.14f, 0.15f, 0.95f),
                highlight ? ColGoldBright : ColText, out _);
            b.onClick.AddListener(() => { onTap?.Invoke(); if (_settingsModal.activeSelf) RefreshSettingsModal(); });
            _settingsDynamic.Add(row);
        }

        private void AddPackCard(string label, string btnLabel, float y0, float y1, bool installed, Action onTap)
        {
            var row = CreateNormBox("PackCard", _settingsBody, 0.04f, y0, 0.96f, y1, ColPanel);
            AddOutline(row, installed ? ColGold : ColGoldDim, 1f);
            CreateNormText(row.transform, label, 0.04f, 0.10f, 0.68f, 0.90f, 13, ColText, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 16);
            var b = CreateNormButton(row.transform, btnLabel, 0.72f, 0.16f, 0.96f, 0.84f,
                installed ? new Color(0.18f, 0.34f, 0.20f, 0.95f) : ColGold,
                installed ? ColGoldBright : new Color(0.08f, 0.09f, 0.11f), out _);
            b.onClick.AddListener(() => onTap?.Invoke());
            _settingsDynamic.Add(row);
        }

        #endregion
    }
}
