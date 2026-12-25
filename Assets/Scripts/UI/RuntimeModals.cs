using System;
using System.Collections.Generic;
using Elsaidy.Sro.World;
using UnityEngine;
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

        // SKL modal
        private GameObject _sklModal;
        private Text _sklSpText;
        private RectTransform _sklTabsArea;
        private RectTransform _sklListArea;
        private string _activeMasteryId = "bicheon";
        private string _pendingAssignGroupId;
        private readonly List<GameObject> _sklDynamic = new List<GameObject>();

        // F10 Mall modal
        private GameObject _mallModal;
        private Text _mallBalanceText;
        private RectTransform _mallTabsArea;
        private RectTransform _mallGridArea;
        private string _activeMallTab = "Avatars";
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
        }

        private void CloseOtherModals(GameObject keep)
        {
            if (_invModal != null && _invModal != keep) _invModal.SetActive(false);
            if (_sklModal != null && _sklModal != keep) _sklModal.SetActive(false);
            if (_mallModal != null && _mallModal != keep) _mallModal.SetActive(false);
            if (_npcModal != null && _npcModal != keep) _npcModal.SetActive(false);
            CloseOtherSromPanels(keep);
            SyncPreview3DState();
        }

        private void RefreshOpenModals()
        {
            if (_invModal != null && _invModal.activeSelf) RefreshInvModal();
            if (_sklModal != null && _sklModal.activeSelf) RefreshSkillModal();
            if (_mallModal != null && _mallModal.activeSelf) RefreshMallModal();
            if (_npcModal != null && _npcModal.activeSelf) RefreshNpcModal();
            RefreshOpenSromPanels();
        }

        #region INV / CHAR Modal

        private void BuildInvModal()
        {
            _invModal = CreateOrnatePanel("InvCharModal", _modalCanvasRoot, 0.14f, 0.12f, 0.86f, 0.88f, true);
            CreateOrnateHeader(_invModal.transform, "CHARACTER & INVENTORY", 0.015f, 0.885f, 0.985f, 0.975f);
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
            if (next) RefreshInvModal();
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
            foreach (var g in _invDynamic) Destroy(g);
            _invDynamic.Clear();

            var eq = _world.EquippedSlots;
            (string lbl, Net.InvItemDto it, string sil)[] slots =
            {
                ("WPN", eq?.weapon, "slot_weapon"), ("SHD", eq?.shield, "slot_shield"), ("HEAD", eq?.head, "slot_head"),
                ("SHLD", eq?.shoulder, "slot_shoulder"), ("CHST", eq?.chest, "slot_chest"), ("GLOV", eq?.gloves, "slot_gloves"),
                ("PANT", eq?.pants, "slot_pants"), ("BOOT", eq?.boots, "slot_boots"), ("EAR", eq?.earring, "slot_earring"),
                ("NECK", eq?.necklace, "slot_necklace"), ("RINGL", eq?.ringL, "slot_ring_l"), ("RINGR", eq?.ringR, "slot_ring_r"),
                ("AVDR", eq?.avatarDress, null), ("AVHT", eq?.avatarHat, null), ("AVAT", eq?.avatarAttach, null)
            };
            for (int i = 0; i < slots.Length; i++)
            {
                float x0 = 0.03f + (i % 3) * 0.32f, y1 = 0.96f - (i / 3) * 0.188f;
                bool has = slots[i].it != null && !string.IsNullOrEmpty(slots[i].it.itemId);
                var cell = CreateOrnateSlot($"Eq_{i}", _invEquipArea, x0, y1 - 0.165f, x0 + 0.29f, y1, has);
                CreateNormText(cell.transform, slots[i].lbl, 0.06f, 0.05f, 0.94f, 0.34f, 9, has ? SilkroadTheme.GoldBright : SilkroadTheme.MutedText, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 11);
                var ico = CreateNormBox("Icon", cell.transform, 0.16f, 0.34f, 0.84f, 0.93f, Color.clear).GetComponent<Image>();
                ico.preserveAspect = true; ico.raycastTarget = false;
                if (has)
                {
                    ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(slots[i].it.itemId, _world.SelfGender), null);
                }
                else if (!string.IsNullOrEmpty(slots[i].sil))
                {
                    ico.color = new Color(1f, 1f, 1f, 0.42f);
                    ApplyTintedIconAsync(ico, $"ui/equip/{slots[i].sil}.png", new Color(1f, 1f, 1f, 0.38f));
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
                cell.AddComponent<Button>().onClick.AddListener(() => { if (has) { _world.UseBagSlot(slotIdx); ShowToast($"Using {item.itemId}"); } });
                if (has)
                {
                    var ico = CreateNormBox("Icon", cell.transform, 0.10f, 0.16f, 0.90f, 0.90f, Color.clear).GetComponent<Image>();
                    ico.preserveAspect = true; ico.raycastTarget = false;
                    ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(item.itemId, _world.SelfGender), null);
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

        #region SKL (Skills & Masteries) Modal

        private void BuildSkillModal()
        {
            _sklModal = CreateOrnatePanel("SkillModal", _modalCanvasRoot, 0.12f, 0.11f, 0.88f, 0.89f, true);
            CreateOrnateHeader(_sklModal.transform, "SKILLS & MASTERIES", 0.015f, 0.885f, 0.985f, 0.975f);
            _sklSpText = CreateNormText(_sklModal.transform, "SP: 0", 0.62f, 0.89f, 0.89f, 0.97f, 15, SilkroadTheme.GoldBright, TextAnchor.MiddleRight, FontStyle.Bold, 10, 18);
            SilkroadTheme.ApplyHudTextStyle(_sklSpText, false);
            CreateThemedButton(_sklModal.transform, "X", 0.915f, 0.895f, 0.975f, 0.965f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => { _pendingAssignGroupId = null; _sklModal.SetActive(false); });

            _sklTabsArea = CreateOrnateSlot("MasteryTabs", _sklModal.transform, 0.03f, 0.74f, 0.97f, 0.865f, false).GetComponent<RectTransform>();
            _sklListArea = CreateOrnateSlot("SkillList", _sklModal.transform, 0.03f, 0.14f, 0.97f, 0.72f, false).GetComponent<RectTransform>();

            // Assign target row (slots 1-8 on active F1-F4 page)
            var albl = CreateNormText(_sklModal.transform, "Assign to Slot:", 0.03f, 0.04f, 0.22f, 0.12f, 12, SilkroadTheme.GoldMain, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 14);
            SilkroadTheme.ApplyHudTextStyle(albl, false);
            for (int s = 0; s < 8; s++)
            {
                int slotIdx = s;
                float x0 = 0.23f + s * 0.092f;
                CreateThemedButton(_sklModal.transform, $"{s + 1}", x0, 0.04f, x0 + 0.082f, 0.12f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _)
                    .onClick.AddListener(() =>
                    {
                        if (!string.IsNullOrEmpty(_pendingAssignGroupId))
                        {
                            AssignSkillToActiveSlot(slotIdx, _pendingAssignGroupId);
                            _pendingAssignGroupId = null;
                        }
                        else ShowToast("Tap ASSIGN on a skill first");
                    });
            }
            _sklModal.SetActive(false);
        }

        private void ToggleSkillModal()
        {
            if (_sklModal == null) return;
            bool next = !_sklModal.activeSelf;
            CloseOtherModals(next ? _sklModal : null);
            _sklModal.SetActive(next);
            if (next)
            {
                string race = _world != null ? _world.SelfRace : "chinese";
                bool valid = false;
                for (int i = 0; i < GameCatalogs.Masteries.Length; i++)
                    if (GameCatalogs.Masteries[i].Id == _activeMasteryId && string.Equals(GameCatalogs.Masteries[i].Race, race, StringComparison.OrdinalIgnoreCase))
                        valid = true;
                if (!valid) _activeMasteryId = string.Equals(race, "european", StringComparison.OrdinalIgnoreCase) ? "warrior" : "bicheon";
                RefreshSkillModal();
            }
        }

        private void RefreshSkillModal()
        {
            if (_sklSpText != null) _sklSpText.text = $"SP: {_world.SelfSp:N0}";
            foreach (var g in _sklDynamic) Destroy(g);
            _sklDynamic.Clear();

            string race = _world != null ? _world.SelfRace : "chinese";
            var raceMasteries = new List<MasteryDef>();
            for (int i = 0; i < GameCatalogs.Masteries.Length; i++)
                if (string.Equals(GameCatalogs.Masteries[i].Race, race, StringComparison.OrdinalIgnoreCase))
                    raceMasteries.Add(GameCatalogs.Masteries[i]);

            float tw = 0.96f / Mathf.Max(1, raceMasteries.Count);
            for (int i = 0; i < raceMasteries.Count; i++)
            {
                var m = raceMasteries[i];
                int lv = _world.SelfMasteries.TryGetValue(m.Id, out int ml) ? ml : 0;
                bool active = m.Id == _activeMasteryId;
                float x0 = 0.02f + i * tw;
                string mId = m.Id;
                var tab = CreateThemedButton(_sklTabsArea, $"{m.Name}\nLv.{lv}", x0, 0.08f, x0 + tw - 0.01f, 0.92f,
                    active ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite,
                    active ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, out _, 12);
                tab.onClick.AddListener(() => { _activeMasteryId = mId; RefreshSkillModal(); });
                _sklDynamic.Add(tab.gameObject);
            }

            // Mastery LV UP button at top of skill list
            int curLv = _world.SelfMasteries.TryGetValue(_activeMasteryId, out int cl) ? cl : 0;
            var upHeader = CreateOrnateSlot("MasteryHdr", _sklListArea, 0.02f, 0.84f, 0.98f, 0.97f, true);
            CreateNormText(upHeader.transform, $"{_activeMasteryId.ToUpperInvariant()}  Lv.{curLv}", 0.03f, 0.10f, 0.68f, 0.90f,
                14, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 10, 18);
            CreateThemedButton(upHeader.transform, "+ LV UP", 0.72f, 0.12f, 0.97f, 0.88f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _)
                .onClick.AddListener(() => _world.RaiseMastery(_activeMasteryId));
            _sklDynamic.Add(upHeader);

            var skills = new List<SkillDef>();
            for (int i = 0; i < GameCatalogs.StarterSkills.Length; i++)
                if (string.Equals(GameCatalogs.StarterSkills[i].Mastery, _activeMasteryId, StringComparison.OrdinalIgnoreCase))
                    skills.Add(GameCatalogs.StarterSkills[i]);

            for (int i = 0; i < skills.Count && i < 4; i++)
            {
                var sk = skills[i];
                float y1 = 0.81f - i * 0.195f;
                bool known = _world.KnownSkills.Contains(sk.SkillId);
                var row = CreateOrnateSlot($"Sk_{i}", _sklListArea, 0.02f, y1 - 0.175f, 0.98f, y1, known);

                var ico = CreateNormBox("Icon", row.transform, 0.02f, 0.12f, 0.10f, 0.88f, Color.clear).GetComponent<Image>();
                ico.preserveAspect = true; ApplyIconAsync(ico, $"icons/{sk.Icon}.png", null);

                string badge = known ? $"  <color=#7ef7a5>[LEARNED Lv.{Mathf.Max(1, curLv)}]</color>" : string.Empty;
                var skTxt = CreateNormText(row.transform, $"{sk.Name}{badge}\n<color=#b5bac4>Req Mastery Lv.{sk.ReqMastery} • {sk.SpCost} SP</color>",
                    0.12f, 0.08f, 0.62f, 0.92f, 12, known ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 15);
                skTxt.supportRichText = true;

                string sid = sk.SkillId, gid = sk.GroupId;
                CreateThemedButton(row.transform, known ? "RANK UP" : "LEARN", 0.64f, 0.14f, 0.80f, 0.86f,
                    SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 12).onClick.AddListener(() => _world.LearnSkill(sid));
                CreateThemedButton(row.transform, "ASSIGN", 0.82f, 0.14f, 0.98f, 0.86f,
                    SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 12).onClick.AddListener(() => { _pendingAssignGroupId = gid; ShowToast($"Tap slot 1-8 below for {sk.Name}"); });
                _sklDynamic.Add(row);
            }
        }

        #endregion

        #region F10 Item Mall Modal

        private void BuildMallModal()
        {
            _mallModal = CreateOrnatePanel("MallModal", _modalCanvasRoot, 0.12f, 0.11f, 0.88f, 0.89f, true);
            CreateOrnateHeader(_mallModal.transform, "F10 ITEM MALL", 0.015f, 0.885f, 0.985f, 0.975f);
            _mallBalanceText = CreateNormText(_mallModal.transform, "Silk: 0 (0 Jade)", 0.54f, 0.89f, 0.89f, 0.97f, 14, SilkroadTheme.GoldBright, TextAnchor.MiddleRight, FontStyle.Bold, 10, 18);
            SilkroadTheme.ApplyHudTextStyle(_mallBalanceText, false);
            CreateThemedButton(_mallModal.transform, "X", 0.915f, 0.895f, 0.975f, 0.965f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => _mallModal.SetActive(false));

            _mallTabsArea = CreateOrnateSlot("MallTabs", _mallModal.transform, 0.03f, 0.77f, 0.97f, 0.865f, false).GetComponent<RectTransform>();
            _mallGridArea = CreateOrnateSlot("MallGrid", _mallModal.transform, 0.03f, 0.05f, 0.97f, 0.75f, false).GetComponent<RectTransform>();
            _mallModal.SetActive(false);
        }

        private void ToggleMallModal()
        {
            if (_mallModal == null) return;
            bool next = !_mallModal.activeSelf;
            CloseOtherModals(next ? _mallModal : null);
            _mallModal.SetActive(next);
            if (next)
            {
                _world?.RefreshWalletBalance();
                RefreshMallModal();
            }
        }

        private void RefreshMallModal()
        {
            if (_mallBalanceText != null)
                _mallBalanceText.text = $"Silk: {_world.SelfSilk:N0}  ({_world.SelfJade:N0} Jade)";
            foreach (var g in _mallDynamic) Destroy(g);
            _mallDynamic.Clear();

            string[] tabs = GameCatalogs.MallTabNames;
            float tw = 0.96f / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                string t = tabs[i];
                bool active = t == _activeMallTab;
                float x0 = 0.02f + i * tw;
                var tb = CreateThemedButton(_mallTabsArea, t.ToUpperInvariant(), x0, 0.10f, x0 + tw - 0.01f, 0.90f,
                    active ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite,
                    active ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, out _, 12);
                tb.onClick.AddListener(() => { _activeMallTab = t; RefreshMallModal(); });
                _mallDynamic.Add(tb.gameObject);
            }

            if (!GameCatalogs.MallTabs.TryGetValue(_activeMallTab, out var items) || items.Length == 0)
            {
                var empty = CreateNormText(_mallGridArea, "No items in this category yet.", 0.1f, 0.4f, 0.9f, 0.6f, 16, ColMuted, TextAnchor.MiddleCenter);
                _mallDynamic.Add(empty.gameObject);
                return;
            }

            int show = Mathf.Min(9, items.Length);
            for (int i = 0; i < show; i++)
            {
                var it = items[i];
                int col = i % 3, row = i / 3;
                float x0 = 0.02f + col * 0.325f, y1 = 0.97f - row * 0.32f;
                var card = CreateOrnateSlot($"Mall_{i}", _mallGridArea, x0, y1 - 0.295f, x0 + 0.305f, y1, false);

                var ico = CreateNormBox("Icon", card.transform, 0.05f, 0.28f, 0.34f, 0.88f, Color.clear).GetComponent<Image>();
                ico.preserveAspect = true; ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(it.ItemId, _world.SelfGender), null);

                CreateNormText(card.transform, it.Label, 0.37f, 0.56f, 0.96f, 0.90f, 12, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 14);
                CreateNormText(card.transform, $"{it.Jade} Jade", 0.37f, 0.30f, 0.96f, 0.56f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Normal, 8, 13);

                string iid = it.ItemId;
                CreateThemedButton(card.transform, "BUY", 0.08f, 0.05f, 0.92f, 0.25f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 12)
                    .onClick.AddListener(() => _world.BuyMallItem(iid));
                _mallDynamic.Add(card);
            }
        }

        #endregion

        #region NPC Shop / Teleport / Dialog Modal

        private void BuildNpcModal()
        {
            _npcModal = CreateOrnatePanel("NpcModal", _modalCanvasRoot, 0.16f, 0.14f, 0.84f, 0.86f, true);
            _npcTitleText = CreateOrnateHeader(_npcModal.transform, "NPC", 0.015f, 0.875f, 0.985f, 0.975f);
            CreateThemedButton(_npcModal.transform, "X", 0.915f, 0.885f, 0.975f, 0.965f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => _npcModal.SetActive(false));
            _npcBodyArea = CreateOrnateSlot("Body", _npcModal.transform, 0.03f, 0.05f, 0.97f, 0.855f, false).GetComponent<RectTransform>();
            _npcModal.SetActive(false);
        }

        private void OpenNpcModal(WorldEntity npc)
        {
            if (npc == null || _npcModal == null) return;
            _activeNpc = npc;
            _npcTab = "buy";
            CloseOtherModals(_npcModal);
            _npcModal.SetActive(true);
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
                var goldLbl = CreateNormText(_npcBodyArea, $"Gold: {_world.SelfGold:N0}", 0.62f, 0.87f, 0.97f, 0.97f, 13, ColGoldBright, TextAnchor.MiddleRight, FontStyle.Bold);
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
                        ico.preserveAspect = true; ApplyIconAsync(ico, $"icons/sro_item_{it.ItemId}.png", null);
                        CreateNormText(box.transform, $"{it.Label}\n{it.PriceGold}g", 0.23f, 0.08f, 0.70f, 0.92f, 12, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 14);
                        string iid = it.ItemId;
                        CreateThemedButton(box.transform, "BUY", 0.72f, 0.16f, 0.97f, 0.84f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _)
                            .onClick.AddListener(() => { _world.ShopBuy(npcId, iid, 1); ShowToast($"Bought {it.Label}"); });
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
                            ico.preserveAspect = true; ApplyIconAsync(ico, $"icons/sro_item_{it.itemId}.png", null);
                            CreateNormText(box.transform, $"{it.itemId} x{Mathf.Max(1, it.qty)}", 0.23f, 0.08f, 0.70f, 0.92f, 12, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 14);
                            int slot = i;
                            CreateThemedButton(box.transform, "SELL", 0.72f, 0.16f, 0.97f, 0.84f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                                .onClick.AddListener(() => { _world.ShopSell(npcId, slot, 1); ShowToast($"Sold {it.itemId}"); });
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

            // 3. Default NPC dialog greeting
            var greet = CreateNormText(_npcBodyArea, $"\"Greetings, traveler! Welcome to {_world.ZoneName}.\"",
                0.08f, 0.45f, 0.92f, 0.80f, 16, ColText, TextAnchor.MiddleCenter, FontStyle.Italic, 11, 20);
            greet.horizontalOverflow = HorizontalWrapMode.Wrap;
            var okBtn = CreateNormButton(_npcBodyArea, "CLOSE", 0.36f, 0.12f, 0.64f, 0.28f, ColGold, new Color(0.08f, 0.09f, 0.11f), out _);
            okBtn.onClick.AddListener(() => _npcModal.SetActive(false));
            _npcDynamic.Add(greet.gameObject); _npcDynamic.Add(okBtn.gameObject);
        }

        #endregion
    }
}
