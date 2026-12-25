using System;
using System.Collections.Generic;
using Elsaidy.Sro.Net;
using Elsaidy.Sro.World;
using UnityEngine;
using UnityEngine.UI;

namespace Elsaidy.Sro.UI
{
    /// <summary>
    /// Run #27 Live Server System Modals (partial class RuntimeUI):
    ///   - Alchemy (++) Modal (item.enhance / stone.apply + Media.pk2 slots & FX flash)
    ///   - Storage / Warehouse Modal (bank.depositItem / withdrawItem / gold)
    ///   - Pets & Mounts Modal (mount.use, pet.summon/settings, gpet.summon/command)
    ///   - Unique Boss Timers & Ranking Modal (unique.timers / unique.board)
    ///   - Return Scroll Casting Gauge (return.begin / return.cancel)
    ///   - Silkroad "You Have Died" Modal (respawn.request / revive.offer / revive.respond)
    /// ZERO LayoutGroup, ContentSizeFitter, ScrollRect, or Mask/RectMask2D components.
    /// </summary>
    public partial class RuntimeUI
    {
        // --- Alchemy (++) ---
        private GameObject _alchemyModal;
        private RectTransform _alcmListArea;
        private Text _alcmFilterLabel;
        private string _alcmFilter = "target"; // "target" | "elixir" | "powder"
        private int _alcmPage;
        private string _alcmTargetContainer = "equip";
        private int _alcmTargetSlot = 0; // default weapon
        private int _alcmElixirSlot = -1;
        private int _alcmPowderSlot = -1;
        private Image _alcmTargetIcon;
        private Text _alcmTargetText;
        private Image _alcmElixirIcon;
        private Text _alcmElixirText;
        private Image _alcmPowderIcon;
        private Text _alcmPowderText;
        private Text _alcmResultText;
        private Image _alcmResultFxImg;
        private Image _alcmRightBgImg;
        private float _alcmResultFxTimer;
        private readonly List<GameObject> _alcmDynamic = new List<GameObject>();

        // --- Storage / Warehouse ---
        private GameObject _storageModal;
        private RectTransform _storageBagArea;
        private RectTransform _storageBankArea;
        private Text _storageGoldText;
        private Text _storageCapText;
        private int _storageBagPage;
        private int _storageBankPage;
        private readonly List<GameObject> _storageDynamic = new List<GameObject>();

        // --- Pets & Mounts ---
        private GameObject _petsModal;
        private RectTransform _petsBodyArea;
        private readonly List<GameObject> _petsDynamic = new List<GameObject>();

        // --- Unique Boss Timers ---
        private GameObject _uniquesModal;
        private RectTransform _uniquesBodyArea;
        private Image _uniquesTabTimersImg;
        private Image _uniquesTabBoardImg;
        private string _uniquesTab = "timers"; // "timers" | "board"
        private float _uniqueTickTimer;
        private readonly List<GameObject> _uniquesDynamic = new List<GameObject>();

        // --- Reusable vSRO Item Details Tooltip (Run #31) ---
        private GameObject _itemTooltipModal;
        private Image _tipBgImg;
        private Image _tipIconImg;
        private Text _tipNameText;
        private Text _tipMetaText;
        private Text _tipStatsText;
        private Button _tipPriBtn;
        private Text _tipPriBtnText;
        private Button _tipSecBtn;
        private Text _tipSecBtnText;
        private Action _tipPriAction;
        private Action _tipSecAction;

        // --- Return Casting Bar ---
        private GameObject _returnBarRoot;
        private Image _returnBarFill;
        private Text _returnBarLabel;

        // --- Death / Resurrection Modal ---
        private GameObject _deathModal;
        private Text _deathSubText;
        private Button _reviveHereBtn;
        private Text _reviveHereText;

        private void BuildSystemsModals()
        {
            BuildAlchemyModal();
            BuildStorageModal();
            BuildPetsModal();
            BuildUniquesModal();
            BuildReturnCastBar();
            BuildDeathModal();
            BuildItemTooltipModal();

            if (_world != null)
            {
                _world.OnAlchemyResult += HandleAlchemyResultUi;
            }
        }

        private void CloseOtherSystemsModals(GameObject keep)
        {
            if (_alchemyModal != null && _alchemyModal != keep) _alchemyModal.SetActive(false);
            if (_storageModal != null && _storageModal != keep)
            {
                if (_storageModal.activeSelf) _world?.CloseBankSession();
                _storageModal.SetActive(false);
            }
            if (_petsModal != null && _petsModal != keep) _petsModal.SetActive(false);
            if (_uniquesModal != null && _uniquesModal != keep) _uniquesModal.SetActive(false);
            if (_itemTooltipModal != null && _itemTooltipModal != keep) _itemTooltipModal.SetActive(false);
        }

        private void RefreshOpenSystemsModals()
        {
            if (_alchemyModal != null && _alchemyModal.activeSelf) RefreshAlchemyModal();
            if (_storageModal != null && _storageModal.activeSelf) RefreshStorageModal();
            if (_petsModal != null && _petsModal.activeSelf) RefreshPetsModal();
            if (_uniquesModal != null && _uniquesModal.activeSelf) RefreshUniquesModal();
            UpdateDeathModalState();
        }

        private void UpdateSystemsOverlays()
        {
            // Alchemy success/fail flash fade
            if (_alcmResultFxImg != null && _alcmResultFxTimer > 0f)
            {
                _alcmResultFxTimer -= Time.unscaledDeltaTime;
                float a = Mathf.Clamp01(_alcmResultFxTimer / 1.1f);
                _alcmResultFxImg.color = new Color(1f, 1f, 1f, a * 0.92f);
                if (_alcmResultFxTimer <= 0f) _alcmResultFxImg.gameObject.SetActive(false);
            }

            // Return scroll cast bar
            if (_returnBarRoot != null && _world != null)
            {
                bool show = _world.ReturnActive && !_world.SelfDead;
                if (_returnBarRoot.activeSelf != show) _returnBarRoot.SetActive(show);
                if (show)
                {
                    float rem = Mathf.Max(0f, _world.ReturnEndUnscaledTime - Time.unscaledTime);
                    float prog = _world.ReturnDurationSec > 0.01f ? Mathf.Clamp01(1f - rem / _world.ReturnDurationSec) : 1f;
                    SetBarFill(_returnBarFill, prog);
                    if (_returnBarLabel != null)
                        _returnBarLabel.text = $"{(_world.ReturnKind == "teleport" ? "Teleporting" : "Returning to Town")}... {rem:0.0}s";
                    if (rem <= -1.0f) _world.CancelReturnScroll();
                }
            }

            // Live Unique timers countdown tick (1 Hz while open)
            if (_uniquesModal != null && _uniquesModal.activeSelf && _uniquesTab == "timers")
            {
                _uniqueTickTimer += Time.unscaledDeltaTime;
                if (_uniqueTickTimer >= 1f)
                {
                    _uniqueTickTimer = 0f;
                    RefreshUniquesModal();
                }
            }

            // Keep Death modal synced when player dies / revive offer arrives
            if (_world != null && _world.InWorld)
            {
                bool shouldShowDeath = _world.SelfDead && (_hudPanel != null && _hudPanel.activeSelf);
                if (_deathModal != null && _deathModal.activeSelf != shouldShowDeath)
                    UpdateDeathModalState();
                else if (shouldShowDeath)
                    UpdateDeathOfferLabel();
            }
            else if (_deathModal != null && _deathModal.activeSelf)
            {
                _deathModal.SetActive(false);
            }
        }

        #region 1. Alchemy (++) Modal

