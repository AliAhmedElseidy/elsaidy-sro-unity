using System;
using System.Collections.Generic;
using Elsaidy.Sro.Net;
using Elsaidy.Sro.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Elsaidy.Sro.UI
{
    /// <summary>
    /// Modals for RuntimeUI (partial class):
    /// - INV / CHAR (stats, 15 equipment slots, 32-slot bag)
    /// - SKL (SP, race-matched masteries + LV UP, skills + LEARN + ASSIGN to F1-F4 slots 1-8)
    /// - F10 Item Mall (Silk/Jade balance, 5 category tabs, real icons, BUY)
    /// - NPC Modal (Shop BUY/SELL, Teleporter destinations, Dialog greeting)
    /// Pure normalized percentage anchors — ZERO LayoutGroups/Masks.
    /// </summary>
    public partial class RuntimeUI
    {
        // INV / CHAR modal
        private GameObject _invModal;
        private Text _invStatsText;
        private RectTransform _invEquipArea;
        private RectTransform _invBagArea;
        private readonly List<GameObject> _invDynamic = new List<GameObject>();

        // SKL modal (Authentic vSRO "S" window with custom touch-drag vertical scrolling — ZERO ScrollRect/Mask)
        [Serializable]
        private class SkillCatalogEntry
        {
            public string m;
            public string s;
            public string g;
            public string id1;
            public string n;
            public string ic;
            public int req;
            public int sp;
            public float cd;
            public int max;
        }
        [Serializable]
        private class SkillCatalogWrapper
        {
            public SkillCatalogEntry[] skills;
        }
        private GameObject _sklModal;
        private Text _sklSpText;
        private Image _sklRightBgImg;
        private Text _sklCapText;
        private RectTransform _sklTabsArea;
        private RectTransform _sklListArea;
        private RectTransform _sklScrollThumb;
        private Text _sklInspectText;
        private Button _sklLearnBtn;
        private Text _sklLearnBtnText;
        private string _activeMasteryId = "bicheon";
        private string _pendingAssignGroupId;
        private SkillCatalogEntry _selectedSkillEntry;
        private List<SkillCatalogEntry> _allCatalogSkills;
        private readonly Dictionary<string, string> _skillIconLookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _skillNameLookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private bool _catalogLoadStarted;
        private bool _hotbarAutoPopulated;
        private float _sklScrollY;
        private float _sklScrollMax;
        private float _sklScrollVel;
        private readonly List<(GameObject go, float yTop, float yBot)> _sklScrollRows = new List<(GameObject, float, float)>();
        private readonly List<GameObject> _sklDynamic = new List<GameObject>();

        // F10 Mall modal (Run #27: 3-column Silkroad Mall w/ live 3D Avatar try-on preview)
        private GameObject _mallModal;
        private Image _mallBannerImg;
        private Text _mallBalanceText;
        private RectTransform _mallTabsArea;
        private RectTransform _mallGridArea;
        private RawImage _mallPreviewRaw;
        private Text _mallPreviewLabel;
        private string _activeMallTab = "Avatars";
        private int _mallPage;
        private EquipSlotsDto _mallPreviewEquip;
        private string _mallPreviewLabelText = "Live Character Look";
        private readonly List<GameObject> _mallDynamic = new List<GameObject>();

        // NPC modal
        private GameObject _npcModal;
        private Text _npcTitleText;
        private RectTransform _npcBodyArea;
        private WorldEntity _activeNpc;
        private string _npcTab = "buy";
        private readonly List<GameObject> _npcDynamic = new List<GameObject>();

        private void BuildAllModals()
        {
            BuildInvModal();
            BuildSkillModal();
            BuildMallModal();
            BuildNpcModal();
            BuildSromPanels();
            BuildSystemsModals();
        }

        private void CloseOtherModals(GameObject keep)
        {
            if (_invModal != null && _invModal != keep) _invModal.SetActive(false);
            if (_sklModal != null && _sklModal != keep) _sklModal.SetActive(false);
            if (_mallModal != null && _mallModal != keep) _mallModal.SetActive(false);
            if (_npcModal != null && _npcModal != keep) _npcModal.SetActive(false);
            CloseOtherSromPanels(keep);
            CloseOtherSystemsModals(keep);
            CloseOtherSocialModals(keep);
            SyncPreview3DState();
        }

        private void RefreshOpenModals()
        {
            if (_invModal != null && _invModal.activeSelf) RefreshInvModal();
            if (_sklModal != null && _sklModal.activeSelf) RefreshSkillModal();
            if (_mallModal != null && _mallModal.activeSelf) RefreshMallModal();
            if (_npcModal != null && _npcModal.activeSelf) RefreshNpcModal();
            RefreshOpenSromPanels();
            RefreshOpenSystemsModals();
            RefreshOpenSocialModals();
        }

        #region INV / CHAR Modal

        private void BuildInvModal()
        {
            _invModal = CreateOrnatePanel("InvCharModal", _modalCanvasRoot, 0.14f, 0.12f, 0.86f, 0.88f, true);
            var hdr = CreateOrnateHeader(_invModal.transform, "CHARACTER & INVENTORY", 0.015f, 0.885f, 0.985f, 0.975f);
            AttachWindowDrag(hdr, _invModal);
            CreateThemedButton(_invModal.transform, "X", 0.915f, 0.895f, 0.975f, 0.965f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => _invModal.SetActive(false));

            var statsBox = CreateOrnateSlot("Stats", _invModal.transform, 0.03f, 0.61f, 0.44f, 0.865f, false);
            _invStatsText = CreateNormText(statsBox.transform, "Stats", 0.05f, 0.06f, 0.95f, 0.94f, 13, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Normal, 9, 15);
            _invStatsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            SilkroadTheme.ApplyHudTextStyle(_invStatsText, false);

            var eqBox = CreateOrnateSlot("Equip", _invModal.transform, 0.03f, 0.05f, 0.44f, 0.59f, false);
            _invEquipArea = eqBox.GetComponent<RectTransform>();

            var bagBox = CreateOrnateSlot("Bag", _invModal.transform, 0.46f, 0.05f, 0.97f, 0.865f, false);
            _invBagArea = bagBox.GetComponent<RectTransform>();
            _invModal.SetActive(false);
        }

        private void ToggleInvModal()
        {
            if (_invModal == null) return;
            bool next = !_invModal.activeSelf;
            CloseOtherModals(next ? _invModal : null);
            _invModal.SetActive(next);
            if (next)
            {
                _ = GameCatalogs.EnsureItemTooltipCatalogLoadedAsync(_cache);
                _invModal.transform.SetAsLastSibling();
                RefreshInvModal();
            }
        }

        private void RefreshInvModal()
        {
            if (_invStatsText != null)
            {
                _invStatsText.text =
                    $"{_world.SelfName}  Lv.{_world.SelfLevel}\n" +
                    $"HP: {_world.SelfHp}/{_world.SelfMaxHp}   MP: {_world.SelfMp}/{_world.SelfMaxMp}\n" +
                    $"STR: {_world.SelfStr}   INT: {_world.SelfInt}   SP: {_world.SelfSp}\n" +
                    $"Gold: {_world.GetDisplayGold():N0}";
            }
            foreach (var g in _invDynamic) Destroy(g);
            _invDynamic.Clear();

            var eq = _world.EquippedSlots;
            // Exact server equip index mapping (KUSAM_YUVALARI 0..14)
            (string lbl, Net.InvItemDto it, string sil, int eqIdx)[] slots =
            {
                ("WPN", eq?.weapon, "slot_weapon", 0), ("SHD", eq?.shield, "slot_shield", 1), ("HEAD", eq?.head, "slot_head", 2),
                ("SHLD", eq?.shoulder, "slot_shoulder", 3), ("CHST", eq?.chest, "slot_chest", 4), ("GLOV", eq?.gloves, "slot_gloves", 5),
                ("PANT", eq?.pants, "slot_pants", 6), ("BOOT", eq?.boots, "slot_boots", 7), ("EAR", eq?.earring, "slot_earring", 11),
                ("NECK", eq?.necklace, "slot_necklace", 12), ("RINGL", eq?.ringL, "slot_ring_l", 13), ("RINGR", eq?.ringR, "slot_ring_r", 14),
                ("AVDR", eq?.avatarDress, "slot_dress", 8), ("AVHT", eq?.avatarHat, "slot_dress", 9), ("AVAT", eq?.avatarAttach, "slot_dress", 10)
            };
            for (int i = 0; i < slots.Length; i++)
            {
                float x0 = 0.03f + (i % 3) * 0.32f, y1 = 0.96f - (i / 3) * 0.188f;
                bool has = slots[i].it != null && !string.IsNullOrEmpty(slots[i].it.itemId);
                var cell = CreateOrnateSlot($"Eq_{i}", _invEquipArea, x0, y1 - 0.165f, x0 + 0.29f, y1, has);
                var eqLblTxt = CreateNormText(cell.transform, slots[i].lbl, 0.06f, 0.05f, 0.94f, 0.34f, 9, has ? SilkroadTheme.GoldBright : SilkroadTheme.MutedText, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 11);
                var ico = CreateNormBox("Icon", cell.transform, 0.10f, 0.10f, 0.90f, 0.90f, Color.clear).GetComponent<Image>();
                ico.preserveAspect = true; ico.raycastTarget = false;
                if (has)
                {
                    SetAnchors(ico.rectTransform, 0.16f, 0.34f, 0.84f, 0.93f);
                    var eqItem = slots[i].it;
                    string eqLbl = slots[i].lbl;
                    int eqSlotIdx = slots[i].eqIdx;
                    cell.GetComponent<Image>().raycastTarget = true;
                    cell.AddComponent<Button>().onClick.AddListener(() => ShowItemTooltip(eqItem, eqItem.itemId, $"Equipped ({eqLbl})", "UNEQUIP", () =>
                    {
                        if (_world.UnequipSlot(eqSlotIdx))
                            ShowToast($"Unequipped {GameCatalogs.GetItemDisplayName(eqItem.itemId)}");
                    }));
                    ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(eqItem.itemId, _world.SelfGender), null);
                    if (eqItem.plus > 0)
                    {
                        var pTxt = CreateNormText(cell.transform, $"+{eqItem.plus}", 0.50f, 0.65f, 0.96f, 0.96f, 9, SilkroadTheme.GoldBright, TextAnchor.UpperRight, FontStyle.Bold, 7, 11);
                        SilkroadTheme.ApplyHudTextStyle(pTxt, true);
                    }
                }
                else if (!string.IsNullOrEmpty(slots[i].sil))
                {
                    Sprite eqSil = GetEquipmentSilhouetteSprite(slots[i].sil);
                    if (eqSil != null)
                    {
                        ico.sprite = eqSil;
                        ico.color = new Color(1f, 1f, 1f, 0.88f);
                        eqLblTxt.gameObject.SetActive(false);
                    }
                    else
                    {
                        SetAnchors(ico.rectTransform, 0.16f, 0.34f, 0.84f, 0.93f);
                        ApplyTintedIconAsync(ico, $"ui/equip/{slots[i].sil}.png", new Color(1f, 1f, 1f, 0.55f));
                    }
                }
                _invDynamic.Add(cell);
            }

            var bag = _world.InventoryBag;
            int max = bag != null ? Mathf.Min(32, bag.Length) : 32;
            for (int i = 0; i < max; i++)
            {
                float x0 = 0.02f + (i % 8) * 0.121f, y1 = 0.96f - (i / 8) * 0.23f;
                var item = (bag != null && i < bag.Length) ? bag[i] : null;
                bool has = item != null && !string.IsNullOrEmpty(item.itemId);
                var cell = CreateOrnateSlot($"Bag_{i}", _invBagArea, x0, y1 - 0.20f, x0 + 0.11f, y1, has);
                cell.GetComponent<Image>().raycastTarget = true;
                int slotIdx = i;
                var bItem = item;
                cell.AddComponent<Button>().onClick.AddListener(() =>
                {
                    if (!has) return;
                    bool isEq = GameCatalogs.IsEquippableItem(bItem.itemId);
                    ShowItemTooltip(bItem, bItem.itemId, $"Bag Slot {slotIdx + 1}", isEq ? "EQUIP" : "USE", () =>
                    {
                        if (isEq)
                        {
                            if (_world.EquipBagSlot(slotIdx))
                                ShowToast($"Equipped {GameCatalogs.GetItemDisplayName(bItem.itemId)}");
                        }
                        else
                        {
                            _world.UseBagSlot(slotIdx);
                            ShowToast($"Used {GameCatalogs.GetItemDisplayName(bItem.itemId)}");
                        }
                    });
                });
                if (has)
                {
                    var ico = CreateNormBox("Icon", cell.transform, 0.10f, 0.16f, 0.90f, 0.90f, Color.clear).GetComponent<Image>();
                    ico.preserveAspect = true; ico.raycastTarget = false;
                    ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(item.itemId, _world.SelfGender), null);
                    if (item.plus > 0)
                    {
                        var pTxt = CreateNormText(cell.transform, $"+{item.plus}", 0.45f, 0.66f, 0.96f, 0.96f, 9, SilkroadTheme.GoldBright, TextAnchor.UpperRight, FontStyle.Bold, 7, 11);
                        SilkroadTheme.ApplyHudTextStyle(pTxt, true);
                    }
                    if (item.qty > 1)
                    {
                        var qty = CreateNormText(cell.transform, item.qty.ToString(), 0.05f, 0.02f, 0.95f, 0.34f, 10, SilkroadTheme.GoldBright, TextAnchor.LowerRight, FontStyle.Bold, 7, 12);
                        SilkroadTheme.ApplyHudTextStyle(qty, false);
                    }
                }
                _invDynamic.Add(cell);
            }
        }

        #endregion

        #region Authentic vSRO "S" Skills Window (Smooth Touch-Drag Scrolling — ZERO ScrollRect/Mask)

        private void BuildSkillModal()
        {
            _sklModal = CreateOrnatePanel("SkillModal", _modalCanvasRoot, 0.05f, 0.06f, 0.95f, 0.94f, true);
            var sklHdr = CreateOrnateHeader(_sklModal.transform, "SKILLS  (S)  •  Drag to move", 0.015f, 0.905f, 0.985f, 0.982f);
            // Make SKILLS (S) modal draggable anywhere on screen via its top title bar!
            var hdrBox = sklHdr.transform.parent.gameObject;
            var hdrImg = hdrBox.GetComponent<Image>();
            if (hdrImg != null) hdrImg.raycastTarget = true;
            var winDrag = hdrBox.AddComponent<ModalWindowDragHandler>();
            winDrag.WindowRt = _sklModal.GetComponent<RectTransform>();
            winDrag.BoundsRt = _modalCanvasRoot;
            CreateThemedButton(_sklModal.transform, "X", 0.925f, 0.912f, 0.978f, 0.975f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => { _pendingAssignGroupId = null; _sklModal.SetActive(false); });

            // LEFT COLUMN (~26% width): Vertical Masteries list + Cap + SP + [LEVEL UP MASTERY]
            var leftCol = CreateOrnateSlot("MasteryColumn", _sklModal.transform, 0.018f, 0.035f, 0.270f, 0.892f, false);
            _sklTabsArea = CreateNormBox("MasteryRows", leftCol.transform, 0.03f, 0.23f, 0.97f, 0.98f, Color.clear).GetComponent<RectTransform>();
            _sklCapText = CreateNormText(leftCol.transform, "Total: 0 / 300", 0.05f, 0.165f, 0.95f, 0.225f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 12);
            _sklSpText = CreateNormText(leftCol.transform, "SP: 0", 0.05f, 0.110f, 0.95f, 0.165f, 12, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 15);
            SilkroadTheme.ApplyHudTextStyle(_sklSpText, false);
            CreateThemedButton(leftCol.transform, "LEVEL UP MASTERY", 0.04f, 0.025f, 0.96f, 0.105f,
                SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 11)
                .onClick.AddListener(() => _world.RaiseMastery(_activeMasteryId));

            // RIGHT PANEL (~74% width): Smooth touch-drag scrollable Skill Series rows (NO full-screen click blocker!)
            var rightPanel = CreateOrnateSlot("SkillSeriesPanel", _sklModal.transform, 0.285f, 0.175f, 0.982f, 0.892f, false);
            _sklRightBgImg = rightPanel.GetComponent<Image>();
            if (SilkroadTheme.SkillTreeBgSprite != null)
            {
                _sklRightBgImg.sprite = SilkroadTheme.SkillTreeBgSprite;
                _sklRightBgImg.type = Image.Type.Sliced;
            }
            var vpGo = CreateNormBox("SkillScrollViewport", rightPanel.transform, 0.015f, 0.02f, 0.968f, 0.98f, Color.clear);
            vpGo.GetComponent<Image>().raycastTarget = true; // background drag surface BEHIND skill buttons
            _sklListArea = vpGo.GetComponent<RectTransform>();
            var vpDrag = vpGo.AddComponent<SkillScrollDragHandler>();
            vpDrag.OnPress = () => _sklScrollVel = 0f;
            vpDrag.OnScrollDelta = HandleSkillScrollDelta;

            // Right-edge scroll thumb indicator + small ▲ / ▼ backup scroll buttons
            var track = CreateNormBox("ScrollTrack", rightPanel.transform, 0.972f, 0.11f, 0.992f, 0.89f, new Color(0.11f, 0.085f, 0.055f, 0.88f));
            _sklScrollThumb = CreateNormBox("ScrollThumb", track.transform, 0.05f, 0.72f, 0.95f, 1f, SilkroadTheme.GoldMain).GetComponent<RectTransform>();
            CreateThemedButton(rightPanel.transform, "▲", 0.964f, 0.90f, 0.996f, 0.985f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 8)
                .onClick.AddListener(() => HandleSkillScrollDelta(-0.24f));
            CreateThemedButton(rightPanel.transform, "▼", 0.964f, 0.015f, 0.996f, 0.10f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 8)
                .onClick.AddListener(() => HandleSkillScrollDelta(0.24f));

            // BOTTOM INSPECT & ASSIGN BAR (strict bounds so text never collides with LEARN/UPGRADE!)
            var inspect = CreateOrnateSlot("InspectBar", _sklModal.transform, 0.285f, 0.035f, 0.982f, 0.162f, false);
            _sklInspectText = CreateNormText(inspect.transform, "Tap any skill icon above to inspect, upgrade, or assign.",
                0.02f, 0.08f, 0.43f, 0.92f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 12);
            _sklInspectText.supportRichText = true;
            _sklInspectText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _sklInspectText.verticalOverflow = VerticalWrapMode.Truncate;

            _sklLearnBtn = CreateThemedButton(inspect.transform, "LEARN", 0.45f, 0.16f, 0.60f, 0.84f,
                SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _sklLearnBtnText, 11);
            _sklLearnBtn.onClick.AddListener(() =>
            {
                if (_selectedSkillEntry != null)
                {
                    int curLv = _world.GetLearnedSkillLevel(_selectedSkillEntry.g);
                    string reqId = curLv > 0 ? $"{_selectedSkillEntry.g}_{Mathf.Min(_selectedSkillEntry.max, curLv + 1)}" : _selectedSkillEntry.id1;
                    _world.LearnSkill(reqId);
                }
            });

            var albl = CreateNormText(inspect.transform, "Slot:", 0.61f, 0.56f, 0.98f, 0.94f, 9, SilkroadTheme.GoldMain, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 11);
            SilkroadTheme.ApplyHudTextStyle(albl, false);
            for (int s = 0; s < 8; s++)
            {
                int slotIdx = s;
                float x0 = 0.61f + s * 0.046f;
                CreateThemedButton(inspect.transform, $"{s + 1}", x0, 0.10f, x0 + 0.043f, 0.58f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                    .onClick.AddListener(() =>
                    {
                        string gid = _selectedSkillEntry != null ? _selectedSkillEntry.g : _pendingAssignGroupId;
                        string gname = _selectedSkillEntry != null ? _selectedSkillEntry.n : gid;
                        if (!string.IsNullOrEmpty(gid))
                        {
                            AssignSkillToActiveSlot(slotIdx, gid, gname);
                            _pendingAssignGroupId = null;
                        }
                        else ShowToast("Tap a skill icon first");
                    });
            }
            _sklModal.SetActive(false);
        }

        private void SeedStarterLookup()
        {
            for (int i = 0; i < GameCatalogs.StarterSkills.Length; i++)
            {
                var s = GameCatalogs.StarterSkills[i];
                RegisterSkillLookup(s.GroupId, s.SkillId, s.Icon, s.Name);
            }
        }

        private void RegisterSkillLookup(string groupId, string skillId, string icon, string name)
        {
            string iconPath = string.IsNullOrEmpty(icon) ? null : $"icons/{icon}.png";
            void Put(string key)
            {
                if (string.IsNullOrEmpty(key)) return;
                if (!string.IsNullOrEmpty(iconPath)) _skillIconLookup[key] = iconPath;
                if (!string.IsNullOrEmpty(name)) _skillNameLookup[key] = name;
            }
            Put(groupId);
            Put(skillId);
            Put(WorldManager.StripSkillRankSuffix(groupId));
            Put(WorldManager.StripSkillRankSuffix(skillId));
        }

        private string ResolveSkillIconPath(string idOrGroup)
        {
            if (string.IsNullOrEmpty(idOrGroup)) return null;
            if (_skillIconLookup.TryGetValue(idOrGroup, out string p)) return p;
            string baseId = WorldManager.StripSkillRankSuffix(idOrGroup);
            if (_skillIconLookup.TryGetValue(baseId, out p)) return p;
            if (GameCatalogs.TryFindSkillByGroup(baseId, out var sd) && !string.IsNullOrEmpty(sd.Icon))
                return $"icons/{sd.Icon}.png";
            return null;
        }

        private string ResolveSkillDisplayName(string idOrGroup)
        {
            if (string.IsNullOrEmpty(idOrGroup)) return string.Empty;
            if (GameCatalogs.HasSkillNamesCatalog)
            {
                string en = GameCatalogs.GetSkillDisplayName(idOrGroup);
                if (!string.IsNullOrEmpty(en)) return en;
            }
            if (_skillNameLookup.TryGetValue(idOrGroup, out string n)) return n;
            string baseId = WorldManager.StripSkillRankSuffix(idOrGroup);
            if (_skillNameLookup.TryGetValue(baseId, out n)) return n;
            return GameCatalogs.GetSkillDisplayName(baseId);
        }

        private async void EnsureSkillCatalogLoadedAsync()
        {
            if (_skillIconLookup.Count == 0) SeedStarterLookup();
            if (_catalogLoadStarted || _cache == null) return;
            _catalogLoadStarted = true;
            try
            {
                string json = await _cache.LoadTextAsync("data/skills_ui_catalog.json");
                if (!string.IsNullOrEmpty(json))
                {
                    var wrap = JsonUtility.FromJson<SkillCatalogWrapper>(json);
                    if (wrap != null && wrap.skills != null && wrap.skills.Length > 0)
                    {
                        _allCatalogSkills = new List<SkillCatalogEntry>(wrap.skills);
                        for (int i = 0; i < _allCatalogSkills.Count; i++)
                        {
                            var sk = _allCatalogSkills[i];
                            RegisterSkillLookup(sk.g, sk.id1, sk.ic, sk.n);
                        }
                        AutoPopulateHotbarIfEmpty();
                        RefreshHotbarVisuals();
                        RefreshActiveBuffBar(true);
                        if (_sklModal != null && _sklModal.activeSelf)
                            RefreshSkillModal();
                    }
                }
            }
            catch { }
        }

        private void AutoPopulateHotbarIfEmpty()
        {
            if (_hotbarAutoPopulated || _world == null || _world.KnownSkills.Count == 0) return;
            bool anyAssigned = false;
            for (int s = 0; s < 8; s++)
                if (!string.IsNullOrEmpty(_hotbarSlots[0, s])) { anyAssigned = true; break; }
            if (anyAssigned) { _hotbarAutoPopulated = true; return; }

            // Preferred authentic Chinese combat & buff loadout for F1 slots 1..8
            string[] preferred =
            {
                "sword_smash", "sword_chain", "sword_geomgi", "sword_shield",
                "fire_gongup", "fire_gigongta", "lightning_gyeonggong", "cold_ganggi",
                "spear_pierce", "spear_spin", "bow_critical", "bow_chain"
            };
            var picked = new List<string>();
            for (int i = 0; i < preferred.Length && picked.Count < 8; i++)
            {
                foreach (string sk in _world.KnownSkills)
                {
                    if (sk.StartsWith(preferred[i], StringComparison.OrdinalIgnoreCase))
                    {
                        string grp = WorldManager.StripSkillRankSuffix(sk);
                        if (!picked.Contains(grp)) { picked.Add(grp); break; }
                    }
                }
            }
            // Top up any remaining slots with any other learned skills
            if (picked.Count < 8)
            {
                foreach (string sk in _world.KnownSkills)
                {
                    string grp = WorldManager.StripSkillRankSuffix(sk);
                    if (!picked.Contains(grp)) picked.Add(grp);
                    if (picked.Count >= 8) break;
                }
            }
            for (int i = 0; i < picked.Count && i < 8; i++)
            {
                _hotbarSlots[0, i] = picked[i];
                PlayerPrefs.SetString($"elsaidy_hb_0_{i}", picked[i]);
            }
            PlayerPrefs.Save();
            _hotbarAutoPopulated = true;
            RefreshHotbarVisuals();
        }

        private void ToggleSkillModal()
        {
            if (_sklModal == null) return;
            bool next = !_sklModal.activeSelf;
            CloseOtherModals(next ? _sklModal : null);
            _sklModal.SetActive(next);
            if (next)
            {
                EnsureSkillCatalogLoadedAsync();
                string race = _world != null ? _world.SelfRace : "chinese";
                bool valid = false;
                for (int i = 0; i < GameCatalogs.Masteries.Length; i++)
                    if (GameCatalogs.Masteries[i].Id == _activeMasteryId && string.Equals(GameCatalogs.Masteries[i].Race, race, StringComparison.OrdinalIgnoreCase))
                        valid = true;
                if (!valid) _activeMasteryId = string.Equals(race, "european", StringComparison.OrdinalIgnoreCase) ? "warrior" : "bicheon";
                _sklScrollY = 0f;
                RefreshSkillModal();
            }
        }

        private void HandleSkillScrollDelta(float dy)
        {
            _sklScrollY = Mathf.Clamp(_sklScrollY + dy, 0f, _sklScrollMax);
            _sklScrollVel = dy * 0.65f;
            ApplySkillScrollPositions();
        }

        private void TickSkillScrollInertia(float dt)
        {
            if (_sklModal == null || !_sklModal.activeSelf || Mathf.Abs(_sklScrollVel) < 0.0005f) return;
            _sklScrollY = Mathf.Clamp(_sklScrollY + _sklScrollVel, 0f, _sklScrollMax);
            _sklScrollVel *= Mathf.Exp(-7.5f * dt);
            ApplySkillScrollPositions();
        }

        private void ApplySkillScrollPositions()
        {
            for (int i = 0; i < _sklScrollRows.Count; i++)
            {
                var r = _sklScrollRows[i];
                if (r.go == null) continue;
                float top = r.yTop + _sklScrollY;
                float bot = r.yBot + _sklScrollY;
                bool inView = top > 0.01f && bot < 0.99f;
                if (r.go.activeSelf != inView) r.go.SetActive(inView);
                if (inView)
                {
                    var rt = r.go.GetComponent<RectTransform>();
                    SetAnchors(rt, 0.01f, Mathf.Clamp01(bot), 0.99f, Mathf.Clamp01(top));
                }
            }
            if (_sklScrollThumb != null)
            {
                float frac = _sklScrollMax <= 0.001f ? 1f : Mathf.Clamp(1f / (1f + _sklScrollMax), 0.14f, 0.95f);
                float t = _sklScrollMax <= 0.001f ? 0f : Mathf.Clamp01(_sklScrollY / _sklScrollMax);
                float yTop = 1f - t * (1f - frac);
                SetAnchors(_sklScrollThumb, 0.05f, Mathf.Max(0f, yTop - frac), 0.95f, yTop);
            }
        }

        private void RefreshSkillModal()
        {
            if (_sklSpText != null) _sklSpText.text = $"SP: {_world.SelfSp:N0}";
            foreach (var g in _sklDynamic) Destroy(g);
            _sklDynamic.Clear();
            _sklScrollRows.Clear();

            string race = _world != null ? _world.SelfRace : "chinese";
            var raceMasteries = new List<MasteryDef>();
            int totalMasteryLv = 0;
            for (int i = 0; i < GameCatalogs.Masteries.Length; i++)
            {
                if (string.Equals(GameCatalogs.Masteries[i].Race, race, StringComparison.OrdinalIgnoreCase))
                {
                    raceMasteries.Add(GameCatalogs.Masteries[i]);
                    if (_world.SelfMasteries.TryGetValue(GameCatalogs.Masteries[i].Id, out int mlv))
                        totalMasteryLv += mlv;
                }
            }
            if (_sklCapText != null) _sklCapText.text = $"Total Mastery: {totalMasteryLv} / {(string.Equals(race, "european", StringComparison.OrdinalIgnoreCase) ? 160 : 300)}";

            // Left vertical mastery column with authentic icons/sro_mastery_*.png
            float rowH = 0.98f / Mathf.Max(1, raceMasteries.Count);
            for (int i = 0; i < raceMasteries.Count; i++)
            {
                var m = raceMasteries[i];
                int lv = _world.SelfMasteries.TryGetValue(m.Id, out int ml) ? ml : 0;
                bool active = m.Id == _activeMasteryId;
                float y1 = 0.99f - i * rowH;
                var row = CreateOrnateSlot($"Mast_{m.Id}", _sklTabsArea, 0.01f, y1 - rowH + 0.010f, 0.99f, y1, active);
                row.GetComponent<Image>().raycastTarget = true;
                string mId = m.Id;
                row.AddComponent<Button>().onClick.AddListener(() => { _activeMasteryId = mId; _sklScrollY = 0f; _sklScrollVel = 0f; RefreshSkillModal(); });
                var mIco = CreateNormBox("Icon", row.transform, 0.04f, 0.12f, 0.25f, 0.88f, Color.clear).GetComponent<Image>();
                mIco.preserveAspect = true;
                ApplyIconAsync(mIco, $"icons/sro_mastery_{m.Id}.png", null);
                CreateNormText(row.transform, m.Name, 0.28f, 0.44f, 0.96f, 0.92f, 11, active ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 13);
                CreateNormText(row.transform, $"Lv.{lv}", 0.28f, 0.08f, 0.96f, 0.48f, 10, active ? new Color(0.55f, 0.98f, 0.72f) : SilkroadTheme.MutedText, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 12);
                _sklDynamic.Add(row);
            }

            // Build skill series list from full skills_ui_catalog.json (fallback to StarterSkills)
            var masterySkills = new List<SkillCatalogEntry>();
            if (_allCatalogSkills != null && _allCatalogSkills.Count > 0)
            {
                for (int i = 0; i < _allCatalogSkills.Count; i++)
                    if (string.Equals(_allCatalogSkills[i].m, _activeMasteryId, StringComparison.OrdinalIgnoreCase))
                        masterySkills.Add(_allCatalogSkills[i]);
            }
            if (masterySkills.Count == 0)
            {
                for (int i = 0; i < GameCatalogs.StarterSkills.Length; i++)
                {
                    var s = GameCatalogs.StarterSkills[i];
                    if (string.Equals(s.Mastery, _activeMasteryId, StringComparison.OrdinalIgnoreCase))
                        masterySkills.Add(new SkillCatalogEntry { m = s.Mastery, s = s.Mastery, g = s.GroupId, id1 = s.SkillId, n = s.Name, ic = s.Icon, req = s.ReqMastery, sp = s.SpCost, cd = s.CooldownSec, max = 9 });
                }
            }

            // Group into horizontal Skill Series rows (vSRO style)
            var seriesOrder = new List<string>();
            var seriesMap = new Dictionary<string, List<SkillCatalogEntry>>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < masterySkills.Count; i++)
            {
                var sk = masterySkills[i];
                if (!seriesMap.TryGetValue(sk.s, out var grp))
                {
                    grp = new List<SkillCatalogEntry>();
                    seriesMap[sk.s] = grp;
                    seriesOrder.Add(sk.s);
                }
                grp.Add(sk);
            }

            const float SeriesRowH = 0.235f;
            const float GapH = 0.018f;
            float cursorTop = 0.98f;
            for (int i = 0; i < seriesOrder.Count; i++)
            {
                string skey = seriesOrder[i];
                var grp = seriesMap[skey];
                float yBot = cursorTop - SeriesRowH;
                var row = CreateOrnateSlot($"Ser_{i}", _sklListArea, 0.01f, Mathf.Clamp01(yBot), 0.99f, Mathf.Clamp01(cursorTop), false);
                string title = FormatSeriesTitle(skey);
                CreateNormText(row.transform, title, 0.02f, 0.72f, 0.98f, 0.96f, 10, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 12);

                int maxPerRow = Mathf.Min(6, grp.Count);
                for (int j = 0; j < maxPerRow; j++)
                {
                    var sk = grp[j];
                    int curLv = _world.GetLearnedSkillLevel(sk.g);
                    bool learned = curLv > 0;
                    bool sel = _selectedSkillEntry != null && _selectedSkillEntry.g == sk.g;
                    float x0 = 0.02f + j * 0.160f;
                    var tile = CreateOrnateSlot($"Sk_{sk.g}", row.transform, x0, 0.06f, x0 + 0.148f, 0.70f, sel || learned);
                    if (!sel && !learned && SilkroadTheme.SkillSlotSprite != null)
                    {
                        var tImg = tile.GetComponent<Image>();
                        tImg.sprite = SilkroadTheme.SkillSlotSprite;
                        tImg.type = Image.Type.Sliced;
                    }
                    tile.GetComponent<Image>().raycastTarget = true;
                    if (sel)
                    {
                        var selRim = CreateNormBox("SelBorder", tile.transform, -0.02f, -0.02f, 1.02f, 1.02f, new Color(1f, 0.86f, 0.24f, 0.92f)).GetComponent<Image>();
                        selRim.sprite = SilkroadTheme.OrnateSlotSelectedSprite;
                        selRim.type = Image.Type.Sliced;
                        selRim.raycastTarget = false;
                        selRim.transform.SetAsFirstSibling();
                    }
                    var skCopy = sk;
                    var tileDrag = tile.AddComponent<SkillScrollDragHandler>();
                    tileDrag.ViewportRt = _sklListArea;
                    tileDrag.OnPress = () => _sklScrollVel = 0f;
                    tileDrag.OnScrollDelta = HandleSkillScrollDelta;
                    tileDrag.OnTap = () =>
                    {
                        _selectedSkillEntry = skCopy;
                        _pendingAssignGroupId = skCopy.g;
                        RefreshSkillInspectBar();
                        RefreshSkillModal();
                    };
                    var ico = CreateNormBox("Icon", tile.transform, 0.06f, 0.14f, 0.56f, 0.90f, Color.clear).GetComponent<Image>();
                    ico.preserveAspect = true;
                    ico.raycastTarget = false;
                    ApplyIconAsync(ico, $"icons/{sk.ic}.png", null);

                    // Learned level badge ("Lv.9") or "0" — non-blocking raycast
                    var lvBadge = CreateNormText(tile.transform, learned ? $"Lv.{curLv}" : "0",
                        0.56f, 0.50f, 0.96f, 0.92f, 9, learned ? new Color(0.55f, 0.98f, 0.72f) : SilkroadTheme.MutedText, TextAnchor.MiddleCenter, FontStyle.Bold, 6, 11);
                    lvBadge.raycastTarget = false;
                    SilkroadTheme.ApplyHudTextStyle(lvBadge, true);

                    // Crisp small [+] upgrade/learn button right on each tile (forwards drags too!)
                    var plusGo = CreateNormBox("BtnPlus", tile.transform, 0.60f, 0.08f, 0.94f, 0.46f, Color.white);
                    var pImg = plusGo.GetComponent<Image>();
                    pImg.sprite = learned ? SilkroadTheme.DarkButtonSprite : SilkroadTheme.GoldButtonSprite;
                    pImg.type = Image.Type.Sliced;
                    pImg.raycastTarget = true;
                    var pTxt = CreateNormText(plusGo.transform, "+", 0.05f, 0.05f, 0.95f, 0.95f, 10,
                        learned ? SilkroadTheme.GoldBright : new Color(0.10f, 0.07f, 0.03f), TextAnchor.MiddleCenter, FontStyle.Bold, 7, 13);
                    pTxt.raycastTarget = false;
                    if (learned) SilkroadTheme.ApplyHudTextStyle(pTxt, false);
                    var plusDrag = plusGo.AddComponent<SkillScrollDragHandler>();
                    plusDrag.ViewportRt = _sklListArea;
                    plusDrag.OnPress = () => _sklScrollVel = 0f;
                    plusDrag.OnScrollDelta = HandleSkillScrollDelta;
                    plusDrag.OnTap = () =>
                    {
                        _selectedSkillEntry = skCopy;
                        _pendingAssignGroupId = skCopy.g;
                        int cLv = _world.GetLearnedSkillLevel(skCopy.g);
                        string reqId = cLv > 0 ? $"{skCopy.g}_{Mathf.Min(skCopy.max, cLv + 1)}" : skCopy.id1;
                        _world.LearnSkill(reqId);
                    };

                    var nm = CreateNormText(tile.transform, ResolveSkillDisplayName(sk.g), 0.04f, 0.02f, 0.58f, 0.24f, 7, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Normal, 5, 8);
                    nm.raycastTarget = false;
                    nm.verticalOverflow = VerticalWrapMode.Truncate;
                }

                _sklDynamic.Add(row);
                _sklScrollRows.Add((row, cursorTop, yBot));
                cursorTop = yBot - GapH;
            }

            float contentHeight = 0.98f - cursorTop;
            _sklScrollMax = Mathf.Max(0f, contentHeight - 0.96f);
            _sklScrollY = Mathf.Clamp(_sklScrollY, 0f, _sklScrollMax);
            ApplySkillScrollPositions();
            RefreshSkillInspectBar();
        }

        private void RefreshSkillInspectBar()
        {
            if (_sklInspectText == null) return;
            if (_selectedSkillEntry == null)
            {
                _sklInspectText.text = "Tap any skill icon above to inspect, upgrade, or assign.";
                if (_sklLearnBtnText != null) _sklLearnBtnText.text = "LEARN";
                return;
            }
            int curLv = _world.GetLearnedSkillLevel(_selectedSkillEntry.g);
            bool learned = curLv > 0;
            string enName = ResolveSkillDisplayName(_selectedSkillEntry.g);
            _sklInspectText.text = $"<color=#f5d67a>{enName}</color>  {(learned ? $"<color=#7ef7a5>Lv.{curLv}/{_selectedSkillEntry.max}</color>" : $"0/{_selectedSkillEntry.max}")}\nReq Mastery Lv.{_selectedSkillEntry.req}  •  {_selectedSkillEntry.sp:N0} SP  •  CD {_selectedSkillEntry.cd:F1}s";
            if (_sklLearnBtnText != null) _sklLearnBtnText.text = learned ? "UPGRADE" : "LEARN";
        }

        private static readonly Dictionary<string, string> SeriesEnglishTitles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "sword_smash", "Smashing Series" },
            { "sword_chain", "Chain Sword Series" },
            { "sword_shield", "Shield Technique Series" },
            { "sword_geomgi", "Blade Force Series" },
            { "sword_hidden", "Hidden Blade Series" },
            { "sword_knockdown", "Killing Heaven Series" },
            { "sword_passive", "Shield Protection (Passive)" },
            { "spear_pierce", "Annihilating Blade Series" },
            { "spear_spin", "Fanning Spear Series" },
            { "spear_frontarea", "Heuksal Spear Series" },
            { "spear_stun", "Soul Spear Series" },
            { "spear_chain", "Ghost Spear Attack Series" },
            { "spear_passive", "Cheolsam Force (Passive)" },
            { "bow_critical", "Anti Devil Bow Series" },
            { "bow_chain", "Arrow Combo Series" },
            { "bow_call", "Hawk Training Series" },
            { "bow_pierce", "Autumn Wind Arrow Series" },
            { "bow_area", "Break Heaven Arrow Series" },
            { "bow_explosion", "Explosion Arrow Series" },
            { "bow_passive", "Mind Concentration (Passive)" },
            { "cold_gigongta", "Cold Force Series" },
            { "cold_ganggi", "Frost Guard Series" },
            { "cold_gigongjang", "Cold Wave Series" },
            { "cold_bingbyeok", "Frost Wall Series" },
            { "cold_bingpan", "Frost Nova Series" },
            { "cold_gigongsul", "Snow Storm Series" },
            { "cold_passive", "Cold Armor (Passive)" },
            { "lightning_gigongta", "Thunder Force Series" },
            { "lightning_gwantong", "Piercing Force Series" },
            { "lightning_gyeonggong", "Wind Walk Series" },
            { "lightning_chundung", "Lion Shout Series" },
            { "lightning_jipjung", "Concentration Series" },
            { "lightning_gigongsul", "Thunderbolt Series" },
            { "lightning_passive", "Heaven's Force (Passive)" },
            { "fire_gigongta", "Fire Force Series" },
            { "fire_shield", "Fire Shield Series" },
            { "fire_gongup", "Flame Body Series" },
            { "fire_ganggi", "Fire Protection Series" },
            { "fire_hwabyeok", "Fire Wall Series" },
            { "fire_gigongsul", "Flame Wave Series" },
            { "fire_combustion", "Fire Combustion Series" },
            { "fire_passive", "Flame Devil Force (Passive)" },
            { "water_selfheal", "Self Heal Series" },
            { "water_cure", "Force Cure Series" },
            { "water_curearea", "Cure Therapy Series" },
            { "water_heal", "Healing Hand Series" },
            { "water_resurrection", "Rebirth Art Series" },
            { "water_cycle", "Harmony Therapy Series" },
            { "water_harmony", "Force Increasing (Passive)" },
        };

        private static string FormatSeriesTitle(string series)
        {
            if (string.IsNullOrEmpty(series)) return "Skills";
            if (SeriesEnglishTitles.TryGetValue(series, out string nice))
                return nice;
            var parts = series.Replace("_", " ").Split(' ');
            for (int i = 0; i < parts.Length; i++)
                if (parts[i].Length > 0)
                    parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
            return string.Join(" ", parts) + " Series";
        }

        #endregion

        #region F10 Item Mall Modal (3-Column w/ Live 3D Avatar Try-On)

        private void BuildMallModal()
        {
            _mallModal = CreateOrnatePanel("MallModal", _modalCanvasRoot, 0.04f, 0.06f, 0.96f, 0.94f, true);
            var hdr = CreateOrnateHeader(_mallModal.transform, "F10  ITEM  MALL", 0.015f, 0.895f, 0.985f, 0.975f);
            AttachWindowDrag(hdr, _mallModal);
            _mallBannerImg = CreateNormBox("MallFrameAccent", _mallModal.transform, 0.015f, 0.895f, 0.985f, 0.975f,
                SilkroadTheme.MallFrameSprite != null ? new Color(1f, 1f, 1f, 0.25f) : Color.clear).GetComponent<Image>();
            _mallBannerImg.raycastTarget = false;
            if (SilkroadTheme.MallFrameSprite != null) _mallBannerImg.sprite = SilkroadTheme.MallFrameSprite;

            CreateThemedButton(_mallModal.transform, "X", 0.92f, 0.903f, 0.978f, 0.968f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => { _mallModal.SetActive(false); SyncPreview3DState(); });

            // LEFT COLUMN: Silk balance header + vertical category tabs
            var leftCol = CreateOrnateSlot("MallLeft", _mallModal.transform, 0.018f, 0.04f, 0.215f, 0.878f, false);
            var balBox = CreateOrnateSlot("SilkBal", leftCol.transform, 0.05f, 0.84f, 0.95f, 0.975f, true);
            _mallBalanceText = CreateNormText(balBox.transform, "0 Silk", 0.05f, 0.08f, 0.95f, 0.92f,
                13, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 16);
            SilkroadTheme.ApplyHudTextStyle(_mallBalanceText, true);
            _mallTabsArea = CreateNormBox("MallTabs", leftCol.transform, 0.04f, 0.06f, 0.96f, 0.82f, Color.clear).GetComponent<RectTransform>();

            // CENTER COLUMN: 2-col paginated item cards
            var centerCol = CreateOrnateSlot("MallCenter", _mallModal.transform, 0.228f, 0.04f, 0.688f, 0.878f, false);
            _mallGridArea = CreateNormBox("MallGrid", centerCol.transform, 0.02f, 0.11f, 0.98f, 0.97f, Color.clear).GetComponent<RectTransform>();
            CreateThemedButton(centerCol.transform, "▲ PREV", 0.08f, 0.02f, 0.46f, 0.095f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => { if (_mallPage > 0) { _mallPage--; RefreshMallModal(); } });
            CreateThemedButton(centerCol.transform, "▼ NEXT", 0.54f, 0.02f, 0.92f, 0.095f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => { _mallPage++; RefreshMallModal(); });

            // RIGHT COLUMN: Live 3D Avatar Try-On Viewport + [RESET LOOK]
            var rightCol = CreateOrnateSlot("MallPreview3D", _mallModal.transform, 0.70f, 0.04f, 0.982f, 0.878f, true);
            CreateNormText(rightCol.transform, "3D  TRY-ON  PREVIEW", 0.04f, 0.91f, 0.96f, 0.98f,
                11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);
            var spotImg = CreateNormBox("Spotlight", rightCol.transform, 0.03f, 0.18f, 0.97f, 0.90f, Color.white).GetComponent<Image>();
            spotImg.sprite = SilkroadTheme.SpotlightBgSprite;
            var rawGo = new GameObject("MallPreviewRaw");
            rawGo.transform.SetParent(rightCol.transform, false);
            _mallPreviewRaw = rawGo.AddComponent<RawImage>();
            _mallPreviewRaw.raycastTarget = true;
            if (_preview3D != null && _preview3D.Texture != null)
                _mallPreviewRaw.texture = _preview3D.Texture;
            SetAnchors(_mallPreviewRaw.rectTransform, 0.04f, 0.19f, 0.96f, 0.89f);
            var mDrag = rawGo.AddComponent<PreviewDragHandler>();
            mDrag.Preview = _preview3D;

            _mallPreviewLabel = CreateNormText(rightCol.transform, "Live Character Look", 0.04f, 0.11f, 0.96f, 0.18f,
                10, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 13);
            SilkroadTheme.ApplyHudTextStyle(_mallPreviewLabel, false);

            CreateThemedButton(rightCol.transform, "RESET LOOK", 0.14f, 0.025f, 0.86f, 0.105f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 11)
                .onClick.AddListener(ResetMallPreviewLook);

            _mallModal.SetActive(false);
        }

        private static InvItemDto CloneItemDto(InvItemDto s)
        {
            if (s == null || string.IsNullOrEmpty(s.itemId)) return null;
            return new InvItemDto { itemId = s.itemId, qty = s.qty, plus = s.plus, dur = s.dur, maxDur = s.maxDur, blues = s.blues };
        }

        private static EquipSlotsDto CloneEquipSlots(EquipSlotsDto src)
        {
            if (src == null) return new EquipSlotsDto();
            return new EquipSlotsDto
            {
                weapon = CloneItemDto(src.weapon),
                shield = CloneItemDto(src.shield),
                head = CloneItemDto(src.head),
                shoulder = CloneItemDto(src.shoulder),
                chest = CloneItemDto(src.chest),
                gloves = CloneItemDto(src.gloves),
                pants = CloneItemDto(src.pants),
                boots = CloneItemDto(src.boots),
                avatarDress = CloneItemDto(src.avatarDress),
                avatarHat = CloneItemDto(src.avatarHat),
                avatarAttach = CloneItemDto(src.avatarAttach),
                earring = CloneItemDto(src.earring),
                necklace = CloneItemDto(src.necklace),
                ringL = CloneItemDto(src.ringL),
                ringR = CloneItemDto(src.ringR)
            };
        }

        private void ResetMallPreviewLook()
        {
            if (_world == null) return;
            try
            {
                _mallPreviewEquip = CloneEquipSlots(_world.EquippedSlots);
                _mallPreviewLabelText = "Live Character Look";
                if (_mallPreviewLabel != null) _mallPreviewLabel.text = _mallPreviewLabelText;
                if (_preview3D != null)
                {
                    if (_mallPreviewRaw != null && _preview3D.Texture != null) _mallPreviewRaw.texture = _preview3D.Texture;
                    _preview3D.ResetYaw(0f);
                    _preview3D.ShowEquipped(_world.SelfStyle, _world.SelfGender, _mallPreviewEquip);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[RuntimeModals] ResetMallPreviewLook warning: {ex.Message}");
            }
        }

        private void PreviewMallItemOnCharacter(MallItemDef it)
        {
            if (_world == null || _preview3D == null) return;
            try
            {
                if (_mallPreviewEquip == null) _mallPreviewEquip = CloneEquipSlots(_world.EquippedSlots);
                string id = (it.ItemId ?? string.Empty).ToLowerInvariant();
                if (id.EndsWith("_dress")) _mallPreviewEquip.avatarDress = new InvItemDto { itemId = it.ItemId, qty = 1 };
                else if (id.EndsWith("_hat") || id.EndsWith("_hat2")) _mallPreviewEquip.avatarHat = new InvItemDto { itemId = it.ItemId, qty = 1 };
                else if (id.EndsWith("_attach")) _mallPreviewEquip.avatarAttach = new InvItemDto { itemId = it.ItemId, qty = 1 };
                else if (id.StartsWith("sword") || id.StartsWith("blade") || id.StartsWith("spear") || id.StartsWith("glavie") || id.StartsWith("bow"))
                    _mallPreviewEquip.weapon = new InvItemDto { itemId = it.ItemId, qty = 1 };
                else return;

                _mallPreviewLabelText = $"Trying: {it.Label}";
                if (_mallPreviewLabel != null) _mallPreviewLabel.text = _mallPreviewLabelText;
                _preview3D.SetActive(true);
                if (_mallPreviewRaw != null && _preview3D.Texture != null) _mallPreviewRaw.texture = _preview3D.Texture;
                _preview3D.ShowEquipped(_world.SelfStyle, _world.SelfGender, _mallPreviewEquip);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[RuntimeModals] PreviewMallItemOnCharacter warning: {ex.Message}");
            }
        }

        private void ToggleMallModal()
        {
            if (_mallModal == null) { ShowToast("Item Mall unavailable"); return; }
            try
            {
                bool next = !_mallModal.activeSelf;
                CloseOtherModals(next ? _mallModal : null);
                _mallModal.SetActive(next);
                if (next) _mallModal.transform.SetAsLastSibling();
                SyncPreview3DState();
                if (next)
                {
                    if (string.IsNullOrEmpty(_activeMallTab)) _activeMallTab = "Avatars";
                    _mallPage = 0;
                    _ = GameCatalogs.EnsureItemTooltipCatalogLoadedAsync(_cache);
                    _world?.RefreshWalletBalance();
                    ResetMallPreviewLook();
                    RefreshMallModal();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[RuntimeModals] ToggleMallModal error: {ex.Message}");
                ShowToast("Mall error: " + ex.Message);
            }
        }

        private void RefreshMallModal()
        {
            if (_mallTabsArea == null || _mallGridArea == null) return;
            if (_mallBalanceText != null && _world != null)
                _mallBalanceText.text = $"{_world.SelfSilk:N0} Silk";
            foreach (var g in _mallDynamic) Destroy(g);
            _mallDynamic.Clear();

            string[] tabs = GameCatalogs.MallTabNames;
            float th = 0.92f / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                string t = tabs[i];
                bool active = t == _activeMallTab;
                float y1 = 0.97f - i * th;
                var tb = CreateThemedButton(_mallTabsArea, t.ToUpperInvariant(), 0.02f, y1 - th + 0.025f, 0.98f, y1,
                    active ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite,
                    active ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, out _, 11);
                tb.onClick.AddListener(() => { _activeMallTab = t; _mallPage = 0; RefreshMallModal(); });
                _mallDynamic.Add(tb.gameObject);
            }

            if (_activeMallTab == "Alchemy")
            {
                int elixirs = 0, powders = 0;
                if (_world.InventoryBag != null)
                {
                    for (int i = 0; i < _world.InventoryBag.Length; i++)
                    {
                        var b = _world.InventoryBag[i];
                        if (b == null) continue;
                        if (GameCatalogs.IsElixirItem(b.itemId)) elixirs += Mathf.Max(1, b.qty);
                        else if (GameCatalogs.IsPowderItem(b.itemId)) powders += Mathf.Max(1, b.qty);
                    }
                }
                var info = CreateNormText(_mallGridArea,
                    $"Elixirs & Lucky Powders drop from monsters!\n\nYour Bag:\n• Elixirs: {elixirs}\n• Lucky Powders: {powders}",
                    0.08f, 0.42f, 0.92f, 0.85f, 13, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter);
                info.horizontalOverflow = HorizontalWrapMode.Wrap;
                var openAlcm = CreateThemedButton(_mallGridArea, "OPEN ALCHEMY (++)", 0.22f, 0.20f, 0.78f, 0.34f,
                    SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 13);
                openAlcm.onClick.AddListener(ToggleAlchemyModal);
                _mallDynamic.Add(info.gameObject); _mallDynamic.Add(openAlcm.gameObject);
                return;
            }

            if (!GameCatalogs.MallTabs.TryGetValue(_activeMallTab, out var items) || items.Length == 0)
            {
                var empty = CreateNormText(_mallGridArea, "No items in this category yet.", 0.1f, 0.4f, 0.9f, 0.6f, 14, ColMuted, TextAnchor.MiddleCenter);
                _mallDynamic.Add(empty.gameObject);
                return;
            }

            const int perPage = 6;
            int maxPage = Mathf.Max(0, (items.Length - 1) / perPage);
            _mallPage = Mathf.Clamp(_mallPage, 0, maxPage);
            int start = _mallPage * perPage;
            int end = Mathf.Min(items.Length, start + perPage);

            for (int i = start; i < end; i++)
            {
                int idx = i - start;
                var it = items[i];
                int col = idx % 2, row = idx / 2;
                float x0 = 0.015f + col * 0.495f, y1 = 0.985f - row * 0.33f;
                var card = CreateOrnateSlot($"Mall_{i}", _mallGridArea, x0, y1 - 0.305f, x0 + 0.475f, y1, false);

                var ico = CreateNormBox("Icon", card.transform, 0.04f, 0.36f, 0.30f, 0.90f, Color.clear).GetComponent<Image>();
                ico.preserveAspect = true;
                ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(it.ItemId, _world.SelfGender), null);

                string mallLabel = GameCatalogs.GetMallItemDisplayName(it);
                CreateNormText(card.transform, mallLabel, 0.33f, 0.60f, 0.96f, 0.92f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 12);
                CreateNormText(card.transform, $"{it.Jade:N0} Silk", 0.33f, 0.36f, 0.96f, 0.60f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 13);

                bool canPreview = it.ItemId.StartsWith("avatar_", StringComparison.OrdinalIgnoreCase);
                string iid = it.ItemId;
                MallItemDef capIt = it;
                card.GetComponent<Image>().raycastTarget = true;
                card.AddComponent<Button>().onClick.AddListener(() =>
                    ShowItemTooltip(null, capIt.ItemId, "F10 Item Mall", "BUY", () => _world.BuyMallItem(iid),
                        canPreview ? "PREVIEW" : null, canPreview ? () => PreviewMallItemOnCharacter(capIt) : (Action)null,
                        priceSilk: capIt.Jade));
                if (canPreview)
                {
                    CreateThemedButton(card.transform, "PREVIEW", 0.04f, 0.06f, 0.48f, 0.30f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                        .onClick.AddListener(() => PreviewMallItemOnCharacter(capIt));
                    CreateThemedButton(card.transform, "BUY", 0.52f, 0.06f, 0.96f, 0.30f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 10)
                        .onClick.AddListener(() => _world.BuyMallItem(iid));
                }
                else
                {
                    CreateThemedButton(card.transform, "BUY", 0.08f, 0.06f, 0.92f, 0.30f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 10)
                        .onClick.AddListener(() => _world.BuyMallItem(iid));
                }
                _mallDynamic.Add(card);
            }
        }

        #endregion

        #region NPC Shop / Teleport / Dialog Modal

        private void BuildNpcModal()
        {
            _npcModal = CreateOrnatePanel("NpcModal", _modalCanvasRoot, 0.16f, 0.14f, 0.84f, 0.86f, true);
            _npcTitleText = CreateOrnateHeader(_npcModal.transform, "NPC", 0.015f, 0.875f, 0.985f, 0.975f);
            AttachWindowDrag(_npcTitleText, _npcModal);
            CreateThemedButton(_npcModal.transform, "X", 0.915f, 0.885f, 0.975f, 0.965f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => _npcModal.SetActive(false));
            _npcBodyArea = CreateOrnateSlot("Body", _npcModal.transform, 0.03f, 0.05f, 0.97f, 0.855f, false).GetComponent<RectTransform>();
            _npcModal.SetActive(false);
        }

        private void OpenNpcModal(WorldEntity npc)
        {
            if (npc == null) return;
            string npcId = !string.IsNullOrEmpty(npc.NpcId) ? npc.NpcId : npc.ModelKey;
            if (GameCatalogs.IsStorageNpcId(npcId))
            {
                OpenStorageModal(npcId);
                return;
            }
            if (_npcModal == null) return;
            _activeNpc = npc;
            _npcTab = "buy";
            CloseOtherModals(_npcModal);
            _npcModal.SetActive(true);
            _npcModal.transform.SetAsLastSibling();
            _ = GameCatalogs.EnsureItemTooltipCatalogLoadedAsync(_cache);
            RefreshNpcModal();
        }

        private void RefreshNpcModal()
        {
            if (_activeNpc == null) return;
            _npcTitleText.text = _activeNpc.Name;
            foreach (var g in _npcDynamic) Destroy(g);
            _npcDynamic.Clear();

            string npcId = !string.IsNullOrEmpty(_activeNpc.NpcId) ? _activeNpc.NpcId : _activeNpc.ModelKey;

            // 1. Teleporter NPC?
            if (GameCatalogs.JanganTeleporters.TryGetValue(npcId, out var dests))
            {
                var hdr = CreateNormText(_npcBodyArea, "Choose Destination:", 0.04f, 0.84f, 0.96f, 0.96f, 15, ColGoldBright, TextAnchor.MiddleLeft, FontStyle.Bold);
                _npcDynamic.Add(hdr.gameObject);
                for (int i = 0; i < dests.Length && i < 5; i++)
                {
                    var d = dests[i];
                    float y1 = 0.80f - i * 0.16f;
                    var row = CreateOrnateSlot($"Tp_{i}", _npcBodyArea, 0.04f, y1 - 0.13f, 0.96f, y1, false);
                    CreateNormText(row.transform, $"{d.Label}   ({d.CostGold} Gold)", 0.04f, 0.10f, 0.68f, 0.90f, 14, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold);
                    string did = d.DestId;
                    CreateThemedButton(row.transform, "TELEPORT", 0.72f, 0.12f, 0.97f, 0.88f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _)
                        .onClick.AddListener(() => { _world.UseTeleport(npcId, did); _npcModal.SetActive(false); });
                    _npcDynamic.Add(row);
                }
                return;
            }

            // 2. Shop NPC?
            if (GameCatalogs.JanganShops.TryGetValue(npcId, out var stock))
            {
                var bTab = CreateThemedButton(_npcBodyArea, "BUY", 0.03f, 0.87f, 0.30f, 0.97f,
                    _npcTab == "buy" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite,
                    _npcTab == "buy" ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, out _);
                bTab.onClick.AddListener(() => { _npcTab = "buy"; RefreshNpcModal(); });
                var sTab = CreateThemedButton(_npcBodyArea, "SELL", 0.32f, 0.87f, 0.59f, 0.97f,
                    _npcTab == "sell" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite,
                    _npcTab == "sell" ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, out _);
                sTab.onClick.AddListener(() => { _npcTab = "sell"; RefreshNpcModal(); });
                var goldLbl = CreateNormText(_npcBodyArea, $"Gold: {_world.GetDisplayGold():N0}", 0.62f, 0.87f, 0.97f, 0.97f, 13, ColGoldBright, TextAnchor.MiddleRight, FontStyle.Bold);
                _npcDynamic.Add(bTab.gameObject); _npcDynamic.Add(sTab.gameObject); _npcDynamic.Add(goldLbl.gameObject);

                if (_npcTab == "buy")
                {
                    int show = Mathf.Min(8, stock.Length);
                    for (int i = 0; i < show; i++)
                    {
                        var it = stock[i];
                        int col = i % 2, row = i / 2;
                        float x0 = 0.03f + col * 0.485f, y1 = 0.84f - row * 0.20f;
                        var box = CreateOrnateSlot($"Shop_{i}", _npcBodyArea, x0, y1 - 0.175f, x0 + 0.46f, y1, false);
                        var ico = CreateNormBox("Ico", box.transform, 0.03f, 0.14f, 0.20f, 0.86f, Color.clear).GetComponent<Image>();
                        ico.preserveAspect = true; ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(it.ItemId, _world.SelfGender), null);
                        string dispLbl = GameCatalogs.TryGetItemTooltip(it.ItemId, out var tt) && !string.IsNullOrEmpty(tt.n) ? tt.n : it.Label;
                        CreateNormText(box.transform, $"{dispLbl}\n{it.PriceGold:N0}g", 0.23f, 0.08f, 0.70f, 0.92f, 11, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 13);
                        string iid = it.ItemId;
                        int priceG = it.PriceGold;
                        box.GetComponent<Image>().raycastTarget = true;
                        box.AddComponent<Button>().onClick.AddListener(() =>
                            ShowItemTooltip(null, iid, _activeNpc.Name, "BUY", () => { _world.ShopBuy(npcId, iid, 1); ShowToast($"Bought {dispLbl}"); }, priceGold: priceG));
                        CreateThemedButton(box.transform, "BUY", 0.72f, 0.16f, 0.97f, 0.84f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _)
                            .onClick.AddListener(() => { _world.ShopBuy(npcId, iid, 1); ShowToast($"Bought {dispLbl}"); });
                        _npcDynamic.Add(box);
                    }
                }
                else
                {
                    var bag = _world.InventoryBag;
                    int shown = 0;
                    if (bag != null)
                    {
                        for (int i = 0; i < bag.Length && shown < 8; i++)
                        {
                            var it = bag[i];
                            if (it == null || string.IsNullOrEmpty(it.itemId)) continue;
                            int col = shown % 2, row = shown / 2;
                            float x0 = 0.03f + col * 0.485f, y1 = 0.84f - row * 0.20f;
                            var box = CreateOrnateSlot($"Sell_{i}", _npcBodyArea, x0, y1 - 0.175f, x0 + 0.46f, y1, false);
                            var ico = CreateNormBox("Ico", box.transform, 0.03f, 0.14f, 0.20f, 0.86f, Color.clear).GetComponent<Image>();
                            ico.preserveAspect = true; ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(it.itemId, _world.SelfGender), null);
                            string dispName = GameCatalogs.GetItemDisplayName(it.itemId);
                            string plusTag = it.plus > 0 ? $" +{it.plus}" : "";
                            CreateNormText(box.transform, $"{dispName}{plusTag} x{Mathf.Max(1, it.qty)}", 0.23f, 0.08f, 0.70f, 0.92f, 11, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 13);
                            int slot = i;
                            var sItem = it;
                            box.GetComponent<Image>().raycastTarget = true;
                            box.AddComponent<Button>().onClick.AddListener(() =>
                                ShowItemTooltip(sItem, sItem.itemId, "Sell to NPC", "SELL", () => { _world.ShopSell(npcId, slot, 1); ShowToast($"Sold {dispName}"); }));
                            CreateThemedButton(box.transform, "SELL", 0.72f, 0.16f, 0.97f, 0.84f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                                .onClick.AddListener(() => { _world.ShopSell(npcId, slot, 1); ShowToast($"Sold {dispName}"); });
                            _npcDynamic.Add(box);
                            shown++;
                        }
                    }
                    if (shown == 0)
                    {
                        var empty = CreateNormText(_npcBodyArea, "Your bag is empty.", 0.1f, 0.4f, 0.9f, 0.6f, 15, ColMuted, TextAnchor.MiddleCenter);
                        _npcDynamic.Add(empty.gameObject);
                    }
                }
                return;
            }

            // 3. Default NPC dialog greeting (friendly Magic POP Guide override!)
            bool isMagicPop = (!string.IsNullOrEmpty(npcId) && npcId.IndexOf("avatar", StringComparison.OrdinalIgnoreCase) >= 0)
                           || (!string.IsNullOrEmpty(_activeNpc.Name) && (_activeNpc.Name.IndexOf("AvatarNpcGuide", StringComparison.OrdinalIgnoreCase) >= 0 || _activeNpc.Name.IndexOf("Magic POP", StringComparison.OrdinalIgnoreCase) >= 0));
            if (isMagicPop) _npcTitleText.text = "Magic POP Guide";
            string greetText = isMagicPop
                ? "\"Welcome to Jangan, hero! I am the Magic POP Guide.\nOpen the F10 Item Mall anytime to preview & claim avatars, pets, and rare treasures!\""
                : $"\"Greetings, traveler! Welcome to {_world.ZoneName}.\"";
            var greet = CreateNormText(_npcBodyArea, greetText,
                0.08f, 0.45f, 0.92f, 0.80f, 15, ColText, TextAnchor.MiddleCenter, FontStyle.Italic, 11, 20);
            greet.horizontalOverflow = HorizontalWrapMode.Wrap;
            var okBtn = CreateNormButton(_npcBodyArea, "CLOSE", 0.36f, 0.12f, 0.64f, 0.28f, ColGold, SilkroadTheme.IvoryText, out _);
            okBtn.onClick.AddListener(() => _npcModal.SetActive(false));
            _npcDynamic.Add(greet.gameObject); _npcDynamic.Add(okBtn.gameObject);
        }

        #endregion
    }

    /// <summary>
    /// Non-blocking touch-drag vertical scroll + sub-threshold tap helper (ZERO ScrollRect / ZERO Mask).
    /// Sub-threshold taps (&lt; 15px movement) fire OnTap reliably in OnPointerUp on Android touchscreens,
    /// while drags (&gt;= 15px) scroll the skill series viewport smoothly with inertia.
    /// </summary>
    public class SkillScrollDragHandler : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerUpHandler
    {
        public RectTransform ViewportRt;
        public Action OnPress;
        public Action<float> OnScrollDelta;
        public Action OnTap;
        private Vector2 _downPos;
        private bool _dragged;
        private bool _pointerDown;
        private const float DragThresholdPx = 15f;

        public void OnPointerDown(PointerEventData eventData)
        {
            _downPos = eventData.position;
            _dragged = false;
            _pointerDown = true;
            OnPress?.Invoke();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if ((eventData.position - _downPos).magnitude >= DragThresholdPx)
                _dragged = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragged && (eventData.position - _downPos).magnitude >= DragThresholdPx)
                _dragged = true;
            if (!_dragged) return;
            var rt = ViewportRt != null ? ViewportRt : GetComponent<RectTransform>();
            float h = rt != null && rt.rect.height > 10f ? rt.rect.height : 400f;
            OnScrollDelta?.Invoke(eventData.delta.y / h);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            // Keep _dragged true so OnPointerUp suppresses accidental tap after a swipe
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_pointerDown && !_dragged && (eventData.position - _downPos).magnitude < DragThresholdPx)
                OnTap?.Invoke();
            _pointerDown = false;
        }
    }

    /// <summary>
    /// Lightweight draggable title-bar handler allowing ALL modal windows to be dragged on screen
    /// and brought cleanly to front (SetAsLastSibling) while keeping the header &amp; [X] inside bounds.
    /// </summary>
    public class ModalWindowDragHandler : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public RectTransform WindowRt;
        public RectTransform BoundsRt;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (WindowRt != null)
                WindowRt.SetAsLastSibling();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (WindowRt == null) return;
            WindowRt.SetAsLastSibling();
            float scale = 1f;
            var canvas = WindowRt.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.scaleFactor > 0.01f) scale = canvas.scaleFactor;
            Vector2 next = WindowRt.anchoredPosition + eventData.delta / scale;
            if (BoundsRt != null)
            {
                Rect b = BoundsRt.rect;
                Rect w = WindowRt.rect;
                Vector2 anchorCenter = Vector2.Lerp(WindowRt.anchorMin, WindowRt.anchorMax, 0.5f);
                float baseCenterX = (anchorCenter.x - 0.5f) * b.width;
                float baseCenterY = (anchorCenter.y - 0.5f) * b.height;
                float minX = b.xMin + w.width * 0.25f - baseCenterX;
                float maxX = b.xMax - w.width * 0.25f - baseCenterX;
                // Keep top header bar & [X] always comfortably inside screen bounds
                float minY = b.yMin - w.height * 0.35f - baseCenterY;
                float maxY = b.yMax - w.height * 0.50f - baseCenterY;
                if (minX <= maxX) next.x = Mathf.Clamp(next.x, minX, maxX);
                if (minY <= maxY) next.y = Mathf.Clamp(next.y, minY, maxY);
            }
            WindowRt.anchoredPosition = next;
        }
    }
}
