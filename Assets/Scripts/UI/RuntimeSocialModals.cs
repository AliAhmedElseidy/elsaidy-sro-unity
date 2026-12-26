using System;
using System.Collections.Generic;
using Elsaidy.Sro.Net;
using Elsaidy.Sro.World;
using UnityEngine;
using UnityEngine.UI;

namespace Elsaidy.Sro.UI
{
    /// <summary>
    /// Run #33 Live Social &amp; Quest Modals (partial class RuntimeUI):
    ///   1. Guild Window (sistem_lonca.js — guild.create / manage / bank / query)
    ///   2. Party Window + Compact Left-Side Party HP HUD (sistem_parti.js — party.*)
    ///   3. Trade Window (sistem_ticaret.js — trade.*)
    ///   4. Stall / Player Shop Window (sistem_tezgah.js — stall.*)
    ///   5. Quests Window — 81 quests / 16 dailies (sistem_gorev.js — quest.*)
    ///   6. Shared Accept/Decline Invite Popup (Guild / Party / Trade / Match Applicant)
    /// ZERO LayoutGroup, ContentSizeFitter, ScrollRect, or Mask/RectMask2D components.
    /// </summary>
    public partial class RuntimeUI
    {
        private const long QuestKillUnit = 720720L; // LCM(1..16) from sistem_gorev.js

        // --- 1. Guild Modal ---
        private GameObject _guildModal;
        private RectTransform _guildBody;
        private string _guildTab = "info"; // "info" | "dir" | "bank"
        private readonly Image[] _guildTabImgs = new Image[3];
        private InputField _guildCreateInput;
        private InputField _guildNoticeInput;
        private InputField _guildGoldInput;
        private int _guildPage;
        private int _guildDirPage;
        private readonly List<GameObject> _guildDynamic = new List<GameObject>();

        // --- 2. Party Modal + Compact Left-Side Party HUD ---
        private GameObject _partyModal;
        private RectTransform _partyBody;
        private string _partyTab = "party"; // "party" | "match"
        private readonly Image[] _partyTabImgs = new Image[2];
        private bool _partyExpShare = true;
        private bool _partyItemShare = true;
        private InputField _partyMatchTitleInput;
        private int _partyMatchPage;
        private readonly List<GameObject> _partyDynamic = new List<GameObject>();
        private GameObject _partyHudRoot;
        private readonly List<GameObject> _partyHudDynamic = new List<GameObject>();

        // --- 3. Trade Modal ---
        private GameObject _tradeModal;
        private RectTransform _tradeBody;
        private InputField _tradeGoldInput;
        private int _tradeBagPage;
        private readonly List<GameObject> _tradeDynamic = new List<GameObject>();

        // --- 4. Stall Modal ---
        private GameObject _stallModal;
        private RectTransform _stallBody;
        private string _stallTab = "own"; // "own" | "browse"
        private readonly Image[] _stallTabImgs = new Image[2];
        private InputField _stallTitleInput;
        private InputField _stallNoticeInput;
        private InputField _stallPriceInput;
        private int _stallBagPage;
        private int _stallBrowsePage;
        private readonly List<(int bagSlot, int qty, long price, string itemId)> _stallDraft = new List<(int, int, long, string)>();
        private readonly List<GameObject> _stallDynamic = new List<GameObject>();

        // --- 5. Quests Modal ---
        private GameObject _questsModal;
        private RectTransform _questsBody;
        private string _questsTab = "active"; // "active" | "avail" | "daily"
        private readonly Image[] _questsTabImgs = new Image[3];
        private int _questsPage;
        private readonly List<GameObject> _questsDynamic = new List<GameObject>();

        // --- 6. Shared Accept / Decline Invite Popup ---
        private GameObject _socialInvitePopup;
        private Text _socialInviteTitle;
        private Text _socialInviteBody;
        private string _socialInviteKind = string.Empty; // "guild" | "party" | "match" | "trade"
        private string _socialInviteRefId = string.Empty;

        private bool _socialDirty;
        private int _lastTradeRevSeen = -1;
        private bool _lastViewingStallSeen;
        private bool _pendingPartyMatchReg;
        private string _pendingPartyMatchTitle;
        private int _pendingPartyMatchMinLv;
        private int _pendingPartyMatchMaxLv;

        private void BuildSocialModals()
        {
            BuildGuildModal();
            BuildPartyModal();
            BuildPartyHudStrip();
            BuildTradeModal();
            BuildStallModal();
            BuildQuestsModal();
            BuildSocialInvitePopup();

            if (_world != null)
            {
                _world.OnSocialStateChanged += HandleSocialStateChanged;
                _world.OnStallReopenRequested += () =>
                {
                    if (_stallModal == null) return;
                    CloseOtherModals(_stallModal);
                    _stallTab = "own";
                    _stallModal.SetActive(true);
                    _stallModal.transform.SetAsLastSibling();
                    RefreshStallModal();
                };
            }
        }

        private void HandleSocialStateChanged()
        {
            _socialDirty = true;
            if (_world == null) return;

            // Auto-open Trade window as soon as a live trade session starts
            if (_world.ActiveTrade != null && _tradeModal != null && !_tradeModal.activeSelf)
            {
                CloseOtherModals(_tradeModal);
                _tradeModal.SetActive(true);
                _tradeModal.transform.SetAsLastSibling();
            }
            if (_world.ActiveTrade != null && _world.ActiveTrade.rev != _lastTradeRevSeen)
                _lastTradeRevSeen = _world.ActiveTrade.rev;
            else if (_world.ActiveTrade == null)
                _lastTradeRevSeen = -1;

            // Auto-complete Party Matching REGISTER once auto-created party arrives
            if (_pendingPartyMatchReg && _world.CurrentParty != null && _world.CurrentParty.leaderCharId == _world.SelfCharId)
            {
                _pendingPartyMatchReg = false;
                _ws?.SendPartyMatchRegister(_pendingPartyMatchTitle, "both", _pendingPartyMatchMinLv, _pendingPartyMatchMaxLv);
                _ws?.SendPartyMatchSub();
                ShowToast("Party Matching registered!");
            }

            // Auto-open Stall browser view when entering another player's stall
            bool viewing = _world.ViewingStall != null;
            if (viewing && !_lastViewingStallSeen && _stallModal != null)
            {
                _stallTab = "browse";
                CloseOtherModals(_stallModal);
                _stallModal.SetActive(true);
                _stallModal.transform.SetAsLastSibling();
            }
            _lastViewingStallSeen = viewing;
        }

        private void CloseOtherSocialModals(GameObject keep)
        {
            if (_guildModal != null && _guildModal != keep) _guildModal.SetActive(false);
            if (_partyModal != null && _partyModal != keep)
            {
                if (_partyModal.activeSelf) _ws?.SendPartyMatchUnsub();
                _partyModal.SetActive(false);
            }
            if (_tradeModal != null && _tradeModal != keep) _tradeModal.SetActive(false);
            if (_stallModal != null && _stallModal != keep) _stallModal.SetActive(false);
            if (_questsModal != null && _questsModal != keep) _questsModal.SetActive(false);
        }

        private void RefreshOpenSocialModals()
        {
            if (_guildModal != null && _guildModal.activeSelf) RefreshGuildModal();
            if (_partyModal != null && _partyModal.activeSelf) RefreshPartyModal();
            if (_tradeModal != null && _tradeModal.activeSelf) RefreshTradeModal();
            if (_stallModal != null && _stallModal.activeSelf) RefreshStallModal();
            if (_questsModal != null && _questsModal.activeSelf) RefreshQuestsModal();
            RefreshPartyHudStrip();
        }

        private void UpdateSocialOverlays()
        {
            if (_socialDirty)
            {
                _socialDirty = false;
                RefreshOpenSocialModals();
                RefreshSocialInvitePopup();
            }
            bool inHud = _hudPanel != null && _hudPanel.activeSelf && _world != null && _world.InWorld;
            if (_partyHudRoot != null)
            {
                bool showP = inHud && _world.CurrentParty?.members != null && _world.CurrentParty.members.Length > 0;
                if (_partyHudRoot.activeSelf != showP) _partyHudRoot.SetActive(showP);
            }
            if (!inHud && _socialInvitePopup != null && _socialInvitePopup.activeSelf)
                _socialInvitePopup.SetActive(false);
        }

        #region 1. Guild Modal (guild.*)

        private void BuildGuildModal()
        {
            _guildModal = CreateOrnatePanel("GuildModal", _modalCanvasRoot, 0.19f, 0.14f, 0.81f, 0.86f, true);
            var hdr = CreateOrnateHeader(_guildModal.transform, "GUILD  •  CLAN HALL", 0.015f, 0.89f, 0.985f, 0.975f);
            AttachWindowDrag(hdr, _guildModal);
            CreateThemedButton(_guildModal.transform, "X", 0.915f, 0.90f, 0.975f, 0.968f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => _guildModal.SetActive(false));

            string[] tabs = { "INFO & MEMBERS", "DIRECTORY", "BANK & LOG" };
            string[] keys = { "info", "dir", "bank" };
            for (int i = 0; i < 3; i++)
            {
                string k = keys[i];
                float x0 = 0.025f + i * 0.32f;
                var tb = CreateThemedButton(_guildModal.transform, tabs[i], x0, 0.79f, x0 + 0.305f, 0.875f,
                    i == 0 ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite,
                    i == 0 ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, out _, 11);
                _guildTabImgs[i] = tb.GetComponent<Image>();
                tb.onClick.AddListener(() =>
                {
                    _guildTab = k;
                    if (k == "dir") _ws?.SendGuildQueryDirectory(_guildDirPage);
                    if (k == "bank") { _ws?.SendGuildBankOpen("npc_ch_warehouse"); _ws?.SendGuildQueryLog(0); }
                    RefreshGuildModal();
                });
            }

            _guildBody = CreateOrnateSlot("GuildBody", _guildModal.transform, 0.025f, 0.04f, 0.975f, 0.772f, false).GetComponent<RectTransform>();
            _guildModal.SetActive(false);
        }