        private void BuildAlchemyModal()
        {
            _alchemyModal = CreateOrnatePanel("AlchemyModal", _modalCanvasRoot, 0.08f, 0.08f, 0.92f, 0.92f, true);
            var hdr = CreateOrnateHeader(_alchemyModal.transform, "ALCHEMY  (++)", 0.015f, 0.885f, 0.985f, 0.975f);
            AttachWindowDrag(hdr, _alchemyModal);

            CreateThemedButton(_alchemyModal.transform, "X", 0.915f, 0.895f, 0.975f, 0.965f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => _alchemyModal.SetActive(false));

            // Left selectable list (filter tabs + paginated items)
            var leftBox = CreateOrnateSlot("AlcmLeft", _alchemyModal.transform, 0.025f, 0.055f, 0.455f, 0.865f, false);
            CreateThemedButton(leftBox.transform, "ITEMS", 0.03f, 0.895f, 0.34f, 0.975f, SilkroadTheme.TabActiveSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => { _alcmFilter = "target"; _alcmPage = 0; RefreshAlchemyModal(); });
            CreateThemedButton(leftBox.transform, "ELIXIRS", 0.35f, 0.895f, 0.66f, 0.975f, SilkroadTheme.TabIdleSprite, SilkroadTheme.IvoryText, out _, 10)
                .onClick.AddListener(() => { _alcmFilter = "elixir"; _alcmPage = 0; RefreshAlchemyModal(); });
            CreateThemedButton(leftBox.transform, "POWDER", 0.67f, 0.895f, 0.97f, 0.975f, SilkroadTheme.TabIdleSprite, SilkroadTheme.IvoryText, out _, 10)
                .onClick.AddListener(() => { _alcmFilter = "powder"; _alcmPage = 0; RefreshAlchemyModal(); });

            _alcmFilterLabel = CreateNormText(leftBox.transform, "Tap an item to place in slot", 0.04f, 0.835f, 0.96f, 0.890f,
                10, SilkroadTheme.MutedText, TextAnchor.MiddleLeft, FontStyle.Italic, 8, 13);

            var listGo = CreateNormBox("ListArea", leftBox.transform, 0.02f, 0.11f, 0.98f, 0.83f, Color.clear);
            _alcmListArea = listGo.GetComponent<RectTransform>();

            CreateThemedButton(leftBox.transform, "▲ PREV", 0.06f, 0.02f, 0.47f, 0.095f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => { if (_alcmPage > 0) { _alcmPage--; RefreshAlchemyModal(); } });
            CreateThemedButton(leftBox.transform, "▼ NEXT", 0.53f, 0.02f, 0.94f, 0.095f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => { _alcmPage++; RefreshAlchemyModal(); });

            // Right Alchemy Forge panel (3 ornate Media.pk2 slots + v31 alchemy backdrop + Fuse button)
            var rightBox = CreateOrnateSlot("AlcmRight", _alchemyModal.transform, 0.475f, 0.055f, 0.975f, 0.865f, true);
            _alcmRightBgImg = CreateNormBox("AlcmBackdrop", rightBox.transform, 0.02f, 0.02f, 0.98f, 0.98f,
                (SilkroadTheme.AlchemyPlateSprite != null || SilkroadTheme.AlchemyBgSprite != null) ? new Color(1f, 1f, 1f, 0.72f) : Color.clear).GetComponent<Image>();
            _alcmRightBgImg.preserveAspect = false;
            _alcmRightBgImg.raycastTarget = false;
            if (SilkroadTheme.AlchemyPlateSprite != null) _alcmRightBgImg.sprite = SilkroadTheme.AlchemyPlateSprite;
            else if (SilkroadTheme.AlchemyBgSprite != null) _alcmRightBgImg.sprite = SilkroadTheme.AlchemyBgSprite;
            CreateNormText(rightBox.transform, "REINFORCEMENT  &  STONES", 0.05f, 0.89f, 0.95f, 0.965f,
                13, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 16);

            // Top-center Target Slot
            (_alcmTargetIcon, _alcmTargetText) = BuildAlchemySocket(rightBox.transform, "TARGET ITEM", 0.30f, 0.56f, 0.70f, 0.86f,
                () =>
                {
                    _alcmFilter = "target"; _alcmPage = 0; RefreshAlchemyModal();
                    var ti = _world?.GetItemInContainer(_alcmTargetContainer, _alcmTargetSlot);
                    if (ti != null && !string.IsNullOrEmpty(ti.itemId)) ShowItemTooltip(ti, ti.itemId, "Alchemy Target", "CLOSE", null);
                });

            // Bottom-left Elixir/Stone Slot
            (_alcmElixirIcon, _alcmElixirText) = BuildAlchemySocket(rightBox.transform, "ELIXIR / STONE", 0.06f, 0.28f, 0.46f, 0.53f,
                () =>
                {
                    _alcmFilter = "elixir"; _alcmPage = 0; RefreshAlchemyModal();
                    var ei = _alcmElixirSlot >= 0 ? _world?.GetItemInContainer("bag", _alcmElixirSlot) : null;
                    if (ei != null && !string.IsNullOrEmpty(ei.itemId)) ShowItemTooltip(ei, ei.itemId, "Alchemy Elixir", "CLOSE", null);
                });

            // Bottom-right Lucky Powder Slot (optional)
            (_alcmPowderIcon, _alcmPowderText) = BuildAlchemySocket(rightBox.transform, "LUCKY POWDER (OPT)", 0.54f, 0.28f, 0.94f, 0.53f,
                () =>
                {
                    _alcmFilter = "powder"; _alcmPage = 0; RefreshAlchemyModal();
                    var pi = _alcmPowderSlot >= 0 ? _world?.GetItemInContainer("bag", _alcmPowderSlot) : null;
                    if (pi != null && !string.IsNullOrEmpty(pi.itemId)) ShowItemTooltip(pi, pi.itemId, "Lucky Powder", "CLOSE", null);
                });

            // Success/Fail FX flash centered behind sockets
            var fxGo = CreateNormBox("AlcmFx", rightBox.transform, 0.22f, 0.35f, 0.78f, 0.88f, Color.clear);
            _alcmResultFxImg = fxGo.GetComponent<Image>();
            _alcmResultFxImg.preserveAspect = true;
            _alcmResultFxImg.raycastTarget = false;
            fxGo.SetActive(false);

            // Fuse / Enhance button + Clear button
            CreateThemedButton(rightBox.transform, "FUSE / ENHANCE", 0.12f, 0.125f, 0.70f, 0.235f,
                SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 14)
                .onClick.AddListener(OnAlchemyFuseClicked);
            CreateThemedButton(rightBox.transform, "CLEAR", 0.73f, 0.125f, 0.92f, 0.235f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.MutedText, out _, 11)
                .onClick.AddListener(() => { _alcmElixirSlot = -1; _alcmPowderSlot = -1; _alcmResultText.text = ""; RefreshAlchemyModal(); });

            _alcmResultText = CreateNormText(rightBox.transform, "Select target item + elixir, then tap FUSE.", 0.05f, 0.025f, 0.95f, 0.11f,
                12, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 15);
            SilkroadTheme.ApplyHudTextStyle(_alcmResultText, true);

            _alchemyModal.SetActive(false);
        }

        private (Image icon, Text label) BuildAlchemySocket(Transform parent, string title, float x0, float y0, float x1, float y1, Action onTap)
        {
            var sock = CreateNormBox($"Sock_{title}", parent, x0, y0, x1, y1, Color.clear);
            var bg = sock.GetComponent<Image>();
            bg.sprite = SilkroadTheme.AlcmSlotOpenSprite != null ? SilkroadTheme.AlcmSlotOpenSprite : SilkroadTheme.OrnateSlotSprite;
            bg.type = SilkroadTheme.AlcmSlotOpenSprite != null ? Image.Type.Simple : Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = true;
            sock.AddComponent<Button>().onClick.AddListener(() => onTap?.Invoke());

            var t = CreateNormText(sock.transform, title, 0.04f, 0.77f, 0.96f, 0.97f, 9, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 11);
            t.raycastTarget = false;
            SilkroadTheme.ApplyHudTextStyle(t, true);

            var icoGo = CreateNormBox("Icon", sock.transform, 0.28f, 0.24f, 0.72f, 0.76f, Color.clear);
            var ico = icoGo.GetComponent<Image>();
            ico.preserveAspect = true;
            ico.raycastTarget = false;

            var lbl = CreateNormText(sock.transform, "(Empty)", 0.04f, 0.03f, 0.96f, 0.24f, 9, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Normal, 7, 12);
            lbl.raycastTarget = false;
            SilkroadTheme.ApplyHudTextStyle(lbl, false);
            return (ico, lbl);
        }

        private void ToggleAlchemyModal()
        {
            if (_alchemyModal == null) return;
            bool next = !_alchemyModal.activeSelf;
            CloseOtherModals(next ? _alchemyModal : null);
            _alchemyModal.SetActive(next);
            if (next)
            {
                _ = GameCatalogs.EnsureItemTooltipCatalogLoadedAsync(_cache);
                _alchemyModal.transform.SetAsLastSibling();
                AutoSelectAlchemyDefaults();
                RefreshAlchemyModal();
            }
        }

