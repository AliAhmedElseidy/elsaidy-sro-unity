using System;
using System.Collections.Generic;
using Elsaidy.Sro.Net;
using Elsaidy.Sro.World;
using UnityEngine;
using UnityEngine.UI;

namespace Elsaidy.Sro.UI
{
    /// <summary>
    /// Run #42 Modular Player Action Menu, Trace Pill, Equipment Inspect Modal,
    /// Authentic Media/interface/frpvp/ PvP Cape Selector &amp; 1v1 Duel Invite/Countdown UI.
    /// ZERO LayoutGroup, ContentSizeFitter, ScrollRect, or Mask/RectMask2D components.
    /// </summary>
    public partial class RuntimeUI
    {
        // Player Target Action Bar ([EXG] [TRACE] [PARTY] [PM] [INSPECT] [DUEL])
        private GameObject _playerActionBar;
        private GameObject _tracePill;
        private Text _tracePillText;

        // Equipment Inspect Modal
        private GameObject _inspectModal;
        private Text _inspectTitleText;
        private Text _inspectMetaText;
        private RectTransform _inspectGridArea;
        private readonly List<GameObject> _inspectDynamic = new List<GameObject>();

        // PvP Cape Picker Modal
        private GameObject _capeModal;
        private readonly Image[] _capeSelBorders = new Image[5];
        private static readonly string[] CapeKeys = { "none", "red", "blue", "yellow", "black" };
        private static readonly string[] CapeLabels = { "OFF", "RED", "BLUE", "YELLOW", "BLACK" };
        private static readonly string[] CapeIcons =
        {
            "ui/sro_pvp/frpvp_gray.png",
            "ui/sro_pvp/frpvp_red.png",
            "ui/sro_pvp/frpvp_blue.png",
            "ui/sro_pvp/frpvp_yellow.png",
            "ui/sro_pvp/frpvp_black.png"
        };

        // 1v1 Duel Invite Popup & Countdown Banner
        private GameObject _duelInvitePopup;
        private Text _duelInviteText;
        private GameObject _duelBannerRoot;
        private Text _duelBannerText;
        private float _duelResultBannerTimer;
        private int _lastDuelCountdownDigit = -1;

        private void BuildPvpModals()
        {
            BuildPlayerActionBar();
            BuildTracePill();
            BuildInspectModal();
            BuildCapeModal();
            BuildDuelOverlays();

            // Plug PvP Cape toggle cleanly via locked Run #38 ActionBarHook!
            RegisterActionBarHook("cape", "CAPE", "ui/sro_pvp/frpvp_red.png", ToggleCapeModal, true);

            if (_world != null)
            {
                _world.OnDuelInviteReceived += ShowDuelInvite;
                _world.OnDuelStarted += HandleDuelStartedUi;
                _world.OnDuelEnded += HandleDuelEndedUi;
                _world.OnInspectReceived += ShowInspectModal;
            }
        }

        private void CloseOtherPvpModals(GameObject keep)
        {
            if (_inspectModal != null && _inspectModal != keep) _inspectModal.SetActive(false);
            if (_capeModal != null && _capeModal != keep) _capeModal.SetActive(false);
        }