        private void ToggleGuildModal()
        {
            if (_guildModal == null) return;
            bool next = !_guildModal.activeSelf;
            CloseOtherModals(next ? _guildModal : null);
            _guildModal.SetActive(next);
            if (next)
            {
                _guildModal.transform.SetAsLastSibling();
                if (_guildTab == "dir") _ws?.SendGuildQueryDirectory(_guildDirPage);
                RefreshGuildModal();
            }
        }

        private void RefreshGuildModal()
        {
            foreach (var g in _guildDynamic) Destroy(g);
            _guildDynamic.Clear();
            if (_world == null || _guildBody == null) return;

            string[] keys = { "info", "dir", "bank" };
            for (int i = 0; i < 3; i++)
                if (_guildTabImgs[i] != null)
                    _guildTabImgs[i].sprite = _guildTab == keys[i] ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;

            if (_guildTab == "dir")
            {
                var info = CreateNormText(_guildBody, $"Guild Directory ({_world.GuildDirTotal})", 0.03f, 0.90f, 0.70f, 0.98f, 12, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold);
                _guildDynamic.Add(info.gameObject);
                var refBtn = CreateThemedButton(_guildBody, "REFRESH", 0.75f, 0.90f, 0.97f, 0.98f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10);
                refBtn.onClick.AddListener(() => _ws?.SendGuildQueryDirectory(_guildDirPage));
                _guildDynamic.Add(refBtn.gameObject);

                var rows = _world.GuildDirRows;
                for (int i = 0; i < rows.Count && i < 6; i++)
                {
                    var r = rows[i];
                    float y1 = 0.875f - i * 0.125f;
                    var row = CreateOrnateSlot($"GD_{i}", _guildBody, 0.02f, y1 - 0.112f, 0.98f, y1, false);
                    CreateNormText(row.transform, $"<color=#f5d67a>{r.name}</color>  Lv.{r.level}  •  Master: {r.masterName}\nMembers: {r.memberCount}/{r.memberCap}  •  Rating: {r.rating}",
                        0.03f, 0.08f, 0.72f, 0.92f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Normal, 8, 13).supportRichText = true;
                    string gid = r.id;
                    if (_world.CurrentGuild == null)
                    {
                        CreateThemedButton(row.transform, r.applied ? "APPLIED" : "APPLY", 0.75f, 0.16f, 0.96f, 0.84f,
                            r.applied ? SilkroadTheme.DarkButtonSprite : SilkroadTheme.GoldButtonSprite,
                            r.applied ? SilkroadTheme.MutedText : new Color(0.10f, 0.07f, 0.03f), out _, 10)
                            .onClick.AddListener(() => { if (!r.applied) _ws?.SendGuildApply(gid); });
                    }
                    _guildDynamic.Add(row);
                }
                var prev = CreateThemedButton(_guildBody, "▲ PREV", 0.04f, 0.02f, 0.28f, 0.10f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10);
                prev.onClick.AddListener(() => { if (_guildDirPage > 0) { _guildDirPage--; _ws?.SendGuildQueryDirectory(_guildDirPage); } });
                var next = CreateThemedButton(_guildBody, "▼ NEXT", 0.72f, 0.02f, 0.96f, 0.10f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10);
                next.onClick.AddListener(() => { _guildDirPage++; _ws?.SendGuildQueryDirectory(_guildDirPage); });
                _guildDynamic.Add(prev.gameObject);
                _guildDynamic.Add(next.gameObject);
                return;
            }

            if (_guildTab == "bank")
            {
                if (_world.CurrentGuild == null)
                {
                    var noG = CreateNormText(_guildBody, "Join or create a guild to use Guild Bank & Log.", 0.08f, 0.35f, 0.92f, 0.65f, 13, SilkroadTheme.MutedText, TextAnchor.MiddleCenter);
                    _guildDynamic.Add(noG.gameObject);
                    return;
                }
                long bg = _world.GuildBank != null ? _world.GuildBank.gold : 0;
                int cap = _world.GuildBank != null ? _world.GuildBank.capacity : 0;
                var sum = CreateNormText(_guildBody, $"Guild Bank Gold: <color=#f5d67a>{bg:N0}</color>   •   Capacity: {cap} slots",
                    0.03f, 0.88f, 0.97f, 0.97f, 12, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold);
                sum.supportRichText = true;
                _guildDynamic.Add(sum.gameObject);

                _guildGoldInput = CreateNormInputField(_guildBody, "Gold Amount", false, 0.03f, 0.74f, 0.39f, 0.85f);
                var dep = CreateThemedButton(_guildBody, "DEPOSIT GOLD", 0.41f, 0.74f, 0.68f, 0.85f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 10);
                dep.onClick.AddListener(() =>
                {
                    if (long.TryParse(_guildGoldInput.text, out long amt) && amt > 0)
                        _ws?.SendGuildBankDepositGold("npc_ch_warehouse", amt);
                });
                var wdr = CreateThemedButton(_guildBody, "WITHDRAW GOLD", 0.70f, 0.74f, 0.97f, 0.85f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10);
                wdr.onClick.AddListener(() =>
                {
                    if (long.TryParse(_guildGoldInput.text, out long amt) && amt > 0)
                        _ws?.SendGuildBankWithdrawGold("npc_ch_warehouse", amt);
                });
                _guildDynamic.Add(_guildGoldInput.gameObject);
                _guildDynamic.Add(dep.gameObject);
                _guildDynamic.Add(wdr.gameObject);

                var logTitle = CreateNormText(_guildBody, "Recent Guild Log (requires Storage Keeper for bank ops)", 0.03f, 0.64f, 0.97f, 0.71f, 10, SilkroadTheme.MutedText, TextAnchor.MiddleLeft);
                _guildDynamic.Add(logTitle.gameObject);

                var logs = _world.GuildLogEntries;
                for (int i = 0; i < logs.Count && i < 6; i++)
                {
                    var le = logs[i];
                    float y1 = 0.62f - i * 0.095f;
                    string txt = $"• <color=#f5d67a>{le.actorName}</color> — {le.action}{(le.gold > 0 ? $" ({le.gold:N0}g)" : "")}{(!string.IsNullOrEmpty(le.itemDefId) ? $" [{GameCatalogs.GetItemDisplayName(le.itemDefId)} x{le.quantity}]" : "")}";
                    var lt = CreateNormText(_guildBody, txt, 0.03f, y1 - 0.088f, 0.97f, y1, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Normal, 8, 12);
                    lt.supportRichText = true;
                    _guildDynamic.Add(lt.gameObject);
                }
                return;
            }

            // TAB: INFO & MEMBERS
            if (_world.CurrentGuild == null)
            {
                var box = CreateOrnateSlot("CreateGuildBox", _guildBody, 0.14f, 0.24f, 0.86f, 0.76f, true);
                CreateNormText(box.transform, "CREATE A GUILD", 0.06f, 0.72f, 0.94f, 0.92f, 15, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold);
                CreateNormText(box.transform, "3–16 letters/digits (free to found!).\nOr open DIRECTORY to apply to an existing guild.", 0.08f, 0.50f, 0.92f, 0.72f, 11, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter);
                _guildCreateInput = CreateNormInputField(box.transform, "Guild Name", false, 0.10f, 0.28f, 0.90f, 0.46f);
                CreateThemedButton(box.transform, "CREATE GUILD", 0.22f, 0.07f, 0.78f, 0.23f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 13)
                    .onClick.AddListener(() =>
                    {
                        string nm = _guildCreateInput != null ? _guildCreateInput.text.Trim() : string.Empty;
                        if (nm.Length < 3 || nm.Length > 16) { ShowToast("Guild name must be 3–16 chars"); return; }
                        _ws?.SendGuildCreate(nm);
                    });
                _guildDynamic.Add(box);
                return;
            }

            var gInfo = _world.CurrentGuild;
            string xpStr = gInfo.nextLevelXp > 0 ? $"{gInfo.xp:N0} / {gInfo.nextLevelXp:N0}" : "MAX";
            bool isMaster = gInfo.masterId == _world.SelfCharId;

            var left = CreateOrnateSlot("GLeft", _guildBody, 0.02f, 0.03f, 0.37f, 0.97f, true);
            CreateNormText(left.transform,
                $"<color=#f5d67a><b>{gInfo.name}</b></color>\nLv.{gInfo.level}  •  Rating: {gInfo.rating}\nGP/XP: {xpStr}\nMembers: {_world.GuildMembers.Count}/{gInfo.memberCap}\n\nNotice:\n<color=#e8e0c8>{(string.IsNullOrEmpty(gInfo.notice) ? "(No notice)" : gInfo.notice)}</color>",
                0.06f, 0.42f, 0.94f, 0.96f, 11, SilkroadTheme.IvoryText, TextAnchor.UpperLeft, FontStyle.Normal, 8, 13).supportRichText = true;

            _guildNoticeInput = CreateNormInputField(left.transform, "New notice...", false, 0.06f, 0.28f, 0.94f, 0.40f);
            CreateThemedButton(left.transform, "SET NOTICE", 0.06f, 0.16f, 0.48f, 0.26f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 9)
                .onClick.AddListener(() => { _ws?.SendGuildNotice(_guildNoticeInput.text.Trim()); ShowToast("Updated guild notice"); });
            CreateThemedButton(left.transform, "INVITE TGT", 0.52f, 0.16f, 0.94f, 0.26f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 9)
                .onClick.AddListener(() =>
                {
                    var tgt = _world.SelectedTarget;
                    if (tgt != null && tgt.Kind == "player") { _ws?.SendGuildInvite(tgt.Id); ShowToast($"Invited {tgt.Name} to guild"); }
                    else ShowToast("Target a player first");
                });
            CreateThemedButton(left.transform, isMaster ? "DISBAND" : "LEAVE GUILD", 0.06f, 0.04f, 0.94f, 0.14f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 10)
                .onClick.AddListener(() => { if (isMaster) _ws?.SendGuildDisband(); else _ws?.SendGuildLeave(); });
            _guildDynamic.Add(left);

            var right = CreateOrnateSlot("GRight", _guildBody, 0.39f, 0.03f, 0.98f, 0.97f, false);
            var mems = _world.GuildMembers;
            const int perPage = 6;
            int maxP = Mathf.Max(0, (mems.Count - 1) / perPage);
            _guildPage = Mathf.Clamp(_guildPage, 0, maxP);
            int start = _guildPage * perPage;
            int end = Mathf.Min(mems.Count, start + perPage);
            for (int i = start; i < end; i++)
            {
                var m = mems[i];
                int ri = i - start;
                float y1 = 0.96f - ri * 0.135f;
                var row = CreateOrnateSlot($"GM_{i}", right.transform, 0.025f, y1 - 0.122f, 0.975f, y1, false);
                string dot = m.online ? "<color=#55f078>●</color>" : "<color=#777>●</color>";
                CreateNormText(row.transform, $"{dot} <b>{m.name}</b>  Lv.{m.level}  <color=#f5d67a>[{m.rank}]</color>  •  XP {m.contributedXp:N0}",
                    0.03f, 0.08f, 0.72f, 0.92f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Normal, 7, 12).supportRichText = true;
                if (isMaster && m.charId != _world.SelfCharId)
                {
                    string cid = m.charId;
                    CreateThemedButton(row.transform, "KICK", 0.75f, 0.16f, 0.97f, 0.84f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 9)
                        .onClick.AddListener(() => _ws?.SendGuildKick(cid));
                }
            }
            CreateThemedButton(right.transform, "▲ PREV", 0.04f, 0.02f, 0.34f, 0.11f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 9)
                .onClick.AddListener(() => { if (_guildPage > 0) { _guildPage--; RefreshGuildModal(); } });
            CreateThemedButton(right.transform, "▼ NEXT", 0.66f, 0.02f, 0.96f, 0.11f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 9)
                .onClick.AddListener(() => { if (_guildPage < maxP) { _guildPage++; RefreshGuildModal(); } });
            _guildDynamic.Add(right);
        }