        private void AutoSelectAlchemyDefaults()
        {
            if (_world == null) return;
            var bag = _world.InventoryBag;
            if (_alcmTargetSlot < 0 && _world.EquippedSlots?.weapon != null)
            {
                _alcmTargetContainer = "equip";
                _alcmTargetSlot = 0;
            }
            if (bag != null)
            {
                if (_alcmElixirSlot < 0)
                {
                    for (int i = 0; i < bag.Length; i++)
                    {
                        if (bag[i] != null && (GameCatalogs.IsElixirItem(bag[i].itemId) || GameCatalogs.IsStoneItem(bag[i].itemId)))
                        {
                            _alcmElixirSlot = i;
                            break;
                        }
                    }
                }
                if (_alcmPowderSlot < 0)
                {
                    for (int i = 0; i < bag.Length; i++)
                    {
                        if (bag[i] != null && GameCatalogs.IsPowderItem(bag[i].itemId))
                        {
                            _alcmPowderSlot = i;
                            break;
                        }
                    }
                }
            }
        }

        private void RefreshAlchemyModal()
        {
            if (_world == null || _alcmListArea == null) return;
            foreach (var g in _alcmDynamic) Destroy(g);
            _alcmDynamic.Clear();

            // Update 3 forge sockets
            var tItem = _world.GetItemInContainer(_alcmTargetContainer, _alcmTargetSlot);
            if (tItem != null && !string.IsNullOrEmpty(tItem.itemId))
            {
                _alcmTargetIcon.color = Color.white;
                ApplyIconAsync(_alcmTargetIcon, GameCatalogs.ResolveItemIconPath(tItem.itemId, _world.SelfGender), null);
                _alcmTargetText.text = $"{GameCatalogs.GetItemDisplayName(tItem.itemId)} +{tItem.plus}";
            }
            else
            {
                _alcmTargetIcon.sprite = null; _alcmTargetIcon.color = Color.clear;
                _alcmTargetText.text = "(Tap Items)";
            }

            var eItem = _alcmElixirSlot >= 0 ? _world.GetItemInContainer("bag", _alcmElixirSlot) : null;
            if (eItem != null && !string.IsNullOrEmpty(eItem.itemId))
            {
                _alcmElixirIcon.color = Color.white;
                ApplyIconAsync(_alcmElixirIcon, GameCatalogs.ResolveItemIconPath(eItem.itemId, _world.SelfGender), null);
                _alcmElixirText.text = $"{GameCatalogs.GetItemDisplayName(eItem.itemId)} x{Mathf.Max(1, eItem.qty)}";
            }
            else
            {
                _alcmElixirSlot = -1;
                _alcmElixirIcon.sprite = null; _alcmElixirIcon.color = Color.clear;
                _alcmElixirText.text = "(None)";
            }

            var pItem = _alcmPowderSlot >= 0 ? _world.GetItemInContainer("bag", _alcmPowderSlot) : null;
            if (pItem != null && !string.IsNullOrEmpty(pItem.itemId))
            {
                _alcmPowderIcon.color = Color.white;
                ApplyIconAsync(_alcmPowderIcon, GameCatalogs.ResolveItemIconPath(pItem.itemId, _world.SelfGender), null);
                _alcmPowderText.text = $"{GameCatalogs.GetItemDisplayName(pItem.itemId)} x{Mathf.Max(1, pItem.qty)}";
            }
            else
            {
                _alcmPowderSlot = -1;
                _alcmPowderIcon.sprite = null; _alcmPowderIcon.color = Color.clear;
                _alcmPowderText.text = "(Optional)";
            }

            // Build candidate list for active filter
            var cands = new List<(string cont, int slot, InvItemDto item)>();
            if (_alcmFilter == "target")
            {
                for (int i = 0; i < 15; i++)
                {
                    var eq = _world.GetEquipSlotItem(i);
                    if (eq != null && GameCatalogs.IsEnhanceableEquipment(eq.itemId))
                        cands.Add(("equip", i, eq));
                }
            }
            var bag = _world.InventoryBag;
            if (bag != null)
            {
                for (int i = 0; i < bag.Length; i++)
                {
                    var it = bag[i];
                    if (it == null || string.IsNullOrEmpty(it.itemId)) continue;
                    if (_alcmFilter == "target" && GameCatalogs.IsEnhanceableEquipment(it.itemId))
                        cands.Add(("bag", i, it));
                    else if (_alcmFilter == "elixir" && (GameCatalogs.IsElixirItem(it.itemId) || GameCatalogs.IsStoneItem(it.itemId)))
                        cands.Add(("bag", i, it));
                    else if (_alcmFilter == "powder" && GameCatalogs.IsPowderItem(it.itemId))
                        cands.Add(("bag", i, it));
                }
            }

            const int perPage = 6;
            int maxPage = Mathf.Max(0, (cands.Count - 1) / perPage);
            _alcmPage = Mathf.Clamp(_alcmPage, 0, maxPage);
            _alcmFilterLabel.text = $"{_alcmFilter.ToUpperInvariant()} ({cands.Count})  Page {_alcmPage + 1}/{maxPage + 1}";

            if (cands.Count == 0)
            {
                var empty = CreateNormText(_alcmListArea,
                    _alcmFilter == "elixir" ? "No Elixirs or Stones in bag.\nHunt mobs for Elixir drops!" :
                    _alcmFilter == "powder" ? "No Lucky Powder in bag (optional)." : "No enhanceable items found.",
                    0.06f, 0.35f, 0.94f, 0.65f, 12, SilkroadTheme.MutedText, TextAnchor.MiddleCenter);
                empty.horizontalOverflow = HorizontalWrapMode.Wrap;
                _alcmDynamic.Add(empty.gameObject);
                return;
            }

            int start = _alcmPage * perPage;
            int end = Mathf.Min(cands.Count, start + perPage);
            for (int i = start; i < end; i++)
            {
                int rowIdx = i - start;
                var c = cands[i];
                float y1 = 0.985f - rowIdx * 0.163f;
                var row = CreateOrnateSlot($"AC_{i}", _alcmListArea, 0.01f, y1 - 0.148f, 0.99f, y1, false);
                var ico = CreateNormBox("Ico", row.transform, 0.03f, 0.12f, 0.17f, 0.88f, Color.clear).GetComponent<Image>();
                ico.preserveAspect = true;
                ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(c.item.itemId, _world.SelfGender), null);

                string tag = c.cont == "equip" ? "[EQ] " : "";
                string plusStr = c.item.plus > 0 ? $" +{c.item.plus}" : "";
                string qtyStr = c.item.qty > 1 ? $" x{c.item.qty}" : "";
                var rowImg = row.GetComponent<Image>();
                if (rowImg != null) rowImg.raycastTarget = true;
                var cItem = c.item;
                string cc = c.cont; int cs = c.slot;
                row.AddComponent<Button>().onClick.AddListener(() =>
                    ShowItemTooltip(cItem, cItem.itemId, cc == "equip" ? "Equipped" : "Bag Item", "SELECT", () =>
                    {
                        if (_alcmFilter == "target") { _alcmTargetContainer = cc; _alcmTargetSlot = cs; }
                        else if (_alcmFilter == "elixir") { _alcmElixirSlot = cs; }
                        else { _alcmPowderSlot = cs; }
                        RefreshAlchemyModal();
                    }));
                var lbl = CreateNormText(row.transform, $"{tag}{GameCatalogs.GetItemDisplayName(c.item.itemId)}{plusStr}{qtyStr}",
                    0.20f, 0.10f, 0.78f, 0.90f, 11, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 13);
                lbl.raycastTarget = false;

                CreateThemedButton(row.transform, "SET", 0.80f, 0.16f, 0.97f, 0.84f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 10)
                    .onClick.AddListener(() =>
                    {
                        if (_alcmFilter == "target") { _alcmTargetContainer = cc; _alcmTargetSlot = cs; }
                        else if (_alcmFilter == "elixir") { _alcmElixirSlot = cs; }
                        else { _alcmPowderSlot = cs; }
                        RefreshAlchemyModal();
                    });
                _alcmDynamic.Add(row);
            }
        }