        private void BuildPlayerActionBar()
        {
            _playerActionBar = CreateNormBox("PlayerActionBar", _staticHudRoot, 0.255f, 0.658f, 0.745f, 0.716f, new Color(0.05f, 0.06f, 0.09f, 0.88f));
            var bg = _playerActionBar.GetComponent<Image>();
            bg.sprite = SilkroadTheme.BlackSilverFrameSprite ?? SilkroadTheme.OrnatePanelSprite;
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = true;

            (string lbl, Action act)[] btns =
            {
                ("EXG", () => { var t = _world?.SelectedTarget; if (t != null) { _ws?.SendTradeRequest(t.Id); ShowToast($"Exchange sent to {t.Name}"); } }),
                ("TRACE", () => { var t = _world?.SelectedTarget; if (t != null) _world?.StartTracing(t.Id, t.Name); }),
                ("PARTY", () => { var t = _world?.SelectedTarget; if (t != null) { _ws?.SendPartyInvite(t.Id); ShowToast($"Party invite sent to {t.Name}"); } }),
                ("PM", () =>
                {
                    var t = _world?.SelectedTarget;
                    if (t == null) return;
                    _chatActiveTab = "whisper";
                    if (_whisperToInput != null) _whisperToInput.text = t.Name;
                    if (_chatInput != null) _chatInput.text = $"/w {t.Name} ";
                    if (_chatDrawer != null) { _chatDrawer.SetActive(true); _chatDrawer.transform.SetAsLastSibling(); RefreshChatViews(); }
                }),
                ("INSPECT", () => { var t = _world?.SelectedTarget; if (t != null) _world?.RequestInspect(t.Id); }),
                ("DUEL", () => { var t = _world?.SelectedTarget; if (t != null) { _world?.RequestDuel(t.Id); ShowToast($"Duel request sent to {t.Name}"); } }),
            };

            float w = 0.96f / btns.Length;
            for (int i = 0; i < btns.Length; i++)
            {
                float x0 = 0.02f + i * w;
                var act = btns[i].act;
                var b = CreateThemedButton(_playerActionBar.transform, btns[i].lbl, x0 + 0.004f, 0.14f, x0 + w - 0.004f, 0.86f,
                    i == 5 ? SilkroadTheme.RedButtonSprite : (i == 0 ? SilkroadTheme.BtnGoldSlimSprite ?? SilkroadTheme.GoldButtonSprite : SilkroadTheme.DarkButtonSprite),
                    i == 0 ? new Color(0.10f, 0.07f, 0.03f) : Color.white, out _, 9);
                b.onClick.AddListener(() => act());
            }
            _playerActionBar.SetActive(false);
        }

        private void BuildTracePill()
        {
            _tracePill = CreateNormBox("TracePill", _staticHudRoot, 0.36f, 0.545f, 0.64f, 0.596f, new Color(0.06f, 0.10f, 0.14f, 0.90f));
            var img = _tracePill.GetComponent<Image>();
            img.sprite = SilkroadTheme.TranslucentPillSprite;
            img.type = Image.Type.Sliced;
            _tracePillText = CreateNormText(_tracePill.transform, "Tracing Player...", 0.04f, 0.10f, 0.72f, 0.90f, 10, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold, 8, 12);
            SilkroadTheme.ApplyHudTextStyle(_tracePillText, true);
            CreateThemedButton(_tracePill.transform, "Cancel", 0.73f, 0.14f, 0.96f, 0.86f, SilkroadTheme.RedButtonSprite, Color.white, out _, 9)
                .onClick.AddListener(() => _world?.StopTracing());
            _tracePill.SetActive(false);
        }

        private void BuildInspectModal()
        {
            _inspectModal = CreateOrnatePanel("InspectModal", _modalCanvasRoot, 0.25f, 0.16f, 0.75f, 0.84f, true);
            _inspectTitleText = CreateOrnateHeader(_inspectModal.transform, "INSPECT", 0.015f, 0.895f, 0.985f, 0.978f);
            AttachWindowDrag(_inspectTitleText, _inspectModal);
            CreateThemedButton(_inspectModal.transform, "X", 0.905f, 0.903f, 0.978f, 0.970f, SilkroadTheme.RedButtonSprite, Color.white, out _, 10)
                .onClick.AddListener(() => _inspectModal.SetActive(false));

            _inspectMetaText = CreateNormText(_inspectModal.transform, "Lv.1", 0.04f, 0.80f, 0.96f, 0.885f, 12, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 14);
            SilkroadTheme.ApplyHudTextStyle(_inspectMetaText, true);
            _inspectGridArea = CreateOrnateSlot("InspectGrid", _inspectModal.transform, 0.03f, 0.04f, 0.97f, 0.79f, false).GetComponent<RectTransform>();
            _inspectModal.SetActive(false);
        }