        #endregion

        #region 2. Party Modal (party.*) + Compact Left-Side Party HP Bars

        private void BuildPartyModal()
        {
            _partyModal = CreateOrnatePanel("PartyModal", _modalCanvasRoot, 0.21f, 0.16f, 0.79f, 0.84f, true);
            var hdr = CreateOrnateHeader(_partyModal.transform, "PARTY  •  MATCHING", 0.015f, 0.89f, 0.985f, 0.975f);
            AttachWindowDrag(hdr, _partyModal);
            CreateThemedButton(_partyModal.transform, "X", 0.915f, 0.90f, 0.975f, 0.968f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => { _ws?.SendPartyMatchUnsub(); _partyModal.SetActive(false); });

            string[] tabs = { "MY PARTY", "PARTY MATCHING" };
            string[] keys = { "party", "match" };
            for (int i = 0; i < 2; i++)
            {
                string k = keys[i];
                float x0 = 0.025f + i * 0.485f;
                var tb = CreateThemedButton(_partyModal.transform, tabs[i], x0, 0.79f, x0 + 0.465f, 0.875f,
                    i == 0 ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite,
                    i == 0 ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, out _, 11);
                _partyTabImgs[i] = tb.GetComponent<Image>();
                tb.onClick.AddListener(() =>
                {
                    _partyTab = k;
                    if (k == "match") _ws?.SendPartyMatchSub();
                    else _ws?.SendPartyMatchUnsub();
                    RefreshPartyModal();
                });
            }

            _partyBody = CreateOrnateSlot("PartyBody", _partyModal.transform, 0.025f, 0.04f, 0.975f, 0.772f, false).GetComponent<RectTransform>();
            _partyModal.SetActive(false);
        }

        private void BuildPartyHudStrip()
        {
            // Left-edge compact vertical Party HP/MP strip strictly below Hero + Pet portrait
            _partyHudRoot = CreateNormBox("PartyHudStrip", _staticHudRoot, 0.010f, 0.36f, 0.165f, 0.675f, Color.clear);
            _partyHudRoot.GetComponent<Image>().raycastTarget = false;
            _partyHudRoot.SetActive(false);
        }

        private void RefreshPartyHudStrip()
        {
            foreach (var g in _partyHudDynamic) Destroy(g);
            _partyHudDynamic.Clear();
            if (_partyHudRoot == null || _world?.CurrentParty?.members == null) return;
            var mems = _world.CurrentParty.members;
            int shown = 0;
            for (int i = 0; i < mems.Length && shown < 5; i++)
            {
                var m = mems[i];
                if (m == null || m.charId == _world.SelfCharId) continue;
                float y1 = 0.98f - shown * 0.195f;
                var card = CreateNormBox($"PM_{i}", _partyHudRoot.transform, 0f, y1 - 0.175f, 1f, y1, new Color(0.11f, 0.086f, 0.06f, 0.86f));
                card.GetComponent<Image>().sprite = SilkroadTheme.TranslucentPillSprite;
                card.GetComponent<Image>().type = Image.Type.Sliced;
                card.GetComponent<Image>().raycastTarget = false;
                var nm = CreateNormText(card.transform, $"{(m.charId == _world.CurrentParty.leaderCharId ? "★ " : "")}{m.name} Lv.{m.level}",
                    0.06f, 0.48f, 0.94f, 0.95f, 9, m.dead || m.linkdead ? SilkroadTheme.MutedText : SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 6, 11);
                SilkroadTheme.ApplyHudTextStyle(nm, true);
                var (fill, _) = CreateNormBar(card.transform, SilkroadTheme.CrimsonHp, string.Empty, 0.06f, 0.14f, 0.94f, 0.44f);
                SetBarFill(fill, Mathf.Clamp01((float)m.hp / Mathf.Max(1, m.maxHp)));
                _partyHudDynamic.Add(card);
                shown++;
            }
        }

        private void TogglePartyModal()
        {
            if (_partyModal == null) return;
            bool next = !_partyModal.activeSelf;
            CloseOtherModals(next ? _partyModal : null);
            _partyModal.SetActive(next);
            if (next)
            {
                _partyModal.transform.SetAsLastSibling();
                if (_partyTab == "match") _ws?.SendPartyMatchSub();
                RefreshPartyModal();
            }
        }