        private void OnAlchemyFuseClicked()
        {
            if (_world == null) return;
            var t = _world.GetItemInContainer(_alcmTargetContainer, _alcmTargetSlot);
            var e = _alcmElixirSlot >= 0 ? _world.GetItemInContainer("bag", _alcmElixirSlot) : null;
            if (t == null || string.IsNullOrEmpty(t.itemId)) { _alcmResultText.text = "Select a target item first."; return; }
            if (e == null || string.IsNullOrEmpty(e.itemId)) { _alcmResultText.text = "Place an Elixir or Magic Stone first."; return; }

            if (GameCatalogs.IsStoneItem(e.itemId))
                _world.ApplyMagicStone(_alcmTargetContainer, _alcmTargetSlot, _alcmElixirSlot);
            else
                _world.EnhanceItem(_alcmElixirSlot, _alcmTargetContainer, _alcmTargetSlot, _alcmPowderSlot);
        }

        private void HandleAlchemyResultUi(bool success, string text)
        {
            if (_alcmResultText != null)
            {
                _alcmResultText.text = text;
                _alcmResultText.color = success ? new Color(1f, 0.90f, 0.35f) : new Color(1f, 0.42f, 0.36f);
            }
            if (_alcmResultFxImg != null)
            {
                var sp = success ? SilkroadTheme.AlcmEffectSuccessSprite : SilkroadTheme.AlcmEffectFailSprite;
                if (sp != null)
                {
                    _alcmResultFxImg.sprite = sp;
                    _alcmResultFxImg.color = Color.white;
                    _alcmResultFxImg.gameObject.SetActive(true);
                    _alcmResultFxTimer = 1.1f;
                }
            }
            if (_alchemyModal != null && _alchemyModal.activeSelf) RefreshAlchemyModal();
        }

        #endregion

        #region 2. Storage / Warehouse Modal

