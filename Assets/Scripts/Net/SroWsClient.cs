using System;
using System.Text;
using Elsaidy.Sro.Core;
using NativeWebSocket;
using UnityEngine;

namespace Elsaidy.Sro.Net
{
    #region WebSocket DTOs

    [Serializable]
    public class HelloDto
    {
        public string worldId;
        public int proto;
        public double serverTime;
        public string requiredVersion;
    }

    [Serializable]
    public class AuthOkDto
    {
        public string charId;
        public string resumeToken;
    }

    [Serializable]
    public class DerivedStatsDto
    {
        public int maxHp;
        public int maxMp;
    }

    [Serializable]
    public class BlueOptDto
    {
        public int id;
        public float value;
    }

    [Serializable]
    public class InvItemDto
    {
        public string itemId;
        public int qty;
        public int plus;
        public int dur;
        public int maxDur;
        public BlueOptDto[] blues;
    }

    [Serializable]
    public class EquipSlotsDto
    {
        public InvItemDto weapon;
        public InvItemDto shield;
        public InvItemDto head;
        public InvItemDto shoulder;
        public InvItemDto chest;
        public InvItemDto gloves;
        public InvItemDto pants;
        public InvItemDto boots;
        public InvItemDto avatarDress;
        public InvItemDto avatarHat;
        public InvItemDto avatarAttach;
        public InvItemDto earring;
        public InvItemDto necklace;
        public InvItemDto ringL;
        public InvItemDto ringR;
    }

    [Serializable]
    public class InvUpdateDto
    {
        public long gold;
        public InvItemDto[] bag;
        public EquipSlotsDto equip;
        [NonSerialized] public bool hasGold;
    }

    [Serializable]
    public class PvpCapeUpdateDto { public int id; public string cape; }
    [Serializable]
    public class DuelIncomingDto { public int fromId; public string fromName; public int fromLevel; }
    [Serializable]
    public class DuelStartDto { public int aId; public int bId; public string aName; public string bName; public int countdownMs; }
    [Serializable]
    public class DuelEndDto { public int winnerId; public string winnerName; public int loserId; public string loserName; public string reason; }
    [Serializable]
    public class DuelDeclinedDto { public string byName; }
    [Serializable]
    public class InspectDataDto { public int id; public string name; public int level; public string guild; public string cape; public string style; public string gender; public EquipSlotsDto equip; }

    [Serializable]
    public class ChatRecvDto
    {
        public string ch;
        public string from;
        public string text;
        public string fromTier;
    }

    [Serializable]
    public class ChatPmDto
    {
        public string peer;
        public string kind;
        public string text;
        public string key;
    }

    [Serializable]
    public class MasteryEntryDto
    {
        public string masteryId;
        public string id;
        public int level;
    }

    [Serializable]
    public class MasteryUpdateDto
    {
        public string masteryId;
        public int level;
        public int sp;
    }

    [Serializable]
    public class SkillsUpdateDto
    {
        public string[] known;
        public int sp;
    }

    [Serializable]
    public class BuffDto
    {
        public string groupId;
        public string category;
        public double expiresAt;
    }

    [Serializable]
    public class BuffsUpdateDto
    {
        public int id;
        public BuffDto[] buffs;
    }

    [Serializable]
    public class SkillFireDto
    {
        public int id;
        public string skillId;
        public int targetId;
        public int flightMs;
    }

    [Serializable]
    public class EntityTeleportDto
    {
        public int id;
        public float x;
        public float z;
        public float y;
        public bool blink;
    }

    [Serializable]
    public class StatsBaseDto
    {
        public int str;
        public int @int;
        public int unspent;
    }

    [Serializable]
    public class ExchWalletDto
    {
        public long jadeUnits;
        public long jadeLockedUnits;
        public long gold;
        public string depositAddress;
    }

    [Serializable]
    public class ItemSlotRefDto
    {
        public string c;
        public int i;
    }

    [Serializable]
    public class ItemEnhancedDto
    {
        public ItemSlotRefDto target;
        public bool success;
        public int plus;
    }

    [Serializable]
    public class StoneAppliedDto
    {
        public ItemSlotRefDto target;
        public bool success;
        public string effect;
        public float value;
        public string mode;
    }

    [Serializable]
    public class BankSlotDto
    {
        public int slot;
        public InvItemDto stack;
    }

    [Serializable]
    public class BankItemsDto
    {
        public BankSlotDto[] slots;
        public int capacity;
    }

    [Serializable]
    public class PetSettingsDto
    {
        public bool grab = true;
        public string scope = "own";
        public bool gold = true;
        public bool equipment = true;
        public bool other = true;
    }

    [Serializable]
    public class PetStateDto
    {
        public bool active;
        public string petId;
        public int entityId;
        public int bagSlot;
        public double expiresAt;
        public PetSettingsDto settings;
    }

    [Serializable]
    public class GrowthPetStateDto
    {
        public bool active;
        public string petId;
        public int entityId;
        public int bagSlot;
        public int level;
        public long xp;
        public long xpToNext;
        public int hp;
        public int maxHp;
        public int hgp;
        public int hgpMax;
        public bool dead;
        public string mode;
    }

    [Serializable]
    public class MountInfoDto
    {
        public string modelKey;
        public int hp;
        public int maxHp;
    }

    [Serializable]
    public class MountUpdateDto
    {
        public int id;
        public MountInfoDto mount;
    }

    [Serializable]
    public class UniqueTimerDto
    {
        public string monsterId;
        public string zoneId;
        public bool live;
        public double spawnAtMs;
        public double totalMs;
        public float x;
        public float z;
        public int hp;
        public int maxHp;
    }

    [Serializable]
    public class UniqueTimersDto
    {
        public double serverTime;
        public UniqueTimerDto[] uniques;
    }

    [Serializable]
    public class UniqueBoardRowDto
    {
        public int rank;
        public string name;
        public int level;
        public int points;
    }

    [Serializable]
    public class UniqueBoardMeDto
    {
        public int rank;
        public int level;
        public int points;
    }

    [Serializable]
    public class UniqueBoardDto
    {
        public string kind;
        public string professionId;
        public UniqueBoardRowDto[] rows;
        public UniqueBoardMeDto me;
    }

    [Serializable]
    public class ReturnBeginDto
    {
        public float durationMs;
        public string kind;
    }

    [Serializable]
    public class ReviveOfferDto
    {
        public int offerId;
        public int casterId;
        public string casterName;
        public string skillId;
        public double expiresAt;
        public int hp;
        public int mp;
    }

    [Serializable]
    public class ReviveResultDto
    {
        public int id;
        public bool ok;
        public int hp;
        public int mp;
        public int casterId;
        public string skillId;
        public string reason;
    }

    [Serializable]
    public class SysNoticeParamsDto
    {
        public string name;
        public string killer;
        public string item;
        public int plus;
        public int qty;
        public long gold;
    }

    [Serializable]
    public class SysNoticeDto
    {
        public string key;
        public string text;
        public string display;
        public SysNoticeParamsDto @params;
    }

    [Serializable]
    public class StatsUpdateDto
    {
        public StatsBaseDto @base;
        public DerivedStatsDto derived;
        public int hp;
        public int mp;
    }

    [Serializable]
    public class SelfDto
    {
        public int entityId;
        public string charId;
        public string name;
        public string race;
        public string style;
        public string gender;
        public int level;
        public long xp;
        public long xpToNext;
        public long spExp;
        public int sp;
        public int statPoints;
        public int str;
        public int @int;
        public int hp;
        public int mp;
        public bool dead;
        public long gold;
        public long jade;
        public DerivedStatsDto derived;
        public InvUpdateDto inventory;
        public MasteryEntryDto[] masteries;
        public string[] knownSkills;
        public BuffDto[] buffs;
    }

    [Serializable]
    public class MovingDto
    {
        public float tx;
        public float tz;
        public float speed;
    }

    [Serializable]
    public class EntityDto
    {
        public int id;
        public string kind;
        public string modelKey;
        public string name;
        public float x;
        public float z;
        public float y;
        public float rotY;
        public int level;
        public int hp;
        public int maxHp;
        public bool dead;
        public string rarity;
        public string npcId;
        public string itemId;
        public int qty;
        public long gold;
        public MovingDto moving;
        public MountInfoDto mount;
        public string guild;
        public string cape;
        public StallBadgeDto stall;
    }

    [Serializable]
    public class ZoneInitDto
    {
        public string zoneId;
        public string zoneName;
        public string kind;
        public int tick;
        public double serverTime;
        public SelfDto self;
        public EntityDto[] entities;
    }