        private void RefreshPartyModal()
        {
            foreach (var g in _partyDynamic) Destroy(g);
            _partyDynamic.Clear();
            if (_world == null || _partyBody == null) return;

            if (_partyTabImgs[0] != null) _partyTabImgs[0].sprite = _partyTab == "party" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;
            if (_partyTabImgs[1] != null) _partyTabImgs[1].sprite = _partyTab == "match" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;

            if (_partyTab == "match")
            {
                _partyMatchTitleInput = CreateNormInputField(_partyBody, "Party Match Title (e.g. Jangan Hunt)", false, 0.025f, 0.87f, 0.54f, 0.97f);
                var reg = CreateThemedButton(_partyBody, "REGISTER", 0.56f, 0.87f, 0.76f, 0.97f, SilkroadTheme.GoldButtonSprite, SilkroadTheme.IvoryText, out _, 10);
                reg.onClick.AddListener(() =>
                {
                    string ttl = string.IsNullOrEmpty(_partyMatchTitleInput.text) ? $"{_world.SelfName}'s Party" : _partyMatchTitleInput.text.Trim();
                    int minLv = Mathf.Max(1, _world.SelfLevel - 10);
                    int maxLv = Mathf.Min(200, _world.SelfLevel + 10);
                    if (_world.CurrentParty == null)
                    {
                        // Server requires being a Party Leader before party.match register!
                        _pendingPartyMatchReg = true;
                        _pendingPartyMatchTitle = ttl;
                        _pendingPartyMatchMinLv = minLv;
                        _pendingPartyMatchMaxLv = maxLv;
                        _ws?.SendPartyCreate(_partyExpShare, _partyItemShare);
                        ShowToast("Creating party & registering match...");
                    }
                    else if (_world.CurrentParty.leaderCharId != _world.SelfCharId)
                    {
                        ShowToast("Only the Party Leader can register");
                    }
                    else
                    {
                        _ws?.SendPartyMatchRegister(ttl, "both", minLv, maxLv);
                        _ws?.SendPartyMatchSub();
                        ShowToast("Party Matching registered!");
                    }
                });
                var unreg = CreateThemedButton(_partyBody, "REMOVE", 0.78f, 0.87f, 0.975f, 0.97f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.MutedText, out _, 10);
                unreg.onClick.AddListener(() => _ws?.SendPartyMatchUnregister());
                _partyDynamic.Add(_partyMatchTitleInput.gameObject);
                _partyDynamic.Add(reg.gameObject);
                _partyDynamic.Add(unreg.gameObject);

                var rows = _world.PartyMatchRows;
                const int perPage = 5;
                int maxP = Mathf.Max(0, (rows.Count - 1) / perPage);
                _partyMatchPage = Mathf.Clamp(_partyMatchPage, 0, maxP);
                int start = _partyMatchPage * perPage;
                int end = Mathf.Min(rows.Count, start + perPage);
                for (int i = start; i < end; i++)
                {
                    var r = rows[i];
                    int ri = i - start;
                    float y1 = 0.84f - ri * 0.145f;
                    var row = CreateOrnateSlot($"PMB_{i}", _partyBody, 0.025f, y1 - 0.130f, 0.975f, y1, false);
                    CreateNormText(row.transform, $"<color=#f5d67a>{r.title}</color> {(r.ltp ? "[LTP]" : "")}\nLeader: {r.leaderName}  •  Lv.{r.minLevel}-{r.maxLevel}  •  {r.memberCount}/{r.maxMembers}",
                        0.03f, 0.08f, 0.73f, 0.92f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Normal, 7, 13).supportRichText = true;
                    int mid = r.matchId;
                    bool applied = _world.PartyAppliedMatchId == mid;
                    CreateThemedButton(row.transform, applied ? "APPLIED" : "JOIN", 0.76f, 0.18f, 0.97f, 0.82f,
                        applied ? SilkroadTheme.DarkButtonSprite : SilkroadTheme.GoldButtonSprite,
                        applied ? SilkroadTheme.MutedText : new Color(0.10f, 0.07f, 0.03f), out _, 10)
                        .onClick.AddListener(() => { if (!applied) _ws?.SendPartyMatchApply(mid); });
                    _partyDynamic.Add(row);
                }
                var pv = CreateThemedButton(_partyBody, "▲ PREV", 0.04f, 0.02f, 0.30f, 0.10f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10);
                pv.onClick.AddListener(() => { if (_partyMatchPage > 0) { _partyMatchPage--; RefreshPartyModal(); } });
                var nx = CreateThemedButton(_partyBody, "▼ NEXT", 0.70f, 0.02f, 0.96f, 0.10f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10);
                nx.onClick.AddListener(() => { if (_partyMatchPage < maxP) { _partyMatchPage++; RefreshPartyModal(); } });
                _partyDynamic.Add(pv.gameObject);
                _partyDynamic.Add(nx.gameObject);
                return;
            }

            // TAB: MY PARTY
            if (_world.CurrentParty == null || _world.CurrentParty.members == null)
            {
                var box = CreateOrnateSlot("PartyCreate", _partyBody, 0.14f, 0.18f, 0.86f, 0.82f, true);
                CreateNormText(box.transform, "CREATE A PARTY", 0.06f, 0.76f, 0.94f, 0.94f, 15, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold);
                CreateThemedButton(box.transform, $"EXP SHARE: {(_partyExpShare ? "ON" : "OFF")}", 0.10f, 0.54f, 0.90f, 0.70f,
                    _partyExpShare ? SilkroadTheme.GoldButtonSprite : SilkroadTheme.DarkButtonSprite,
                    _partyExpShare ? new Color(0.10f, 0.07f, 0.03f) : SilkroadTheme.IvoryText, out _, 12)
                    .onClick.AddListener(() => { _partyExpShare = !_partyExpShare; RefreshPartyModal(); });
                CreateThemedButton(box.transform, $"ITEM SHARE: {(_partyItemShare ? "ON" : "OFF")}", 0.10f, 0.34f, 0.90f, 0.50f,
                    _partyItemShare ? SilkroadTheme.GoldButtonSprite : SilkroadTheme.DarkButtonSprite,
                    _partyItemShare ? new Color(0.10f, 0.07f, 0.03f) : SilkroadTheme.IvoryText, out _, 12)
                    .onClick.AddListener(() => { _partyItemShare = !_partyItemShare; RefreshPartyModal(); });
                CreateThemedButton(box.transform, (!_partyExpShare && !_partyItemShare) ? "CREATE LTP PARTY (+10% XP)" : "CREATE PARTY", 0.10f, 0.10f, 0.90f, 0.28f,
                    SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 12)
                    .onClick.AddListener(() => _ws?.SendPartyCreate(_partyExpShare, _partyItemShare));
                _partyDynamic.Add(box);
                return;
            }

            var p = _world.CurrentParty;
            bool isLeader = p.leaderCharId == _world.SelfCharId;
            var hdrBar = CreateNormText(_partyBody, $"Party {(p.expShare ? "EXP✓" : "EXP×")}  {(p.itemShare ? "ITEM✓" : "ITEM×")}  •  {p.members.Length} members",
                0.03f, 0.89f, 0.54f, 0.98f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold);
            _partyDynamic.Add(hdrBar.gameObject);
            var invBtn = CreateThemedButton(_partyBody, "INVITE TARGET", 0.55f, 0.89f, 0.77f, 0.98f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 9);
            invBtn.onClick.AddListener(() =>
            {
                var tgt = _world.SelectedTarget;
                if (tgt != null && tgt.Kind == "player") { _ws?.SendPartyInvite(tgt.Id); ShowToast($"Invited {tgt.Name}"); }
                else ShowToast("Target a player first");
            });
            var lvBtn = CreateThemedButton(_partyBody, "LEAVE", 0.79f, 0.89f, 0.97f, 0.98f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 10);
            lvBtn.onClick.AddListener(() => _ws?.SendPartyLeave());
            _partyDynamic.Add(invBtn.gameObject);
            _partyDynamic.Add(lvBtn.gameObject);

            for (int i = 0; i < p.members.Length && i < 8; i++)
            {
                var m = p.members[i];
                float y1 = 0.865f - i * 0.105f;
                var row = CreateOrnateSlot($"PMRow_{i}", _partyBody, 0.025f, y1 - 0.095f, 0.975f, y1, false);
                CreateNormText(row.transform, $"{(m.charId == p.leaderCharId ? "★ " : "")}{m.name}  Lv.{m.level}{(m.linkdead ? " (DC)" : "")}",
                    0.025f, 0.10f, 0.36f, 0.90f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold, 7, 12);
                var (hpF, _) = CreateNormBar(row.transform, SilkroadTheme.CrimsonHp, $"{m.hp}/{m.maxHp}", 0.37f, 0.20f, 0.67f, 0.80f);
                SetBarFill(hpF, Mathf.Clamp01((float)m.hp / Mathf.Max(1, m.maxHp)));
                if (isLeader && m.charId != _world.SelfCharId)
                {
                    string cid = m.charId;
                    CreateThemedButton(row.transform, "LEAD", 0.69f, 0.14f, 0.83f, 0.86f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 9)
                        .onClick.AddListener(() => _ws?.SendPartyLead(cid));
                    CreateThemedButton(row.transform, "KICK", 0.84f, 0.14f, 0.98f, 0.86f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 9)
                        .onClick.AddListener(() => _ws?.SendPartyKick(cid));
                }
                _partyDynamic.Add(row);
            }
        }

        #endregion

        #region 3. Trade Modal (trade.*)

        private void BuildTradeModal()
        {
            _tradeModal = CreateOrnatePanel("TradeModal", _modalCanvasRoot, 0.19f, 0.15f, 0.81f, 0.85f, true);
            var hdr = CreateOrnateHeader(_tradeModal.transform, "PLAYER TRADE", 0.015f, 0.89f, 0.985f, 0.975f);
            AttachWindowDrag(hdr, _tradeModal);
            CreateThemedButton(_tradeModal.transform, "X", 0.915f, 0.90f, 0.975f, 0.968f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => { if (_world?.ActiveTrade != null) _ws?.SendTradeCancel(); _tradeModal.SetActive(false); });

            _tradeBody = CreateOrnateSlot("TradeBody", _tradeModal.transform, 0.025f, 0.04f, 0.975f, 0.875f, false).GetComponent<RectTransform>();
            _tradeModal.SetActive(false);
        }

        private void ToggleTradeModal()
        {
            if (_tradeModal == null) return;
            bool next = !_tradeModal.activeSelf;
            CloseOtherModals(next ? _tradeModal : null);
            _tradeModal.SetActive(next);
            if (next) { _tradeModal.transform.SetAsLastSibling(); RefreshTradeModal(); }
        }

