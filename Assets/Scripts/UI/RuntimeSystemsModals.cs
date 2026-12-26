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
        // --- Authentic Parchment JOB SRO Alchemy (++) + Right 8x5 BAG Grid (Run #38) ---
        private GameObject _alchemyModal;
        private string _alcmMode = "reinforce"; // "reinforce" | "attribute"
        private Text _alcmParchmentText;
        private string _alcmTargetContainer = "equip";
        private int _alcmTargetSlot = 0; // default weapon
        private int _alcmElixirSlot = -1;
        private int _alcmPowderSlot = -1;
        private int _alcmSteadySlot = -1;
        private int _alcmImmortalSlot = -1;
        private Image _alcmTargetIcon;
        private Text _alcmTargetPlusText;
        private Image _alcmElixirIcon;
        private Text _alcmElixirQtyText;
        private Image _alcmPowderIcon;
        private Text _alcmPowderQtyText;
        private Image _alcmSteadyIcon;
        private Text _alcmSteadyQtyText;
        private Image _alcmImmortalIcon;
        private Text _alcmImmortalQtyText;
        private Text _alcmResultText;
        private Image _alcmResultFxImg;
        private Image _alcmRightBgImg;
        private Image _alcmParchmentImg;
        private RectTransform _alcmBagGridArea;
        private readonly List<GameObject> _alcmBagDynamic = new List<GameObject>();
        private float _alcmResultFxTimer;
        private GameObject _alcmProgRoot;
        private Image _alcmProgFill;
        private bool _alcmFusing;
        private float _alcmFuseTimer;
        private const float AlcmFuseDuration = 0.85f;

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

        // --- Reusable Translucent Navy-Glass Item Tooltip (Run #38 JOB SRO Mobile) ---
        private GameObject _itemTooltipModal;
        private Image _tipBgImg;
        private RectTransform _tipHeaderRt;
        private RectTransform _tipCloseRt;
        private RectTransform _tipIconBoxRt;
        private RectTransform _tipNameRt;
        private RectTransform _tipMetaRt;
        private RectTransform _tipStatsBoxRt;
        private Image _tipIconImg;
        private Text _tipNameText;
        private Text _tipMetaText;
        private Text _tipStatsText;
        private Button _tipPriBtn;
        private Text _tipPriBtnText;
        private Button _tipAlcmBtn;
        private Button _tipSecBtn;
        private Text _tipSecBtnText;
        private Action _tipPriAction;
        private Action _tipAlcmAction;
        private Action _tipSecAction;
        private float _tipBtnHFrac = 0.14f;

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
            // Modular InventoryActionHook: plug Alchemy quick-drop into Inventory without coupling!
            RegisterInventoryActionHook("alchemy", (slot, item) =>
            {
                if (_alchemyModal != null && _alchemyModal.activeSelf)
                    return TryAssignBagItemToAlchemy(slot, item);
                return false;
            });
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
            // Animated golden "Reinforcing..." progress bar before sending packet
            if (_alcmFusing)
            {
                _alcmFuseTimer += Time.unscaledDeltaTime;
                float pct = Mathf.Clamp01(_alcmFuseTimer / AlcmFuseDuration);
                if (_alcmProgFill != null) SetBarFill(_alcmProgFill, pct);
                if (_alcmFuseTimer >= AlcmFuseDuration)
                {
                    _alcmFusing = false;
                    if (_alcmProgRoot != null) _alcmProgRoot.SetActive(false);
                    DispatchAlchemyFuse();
                }
            }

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

        #region 1. Authentic Parchment JOB SRO Alchemy (++) + Right 8x5 BAG Grid (Run #38)

        private void BuildAlchemyModal()
        {
            _alchemyModal = CreateNormBox("AlchemyModal", _modalCanvasRoot, 0.11f, 0.17f, 0.89f, 0.83f, Color.white);
            var frameImg = _alchemyModal.GetComponent<Image>();
            frameImg.sprite = SilkroadTheme.BlackSilverFrameSprite ?? SilkroadTheme.OrnatePanelSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.raycastTarget = true;

            var hdrBox = CreateNormBox("AlcmHdr", _alchemyModal.transform, 0.008f, 0.905f, 0.992f, 0.986f, new Color(0.06f, 0.08f, 0.12f, 0.94f));
            var hdr = CreateNormText(hdrBox.transform, "ALCHEMY", 0.025f, 0.05f, 0.60f, 0.95f, 14, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, 10, 16);
            AttachWindowDrag(hdr, _alchemyModal);
            CreateThemedButton(_alchemyModal.transform, "X", 0.935f, 0.914f, 0.986f, 0.978f, SilkroadTheme.RedButtonSprite, Color.white, out _, 10)
                .onClick.AddListener(() => { _alcmFusing = false; if (_alcmProgRoot != null) _alcmProgRoot.SetActive(false); _alchemyModal.SetActive(false); });

            // LEFT HALF: Authentic Media.pk2/interface/alchemy/ Joymax frame
            var leftBox = CreateNormBox("AlcmLeftPlate", _alchemyModal.transform, 0.018f, 0.032f, 0.488f, 0.890f, Color.white);
            _alcmRightBgImg = leftBox.GetComponent<Image>();
            _alcmRightBgImg.sprite = SilkroadTheme.AlcmWindowV38Sprite ?? SilkroadTheme.AlchemyPlateSprite ?? SilkroadTheme.AlchemyBgSprite;
            _alcmRightBgImg.preserveAspect = false;
            _alcmRightBgImg.raycastTarget = false;

            // Cream parchment header: "Item +7 -> +8 / Lucky Powder in use." (Run #40 Bug 2c: Simple type + cream fallback + bold dark ink always on top!)
            var parch = CreateNormBox("AlcmParchment", leftBox.transform, 0.04f, 0.72f, 0.96f, 0.94f,
                SilkroadTheme.ParchmentHeaderSprite != null ? Color.white : new Color(0.86f, 0.78f, 0.60f, 0.96f));
            _alcmParchmentImg = parch.GetComponent<Image>();
            _alcmParchmentImg.sprite = SilkroadTheme.ParchmentHeaderSprite;
            _alcmParchmentImg.type = Image.Type.Simple;
            _alcmParchmentImg.preserveAspect = false;
            _alcmParchmentImg.raycastTarget = false;
            _alcmParchmentText = CreateNormText(parch.transform, "Tap or drag gear from BAG\nto begin reinforcement.", 0.06f, 0.08f, 0.94f, 0.92f,
                12, new Color(0.118f, 0.063f, 0.016f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold, 9, 13);
            _alcmParchmentText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _alcmParchmentText.verticalOverflow = VerticalWrapMode.Truncate;
            _alcmParchmentText.resizeTextForBestFit = false;
            _alcmParchmentText.raycastTarget = false;
            parch.transform.SetAsLastSibling();
            _alcmParchmentText.transform.SetAsLastSibling();

            // Success/Fail FX flash centered behind sockets
            var fxGo = CreateNormBox("AlcmFx", leftBox.transform, 0.14f, 0.22f, 0.86f, 0.82f, Color.clear);
            _alcmResultFxImg = fxGo.GetComponent<Image>();
            _alcmResultFxImg.preserveAspect = true;
            _alcmResultFxImg.raycastTarget = false;
            fxGo.SetActive(false);

            // Bottom-left ornate circular Alchemy wheel slot (target gear + "+7" badge!)
            var wheelZone = CreateNormBox("AlcmWheelZone", leftBox.transform, 0.05f, 0.24f, 0.34f, 0.67f, Color.clear);
            var wheelGo = CreateNormBox("AlcmWheel", wheelZone.transform, 0f, 0f, 1f, 1f, Color.white);
            wheelGo.GetComponent<Image>().sprite = SilkroadTheme.CircleDiscSprite ?? SilkroadTheme.OrnateCirclePlateSprite;
            wheelGo.GetComponent<Image>().raycastTarget = true;
            var wAsp = wheelGo.AddComponent<AspectRatioFitter>(); wAsp.aspectMode = AspectRatioFitter.AspectMode.FitInParent; wAsp.aspectRatio = 1f;
            wheelGo.AddComponent<Button>().onClick.AddListener(() =>
            {
                var ti = _alcmTargetSlot >= 0 ? _world?.GetItemInContainer(_alcmTargetContainer, _alcmTargetSlot) : null;
                if (ti != null && !string.IsNullOrEmpty(ti.itemId))
                    ShowItemTooltip(ti, ti.itemId, "Alchemy Target", "REMOVE", () => { _alcmTargetSlot = -1; RefreshAlchemyModal(); });
                else ShowToast("Tap or drag a gear item from BAG");
            });
            var wheelDrop = wheelGo.AddComponent<TouchDropTarget>();
            wheelDrop.HighlightCircle = true;
            wheelDrop.AcceptKinds = new[] { "alcm_bag", "bag_item" };
            wheelDrop.OnDropPayload = payload =>
            {
                if (payload == null) return;
                if (payload.Container == "equip" && payload.IntIndex >= 0)
                {
                    _alcmTargetContainer = "equip"; _alcmTargetSlot = payload.IntIndex;
                    ShowToast($"Target: {GameCatalogs.GetItemDisplayName(payload.StringId)}");
                    RefreshAlchemyModal();
                }
                else if (payload.Item != null && payload.IntIndex >= 0)
                {
                    TryAssignBagItemToAlchemy(payload.IntIndex, payload.Item);
                }
            };
            // Fit slotted item icon crisply inside the circular wheel frame (Run #39 Bug 8)
            _alcmTargetIcon = CreateNormBox("Ico", wheelGo.transform, 0.19f, 0.19f, 0.81f, 0.81f, Color.clear).GetComponent<Image>();
            _alcmTargetIcon.preserveAspect = true;
            _alcmTargetIcon.raycastTarget = false;
            var wRim = CreateNormBox("Rim", wheelGo.transform, 0f, 0f, 1f, 1f, Color.white).GetComponent<Image>();
            wRim.sprite = SilkroadTheme.CircleRingGoldSprite ?? SilkroadTheme.ThinRingSprite;
            wRim.raycastTarget = false;
            _alcmTargetPlusText = CreateNormText(wheelGo.transform, string.Empty, 0.42f, 0.62f, 0.94f, 0.94f, 10, SilkroadTheme.GoldBright, TextAnchor.UpperRight, FontStyle.Bold, 7, 12);
            _alcmTargetPlusText.raycastTarget = false;
            SilkroadTheme.ApplyHudTextStyle(_alcmTargetPlusText, true);

            // Bottom-right 4 square stone material sockets side-by-side: Elixir | Lucky Powder | Steady | Immortal
            (_alcmElixirIcon, _alcmElixirQtyText) = BuildAlcmMatSocket(leftBox.transform, "ELIXIR", 0.37f, 0.38f, 0.515f, 0.58f, () => { _alcmElixirSlot = -1; RefreshAlchemyModal(); });
            (_alcmPowderIcon, _alcmPowderQtyText) = BuildAlcmMatSocket(leftBox.transform, "POWDER", 0.525f, 0.38f, 0.670f, 0.58f, () => { _alcmPowderSlot = -1; RefreshAlchemyModal(); });
            (_alcmSteadyIcon, _alcmSteadyQtyText) = BuildAlcmMatSocket(leftBox.transform, "STEADY", 0.680f, 0.38f, 0.825f, 0.58f, () => { _alcmSteadySlot = -1; RefreshAlchemyModal(); });
            (_alcmImmortalIcon, _alcmImmortalQtyText) = BuildAlcmMatSocket(leftBox.transform, "IMMORT.", 0.835f, 0.38f, 0.980f, 0.58f, () => { _alcmImmortalSlot = -1; RefreshAlchemyModal(); });

            // Animated golden "Reinforcing..." progress bar + Result banner
            _alcmProgRoot = CreateNormBox("AlcmProg", leftBox.transform, 0.08f, 0.21f, 0.92f, 0.295f, Color.white);
            _alcmProgRoot.GetComponent<Image>().sprite = SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.OrnateSlotSprite;
            _alcmProgRoot.GetComponent<Image>().type = Image.Type.Sliced;
            (_alcmProgFill, _) = CreateNormBar(_alcmProgRoot.transform, SilkroadTheme.GoldMain, "Reinforcing...", 0.03f, 0.14f, 0.97f, 0.86f);
            SetBarFill(_alcmProgFill, 0f);
            _alcmProgRoot.SetActive(false);

            _alcmResultText = CreateNormText(leftBox.transform, string.Empty, 0.05f, 0.21f, 0.95f, 0.32f,
                11, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 8, 14);
            SilkroadTheme.ApplyHudTextStyle(_alcmResultText, true);

            // Bottom Fuse & Clear buttons
            CreateThemedButton(leftBox.transform, "Fuse", 0.26f, 0.045f, 0.64f, 0.175f,
                SilkroadTheme.BtnGoldSlimSprite ?? SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 13)
                .onClick.AddListener(OnAlchemyFuseClicked);
            CreateThemedButton(leftBox.transform, "Clear", 0.67f, 0.045f, 0.91f, 0.175f,
                SilkroadTheme.DarkButtonSprite, SilkroadTheme.IvoryText, out _, 10)
                .onClick.AddListener(() =>
                {
                    _alcmFusing = false;
                    if (_alcmProgRoot != null) _alcmProgRoot.SetActive(false);
                    _alcmElixirSlot = -1; _alcmPowderSlot = -1; _alcmSteadySlot = -1; _alcmImmortalSlot = -1;
                    _alcmResultText.text = string.Empty;
                    RefreshAlchemyModal();
                });

            // RIGHT HALF: "BAG" — clean 8x5 square icon grid of gear, elixirs, stones & powders!
            var rightHdr = CreateNormText(_alchemyModal.transform, "BAG", 0.515f, 0.835f, 0.96f, 0.890f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 13);
            SilkroadTheme.ApplyHudTextStyle(rightHdr, true);
            var bagBox = CreateNormBox("AlcmBagGrid", _alchemyModal.transform, 0.505f, 0.035f, 0.980f, 0.832f, new Color(0.02f, 0.03f, 0.05f, 0.72f));
            _alcmBagGridArea = bagBox.GetComponent<RectTransform>();

            _alchemyModal.SetActive(false);
        }

        private (Image icon, Text badge) BuildAlcmMatSocket(Transform parent, string title, float x0, float y0, float x1, float y1, Action onTap)
        {
            var sock = CreateNormBox($"MSock_{title}", parent, x0, y0, x1, y1, Color.white);
            var bg = sock.GetComponent<Image>();
            bg.sprite = SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.AlcmSlotOpenSprite ?? SilkroadTheme.OrnateSlotSprite;
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = true;
            sock.AddComponent<Button>().onClick.AddListener(() => onTap?.Invoke());
            var sDrop = sock.AddComponent<TouchDropTarget>();
            sDrop.AcceptKinds = new[] { "alcm_bag", "bag_item" };
            string sockTitle = title;
            sDrop.OnDropPayload = payload =>
            {
                if (payload == null || payload.Item == null || payload.IntIndex < 0) return;
                if (payload.Container == "equip") return;
                string disp = GameCatalogs.GetItemDisplayName(payload.Item.itemId);
                if (sockTitle == "ELIXIR") { _alcmMode = GameCatalogs.IsStoneItem(payload.Item.itemId) ? "attribute" : "reinforce"; _alcmElixirSlot = payload.IntIndex; ShowToast($"Placed {disp} in Elixir slot"); RefreshAlchemyModal(); }
                else if (sockTitle == "POWDER") { _alcmPowderSlot = payload.IntIndex; ShowToast($"Placed {disp} in Lucky Powder slot"); RefreshAlchemyModal(); }
                else if (sockTitle == "STEADY") { _alcmSteadySlot = payload.IntIndex; ShowToast($"Placed {disp} in Steady slot"); RefreshAlchemyModal(); }
                else if (sockTitle == "IMMORT.") { _alcmImmortalSlot = payload.IntIndex; ShowToast($"Placed {disp} in Immortal slot"); RefreshAlchemyModal(); }
                else TryAssignBagItemToAlchemy(payload.IntIndex, payload.Item);
            };

            var ico = CreateNormBox("Ico", sock.transform, 0.12f, 0.18f, 0.88f, 0.90f, Color.clear).GetComponent<Image>();
            ico.preserveAspect = true; ico.raycastTarget = false;
            var badge = CreateNormText(sock.transform, string.Empty, 0.35f, 0.62f, 0.96f, 0.96f, 8, SilkroadTheme.GoldBright, TextAnchor.UpperRight, FontStyle.Bold, 6, 10);
            SilkroadTheme.ApplyHudTextStyle(badge, true);
            var lbl = CreateNormText(parent, title, x0 - 0.005f, y0 - 0.068f, x1 + 0.005f, y0, 6, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 5, 8);
            SilkroadTheme.ApplyHudTextStyle(lbl, true);
            return (ico, badge);
        }

        private bool TryAssignBagItemToAlchemy(int bagSlot, InvItemDto item)
        {
            if (item == null || string.IsNullOrEmpty(item.itemId)) return false;
            string disp = GameCatalogs.GetItemDisplayName(item.itemId);
            string low = item.itemId.ToLowerInvariant();
            if (low.Contains("steady"))
            {
                _alcmSteadySlot = bagSlot;
                ShowToast($"Placed {disp} in Steady slot");
                RefreshAlchemyModal();
                return true;
            }
            if (low.Contains("immortal"))
            {
                _alcmImmortalSlot = bagSlot;
                ShowToast($"Placed {disp} in Immortal slot");
                RefreshAlchemyModal();
                return true;
            }
            if (GameCatalogs.IsPowderItem(item.itemId))
            {
                _alcmMode = "reinforce";
                _alcmPowderSlot = bagSlot;
                ShowToast($"Placed {disp} in Lucky Powder slot");
                RefreshAlchemyModal();
                return true;
            }
            if (GameCatalogs.IsStoneItem(item.itemId))
            {
                _alcmMode = "attribute";
                _alcmElixirSlot = bagSlot;
                ShowToast($"Placed {disp} in Attribute slot");
                RefreshAlchemyModal();
                return true;
            }
            if (GameCatalogs.IsElixirItem(item.itemId))
            {
                _alcmMode = "reinforce";
                _alcmElixirSlot = bagSlot;
                ShowToast($"Placed {disp} in Elixir slot");
                RefreshAlchemyModal();
                return true;
            }
            if (GameCatalogs.IsEnhanceableEquipment(item.itemId))
            {
                _alcmTargetContainer = "bag";
                _alcmTargetSlot = bagSlot;
                ShowToast($"Placed {disp} as Alchemy target");
                RefreshAlchemyModal();
                return true;
            }
            return false;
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
            else
            {
                _alcmFusing = false;
                if (_alcmProgRoot != null) _alcmProgRoot.SetActive(false);
            }
        }

        private void OpenAlchemyWithItem(string container, int slot, InvItemDto item)
        {
            if (_alchemyModal == null) return;
            CloseOtherModals(_alchemyModal);
            _alchemyModal.SetActive(true);
            _alchemyModal.transform.SetAsLastSibling();
            if (container == "equip") { _alcmTargetContainer = "equip"; _alcmTargetSlot = slot; }
            else if (!TryAssignBagItemToAlchemy(slot, item)) { _alcmTargetContainer = container; _alcmTargetSlot = slot; }
            AutoSelectAlchemyDefaults();
            RefreshAlchemyModal();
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
                        if (bag[i] != null && (GameCatalogs.IsElixirItem(bag[i].itemId) || GameCatalogs.IsStoneItem(bag[i].itemId)))
                        { _alcmElixirSlot = i; break; }
                }
                if (_alcmPowderSlot < 0)
                {
                    for (int i = 0; i < bag.Length; i++)
                        if (bag[i] != null && GameCatalogs.IsPowderItem(bag[i].itemId))
                        { _alcmPowderSlot = i; break; }
                }
            }
        }

        private void RefreshAlchemyModal()
        {
            if (_world == null || _alchemyModal == null) return;

            // Update target circular wheel slot + cream parchment header
            var tItem = _alcmTargetSlot >= 0 ? _world.GetItemInContainer(_alcmTargetContainer, _alcmTargetSlot) : null;
            if (tItem != null && !string.IsNullOrEmpty(tItem.itemId))
            {
                _alcmTargetIcon.color = Color.white;
                ApplyIconAsync(_alcmTargetIcon, GameCatalogs.ResolveItemIconPath(tItem.itemId, _world.SelfGender), null);
                _alcmTargetPlusText.text = tItem.plus > 0 ? $"+{tItem.plus}" : string.Empty;
            }
            else
            {
                _alcmTargetIcon.sprite = null; _alcmTargetIcon.color = Color.clear;
                _alcmTargetPlusText.text = string.Empty;
            }

            // Update 4 stone material sockets
            UpdateAlcmMatSocket(_alcmElixirIcon, _alcmElixirQtyText, ref _alcmElixirSlot);
            UpdateAlcmMatSocket(_alcmPowderIcon, _alcmPowderQtyText, ref _alcmPowderSlot);
            UpdateAlcmMatSocket(_alcmSteadyIcon, _alcmSteadyQtyText, ref _alcmSteadySlot);
            UpdateAlcmMatSocket(_alcmImmortalIcon, _alcmImmortalQtyText, ref _alcmImmortalSlot);

            if (_alcmParchmentImg != null)
            {
                if (SilkroadTheme.ParchmentHeaderSprite != null)
                {
                    _alcmParchmentImg.sprite = SilkroadTheme.ParchmentHeaderSprite;
                    _alcmParchmentImg.type = Image.Type.Simple;
                    _alcmParchmentImg.color = Color.white;
                }
                else
                {
                    _alcmParchmentImg.sprite = null;
                    _alcmParchmentImg.color = new Color(0.86f, 0.78f, 0.60f, 0.96f);
                }
            }
            if (_alcmParchmentText != null)
            {
                if (tItem != null && !string.IsNullOrEmpty(tItem.itemId))
                {
                    string tName = GameCatalogs.GetItemDisplayName(tItem.itemId);
                    string line2 = _alcmPowderSlot >= 0 ? "Lucky Powder in use." : (_alcmMode == "attribute" ? "Attribute Stone ready." : "Optional: Add Lucky Powder.");
                    _alcmParchmentText.text = $"{tName}  +{tItem.plus} → +{tItem.plus + 1}\n{line2}";
                }
                else
                {
                    _alcmParchmentText.text = "Tap or drag gear from BAG\nto begin reinforcement.";
                }
                _alcmParchmentText.color = new Color(0.118f, 0.063f, 0.016f, 1f);
                _alcmParchmentText.transform.parent.SetAsLastSibling();
                _alcmParchmentText.transform.SetAsLastSibling();
            }

            // Rebuild right-side 8x5 (40-slot) BAG grid
            foreach (var g in _alcmBagDynamic) Destroy(g);
            _alcmBagDynamic.Clear();
            if (_alcmBagGridArea == null) return;

            var items = new List<(string cont, int slot, InvItemDto it)>();
            for (int e = 0; e < 15; e++)
            {
                var eq = _world.GetEquipSlotItem(e);
                if (eq != null && !string.IsNullOrEmpty(eq.itemId) && GameCatalogs.IsEnhanceableEquipment(eq.itemId))
                    items.Add(("equip", e, eq));
            }
            var bag = _world.InventoryBag;
            if (bag != null)
            {
                for (int i = 0; i < bag.Length; i++)
                {
                    var it = bag[i];
                    if (it != null && !string.IsNullOrEmpty(it.itemId))
                        items.Add(("bag", i, it));
                }
            }

            const int cols = 8, rows = 5;
            for (int idx = 0; idx < cols * rows; idx++)
            {
                int col = idx % cols, row = idx / cols;
                float x0 = 0.015f + col * 0.1225f;
                float y1 = 0.985f - row * 0.194f;
                bool has = idx < items.Count;
                var cell = CreateNormBox($"ABag_{idx}", _alcmBagGridArea, x0, y1 - 0.180f, x0 + 0.114f, y1, Color.white);
                var cImg = cell.GetComponent<Image>();
                cImg.sprite = SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.OrnateSlotSprite;
                cImg.type = Image.Type.Sliced;
                cImg.raycastTarget = has;
                if (has)
                {
                    var entry = items[idx];
                    var ico = CreateNormBox("Ico", cell.transform, 0.10f, 0.12f, 0.90f, 0.90f, Color.clear).GetComponent<Image>();
                    ico.preserveAspect = true; ico.raycastTarget = false;
                    ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(entry.it.itemId, _world.SelfGender), null);
                    var aSrc = cell.AddComponent<TouchDragSource>();
                    aSrc.ResolveIcon = () => ico != null ? ico.sprite : null;
                    aSrc.BuildPayload = () => new TouchDragPayload
                    {
                        Kind = "alcm_bag",
                        Container = entry.cont,
                        IntIndex = entry.slot,
                        StringId = entry.it.itemId,
                        DisplayName = GameCatalogs.GetItemDisplayName(entry.it.itemId),
                        Item = entry.it,
                        IconSprite = ico != null ? ico.sprite : null
                    };
                    aSrc.OnTap = () =>
                    {
                        if (entry.cont == "equip")
                        {
                            _alcmTargetContainer = "equip"; _alcmTargetSlot = entry.slot;
                            ShowToast($"Target: {GameCatalogs.GetItemDisplayName(entry.it.itemId)}");
                            RefreshAlchemyModal();
                        }
                        else TryAssignBagItemToAlchemy(entry.slot, entry.it);
                    };
                    if (entry.it.plus > 0)
                    {
                        var pt = CreateNormText(cell.transform, $"+{entry.it.plus}", 0.36f, 0.60f, 0.96f, 0.96f, 7, SilkroadTheme.GoldBright, TextAnchor.UpperRight, FontStyle.Bold, 5, 9);
                        pt.raycastTarget = false;
                        SilkroadTheme.ApplyHudTextStyle(pt, true);
                    }
                    if (entry.it.qty > 1)
                    {
                        var qt = CreateNormText(cell.transform, entry.it.qty.ToString(), 0.04f, 0.02f, 0.94f, 0.34f, 7, Color.white, TextAnchor.LowerRight, FontStyle.Bold, 5, 9);
                        qt.raycastTarget = false;
                        SilkroadTheme.ApplyHudTextStyle(qt, true);
                    }
                }
                _alcmBagDynamic.Add(cell);
            }
        }

        private void UpdateAlcmMatSocket(Image ico, Text qtyText, ref int bagSlot)
        {
            var it = bagSlot >= 0 ? _world?.GetItemInContainer("bag", bagSlot) : null;
            if (it != null && !string.IsNullOrEmpty(it.itemId))
            {
                ico.color = Color.white;
                ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(it.itemId, _world.SelfGender), null);
                qtyText.text = $"x{Mathf.Max(1, it.qty)}";
            }
            else
            {
                bagSlot = -1;
                ico.sprite = null; ico.color = Color.clear;
                qtyText.text = string.Empty;
            }
        }

        private void OnAlchemyFuseClicked()
        {
            if (_world == null || _alcmFusing) return;
            var t = _alcmTargetSlot >= 0 ? _world.GetItemInContainer(_alcmTargetContainer, _alcmTargetSlot) : null;
            var e = _alcmElixirSlot >= 0 ? _world.GetItemInContainer("bag", _alcmElixirSlot) : null;
            if (t == null || string.IsNullOrEmpty(t.itemId)) { _alcmResultText.text = "Tap a gear item in BAG first."; return; }
            if (e == null || string.IsNullOrEmpty(e.itemId))
            {
                _alcmResultText.text = _alcmMode == "attribute" ? "Tap an Attribute Stone in BAG first." : "Tap an Elixir in BAG first.";
                return;
            }
            _alcmFusing = true;
            _alcmFuseTimer = 0f;
            if (_alcmResultText != null) _alcmResultText.text = string.Empty;
            if (_alcmProgRoot != null)
            {
                _alcmProgRoot.SetActive(true);
                SetBarFill(_alcmProgFill, 0f);
            }
        }

        private void DispatchAlchemyFuse()
        {
            if (_world == null) return;
            var t = _alcmTargetSlot >= 0 ? _world.GetItemInContainer(_alcmTargetContainer, _alcmTargetSlot) : null;
            var e = _alcmElixirSlot >= 0 ? _world.GetItemInContainer("bag", _alcmElixirSlot) : null;
            if (t == null || string.IsNullOrEmpty(t.itemId) || e == null || string.IsNullOrEmpty(e.itemId)) return;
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

        #region 2. Storage / Warehouse 2-Side 4x8 Icon Grid Modal (Run #38B)

        private void BuildStorageModal()
        {
            _storageModal = CreateOrnatePanel("StorageModal", _modalCanvasRoot, 0.19f, 0.10f, 0.81f, 0.90f, true);
            var hdr = CreateOrnateHeader(_storageModal.transform, "STORAGE  /  WAREHOUSE", 0.015f, 0.91f, 0.985f, 0.982f);
            AttachWindowDrag(hdr, _storageModal);

            CreateThemedButton(_storageModal.transform, "X", 0.922f, 0.918f, 0.978f, 0.974f, SilkroadTheme.RedButtonSprite, Color.white, out _, 10)
                .onClick.AddListener(CloseStorageModal);

            // Left: 4x8 Inventory Bag Icon Grid (1-tap Deposit or Drag to Storage!)
            var left = CreateOrnateSlot("BagCol", _storageModal.transform, 0.02f, 0.12f, 0.49f, 0.895f, false);
            CreateNormText(left.transform, "BAG  (Tap or Drag →)", 0.04f, 0.925f, 0.96f, 0.985f, 10, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 12);
            _storageBagArea = CreateNormBox("BagGrid", left.transform, 0.03f, 0.085f, 0.97f, 0.918f, new Color(0.02f, 0.03f, 0.05f, 0.65f)).GetComponent<RectTransform>();
            CreateThemedButton(left.transform, "◀", 0.18f, 0.012f, 0.46f, 0.072f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => { if (_storageBagPage > 0) { _storageBagPage--; RefreshStorageModal(); } });
            CreateThemedButton(left.transform, "▶", 0.54f, 0.012f, 0.82f, 0.072f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => { _storageBagPage++; RefreshStorageModal(); });

            // Right: 4x8 Storage Icon Grid (1-tap Withdraw, Drag to Bag, or reorder inside Storage!)
            var right = CreateOrnateSlot("BankCol", _storageModal.transform, 0.51f, 0.12f, 0.98f, 0.895f, false);
            _storageCapText = CreateNormText(right.transform, "STORAGE  (0/36)", 0.04f, 0.925f, 0.96f, 0.985f, 10, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 12);
            _storageBankArea = CreateNormBox("BankGrid", right.transform, 0.03f, 0.085f, 0.97f, 0.918f, new Color(0.02f, 0.03f, 0.05f, 0.65f)).GetComponent<RectTransform>();
            CreateThemedButton(right.transform, "◀", 0.18f, 0.012f, 0.46f, 0.072f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => { if (_storageBankPage > 0) { _storageBankPage--; RefreshStorageModal(); } });
            CreateThemedButton(right.transform, "▶", 0.54f, 0.012f, 0.82f, 0.072f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => { _storageBankPage++; RefreshStorageModal(); });

            // Compact bottom Gold Transfer strip (+1M / -1M / ALL IN)
            var goldBar = CreateOrnateSlot("GoldBar", _storageModal.transform, 0.02f, 0.022f, 0.98f, 0.105f, false);
            _storageGoldText = CreateNormText(goldBar.transform, "Bag: 0g   |   Storage: 0g", 0.03f, 0.10f, 0.55f, 0.90f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 13);
            CreateThemedButton(goldBar.transform, "+1M", 0.57f, 0.14f, 0.695f, 0.86f, SilkroadTheme.BtnGoldSlimSprite ?? SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 10)
                .onClick.AddListener(() => _world?.BankDepositGold(1000000L));
            CreateThemedButton(goldBar.transform, "-1M", 0.708f, 0.14f, 0.833f, 0.86f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10)
                .onClick.AddListener(() => _world?.BankWithdrawGold(1000000L));
            CreateThemedButton(goldBar.transform, "ALL IN", 0.846f, 0.14f, 0.975f, 0.86f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.IvoryText, out _, 10)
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
            if (_world == null || _storageBagArea == null || _storageBankArea == null) return;
            foreach (var g in _storageDynamic) Destroy(g);
            _storageDynamic.Clear();

            _storageGoldText.text = $"Bag: {_world.GetDisplayGold():N0}g   |   Storage: {_world.BankGold:N0}g";
            _storageCapText.text = $"STORAGE  ({_world.BankSlots.Count}/{_world.BankCapacity})";

            const int cols = 4, rows = 8;
            const int perPage = cols * rows; // 32 slots per page!

            var bag = _world.InventoryBag;
            int bagTotal = bag != null ? Mathf.Max(32, bag.Length) : 32;
            int bagMaxPage = Mathf.Max(0, (bagTotal - 1) / perPage);
            _storageBagPage = Mathf.Clamp(_storageBagPage, 0, bagMaxPage);

            // LEFT 4x8 BAG GRID
            for (int cellIdx = 0; cellIdx < perPage; cellIdx++)
            {
                int slotIdx = _storageBagPage * perPage + cellIdx;
                int col = cellIdx % cols, row = cellIdx / cols;
                float x0 = 0.015f + col * 0.246f;
                float y1 = 0.990f - row * 0.123f;
                var item = (bag != null && slotIdx < bag.Length) ? bag[slotIdx] : null;
                bool has = item != null && !string.IsNullOrEmpty(item.itemId);

                var cell = CreateNormBox($"SB_{slotIdx}", _storageBagArea, x0, y1 - 0.114f, x0 + 0.232f, y1, Color.white);
                var cImg = cell.GetComponent<Image>();
                cImg.sprite = SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.OrnateSlotSprite;
                cImg.type = Image.Type.Sliced;
                cImg.raycastTarget = true;

                Image icoRef = null;
                if (has)
                {
                    icoRef = CreateNormBox("Ico", cell.transform, 0.10f, 0.10f, 0.90f, 0.90f, Color.clear).GetComponent<Image>();
                    icoRef.preserveAspect = true; icoRef.raycastTarget = false;
                    ApplyIconAsync(icoRef, GameCatalogs.ResolveItemIconPath(item.itemId, _world.SelfGender), null);
                    if (item.plus > 0)
                    {
                        var pt = CreateNormText(cell.transform, $"+{item.plus}", 0.36f, 0.62f, 0.96f, 0.96f, 8, SilkroadTheme.GoldBright, TextAnchor.UpperRight, FontStyle.Bold, 6, 10);
                        pt.raycastTarget = false;
                        SilkroadTheme.ApplyHudTextStyle(pt, true);
                    }
                    if (item.qty > 1)
                    {
                        var qt = CreateNormText(cell.transform, item.qty.ToString(), 0.04f, 0.02f, 0.94f, 0.34f, 8, Color.white, TextAnchor.LowerRight, FontStyle.Bold, 6, 10);
                        qt.raycastTarget = false;
                        SilkroadTheme.ApplyHudTextStyle(qt, true);
                    }
                }

                int capSlot = slotIdx;
                var capItem = item;
                var src = cell.AddComponent<TouchDragSource>();
                src.ResolveIcon = () => icoRef != null ? icoRef.sprite : null;
                src.BuildPayload = () => has ? new TouchDragPayload
                {
                    Kind = "bag_item",
                    Container = "bag",
                    IntIndex = capSlot,
                    StringId = capItem.itemId,
                    DisplayName = GameCatalogs.GetItemDisplayName(capItem.itemId),
                    Item = capItem,
                    IconSprite = icoRef != null ? icoRef.sprite : null
                } : null;
                src.OnTap = () =>
                {
                    if (!has) return;
                    ShowItemTooltip(capItem, capItem.itemId, $"Bag Slot {capSlot + 1}", "DEPOSIT", () => _world.BankDepositItem(capSlot, 999));
                };

                var drop = cell.AddComponent<TouchDropTarget>();
                drop.AcceptKinds = new[] { "bag_item", "bank_item" };
                drop.OnDropPayload = payload =>
                {
                    if (payload == null) return;
                    if (payload.Kind == "bank_item" && payload.IntIndex >= 0)
                        _world.BankWithdrawItem(payload.IntIndex, 999);
                    else if (payload.Kind == "bag_item" && payload.IntIndex >= 0 && payload.IntIndex != capSlot)
                        _world.MoveBagSlot(payload.IntIndex, capSlot);
                };
                _storageDynamic.Add(cell);
            }

            // Index BankSlots by exact slot number
            var bankBySlot = new Dictionary<int, InvItemDto>();
            for (int i = 0; i < _world.BankSlots.Count; i++)
            {
                var bs = _world.BankSlots[i];
                if (bs != null && bs.stack != null && !string.IsNullOrEmpty(bs.stack.itemId))
                    bankBySlot[bs.slot] = bs.stack;
            }
            int bankMaxPage = Mathf.Max(0, (Mathf.Max(32, _world.BankCapacity) - 1) / perPage);
            _storageBankPage = Mathf.Clamp(_storageBankPage, 0, bankMaxPage);

            // RIGHT 4x8 STORAGE GRID
            for (int cellIdx = 0; cellIdx < perPage; cellIdx++)
            {
                int bSlot = _storageBankPage * perPage + cellIdx;
                int col = cellIdx % cols, row = cellIdx / cols;
                float x0 = 0.015f + col * 0.246f;
                float y1 = 0.990f - row * 0.123f;
                bankBySlot.TryGetValue(bSlot, out var sItem);
                bool has = sItem != null && !string.IsNullOrEmpty(sItem.itemId);

                var cell = CreateNormBox($"BK_{bSlot}", _storageBankArea, x0, y1 - 0.114f, x0 + 0.232f, y1, Color.white);
                var cImg = cell.GetComponent<Image>();
                cImg.sprite = SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.OrnateSlotSprite;
                cImg.type = Image.Type.Sliced;
                cImg.raycastTarget = true;

                Image icoRef = null;
                if (has)
                {
                    icoRef = CreateNormBox("Ico", cell.transform, 0.10f, 0.10f, 0.90f, 0.90f, Color.clear).GetComponent<Image>();
                    icoRef.preserveAspect = true; icoRef.raycastTarget = false;
                    ApplyIconAsync(icoRef, GameCatalogs.ResolveItemIconPath(sItem.itemId, _world.SelfGender), null);
                    if (sItem.plus > 0)
                    {
                        var pt = CreateNormText(cell.transform, $"+{sItem.plus}", 0.36f, 0.62f, 0.96f, 0.96f, 8, SilkroadTheme.GoldBright, TextAnchor.UpperRight, FontStyle.Bold, 6, 10);
                        pt.raycastTarget = false;
                        SilkroadTheme.ApplyHudTextStyle(pt, true);
                    }
                    if (sItem.qty > 1)
                    {
                        var qt = CreateNormText(cell.transform, sItem.qty.ToString(), 0.04f, 0.02f, 0.94f, 0.34f, 8, Color.white, TextAnchor.LowerRight, FontStyle.Bold, 6, 10);
                        qt.raycastTarget = false;
                        SilkroadTheme.ApplyHudTextStyle(qt, true);
                    }
                }

                int capBankSlot = bSlot;
                var capBankItem = sItem;
                var src = cell.AddComponent<TouchDragSource>();
                src.ResolveIcon = () => icoRef != null ? icoRef.sprite : null;
                src.BuildPayload = () => has ? new TouchDragPayload
                {
                    Kind = "bank_item",
                    Container = "bank",
                    IntIndex = capBankSlot,
                    StringId = capBankItem.itemId,
                    DisplayName = GameCatalogs.GetItemDisplayName(capBankItem.itemId),
                    Item = capBankItem,
                    IconSprite = icoRef != null ? icoRef.sprite : null
                } : null;
                src.OnTap = () =>
                {
                    if (!has) return;
                    ShowItemTooltip(capBankItem, capBankItem.itemId, $"Storage Slot {capBankSlot + 1}", "WITHDRAW", () => _world.BankWithdrawItem(capBankSlot, 999));
                };

                var drop = cell.AddComponent<TouchDropTarget>();
                drop.AcceptKinds = new[] { "bag_item", "bank_item" };
                drop.OnDropPayload = payload =>
                {
                    if (payload == null) return;
                    if (payload.Kind == "bag_item" && payload.IntIndex >= 0)
                        _world.BankDepositItem(payload.IntIndex, 999);
                    else if (payload.Kind == "bank_item" && payload.IntIndex >= 0 && payload.IntIndex != capBankSlot)
                        _world.BankMoveItem(payload.IntIndex, capBankSlot);
                };
                _storageDynamic.Add(cell);
            }
        }

        #endregion

        #region 3. Pets & Mounts Modal

        private void BuildPetsModal()
        {
            _petsModal = CreateOrnatePanel("PetsModal", _modalCanvasRoot, 0.23f, 0.17f, 0.77f, 0.83f, true);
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
            _uniquesModal = CreateOrnatePanel("UniquesModal", _modalCanvasRoot, 0.23f, 0.17f, 0.77f, 0.83f, true);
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
            _itemTooltipModal = CreateNormBox("ItemTooltipModal", _modalCanvasRoot, 0.34f, 0.26f, 0.66f, 0.74f, Color.white);
            _tipBgImg = _itemTooltipModal.GetComponent<Image>();
            _tipBgImg.sprite = SilkroadTheme.NavyTooltipBgSprite ?? SilkroadTheme.TooltipBgSprite ?? SilkroadTheme.OrnatePanelSprite;
            _tipBgImg.type = Image.Type.Sliced;
            _tipBgImg.color = new Color(1f, 1f, 1f, 0.94f);
            _tipBgImg.raycastTarget = true;

            var hdrGo = CreateNormBox("TipHdr", _itemTooltipModal.transform, 0.025f, 0.89f, 0.975f, 0.978f, new Color(0.04f, 0.08f, 0.16f, 0.85f));
            _tipHeaderRt = hdrGo.GetComponent<RectTransform>();
            var hdr = CreateNormText(hdrGo.transform, "ITEM DETAILS", 0.04f, 0.05f, 0.85f, 0.95f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 13);
            AttachWindowDrag(hdr, _itemTooltipModal);
            var closeBtn = CreateThemedButton(_itemTooltipModal.transform, "X", 0.875f, 0.898f, 0.965f, 0.970f, SilkroadTheme.RedButtonSprite, Color.white, out _, 10);
            _tipCloseRt = closeBtn.GetComponent<RectTransform>();
            closeBtn.onClick.AddListener(() => _itemTooltipModal.SetActive(false));

            var iconFrame = CreateNormBox("TipIcoBox", _itemTooltipModal.transform, 0.04f, 0.68f, 0.23f, 0.86f, Color.white);
            iconFrame.GetComponent<Image>().sprite = SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.OrnateSlotSprite;
            iconFrame.GetComponent<Image>().type = Image.Type.Sliced;
            _tipIconBoxRt = iconFrame.GetComponent<RectTransform>();
            _tipIconImg = CreateNormBox("Ico", iconFrame.transform, 0.08f, 0.08f, 0.92f, 0.92f, Color.clear).GetComponent<Image>();
            _tipIconImg.preserveAspect = true;

            _tipNameText = CreateNormText(_itemTooltipModal.transform, "Item Name", 0.255f, 0.76f, 0.96f, 0.865f,
                13, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 9, 15);
            _tipNameText.supportRichText = true;
            _tipNameText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _tipNameRt = _tipNameText.rectTransform;
            SilkroadTheme.ApplyHudTextStyle(_tipNameText, true);

            _tipMetaText = CreateNormText(_itemTooltipModal.transform, "Degree • Req. Level", 0.255f, 0.68f, 0.96f, 0.76f,
                9, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal, 7, 11);
            _tipMetaText.supportRichText = true;
            _tipMetaRt = _tipMetaText.rectTransform;

            var statsCard = CreateNormBox("TipStatsBox", _itemTooltipModal.transform, 0.04f, 0.16f, 0.96f, 0.655f, new Color(0.03f, 0.07f, 0.14f, 0.55f));
            _tipStatsBoxRt = statsCard.GetComponent<RectTransform>();
            _tipStatsText = CreateNormText(statsCard.transform, string.Empty, 0.045f, 0.05f, 0.955f, 0.95f,
                11, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, 8, 13);
            _tipStatsText.supportRichText = true;
            _tipStatsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _tipStatsText.verticalOverflow = VerticalWrapMode.Truncate;
            SilkroadTheme.ApplyHudTextStyle(_tipStatsText, false);

            // 3 compact gold bottom buttons: [Equip / Use]  [Alchemy]  [Sell]
            _tipPriBtn = CreateThemedButton(_itemTooltipModal.transform, "Equip", 0.04f, 0.03f, 0.34f, 0.135f,
                SilkroadTheme.BtnGoldSlimSprite ?? SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _tipPriBtnText, 10);
            _tipPriBtn.onClick.AddListener(() => { var cb = _tipPriAction; _itemTooltipModal.SetActive(false); cb?.Invoke(); });

            _tipAlcmBtn = CreateThemedButton(_itemTooltipModal.transform, "Alchemy", 0.355f, 0.03f, 0.645f, 0.135f,
                SilkroadTheme.BtnGoldSlimSprite ?? SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 10);
            _tipAlcmBtn.onClick.AddListener(() => { var cb = _tipAlcmAction; _itemTooltipModal.SetActive(false); cb?.Invoke(); });

            _tipSecBtn = CreateThemedButton(_itemTooltipModal.transform, "Sell", 0.66f, 0.03f, 0.96f, 0.135f,
                SilkroadTheme.BtnGoldSlimSprite ?? SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _tipSecBtnText, 10);
            _tipSecBtn.onClick.AddListener(() => { var cb = _tipSecAction; _itemTooltipModal.SetActive(false); cb?.Invoke(); });

            _itemTooltipModal.SetActive(false);
        }

        private static int CountWrappedLines(string richText, int charsPerLine)
        {
            if (string.IsNullOrEmpty(richText)) return 0;
            string plain = System.Text.RegularExpressions.Regex.Replace(richText, "<.*?>", string.Empty);
            string[] parts = plain.Split('\n');
            int total = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                int len = parts[i].TrimEnd('\r').Length;
                total += len == 0 ? 1 : Mathf.Max(1, Mathf.CeilToInt(len / (float)Mathf.Max(12, charsPerLine)));
            }
            return total;
        }

        private void ApplyTooltipDynamicHeight(string meta, string stats)
        {
            if (_itemTooltipModal == null) return;
            int statLines = CountWrappedLines(stats, 38);
            int metaLines = Mathf.Max(1, CountWrappedLines(meta, 32));
            float h = Mathf.Clamp(0.235f + (metaLines - 1) * 0.022f + statLines * 0.027f, 0.29f, 0.68f);
            SetAnchors(_itemTooltipModal.GetComponent<RectTransform>(), 0.34f, 0.5f - h * 0.5f, 0.66f, 0.5f + h * 0.5f);

            float hdrH = Mathf.Min(0.18f, 0.044f / h);
            float iconH = Mathf.Min(0.32f, 0.090f / h);
            float btnH = Mathf.Min(0.18f, 0.052f / h);
            _tipBtnHFrac = btnH;

            float hdrTop = 0.985f;
            float hdrBot = hdrTop - hdrH;
            if (_tipHeaderRt != null) SetAnchors(_tipHeaderRt, 0.025f, hdrBot, 0.975f, hdrTop);
            if (_tipCloseRt != null) SetAnchors(_tipCloseRt, 0.875f, hdrBot + 0.006f, 0.965f, hdrTop - 0.006f);

            float iconTop = hdrBot - 0.018f;
            float iconBot = iconTop - iconH;
            if (_tipIconBoxRt != null) SetAnchors(_tipIconBoxRt, 0.04f, iconBot, 0.23f, iconTop);
            if (_tipNameRt != null) SetAnchors(_tipNameRt, 0.255f, iconBot + iconH * 0.44f, 0.96f, iconTop);
            if (_tipMetaRt != null) SetAnchors(_tipMetaRt, 0.255f, iconBot, 0.96f, iconBot + iconH * 0.46f);

            float btnBot = 0.028f;
            float btnTop = btnBot + btnH;
            if (_tipPriBtn != null) SetAnchors(_tipPriBtn.GetComponent<RectTransform>(), 0.045f, btnBot, 0.485f, btnTop);
            if (_tipStatsBoxRt != null) SetAnchors(_tipStatsBoxRt, 0.04f, btnTop + 0.020f, 0.96f, iconBot - 0.016f);
        }

        private void ShowItemTooltip(InvItemDto inst, string itemId, string contextLabel = null,
            string primaryBtn = null, Action onPrimary = null, string secBtn = null, Action onSec = null,
            long priceGold = -1, long priceSilk = -1, int bagSlotForAlchemy = -1, int equipSlotForAlchemy = -1)
        {
            if (_itemTooltipModal == null) return;
            string id = !string.IsNullOrEmpty(inst?.itemId) ? inst.itemId : itemId;
            if (string.IsNullOrEmpty(id)) return;

            _ = GameCatalogs.EnsureItemTooltipCatalogLoadedAsync(_cache);
            if (_tipBgImg != null && (SilkroadTheme.NavyTooltipBgSprite != null || SilkroadTheme.TooltipBgSprite != null))
            {
                _tipBgImg.sprite = SilkroadTheme.NavyTooltipBgSprite ?? SilkroadTheme.TooltipBgSprite;
                _tipBgImg.type = Image.Type.Sliced;
                _tipBgImg.color = new Color(1f, 1f, 1f, 0.94f);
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
            if (inst != null && inst.plus > 0)
                sb.AppendLine($"<color=#FFE066>Advanced Elixir / Opt: +{inst.plus}</color>");

            if (priceSilk >= 0)
                sb.AppendLine($"\n<color=#f5d67a>Price: {priceSilk:N0} Silk</color>");
            else if (priceGold >= 0)
                sb.AppendLine($"\n<color=#f5d67a>Price: {priceGold:N0} Gold</color>");
            else if (entry != null && entry.sell > 0)
                sb.AppendLine($"\n<color=#c8b88a>Sell Value: {entry.sell:N0} Gold</color>");

            string finalStats = sb.ToString().TrimEnd();
            if (_tipStatsText != null) _tipStatsText.text = finalStats;

            ApplyTooltipDynamicHeight(meta, finalStats);

            _tipPriAction = onPrimary;
            bool showAlcm = (bagSlotForAlchemy >= 0 || equipSlotForAlchemy >= 0)
                && (GameCatalogs.IsEnhanceableEquipment(id) || GameCatalogs.IsElixirItem(id) || GameCatalogs.IsPowderItem(id) || GameCatalogs.IsStoneItem(id));
            _tipAlcmAction = showAlcm
                ? new Action(() => OpenAlchemyWithItem(equipSlotForAlchemy >= 0 ? "equip" : "bag", equipSlotForAlchemy >= 0 ? equipSlotForAlchemy : bagSlotForAlchemy, inst))
                : null;
            bool canQuickSell = bagSlotForAlchemy >= 0 && onSec == null;
            _tipSecAction = onSec ?? (canQuickSell ? new Action(() =>
            {
                if (_activeNpc != null && _npcModal != null && _npcModal.activeSelf)
                {
                    string npcId = !string.IsNullOrEmpty(_activeNpc.NpcId) ? _activeNpc.NpcId : _activeNpc.ModelKey;
                    _world.ShopSell(npcId, bagSlotForAlchemy, 1);
                    ShowToast($"Sold {dispName}");
                }
                else ShowToast("Visit a town NPC shop to sell");
            }) : null);

            bool hasPri = !string.IsNullOrEmpty(primaryBtn) && onPrimary != null;
            if (_tipPriBtn != null)
            {
                _tipPriBtn.gameObject.SetActive(hasPri);
                if (hasPri && _tipPriBtnText != null) _tipPriBtnText.text = primaryBtn;
                SetAnchors(_tipPriBtn.GetComponent<RectTransform>(), 0.04f, 0.028f, showAlcm ? 0.34f : 0.485f, 0.028f + _tipBtnHFrac);
            }
            if (_tipAlcmBtn != null)
            {
                _tipAlcmBtn.gameObject.SetActive(showAlcm);
                SetAnchors(_tipAlcmBtn.GetComponent<RectTransform>(), 0.355f, 0.028f, 0.645f, 0.028f + _tipBtnHFrac);
            }
            if (_tipSecBtn != null)
            {
                bool hasSec = !string.IsNullOrEmpty(secBtn) && onSec != null;
                if (_tipSecBtnText != null) _tipSecBtnText.text = hasSec ? secBtn : (canQuickSell ? "Sell" : "Close");
                SetAnchors(_tipSecBtn.GetComponent<RectTransform>(),
                    showAlcm ? 0.66f : (hasPri ? 0.515f : 0.28f),
                    0.028f,
                    showAlcm ? 0.96f : (hasPri ? 0.96f : 0.72f),
                    0.028f + _tipBtnHFrac);
            }

            _itemTooltipModal.SetActive(true);
            _itemTooltipModal.transform.SetAsLastSibling();
        }

        #endregion
    }
}