    [Serializable]
    public class ZoneTransferDto
    {
        public string zoneId;
        public string wsUrl;
        public string ticket;
    }

    [Serializable]
    public class StateDeltaDto
    {
        public EntityDto[] add;
        public int[] rem;
    }

    [Serializable]
    public class EntityMoveDto
    {
        public int id;
        public float fx;
        public float fz;
        public float fy;
        public float tx;
        public float tz;
        public float speed;
    }

    [Serializable]
    public class EntityStopDto
    {
        public int id;
        public float x;
        public float z;
        public float y;
    }

    [Serializable]
    public class EntityHpDto
    {
        public int id;
        public int hp;
        public int maxHp;
    }

    [Serializable]
    public class CombatEventDto
    {
        public int src;
        public int dst;
        public string kind;
        public string skillId;
        public int dmg;
        public int mp;
        public bool crit;
        public bool miss;
        public bool blocked;
        public bool parried;
        public int dstHp;
    }

    [Serializable]
    public class CombatDeathDto
    {
        public int id;
        public int killerId;
    }

    [Serializable]
    public class ErrDto
    {
        public string code;
        public string key;
        public string msg;
        public int q;
    }

    [Serializable]
    public class PongDto
    {
        public long t;
        public double serverTime;
    }

    // =================== Run #33: Guild / Party / Trade / Stall / Quests DTOs ===================

    [Serializable]
    public class GuildInfoDto
    {
        public string id;
        public string name;
        public int level;
        public int xp;
        public int nextLevelXp;
        public int rating;
        public string notice;
        public string masterId;
        public int memberCap;
    }

    [Serializable]
    public class GuildMemberDto
    {
        public string charId;
        public string name;
        public int level;
        public string rank;
        public int perms;
        public bool online;
        public int contributedXp;
        public string race;
    }

    [Serializable]
    public class GuildAppDto
    {
        public string charId;
        public string name;
        public int level;
        public double at;
    }

    [Serializable]
    public class GuildStateDto
    {
        public GuildInfoDto guild;
        public GuildMemberDto[] members;
        public int myPerms;
        public GuildAppDto[] applications;
        public bool hasGuild;
    }

    [Serializable]
    public class GuildInvitedDto
    {
        public string guildId;
        public string guildName;
        public string fromName;
        public double expiresAt;
    }

    [Serializable]
    public class GuildLeftDto
    {
        public string reason;
        public double penaltyUntil;
    }

    [Serializable]
    public class GuildBankStateDto
    {
        public long gold;
        public int capacity;
        public BankSlotDto[] items;
    }

    [Serializable]
    public class GuildDirRowDto
    {
        public string id;
        public string name;
        public int level;
        public int memberCount;
        public int memberCap;
        public int rating;
        public string masterName;
        public bool applied;
    }

    [Serializable]
    public class GuildDirectoryDto
    {
        public int page;
        public int total;
        public GuildDirRowDto[] guilds;
    }

    [Serializable]
    public class GuildLogEntryDto
    {
        public double at;
        public string actorName;
        public string action;
        public string itemDefId;
        public int quantity;
        public long gold;
    }

    [Serializable]
    public class GuildLogDto
    {
        public int page;
        public int total;
        public GuildLogEntryDto[] entries;
    }

    [Serializable]
    public class PartyMemberDto
    {
        public string charId;
        public string name;
        public int level;
        public int entityId;
        public string zoneId;
        public int x;
        public int z;
        public int hp;
        public int maxHp;
        public int mp;
        public int maxMp;
        public bool dead;
        public bool linkdead;
        public string style;
        public string race;
    }

    [Serializable]
    public class PartyUpdateDto
    {
        public string partyId;
        public string leaderCharId;
        public PartyMemberDto[] members;
        public bool expShare;
        public bool itemShare;
        public int matchId;
    }

    [Serializable]
    public class PartyInvitedDto
    {
        public string fromCharId;
        public string fromName;
        public int fromLevel;
        public int partySize;
        public int partyCap;
        public double expiresAt;
    }

    [Serializable]
    public class PartyLeftDto
    {
        public string reason;
    }

    [Serializable]
    public class PartyMatchRowDto
    {
        public int matchId;
        public string title;
        public string leaderName;
        public string raceReq;
        public int minLevel;
        public int maxLevel;
        public int memberCount;
        public int maxMembers;
        public bool expShare;
        public bool itemShare;
        public bool ltp;
    }

    [Serializable]
    public class PartyMatchBoardDto
    {
        public PartyMatchRowDto[] rows;
        public int appliedMatchId;
    }

    [Serializable]
    public class PartyApplicantDto
    {
        public string charId;
        public string name;
        public int level;
        public string race;
        public double expiresAt;
    }

    [Serializable]
    internal class PartyMatchAppWrapDto
    {
        public PartyApplicantDto applicant;
    }

    [Serializable]
    public class TradeIncomingDto
    {
        public int fromId;
        public string fromName;
    }

    [Serializable]
    public class TradeOfferItemDto
    {
        public int bagSlot;
        public InvItemDto stack;
    }

    [Serializable]
    public class TradeSideDto
    {
        public TradeOfferItemDto[] items;
        public long gold;
        public bool approved;
    }

    [Serializable]
    public class TradeUpdateDto
    {
        public int partnerId;
        public string partnerName;
        public int rev;
        public TradeSideDto self;
        public TradeSideDto other;
    }

    [Serializable]
    public class TradeCloseDto
    {
        public string reason;
    }

    [Serializable]
    public class StallListingDto
    {
        public int bagSlot;
        public InvItemDto item;
        public int qty;
        public long price;
    }

    [Serializable]
    public class StallLogDto
    {
        public string itemName;
        public int qty;
        public long price;
        public string buyer;
        public double at;
    }

    [Serializable]
    public class StallOwnInnerDto
    {
        public string mode;
        public string title;
        public string notice;
        public int color;
        public StallListingDto[] listings;
        public long earned;
        public StallLogDto[] log;
    }

    [Serializable]
    public class StallOwnDto
    {
        public StallOwnInnerDto stall;
        public bool hasStall;
    }

    [Serializable]
    public class StallViewDto
    {
        public int ownerId;
        public string ownerName;
        public string title;
        public string notice;
        public StallListingDto[] listings;
    }

    [Serializable]
    public class StallViewClosedDto
    {
        public int ownerId;
        public string reason;
    }

    [Serializable]
    public class StallBadgeDto
    {
        public string title;
        public int color;
    }

    [Serializable]
    public class StallBoardDto
    {
        public int id;
        public StallBadgeDto stall;
        public bool hasStall;
    }

    [Serializable]
    public class QuestRewardItemDto
    {
        public string itemDefId;
        public string name;
        public int qty;
    }

    [Serializable]
    public class QuestRewardsDto
    {
        public long gold;
        public long xp;
        public int sp;
        public QuestRewardItemDto[] items;
    }

    [Serializable]
    public class QuestRepeatDto
    {
        public string type;
        public float hours;
    }

    [Serializable]
    public class QuestDefDto
    {
        public string id;
        public string title;
        public string description;
        public string mobId;
        public string mobName;
        public int mobLevel;
        public int count;
        public int minLevel;
        public int maxLevel;
        public QuestRewardsDto rewards;
        public QuestRepeatDto repeat;
    }

    [Serializable]
    public class QuestStateEntryDto
    {
        public QuestDefDto def;
        public long units;
        public long targetUnits;
        public string state;
        public double cooldownUntil;
    }

    [Serializable]
    public class QuestCatalogDto
    {
        public QuestDefDto[] available;
    }

    [Serializable]
    public class QuestStateListDto
    {
        public QuestStateEntryDto[] mine;
    }

    [Serializable]
    public class QuestProgressDto
    {
        public string questId;
        public long units;
        public string state;
    }

    [Serializable]
    public class KickDto
    {
        public string reason;
    }

    [Serializable]
    internal class AuthTicketPayload
    {
        public string ticket;
        public int proto;
    }

    [Serializable]
    internal class AuthResumePayload
    {
        public string resumeToken;
        public int proto;
    }

    [Serializable]
    internal class MoveClickPayload
    {
        public float x;
        public float z;
    }

    [Serializable]
    internal class EntityIdPayload
    {
        public int id;
    }

    [Serializable]
    internal class PingPayload
    {
        public long t;
    }

    [Serializable]
    internal class ChatSendPayload
    {
        public string ch;
        public string text;
    }

    [Serializable]
    internal class ChatWhisperPayload
    {
        public string to;
        public string text;
    }