        private void RefreshTradeModal()
        {
            foreach (var g in _tradeDynamic) Destroy(g);
            _tradeDynamic.Clear();
            if (_world == null || _tradeBody == null) return;

            if (_world.ActiveTrade == null)
            {
                var box = CreateOrnateSlot("TradeReq", _tradeBody, 0.16f, 0.28f, 0.84f, 0.72f, true);
                var tgt = _world.SelectedTarget;
                string zn = (_world != null && !string.IsNullOrEmpty(_world.ZoneName) && _world.ZoneName != "Disconnected") ? _world.ZoneName : "this zone";
                string tLbl = (tgt != null && tgt.Kind == "player") ? $"Selected Player: <color=#f5d67a>{tgt.Name}</color>" : $"Target a nearby player in {zn} first.";
                CreateNormText(box.transform, $"<b>PLAYER-TO-PLAYER TRADE</b>\n\n{tLbl}", 0.06f, 0.40f, 0.94f, 0.90f, 13, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter).supportRichText = true;
                CreateThemedButton(box.transform, "REQUEST TRADE", 0.20f, 0.10f, 0.80f, 0.32f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 13)
                    .onClick.AddListener(() =>
                    {
                        var t = _world.SelectedTarget;
                        if (t != null && t.Kind == "player") { _ws?.SendTradeRequest(t.Id); ShowToast($"Sent trade request to {t.Name}"); }
                        else ShowToast("Target a player first");
                    });
                _tradeDynamic.Add(box);
                return;
            }

            var tr = _world.ActiveTrade;
            bool selfApp = tr.self != null && tr.self.approved;
            bool otherApp = tr.other != null && tr.other.approved;
            int rev = tr.rev;

            // Left: Partner offer | Middle: My offer | Right: My Bag picker
            var pBox = CreateOrnateSlot("PartnerSide", _tradeBody, 0.015f, 0.15f, 0.32f, 0.97f, otherApp);
            CreateNormText(pBox.transform, $"{tr.partnerName} {(otherApp ? "<color=#55f078>[LOCKED]</color>" : "")}\nGold: <color=#f5d67a>{(tr.other != null ? tr.other.gold : 0):N0}</color>",
                0.04f, 0.84f, 0.96f, 0.98f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold).supportRichText = true;
            if (tr.other?.items != null)
            {
                for (int i = 0; i < tr.other.items.Length && i < 6; i++)
                {
                    var oi = tr.other.items[i]?.stack;
                    if (oi == null) continue;
                    float y1 = 0.81f - i * 0.125f;
                    CreateNormText(pBox.transform, $"• {GameCatalogs.GetItemDisplayName(oi.itemId)}{(oi.plus > 0 ? $" +{oi.plus}" : "")} x{Mathf.Max(1, oi.qty)}",
                        0.05f, y1 - 0.11f, 0.95f, y1, 9, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft);
                }
            }
            _tradeDynamic.Add(pBox);

            var sBox = CreateOrnateSlot("SelfSide", _tradeBody, 0.335f, 0.15f, 0.645f, 0.97f, selfApp);
            CreateNormText(sBox.transform, $"YOUR OFFER {(selfApp ? "<color=#55f078>[LOCKED]</color>" : "")}\nGold: <color=#f5d67a>{(tr.self != null ? tr.self.gold : 0):N0}</color>",
                0.04f, 0.84f, 0.96f, 0.98f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold).supportRichText = true;
            if (tr.self?.items != null)
            {
                for (int i = 0; i < tr.self.items.Length && i < 6; i++)
                {
                    var si = tr.self.items[i];
                    if (si?.stack == null) continue;
                    float y1 = 0.81f - i * 0.125f;
                    int bs = si.bagSlot;
                    var rr = CreateThemedButton(sBox.transform, $"{GameCatalogs.GetItemDisplayName(si.stack.itemId)} x{Mathf.Max(1, si.stack.qty)}  [X]",
                        0.04f, y1 - 0.11f, 0.96f, y1, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 8);
                    rr.onClick.AddListener(() => _ws?.SendTradeRetract(bs));
                }
            }
            _tradeDynamic.Add(sBox);

            var bBox = CreateOrnateSlot("TradeBag", _tradeBody, 0.66f, 0.15f, 0.985f, 0.97f, false);
            CreateNormText(bBox.transform, "TAP BAG ITEM TO OFFER", 0.04f, 0.90f, 0.96f, 0.98f, 9, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold);
            var bag = _world.InventoryBag;
            var filled = new List<int>();
            if (bag != null) for (int i = 0; i < bag.Length; i++) if (bag[i] != null && !string.IsNullOrEmpty(bag[i].itemId)) filled.Add(i);
            int maxP = Mathf.Max(0, (filled.Count - 1) / 6);
            _tradeBagPage = Mathf.Clamp(_tradeBagPage, 0, maxP);
            int start = _tradeBagPage * 6;
            for (int i = start; i < Mathf.Min(filled.Count, start + 6); i++)
            {
                int slot = filled[i];
                var it = bag[slot];
                float y1 = 0.88f - (i - start) * 0.125f;
                CreateThemedButton(bBox.transform, $"{GameCatalogs.GetItemDisplayName(it.itemId)} x{Mathf.Max(1, it.qty)}",
                    0.04f, y1 - 0.11f, 0.96f, y1, SilkroadTheme.DarkButtonSprite, SilkroadTheme.IvoryText, out _, 8)
                    .onClick.AddListener(() => _ws?.SendTradeOfferItem(slot, 999));
            }
            CreateThemedButton(bBox.transform, "▲", 0.06f, 0.02f, 0.46f, 0.11f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 9)
                .onClick.AddListener(() => { if (_tradeBagPage > 0) { _tradeBagPage--; RefreshTradeModal(); } });
            CreateThemedButton(bBox.transform, "▼", 0.54f, 0.02f, 0.94f, 0.11f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 9)
                .onClick.AddListener(() => { if (_tradeBagPage < maxP) { _tradeBagPage++; RefreshTradeModal(); } });
            _tradeDynamic.Add(bBox);

            // Bottom gold + 2-step APPROVE -> CONFIRM
            _tradeGoldInput = CreateNormInputField(_tradeBody, "Gold offer", false, 0.02f, 0.025f, 0.24f, 0.125f);
            var gBtn = CreateThemedButton(_tradeBody, "SET GOLD", 0.25f, 0.025f, 0.40f, 0.125f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10);
            gBtn.onClick.AddListener(() =>
            {
                if (long.TryParse(_tradeGoldInput.text, out long g) && g >= 0) _ws?.SendTradeSetGold(g);
            });
            var appBtn = CreateThemedButton(_tradeBody, selfApp ? "UNAPPROVE" : "1. APPROVE", 0.42f, 0.025f, 0.61f, 0.125f,
                selfApp ? SilkroadTheme.DarkButtonSprite : SilkroadTheme.GoldButtonSprite,
                selfApp ? SilkroadTheme.GoldBright : new Color(0.10f, 0.07f, 0.03f), out _, 10);
            appBtn.onClick.AddListener(() => { if (selfApp) _ws?.SendTradeUnapprove(); else _ws?.SendTradeApprove(rev); });
            var cfmBtn = CreateThemedButton(_tradeBody, "2. CONFIRM", 0.63f, 0.025f, 0.81f, 0.125f,
                (selfApp && otherApp) ? SilkroadTheme.GoldButtonSprite : SilkroadTheme.DarkButtonSprite,
                (selfApp && otherApp) ? new Color(0.10f, 0.07f, 0.03f) : SilkroadTheme.MutedText, out _, 10);
            cfmBtn.onClick.AddListener(() => { if (selfApp && otherApp) _ws?.SendTradeConfirm(rev); });
            var canBtn = CreateThemedButton(_tradeBody, "CANCEL", 0.83f, 0.025f, 0.98f, 0.125f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 10);
            canBtn.onClick.AddListener(() => _ws?.SendTradeCancel());
            _tradeDynamic.Add(_tradeGoldInput.gameObject);
            _tradeDynamic.Add(gBtn.gameObject);
            _tradeDynamic.Add(appBtn.gameObject);
            _tradeDynamic.Add(cfmBtn.gameObject);
            _tradeDynamic.Add(canBtn.gameObject);
        }

        #endregion

        #region 4. Stall / Player Shop Modal (stall.*)

        private void BuildStallModal()
        {
            _stallModal = CreateOrnatePanel("StallModal", _modalCanvasRoot, 0.19f, 0.14f, 0.81f, 0.86f, true);
            var hdr = CreateOrnateHeader(_stallModal.transform, "STALL  •  PLAYER MARKET", 0.015f, 0.89f, 0.985f, 0.975f);
            AttachWindowDrag(hdr, _stallModal);
            CreateThemedButton(_stallModal.transform, "-", 0.855f, 0.90f, 0.910f, 0.968f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 14)
                .onClick.AddListener(() =>
                {
                    // Minimize ONLY: keeps OwnStall, seated 3D character, stall prop, & signboard live!
                    _stallModal.SetActive(false);
                    if (_world?.OwnStall != null) ShowToast("Stall minimized — tap your stall or STALL icon to reopen");
                });
            CreateThemedButton(_stallModal.transform, "X", 0.915f, 0.90f, 0.975f, 0.968f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() =>
                {
                    if (_world?.ViewingStall != null) _ws?.SendStallLeave();
                    _stallModal.SetActive(false);
                    if (_world?.OwnStall != null) ShowToast("Stall stays open — tap your stall or STALL icon to reopen");
                });

            string[] tabs = { "MY STALL", "BROWSE STALLS" };
            string[] keys = { "own", "browse" };
            for (int i = 0; i < 2; i++)
            {
                string k = keys[i];
                float x0 = 0.025f + i * 0.485f;
                var tb = CreateThemedButton(_stallModal.transform, tabs[i], x0, 0.79f, x0 + 0.465f, 0.875f,
                    i == 0 ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite,
                    i == 0 ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, out _, 11);
                _stallTabImgs[i] = tb.GetComponent<Image>();
                tb.onClick.AddListener(() => { _stallTab = k; RefreshStallModal(); });
            }

            _stallBody = CreateOrnateSlot("StallBody", _stallModal.transform, 0.025f, 0.04f, 0.975f, 0.772f, false).GetComponent<RectTransform>();
            _stallModal.SetActive(false);
        }