        private void ShowInspectModal(InspectDataDto dto)
        {
            if (dto == null || _inspectModal == null) return;
            CloseOtherModals(_inspectModal);
            _inspectModal.SetActive(true);
            _inspectModal.transform.SetAsLastSibling();
            _inspectTitleText.text = $"INSPECT — {dto.name}";
            string gTxt = string.IsNullOrEmpty(dto.guild) ? "No Guild" : $"<{dto.guild}>";
            string cTxt = string.IsNullOrEmpty(dto.cape) || dto.cape == "none" ? "No Cape" : $"Cape: {dto.cape.ToUpperInvariant()}";
            _inspectMetaText.text = $"Lv.{dto.level}   •   {gTxt}   •   {cTxt}";

            foreach (var g in _inspectDynamic) Destroy(g);
            _inspectDynamic.Clear();

            var eq = dto.equip;
            (string lbl, InvItemDto it)[] slots =
            {
                ("WPN", eq?.weapon), ("SHD", eq?.shield), ("HEAD", eq?.head), ("SHLD", eq?.shoulder), ("CHST", eq?.chest),
                ("GLOV", eq?.gloves), ("PANT", eq?.pants), ("BOOT", eq?.boots), ("EAR", eq?.earring), ("NECK", eq?.necklace),
                ("RNGL", eq?.ringL), ("RNGR", eq?.ringR), ("AVDR", eq?.avatarDress), ("AVHT", eq?.avatarHat), ("AVAT", eq?.avatarAttach),
            };
            const int cols = 3, rows = 5;
            for (int i = 0; i < slots.Length; i++)
            {
                int col = i % cols, row = i / cols;
                float x0 = 0.02f + col * 0.324f;
                float y1 = 0.98f - row * 0.194f;
                var cell = CreateOrnateSlot($"Ins_{i}", _inspectGridArea, x0, y1 - 0.176f, x0 + 0.308f, y1, slots[i].it != null && !string.IsNullOrEmpty(slots[i].it.itemId));
                var it = slots[i].it;
                bool has = it != null && !string.IsNullOrEmpty(it.itemId);
                CreateNormText(cell.transform, slots[i].lbl, 0.04f, 0.68f, 0.42f, 0.96f, 8, SilkroadTheme.GoldBright, TextAnchor.UpperLeft, FontStyle.Bold, 6, 10);
                if (has)
                {
                    var ico = CreateNormBox("Ico", cell.transform, 0.05f, 0.12f, 0.30f, 0.80f, Color.clear).GetComponent<Image>();
                    ico.preserveAspect = true;
                    ApplyIconAsync(ico, GameCatalogs.ResolveItemIconPath(it.itemId, dto.gender ?? "male"), null);
                    string pTag = it.plus > 0 ? $" +{it.plus}" : "";
                    CreateNormText(cell.transform, $"{GameCatalogs.GetItemDisplayName(it.itemId)}{pTag}", 0.33f, 0.08f, 0.96f, 0.90f, 9, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 6, 11);
                }
                else
                {
                    CreateNormText(cell.transform, "Empty", 0.30f, 0.10f, 0.95f, 0.86f, 9, new Color(0.55f, 0.55f, 0.58f), TextAnchor.MiddleLeft, FontStyle.Normal, 6, 10);
                }
                _inspectDynamic.Add(cell);
            }
        }