    [Serializable]
    internal class InvUsePayload
    {
        public int bagSlot;
    }

    [Serializable]
    internal class InvSlotRef
    {
        public string c;
        public int i;
    }

    [Serializable]
    internal class InvMovePayload
    {
        public InvSlotRef from;
        public InvSlotRef to;
    }

    [Serializable]
    internal class SkillCastPayload
    {
        public string groupId;
        public int targetId;
    }

    [Serializable]
    internal class MasteryRaisePayload
    {
        public string masteryId;
    }

    [Serializable]
    internal class SkillLearnPayload
    {
        public string skillId;
    }

    [Serializable]
    internal class MallBuyPayload
    {
        public string itemId;
    }

    [Serializable]
    internal class ShopBuyPayload
    {
        public string npcId;
        public string itemId;
        public int qty;
    }

    [Serializable]
    internal class ShopSellPayload
    {
        public string npcId;
        public int bagSlot;
        public int qty;
    }

    [Serializable]
    internal class TeleportUsePayload
    {
        public string teleporterId;
        public string destId;
    }

    [Serializable]
    internal class GroupIdPayload
    {
        public string groupId;
    }

    #endregion

    /// <summary>
    /// NativeWebSocket client implementing {t, d, q} JSON framing for Elsaidy SRO.
    /// Flow: hello -> auth -> auth.ok -> zone.init -> zone.ready.
    /// </summary>
    public class SroWsClient : MonoBehaviour
    {
        private const float PingIntervalSeconds = 3f;

        private WebSocket _ws;
        private string _pendingTicket;
        private string _resumeToken;
        private string _lastWsUrl;
        private int _seq;
        private float _pingTimer;
        private long _lastPingSentMs;
        private long _lastPingStartTicks;
        private volatile int _latestPingMs;
        private volatile bool _hasPing;
        private volatile int _pingPendingEvent;
        private double _emaPingMs;
        private readonly object _pingLock = new object();
        private bool _intentionalClose;

        public bool IsConnected => _ws != null && _ws.State == WebSocketState.Open;
        public bool IsAuthenticated { get; private set; }
        public string LastResumeToken => _resumeToken;
        public string LastWsUrl => _lastWsUrl;
        public int LatestPingMs => _latestPingMs;
        public int PingMs => _latestPingMs;
        public bool HasPing => _hasPing;
        public string StateLabel { get; private set; } = "Disconnected";

        public event Action OnConnected;
        public event Action<string> OnDisconnected;
        public event Action<int> OnPingUpdated;
        public event Action<HelloDto> OnHello;
        public event Action<AuthOkDto> OnAuthOk;
        public event Action<ZoneInitDto> OnZoneInit;
        public event Action<ZoneTransferDto> OnZoneTransfer;
        public event Action<StateDeltaDto> OnStateDelta;
        public event Action<EntityMoveDto> OnEntityMove;
        public event Action<EntityStopDto> OnEntityStop;
        public event Action<EntityHpDto> OnEntityHp;
        public event Action<CombatEventDto> OnCombatEvent;
        public event Action<CombatDeathDto> OnCombatDeath;
        public event Action<InvUpdateDto> OnInvUpdate;
        public event Action<MasteryUpdateDto> OnMasteryUpdate;
        public event Action<SkillsUpdateDto> OnSkillsUpdate;
        public event Action<BuffsUpdateDto> OnBuffsUpdate;
        public event Action<SkillFireDto> OnSkillFire;
        public event Action<EntityTeleportDto> OnEntityTeleport;
        public event Action<StatsUpdateDto> OnStatsUpdate;
        public event Action<ExchWalletDto> OnExchWallet;
        public event Action<ChatRecvDto> OnChatRecv;
        public event Action<ChatPmDto> OnChatPm;
        public event Action<ErrDto> OnServerError;
        public event Action<KickDto> OnKick;
        public event Action<ItemEnhancedDto> OnItemEnhanced;
        public event Action<StoneAppliedDto> OnStoneApplied;
        public event Action<BankItemsDto> OnBankItems;
        public event Action<PetStateDto> OnPetState;
        public event Action<GrowthPetStateDto> OnGrowthPetState;
        public event Action<MountUpdateDto> OnMountUpdate;
        public event Action<UniqueTimersDto> OnUniqueTimers;
        public event Action<UniqueBoardDto> OnUniqueBoard;
        public event Action<ReturnBeginDto> OnReturnBegin;
        public event Action OnReturnEnd;
        public event Action<int> OnFxReturnStart;
        public event Action<int, bool> OnFxReturnStop;
        public event Action<ReviveOfferDto> OnReviveOffer;
        public event Action<ReviveResultDto> OnReviveResult;
        public event Action<SysNoticeDto> OnSysNotice;
        // Run #33: Guild / Party / Trade / Stall / Quests
        public event Action<GuildStateDto> OnGuildState;
        public event Action<GuildInvitedDto> OnGuildInvited;
        public event Action<GuildLeftDto> OnGuildLeft;
        public event Action<GuildBankStateDto> OnGuildBankState;
        public event Action<GuildDirectoryDto> OnGuildDirectory;
        public event Action<GuildLogDto> OnGuildLog;
        public event Action<PartyInvitedDto> OnPartyInvited;
        public event Action<PartyUpdateDto> OnPartyUpdate;
        public event Action<PartyLeftDto> OnPartyLeft;
        public event Action<PartyMatchBoardDto> OnPartyMatchBoard;
        public event Action<PartyApplicantDto> OnPartyMatchApplication;
        public event Action<TradeIncomingDto> OnTradeIncoming;
        public event Action<TradeUpdateDto> OnTradeUpdate;
        public event Action<TradeCloseDto> OnTradeClose;
        public event Action<StallOwnDto> OnStallOwn;
        public event Action<StallViewDto> OnStallView;
        public event Action<StallViewClosedDto> OnStallViewClosed;
        public event Action<StallBoardDto> OnStallBoard;
        public event Action<QuestCatalogDto> OnQuestCatalog;
        public event Action<QuestStateListDto> OnQuestState;
        public event Action<QuestProgressDto> OnQuestProgress;
        // Run #42: PvP Cape, 1v1 Duel & Character Inspect
        public event Action<PvpCapeUpdateDto> OnPvpCapeUpdate;
        public event Action<DuelIncomingDto> OnDuelIncoming;
        public event Action<DuelStartDto> OnDuelStart;
        public event Action<DuelEndDto> OnDuelEnd;
        public event Action<DuelDeclinedDto> OnDuelDeclined;
        public event Action<InspectDataDto> OnCharInspectData;

        private void Update()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            _ws?.DispatchMessageQueue();
#endif
            if (_pingPendingEvent != 0)
            {
                _pingPendingEvent = 0;
                OnPingUpdated?.Invoke(_latestPingMs);
            }
            if (IsConnected && IsAuthenticated)
            {
                _pingTimer += Time.unscaledDeltaTime;
                if (_pingTimer >= PingIntervalSeconds)
                {
                    _pingTimer = 0f;
                    SendPingPacket();
                }
            }
        }

        private async void OnDestroy()
        {
            await CloseInternalAsync(true);
        }

        public async void ConnectWithTicket(string wsUrl, string ticket)
        {
            _pendingTicket = ticket;
            _resumeToken = null;
            await OpenSocketAsync(string.IsNullOrEmpty(wsUrl) ? ProtocolConfig.DefaultWsUrl : wsUrl);
        }

        public async void ReconnectWithResumeToken(string wsUrl, string resumeToken)
        {
            _pendingTicket = null;
            _resumeToken = resumeToken;
            await OpenSocketAsync(string.IsNullOrEmpty(wsUrl) ? ProtocolConfig.DefaultWsUrl : wsUrl);
        }

        public async void Disconnect()
        {
            await CloseInternalAsync(true);
        }