        private void ToggleStallModal()
        {
            if (_stallModal == null) return;
            bool next = !_stallModal.activeSelf;
            CloseOtherModals(next ? _stallModal : null);
            _stallModal.SetActive(next);
            if (next) { _stallModal.transform.SetAsLastSibling(); RefreshStallModal(); }
        }

        private void RefreshStallModal()
        {
            foreach (var g in _stallDynamic) Destroy(g);
            _stallDynamic.Clear();
            if (_world == null || _stallBody == null) return;

            if (_stallTabImgs[0] != null) _stallTabImgs[0].sprite = _stallTab == "own" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;
            if (_stallTabImgs[1] != null) _stallTabImgs[1].sprite = _stallTab == "browse" ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;

            if (_stallTab == "browse")
            {
                if (_world.ViewingStall != null)
                {
                    var vs = _world.ViewingStall;
                    var t = CreateNormText(_stallBody, $"<color=#f5d67a><b>{vs.title}</b></color> — by {vs.ownerName}  •  Gold: {_world.GetDisplayGold():N0}",
                        0.03f, 0.89f, 0.76f, 0.98f, 11, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold);
                    t.supportRichText = true;
                    _stallDynamic.Add(t.gameObject);
                    var lv = CreateThemedButton(_stallBody, "LEAVE STALL", 0.78f, 0.89f, 0.97f, 0.98f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 9);
                    lv.onClick.AddListener(() => _ws?.SendStallLeave());
                    _stallDynamic.Add(lv.gameObject);

                    if (vs.listings != null)
                    {
                        for (int i = 0; i < vs.listings.Length && i < 6; i++)
                        {
                            var li = vs.listings[i];
                            float y1 = 0.86f - i * 0.135f;
                            var row = CreateOrnateSlot($"SV_{i}", _stallBody, 0.025f, y1 - 0.122f, 0.975f, y1, false);
                            var rowImg = row.GetComponent<Image>();
                            if (SilkroadTheme.StallSlotWideSprite != null) { rowImg.sprite = SilkroadTheme.StallSlotWideSprite; rowImg.type = Image.Type.Sliced; rowImg.color = Color.white; }
                            var icoBox = CreateNormBox("Ico", row.transform, 0.015f, 0.12f, 0.085f, 0.88f, Color.clear).GetComponent<Image>();
                            icoBox.preserveAspect = true;
                            if (li.item != null) ApplyIconAsync(icoBox, GameCatalogs.ResolveItemIconPath(li.item.itemId, _world.SelfGender), null);
                            string nm = li.item != null ? $"{GameCatalogs.GetItemDisplayName(li.item.itemId)}{(li.item.plus > 0 ? $" +{li.item.plus}" : "")}" : "Item";
                            CreateNormText(row.transform, $"{nm} x{Mathf.Max(1, li.qty)}  —  <color=#f5d67a>{li.price:N0} Gold</color>",
                                0.095f, 0.10f, 0.74f, 0.90f, 11, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Bold).supportRichText = true;
                            if (li.item != null)
                            {
                                var tipItem = li.item;
                                var tipBtn = row.AddComponent<Button>(); tipBtn.targetGraphic = rowImg; rowImg.raycastTarget = true;
                                long liPrice = li.price; int ownIdTip = vs.ownerId; int bsTip = li.bagSlot;
                                tipBtn.onClick.AddListener(() => ShowItemTooltip(tipItem, tipItem.itemId, vs.title, "BUY", () => _ws?.SendStallBuy(ownIdTip, bsTip), priceGold: liPrice));
                            }
                            int ownerId = vs.ownerId;
                            int bs = li.bagSlot;
                            CreateThemedButton(row.transform, "BUY", 0.77f, 0.16f, 0.96f, 0.84f, SilkroadTheme.GoldButtonSprite, SilkroadTheme.IvoryText, out _, 10)
                                .onClick.AddListener(() => _ws?.SendStallBuy(ownerId, bs));
                            _stallDynamic.Add(row);
                        }
                    }
                    return;
                }

                // Nearby player stalls
                var boards = new List<(int id, string name, string title)>();
                foreach (var kv in _world.StallBoards)
                {
                    string owner = _world.Entities.TryGetValue(kv.Key, out var ent) ? ent.Name : $"Player #{kv.Key}";
                    boards.Add((kv.Key, owner, kv.Value.title));
                }
                if (boards.Count == 0)
                {
                    string znStall = (_world != null && !string.IsNullOrEmpty(_world.ZoneName) && _world.ZoneName != "Disconnected") ? _world.ZoneName : "this zone";
                    var emp = CreateNormText(_stallBody, $"No player stalls nearby in {znStall}.\nOpen your own stall in MY STALL (must be in town safe zone).",
                        0.08f, 0.35f, 0.92f, 0.65f, 12, SilkroadTheme.MutedText, TextAnchor.MiddleCenter);
                    _stallDynamic.Add(emp.gameObject);
                    return;
                }
                const int pp = 6;
                int mp = Mathf.Max(0, (boards.Count - 1) / pp);
                _stallBrowsePage = Mathf.Clamp(_stallBrowsePage, 0, mp);
                for (int i = _stallBrowsePage * pp; i < Mathf.Min(boards.Count, (_stallBrowsePage + 1) * pp); i++)
                {
                    var b = boards[i];
                    float y1 = 0.96f - (i - _stallBrowsePage * pp) * 0.135f;
                    var row = CreateOrnateSlot($"SB_{i}", _stallBody, 0.025f, y1 - 0.12f, 0.975f, y1, false);
                    CreateNormText(row.transform, $"<color=#f5d67a>{b.title}</color>  •  {b.name}", 0.03f, 0.10f, 0.74f, 0.90f, 11, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft).supportRichText = true;
                    int oid = b.id;
                    CreateThemedButton(row.transform, "ENTER", 0.77f, 0.16f, 0.96f, 0.84f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 10)
                        .onClick.AddListener(() => _ws?.SendStallEnter(oid));
                    _stallDynamic.Add(row);
                }
                return;
            }

            // TAB: MY STALL
            var own = _world.OwnStall;
            string curTitle = own != null ? own.title : $"{_world.SelfName}'s Shop";
            // Authentic vSRO Stall Title Icon + Raw Joymax Header Bar
            var sIco = CreateNormBox("StlIcon", _stallBody, 0.015f, 0.875f, 0.055f, 0.965f, Color.white).GetComponent<Image>();
            sIco.sprite = SilkroadTheme.StallTitleIconSprite;
            sIco.preserveAspect = true;
            _stallDynamic.Add(sIco.gameObject);
            _stallTitleInput = CreateNormInputField(_stallBody, "Stall Title (1–30)", false, 0.06f, 0.87f, 0.43f, 0.97f);
            _stallTitleInput.text = curTitle;
            _stallNoticeInput = CreateNormInputField(_stallBody, "Notice (optional)", false, 0.45f, 0.87f, 0.78f, 0.97f);
            _stallPriceInput = CreateNormInputField(_stallBody, "Price (Gold)", false, 0.80f, 0.87f, 0.98f, 0.97f);
            _stallPriceInput.text = "100000";
            _stallDynamic.Add(_stallTitleInput.gameObject);
            _stallDynamic.Add(_stallNoticeInput.gameObject);
            _stallDynamic.Add(_stallPriceInput.gameObject);

            var left = CreateOrnateSlot("StallDraft", _stallBody, 0.02f, 0.16f, 0.50f, 0.84f, own != null);
            CreateNormText(left.transform, own != null ? $"OPEN ({own.mode})  •  Earned: {own.earned:N0}g" : $"DRAFT LISTINGS ({_stallDraft.Count}/10)",
                0.04f, 0.89f, 0.96f, 0.98f, 10, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (own != null && own.listings != null)
            {
                for (int i = 0; i < own.listings.Length && i < 6; i++)
                {
                    var l = own.listings[i];
                    float y1 = 0.86f - i * 0.125f;
                    var rowBg = CreateOrnateSlot($"SO_{i}", left.transform, 0.03f, y1 - 0.115f, 0.97f, y1, false);
                    var rImg = rowBg.GetComponent<Image>();
                    if (SilkroadTheme.StallSlotSprite != null) { rImg.sprite = SilkroadTheme.StallSlotSprite; rImg.type = Image.Type.Sliced; rImg.color = Color.white; }
                    var si = CreateNormBox("Ico", rowBg.transform, 0.02f, 0.10f, 0.14f, 0.90f, Color.clear).GetComponent<Image>();
                    si.preserveAspect = true;
                    if (l.item != null) ApplyIconAsync(si, GameCatalogs.ResolveItemIconPath(l.item.itemId, _world.SelfGender), null);
                    CreateNormText(rowBg.transform, $"{(l.item != null ? GameCatalogs.GetItemDisplayName(l.item.itemId) : "Item")} x{l.qty} — <color=#f5d67a>{l.price:N0}g</color>",
                        0.15f, 0.08f, 0.97f, 0.92f, 9, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft).supportRichText = true;
                }
            }
            else
            {
                for (int i = 0; i < _stallDraft.Count && i < 6; i++)
                {
                    var d = _stallDraft[i];
                    float y1 = 0.86f - i * 0.125f;
                    int idx = i;
                    CreateThemedButton(left.transform, $"{GameCatalogs.GetItemDisplayName(d.itemId)} x{d.qty} • {d.price:N0}g  [X]",
                        0.04f, y1 - 0.11f, 0.96f, y1, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 8)
                        .onClick.AddListener(() => { _stallDraft.RemoveAt(idx); RefreshStallModal(); });
                }
            }
            _stallDynamic.Add(left);

            var right = CreateOrnateSlot("StallBag", _stallBody, 0.52f, 0.16f, 0.98f, 0.84f, false);
            CreateNormText(right.transform, "TAP BAG ITEM TO ADD (USES PRICE ↑)", 0.04f, 0.89f, 0.96f, 0.98f, 9, SilkroadTheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold);
            var bag = _world.InventoryBag;
            var filled = new List<int>();
            if (bag != null) for (int i = 0; i < bag.Length; i++) if (bag[i] != null && !string.IsNullOrEmpty(bag[i].itemId)) filled.Add(i);
            int maxP = Mathf.Max(0, (filled.Count - 1) / 5);
            _stallBagPage = Mathf.Clamp(_stallBagPage, 0, maxP);
            for (int i = _stallBagPage * 5; i < Mathf.Min(filled.Count, (_stallBagPage + 1) * 5); i++)
            {
                int slot = filled[i];
                var it = bag[slot];
                float y1 = 0.86f - (i - _stallBagPage * 5) * 0.14f;
                CreateThemedButton(right.transform, $"{GameCatalogs.GetItemDisplayName(it.itemId)} x{Mathf.Max(1, it.qty)}",
                    0.04f, y1 - 0.125f, 0.96f, y1, SilkroadTheme.DarkButtonSprite, SilkroadTheme.IvoryText, out _, 9)
                    .onClick.AddListener(() =>
                    {
                        if (_stallDraft.Count >= 10) { ShowToast("Max 10 stall items"); return; }
                        long pr = 100000;
                        long.TryParse(_stallPriceInput != null ? _stallPriceInput.text : "100000", out pr);
                        if (pr < 1) pr = 1;
                        bool single = GameCatalogs.IsEnhanceableEquipment(it.itemId);
                        _stallDraft.RemoveAll(x => x.bagSlot == slot);
                        _stallDraft.Add((slot, single ? 1 : Mathf.Max(1, it.qty), pr, it.itemId));
                        RefreshStallModal();
                    });
            }
            CreateThemedButton(right.transform, "▲ PREV", 0.05f, 0.02f, 0.46f, 0.12f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 9)
                .onClick.AddListener(() => { if (_stallBagPage > 0) { _stallBagPage--; RefreshStallModal(); } });
            CreateThemedButton(right.transform, "▼ NEXT", 0.54f, 0.02f, 0.95f, 0.12f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 9)
                .onClick.AddListener(() => { if (_stallBagPage < maxP) { _stallBagPage++; RefreshStallModal(); } });
            _stallDynamic.Add(right);

            if (own == null)
            {
                var opBtn = CreateThemedButton(_stallBody, "OPEN STALL (IN TOWN)", 0.18f, 0.025f, 0.62f, 0.125f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 12);
                opBtn.onClick.AddListener(() =>
                {
                    if (_stallDraft.Count == 0) { ShowToast("Add at least 1 item first"); return; }
                    var sb = new System.Text.StringBuilder("[");
                    for (int i = 0; i < _stallDraft.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        var d = _stallDraft[i];
                        sb.Append($"{{\"bagSlot\":{d.bagSlot},\"qty\":{d.qty},\"price\":{d.price}}}");
                    }
                    sb.Append(']');
                    _ws?.SendStallOpen(_stallTitleInput.text.Trim(), _stallNoticeInput.text.Trim(), 0, sb.ToString());
                });
                var clr = CreateThemedButton(_stallBody, "CLEAR", 0.66f, 0.025f, 0.84f, 0.125f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.MutedText, out _, 11);
                clr.onClick.AddListener(() => { _stallDraft.Clear(); RefreshStallModal(); });
                _stallDynamic.Add(opBtn.gameObject);
                _stallDynamic.Add(clr.gameObject);
            }
            else
            {
                var modBtn = CreateThemedButton(_stallBody, "APPLY CHANGES", 0.20f, 0.025f, 0.49f, 0.125f, SilkroadTheme.GoldButtonSprite, SilkroadTheme.IvoryText, out _, 11);
                modBtn.onClick.AddListener(() => { _ws?.SendStallModify(); ShowToast("Applying stall changes..."); });
                var clsBtn = CreateThemedButton(_stallBody, "CLOSE STALL", 0.52f, 0.025f, 0.78f, 0.125f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 11);
                clsBtn.onClick.AddListener(() => _ws?.SendStallClose());
                _stallDynamic.Add(modBtn.gameObject);
                _stallDynamic.Add(clsBtn.gameObject);
            }
        }

        #endregion

        #region 5. Quests Modal (quest.* — 81 Quests / 16 Dailies)

        private void BuildQuestsModal()
        {
            _questsModal = CreateOrnatePanel("QuestsModal", _modalCanvasRoot, 0.19f, 0.14f, 0.81f, 0.86f, true);
            var hdr = CreateOrnateHeader(_questsModal.transform, "QUEST LOG  •  MISSIONS", 0.015f, 0.89f, 0.985f, 0.975f);
            AttachWindowDrag(hdr, _questsModal);
            CreateThemedButton(_questsModal.transform, "X", 0.915f, 0.90f, 0.975f, 0.968f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _)
                .onClick.AddListener(() => _questsModal.SetActive(false));

            string[] tabs = { "ACTIVE", "AVAILABLE", "DAILY" };
            string[] keys = { "active", "avail", "daily" };
            for (int i = 0; i < 3; i++)
            {
                string k = keys[i];
                float x0 = 0.025f + i * 0.32f;
                var tb = CreateThemedButton(_questsModal.transform, tabs[i], x0, 0.79f, x0 + 0.305f, 0.875f,
                    i == 0 ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite,
                    i == 0 ? SilkroadTheme.GoldBright : SilkroadTheme.IvoryText, out _, 11);
                _questsTabImgs[i] = tb.GetComponent<Image>();
                tb.onClick.AddListener(() => { _questsTab = k; _questsPage = 0; RefreshQuestsModal(); });
            }

            _questsBody = CreateOrnateSlot("QuestsBody", _questsModal.transform, 0.025f, 0.04f, 0.975f, 0.772f, false).GetComponent<RectTransform>();
            _questsModal.SetActive(false);
        }

        private void ToggleQuestsModal()
        {
            if (_questsModal == null) return;
            bool next = !_questsModal.activeSelf;
            CloseOtherModals(next ? _questsModal : null);
            _questsModal.SetActive(next);
            if (next)
            {
                _ = GameCatalogs.EnsureQuestPreviewCatalogLoadedAsync(_cache);
                _questsModal.transform.SetAsLastSibling();
                RefreshQuestsModal();
            }
        }

        private void RefreshQuestsModal()
        {
            foreach (var g in _questsDynamic) Destroy(g);
            _questsDynamic.Clear();
            if (_world == null || _questsBody == null) return;

            string[] keys = { "active", "avail", "daily" };
            for (int i = 0; i < 3; i++)
                if (_questsTabImgs[i] != null)
                    _questsTabImgs[i].sprite = _questsTab == keys[i] ? SilkroadTheme.TabActiveSprite : SilkroadTheme.TabIdleSprite;

            var list = new List<(QuestDefDto def, QuestStateEntryDto st, bool previewOnly)>();
            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (_questsTab == "active")
            {
                for (int i = 0; i < _world.QuestStates.Count; i++)
                {
                    var s = _world.QuestStates[i];
                    if (s?.def != null && (s.state == "active" || s.state == "completed"))
                    { list.Add((s.def, s, false)); seenIds.Add(s.def.id); }
                }
            }
            else if (_questsTab == "avail")
            {
                for (int i = 0; i < _world.QuestCatalog.Count; i++)
                {
                    var d = _world.QuestCatalog[i];
                    if (d != null && d.repeat?.type != "cooldown")
                    { list.Add((d, null, false)); seenIds.Add(d.id); }
                }
                for (int i = 0; i < GameCatalogs.AllQuestPreviews.Count; i++)
                {
                    var pq = GameCatalogs.AllQuestPreviews[i];
                    if (pq == null || pq.repeatType == "cooldown" || seenIds.Contains(pq.id)) continue;
                    list.Add((new QuestDefDto
                    {
                        id = pq.id, title = pq.title, description = pq.description,
                        mobId = pq.mobId, mobName = pq.mobName, count = pq.count,
                        minLevel = pq.minLevel, maxLevel = pq.maxLevel,
                        rewards = new QuestRewardsDto { gold = pq.gold, xp = pq.xp, sp = pq.sp },
                        repeat = new QuestRepeatDto { type = pq.repeatType }
                    }, null, true));
                }
            }
            else // daily
            {
                for (int i = 0; i < _world.QuestCatalog.Count; i++)
                {
                    var d = _world.QuestCatalog[i];
                    if (d != null && d.repeat?.type == "cooldown")
                    { list.Add((d, null, false)); seenIds.Add(d.id); }
                }
                for (int i = 0; i < _world.QuestStates.Count; i++)
                {
                    var s = _world.QuestStates[i];
                    if (s?.def != null && s.def.repeat?.type == "cooldown" && (s.state == "active" || s.state == "completed"))
                    { list.Add((s.def, s, false)); seenIds.Add(s.def.id); }
                }
                for (int i = 0; i < GameCatalogs.AllQuestPreviews.Count; i++)
                {
                    var pq = GameCatalogs.AllQuestPreviews[i];
                    if (pq == null || pq.repeatType != "cooldown" || seenIds.Contains(pq.id)) continue;
                    list.Add((new QuestDefDto
                    {
                        id = pq.id, title = pq.title, description = pq.description,
                        mobId = pq.mobId, mobName = pq.mobName, count = pq.count,
                        minLevel = pq.minLevel, maxLevel = pq.maxLevel,
                        rewards = new QuestRewardsDto { gold = pq.gold, xp = pq.xp, sp = pq.sp },
                        repeat = new QuestRepeatDto { type = pq.repeatType }
                    }, null, true));
                }
            }

            const int perPage = 4;
            int maxP = Mathf.Max(0, (list.Count - 1) / perPage);
            _questsPage = Mathf.Clamp(_questsPage, 0, maxP);
            var cntLbl = CreateNormText(_questsBody, $"{_questsTab.ToUpperInvariant()} ({list.Count})  •  Page {_questsPage + 1}/{maxP + 1}",
                0.03f, 0.90f, 0.97f, 0.98f, 11, SilkroadTheme.GoldBright, TextAnchor.MiddleLeft, FontStyle.Bold);
            _questsDynamic.Add(cntLbl.gameObject);

            if (list.Count == 0)
            {
                var emp = CreateNormText(_questsBody, _questsTab == "active" ? "No active quests.\nOpen AVAILABLE or DAILY to accept one!" : "No quests available right now.",
                    0.08f, 0.30f, 0.92f, 0.70f, 13, SilkroadTheme.MutedText, TextAnchor.MiddleCenter);
                _questsDynamic.Add(emp.gameObject);
                return;
            }

            int start = _questsPage * perPage;
            int end = Mathf.Min(list.Count, start + perPage);
            for (int i = start; i < end; i++)
            {
                var item = list[i];
                var d = item.def;
                var st = item.st;
                int ri = i - start;
                float y1 = 0.88f - ri * 0.19f;
                var row = CreateOrnateSlot($"QRow_{i}", _questsBody, 0.025f, y1 - 0.175f, 0.975f, y1, st != null && st.state == "completed");

                long kills = st != null ? (st.units / QuestKillUnit) : 0;
                string prog = st != null ? $"<color=#7ef7a5>{kills}/{d.count}</color>" : $"Hunt {d.count}x";
                string rew = string.Empty;
                if (d.rewards != null)
                {
                    if (d.rewards.xp > 0) rew += $"EXP {d.rewards.xp:N0}  ";
                    if (d.rewards.sp > 0) rew += $"SP {d.rewards.sp:N0}  ";
                    if (d.rewards.gold > 0) rew += $"Gold {d.rewards.gold:N0}  ";
                    if (d.rewards.items != null && d.rewards.items.Length > 0)
                        rew += $"+{d.rewards.items[0].name} x{d.rewards.items[0].qty}";
                }

                CreateNormText(row.transform,
                    $"<color=#f5d67a><b>{d.title}</b></color>  (Lv.{d.minLevel}-{d.maxLevel})  •  {d.mobName} {prog}\n<color=#c8d0dc>Rewards: {rew}</color>",
                    0.025f, 0.08f, 0.72f, 0.92f, 10, SilkroadTheme.IvoryText, TextAnchor.MiddleLeft, FontStyle.Normal, 7, 13).supportRichText = true;

                string qid = d.id;
                if (item.previewOnly)
                {
                    CreateThemedButton(row.transform, $"Lv.{d.minLevel}-{d.maxLevel}", 0.74f, 0.20f, 0.97f, 0.80f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.MutedText, out _, 10)
                        .onClick.AddListener(() => ShowToast($"Requires Lv.{d.minLevel}-{d.maxLevel} (you are Lv.{_world.SelfLevel})"));
                }
                else if (st == null)
                {
                    CreateThemedButton(row.transform, "ACCEPT", 0.75f, 0.20f, 0.97f, 0.80f, SilkroadTheme.GoldButtonSprite, SilkroadTheme.IvoryText, out _, 11)
                        .onClick.AddListener(() => { _ws?.SendQuestAccept(qid); ShowToast($"Accepted: {d.title}"); });
                }
                else if (st.state == "completed")
                {
                    CreateThemedButton(row.transform, "CLAIM REWARD", 0.73f, 0.20f, 0.97f, 0.80f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 10)
                        .onClick.AddListener(() => { _ws?.SendQuestClaim(qid); ShowToast($"Claimed: {d.title}"); });
                }
                else
                {
                    CreateThemedButton(row.transform, "ABANDON", 0.75f, 0.20f, 0.97f, 0.80f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 10)
                        .onClick.AddListener(() => _ws?.SendQuestAbandon(qid));
                }
                _questsDynamic.Add(row);
            }

            var pv = CreateThemedButton(_questsBody, "▲ PREV", 0.04f, 0.02f, 0.30f, 0.10f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10);
            pv.onClick.AddListener(() => { if (_questsPage > 0) { _questsPage--; RefreshQuestsModal(); } });
            var nx = CreateThemedButton(_questsBody, "▼ NEXT", 0.70f, 0.02f, 0.96f, 0.10f, SilkroadTheme.DarkButtonSprite, SilkroadTheme.GoldBright, out _, 10);
            nx.onClick.AddListener(() => { if (_questsPage < maxP) { _questsPage++; RefreshQuestsModal(); } });
            _questsDynamic.Add(pv.gameObject);
            _questsDynamic.Add(nx.gameObject);
        }

        #endregion

        #region 6. Shared Accept / Decline Invite Popup

        private void BuildSocialInvitePopup()
        {
            _socialInvitePopup = CreateOrnatePanel("SocialInvitePopup", _modalCanvasRoot, 0.33f, 0.36f, 0.67f, 0.64f, true);
            var hdr = CreateOrnateHeader(_socialInvitePopup.transform, "INVITATION", 0.03f, 0.72f, 0.97f, 0.95f);
            _socialInviteTitle = hdr;
            AttachWindowDrag(hdr, _socialInvitePopup);
            _socialInviteBody = CreateNormText(_socialInvitePopup.transform, string.Empty, 0.06f, 0.30f, 0.94f, 0.68f, 12, SilkroadTheme.IvoryText, TextAnchor.MiddleCenter);
            _socialInviteBody.horizontalOverflow = HorizontalWrapMode.Wrap;

            CreateThemedButton(_socialInvitePopup.transform, "ACCEPT", 0.08f, 0.07f, 0.47f, 0.26f, SilkroadTheme.GoldButtonSprite, new Color(0.10f, 0.07f, 0.03f), out _, 11)
                .onClick.AddListener(() => RespondSocialInvite(true));
            CreateThemedButton(_socialInvitePopup.transform, "DECLINE", 0.53f, 0.07f, 0.92f, 0.26f, SilkroadTheme.RedButtonSprite, SilkroadTheme.IvoryText, out _, 11)
                .onClick.AddListener(() => RespondSocialInvite(false));
            _socialInvitePopup.SetActive(false);
        }

        private void RefreshSocialInvitePopup()
        {
            if (_socialInvitePopup == null || _world == null) return;
            if (_world.PendingTradeIncoming != null)
            {
                _socialInviteKind = "trade";
                _socialInviteTitle.text = "TRADE REQUEST";
                _socialInviteBody.text = $"{_world.PendingTradeIncoming.fromName} wants to trade with you.";
                _socialInvitePopup.SetActive(true);
                _socialInvitePopup.transform.SetAsLastSibling();
            }
            else if (_world.PendingPartyInvite != null)
            {
                _socialInviteKind = "party";
                _socialInviteTitle.text = "PARTY INVITE";
                _socialInviteBody.text = $"{_world.PendingPartyInvite.fromName} (Lv.{_world.PendingPartyInvite.fromLevel}) invited you to a party.";
                _socialInvitePopup.SetActive(true);
                _socialInvitePopup.transform.SetAsLastSibling();
            }
            else if (_world.PendingGuildInvite != null)
            {
                _socialInviteKind = "guild";
                _socialInviteTitle.text = "GUILD INVITE";
                _socialInviteBody.text = $"{_world.PendingGuildInvite.fromName} invited you to join '{_world.PendingGuildInvite.guildName}'.";
                _socialInvitePopup.SetActive(true);
                _socialInvitePopup.transform.SetAsLastSibling();
            }
            else if (_world.PendingPartyApplicant != null)
            {
                _socialInviteKind = "match";
                _socialInviteRefId = _world.PendingPartyApplicant.charId;
                _socialInviteTitle.text = "PARTY APPLICANT";
                _socialInviteBody.text = $"{_world.PendingPartyApplicant.name} (Lv.{_world.PendingPartyApplicant.level}) applied to your party.";
                _socialInvitePopup.SetActive(true);
                _socialInvitePopup.transform.SetAsLastSibling();
            }
            else
            {
                _socialInviteKind = string.Empty;
                _socialInvitePopup.SetActive(false);
            }
        }

        private void RespondSocialInvite(bool accept)
        {
            switch (_socialInviteKind)
            {
                case "trade": _ws?.SendTradeRespond(accept); _world?.ClearPendingTradeInvite(); break;
                case "party": _ws?.SendPartyRespond(accept); _world?.ClearPendingPartyInvite(); break;
                case "guild": _ws?.SendGuildRespond(accept); _world?.ClearPendingGuildInvite(); break;
                case "match": _ws?.SendPartyMatchApplyRespond(_socialInviteRefId, accept); _world?.ClearPendingPartyApplicant(); break;
            }
            _socialInvitePopup.SetActive(false);
        }

        #endregion
    }
}