        private void BuildCapeModal()
        {
            _capeModal = CreateOrnatePanel("CapeModal", _modalCanvasRoot, 0.27f, 0.31f, 0.73f, 0.69f, true);
            var hdr = CreateOrnateHeader(_capeModal.transform, "PVP CAPE  (OUTSIDE TOWN)", 0.015f, 0.82f, 0.985f, 0.965f);
            AttachWindowDrag(hdr, _capeModal);
            CreateThemedButton(_capeModal.transform, "X", 0.90f, 0.835f, 0.978f, 0.952f, SilkroadTheme.RedButtonSprite, Color.white, out _, 10)
                .onClick.AddListener(() => _capeModal.SetActive(false));

            CreateNormText(_capeModal.transform, "Players wearing different Capes outside Town Safe Zones can PvP with 0 item drop.",
                0.04f, 0.66f, 0.96f, 0.79f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Normal, 7, 12);

            for (int i = 0; i < CapeKeys.Length; i++)
            {
                float x0 = 0.04f + i * 0.188f;
                var card = CreateOrnateSlot($"Cape_{CapeKeys[i]}", _capeModal.transform, x0, 0.14f, x0 + 0.172f, 0.62f, false);
                _capeSelBorders[i] = card.GetComponent<Image>();
                _capeSelBorders[i].raycastTarget = true;
                var ico = CreateNormBox("Ico", card.transform, 0.16f, 0.32f, 0.84f, 0.90f, Color.clear).GetComponent<Image>();
                ico.preserveAspect = true;
                ApplyIconAsync(ico, CapeIcons[i], null);
                var lbl = CreateNormText(card.transform, CapeLabels[i], 0.04f, 0.04f, 0.96f, 0.28f, 10, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 7, 12);
                SilkroadTheme.ApplyHudTextStyle(lbl, true);
                string cKey = CapeKeys[i];
                card.AddComponent<Button>().onClick.AddListener(() =>
                {
                    _world?.SetPvpCape(cKey);
                    RefreshCapeSelection();
                    _capeModal.SetActive(false);
                });
            }
            _capeModal.SetActive(false);
        }

        private void ToggleCapeModal()
        {
            if (_capeModal == null) return;
            bool next = !_capeModal.activeSelf;
            CloseOtherModals(next ? _capeModal : null);
            _capeModal.SetActive(next);
            if (next) { _capeModal.transform.SetAsLastSibling(); RefreshCapeSelection(); }
        }

        private void RefreshCapeSelection()
        {
            string cur = _world != null ? (_world.SelfCape ?? "none") : "none";
            for (int i = 0; i < CapeKeys.Length; i++)
            {
                if (_capeSelBorders[i] == null) continue;
                bool active = string.Equals(cur, CapeKeys[i], StringComparison.OrdinalIgnoreCase);
                _capeSelBorders[i].sprite = active ? (SilkroadTheme.SlotSilverSelSprite ?? SilkroadTheme.OrnateSlotSelectedSprite) : (SilkroadTheme.SlotSilverSprite ?? SilkroadTheme.OrnateSlotSprite);
            }
        }

        private void BuildDuelOverlays()
        {
            // Accept / Decline Invite Popup
            _duelInvitePopup = CreateOrnatePanel("DuelInvitePopup", _modalCanvasRoot, 0.31f, 0.36f, 0.69f, 0.64f, true);
            CreateOrnateHeader(_duelInvitePopup.transform, "1v1 DUEL REQUEST", 0.02f, 0.78f, 0.98f, 0.96f);
            _duelInviteText = CreateNormText(_duelInvitePopup.transform, "Player challenges you to a Duel!", 0.06f, 0.36f, 0.94f, 0.72f, 13, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter, FontStyle.Bold, 9, 15);
            SilkroadTheme.ApplyHudTextStyle(_duelInviteText, true);
            CreateThemedButton(_duelInvitePopup.transform, "ACCEPT", 0.08f, 0.08f, 0.47f, 0.30f, SilkroadTheme.BtnGoldSlimSprite ?? SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 12)
                .onClick.AddListener(() => { _world?.RespondDuel(true); _duelInvitePopup.SetActive(false); });
            CreateThemedButton(_duelInvitePopup.transform, "DECLINE", 0.53f, 0.08f, 0.92f, 0.30f, SilkroadTheme.RedButtonSprite, Color.white, out _, 12)
                .onClick.AddListener(() => { _world?.RespondDuel(false); _duelInvitePopup.SetActive(false); });
            _duelInvitePopup.SetActive(false);

            // Bold "3 - 2 - 1 - FIGHT!" countdown & result banner
            _duelBannerRoot = CreateNormBox("DuelBanner", _dynamicHudRoot, 0.25f, 0.44f, 0.75f, 0.62f, Color.clear);
            _duelBannerText = CreateNormText(_duelBannerRoot.transform, string.Empty, 0f, 0f, 1f, 1f, 44, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 22, 54);
            SilkroadTheme.ApplyHudTextStyle(_duelBannerText, true);
            _duelBannerRoot.SetActive(false);
        }