        private async System.Threading.Tasks.Task OpenSocketAsync(string wsUrl)
        {
            await CloseInternalAsync(true);

            _intentionalClose = false;
            IsAuthenticated = false;
            _pingTimer = 2.4f; // fire first ping shortly after auth
            _lastWsUrl = wsUrl;
            StateLabel = "Connecting";

            _ws = new WebSocket(wsUrl);

            _ws.OnOpen += () =>
            {
                StateLabel = "Connected";
                Debug.Log($"[SroWsClient] Connected to {wsUrl}");
                OnConnected?.Invoke();
            };

            _ws.OnMessage += bytes =>
            {
                if (bytes == null || bytes.Length == 0) return;
                long rxTicks = System.Diagnostics.Stopwatch.GetTimestamp();
                string json = Encoding.UTF8.GetString(bytes);
                if (json.Length < 120 && json.IndexOf("\"t\":\"pong\"", StringComparison.Ordinal) >= 0)
                    RecordPongRtt(rxTicks);
                HandleRawMessage(json);
            };

            _ws.OnError += errMsg =>
            {
                Debug.LogWarning($"[SroWsClient] Error: {errMsg}");
            };

            _ws.OnClose += closeCode =>
            {
                int code = (int)closeCode;
                IsAuthenticated = false;
                StateLabel = "Disconnected";
                string reason = code switch
                {
                    ProtocolConfig.CloseErrAuth => "ERR_AUTH (4001)",
                    ProtocolConfig.CloseErrVersion => "ERR_VERSION (4007)",
                    _ => $"Closed ({code})"
                };
                if (!_intentionalClose)
                {
                    Debug.Log($"[SroWsClient] Disconnected: {reason}");
                    OnDisconnected?.Invoke(reason);
                }
            };

            try
            {
                await _ws.Connect();
            }
            catch (Exception ex)
            {
                StateLabel = "Error";
                Debug.LogWarning($"[SroWsClient] Connect exception: {ex.Message}");
                OnDisconnected?.Invoke(ex.Message);
            }
        }