        private void BuildStorageModal()
        {
            _storageModal = CreateOrnatePanel("StorageModal", _modalCanvasRoot, 0.06f, 0.07f, 0.94f, 0.93f, true);
            var hdr = CreateOrnateHeader(_storageModal.transform, "STORAGE  /  WAREHOUSE", 0.015f, 0.89f, 0.985f, 0.975f);
            AttachWindowDrag(hdr, _storageModal);

            CreateThemedButton(_storageModal.transform, "X", 0.915f, 0.90f, 0.975f, 0.968f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(CloseStorageModal);

            // Left: Bag
            var left = CreateOrnateSlot("BagCol", _storageModal.transform, 0.02f, 0.14f, 0.49f, 0.87f, false);
            CreateNormText(left.transform, "INVENTORY  (1-tap DEPOSIT)", 0.04f, 0.91f, 0.96f, 0.98f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 14);
            _storageBagArea = CreateNormBox("BagList", left.transform, 0.02f, 0.11f, 0.98f, 0.90f, Color.clear).GetComponent<RectTransform>();
            CreateThemedButton(left.transform, "▲", 0.10f, 0.018f, 0.46f, 0.095f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 11)
                .onClick.AddListener(() => { if (_storageBagPage > 0) { _storageBagPage--; RefreshStorageModal(); } });
            CreateThemedButton(left.transform, "▼", 0.54f, 0.018f, 0.90f, 0.095f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 11)
                .onClick.AddListener(() => { _storageBagPage++; RefreshStorageModal(); });

            // Right: Storage
            var right = CreateOrnateSlot("BankCol", _storageModal.transform, 0.51f, 0.14f, 0.98f, 0.87f, false);
            _storageCapText = CreateNormText(right.transform, "STORAGE  (0/36)", 0.04f, 0.91f, 0.96f, 0.98f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 14);
            _storageBankArea = CreateNormBox("BankList", right.transform, 0.02f, 0.11f, 0.98f, 0.90f, Color.clear).GetComponent<RectTransform>();
            CreateThemedButton(right.transform, "▲", 0.10f, 0.018f, 0.46f, 0.095f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 11)
                .onClick.AddListener(() => { if (_storageBankPage > 0) { _storageBankPage--; RefreshStorageModal(); } });
            CreateThemedButton(right.transform, "▼", 0.54f, 0.018f, 0.90f, 0.095f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 11)
                .onClick.AddListener(() => { _storageBankPage++; RefreshStorageModal(); });

            // Bottom Gold Transfer strip
            var goldBar = CreateOrnateSlot("GoldBar", _storageModal.transform, 0.02f, 0.03f, 0.98f, 0.12f, false);
            _storageGoldText = CreateNormText(goldBar.transform, "Bag: 0g   |   Storage: 0g", 0.03f, 0.10f, 0.50f, 0.90f, 12, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 15);
            CreateThemedButton(goldBar.transform, "+1M GOLD", 0.51f, 0.14f, 0.66f, 0.86f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 10)
                .onClick.AddListener(() => _world?.BankDepositGold(1000000L));
            CreateThemedButton(goldBar.transform, "-1M GOLD", 0.67f, 0.14f, 0.82f, 0.86f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => _world?.BankWithdrawGold(1000000L));
            CreateThemedButton(goldBar.transform, "ALL IN", 0.83f, 0.14f, 0.97f, 0.86f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.IvoryText, out _, 10)
                .onClick.AddListener(() => { if (_world != null && _world.GetDisplayGold() > 0) _world.BankDepositGold(System.Math.Min(_world.GetDisplayGold(), 2000000000L)); });

            _storageModal.SetActive(false);
        }

        private void OpenStorageModal(string rawNpcId = "npc_ch_warehouse")
        {
            if (_storageModal == null) return;
            CloseOtherModals(_storageModal);
            _storageModal.SetActive(true);
            _storageModal.transform.SetAsLastSibling();
            _ = GameCatalogs.EnsureItemTooltipCatalogLoadedAsync(_cache);
            _storageBagPage = 0;
            _storageBankPage = 0;
            _world?.OpenBankSession(rawNpcId);
            RefreshStorageModal();
        }

        private void CloseStorageModal()
        {
            if (_storageModal != null) _storageModal.SetActive(false);
            _world?.CloseBankSession();
        }

        private void RefreshStorageModal()
        {
            if (_world == null) return;
            foreach (var g in _storageDynamic) Destroy(g);
            _storageDynamic.Clear();

            _storageGoldText.text = $"Bag: {_world.GetDisplayGold():N0}g   |   Storage: {_world.BankGold:N0}g";
            _storageCapText.text = $"STORAGE  ({_world.BankSlots.Count}/{_world.BankCapacity})";

            const int perPage = 6;

            // Bag items -> DEPOSIT
            var bagEntries = new List<(int slot, InvItemDto item)>();
            if (_world.InventoryBag != null)
            {
                for (int i = 0; i < _world.InventoryBag.Length; i++)
                {
                    var it = _world.InventoryBag[i];
                    if (it != null && !string.IsNullOrEmpty(it.itemId))
                        bagEntries.Add((i, it));
                }
            }
            int bagMaxPage = Mathf.Max(0, (bagEntries.Count - 1) / perPage);
            _storageBagPage = Mathf.Clamp(_storageBagPage, 0, bagMaxPage);
            for (int i = _storageBagPage * perPage; i < Mathf.Min(bagEntries.Count, (_storageBagPage + 1) * perPage); i++)
            {
                int r = i - _storageBagPage * perPage;
                var entry = bagEntries[i];
                float y1 = 0.985f - r * 0.163f;
                var row = CreateOrnateSlot($"SB_{i}", _storageBagArea, 0.01f, y1 - 0.148f, 0.99f, y1, false);
                var ico = CreateNormBox("Ico", row.transform, 0.02f, 0.12f, 0.15f, 0.88f, Color.clear).GetComponent<Image>();
                ico.preserveAspect = true;
                ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(entry.item.itemId, _world.SelfGender), null);
                string plusStr = entry.item.plus > 0 ? $" +{entry.item.plus}" : "";
                int slot = entry.slot;
                var bItem = entry.item;
                row.GetComponent<Image>().raycastTarget = true;
                row.AddComponent<Button>().onClick.AddListener(() =>
                    ShowItemTooltip(bItem, bItem.itemId, "Inventory", "DEPOSIT", () => _world.BankDepositItem(slot, 999)));
                CreateNormText(row.transform, $"{GameCatalogs.GetItemDisplayName(entry.item.itemId)}{plusStr} x{Mathf.Max(1, entry.item.qty)}",
                    0.17f, 0.10f, 0.72f, 0.90f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 13);
                CreateThemedButton(row.transform, "DEPOSIT", 0.74f, 0.14f, 0.97f, 0.86f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 9)
                    .onClick.AddListener(() => _world.BankDepositItem(slot, 999));
                _storageDynamic.Add(row);
            }

            // Storage items -> WITHDRAW
            int bankMaxPage = Mathf.Max(0, (_world.BankSlots.Count - 1) / perPage);
            _storageBankPage = Mathf.Clamp(_storageBankPage, 0, bankMaxPage);
            if (_world.BankSlots.Count == 0)
            {
                var em = CreateNormText(_storageBankArea, "Storage is empty.\nStand near Storage Keeper Wangu\nand tap DEPOSIT on any bag item.",
                    0.08f, 0.35f, 0.92f, 0.65f, 11, SilkroadTheme.MutedText, TextAnchor.MiddleCenter);
                em.horizontalOverflow = HorizontalWrapMode.Wrap;
                _storageDynamic.Add(em.gameObject);
            }
            else
            {
                for (int i = _storageBankPage * perPage; i < Mathf.Min(_world.BankSlots.Count, (_storageBankPage + 1) * perPage); i++)
                {
                    int r = i - _storageBankPage * perPage;
                    var bs = _world.BankSlots[i];
                    if (bs == null || bs.stack == null) continue;
                    float y1 = 0.985f - r * 0.163f;
                    var row = CreateOrnateSlot($"BK_{i}", _storageBankArea, 0.01f, y1 - 0.148f, 0.99f, y1, false);
                    var ico = CreateNormBox("Ico", row.transform, 0.02f, 0.12f, 0.15f, 0.88f, Color.clear).GetComponent<Image>();
                    ico.preserveAspect = true;
                    ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(bs.stack.itemId, _world.SelfGender), null);
                    string plusStr = bs.stack.plus > 0 ? $" +{bs.stack.plus}" : "";
                    int bSlot = bs.slot;
                    var sItem = bs.stack;
                    row.GetComponent<Image>().raycastTarget = true;
                    row.AddComponent<Button>().onClick.AddListener(() =>
                        ShowItemTooltip(sItem, sItem.itemId, "Storage", "WITHDRAW", () => _world.BankWithdrawItem(bSlot, 999)));
                    CreateNormText(row.transform, $"{GameCatalogs.GetItemDisplayName(bs.stack.itemId)}{plusStr} x{Mathf.Max(1, bs.stack.qty)}",
                        0.17f, 0.10f, 0.72f, 0.90f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 13);
                    CreateThemedButton(row.transform, "WITHDRAW", 0.74f, 0.14f, 0.97f, 0.86f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 9)
                        .onClick.AddListener(() => _world.BankWithdrawItem(bSlot, 999));
                    _storageDynamic.Add(row);
                }
            }
        }

        #endregion

        #region 3. Pets & Mounts Modal

        private void BuildPetsModal()
        {
            _petsModal = CreateOrnatePanel("PetsModal", _modalCanvasRoot, 0.14f, 0.11f, 0.86f, 0.89f, true);
            var hdr = CreateOrnateHeader(_petsModal.transform, "PETS  &  MOUNTS", 0.015f, 0.885f, 0.985f, 0.975f);
            AttachWindowDrag(hdr, _petsModal);

            CreateThemedButton(_petsModal.transform, "X", 0.915f, 0.895f, 0.975f, 0.965f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => _petsModal.SetActive(false));
            _petsBodyArea = CreateOrnateSlot("PetsBody", _petsModal.transform, 0.03f, 0.045f, 0.97f, 0.865f, false).GetComponent<RectTransform>();
            _petsModal.SetActive(false);
        }

        private void TogglePetsModal()
        {
            if (_petsModal == null) return;
            bool next = !_petsModal.activeSelf;
            CloseOtherModals(next ? _petsModal : null);
            _petsModal.SetActive(next);
            if (next) RefreshPetsModal();
        }

        private void RefreshPetsModal()
        {
            if (_world == null || _petsBodyArea == null) return;
            foreach (var g in _petsDynamic) Destroy(g);
            _petsDynamic.Clear();

            // Active status bar
            string mStatus = _world.ActiveMount != null ? $"Mount: ACTIVE ({GameCatalogs.GetItemDisplayName(_world.ActiveMount.modelKey)})" : "Mount: None";
            string pStatus = _world.ActivePet != null && _world.ActivePet.active ? $"Grab Pet: {GameCatalogs.GetItemDisplayName(_world.ActivePet.petId)}" : "Grab Pet: None";
            string gStatus = _world.ActiveGrowthPet != null && _world.ActiveGrowthPet.active ? $"Wolf: Lv.{_world.ActiveGrowthPet.level}" : "Wolf: None";
            var stLbl = CreateNormText(_petsBodyArea, $"{mStatus}   |   {pStatus}   |   {gStatus}",
                0.03f, 0.90f, 0.97f, 0.98f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 14);
            _petsDynamic.Add(stLbl.gameObject);

            // Grab Pet Auto-Loot settings strip
            var ps = _world.PetSettings ?? new PetSettingsDto();
            AddPetToggleBtn(0.03f, 0.79f, 0.25f, 0.88f, $"LOOT: {(ps.grab ? "ON" : "OFF")}", ps.grab,
                () => { ps.grab = !ps.grab; _world.UpdatePetSettings(ps); });
            AddPetToggleBtn(0.27f, 0.79f, 0.49f, 0.88f, $"GOLD: {(ps.gold ? "ON" : "OFF")}", ps.gold,
                () => { ps.gold = !ps.gold; _world.UpdatePetSettings(ps); });
            AddPetToggleBtn(0.51f, 0.79f, 0.73f, 0.88f, $"GEAR: {(ps.equipment ? "ON" : "OFF")}", ps.equipment,
                () => { ps.equipment = !ps.equipment; _world.UpdatePetSettings(ps); });
            AddPetToggleBtn(0.75f, 0.79f, 0.97f, 0.88f, $"OTHER: {(ps.other ? "ON" : "OFF")}", ps.other,
                () => { ps.other = !ps.other; _world.UpdatePetSettings(ps); });

            // List Horse/Grab Pet/Wolf items in bag
            var list = new List<(int slot, string kind, InvItemDto it)>();
            if (_world.InventoryBag != null)
            {
                for (int i = 0; i < _world.InventoryBag.Length; i++)
                {
                    var it = _world.InventoryBag[i];
                    if (it == null || string.IsNullOrEmpty(it.itemId)) continue;
                    if (GameCatalogs.IsMountItem(it.itemId)) list.Add((i, "mount", it));
                    else if (GameCatalogs.IsGrabPetItem(it.itemId)) list.Add((i, "pet", it));
                    else if (GameCatalogs.IsGrowthPetItem(it.itemId)) list.Add((i, "gpet", it));
                }
            }

            if (list.Count == 0)
            {
                var em = CreateNormText(_petsBodyArea, "No Horses, Grab Pets, or Wolf Flutes in your bag.\nVisit the F10 Item Mall (Pets tab) to get one!",
                    0.08f, 0.35f, 0.92f, 0.65f, 13, SilkroadTheme.MutedText, TextAnchor.MiddleCenter);
                em.horizontalOverflow = HorizontalWrapMode.Wrap;
                var mallBtn = CreateThemedButton(_petsBodyArea, "OPEN ITEM MALL (PETS)", 0.30f, 0.16f, 0.70f, 0.28f,
                    SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 12);
                mallBtn.onClick.AddListener(() => { _activeMallTab = "Pets"; ToggleMallModal(); });
                _petsDynamic.Add(em.gameObject);
                _petsDynamic.Add(mallBtn.gameObject);
                return;
            }

            int show = Mathf.Min(6, list.Count);
            for (int i = 0; i < show; i++)
            {
                var entry = list[i];
                int col = i % 2, row = i / 2;
                float x0 = 0.03f + col * 0.485f, y1 = 0.75f - row * 0.21f;
                var card = CreateOrnateSlot($"PM_{i}", _petsBodyArea, x0, y1 - 0.185f, x0 + 0.46f, y1, false);
                var ico = CreateNormBox("Ico", card.transform, 0.03f, 0.14f, 0.22f, 0.86f, Color.clear).GetComponent<Image>();
                ico.preserveAspect = true;
                ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(entry.it.itemId, _world.SelfGender), null);

                string badge = entry.kind == "mount" ? "Mount" : entry.kind == "pet" ? "Grab Pet" : "Growth Pet";
                CreateNormText(card.transform, $"{GameCatalogs.GetItemDisplayName(entry.it.itemId)}\n[{badge}]",
                    0.25f, 0.10f, 0.67f, 0.90f, 11, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 13);

                bool isActive = (entry.kind == "mount" && _world.ActiveMount != null)
                             || (entry.kind == "pet" && _world.ActivePet != null && _world.ActivePet.active && _world.ActivePet.bagSlot == entry.slot)
                             || (entry.kind == "gpet" && _world.ActiveGrowthPet != null && _world.ActiveGrowthPet.active && _world.ActiveGrowthPet.bagSlot == entry.slot);
                string btnLbl = entry.kind == "mount" ? (isActive ? "DISMOUNT" : "MOUNT") : (isActive ? "DISMISS" : "SUMMON");
                int slot = entry.slot;
                string kind = entry.kind;
                CreateThemedButton(card.transform, btnLbl, 0.69f, 0.16f, 0.97f, 0.84f,
                    isActive ? SilkroadTheme.RedButtonSprite : SilkroadTheme.GoldButtonSprite,
                    isActive ? SilkroadTheme.IvoryText : new Color(0.10f, 0.07f, 0.03f), out _, 10)
                    .onClick.AddListener(() =>
                    {
                        if (kind == "mount") { if (isActive) _world.Dismount(); else _world.UseMount(slot); }
                        else if (kind == "pet") { if (isActive) _world.DismissPet(); else _world.SummonPet(slot); }
                        else { if (isActive) _world.DismissGrowthPet(); else _world.SummonGrowthPet(slot); }
                    });
                _petsDynamic.Add(card);
            }

            // Active Wolf command strip at bottom
            if (_world.ActiveGrowthPet != null && _world.ActiveGrowthPet.active)
            {
                var atkB = CreateThemedButton(_petsBodyArea, "WOLF ATTACK", 0.08f, 0.03f, 0.35f, 0.12f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 10);
                atkB.onClick.AddListener(() => { if (_world.SelectedTargetId != 0) _world.CommandGrowthPet("attack", _world.SelectedTargetId); });
                var folB = CreateThemedButton(_petsBodyArea, "FOLLOW", 0.37f, 0.03f, 0.63f, 0.12f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.IvoryText, out _, 10);
                folB.onClick.AddListener(() => _world.CommandGrowthPet("follow"));
                string nextMode = _world.ActiveGrowthPet.mode == "offensive" ? "defensive" : "offensive";
                var modB = CreateThemedButton(_petsBodyArea, $"MODE: {(_world.ActiveGrowthPet.mode ?? "off").ToUpperInvariant()}", 0.65f, 0.03f, 0.92f, 0.12f, SilkroadTheme.TabActiveSprite, SilkroadTheme.GoldBright, out _, 10);
                modB.onClick.AddListener(() => _world.CommandGrowthPet("mode", 0, nextMode));
                _petsDynamic.Add(atkB.gameObject); _petsDynamic.Add(folB.gameObject); _petsDynamic.Add(modB.gameObject);
            }
        }

        private void AddPetToggleBtn(float x0, float y0, float x1, float y1, string label, bool on, Action onClick)
        {
            var b = CreateThemedButton(_petsBodyArea, label, x0, y0, x1, y1,
                on ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite,
                on ? SilkroadTheme.GoldBright : SilkroadTheme.MutedText, out _, 10);
            b.onClick.AddListener(() => onClick?.Invoke());
            _petsDynamic.Add(b.gameObject);
        }

        #endregion

        #region 4. Unique Boss Timers & Ranking Modal

        private void BuildUniquesModal()
        {
            _uniquesModal = CreateOrnatePanel("UniquesModal", _modalCanvasRoot, 0.14f, 0.11f, 0.86f, 0.89f, true);
            var hdr = CreateOrnateHeader(_uniquesModal.transform, "UNIQUE BOSSES  &  TIMERS", 0.015f, 0.885f, 0.985f, 0.975f);
            AttachWindowDrag(hdr, _uniquesModal);

            CreateThemedButton(_uniquesModal.transform, "X", 0.915f, 0.895f, 0.975f, 0.965f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => _uniquesModal.SetActive(false));

            var tBtn = CreateThemedButton(_uniquesModal.transform, "SPAWN TIMERS", 0.03f, 0.79f, 0.34f, 0.865f, SilkroadTheme.TabActiveSprite, SilkroadTheme.GoldBright, out _, 11);
            _uniquesTabTimersImg = tBtn.GetComponent<Image>();
            tBtn.onClick.AddListener(() => { _uniquesTab = "timers"; RefreshUniquesModal(); });
            var bBtn = CreateThemedButton(_uniquesModal.transform, "UNIQUE RANKING", 0.36f, 0.79f, 0.67f, 0.865f, SilkroadTheme.TabIdleSprite, SilkroadTheme.IvoryText, out _, 11);
            _uniquesTabBoardImg = bBtn.GetComponent<Image>();
            bBtn.onClick.AddListener(() => { _uniquesTab = "board"; _world?.RequestUniqueBoard("board"); RefreshUniquesModal(); });
            CreateThemedButton(_uniquesModal.transform, "REFRESH", 0.72f, 0.79f, 0.97f, 0.865f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 11)
                .onClick.AddListener(() => { _world?.RequestUniqueBoard("board"); RefreshUniquesModal(); });

            _uniquesBodyArea = CreateOrnateSlot("UniquesBody", _uniquesModal.transform, 0.03f, 0.045f, 0.97f, 0.775f, false).GetComponent<RectTransform>();
            _uniquesModal.SetActive(false);
        }

        private void ToggleUniquesModal()
        {
            if (_uniquesModal == null) return;
            bool next = !_uniquesModal.activeSelf;
            CloseOtherModals(next ? _uniquesModal : null);
            _uniquesModal.SetActive(next);
            if (next)
            {
                _uniquesTab = "timers";
                _uniqueTickTimer = 0f;
                _uniquesModal.transform.SetAsLastSibling();
                _world?.RequestUniqueBoard("board");
                RefreshUniquesModal();
            }
        }

        private void RefreshUniquesModal()
        {
            if (_world == null || _uniquesBodyArea == null) return;
            if (_uniquesTabTimersImg != null) _uniquesTabTimersImg.sprite = _uniquesTab == "timers" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;
            if (_uniquesTabBoardImg != null) _uniquesTabBoardImg.sprite = _uniquesTab == "board" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;
            foreach (var g in _uniquesDynamic) Destroy(g);
            _uniquesDynamic.Clear();

            if (_uniquesTab == "board")
            {
                var board = _world.UniqueBoard;
                if (board == null || board.rows == null || board.rows.Length == 0)
                {
                    var em = CreateNormText(_uniquesBodyArea, "No Unique kills recorded yet.\nDefeat Tiger Girl or Uruchi to lead the board!",
                        0.08f, 0.35f, 0.92f, 0.65f, 13, SilkroadTheme.MutedText, TextAnchor.MiddleCenter);
                    em.horizontalOverflow = HorizontalWrapMode.Wrap;
                    _uniquesDynamic.Add(em.gameObject);
                    return;
                }
                int show = Mathf.Min(8, board.rows.Length);
                for (int i = 0; i < show; i++)
                {
                    var r = board.rows[i];
                    float y1 = 0.97f - i * 0.118f;
                    var row = CreateOrnateSlot($"UB_{i}", _uniquesBodyArea, 0.02f, y1 - 0.105f, 0.98f, y1, false);
                    CreateNormText(row.transform, $"#{r.rank}   {r.name}   (Lv.{r.level})", 0.04f, 0.08f, 0.70f, 0.92f, 12,
                        r.rank <= 3 ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold);
                    CreateNormText(row.transform, $"{r.points} pts", 0.72f, 0.08f, 0.96f, 0.92f, 12, SilkroadTheme.NpcGreen, TextAnchor.MiddleRight, FontStyle.Bold);
                    _uniquesDynamic.Add(row);
                }
                return;
            }

            // Spawn Timers for all 6 server Uniques
            string[] fallbackIds = { "mob_tigerwoman", "mob_uruchi", "mob_isyutaru", "mob_bonelord", "mob_kerberos", "mob_ivy" };
            double serverNowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + _world.UniqueServerOffsetMs;
            int count = _world.UniqueTimers.Count > 0 ? Mathf.Min(6, _world.UniqueTimers.Count) : fallbackIds.Length;
            for (int i = 0; i < count; i++)
            {
                UniqueTimerDto u = _world.UniqueTimers.Count > 0 ? _world.UniqueTimers[i] : null;
                string mid = u != null ? u.monsterId : fallbackIds[i];
                string disp = GameCatalogs.GetUniqueDisplayName(mid);
                string zone = u != null ? GameCatalogs.GetZoneDisplayName(u.zoneId) : "—";
                bool live = u != null && u.live;

                string statusStr;
                Color statusCol;
                if (u == null) { statusStr = "WAITING..."; statusCol = SilkroadTheme.MutedText; }
                else if (live) { statusStr = "● ALIVE"; statusCol = SilkroadTheme.NpcGreen; }
                else
                {
                    double remSec = System.Math.Max(0.0, (u.spawnAtMs - serverNowMs) / 1000.0);
                    int hh = (int)(remSec / 3600.0);
                    int mm = (int)((remSec % 3600.0) / 60.0);
                    int ss = (int)(remSec % 60.0);
                    statusStr = $"Respawn: {hh:00}:{mm:00}:{ss:00}";
                    statusCol = SilkroadTheme.GoldBright;
                }

                string killer = _world.UniqueLastKillers.TryGetValue(disp, out var k) ? $"Last: {k}" : "Last: —";
                float y1 = 0.97f - i * 0.158f;
                var card = CreateOrnateSlot($"UT_{i}", _uniquesBodyArea, 0.02f, y1 - 0.142f, 0.98f, y1, false);
                CreateNormText(card.transform, $"{disp}   ({zone})", 0.04f, 0.45f, 0.62f, 0.92f, 13, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold);
                CreateNormText(card.transform, killer, 0.04f, 0.08f, 0.62f, 0.46f, 10, SilkroadTheme.MutedText, TextAnchor.MiddleLeft, FontStyle.Normal);
                CreateNormText(card.transform, statusStr, 0.63f, 0.12f, 0.96f, 0.88f, 12, statusCol, TextAnchor.MiddleRight, FontStyle.Bold);
                _uniquesDynamic.Add(card);
            }
        }

        #endregion

        #region 5. Return Scroll Casting Gauge

        private void BuildReturnCastBar()
        {
            _returnBarRoot = CreateOrnatePanel("ReturnCastBar", _modalCanvasRoot, 0.30f, 0.21f, 0.70f, 0.305f, false);
            _returnBarLabel = CreateNormText(_returnBarRoot.transform, "Returning to Town...", 0.05f, 0.50f, 0.74f, 0.92f,
                12, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 15);
            SilkroadTheme.ApplyHudTextStyle(_returnBarLabel, true);
            (_returnBarFill, _) = CreateNormBar(_returnBarRoot.transform, new Color(0.26f, 0.82f, 0.96f, 1f), string.Empty, 0.05f, 0.14f, 0.74f, 0.44f);
            if (SilkroadTheme.ReturnGaugeSprite != null) _returnBarFill.sprite = SilkroadTheme.ReturnGaugeSprite;
            CreateThemedButton(_returnBarRoot.transform, "CANCEL", 0.77f, 0.16f, 0.96f, 0.84f,
                SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 10)
                .onClick.AddListener(() => _world?.CancelReturnScroll());
            _returnBarRoot.SetActive(false);
        }

        #endregion

        #region 6. Silkroad "You Have Died" Modal

        private void BuildDeathModal()
        {
            _deathModal = CreateNormBox("DeathModalRoot", _modalCanvasRoot, 0f, 0f, 1f, 1f, new Color(0.08f, 0.01f, 0.01f, 0.48f));
            _deathModal.GetComponent<Image>().raycastTarget = true;

            var bannerGo = CreateNormBox("DeathBanner", _deathModal.transform, 0.16f, 0.54f, 0.84f, 0.78f, Color.white);
            var bImg = bannerGo.GetComponent<Image>();
            bImg.sprite = SilkroadTheme.DeathBannerSprite != null ? SilkroadTheme.DeathBannerSprite : SilkroadTheme.OrnatePanelSprite;
            bImg.type = SilkroadTheme.DeathBannerSprite != null ? Image.Type.Simple : Image.Type.Sliced;
            bImg.raycastTarget = false;

            var title = CreateNormText(bannerGo.transform, "YOU HAVE DIED", 0.05f, 0.34f, 0.95f, 0.88f,
                28, new Color(0.98f, 0.78f, 0.38f), TextAnchor.MiddleCenter, FontStyle.Bold, 16, 36);
            SilkroadTheme.ApplyHudTextStyle(title, true);
            _deathSubText = CreateNormText(bannerGo.transform, "Choose how you wish to resurrect.",
                0.08f, 0.06f, 0.92f, 0.36f, 12, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Normal, 9, 15);
            SilkroadTheme.ApplyHudTextStyle(_deathSubText, true);

            var townBtn = CreateThemedButton(_deathModal.transform, "RESURRECT AT TOWN", 0.24f, 0.36f, 0.485f, 0.47f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 12);
            townBtn.onClick.AddListener(() => _world?.RespawnAtTown());

            _reviveHereBtn = CreateThemedButton(_deathModal.transform, "RESURRECT HERE", 0.515f, 0.36f, 0.76f, 0.47f,
                SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _reviveHereText, 12);
            _reviveHereBtn.onClick.AddListener(() => _world?.AcceptReviveOffer());

            _deathModal.SetActive(false);
        }

        private void UpdateDeathModalState()
        {
            if (_deathModal == null || _world == null) return;
            bool show = _world.SelfDead && (_hudPanel != null && _hudPanel.activeSelf);
            _deathModal.SetActive(show);
            if (show) UpdateDeathOfferLabel();
        }

        private void UpdateDeathOfferLabel()
        {
            if (_reviveHereBtn == null || _reviveHereText == null || _world == null) return;
            bool hasOffer = _world.PendingReviveOffer != null;
            _reviveHereBtn.interactable = hasOffer;
            _reviveHereText.text = hasOffer ? "RESURRECT HERE (FULL HP)" : "RESURRECT HERE (WAIT...)";
            if (_deathSubText != null)
                _deathSubText.text = hasOffer
                    ? $"In-place resurrection ready ({_world.PendingReviveOffer.hp:N0} HP / {_world.PendingReviveOffer.mp:N0} MP)."
                    : "Waiting for in-place resurrection offer, or return to town.";
        }

        #endregion

        #region 7. Reusable Authentic vSRO Item Details Tooltip Popup (Run #31)

        private void BuildItemTooltipModal()
        {
            _itemTooltipModal = CreateNormBox("ItemTooltipModal", _modalCanvasRoot, 0.31f, 0.14f, 0.69f, 0.86f, Color.white);
            _tipBgImg = _itemTooltipModal.GetComponent<Image>();
            _tipBgImg.sprite = SilkroadTheme.TooltipBgSprite != null ? SilkroadTheme.TooltipBgSprite : SilkroadTheme.OrnatePanelSprite;
            _tipBgImg.type = Image.Type.Sliced;
            _tipBgImg.raycastTarget = true;

            var hdr = CreateOrnateHeader(_itemTooltipModal.transform, "ITEM DETAILS", 0.03f, 0.90f, 0.97f, 0.975f);
            AttachWindowDrag(hdr, _itemTooltipModal);
            CreateThemedButton(_itemTooltipModal.transform, "X", 0.86f, 0.906f, 0.962f, 0.968f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 10)
                .onClick.AddListener(() => _itemTooltipModal.SetActive(false));

            var iconFrame = CreateOrnateSlot("TipIcoBox", _itemTooltipModal.transform, 0.045f, 0.725f, 0.245f, 0.875f, true);
            _tipIconImg = CreateNormBox("Ico", iconFrame.transform, 0.08f, 0.08f, 0.92f, 0.92f, Color.clear).GetComponent<Image>();
            _tipIconImg.preserveAspect = true;

            _tipNameText = CreateNormText(_itemTooltipModal.transform, "Item Name", 0.27f, 0.785f, 0.955f, 0.878f,
                14, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 10, 17);
            _tipNameText.supportRichText = true;
            _tipNameText.horizontalOverflow = HorizontalWrapMode.Wrap;
            SilkroadTheme.ApplyHudTextStyle(_tipNameText, true);

            _tipMetaText = CreateNormText(_itemTooltipModal.transform, "Degree • Req. Level", 0.27f, 0.725f, 0.955f, 0.785f,
                10, SilkroadTheme.MutedText, TextAnchor.MiddleLeft, FontStyle.Normal, 8, 12);
            _tipMetaText.supportRichText = true;

            var statsCard = CreateOrnateSlot("TipStatsBox", _itemTooltipModal.transform, 0.045f, 0.165f, 0.955f, 0.705f, false);
            _tipStatsText = CreateNormText(statsCard.transform, string.Empty, 0.05f, 0.04f, 0.95f, 0.96f,
                12, SilkroadTheme.IvoryText, TextAnchor.UpperLeft, FontStyle.Normal, 9, 14);
            _tipStatsText.supportRichText = true;
            _tipStatsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _tipStatsText.verticalOverflow = VerticalWrapMode.Truncate;
            SilkroadTheme.ApplyHudTextStyle(_tipStatsText, false);

            _tipPriBtn = CreateThemedButton(_itemTooltipModal.transform, "EQUIP", 0.05f, 0.035f, 0.485f, 0.135f,
                SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _tipPriBtnText, 12);
            _tipPriBtn.onClick.AddListener(() =>
            {
                var cb = _tipPriAction;
                _itemTooltipModal.SetActive(false);
                cb?.Invoke();
            });

            _tipSecBtn = CreateThemedButton(_itemTooltipModal.transform, "CLOSE", 0.515f, 0.035f, 0.95f, 0.135f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _tipSecBtnText, 12);
            _tipSecBtn.onClick.AddListener(() =>
            {
                var cb = _tipSecAction;
                _itemTooltipModal.SetActive(false);
                cb?.Invoke();
            });

            _itemTooltipModal.SetActive(false);
        }

        private void ShowItemTooltip(InvItemDto inst, string itemId, string contextLabel = null,
            string primaryBtn = null, Action onPrimary = null, string secBtn = null, Action onSec = null,
            long priceGold = -1, long priceSilk = -1)
        {
            if (_itemTooltipModal == null) return;
            string id = !string.IsNullOrEmpty(inst?.itemId) ? inst.itemId : itemId;
            if (string.IsNullOrEmpty(id)) return;

            _ = GameCatalogs.EnsureItemTooltipCatalogLoadedAsync(_cache);
            if (_tipBgImg != null && SilkroadTheme.TooltipBgSprite != null)
            {
                _tipBgImg.sprite = SilkroadTheme.TooltipBgSprite;
                _tipBgImg.type = Image.Type.Sliced;
            }

            GameCatalogs.TryGetItemTooltip(id, out var entry);
            int plus = inst != null ? inst.plus : 0;
            string dispName = entry != null && !string.IsNullOrEmpty(entry.n) ? entry.n : GameCatalogs.GetItemDisplayName(id);
            string rar = entry != null && !string.IsNullOrEmpty(entry.rar) ? entry.rar : "Normal";
            bool isRare = !string.Equals(rar, "Normal", StringComparison.OrdinalIgnoreCase);
            string nameHex = string.Equals(rar, "Seal of Sun", StringComparison.OrdinalIgnoreCase) ? "#FFE066"
                : string.Equals(rar, "Seal of Moon", StringComparison.OrdinalIgnoreCase) ? "#FFD27F"
                : isRare ? "#F5D67A"
                : "#F5F2E6";
            string plusTag = plus > 0 ? $"  <color=#FFD966>(+{plus})</color>" : string.Empty;

            if (_tipNameText != null) _tipNameText.text = $"<color={nameHex}>{dispName}</color>{plusTag}";
            if (_tipIconImg != null)
            {
                _tipIconImg.sprite = null; _tipIconImg.color = Color.clear;
                ApplyIconAsync(_tipIconImg, GameCatalogs.ResolveItemIconPath(id, _world != null ? _world.SelfGender : "male"), null);
            }

            string meta = isRare ? $"<color=#FFD966>{rar}</color>" : "Normal";
            if (entry != null)
            {
                if (entry.d > 0) meta += $"  •  Degree {entry.d}";
                if (entry.lvl > 0) meta += $"  •  Req. Lv.{entry.lvl}";
                if (!string.IsNullOrEmpty(entry.r)) meta += $"  •  {entry.r}";
            }
            if (!string.IsNullOrEmpty(contextLabel)) meta += $"\n<color=#b6c2d2>{contextLabel}</color>";
            if (_tipMetaText != null) _tipMetaText.text = meta;

            var sb = new System.Text.StringBuilder();
            if (entry != null)
            {
                if (entry.paMax > 0)
                {
                    int pa0 = Mathf.RoundToInt(entry.paMin + plus * entry.ppPa);
                    int pa1 = Mathf.RoundToInt(entry.paMax + plus * entry.ppPa);
                    sb.AppendLine($"Phy. Atk. Pwr.   <color=#f5d67a>{pa0} ~ {pa1}</color>");
                }
                if (entry.maMax > 0)
                {
                    int ma0 = Mathf.RoundToInt(entry.maMin + plus * entry.ppMa);
                    int ma1 = Mathf.RoundToInt(entry.maMax + plus * entry.ppMa);
                    sb.AppendLine($"Mag. Atk. Pwr.   <color=#f5d67a>{ma0} ~ {ma1}</color>");
                }
                if (entry.ar > 0) sb.AppendLine($"Attack Rating   {entry.ar}");
                if (entry.cr > 0) sb.AppendLine($"Critical   {entry.cr}");
                if (entry.pd > 0f) sb.AppendLine($"Phy. Def. Pwr.   <color=#f5d67a>{entry.pd + plus * entry.ppPd:0.0}</color>");
                if (entry.md > 0f) sb.AppendLine($"Mag. Def. Pwr.   <color=#f5d67a>{entry.md + plus * entry.ppMd:0.0}</color>");
                if (entry.blk > 0) sb.AppendLine($"Block Ratio   {entry.blk}");
                if (entry.pr > 0) sb.AppendLine($"Parry Ratio   {entry.pr}");
                if (entry.paAbs > 0f) sb.AppendLine($"Phy. Absorb   {entry.paAbs + plus * entry.ppAbs:0.0}%");
                if (entry.maAbs > 0f) sb.AppendLine($"Mag. Absorb   {entry.maAbs + plus * entry.ppAbs:0.0}%");
                int maxDur = (inst != null && inst.maxDur > 0) ? inst.maxDur : entry.dur;
                int curDur = (inst != null && inst.dur > 0) ? inst.dur : maxDur;
                if (maxDur > 0) sb.AppendLine($"Durability   {curDur} / {maxDur}");
                if (!string.IsNullOrEmpty(entry.desc))
                    sb.AppendLine($"\n<color=#e8e0c8>{entry.desc}</color>");
            }
            else
            {
                sb.AppendLine($"Item: {dispName}");
                if (plus > 0) sb.AppendLine($"Enhancement: +{plus}");
            }

            if (inst != null && inst.qty > 1)
                sb.AppendLine($"Quantity   x{inst.qty}");

            if (inst?.blues != null && inst.blues.Length > 0)
            {
                sb.AppendLine();
                for (int i = 0; i < inst.blues.Length; i++)
                {
                    var b = inst.blues[i];
                    if (b == null) continue;
                    sb.AppendLine($"<color=#6EC6FF>{GameCatalogs.FormatBlueOpt(b.id, b.value)}</color>");
                }
            }

            if (priceSilk >= 0)
                sb.AppendLine($"\n<color=#f5d67a>Price: {priceSilk:N0} Silk</color>");
            else if (priceGold >= 0)
                sb.AppendLine($"\n<color=#f5d67a>Price: {priceGold:N0} Gold</color>");
            else if (entry != null && entry.sell > 0)
                sb.AppendLine($"\n<color=#c8b88a>Sell Value: {entry.sell:N0} Gold</color>");

            if (_tipStatsText != null) _tipStatsText.text = sb.ToString().TrimEnd();

            _tipPriAction = onPrimary;
            _tipSecAction = onSec;

            bool hasPri = !string.IsNullOrEmpty(primaryBtn) && onPrimary != null;
            if (_tipPriBtn != null)
            {
                _tipPriBtn.gameObject.SetActive(hasPri);
                if (hasPri && _tipPriBtnText != null) _tipPriBtnText.text = primaryBtn;
            }
            if (_tipSecBtn != null)
            {
                bool hasSec = !string.IsNullOrEmpty(secBtn) && onSec != null;
                if (_tipSecBtnText != null) _tipSecBtnText.text = hasSec ? secBtn : "CLOSE";
                SetAnchors(_tipSecBtn.GetComponent<RectTransform>(), hasPri ? 0.515f : 0.28f, 0.035f, hasPri ? 0.95f : 0.72f, 0.135f);
            }

            _itemTooltipModal.SetActive(true);
            _itemTooltipModal.transform.SetAsLastSibling();
        }

        #endregion
    }
}