        private void ShowDuelInvite(DuelIncomingDto dto)
        {
            if (dto == null || _duelInvitePopup == null) return;
            _duelInviteText.text = $"{dto.fromName} (Lv.{dto.fromLevel})\nchallenges you to a 1v1 Duel!";
            _duelInvitePopup.SetActive(true);
            _duelInvitePopup.transform.SetAsLastSibling();
        }

        private void HandleDuelStartedUi(DuelStartDto dto)
        {
            _lastDuelCountdownDigit = -1;
            _duelResultBannerTimer = 0f;
            if (_duelBannerRoot != null) _duelBannerRoot.SetActive(true);
        }

        private void HandleDuelEndedUi(DuelEndDto dto)
        {
            if (dto == null || _duelBannerRoot == null || _duelBannerText == null) return;
            bool won = _world != null && dto.winnerId == _world.SelfEntityId;
            _duelBannerText.text = won ? "VICTORY!" : $"{dto.winnerName} WINS!";
            _duelBannerText.color = won ? new Color(1f, 0.86f, 0.22f) : new Color(1f, 0.42f, 0.36f);
            _duelBannerRoot.SetActive(true);
            _duelResultBannerTimer = 3.0f;
        }

        private void UpdatePvpOverlays()
        {
            if (_world == null) return;
            bool inHud = _hudPanel != null && _hudPanel.activeSelf;

            // Player Target Action Bar visibility
            var tgt = _world.SelectedTarget;
            bool showBar = inHud && tgt != null && tgt.Kind == "player" && tgt.Id != _world.SelfEntityId && !tgt.Dead;
            if (_playerActionBar != null && _playerActionBar.activeSelf != showBar)
                _playerActionBar.SetActive(showBar);

            // Tracing pill visibility
            bool tracing = inHud && _world.TracingEntityId != 0;
            if (_tracePill != null && _tracePill.activeSelf != tracing)
                _tracePill.SetActive(tracing);
            if (tracing && _tracePillText != null)
                _tracePillText.text = $"Tracing {_world.TracingName}...";

            // Duel countdown ("3", "2", "1", "FIGHT!")
            if (_duelBannerRoot != null && _duelBannerText != null)
            {
                if (_duelResultBannerTimer > 0f)
                {
                    _duelResultBannerTimer -= Time.unscaledDeltaTime;
                    if (_duelResultBannerTimer <= 0f) _duelBannerRoot.SetActive(false);
                }
                else if (_world.ActiveDuelOpponentId != 0 && _world.DuelCountdownEndUnscaled > 0f)
                {
                    float rem = _world.DuelCountdownEndUnscaled - Time.unscaledTime;
                    if (rem > 0f)
                    {
                        int digit = Mathf.CeilToInt(rem);
                        if (digit != _lastDuelCountdownDigit)
                        {
                            _lastDuelCountdownDigit = digit;
                            _duelBannerText.color = SilkroadTheme.GoldBright;
                            _duelBannerText.text = digit.ToString();
                            _duelBannerRoot.SetActive(true);
                        }
                    }
                    else if (rem > -1.0f)
                    {
                        if (_lastDuelCountdownDigit != 0)
                        {
                            _lastDuelCountdownDigit = 0;
                            _duelBannerText.color = new Color(1f, 0.34f, 0.24f);
                            _duelBannerText.text = "FIGHT!";
                            _duelBannerRoot.SetActive(true);
                        }
                    }
                    else
                    {
                        _duelBannerRoot.SetActive(false);
                    }
                }
            }
        }
    }
}