        private async System.Threading.Tasks.Task CloseInternalAsync(bool intentional)
        {
            _intentionalClose = intentional;
            IsAuthenticated = false;
            StateLabel = "Disconnected";

            if (_ws != null)
            {
                var old = _ws;
                _ws = null;
                try
                {
                    if (old.State == WebSocketState.Open || old.State == WebSocketState.Connecting)
                        await old.Close();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SroWsClient] Close warning: {ex.Message}");
                }
            }
        }

        #region Outgoing C2S Commands

        public int SendZoneReady() => SendRawEmpty(ProtocolConfig.MsgZoneReady);

        public int SendMoveClick(float x, float z) =>
            SendFrame(ProtocolConfig.MsgMoveClick, new MoveClickPayload { x = x, z = z });

        public int SendMoveStop() => SendRawEmpty(ProtocolConfig.MsgMoveStop);

        public int SendTargetSet(int entityId) =>
            SendFrame(ProtocolConfig.MsgTargetSet, new EntityIdPayload { id = entityId });

        public int SendTargetClear() => SendRawEmpty(ProtocolConfig.MsgTargetClear);

        public int SendCombatAttack(int entityId) =>
            SendFrame(ProtocolConfig.MsgCombatAttack, new EntityIdPayload { id = entityId });

        public int SendCombatStop() => SendRawEmpty(ProtocolConfig.MsgCombatStop);

        public int SendRespawnRequest() => SendRawEmpty(ProtocolConfig.MsgRespawnRequest);

        public int SendChat(string channel, string text) =>
            SendFrame("chat.send", new ChatSendPayload { ch = channel, text = text });

        public int SendWhisper(string toName, string text) =>
            SendFrame("chat.whisper", new ChatWhisperPayload { to = toName, text = text });

        public int SendInvUse(int bagSlot) =>
            SendFrame("inv.use", new InvUsePayload { bagSlot = bagSlot });

        public int SendInvMove(string fromContainer, int fromIdx, string toContainer, int toIdx) =>
            SendFrame("inv.move", new InvMovePayload
            {
                from = new InvSlotRef { c = fromContainer, i = fromIdx },
                to = new InvSlotRef { c = toContainer, i = toIdx }
            });

        public int SendLootPickup(int entityId) =>
            SendFrame("loot.pickup", new EntityIdPayload { id = entityId });

        public int SendSkillCast(string groupId, int targetId) =>
            SendFrame("skill.cast", new SkillCastPayload { groupId = groupId, targetId = targetId });

        public int SendMasteryRaise(string masteryId) =>
            SendFrame("mastery.raise", new MasteryRaisePayload { masteryId = masteryId });

        public int SendSkillLearn(string skillId) =>
            SendFrame("skill.learn", new SkillLearnPayload { skillId = skillId });

        public int SendMallBuy(string itemId) =>
            SendFrame("mall.buy", new MallBuyPayload { itemId = itemId });

        public int SendShopBuy(string npcId, string itemId, int qty = 1) =>
            SendFrame("shop.buy", new ShopBuyPayload { npcId = npcId, itemId = itemId, qty = Mathf.Clamp(qty, 1, 1000) });

        public int SendShopSell(string npcId, int bagSlot, int qty = 1) =>
            SendFrame("shop.sell", new ShopSellPayload { npcId = npcId, bagSlot = bagSlot, qty = Mathf.Clamp(qty, 1, 1000) });

        public int SendTeleportUse(string teleporterId, string destId) =>
            SendFrame("teleport.use", new TeleportUsePayload { teleporterId = teleporterId, destId = destId });

        public int SendTactionTeleport(string presetId) =>
            SendEnvelope("taction.teleport", $"{{\"presetId\":\"{EscapeJsonString(presetId ?? string.Empty)}\"}}");

        public int SendBuffCancel(string groupId) =>
            SendFrame("buff.cancel", new GroupIdPayload { groupId = groupId });

        public int SendExchOpen() => SendEnvelope("exch.open", "{}");
        public int SendExchClose() => SendEnvelope("exch.close", "{}");

        // Run #27: Alchemy (sistem_gelistirme.js)
        public int SendItemEnhance(int elixirBagSlot, string targetContainer, int targetSlot, int powderBagSlot = -1)
        {
            string tc = string.IsNullOrEmpty(targetContainer) ? "bag" : EscapeJsonString(targetContainer);
            string baseJson = $"{{\"elixir\":{{\"c\":\"bag\",\"i\":{elixirBagSlot}}},\"target\":{{\"c\":\"{tc}\",\"i\":{targetSlot}}}";
            if (powderBagSlot >= 0)
                baseJson += $",\"powder\":{{\"c\":\"bag\",\"i\":{powderBagSlot}}}";
            baseJson += "}";
            return SendEnvelope("item.enhance", baseJson);
        }

        public int SendStoneApply(string targetContainer, int targetSlot, int stoneBagSlot)
        {
            string tc = string.IsNullOrEmpty(targetContainer) ? "bag" : EscapeJsonString(targetContainer);
            return SendEnvelope("stone.apply",
                $"{{\"target\":{{\"c\":\"{tc}\",\"i\":{targetSlot}}},\"stone\":{{\"c\":\"bag\",\"i\":{stoneBagSlot}}}}}");
        }

        // Run #27: Storage / Warehouse (sistem_banka-depo.js)
        public int SendBankDepositItem(string npcId, int bagSlot, int qty = 999) =>
            SendEnvelope("bank.depositItem",
                $"{{\"npcId\":\"{EscapeJsonString(npcId)}\",\"bagSlot\":{bagSlot},\"qty\":{Mathf.Clamp(qty, 1, 1000)}}}");

        public int SendBankWithdrawItem(string npcId, int bankSlot, int qty = 999) =>
            SendEnvelope("bank.withdrawItem",
                $"{{\"npcId\":\"{EscapeJsonString(npcId)}\",\"bankSlot\":{bankSlot},\"qty\":{Mathf.Clamp(qty, 1, 1000)}}}");

        public int SendBankMoveItem(string npcId, int fromSlot, int toSlot) =>
            SendEnvelope("bank.moveItem",
                $"{{\"npcId\":\"{EscapeJsonString(npcId)}\",\"from\":{fromSlot},\"to\":{toSlot}}}");

        public int SendBankDepositGold(string npcId, long amount)
        {
            long a = amount < 1 ? 1 : (amount > 2000000000L ? 2000000000L : amount);
            return SendEnvelope("bank.depositGold",
                $"{{\"npcId\":\"{EscapeJsonString(npcId)}\",\"amount\":{a}}}");
        }

        public int SendBankWithdrawGold(string npcId, long amount)
        {
            long a = amount < 1 ? 1 : (amount > 2000000000L ? 2000000000L : amount);
            return SendEnvelope("bank.withdrawGold",
                $"{{\"npcId\":\"{EscapeJsonString(npcId)}\",\"amount\":{a}}}");
        }

        // Run #27: Pets & Mounts (sistem_binek-pet.js)
        public int SendPetSummon(int bagSlot) =>
            SendEnvelope("pet.summon", $"{{\"bagSlot\":{bagSlot}}}");

        public int SendPetDismiss() => SendEnvelope("pet.dismiss", "{}");

        public int SendPetSettings(PetSettingsDto settings)
        {
            if (settings == null) settings = new PetSettingsDto();
            string sc = settings.scope == "all" ? "all" : "own";
            return SendEnvelope("pet.settings",
                $"{{\"grab\":{(settings.grab ? "true" : "false")},\"scope\":\"{sc}\",\"gold\":{(settings.gold ? "true" : "false")},\"equipment\":{(settings.equipment ? "true" : "false")},\"other\":{(settings.other ? "true" : "false")}}}");
        }

        public int SendGrowthPetSummon(int bagSlot) =>
            SendEnvelope("gpet.summon", $"{{\"bagSlot\":{bagSlot}}}");

        public int SendGrowthPetDismiss() => SendEnvelope("gpet.dismiss", "{}");

        public int SendGrowthPetCommand(string op, int targetId = 0, string mode = null)
        {
            if (op == "attack")
                return SendEnvelope("gpet.command", $"{{\"op\":\"attack\",\"targetId\":{targetId}}}");
            if (op == "mode")
                return SendEnvelope("gpet.command", $"{{\"op\":\"mode\",\"mode\":\"{(mode == "defensive" ? "defensive" : "offensive")}\"}}");
            return SendEnvelope("gpet.command", "{\"op\":\"follow\"}");
        }

        public int SendMountUse(int bagSlot) =>
            SendEnvelope("mount.use", $"{{\"bagSlot\":{bagSlot}}}");

        public int SendMountDismount() => SendEnvelope("mount.dismount", "{}");

        // Run #27: Unique Bosses (sistem_dirilis-unique.js)
        public int SendUniqueOp(string op = "board") =>
            SendEnvelope("unique.op", $"{{\"op\":\"{EscapeJsonString(op)}\"}}");

        // Run #27: Return Scroll (sistem_donus-isinlanma.js)
        public int SendReturnStart() => SendEnvelope("return.start", "{}");
        public int SendReturnCancel() => SendEnvelope("return.cancel", "{}");

        // Run #27: Revive Offer Respond (sistem_yerinde-dirilis.js / sistem_dirilis-unique.js)
        public int SendReviveRespond(int offerId, bool accept) =>
            SendEnvelope("revive.respond", $"{{\"offerId\":{offerId},\"accept\":{(accept ? "true" : "false")}}}");

        private void SendPingPacket()
        {
            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            System.Threading.Interlocked.Exchange(ref _lastPingSentMs, nowMs);
            System.Threading.Interlocked.Exchange(ref _lastPingStartTicks, System.Diagnostics.Stopwatch.GetTimestamp());
            SendFrame(ProtocolConfig.MsgPing, new PingPayload { t = nowMs });
        }

        private void RecordPongRtt(long rxTicks)
        {
            long startTicks = System.Threading.Interlocked.Exchange(ref _lastPingStartTicks, 0L);
            if (startTicks <= 0L) return;
            double rawMs = (rxTicks - startTicks) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            int sample = (int)Math.Max(1.0, Math.Min(9999.0, Math.Round(rawMs)));
            lock (_pingLock)
            {
                if (_emaPingMs <= 0.01) _emaPingMs = sample;
                else _emaPingMs = _emaPingMs * 0.65 + sample * 0.35;
                _latestPingMs = (int)Math.Max(1.0, Math.Round(_emaPingMs));
                _hasPing = true;
            }
            _pingPendingEvent = 1;
        }

        public void SendPingNow()
        {
            if (!IsConnected || !IsAuthenticated) return;
            _pingTimer = 0f;
            SendPingPacket();
        }

        public int SendStatsAllocate(int addStr, int addInt)
        {
            int s = Mathf.Clamp(addStr, 0, 1000);
            int i = Mathf.Clamp(addInt, 0, 1000);
            return SendEnvelope("stats.allocate", $"{{\"str\":{s},\"int\":{i}}}");
        }

        // =================== Run #33: Guild (sistem_lonca.js) ===================
        public int SendGuildCreate(string guildName) =>
            SendEnvelope("guild.create", $"{{\"name\":\"{EscapeJsonString(guildName ?? string.Empty)}\"}}");
        public int SendGuildInvite(int targetEntityId) =>
            SendEnvelope("guild.manage", $"{{\"op\":\"invite\",\"targetId\":{targetEntityId}}}");
        public int SendGuildRespond(bool accept) =>
            SendEnvelope("guild.manage", $"{{\"op\":\"respond\",\"accept\":{(accept ? "true" : "false")}}}");
        public int SendGuildLeave() => SendEnvelope("guild.manage", "{\"op\":\"leave\"}");
        public int SendGuildDisband() => SendEnvelope("guild.manage", "{\"op\":\"disband\"}");
        public int SendGuildKick(string charId) =>
            SendEnvelope("guild.manage", $"{{\"op\":\"kick\",\"charId\":\"{EscapeJsonString(charId ?? string.Empty)}\"}}");
        public int SendGuildSetRank(string charId, string rank) =>
            SendEnvelope("guild.manage", $"{{\"op\":\"setRank\",\"charId\":\"{EscapeJsonString(charId ?? string.Empty)}\",\"rank\":\"{EscapeJsonString(rank ?? "member")}\"}}");
        public int SendGuildNotice(string text) =>
            SendEnvelope("guild.manage", $"{{\"op\":\"notice\",\"text\":\"{EscapeJsonString(text ?? string.Empty)}\"}}");
        public int SendGuildTransfer(string charId) =>
            SendEnvelope("guild.manage", $"{{\"op\":\"transfer\",\"charId\":\"{EscapeJsonString(charId ?? string.Empty)}\"}}");
        public int SendGuildApply(string guildId) =>
            SendEnvelope("guild.manage", $"{{\"op\":\"apply\",\"guildId\":\"{EscapeJsonString(guildId ?? string.Empty)}\"}}");
        public int SendGuildApplyRespond(string charId, bool accept) =>
            SendEnvelope("guild.manage", $"{{\"op\":\"applyRespond\",\"charId\":\"{EscapeJsonString(charId ?? string.Empty)}\",\"accept\":{(accept ? "true" : "false")}}}");
        public int SendGuildBankOpen(string npcId = "npc_ch_warehouse") =>
            SendEnvelope("guild.bank", $"{{\"op\":\"open\",\"npcId\":\"{EscapeJsonString(npcId)}\"}}");
        public int SendGuildBankDepositGold(string npcId, long amount) =>
            SendEnvelope("guild.bank", $"{{\"op\":\"depositGold\",\"npcId\":\"{EscapeJsonString(npcId)}\",\"amount\":{Math.Max(1L, amount)}}}");
        public int SendGuildBankWithdrawGold(string npcId, long amount) =>
            SendEnvelope("guild.bank", $"{{\"op\":\"withdrawGold\",\"npcId\":\"{EscapeJsonString(npcId)}\",\"amount\":{Math.Max(1L, amount)}}}");
        public int SendGuildQueryDirectory(int page = 0, string search = null) =>
            string.IsNullOrEmpty(search)
                ? SendEnvelope("guild.query", $"{{\"op\":\"directory\",\"page\":{Math.Max(0, page)}}}")
                : SendEnvelope("guild.query", $"{{\"op\":\"directory\",\"page\":{Math.Max(0, page)},\"search\":\"{EscapeJsonString(search)}\"}}");
        public int SendGuildQueryLog(int page = 0) =>
            SendEnvelope("guild.query", $"{{\"op\":\"log\",\"page\":{Math.Max(0, page)}}}");

        // =================== Run #33: Party (sistem_parti.js) ===================
        public int SendPartyCreate(bool expShare, bool itemShare) =>
            SendEnvelope("party.create", $"{{\"expShare\":{(expShare ? "true" : "false")},\"itemShare\":{(itemShare ? "true" : "false")}}}");
        public int SendPartyInvite(int targetEntityId) =>
            SendEnvelope("party.invite", $"{{\"targetId\":{targetEntityId}}}");
        public int SendPartyRespond(bool accept) =>
            SendEnvelope("party.respond", $"{{\"accept\":{(accept ? "true" : "false")}}}");
        public int SendPartyLeave() => SendEnvelope("party.leave", "{}");
        public int SendPartyKick(string charId) =>
            SendEnvelope("party.kick", $"{{\"charId\":\"{EscapeJsonString(charId ?? string.Empty)}\"}}");
        public int SendPartyLead(string charId) =>
            SendEnvelope("party.lead", $"{{\"charId\":\"{EscapeJsonString(charId ?? string.Empty)}\"}}");
        public int SendPartyMatchSub() => SendEnvelope("party.match", "{\"op\":\"sub\"}");
        public int SendPartyMatchUnsub() => SendEnvelope("party.match", "{\"op\":\"unsub\"}");
        public int SendPartyMatchRegister(string title, string raceReq, int minLv, int maxLv) =>
            SendEnvelope("party.match", $"{{\"op\":\"register\",\"title\":\"{EscapeJsonString(title ?? "Party")}\",\"raceReq\":\"{EscapeJsonString(raceReq ?? "both")}\",\"minLevel\":{Mathf.Clamp(minLv, 1, 200)},\"maxLevel\":{Mathf.Clamp(maxLv, 1, 200)}}}");
        public int SendPartyMatchUnregister() => SendEnvelope("party.match", "{\"op\":\"unregister\"}");
        public int SendPartyMatchApply(int matchId) =>
            SendEnvelope("party.match", $"{{\"op\":\"apply\",\"matchId\":{matchId}}}");
        public int SendPartyMatchApplyRespond(string applicantCharId, bool accept) =>
            SendEnvelope("party.match", $"{{\"op\":\"applyRespond\",\"applicantCharId\":\"{EscapeJsonString(applicantCharId ?? string.Empty)}\",\"accept\":{(accept ? "true" : "false")}}}");

        // =================== Run #33: Trade (sistem_ticaret.js) ===================
        public int SendTradeRequest(int targetEntityId) =>
            SendEnvelope("trade.request", $"{{\"targetId\":{targetEntityId}}}");
        public int SendTradeRespond(bool accept) =>
            SendEnvelope("trade.respond", $"{{\"accept\":{(accept ? "true" : "false")}}}");
        public int SendTradeOfferItem(int bagSlot, int qty = 999) =>
            SendEnvelope("trade.offerItem", $"{{\"bagSlot\":{bagSlot},\"qty\":{Mathf.Clamp(qty, 1, 1000)}}}");
        public int SendTradeRetract(int bagSlot) =>
            SendEnvelope("trade.retract", $"{{\"bagSlot\":{bagSlot}}}");
        public int SendTradeSetGold(long gold) =>
            SendEnvelope("trade.setGold", $"{{\"gold\":{Math.Max(0L, gold)}}}");
        public int SendTradeApprove(int rev) =>
            SendEnvelope("trade.approve", $"{{\"rev\":{Math.Max(0, rev)}}}");
        public int SendTradeUnapprove() => SendEnvelope("trade.unapprove", "{}");
        public int SendTradeConfirm(int rev) =>
            SendEnvelope("trade.confirm", $"{{\"rev\":{Math.Max(0, rev)}}}");
        public int SendTradeCancel() => SendEnvelope("trade.cancel", "{}");

        // =================== Run #42: PvP Cape, 1v1 Duel & Inspect (sistem_pvp.js) ===================
        public int SendPvpCape(string color) =>
            SendEnvelope("pvp.cape", $"{{\"color\":\"{EscapeJsonString(color ?? "none")}\"}}");
        public int SendDuelRequest(int targetEntityId) =>
            SendEnvelope("duel.request", $"{{\"targetId\":{targetEntityId}}}");
        public int SendDuelRespond(bool accept) =>
            SendEnvelope("duel.respond", $"{{\"accept\":{(accept ? "true" : "false")}}}");
        public int SendDuelCancel() => SendEnvelope("duel.cancel", "{}");
        public int SendCharInspect(int targetEntityId) =>
            SendEnvelope("char.inspect", $"{{\"targetId\":{targetEntityId}}}");
        public int SendPvpAttack(int targetEntityId, string skillId = null) =>
            string.IsNullOrEmpty(skillId)
                ? SendEnvelope("pvp.attack", $"{{\"targetId\":{targetEntityId}}}")
                : SendEnvelope("pvp.attack", $"{{\"targetId\":{targetEntityId},\"skillId\":\"{EscapeJsonString(skillId)}\"}}");

        // =================== Run #33: Stall (sistem_tezgah.js) ===================
        public int SendStallOpen(string title, string notice, int color, string itemsJsonArray) =>
            SendEnvelope("stall.open", $"{{\"title\":\"{EscapeJsonString(title ?? "My Stall")}\",\"notice\":\"{EscapeJsonString(notice ?? string.Empty)}\",\"color\":{Mathf.Clamp(color, 0, 7)},\"items\":{itemsJsonArray}}}");
        public int SendStallClose() => SendEnvelope("stall.close", "{}");
        public int SendStallModify() => SendEnvelope("stall.modify", "{}");
        public int SendStallUpdate(string title, string notice, int color, string itemsJsonArray) =>
            SendEnvelope("stall.update", $"{{\"title\":\"{EscapeJsonString(title ?? "My Stall")}\",\"notice\":\"{EscapeJsonString(notice ?? string.Empty)}\",\"color\":{Mathf.Clamp(color, 0, 7)},\"items\":{itemsJsonArray}}}");
        public int SendStallEnter(int ownerEntityId) =>
            SendEnvelope("stall.enter", $"{{\"ownerId\":{ownerEntityId}}}");
        public int SendStallLeave() => SendEnvelope("stall.leave", "{}");
        public int SendStallBuy(int ownerEntityId, int bagSlot) =>
            SendEnvelope("stall.buy", $"{{\"ownerId\":{ownerEntityId},\"bagSlot\":{bagSlot}}}");

        // =================== Run #33: Quests (sistem_gorev.js) ===================
        public int SendQuestAccept(string questId) =>
            SendEnvelope("quest.accept", $"{{\"questId\":\"{EscapeJsonString(questId ?? string.Empty)}\"}}");
        public int SendQuestAbandon(string questId) =>
            SendEnvelope("quest.abandon", $"{{\"questId\":\"{EscapeJsonString(questId ?? string.Empty)}\"}}");
        public int SendQuestClaim(string questId) =>
            SendEnvelope("quest.claim", $"{{\"questId\":\"{EscapeJsonString(questId ?? string.Empty)}\"}}");

        private int SendRawEmpty(string messageType) => SendEnvelope(messageType, "{}");

        private int SendFrame<T>(string messageType, T payload)
        {
            string dJson = payload == null ? "{}" : JsonUtility.ToJson(payload);
            return SendEnvelope(messageType, dJson);
        }

        private int SendEnvelope(string messageType, string dJson)
        {
            if (_ws == null || _ws.State != WebSocketState.Open) return 0;

            int q = ++_seq;
            string escapedType = EscapeJsonString(messageType);
            string frame = $"{{\"t\":\"{escapedType}\",\"d\":{dJson},\"q\":{q}}}";
            _ = _ws.SendText(frame);
            return q;
        }

        #endregion

        #region Incoming S2C Dispatch

        private void HandleRawMessage(string json)
        {
            if (!TryExtractEnvelope(json, out string msgType, out string dJson))
            {
                Debug.LogWarning($"[SroWsClient] Failed to parse envelope: {json}");
                return;
            }

            switch (msgType)
            {
                case ProtocolConfig.MsgHello:
                {
                    var dto = SafeFromJson<HelloDto>(dJson);
                    if (dto != null)
                    {
                        OnHello?.Invoke(dto);
                        if (!string.IsNullOrEmpty(_pendingTicket))
                        {
                            SendFrame(ProtocolConfig.MsgAuth, new AuthTicketPayload
                            {
                                ticket = _pendingTicket,
                                proto = ProtocolConfig.ProtoVersion
                            });
                            _pendingTicket = null;
                        }
                        else if (!string.IsNullOrEmpty(_resumeToken))
                        {
                            SendFrame(ProtocolConfig.MsgAuth, new AuthResumePayload
                            {
                                resumeToken = _resumeToken,
                                proto = ProtocolConfig.ProtoVersion
                            });
                        }
                    }
                    break;
                }
                case ProtocolConfig.MsgAuthOk:
                {
                    var dto = SafeFromJson<AuthOkDto>(dJson);
                    if (dto != null)
                    {
                        IsAuthenticated = true;
                        StateLabel = "Authenticated";
                        _resumeToken = dto.resumeToken;
                        OnAuthOk?.Invoke(dto);
                    }
                    break;
                }
                case ProtocolConfig.MsgPong:
                {
                    if (!_hasPing)
                    {
                        var dto = SafeFromJson<PongDto>(dJson);
                        long sent = (dto != null && dto.t > 0) ? dto.t : System.Threading.Interlocked.Read(ref _lastPingSentMs);
                        if (sent > 0)
                        {
                            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                            int rtt = (int)Math.Max(1L, Math.Min(9999L, nowMs - sent));
                            lock (_pingLock)
                            {
                                _emaPingMs = rtt;
                                _latestPingMs = rtt;
                                _hasPing = true;
                            }
                            _pingPendingEvent = 1;
                        }
                    }
                    break;
                }
                case ProtocolConfig.MsgZoneInit:
                {
                    var dto = SafeFromJson<ZoneInitDto>(dJson);
                    if (dto != null)
                    {
                        StateLabel = "InWorld";
                        OnZoneInit?.Invoke(dto);
                    }
                    break;
                }
                case ProtocolConfig.MsgZoneTransfer:
                {
                    var dto = SafeFromJson<ZoneTransferDto>(dJson);
                    if (dto != null) OnZoneTransfer?.Invoke(dto);
                    break;
                }
                case ProtocolConfig.MsgStateDelta:
                {
                    var dto = SafeFromJson<StateDeltaDto>(dJson);
                    if (dto != null) OnStateDelta?.Invoke(dto);
                    break;
                }
                case ProtocolConfig.MsgEntityMove:
                {
                    var dto = SafeFromJson<EntityMoveDto>(dJson);
                    if (dto != null) OnEntityMove?.Invoke(dto);
                    break;
                }
                case ProtocolConfig.MsgEntityStop:
                {
                    var dto = SafeFromJson<EntityStopDto>(dJson);
                    if (dto != null) OnEntityStop?.Invoke(dto);
                    break;
                }
                case ProtocolConfig.MsgEntityHp:
                {
                    var dto = SafeFromJson<EntityHpDto>(dJson);
                    if (dto != null) OnEntityHp?.Invoke(dto);
                    break;
                }
                case ProtocolConfig.MsgCombatEvent:
                {
                    var dto = SafeFromJson<CombatEventDto>(dJson);
                    if (dto != null) OnCombatEvent?.Invoke(dto);
                    break;
                }
                case ProtocolConfig.MsgCombatDeath:
                {
                    var dto = SafeFromJson<CombatDeathDto>(dJson);
                    if (dto != null) OnCombatDeath?.Invoke(dto);
                    break;
                }
                case "inv.update":
                {
                    var dto = SafeFromJson<InvUpdateDto>(dJson);
                    if (dto != null)
                    {
                        dto.hasGold = !string.IsNullOrEmpty(dJson) && dJson.IndexOf("\"gold\"", StringComparison.Ordinal) >= 0;
                        OnInvUpdate?.Invoke(dto);
                    }
                    break;
                }
                case "mastery.update":
                {
                    var dto = SafeFromJson<MasteryUpdateDto>(dJson);
                    if (dto != null) OnMasteryUpdate?.Invoke(dto);
                    break;
                }
                case "skills.update":
                {
                    var dto = SafeFromJson<SkillsUpdateDto>(dJson);
                    if (dto != null) OnSkillsUpdate?.Invoke(dto);
                    break;
                }
                case "buffs.update":
                {
                    var dto = SafeFromJson<BuffsUpdateDto>(dJson);
                    if (dto != null) OnBuffsUpdate?.Invoke(dto);
                    break;
                }
                case "skill.fire":
                {
                    var dto = SafeFromJson<SkillFireDto>(dJson);
                    if (dto != null) OnSkillFire?.Invoke(dto);
                    break;
                }
                case "entity.teleport":
                {
                    var dto = SafeFromJson<EntityTeleportDto>(dJson);
                    if (dto != null) OnEntityTeleport?.Invoke(dto);
                    break;
                }
                case "exch.wallet":
                {
                    var dto = SafeFromJson<ExchWalletDto>(dJson);
                    if (dto != null) OnExchWallet?.Invoke(dto);
                    break;
                }
                case "stats.update":
                {
                    var dto = SafeFromJson<StatsUpdateDto>(dJson);
                    if (dto != null) OnStatsUpdate?.Invoke(dto);
                    break;
                }
                case "chat.recv":
                {
                    var dto = SafeFromJson<ChatRecvDto>(dJson);
                    if (dto != null) OnChatRecv?.Invoke(dto);
                    break;
                }
                case "chat.pm":
                {
                    var dto = SafeFromJson<ChatPmDto>(dJson);
                    if (dto != null) OnChatPm?.Invoke(dto);
                    break;
                }
                case ProtocolConfig.MsgError:
                {
                    var dto = SafeFromJson<ErrDto>(dJson);
                    if (dto != null)
                    {
                        Debug.LogWarning($"[SroWsClient] Server error: {dto.code} (q={dto.q})");
                        OnServerError?.Invoke(dto);
                    }
                    break;
                }
                case ProtocolConfig.MsgKick:
                {
                    var dto = SafeFromJson<KickDto>(dJson);
                    if (dto != null)
                    {
                        Debug.LogWarning($"[SroWsClient] Kicked: {dto.reason}");
                        OnKick?.Invoke(dto);
                    }
                    break;
                }
                case "item.enhanced":
                {
                    var dto = SafeFromJson<ItemEnhancedDto>(dJson);
                    if (dto != null) OnItemEnhanced?.Invoke(dto);
                    break;
                }
                case "stone.applied":
                {
                    var dto = SafeFromJson<StoneAppliedDto>(dJson);
                    if (dto != null) OnStoneApplied?.Invoke(dto);
                    break;
                }
                case "bank.items":
                {
                    var dto = SafeFromJson<BankItemsDto>(dJson);
                    if (dto != null) OnBankItems?.Invoke(dto);
                    break;
                }
                case "pet.state":
                {
                    var dto = SafeFromJson<PetStateDto>(dJson);
                    if (dto != null) OnPetState?.Invoke(dto);
                    break;
                }
                case "gpet.state":
                {
                    var dto = SafeFromJson<GrowthPetStateDto>(dJson);
                    if (dto != null) OnGrowthPetState?.Invoke(dto);
                    break;
                }
                case "mount.update":
                {
                    var dto = SafeFromJson<MountUpdateDto>(dJson);
                    if (dto != null) OnMountUpdate?.Invoke(dto);
                    break;
                }
                case "unique.timers":
                {
                    var dto = SafeFromJson<UniqueTimersDto>(dJson);
                    if (dto != null) OnUniqueTimers?.Invoke(dto);
                    break;
                }
                case "unique.board":
                {
                    var dto = SafeFromJson<UniqueBoardDto>(dJson);
                    if (dto != null) OnUniqueBoard?.Invoke(dto);
                    break;
                }
                case "return.begin":
                {
                    var dto = SafeFromJson<ReturnBeginDto>(dJson);
                    if (dto != null) OnReturnBegin?.Invoke(dto);
                    break;
                }
                case "return.end":
                {
                    OnReturnEnd?.Invoke();
                    break;
                }
                case "fx.returnStart":
                {
                    var dto = SafeFromJson<EntityIdPayload>(dJson);
                    if (dto != null) OnFxReturnStart?.Invoke(dto.id);
                    break;
                }
                case "fx.returnStop":
                {
                    var dto = SafeFromJson<EntityIdPayload>(dJson);
                    bool done = dJson != null && dJson.Contains("\"done\":true");
                    if (dto != null) OnFxReturnStop?.Invoke(dto.id, done);
                    break;
                }
                case "revive.offer":
                {
                    var dto = SafeFromJson<ReviveOfferDto>(dJson);
                    if (dto != null) OnReviveOffer?.Invoke(dto);
                    break;
                }
                case "revive.result":
                {
                    var dto = SafeFromJson<ReviveResultDto>(dJson);
                    if (dto != null) OnReviveResult?.Invoke(dto);
                    break;
                }
                case "sys.notice":
                {
                    var dto = SafeFromJson<SysNoticeDto>(dJson);
                    if (dto != null) OnSysNotice?.Invoke(dto);
                    break;
                }
                case "guild.state":
                {
                    var dto = SafeFromJson<GuildStateDto>(dJson);
                    if (dto != null)
                    {
                        dto.hasGuild = dJson != null && !dJson.Contains("\"guild\":null") && dto.guild != null && !string.IsNullOrEmpty(dto.guild.id);
                        OnGuildState?.Invoke(dto);
                    }
                    break;
                }
                case "guild.invited":
                {
                    var dto = SafeFromJson<GuildInvitedDto>(dJson);
                    if (dto != null) OnGuildInvited?.Invoke(dto);
                    break;
                }
                case "guild.left":
                {
                    var dto = SafeFromJson<GuildLeftDto>(dJson);
                    if (dto != null) OnGuildLeft?.Invoke(dto);
                    break;
                }
                case "guild.bankState":
                {
                    var dto = SafeFromJson<GuildBankStateDto>(dJson);
                    if (dto != null) OnGuildBankState?.Invoke(dto);
                    break;
                }
                case "guild.directory":
                {
                    var dto = SafeFromJson<GuildDirectoryDto>(dJson);
                    if (dto != null) OnGuildDirectory?.Invoke(dto);
                    break;
                }
                case "guild.log":
                {
                    var dto = SafeFromJson<GuildLogDto>(dJson);
                    if (dto != null) OnGuildLog?.Invoke(dto);
                    break;
                }
                case "party.invited":
                {
                    var dto = SafeFromJson<PartyInvitedDto>(dJson);
                    if (dto != null) OnPartyInvited?.Invoke(dto);
                    break;
                }
                case "party.update":
                {
                    var dto = SafeFromJson<PartyUpdateDto>(dJson);
                    if (dto != null) OnPartyUpdate?.Invoke(dto);
                    break;
                }
                case "party.left":
                {
                    var dto = SafeFromJson<PartyLeftDto>(dJson);
                    if (dto != null) OnPartyLeft?.Invoke(dto);
                    break;
                }
                case "party.matchBoard":
                {
                    var dto = SafeFromJson<PartyMatchBoardDto>(dJson);
                    if (dto != null) OnPartyMatchBoard?.Invoke(dto);
                    break;
                }
                case "party.matchApplication":
                {
                    if (dJson != null && dJson.Contains("\"applicant\":null"))
                        OnPartyMatchApplication?.Invoke(null);
                    else
                    {
                        var app = SafeFromJson<PartyMatchAppWrapDto>(dJson);
                        OnPartyMatchApplication?.Invoke(app != null && app.applicant != null && !string.IsNullOrEmpty(app.applicant.charId) ? app.applicant : null);
                    }
                    break;
                }
                case "trade.incoming":
                {
                    var dto = SafeFromJson<TradeIncomingDto>(dJson);
                    if (dto != null) OnTradeIncoming?.Invoke(dto);
                    break;
                }
                case "trade.update":
                {
                    var dto = SafeFromJson<TradeUpdateDto>(dJson);
                    if (dto != null) OnTradeUpdate?.Invoke(dto);
                    break;
                }
                case "trade.close":
                {
                    var dto = SafeFromJson<TradeCloseDto>(dJson);
                    if (dto != null) OnTradeClose?.Invoke(dto);
                    break;
                }
                case "pvp.capeUpdate":
                {
                    var dto = SafeFromJson<PvpCapeUpdateDto>(dJson);
                    if (dto != null) OnPvpCapeUpdate?.Invoke(dto);
                    break;
                }
                case "duel.incoming":
                {
                    var dto = SafeFromJson<DuelIncomingDto>(dJson);
                    if (dto != null) OnDuelIncoming?.Invoke(dto);
                    break;
                }
                case "duel.start":
                {
                    var dto = SafeFromJson<DuelStartDto>(dJson);
                    if (dto != null) OnDuelStart?.Invoke(dto);
                    break;
                }
                case "duel.end":
                {
                    var dto = SafeFromJson<DuelEndDto>(dJson);
                    if (dto != null) OnDuelEnd?.Invoke(dto);
                    break;
                }
                case "duel.declined":
                {
                    var dto = SafeFromJson<DuelDeclinedDto>(dJson);
                    if (dto != null) OnDuelDeclined?.Invoke(dto);
                    break;
                }
                case "char.inspectData":
                {
                    var dto = SafeFromJson<InspectDataDto>(dJson);
                    if (dto != null) OnCharInspectData?.Invoke(dto);
                    break;
                }
                case "stall.own":
                {
                    var dto = SafeFromJson<StallOwnDto>(dJson);
                    if (dto != null)
                    {
                        dto.hasStall = dJson != null && !dJson.Contains("\"stall\":null") && dto.stall != null && !string.IsNullOrEmpty(dto.stall.title);
                        OnStallOwn?.Invoke(dto);
                    }
                    break;
                }
                case "stall.view":
                {
                    var dto = SafeFromJson<StallViewDto>(dJson);
                    if (dto != null) OnStallView?.Invoke(dto);
                    break;
                }
                case "stall.viewClosed":
                {
                    var dto = SafeFromJson<StallViewClosedDto>(dJson);
                    if (dto != null) OnStallViewClosed?.Invoke(dto);
                    break;
                }
                case "stall.board":
                {
                    var dto = SafeFromJson<StallBoardDto>(dJson);
                    if (dto != null)
                    {
                        dto.hasStall = dJson != null && !dJson.Contains("\"stall\":null") && dto.stall != null && !string.IsNullOrEmpty(dto.stall.title);
                        OnStallBoard?.Invoke(dto);
                    }
                    break;
                }
                case "quest.catalog":
                {
                    var dto = SafeFromJson<QuestCatalogDto>(dJson);
                    if (dto != null) OnQuestCatalog?.Invoke(dto);
                    break;
                }
                case "quest.state":
                {
                    var dto = SafeFromJson<QuestStateListDto>(dJson);
                    if (dto != null) OnQuestState?.Invoke(dto);
                    break;
                }
                case "quest.progress":
                {
                    var dto = SafeFromJson<QuestProgressDto>(dJson);
                    if (dto != null) OnQuestProgress?.Invoke(dto);
                    break;
                }
            }
        }

        private static T SafeFromJson<T>(string json) where T : class
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SroWsClient] Failed parsing {typeof(T).Name}: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Zero-dependency top-level JSON extractor for {"t": "...", "d": {...}, "q": ...}.
        /// </summary>
        private static bool TryExtractEnvelope(string json, out string msgType, out string dJson)
        {
            msgType = null;
            dJson = "{}";
            if (string.IsNullOrEmpty(json)) return false;

            int i = 0;
            int len = json.Length;
            SkipWhitespace(json, ref i);
            if (i >= len || json[i] != '{') return false;
            i++;

            while (i < len)
            {
                SkipWhitespace(json, ref i);
                if (i >= len) break;
                if (json[i] == '}') break;

                if (!TryReadJsonString(json, ref i, out string key)) return false;
                SkipWhitespace(json, ref i);
                if (i >= len || json[i] != ':') return false;
                i++;
                SkipWhitespace(json, ref i);

                if (key == "t")
                {
                    if (!TryReadJsonString(json, ref i, out msgType)) return false;
                }
                else if (key == "d")
                {
                    if (!TryReadRawJsonValue(json, ref i, out dJson)) return false;
                }
                else
                {
                    if (!TryReadRawJsonValue(json, ref i, out _)) return false;
                }

                SkipWhitespace(json, ref i);
                if (i < len && json[i] == ',') i++;
            }

            return !string.IsNullOrEmpty(msgType);
        }

        private static void SkipWhitespace(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        private static bool TryReadJsonString(string s, ref int i, out string value)
        {
            value = null;
            if (i >= s.Length || s[i] != '"') return false;
            i++;
            var sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"')
                {
                    value = sb.ToString();
                    return true;
                }
                if (c == '\\' && i < s.Length)
                {
                    char esc = s[i++];
                    switch (esc)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (i + 4 <= s.Length && int.TryParse(s.Substring(i, 4), System.Globalization.NumberStyles.HexNumber, null, out int code))
                            {
                                sb.Append((char)code);
                                i += 4;
                            }
                            break;
                        default: sb.Append(esc); break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            return false;
        }

        private static bool TryReadRawJsonValue(string s, ref int i, out string raw)
        {
            raw = null;
            SkipWhitespace(s, ref i);
            if (i >= s.Length) return false;
            int start = i;
            char first = s[i];

            if (first == '{' || first == '[')
            {
                int depth = 0;
                bool inStr = false;
                while (i < s.Length)
                {
                    char c = s[i++];
                    if (inStr)
                    {
                        if (c == '\\' && i < s.Length) i++;
                        else if (c == '"') inStr = false;
                    }
                    else
                    {
                        if (c == '"') inStr = true;
                        else if (c == '{' || c == '[') depth++;
                        else if (c == '}' || c == ']')
                        {
                            depth--;
                            if (depth == 0)
                            {
                                raw = s.Substring(start, i - start);
                                return true;
                            }
                        }
                    }
                }
                return false;
            }

            if (first == '"')
            {
                if (!TryReadJsonString(s, ref i, out _)) return false;
                raw = s.Substring(start, i - start);
                return true;
            }

            while (i < s.Length && s[i] != ',' && s[i] != '}' && s[i] != ']' && !char.IsWhiteSpace(s[i]))
                i++;
            raw = s.Substring(start, i - start);
            return raw.Length > 0;
        }

        private static string EscapeJsonString(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        #endregion
    }
}
