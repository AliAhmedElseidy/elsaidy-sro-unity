using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Elsaidy.Sro.Controls;
using Elsaidy.Sro.Core;
using Elsaidy.Sro.Net;
using GLTFast;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsaidy.Sro.World
{
    public class EntityTag : MonoBehaviour
    {
        public int EntityId;
        public string Kind;
        public string EntityName;
    }

    public class WorldEntity
    {
        public int Id;
        public string Kind;
        public string Name;
        public string ModelKey;
        public string NpcId;
        public string Rarity;
        public string GuildName;
        public string Cape;
        public GameObject CapeAuraGo;
        public bool SoxPillarSpawned;
        public int Level;
        public int Hp;
        public int MaxHp;
        public bool Dead;

        public Vector3 Position;
        public float RotY;

        public bool IsMoving;
        public Vector3 MoveTarget;
        public float MoveSpeed = 8f;

        public GameObject Root;
        public Renderer PrimaryRenderer;
        public GameObject FacingNose;
        public GameObject LoadedModel;
        public Animation AnimComponent;
        public string ActiveAnimState;
        public float CombatAnimLock;
        public float SkillAnimLockUntil;
        public bool ModelLoadStarted;
        public GameObject StallPropGo;
    }

    /// <summary>
    /// Manages entities, real glTFast player/monster/NPC models (with cached disk storage),
    /// temporary colored capsule placeholders, Jangan 3D terrain/statics streaming,
    /// fallback ground/camera/light, joystick steering, and tap targeting.
    /// </summary>
    public class WorldManager : MonoBehaviour
    {
        private SroWsClient _ws;
        private TouchControls _controls;
        private AssetCacheManager _cache;
        private JanganWorldLoader _janganLoader;

        // Verified exact mappings from /opt/sro-mobile/app/server/data/modelmap.json
        private static readonly Dictionary<string, (string file, float scale)> ModelMap =
            new Dictionary<string, (string file, float scale)>(StringComparer.OrdinalIgnoreCase)
            {
                // Jangan monsters (32 unique)
                { "mob_bandit", ("bandit", 0.15f) },
                { "mob_bandit_clon", ("bandit_clon", 0.15f) },
                { "mob_banditarcher", ("banditarcher", 0.15f) },
                { "mob_banditarcher_clon", ("banditarcher_clon", 0.15f) },
                { "mob_bigeyeghost", ("bigeyeghost", 0.15f) },
                { "mob_bigeyeghost_clon", ("bigeyeghost_clon", 0.15f) },
                { "mob_chakji", ("chakji", 0.15f) },
                { "mob_chakji_clon", ("chakji_clon", 0.15f) },
                { "mob_devilbug", ("devilbug", 0.15f) },
                { "mob_earthghost", ("earthghost", 0.15f) },
                { "mob_earthking", ("earthking", 0.15f) },
                { "mob_ghostbug", ("ghostbug", 0.12f) },
                { "mob_gunpowderghost_clon", ("gunpowderghost_clon", 0.15f) },
                { "mob_gyo", ("gyo", 0.15f) },
                { "mob_gyo_clon", ("gyo_clon", 0.15f) },
                { "mob_hyeongcheon", ("hyeongcheon", 0.15f) },
                { "mob_hyungno", ("hyungno", 0.15f) },
                { "mob_hyungno_clon", ("hyungno_clon", 0.15f) },
                { "mob_mangyang", ("mangnyang", 0.15f) },
                { "mob_stoneghost", ("stoneghost", 0.15f) },
                { "mob_stoneghost_clon", ("stoneghost_clon", 0.15f) },
                { "mob_tiger", ("tiger", 0.15f) },
                { "mob_tiger_clon", ("tiger", 0.12f) },
                { "mob_tigerwoman", ("tigerwoman", 0.15f) },
                { "mob_tombstone", ("tombstone", 0.15f) },
                { "mob_tombstone_clon", ("tombstone_clon", 0.15f) },
                { "mob_waterghost", ("waterghost", 0.15f) },
                { "mob_waterghost_clon", ("waterghost_clon", 0.15f) },
                { "mob_whitetiger", ("whitetiger", 0.15f) },
                { "mob_whitetiger_clon", ("whitetiger_clon", 0.15f) },
                { "mob_yeoha", ("yeoha", 0.15f) },
                { "mob_yeoha_clon", ("yeoha_clon", 0.15f) },
                // NPCs
                { "npc_ch_accessory", ("chinashop_accessoryshopgirl", 0.15f) },
                { "npc_ch_armor", ("chinashop_dignifiedgirl", 0.15f) },
                { "npc_ch_ferry", ("chinasystem_boatman1", 0.15f) },
                { "npc_ch_potion", ("chinashop_herbalistman", 0.15f) },
                { "npc_ch_smith", ("chinashop_smith", 0.15f) },
                { "npc_ch_warehouse", ("chinasystem_warehousekeeper", 0.15f) },
                { "npc_kt_ferry", ("khotansystem_turtleshipticketagent", 0.15f) },
                { "npc_wc_accessory", ("westchinashop_accessoryshopgirl", 0.15f) },
                { "npc_wc_armor", ("westchinashop_armorshopgirl", 0.15f) },
                { "npc_wc_ferry", ("westchinasystem_boatman1", 0.15f) },
                { "npc_wc_potion", ("westchinashop_herbalistman", 0.15f) },
                { "npc_wc_smith", ("westchinashop_smith", 0.15f) },
                { "npc_wc_warehouse", ("westchinasystem_warehousekeeper", 0.15f) },
                // Run #36 Authentic 3D COS Mounts, Attack Pets & Grab Pets (Data.pk2 converted GLBs)
                { "mount_c_horse1", ("c_horse1", 0.15f) },
                { "mount_c_horse2", ("c_horse2", 0.15f) },
                { "mount_c_horse3", ("c_horse3", 0.15f) },
                { "c_horse1", ("c_horse1", 0.15f) },
                { "c_horse2", ("c_horse2", 0.15f) },
                { "c_horse3", ("c_horse3", 0.15f) },
                { "mount_c_tiger", ("c_tiger", 0.15f) },
                { "c_tiger", ("c_tiger", 0.15f) },
                { "pet_rabbit", ("p_rabbit", 0.15f) },
                { "p_rabbit", ("p_rabbit", 0.15f) },
                { "pet_cat", ("p_cat", 0.15f) },
                { "p_cat", ("p_cat", 0.15f) },
                { "pet_goldpig", ("p_goldpig", 0.15f) },
                { "p_goldpig", ("p_goldpig", 0.15f) },
                { "pet_monkey", ("p_myowon", 0.15f) },
                { "p_myowon", ("p_myowon", 0.15f) },
                { "pet_wolf", ("p_wolf_01", 0.15f) },
                { "p_wolf_01", ("p_wolf_01", 0.15f) },
                { "p_wolf_02", ("p_wolf_02", 0.15f) },
                { "t_cow1", ("t_cow1", 0.065f) },
                { "transport_cow", ("t_cow1", 0.065f) },
                { "cow", ("t_cow1", 0.065f) },
                { "t_camel1", ("t_camel1", 0.088f) },
                { "transport_camel", ("t_camel1", 0.088f) },
                { "camel", ("t_camel1", 0.088f) }
            };

        private readonly Dictionary<string, GameObject> _entityProtoCache = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Task<GameObject>> _entityProtoLoads = new Dictionary<string, Task<GameObject>>();
        private Transform _entityProtoRoot;

        private readonly Dictionary<int, WorldEntity> _entities = new Dictionary<int, WorldEntity>();
        private Transform _entityContainer;
        private Transform _zoneGeoContainer;
        private GameObject _groundPlane;
        private GameObject _targetRing;
        private Material _targetRingMat;
        private Camera _mainCam;
        private AudioSource _bgmSource;
        private string _loadedMusicPath;
        private CharacterVisualComposer _selfVisualComposer;
        private SfxManager _sfx;
        private VfxManager _vfx;
        private int _attackComboIndex;
        private float _combatStanceTimer;
        private float _trailTimer;
        private int _lastKnownLevel;

        public SfxManager Sfx => _sfx;
        public float MinimapRangeMeters { get; private set; } = 150f;
        public void AdjustMinimapZoom(bool zoomIn)
        {
            MinimapRangeMeters = Mathf.Clamp(MinimapRangeMeters + (zoomIn ? -40f : 40f), 70f, 270f);
            OnWorldStateChanged?.Invoke();
        }
        public VfxManager Vfx => _vfx;

        private float _autoHuntTimer;
        private float _autoPotCooldown;
        private float _autoMpPotCooldown;
        private float _autoLootCooldown;
        private float _autoWalkSendTimer;
        private int _entityDecodeFrame = -1;
        private int _entityDecodesThisFrame;
        private const int MaxEntityDecodesPerFrame = 6;

        private float _moveSendTimer;
        private bool _wasSteering;
        private Vector3 _lastSentMoveTarget;
        private const float MoveSendIntervalSec = 0.16f;
        private const float MoveLookAheadDist = 14f;

        public bool InWorld { get; private set; }
        public string ZoneId { get; private set; } = string.Empty;
        public string ZoneName { get; private set; } = "Disconnected";
        public string ZoneKind { get; private set; } = string.Empty;

        public int SelfEntityId { get; private set; }
        public string SelfCharId { get; private set; } = string.Empty;
        public string SelfName { get; private set; } = string.Empty;
        public bool SelfHeroReady { get; private set; }
        public bool IsReconnecting { get; private set; }
        public bool HideOtherPlayersVfx { get; private set; }
        public bool ShowMyName { get; private set; } = true;
        public string SelfRace { get; private set; } = "chinese";
        public string SelfGender { get; private set; } = "male";
        public string SelfStyle { get; private set; } = "chinaman_warrior";
        public int SelfLevel { get; private set; }
        public int SelfHp { get; private set; }
        public int SelfMaxHp { get; private set; } = 1;
        public int SelfMp { get; private set; }
        public int SelfMaxMp { get; private set; } = 1;
        public bool SelfDead { get; private set; }
        public Vector3 SelfPosition { get; private set; }
        public long SelfXp { get; private set; }
        public long SelfXpToNext { get; private set; } = 1;
        public int SelfSp { get; private set; }
        public int SelfStatPoints { get; private set; }
        public int SelfStr { get; private set; }
        public int SelfInt { get; private set; }
        public long SelfGold { get; private set; }
        private long _cachedCharGold;
        public long GetDisplayGold() => SelfGold > 0 ? SelfGold : _cachedCharGold;
        public bool IsSitting { get; private set; }
        private float _idleFidgetTimer;
        private float _stallMoveToastCooldown;
        private Texture2D _stallMatTex;
        private bool _stallMatLoadStarted;
        private readonly List<Renderer> _stallMatRenderers = new List<Renderer>();
        public long SelfJadeUnits { get; private set; }
        public long SelfJade { get; private set; }
        public long SelfSilk => SelfJadeUnits > 0 ? SelfJadeUnits / 10000L : SelfJade / 100L;
        private bool _walletPeekActive;
        public int SelfZerkOrbs { get; private set; }
        public bool ZerkActive { get; private set; }
        public float ZerkRemainingSec { get; private set; }
        public InvItemDto[] InventoryBag { get; private set; }
        public EquipSlotsDto EquippedSlots { get; private set; }
        public Dictionary<string, int> SelfMasteries { get; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> KnownSkills { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public List<BuffDto> ActiveBuffs { get; } = new List<BuffDto>();
        public Dictionary<string, float> SkillCooldowns { get; } = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        public IReadOnlyDictionary<int, WorldEntity> Entities => _entities;
        public Camera MainCamera => _mainCam;

        public bool AutoHuntEnabled { get; private set; }
        public bool AutoTargetEnabled { get; private set; } = true;
        public bool AutoLootEnabled { get; private set; } = true;
        public bool AutoZerkEnabled { get; private set; } = true;
        public bool AutoReturnNoPots { get; private set; }
        public float AutoHuntRadius { get; private set; } = 35f;
        public bool AutoHpPotEnabled { get; private set; } = true;
        public int AutoHpThreshold { get; private set; } = 65;
        public bool AutoMpPotEnabled { get; private set; } = true;
        public int AutoMpThreshold { get; private set; } = 40;
        public bool AutoUniPillEnabled { get; private set; } = true;
        public bool AutoPetRecoveryEnabled { get; private set; }

        // Pro 4-Tab Macro Queues (persisted per character in PlayerPrefs)
        public List<string> MacroAttackQueue { get; } = new List<string>();
        public List<string> MacroBuffQueue { get; } = new List<string>();
        public string MacroImbueSkill { get; private set; } = string.Empty;
        private int _macroAttackCursor;
        private float _macroBuffCooldown;
        private float _macroPillCooldown;
        private float _macroImbueCooldown;
        private float _macroGcdTimer;
        private bool _macroNoPotsReturned;
        private string _pendingCastGroup;
        private int _pendingCastTargetId;
        private float _pendingCastRange;
        private float _pendingCastWalkRefresh;
        private string _delayedVfxGroup;
        private int _delayedVfxTargetId;
        private float _delayedVfxTimer;
        private int _pendingOpenNpcId;
        private static readonly RaycastHit[] _camHits = new RaycastHit[12];

        public bool AutoWalkActive { get; private set; }
        public Vector3 AutoWalkTarget { get; private set; }
        public string AutoWalkLabel { get; private set; } = string.Empty;

        public bool MusicEnabled { get; private set; } = true;
        public bool SfxEnabled { get; private set; } = true;
        public bool IsMuted => !MusicEnabled && !SfxEnabled;
        public int GraphicsQuality { get; private set; } = 1; // 0=Low, 1=Medium, 2=High

        public int SelectedTargetId { get; private set; }
        public WorldEntity SelectedTarget =>
            SelectedTargetId != 0 && _entities.TryGetValue(SelectedTargetId, out var e) ? e : null;

        public event Action OnWorldStateChanged;
        public event Action<string> OnStatusMessage;
        public event Action<Vector3, string, Color> OnFloatingDamage;
        public event Action<WorldEntity> OnNpcInteractRequested;
        public event Action<string, string> OnZoneBannerRequested;
        // Run #42: PvP Cape, 1v1 Duel, Inspect, Trace & Always-on Auto-Pot
        public string SelfCape { get; private set; } = "none";
        public int TracingEntityId { get; private set; }
        public string TracingName { get; private set; } = string.Empty;
        public int ActiveDuelOpponentId { get; private set; }
        public float DuelCountdownEndUnscaled { get; private set; }
        public InspectDataDto LastInspected { get; private set; }
        public float HpPotCooldownRemaining => Mathf.Max(0f, _hpPotCd);
        public float MpPotCooldownRemaining => Mathf.Max(0f, _mpPotCd);
        public event Action<DuelIncomingDto> OnDuelInviteReceived;
        public event Action<DuelStartDto> OnDuelStarted;
        public event Action<DuelEndDto> OnDuelEnded;
        public event Action<InspectDataDto> OnInspectReceived;
        private readonly Dictionary<string, float> _dbSkillRanges = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private float _hpPotCd;
        private float _mpPotCd;
        private float _traceSendTimer;
        private float _autoPotAlwaysTimer;
        private bool _runtimeDataLoaded;
        private Light _sunLight;
        private Light _fillLight;

        [Serializable] private class RuntimeSkillRangeDto { public string g; public float r; }
        [Serializable] private class RuntimeDataV42Dto { public int version; public RuntimeSkillRangeDto[] skills; }
        public event Action OnStallReopenRequested;
        private Coroutine _bgmFadeCo;
        public event Action<bool, string> OnAlchemyResult;
        public event Action OnSocialStateChanged;
        public event Action OnEquipmentChanged;

        // Run #33: Live Social & Quest State (Guild / Party / Trade / Stall / Quests)
        public GuildInfoDto CurrentGuild { get; private set; }
        public List<GuildMemberDto> GuildMembers { get; } = new List<GuildMemberDto>();
        public int GuildMyPerms { get; private set; }
        public List<GuildAppDto> GuildApps { get; } = new List<GuildAppDto>();
        public GuildInvitedDto PendingGuildInvite { get; private set; }
        public GuildBankStateDto GuildBank { get; private set; }
        public List<GuildDirRowDto> GuildDirRows { get; } = new List<GuildDirRowDto>();
        public int GuildDirTotal { get; private set; }
        public List<GuildLogEntryDto> GuildLogEntries { get; } = new List<GuildLogEntryDto>();

        public PartyUpdateDto CurrentParty { get; private set; }
        public PartyInvitedDto PendingPartyInvite { get; private set; }
        public List<PartyMatchRowDto> PartyMatchRows { get; } = new List<PartyMatchRowDto>();
        public int PartyAppliedMatchId { get; private set; }
        public PartyApplicantDto PendingPartyApplicant { get; private set; }

        public TradeIncomingDto PendingTradeIncoming { get; private set; }
        public TradeUpdateDto ActiveTrade { get; private set; }

        public StallOwnInnerDto OwnStall { get; private set; }
        public StallViewDto ViewingStall { get; private set; }
        public Dictionary<int, StallBadgeDto> StallBoards { get; } = new Dictionary<int, StallBadgeDto>();

        public List<QuestDefDto> QuestCatalog { get; } = new List<QuestDefDto>();
        public List<QuestStateEntryDto> QuestStates { get; } = new List<QuestStateEntryDto>();

        // Run #27 live system state
        public string LastAlchemyResultText { get; private set; } = string.Empty;
        public bool LastAlchemySuccess { get; private set; }

        public List<BankSlotDto> BankSlots { get; } = new List<BankSlotDto>();
        public int BankCapacity { get; private set; } = 36;
        public long BankGold { get; private set; }
        public bool BankOpen { get; private set; }
        public string ActiveBankNpcId { get; private set; } = "npc_ch_warehouse";

        public PetStateDto ActivePet { get; private set; }
        public GrowthPetStateDto ActiveGrowthPet { get; private set; }
        public MountInfoDto ActiveMount { get; private set; }
        public PetSettingsDto PetSettings { get; private set; } = new PetSettingsDto();

        public List<UniqueTimerDto> UniqueTimers { get; } = new List<UniqueTimerDto>();
        public double UniqueServerOffsetMs { get; private set; }
        public Dictionary<string, string> UniqueLastKillers { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public UniqueBoardDto UniqueBoard { get; private set; }

        public bool ReturnActive { get; private set; }
        public string ReturnKind { get; private set; } = "return";
        public float ReturnEndUnscaledTime { get; private set; }
        public float ReturnDurationSec { get; private set; } = 1f;
        public bool HasLastRecall { get; private set; }
        public Vector3 LastRecallPos { get; private set; }
        public bool HasLastDeath { get; private set; }
        public Vector3 LastDeathPos { get; private set; }

        public ReviveOfferDto PendingReviveOffer { get; private set; }

        private GameObject _mountVisualRoot;

        private bool _wasInJanganWalls;
        private bool _hasWallState;

        // Run #30 Live 3D Jangan Lobby Stage (Login orbit + CharSelect / CreateChar hero directly on Jangan Plaza!)
        public enum LobbyStageMode { Off, LoginOrbit, CharHero, CreateHero }
        public static readonly Vector3 LobbyPlazaAnchor = new Vector3(9650.9f, -4.85f, 1550.0f);
        public LobbyStageMode LobbyStage { get; private set; } = LobbyStageMode.Off;
        public bool IsLobby3DReady => _janganLoader != null && _janganLoader.CenterChunkReady;

        private GameObject _lobbyHeroRoot;
        private CharacterVisualComposer _lobbyHeroComposer;
        private string _lobbyHeroStyle;
        private string _lobbyHeroGender = "male";
        private float _lobbyHeroYawDeg = 162f;
        private float _lobbyOrbitYawDeg = 0f;
        // Phase 1 Login camera overrides ("our estimate" — loaded from data/resinfo_layouts_v49.json via RuntimeUI)
        private float _loginCamFocusX = 9651.0f;
        private float _loginCamFocusZ = 1567.7f;
        private float _loginCamAnchorY = -4.85f;
        private float _loginCamRadius = 46.0f;
        private float _loginCamHeight = 13.5f;
        private float _loginCamPivotHeight = 10.5f;
        private float _loginCamMaxYawDeg = 16.0f;
        private float _loginCamYawSpeed = 0.14f;
        private float _loginCamMinGroundClear = 2.6f;

        public void SetLoginCameraOverride(
            float focusX, float focusZ, float anchorY,
            float orbitRadius, float camHeightAboveAnchor, float pivotHeightAboveAnchor,
            float maxYawDeg, float yawSpeed, float minClearanceAboveGround)
        {
            _loginCamFocusX = focusX;
            _loginCamFocusZ = focusZ;
            _loginCamAnchorY = anchorY;
            if (orbitRadius > 5f) _loginCamRadius = orbitRadius;
            _loginCamHeight = camHeightAboveAnchor;
            _loginCamPivotHeight = pivotHeightAboveAnchor;
            _loginCamMaxYawDeg = Mathf.Clamp(maxYawDeg, 0f, 35f);
            _loginCamYawSpeed = Mathf.Max(0.01f, yawSpeed);
            _loginCamMinGroundClear = Mathf.Max(1.0f, minClearanceAboveGround);
        }

        private void ComputeLoginOrbitCamera(out Vector3 camPos, out Vector3 pivot)
        {
            // Wide non-clipping south-side framing of Jangan South Gate & Golden Dragon Statue (top ~24.3m @ 46m, FOV 48°)
            float yawDeg = Mathf.Sin(Time.unscaledTime * _loginCamYawSpeed) * _loginCamMaxYawDeg;
            _lobbyOrbitYawDeg = yawDeg;
            float rad = yawDeg * Mathf.Deg2Rad;
            Vector3 focus = new Vector3(_loginCamFocusX, _loginCamAnchorY, _loginCamFocusZ);
            pivot = focus + Vector3.up * _loginCamPivotHeight;
            camPos = focus + new Vector3(Mathf.Sin(rad) * _loginCamRadius, _loginCamHeight, -Mathf.Cos(rad) * _loginCamRadius);
            float gy = _janganLoader != null && _janganLoader.HasHeights ? _janganLoader.SampleHeight(camPos.x, camPos.z) : _loginCamAnchorY;
            camPos.y = Mathf.Max(camPos.y, gy + _loginCamMinGroundClear);
        }
        private int _lobbyHeroLoadVersion;

        private Shader _cachedShader;

        public void Initialize(SroWsClient ws, TouchControls controls, AssetCacheManager cache = null, JanganWorldLoader janganLoader = null)
        {
            _ws = ws;
            _controls = controls;
            _cache = cache;
            _janganLoader = janganLoader;

            LoadClientPrefs();
            EnsureContainers();
            EnsureLightingAndCamera();
            EnsureAudioAndVfx();
            EnsureFallbackGround();
            EnsureTargetRing();
            ApplyGraphicsQuality();

            if (_janganLoader != null)
            {
                _janganLoader.OnFirstTerrainReady += HandleFirstTerrainReady;
                _janganLoader.OnCenterChunkReady += HandleCenterChunkReady;
                _janganLoader.OnWalkableStaticsSpawned += HandleWalkableStaticsSpawned;
            }

            _ws.OnZoneInit += HandleZoneInit;
            _ws.OnZoneTransfer += HandleZoneTransfer;
            _ws.OnStateDelta += HandleStateDelta;
            _ws.OnEntityMove += HandleEntityMove;
            _ws.OnEntityStop += HandleEntityStop;
            _ws.OnEntityHp += HandleEntityHp;
            _ws.OnCombatEvent += HandleCombatEvent;
            _ws.OnCombatDeath += HandleCombatDeath;
            _ws.OnInvUpdate += HandleInvUpdate;
            _ws.OnMasteryUpdate += HandleMasteryUpdate;
            _ws.OnSkillsUpdate += HandleSkillsUpdate;
            _ws.OnBuffsUpdate += HandleBuffsUpdate;
            _ws.OnSkillFire += HandleSkillFire;
            _ws.OnEntityTeleport += HandleEntityTeleport;
            _ws.OnStatsUpdate += HandleStatsUpdate;
            _ws.OnExchWallet += HandleExchWallet;
            _ws.OnServerError += HandleServerError;
            _ws.OnKick += HandleKick;
            _ws.OnDisconnected += HandleDisconnected;
            _ws.OnItemEnhanced += HandleItemEnhanced;
            _ws.OnStoneApplied += HandleStoneApplied;
            _ws.OnBankItems += HandleBankItems;
            _ws.OnPetState += HandlePetState;
            _ws.OnGrowthPetState += HandleGrowthPetState;
            _ws.OnMountUpdate += HandleMountUpdate;
            _ws.OnUniqueTimers += HandleUniqueTimers;
            _ws.OnUniqueBoard += HandleUniqueBoard;
            _ws.OnReturnBegin += HandleReturnBegin;
            _ws.OnReturnEnd += HandleReturnEnd;
            _ws.OnFxReturnStart += HandleFxReturnStart;
            _ws.OnFxReturnStop += HandleFxReturnStop;
            _ws.OnReviveOffer += HandleReviveOffer;
            _ws.OnReviveResult += HandleReviveResult;
            _ws.OnSysNotice += HandleSysNotice;
            _ws.OnGuildState += HandleGuildState;
            _ws.OnGuildInvited += HandleGuildInvited;
            _ws.OnGuildLeft += HandleGuildLeft;
            _ws.OnGuildBankState += HandleGuildBankState;
            _ws.OnGuildDirectory += HandleGuildDirectory;
            _ws.OnGuildLog += HandleGuildLog;
            _ws.OnPartyInvited += HandlePartyInvited;
            _ws.OnPartyUpdate += HandlePartyUpdate;
            _ws.OnPartyLeft += HandlePartyLeft;
            _ws.OnPartyMatchBoard += HandlePartyMatchBoard;
            _ws.OnPartyMatchApplication += HandlePartyMatchApplication;
            _ws.OnTradeIncoming += HandleTradeIncoming;
            _ws.OnTradeUpdate += HandleTradeUpdate;
            _ws.OnTradeClose += HandleTradeClose;
            _ws.OnStallOwn += HandleStallOwn;
            _ws.OnStallView += HandleStallView;
            _ws.OnStallViewClosed += HandleStallViewClosed;
            _ws.OnStallBoard += HandleStallBoard;
            _ws.OnQuestCatalog += HandleQuestCatalog;
            _ws.OnQuestState += HandleQuestState;
            _ws.OnQuestProgress += HandleQuestProgress;
            _ws.OnPvpCapeUpdate += HandlePvpCapeUpdate;
            _ws.OnDuelIncoming += HandleDuelIncoming;
            _ws.OnDuelStart += HandleDuelStart;
            _ws.OnDuelEnd += HandleDuelEnd;
            _ws.OnDuelDeclined += HandleDuelDeclined;
            _ws.OnCharInspectData += HandleCharInspectData;
            _ = LoadRuntimeDataV42Async();

            _controls.OnWorldTap += HandleWorldTap;
        }

        private void HandleFirstTerrainReady()
        {
            // Keep fallback ground plane active until real terrain chunks exist
            if (_groundPlane != null)
                _groundPlane.SetActive(false);

            // Snap player & entities (or live 3D lobby hero) onto authentic Jangan terrain surface immediately
            if (InWorld)
            {
                SnapEntitiesToTerrain();
                SnapCameraToTarget();
            }
            else if (_lobbyHeroRoot != null)
            {
                float gy = ResolveGroundY(LobbyPlazaAnchor.x, LobbyPlazaAnchor.z, LobbyPlazaAnchor.y);
                _lobbyHeroRoot.transform.position = new Vector3(LobbyPlazaAnchor.x, gy, LobbyPlazaAnchor.z);
            }
            OnWorldStateChanged?.Invoke();
        }

        private void HandleCenterChunkReady()
        {
            ResnapAllEntitiesToGround();
        }

        private void HandleWalkableStaticsSpawned()
        {
            ResnapAllEntitiesToGround();
        }

        private float ResolveGroundY(float x, float z, float refY)
        {
            if (_janganLoader != null)
                return _janganLoader.SnapToGroundSurface(new Vector3(x, refY, z), refY);
            return refY;
        }

        public void ResnapAllEntitiesToGround()
        {
            if (_janganLoader == null) return;
            foreach (var kv in _entities)
            {
                var e = kv.Value;
                if (e == null) continue;
                Vector3 basePos = e.Id == SelfEntityId ? _janganLoader.PushOutIfInsideObstacle(e.Position, 0.45f) : e.Position;
                float groundY = _janganLoader.SnapToGroundSurface(basePos, basePos.y);
                e.Position = new Vector3(basePos.x, groundY, basePos.z);
                if (e.Root != null)
                    e.Root.transform.position = e.Position;
                if (e.Id == SelfEntityId)
                    SelfPosition = e.Position;
            }
            if (_lobbyHeroRoot != null)
            {
                float gy = _janganLoader.SnapToGroundSurface(LobbyPlazaAnchor, LobbyPlazaAnchor.y);
                _lobbyHeroRoot.transform.position = new Vector3(LobbyPlazaAnchor.x, gy, LobbyPlazaAnchor.z);
            }
            if (_mountVisualRoot != null && InWorld)
            {
                float my = _janganLoader.SnapToGroundSurface(SelfPosition, SelfPosition.y);
                _mountVisualRoot.transform.position = new Vector3(_mountVisualRoot.transform.position.x, my, _mountVisualRoot.transform.position.z);
            }
        }

        private void SnapEntitiesToTerrain()
        {
            ResnapAllEntitiesToGround();
        }

        private void SnapCameraToTarget()
        {
            if (_mainCam == null) return;
            Vector3 pivot = InWorld ? SelfPosition + Vector3.up * 1.6f : Vector3.up * 1.5f;
            Quaternion rot = Quaternion.Euler(_controls.Pitch, _controls.Yaw, 0f);
            _mainCam.transform.position = pivot + rot * new Vector3(0f, 0f, -_controls.Distance);
            _mainCam.transform.LookAt(pivot);
        }

        private void OnDestroy()
        {
            if (_janganLoader != null)
            {
                _janganLoader.OnFirstTerrainReady -= HandleFirstTerrainReady;
                _janganLoader.OnCenterChunkReady -= HandleCenterChunkReady;
                _janganLoader.OnWalkableStaticsSpawned -= HandleWalkableStaticsSpawned;
            }
            if (_ws != null)
            {
                _ws.OnZoneInit -= HandleZoneInit;
                _ws.OnZoneTransfer -= HandleZoneTransfer;
                _ws.OnStateDelta -= HandleStateDelta;
                _ws.OnEntityMove -= HandleEntityMove;
                _ws.OnEntityStop -= HandleEntityStop;
                _ws.OnEntityHp -= HandleEntityHp;
                _ws.OnCombatEvent -= HandleCombatEvent;
                _ws.OnCombatDeath -= HandleCombatDeath;
                _ws.OnInvUpdate -= HandleInvUpdate;
                _ws.OnMasteryUpdate -= HandleMasteryUpdate;
                _ws.OnSkillsUpdate -= HandleSkillsUpdate;
                _ws.OnBuffsUpdate -= HandleBuffsUpdate;
                _ws.OnSkillFire -= HandleSkillFire;
                _ws.OnEntityTeleport -= HandleEntityTeleport;
                _ws.OnStatsUpdate -= HandleStatsUpdate;
                _ws.OnExchWallet -= HandleExchWallet;
                _ws.OnServerError -= HandleServerError;
                _ws.OnKick -= HandleKick;
                _ws.OnDisconnected -= HandleDisconnected;
                _ws.OnItemEnhanced -= HandleItemEnhanced;
                _ws.OnStoneApplied -= HandleStoneApplied;
                _ws.OnBankItems -= HandleBankItems;
                _ws.OnPetState -= HandlePetState;
                _ws.OnGrowthPetState -= HandleGrowthPetState;
                _ws.OnMountUpdate -= HandleMountUpdate;
                _ws.OnUniqueTimers -= HandleUniqueTimers;
                _ws.OnUniqueBoard -= HandleUniqueBoard;
                _ws.OnReturnBegin -= HandleReturnBegin;
                _ws.OnReturnEnd -= HandleReturnEnd;
                _ws.OnFxReturnStart -= HandleFxReturnStart;
                _ws.OnFxReturnStop -= HandleFxReturnStop;
                _ws.OnReviveOffer -= HandleReviveOffer;
                _ws.OnReviveResult -= HandleReviveResult;
                _ws.OnSysNotice -= HandleSysNotice;
                _ws.OnGuildState -= HandleGuildState;
                _ws.OnGuildInvited -= HandleGuildInvited;
                _ws.OnGuildLeft -= HandleGuildLeft;
                _ws.OnGuildBankState -= HandleGuildBankState;
                _ws.OnGuildDirectory -= HandleGuildDirectory;
                _ws.OnPvpCapeUpdate -= HandlePvpCapeUpdate;
                _ws.OnDuelIncoming -= HandleDuelIncoming;
                _ws.OnDuelStart -= HandleDuelStart;
                _ws.OnDuelEnd -= HandleDuelEnd;
                _ws.OnDuelDeclined -= HandleDuelDeclined;
                _ws.OnCharInspectData -= HandleCharInspectData;
                _ws.OnGuildLog -= HandleGuildLog;
                _ws.OnPartyInvited -= HandlePartyInvited;
                _ws.OnPartyUpdate -= HandlePartyUpdate;
                _ws.OnPartyLeft -= HandlePartyLeft;
                _ws.OnPartyMatchBoard -= HandlePartyMatchBoard;
                _ws.OnPartyMatchApplication -= HandlePartyMatchApplication;
                _ws.OnTradeIncoming -= HandleTradeIncoming;
                _ws.OnTradeUpdate -= HandleTradeUpdate;
                _ws.OnTradeClose -= HandleTradeClose;
                _ws.OnStallOwn -= HandleStallOwn;
                _ws.OnStallView -= HandleStallView;
                _ws.OnStallViewClosed -= HandleStallViewClosed;
                _ws.OnStallBoard -= HandleStallBoard;
                _ws.OnQuestCatalog -= HandleQuestCatalog;
                _ws.OnQuestState -= HandleQuestState;
                _ws.OnQuestProgress -= HandleQuestProgress;
            }
            if (_controls != null)
            {
                _controls.OnWorldTap -= HandleWorldTap;
            }
            if (_janganLoader != null)
            {
                _janganLoader.OnFirstTerrainReady -= HandleFirstTerrainReady;
            }
        }

        private void Update()
        {
            if (!InWorld)
            {
                if (LobbyStage != LobbyStageMode.Off)
                {
                    _janganLoader?.UpdateStreaming(LobbyPlazaAnchor);
                }
                return;
            }

            float dt = Time.deltaTime;
            if (_hpPotCd > 0f) _hpPotCd = Mathf.Max(0f, _hpPotCd - dt);
            if (_mpPotCd > 0f) _mpPotCd = Mathf.Max(0f, _mpPotCd - dt);
            TickCooldownsAndZerk(dt);
            StepPendingCastAndDelayedVfx(dt);
            StepEntityMovement(dt);
            StepJoystickMovement(dt);
            StepTrace(dt);
            StepAutoWalk(dt);
            StepAlwaysOnAutoPot(dt);
            UpdateTargetRing();
            StepAutoHunt(dt);
            _janganLoader?.UpdateStreaming(SelfPosition);
        }

        public void EnterLobby3DStage(LobbyStageMode mode)
        {
            if (_cache == null || _janganLoader == null || !_cache.HasAnyBasePackInstalled())
            {
                LobbyStage = LobbyStageMode.Off;
                return;
            }
            LobbyStage = mode;
            EnsureLightingAndCamera();
            EnsureAudioAndVfx();
            float drawDist = GraphicsQuality == 0 ? 65f : GraphicsQuality == 1 ? 105f : 150f;
            SyncFogToCull(drawDist);
            _vfx?.EnsureSilkroadSkyDome(_mainCam);

            if (_lobbyHeroRoot != null)
                _lobbyHeroRoot.SetActive(mode == LobbyStageMode.CharHero || mode == LobbyStageMode.CreateHero);

            // Stream Jangan Town Plaza seamlessly (no-op if already loaded!)
            _ = _janganLoader.LoadZoneAsync("jangan_province", LobbyPlazaAnchor);
            SnapLobbyCameraImmediate();
        }

        public void ExitLobby3DStage(bool unloadTerrain)
        {
            LobbyStage = LobbyStageMode.Off;
            _lobbyHeroLoadVersion++;
            if (_lobbyHeroRoot != null)
            {
                Destroy(_lobbyHeroRoot);
                _lobbyHeroRoot = null;
            }
            _lobbyHeroComposer = null;
            _lobbyHeroStyle = null;
            if (unloadTerrain)
                _janganLoader?.Unload();
        }

        public void AddLobbyHeroYaw(float deltaDeg)
        {
            _lobbyHeroYawDeg += deltaDeg;
            if (_lobbyHeroRoot != null)
                _lobbyHeroRoot.transform.localRotation = Quaternion.Euler(0f, _lobbyHeroYawDeg, 0f);
        }

        public void ShowLobbyHeroSelection(string style, string armorClass, string weaponId)
        {
            string gender = (!string.IsNullOrEmpty(style) && style.IndexOf("woman", StringComparison.OrdinalIgnoreCase) >= 0)
                ? "female"
                : "male";
            string racePrefix = (!string.IsNullOrEmpty(style) && style.StartsWith("europe", StringComparison.OrdinalIgnoreCase))
                ? "eu_"
                : "";
            string ac = string.IsNullOrEmpty(armorClass) ? "heavy" : armorClass.ToLowerInvariant();
            if (ac != "heavy" && ac != "light" && ac != "clothes") ac = "heavy";
            string pfx = $"{racePrefix}{ac}01";
            var eq = new EquipSlotsDto
            {
                head = new InvItemDto { itemId = $"{pfx}_head", qty = 1 },
                shoulder = new InvItemDto { itemId = $"{pfx}_shoulder", qty = 1 },
                chest = new InvItemDto { itemId = $"{pfx}_chest", qty = 1 },
                gloves = new InvItemDto { itemId = $"{pfx}_gloves", qty = 1 },
                pants = new InvItemDto { itemId = $"{pfx}_pants", qty = 1 },
                boots = new InvItemDto { itemId = $"{pfx}_boots", qty = 1 },
                weapon = string.IsNullOrEmpty(weaponId) ? null : new InvItemDto { itemId = weaponId, qty = 1 }
            };
            ShowLobbyHero(style, gender, eq);
        }

        public void ShowLobbyHero(string style, string gender, EquipSlotsDto equip)
        {
            if (_cache == null || string.IsNullOrEmpty(style)) return;
            if (LobbyStage == LobbyStageMode.Off)
                EnterLobby3DStage(LobbyStageMode.CharHero);

            _lobbyHeroGender = string.IsNullOrEmpty(gender) ? "male" : gender;
            bool styleChanged = style != _lobbyHeroStyle || _lobbyHeroRoot == null;
            _lobbyHeroStyle = style;

            if (!styleChanged && _lobbyHeroComposer != null)
            {
                _lobbyHeroRoot.SetActive(LobbyStage == LobbyStageMode.CharHero || LobbyStage == LobbyStageMode.CreateHero);
                _ = _lobbyHeroComposer.ApplyEquipmentAsync(_lobbyHeroGender, equip ?? new EquipSlotsDto(), true);
                return;
            }

            int ver = ++_lobbyHeroLoadVersion;
            _ = LoadLobbyHeroAsync(style, _lobbyHeroGender, equip ?? new EquipSlotsDto(), ver);
        }

        private async Task LoadLobbyHeroAsync(string style, string gender, EquipSlotsDto equip, int ver)
        {
            try
            {
                string local = await _cache.EnsureFileAsync($"characters/{style}/base.glb");
                if (ver != _lobbyHeroLoadVersion || string.IsNullOrEmpty(local)) return;

                var gltf = new GltfImport(materialGenerator: AndroidSafeMaterialGenerator.Instance);
                if (!await gltf.Load(new Uri(local).AbsoluteUri)) return;
                if (ver != _lobbyHeroLoadVersion) return;

                if (_lobbyHeroRoot != null) Destroy(_lobbyHeroRoot);
                _lobbyHeroComposer = null;

                float gy = ResolveGroundY(LobbyPlazaAnchor.x, LobbyPlazaAnchor.z, LobbyPlazaAnchor.y);
                _lobbyHeroRoot = new GameObject($"LobbyHero_{style}");
                _lobbyHeroRoot.transform.SetParent(transform, false);
                _lobbyHeroRoot.transform.position = new Vector3(LobbyPlazaAnchor.x, gy, LobbyPlazaAnchor.z);
                _lobbyHeroRoot.transform.localRotation = Quaternion.Euler(0f, _lobbyHeroYawDeg, 0f);
                _lobbyHeroRoot.transform.localScale = Vector3.one * 0.15f;

                if (!await gltf.InstantiateMainSceneAsync(_lobbyHeroRoot.transform)) return;
                if (ver != _lobbyHeroLoadVersion) return;

                var anim = _lobbyHeroRoot.GetComponentInChildren<Animation>();
                if (anim != null)
                {
                    var clip = anim.GetClip("idle") ?? anim.GetClip("stand01");
                    if (clip != null)
                    {
                        anim[clip.name].wrapMode = WrapMode.Loop;
                        anim.Play(clip.name);
                    }
                }
                _lobbyHeroComposer = new CharacterVisualComposer(_cache, _lobbyHeroRoot);
                await _lobbyHeroComposer.ApplyEquipmentAsync(gender, equip, true);
                if (_lobbyHeroRoot != null)
                    _lobbyHeroRoot.SetActive(LobbyStage == LobbyStageMode.CharHero || LobbyStage == LobbyStageMode.CreateHero);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WorldManager] Lobby hero load warning: {ex.Message}");
            }
        }

        private void SnapLobbyCameraImmediate()
        {
            if (_mainCam == null) return;
            if (LobbyStage == LobbyStageMode.LoginOrbit)
            {
                ComputeLoginOrbitCamera(out Vector3 camPos, out Vector3 gatePivot);
                _mainCam.transform.position = camPos;
                _mainCam.transform.LookAt(gatePivot);
            }
            else if (LobbyStage == LobbyStageMode.CharHero || LobbyStage == LobbyStageMode.CreateHero)
            {
                // Run #45 (41208.mp4): Pull camera slightly back and raise lookAt so Golden Dragon Statue head clears the top!
                float gy = ResolveGroundY(LobbyPlazaAnchor.x, LobbyPlazaAnchor.z, LobbyPlazaAnchor.y);
                Vector3 heroBase = new Vector3(LobbyPlazaAnchor.x, gy, LobbyPlazaAnchor.z);
                bool shiftRight = LobbyStage == LobbyStageMode.CreateHero;
                Vector3 pivot = heroBase + new Vector3(shiftRight ? 1.15f : 0f, 2.35f, 1.5f);
                Vector3 camPos = heroBase + new Vector3(shiftRight ? 1.15f : 0f, 1.55f, -6.4f);
                _mainCam.transform.position = camPos;
                _mainCam.transform.LookAt(pivot);
            }
        }

        private void TickCooldownsAndZerk(float dt)
        {
            if (SkillCooldowns.Count > 0)
            {
                var keys = new List<string>(SkillCooldowns.Keys);
                for (int i = 0; i < keys.Count; i++)
                {
                    string k = keys[i];
                    float rem = SkillCooldowns[k] - dt;
                    if (rem <= 0f) SkillCooldowns.Remove(k);
                    else SkillCooldowns[k] = rem;
                }
            }
            if (ZerkActive)
            {
                ZerkRemainingSec -= dt;
                if (ZerkRemainingSec <= 0f)
                {
                    ZerkActive = false;
                    ZerkRemainingSec = 0f;
                    _vfx?.SetBerserkAura(null, false);
                    OnStatusMessage?.Invoke("Berserk ended");
                    OnWorldStateChanged?.Invoke();
                }
            }
            if (_combatStanceTimer > 0f)
                _combatStanceTimer = Mathf.Max(0f, _combatStanceTimer - dt);
            if (_trailTimer > 0f)
            {
                _trailTimer -= dt;
                if (_trailTimer <= 0f)
                    _selfVisualComposer?.SetWeaponTrailEmitting(false);
            }
        }

        public void ActivateZerk()
        {
            if (!InWorld || SelfDead) return;
            if (SelfZerkOrbs < 5)
            {
                OnStatusMessage?.Invoke($"Zerk needs 5 orbs ({SelfZerkOrbs}/5)");
                return;
            }
            SelfZerkOrbs = 0;
            ZerkActive = true;
            ZerkRemainingSec = 60f;
            _sfx?.PlayBuffOrZerk();
            if (_entities.TryGetValue(SelfEntityId, out var selfEnt) && selfEnt.Root != null)
            {
                _vfx?.SpawnAuraRing(selfEnt.Position, new Color(1f, 0.34f, 0.14f, 1f), 1.4f);
                _vfx?.SetBerserkAura(selfEnt.Root.transform, true);
            }
            OnStatusMessage?.Invoke("BERSERK MODE!");
            OnWorldStateChanged?.Invoke();
        }

        public int GetPotionCount(string idPrefix)
        {
            if (InventoryBag == null) return 0;
            int total = 0;
            for (int i = 0; i < InventoryBag.Length; i++)
            {
                var it = InventoryBag[i];
                if (it != null && !string.IsNullOrEmpty(it.itemId) && it.itemId.StartsWith(idPrefix, StringComparison.OrdinalIgnoreCase))
                    total += Mathf.Max(1, it.qty);
            }
            return total;
        }

        public void UseQuickMpPotion()
        {
            if (!InWorld || _ws == null || InventoryBag == null || _mpPotCd > 0f) return;
            for (int i = 0; i < InventoryBag.Length; i++)
            {
                var item = InventoryBag[i];
                if (item != null && !string.IsNullOrEmpty(item.itemId) && item.itemId.StartsWith("mp_potion", StringComparison.OrdinalIgnoreCase))
                {
                    _mpPotCd = 0.8f;
                    _ws.SendInvUse(i);
                    _sfx?.PlayPotion();
                    OnFloatingDamage?.Invoke(SelfPosition + Vector3.up * 2.5f, "+MP", new Color(0.32f, 0.76f, 1f));
                    OnStatusMessage?.Invoke("Used MP potion");
                    return;
                }
            }
            OnStatusMessage?.Invoke("No MP potion in bag");
        }

        public void RaiseMastery(string masteryId)
        {
            if (_ws == null || !_ws.IsConnected || string.IsNullOrEmpty(masteryId)) return;
            _ws.SendMasteryRaise(masteryId);
        }

        public void LearnSkill(string skillId)
        {
            if (_ws == null || !_ws.IsConnected || string.IsNullOrEmpty(skillId)) return;
            _ws.SendSkillLearn(skillId);
        }

        public bool HasLearnedSkillGroup(string groupId)
        {
            return GetLearnedSkillLevel(groupId) > 0;
        }

        public int GetLearnedSkillLevel(string groupId)
        {
            if (string.IsNullOrEmpty(groupId) || KnownSkills.Count == 0) return 0;
            string prefix = groupId + "_";
            int best = 0;
            foreach (string sk in KnownSkills)
            {
                if (string.IsNullOrEmpty(sk)) continue;
                if (string.Equals(sk, groupId, StringComparison.OrdinalIgnoreCase))
                {
                    if (best < 1) best = 1;
                    continue;
                }
                if (sk.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && sk.Length > prefix.Length)
                {
                    string tail = sk.Substring(prefix.Length);
                    if (int.TryParse(tail, out int rank) && rank > best)
                        best = rank;
                }
            }
            return best;
        }

        public static string StripSkillRankSuffix(string idOrGroup)
        {
            if (string.IsNullOrEmpty(idOrGroup)) return string.Empty;
            int idx = idOrGroup.LastIndexOf('_');
            if (idx > 0 && idx < idOrGroup.Length - 1)
            {
                string tail = idOrGroup.Substring(idx + 1);
                bool allDigits = true;
                for (int i = 0; i < tail.Length; i++)
                    if (!char.IsDigit(tail[i])) { allDigits = false; break; }
                if (allDigits) return idOrGroup.Substring(0, idx);
            }
            return idOrGroup;
        }

        public static float GetBuffRemainingSeconds(BuffDto b)
        {
            if (b == null || b.expiresAt <= 0d) return 0f;
            double nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            // Server sends Unix milliseconds; guard gracefully if seconds are ever sent
            double expMs = b.expiresAt < 10_000_000_000d ? b.expiresAt * 1000d : b.expiresAt;
            return (float)Math.Max(0d, (expMs - nowMs) / 1000d);
        }

        public static bool IsSelfOrBuffSkill(string groupId)
        {
            string s = (groupId ?? string.Empty).ToLowerInvariant();
            return s.Contains("buff") || s.Contains("shield") || s.Contains("wall") ||
                   s.Contains("ganggi") || s.Contains("gongup") || s.Contains("gigongta") ||
                   s.Contains("gyeonggong") || s.Contains("heal") || s.Contains("cure") ||
                   s.Contains("imbue") || s.Contains("force_cold") || s.Contains("force_fire") ||
                   s.Contains("force_light") || s.Contains("river") || s.Contains("flame_body") ||
                   s.Contains("snow") || s.Contains("grass") || s.Contains("concentration") ||
                   s.Contains("piercing") || s.Contains("harmony") || s.Contains("mental") ||
                   s.Contains("holy") || s.Contains("bless") || s.Contains("resurrect") ||
                   s.Contains("speed") || s.Contains("guard");
        }

        public float GetSkillCastRange(string normGroup)
        {
            if (IsSelfOrBuffSkill(normGroup)) return 0f;
            if (!string.IsNullOrEmpty(normGroup) && _dbSkillRanges.TryGetValue(normGroup, out float dbRng) && dbRng > 0.5f)
                return dbRng;
            string s = (normGroup ?? string.Empty).ToLowerInvariant();
            if (s.Contains("bow") || s.Contains("pacheon") || s.Contains("crossbow") ||
                s.Contains("fire_wave") || s.Contains("light_nuke") || s.Contains("cold_nuke") ||
                s.Contains("lion") || s.Contains("thunder") || s.Contains("bolt") || s.Contains("nuke") ||
                s.Contains("wave") || s.Contains("meteor") || s.Contains("spear_throw") ||
                s.Contains("gigongsul") || s.Contains("wizard_") || s.Contains("warlock_"))
                return 11.5f;
            return 3.2f; // real vSRO melee range fallback
        }

        private async Task LoadRuntimeDataV42Async()
        {
            if (_runtimeDataLoaded || _cache == null) return;
            _runtimeDataLoaded = true;
            try
            {
                var dto = await _cache.LoadJsonAsync<RuntimeDataV42Dto>("data/vsro_runtime_data_v42.json");
                if (dto?.skills != null)
                {
                    for (int i = 0; i < dto.skills.Length; i++)
                    {
                        var sk = dto.skills[i];
                        if (sk != null && !string.IsNullOrEmpty(sk.g) && sk.r > 0f)
                            _dbSkillRanges[sk.g] = sk.r;
                    }
                    Debug.Log($"[WorldManager] Loaded {_dbSkillRanges.Count} real SRO_VT_SHARD skill ranges from v42 pack");
                }
            }
            catch { }
        }

        private void StepPendingCastAndDelayedVfx(float dt)
        {
            if (_macroGcdTimer > 0f) _macroGcdTimer -= dt;

            // Synchronized Particles.pk2 slash arc (~0.12s into swing impact frame)
            if (!string.IsNullOrEmpty(_delayedVfxGroup))
            {
                _delayedVfxTimer -= dt;
                if (_delayedVfxTimer <= 0f)
                {
                    string vg = _delayedVfxGroup;
                    int vt = _delayedVfxTargetId;
                    _delayedVfxGroup = null;
                    if (_entities.TryGetValue(SelfEntityId, out var se))
                    {
                        Vector3 tgtPos = _entities.TryGetValue(vt, out var te) && te != null
                            ? te.Position
                            : se.Position + (se.Root != null ? se.Root.transform.forward * 3f : Vector3.forward * 3f);
                        _vfx?.SpawnSkillVfx(vg, se.Position, tgtPos, true);
                    }
                }
            }

            // Pending melee/ranged skill cast: walk up to range FIRST, never swing in thin air!
            if (string.IsNullOrEmpty(_pendingCastGroup)) return;
            if (SelfDead || _ws == null || !_ws.IsConnected) { _pendingCastGroup = null; return; }
            if (!_entities.TryGetValue(_pendingCastTargetId, out var tgt) || tgt == null || tgt.Dead || tgt.Hp <= 0)
            {
                _pendingCastGroup = null;
                return;
            }
            float dx = tgt.Position.x - SelfPosition.x;
            float dz = tgt.Position.z - SelfPosition.z;
            float distXZ = Mathf.Sqrt(dx * dx + dz * dz);
            if (distXZ <= _pendingCastRange + 0.35f)
            {
                string g = _pendingCastGroup;
                int tid = _pendingCastTargetId;
                _pendingCastGroup = null;
                ExecuteSkillCastNow(g, tgt);
                return;
            }
            _pendingCastWalkRefresh -= dt;
            if (_pendingCastWalkRefresh <= 0f)
            {
                _pendingCastWalkRefresh = 0.45f;
                _ws.SendMoveClick(tgt.Position.x, tgt.Position.z);
            }
        }

        public void CastSkillGroup(string groupId)
        {
            if (_ws == null || !_ws.IsConnected || string.IsNullOrEmpty(groupId)) return;
            string normGroup = StripSkillRankSuffix(groupId);
            if (!HasLearnedSkillGroup(normGroup))
            {
                OnStatusMessage?.Invoke("Learn this skill first in SKL");
                return;
            }
            if (SkillCooldowns.ContainsKey(normGroup)) return;

            bool isBuff = IsSelfOrBuffSkill(normGroup);
            var target = SelectedTarget;
            if (!isBuff)
            {
                if (target == null || target.Dead || target.Hp <= 0 || (target.Kind != "monster" && !IsHostilePlayer(target)))
                {
                    target = TargetNearestHostile(30f);
                }
                if (target == null || target.Dead || target.Hp <= 0)
                {
                    if (!AutoHuntEnabled) OnStatusMessage?.Invoke("Select a monster target first");
                    return;
                }
                float range = GetSkillCastRange(normGroup);
                float dx = target.Position.x - SelfPosition.x;
                float dz = target.Position.z - SelfPosition.z;
                float distXZ = Mathf.Sqrt(dx * dx + dz * dz);
                if (range > 0f && distXZ > range)
                {
                    // Queue pending cast & auto-walk into range FIRST — ZERO thin-air swings!
                    _pendingCastGroup = normGroup;
                    _pendingCastTargetId = target.Id;
                    _pendingCastRange = range;
                    _pendingCastWalkRefresh = 0.45f;
                    _ws.SendMoveClick(target.Position.x, target.Position.z);
                    return;
                }
            }

            _pendingCastGroup = null;
            ExecuteSkillCastNow(normGroup, isBuff ? null : target);
        }

        private void ExecuteSkillCastNow(string normGroup, WorldEntity target)
        {
            _ws.SendSkillCast(normGroup, target != null ? target.Id : 0);
            float cd = GameCatalogs.TryFindSkillByGroup(normGroup, out var def) && def.CooldownSec > 0f ? def.CooldownSec : 3f;
            SkillCooldowns[normGroup] = cd + 0.15f; // 0.15s cooldown margin prevents ERR_COOLDOWN spam
            _macroGcdTimer = 0.35f;
            _combatStanceTimer = 4.5f;
            TriggerWeaponTrail(0.45f);
            _sfx?.PlaySkillCast(normGroup);
            if (!AutoHuntEnabled)
                OnStatusMessage?.Invoke($"Cast: {GameCatalogs.GetSkillDisplayName(normGroup)}");
            if (_entities.TryGetValue(SelfEntityId, out var selfEnt))
            {
                PlaySkillAnimation(selfEnt, normGroup);
                if (IsSelfOrBuffSkill(normGroup))
                {
                    _vfx?.SpawnSkillVfx(normGroup, selfEnt.Position, selfEnt.Position, true);
                }
                else
                {
                    // Schedule slash VFX ~0.12s into swing impact frame
                    _delayedVfxGroup = normGroup;
                    _delayedVfxTargetId = target != null ? target.Id : 0;
                    _delayedVfxTimer = 0.12f;
                }
            }
        }

        public void BuyMallItem(string itemId)
        {
            if (_ws == null || !_ws.IsConnected || string.IsNullOrEmpty(itemId)) return;
            _ws.SendMallBuy(itemId);
            OnStatusMessage?.Invoke($"Buying {GameCatalogs.GetItemDisplayName(itemId)}...");
        }

        public void ShopBuy(string npcId, string itemId, int qty = 1)
        {
            if (_ws == null || !_ws.IsConnected || string.IsNullOrEmpty(npcId) || string.IsNullOrEmpty(itemId)) return;
            _ws.SendShopBuy(npcId, itemId, qty);
        }

        public void ShopSell(string npcId, int bagSlot, int qty = 1)
        {
            if (_ws == null || !_ws.IsConnected || string.IsNullOrEmpty(npcId)) return;
            _ws.SendShopSell(npcId, bagSlot, qty);
        }

        public void UseTeleport(string teleporterId, string destId)
        {
            if (_ws == null || !_ws.IsConnected || string.IsNullOrEmpty(teleporterId) || string.IsNullOrEmpty(destId)) return;
            _ws.SendTeleportUse(teleporterId, destId);
        }

        public void RequestOpenNpc(WorldEntity npc)
        {
            if (npc == null || npc.Kind != "npc") return;
            OnNpcInteractRequested?.Invoke(npc);
        }

        private void HandleMasteryUpdate(MasteryUpdateDto dto)
        {
            if (dto == null || string.IsNullOrEmpty(dto.masteryId)) return;
            SelfMasteries[dto.masteryId] = dto.level;
            SelfSp = dto.sp;
            OnStatusMessage?.Invoke($"{dto.masteryId} Lv.{dto.level}");
            OnWorldStateChanged?.Invoke();
        }

        private void HandleSkillsUpdate(SkillsUpdateDto dto)
        {
            if (dto == null) return;
            KnownSkills.Clear();
            if (dto.known != null)
            {
                for (int i = 0; i < dto.known.Length; i++)
                {
                    if (!string.IsNullOrEmpty(dto.known[i]))
                        KnownSkills.Add(dto.known[i]);
                }
            }
            SelfSp = dto.sp;
            OnWorldStateChanged?.Invoke();
        }

        private void HandleBuffsUpdate(BuffsUpdateDto dto)
        {
            if (dto == null || dto.id != SelfEntityId) return;
            int prevCount = ActiveBuffs.Count;
            ActiveBuffs.Clear();
            if (dto.buffs != null) ActiveBuffs.AddRange(dto.buffs);
            if (ActiveBuffs.Count > prevCount && _entities.TryGetValue(SelfEntityId, out var selfEnt))
            {
                _sfx?.PlayBuffOrZerk();
                _vfx?.SpawnAuraRing(selfEnt.Position, new Color(1f, 0.86f, 0.35f, 0.92f), 1.0f);
            }
            OnWorldStateChanged?.Invoke();
        }

        private void HandleSkillFire(SkillFireDto dto)
        {
            if (dto == null) return;
            if (_entities.TryGetValue(dto.id, out var src) && !src.Dead)
            {
                PlaySkillAnimation(src, dto.skillId);
                Vector3 tgtPos = _entities.TryGetValue(dto.targetId, out var tgt)
                    ? tgt.Position
                    : src.Position + (src.Root != null ? src.Root.transform.forward * 3f : Vector3.forward * 3f);
                if (dto.id == SelfEntityId || dto.targetId == SelfEntityId || !HideOtherPlayersVfx)
                {
                    bool isSelfCast = dto.id == SelfEntityId || dto.targetId == SelfEntityId;
                    if (isSelfCast) _sfx?.PlaySkillImpact(dto.skillId);
                    _vfx?.SpawnSkillVfx(dto.skillId, src.Position, tgtPos, isSelfCast);
                    if (dto.id == SelfEntityId) TriggerWeaponTrail(0.42f);
                }
            }
        }

        private void HandleExchWallet(ExchWalletDto dto)
        {
            if (dto == null) return;
            SelfJadeUnits = dto.jadeUnits;
            SelfJade = dto.jadeUnits / 100L;
            BankGold = dto.gold;
            if (_walletPeekActive)
            {
                _walletPeekActive = false;
                if (!BankOpen) _ws?.SendExchClose();
            }
            OnWorldStateChanged?.Invoke();
        }

        public void RefreshWalletBalance()
        {
            if (_ws == null || !_ws.IsConnected) return;
            _walletPeekActive = !BankOpen;
            _ws.SendExchOpen();
        }

        // =================== Run #27: Alchemy, Storage, Pets/Mounts, Uniques, Return, Revive ===================

        private static readonly string[] ServerEquipOrder =
        {
            "weapon", "shield", "head", "shoulder", "chest", "gloves", "pants", "boots",
            "avatarDress", "avatarHat", "avatarAttach", "earring", "necklace", "ringL", "ringR"
        };

        public static string EquipSlotIndexToName(int idx) =>
            idx >= 0 && idx < ServerEquipOrder.Length ? ServerEquipOrder[idx] : string.Empty;

        public InvItemDto GetEquipSlotItem(int idx)
        {
            if (EquippedSlots == null || idx < 0 || idx >= ServerEquipOrder.Length) return null;
            switch (idx)
            {
                case 0: return EquippedSlots.weapon;
                case 1: return EquippedSlots.shield;
                case 2: return EquippedSlots.head;
                case 3: return EquippedSlots.shoulder;
                case 4: return EquippedSlots.chest;
                case 5: return EquippedSlots.gloves;
                case 6: return EquippedSlots.pants;
                case 7: return EquippedSlots.boots;
                case 8: return EquippedSlots.avatarDress;
                case 9: return EquippedSlots.avatarHat;
                case 10: return EquippedSlots.avatarAttach;
                case 11: return EquippedSlots.earring;
                case 12: return EquippedSlots.necklace;
                case 13: return EquippedSlots.ringL;
                case 14: return EquippedSlots.ringR;
                default: return null;
            }
        }

        public InvItemDto GetItemInContainer(string container, int slot)
        {
            if (container == "equip") return GetEquipSlotItem(slot);
            if (InventoryBag != null && slot >= 0 && slot < InventoryBag.Length) return InventoryBag[slot];
            return null;
        }

        public void EnhanceItem(int elixirBagSlot, string targetContainer, int targetSlot, int powderBagSlot = -1)
        {
            if (_ws == null || !_ws.IsConnected) { OnStatusMessage?.Invoke("Not connected"); return; }
            _sfx?.PlayAlchemyStart();
            _ws.SendItemEnhance(elixirBagSlot, targetContainer, targetSlot, powderBagSlot);
            OnStatusMessage?.Invoke("Enhancing item...");
        }

        public void ApplyMagicStone(string targetContainer, int targetSlot, int stoneBagSlot)
        {
            if (_ws == null || !_ws.IsConnected) { OnStatusMessage?.Invoke("Not connected"); return; }
            _sfx?.PlayAlchemyStart();
            _ws.SendStoneApply(targetContainer, targetSlot, stoneBagSlot);
            OnStatusMessage?.Invoke("Applying magic stone...");
        }

        private void HandleItemEnhanced(ItemEnhancedDto dto)
        {
            if (dto == null) return;
            string tc = dto.target != null ? dto.target.c : "bag";
            int ti = dto.target != null ? dto.target.i : -1;
            var it = GetItemInContainer(tc, ti);
            string nm = it != null && !string.IsNullOrEmpty(it.itemId) ? GameCatalogs.FormatItemName(it.itemId) : "Item";
            LastAlchemySuccess = dto.success;
            LastAlchemyResultText = dto.success
                ? $"SUCCESS! {nm} +{dto.plus}!"
                : $"Enhancement failed ({nm} +{dto.plus})";
            if (dto.success)
            {
                _sfx?.PlayAlchemySuccess();
                if (_entities.TryGetValue(SelfEntityId, out var selfEnt))
                {
                    _vfx?.SpawnAuraRing(selfEnt.Position, new Color(1f, 0.86f, 0.25f, 1f), 1.3f);
                    _vfx?.SpawnLevelUpAura(selfEnt.Position);
                }
                if (tc == "equip") ApplySelfEquipmentVisuals(true);
            }
            else
            {
                _sfx?.PlayAlchemyFail();
            }
            OnAlchemyResult?.Invoke(dto.success, LastAlchemyResultText);
            OnStatusMessage?.Invoke(LastAlchemyResultText);
            OnWorldStateChanged?.Invoke();
        }

        private void HandleStoneApplied(StoneAppliedDto dto)
        {
            if (dto == null) return;
            LastAlchemySuccess = dto.success;
            LastAlchemyResultText = dto.success
                ? $"STONE SUCCESS! ({dto.effect})"
                : $"Stone failed ({dto.effect})";
            if (dto.success) _sfx?.PlayAlchemySuccess();
            else _sfx?.PlayAlchemyFail();
            OnAlchemyResult?.Invoke(dto.success, LastAlchemyResultText);
            OnStatusMessage?.Invoke(LastAlchemyResultText);
            OnWorldStateChanged?.Invoke();
        }

        public void OpenBankSession(string rawNpcId)
        {
            if (_ws == null || !_ws.IsConnected) return;
            ActiveBankNpcId = GameCatalogs.NormalizeStorageNpcId(rawNpcId);
            BankOpen = true;
            _walletPeekActive = false;
            _ws.SendExchOpen();
        }

        public void CloseBankSession()
        {
            if (!BankOpen) return;
            BankOpen = false;
            _ws?.SendExchClose();
        }

        public void BankDepositItem(int bagSlot, int qty = 999)
        {
            if (_ws == null || !_ws.IsConnected) return;
            _ws.SendBankDepositItem(ActiveBankNpcId, bagSlot, qty);
        }

        public void BankWithdrawItem(int bankSlot, int qty = 999)
        {
            if (_ws == null || !_ws.IsConnected) return;
            _ws.SendBankWithdrawItem(ActiveBankNpcId, bankSlot, qty);
        }

        public void BankMoveItem(int fromSlot, int toSlot)
        {
            if (_ws == null || !_ws.IsConnected || fromSlot == toSlot || fromSlot < 0 || toSlot < 0) return;
            _ws.SendBankMoveItem(ActiveBankNpcId, fromSlot, toSlot);
        }

        public bool MoveBagSlot(int fromSlot, int toSlot)
        {
            if (!InWorld || _ws == null || !_ws.IsConnected || fromSlot == toSlot || fromSlot < 0 || toSlot < 0) return false;
            _ws.SendInvMove("bag", fromSlot, "bag", toSlot);
            return true;
        }

        public bool TryReverseTeleport(string presetId, string label)
        {
            if (!InWorld || _ws == null || !_ws.IsConnected)
            {
                OnStatusMessage?.Invoke("Not connected");
                return false;
            }
            int scrolls = GetPotionCount("reverse") + GetPotionCount("return");
            if (scrolls <= 0)
            {
                OnStatusMessage?.Invoke("No Reverse Return Scroll in bag");
                return false;
            }
            _sfx?.PlayReturnCast();
            if (presetId == "return_town" || string.IsNullOrEmpty(presetId))
                _ws.SendReturnStart();
            else
                _ws.SendTactionTeleport(presetId);
            OnStatusMessage?.Invoke($"Reverse teleporting to {label}...");
            return true;
        }

        public void BankDepositGold(long amount)
        {
            if (_ws == null || !_ws.IsConnected || amount <= 0) return;
            _ws.SendBankDepositGold(ActiveBankNpcId, amount);
        }

        public void BankWithdrawGold(long amount)
        {
            if (_ws == null || !_ws.IsConnected || amount <= 0) return;
            _ws.SendBankWithdrawGold(ActiveBankNpcId, amount);
        }

        private void HandleBankItems(BankItemsDto dto)
        {
            if (dto == null) return;
            BankSlots.Clear();
            if (dto.slots != null) BankSlots.AddRange(dto.slots);
            if (dto.capacity > 0) BankCapacity = dto.capacity;
            OnWorldStateChanged?.Invoke();
        }

        public void SummonPet(int bagSlot) { _ws?.SendPetSummon(bagSlot); }
        public void DismissPet() { _ws?.SendPetDismiss(); }
        public void UpdatePetSettings(PetSettingsDto s)
        {
            PetSettings = s ?? new PetSettingsDto();
            _ws?.SendPetSettings(PetSettings);
            OnWorldStateChanged?.Invoke();
        }

        public void SummonGrowthPet(int bagSlot) { _ws?.SendGrowthPetSummon(bagSlot); }
        public void DismissGrowthPet() { _ws?.SendGrowthPetDismiss(); }
        public void CommandGrowthPet(string op, int targetId = 0, string mode = null)
        {
            _ws?.SendGrowthPetCommand(op, targetId, mode);
        }

        public void UseMount(int bagSlot) { _ws?.SendMountUse(bagSlot); }
        public void Dismount() { _ws?.SendMountDismount(); }

        private void HandlePetState(PetStateDto dto)
        {
            ActivePet = dto;
            if (dto?.settings != null) PetSettings = dto.settings;
            OnStatusMessage?.Invoke(dto != null && dto.active ? $"Pet summoned: {GameCatalogs.FormatItemName(dto.petId)}" : "Pet dismissed");
            OnWorldStateChanged?.Invoke();
        }

        private void HandleGrowthPetState(GrowthPetStateDto dto)
        {
            ActiveGrowthPet = dto;
            OnStatusMessage?.Invoke(dto != null && dto.active ? $"Growth pet summoned (Lv.{dto.level})" : "Growth pet dismissed");
            OnWorldStateChanged?.Invoke();
        }

        private void HandleMountUpdate(MountUpdateDto dto)
        {
            if (dto == null) return;
            if (dto.id == SelfEntityId)
            {
                ActiveMount = (dto.mount != null && !string.IsNullOrEmpty(dto.mount.modelKey)) ? dto.mount : null;
                UpdateSelfMountVisual(ActiveMount);
                OnStatusMessage?.Invoke(ActiveMount != null ? "Mounted!" : "Dismounted");
                OnWorldStateChanged?.Invoke();
            }
        }

        private void UpdateSelfMountVisual(MountInfoDto mount)
        {
            if (_mountVisualRoot != null)
            {
                Destroy(_mountVisualRoot);
                _mountVisualRoot = null;
            }
            if (mount == null || !_entities.TryGetValue(SelfEntityId, out var selfEnt) || selfEnt.Root == null) return;
            // Show subtle glowing saddle/ring beneath mounted player until horse GLB is streamed
            _mountVisualRoot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _mountVisualRoot.name = "MountBase";
            var col = _mountVisualRoot.GetComponent<Collider>();
            if (col != null) Destroy(col);
            _mountVisualRoot.transform.SetParent(selfEnt.Root.transform, false);
            _mountVisualRoot.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            _mountVisualRoot.transform.localScale = new Vector3(1.9f, 0.08f, 2.7f);
            var mr = _mountVisualRoot.GetComponent<Renderer>();
            if (mr != null)
            {
                var sh = Shader.Find("Unlit/Color") ?? Shader.Find("Mobile/Diffuse");
                if (sh != null)
                {
                    var mat = new Material(sh);
                    if (mat.HasProperty("_Color")) mat.color = new Color(0.74f, 0.54f, 0.24f, 0.65f);
                    mr.material = mat;
                }
            }
        }

        public void RequestUniqueBoard(string op = "board")
        {
            _ws?.SendUniqueOp(op);
        }

        private void HandleUniqueTimers(UniqueTimersDto dto)
        {
            if (dto == null) return;
            if (dto.serverTime > 0)
                UniqueServerOffsetMs = dto.serverTime - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            UniqueTimers.Clear();
            if (dto.uniques != null) UniqueTimers.AddRange(dto.uniques);
            OnWorldStateChanged?.Invoke();
        }

        private void HandleUniqueBoard(UniqueBoardDto dto)
        {
            UniqueBoard = dto;
            OnWorldStateChanged?.Invoke();
        }

        public void StartReturnScroll()
        {
            if (_ws == null || !_ws.IsConnected || SelfDead) return;
            _sfx?.PlayReturnCast();
            _ws.SendReturnStart();
        }

        public void CancelReturnScroll()
        {
            _ws?.SendReturnCancel();
            ReturnActive = false;
            OnWorldStateChanged?.Invoke();
        }

        private void HandleReturnBegin(ReturnBeginDto dto)
        {
            ReturnActive = true;
            ReturnKind = !string.IsNullOrEmpty(dto?.kind) ? dto.kind : "return";
            if (ReturnKind == "return" && InWorld)
            {
                HasLastRecall = true;
                LastRecallPos = SelfPosition;
            }
            ReturnDurationSec = Mathf.Max(0.5f, (dto?.durationMs ?? 5000f) / 1000f);
            ReturnEndUnscaledTime = Time.unscaledTime + ReturnDurationSec;
            if (_entities.TryGetValue(SelfEntityId, out var selfEnt))
            {
                PlayEntityAnim(selfEnt, new[] { "ready", "idle" }, true, true);
                _vfx?.SpawnAuraRing(selfEnt.Position, new Color(0.36f, 0.88f, 1f, 0.95f), ReturnDurationSec);
            }
            OnStatusMessage?.Invoke(ReturnKind == "teleport" ? "Teleporting..." : "Returning to town...");
            OnWorldStateChanged?.Invoke();
        }

        private void HandleReturnEnd()
        {
            ReturnActive = false;
            if (_entities.TryGetValue(SelfEntityId, out var selfEnt) && !selfEnt.Dead && OwnStall == null)
                PlayEntityAnim(selfEnt, new[] { "idle", "stand01" }, true, true);
            OnWorldStateChanged?.Invoke();
        }

        private void HandleFxReturnStart(int entityId)
        {
            if (_entities.TryGetValue(entityId, out var ent))
                _vfx?.SpawnAuraRing(ent.Position, new Color(0.36f, 0.88f, 1f, 0.95f), 2.5f);
        }

        private void HandleFxReturnStop(int entityId, bool done)
        {
            if (entityId == SelfEntityId) ReturnActive = false;
            if (done && entityId == SelfEntityId)
                OnStatusMessage?.Invoke("Returned to town!");
            OnWorldStateChanged?.Invoke();
        }

        public void RespawnAtTown()
        {
            _ws?.SendRespawnRequest();
            OnStatusMessage?.Invoke("Returning to town...");
        }

        public void AcceptReviveOffer()
        {
            if (PendingReviveOffer == null)
            {
                OnStatusMessage?.Invoke("Waiting for revive offer...");
                return;
            }
            _ws?.SendReviveRespond(PendingReviveOffer.offerId, true);
        }

        private void HandleReviveOffer(ReviveOfferDto dto)
        {
            if (dto == null) return;
            PendingReviveOffer = dto;
            OnStatusMessage?.Invoke("Resurrect Here is now ready!");
            OnWorldStateChanged?.Invoke();
        }

        private void HandleReviveResult(ReviveResultDto dto)
        {
            if (dto == null) return;
            if (dto.id == SelfEntityId)
            {
                if (dto.ok)
                {
                    SelfDead = false;
                    PendingReviveOffer = null;
                    if (dto.hp > 0) SelfHp = dto.hp;
                    if (dto.mp > 0) SelfMp = dto.mp;
                    if (_entities.TryGetValue(SelfEntityId, out var selfEnt))
                    {
                        selfEnt.Dead = false;
                        selfEnt.Hp = SelfHp;
                        IsSitting = false;
                        selfEnt.CombatAnimLock = 0.85f;
                        PlayEntityAnim(selfEnt, new[] { "wakeup", "idle", "stand01" }, false, true);
                        _vfx?.SpawnAuraRing(selfEnt.Position, new Color(0.42f, 1f, 0.65f, 0.95f), 1.4f);
                    }
                    _sfx?.PlayBuffOrZerk();
                    OnStatusMessage?.Invoke("Resurrected!");
                }
                else
                {
                    OnStatusMessage?.Invoke($"Revive failed: {dto.reason}");
                }
                OnWorldStateChanged?.Invoke();
            }
        }

        private void HandleSysNotice(SysNoticeDto dto)
        {
            if (dto == null) return;
            if (string.IsNullOrEmpty(dto.key))
            {
                if (!string.IsNullOrEmpty(dto.text))
                    OnStatusMessage?.Invoke(dto.text);
                return;
            }
            var p = dto.@params;
            switch (dto.key)
            {
                case "sys.unique.spawned":
                    if (p != null && !string.IsNullOrEmpty(p.name))
                        OnStatusMessage?.Invoke($"{p.name} has appeared!");
                    break;
                case "sys.unique.defeated_by":
                    if (p != null && !string.IsNullOrEmpty(p.name))
                    {
                        UniqueLastKillers[p.name] = p.killer ?? "?";
                        OnStatusMessage?.Invoke($"{p.name} defeated by {p.killer}!");
                    }
                    break;
                case "sys.unique.defeated":
                    if (p != null && !string.IsNullOrEmpty(p.name))
                        OnStatusMessage?.Invoke($"{p.name} defeated!");
                    break;
                case "sys.bank.item_in":
                    OnStatusMessage?.Invoke("Deposited item to storage");
                    break;
                case "sys.bank.item_out":
                    OnStatusMessage?.Invoke("Withdrew item from storage");
                    break;
                case "sys.bank.gold_in":
                    OnStatusMessage?.Invoke($"Deposited {p?.gold ?? 0:N0} gold");
                    break;
                case "sys.bank.gold_out":
                    OnStatusMessage?.Invoke($"Withdrew {p?.gold ?? 0:N0} gold");
                    break;
            }
        }

        private void HandleStatsUpdate(StatsUpdateDto dto)
        {
            if (dto == null) return;
            if (dto.@base != null)
            {
                SelfStr = dto.@base.str;
                SelfInt = dto.@base.@int;
                SelfStatPoints = dto.@base.unspent;
            }
            if (dto.derived != null)
            {
                if (dto.derived.maxHp > 0) SelfMaxHp = dto.derived.maxHp;
                if (dto.derived.maxMp > 0) SelfMaxMp = dto.derived.maxMp;
            }
            if (dto.hp > 0) SelfHp = dto.hp;
            if (dto.mp > 0) SelfMp = dto.mp;
            SaveCharStatsCache(SelfName, SelfGold, SelfMaxHp, SelfMaxMp);
            OnWorldStateChanged?.Invoke();
        }

        public void AllocateStats(int addStr, int addInt)
        {
            if (_ws == null || !_ws.IsConnected)
            {
                OnStatusMessage?.Invoke("Not connected to server");
                return;
            }
            if (addStr <= 0 && addInt <= 0) return;
            if (addStr + addInt > SelfStatPoints)
            {
                OnStatusMessage?.Invoke($"Only {SelfStatPoints} point(s) available");
                return;
            }
            _ws.SendStatsAllocate(addStr, addInt);
            OnStatusMessage?.Invoke($"Allocating +{addStr} STR, +{addInt} INT...");
        }

        public void SwitchCharacter()
        {
            _ws?.Disconnect();
            ClearWorld(true);
        }

        private void LoadClientPrefs()
        {
            AutoLootEnabled = PlayerPrefs.GetInt("elsaidy_auto_loot", 1) != 0;
            AutoZerkEnabled = PlayerPrefs.GetInt("elsaidy_auto_zerk", 1) != 0;
            AutoHuntRadius = PlayerPrefs.GetFloat("elsaidy_auto_radius", 30f);
            AutoHpPotEnabled = PlayerPrefs.GetInt("elsaidy_auto_hp", 1) != 0;
            AutoHpThreshold = PlayerPrefs.GetInt("elsaidy_auto_hp_pct", 50);
            AutoMpPotEnabled = PlayerPrefs.GetInt("elsaidy_auto_mp", 1) != 0;
            AutoMpThreshold = PlayerPrefs.GetInt("elsaidy_auto_mp_pct", 50);
            MusicEnabled = PlayerPrefs.GetInt("elsaidy_music_on", 1) != 0;
            SfxEnabled = PlayerPrefs.GetInt("elsaidy_sfx_on", 1) != 0;
            GraphicsQuality = Mathf.Clamp(PlayerPrefs.GetInt("elsaidy_gfx_q", 1), 0, 2);
            HideOtherPlayersVfx = PlayerPrefs.GetInt("elsaidy_hide_other_vfx", 0) != 0;
            ShowMyName = PlayerPrefs.GetInt("elsaidy_show_my_name", 1) != 0;
        }

        public void SetShowMyName(bool show)
        {
            ShowMyName = show;
            PlayerPrefs.SetInt("elsaidy_show_my_name", show ? 1 : 0);
            PlayerPrefs.Save();
            OnWorldStateChanged?.Invoke();
        }

        public void SetHideOtherPlayersVfx(bool hide)
        {
            HideOtherPlayersVfx = hide;
            PlayerPrefs.SetInt("elsaidy_hide_other_vfx", hide ? 1 : 0);
            PlayerPrefs.Save();
            if (_vfx != null) _vfx.HideOtherPlayersVfx = hide;
            OnStatusMessage?.Invoke(hide ? "Other players' VFX hidden" : "All players' VFX visible");
            OnWorldStateChanged?.Invoke();
        }

        public void NotifyReconnecting(bool active)
        {
            IsReconnecting = active;
        }

        public int FindFirstEmptyBagSlot()
        {
            if (InventoryBag == null) return 0;
            for (int i = 0; i < InventoryBag.Length; i++)
            {
                if (InventoryBag[i] == null || string.IsNullOrEmpty(InventoryBag[i].itemId))
                    return i;
            }
            return -1;
        }

        public bool EquipBagSlot(int bagSlot)
        {
            if (!InWorld || _ws == null || !_ws.IsConnected || InventoryBag == null || bagSlot < 0 || bagSlot >= InventoryBag.Length)
                return false;
            var it = InventoryBag[bagSlot];
            if (it == null || string.IsNullOrEmpty(it.itemId)) return false;
            int eqIdx = GameCatalogs.ResolveEquipSlotIndex(it.itemId, out bool isRing);
            if (eqIdx < 0)
            {
                OnStatusMessage?.Invoke("Cannot equip this item");
                return false;
            }
            if (isRing)
            {
                bool hasL = EquippedSlots?.ringL != null && !string.IsNullOrEmpty(EquippedSlots.ringL.itemId);
                bool hasR = EquippedSlots?.ringR != null && !string.IsNullOrEmpty(EquippedSlots.ringR.itemId);
                eqIdx = (!hasL || hasR) ? 13 : 14;
            }
            _ws.SendInvMove("bag", bagSlot, "equip", eqIdx);
            return true;
        }

        public bool UnequipSlot(int equipIdx)
        {
            if (!InWorld || _ws == null || !_ws.IsConnected || equipIdx < 0 || equipIdx >= ServerEquipOrder.Length)
                return false;
            int emptyBag = FindFirstEmptyBagSlot();
            if (emptyBag < 0)
            {
                OnStatusMessage?.Invoke("Bag is full — free a slot first");
                return false;
            }
            _ws.SendInvMove("equip", equipIdx, "bag", emptyBag);
            return true;
        }

        public void SetAutoConfig(bool loot, bool zerk, float radius, bool hpPot, int hpPct, bool mpPot, int mpPct)
        {
            SetMacroSettings(AutoTargetEnabled, loot, zerk, AutoReturnNoPots, radius);
            SetMacroPotions(hpPot, hpPct, mpPot, mpPct, AutoUniPillEnabled, AutoPetRecoveryEnabled);
        }

        public void SetMacroSettings(bool autoTarget, bool loot, bool zerk, bool returnNoPots, float radius)
        {
            AutoTargetEnabled = autoTarget;
            AutoLootEnabled = loot;
            AutoZerkEnabled = zerk;
            AutoReturnNoPots = returnNoPots;
            AutoHuntRadius = Mathf.Clamp(radius, 15f, 80f);
            SaveMacroPrefs();
            OnWorldStateChanged?.Invoke();
        }

        public void SetMacroPotions(bool hpPot, int hpPct, bool mpPot, int mpPct, bool uniPill, bool petRec)
        {
            AutoHpPotEnabled = hpPot;
            AutoHpThreshold = Mathf.Clamp(hpPct, 0, 95);
            AutoMpPotEnabled = mpPot;
            AutoMpThreshold = Mathf.Clamp(mpPct, 0, 95);
            AutoUniPillEnabled = uniPill;
            AutoPetRecoveryEnabled = petRec;
            SaveMacroPrefs();
            OnWorldStateChanged?.Invoke();
        }

        public void SetMacroImbue(string groupId)
        {
            MacroImbueSkill = string.IsNullOrEmpty(groupId) ? string.Empty : StripSkillRankSuffix(groupId);
            SaveMacroPrefs();
            OnWorldStateChanged?.Invoke();
        }

        public void AddMacroAttackSkill(string groupId)
        {
            if (string.IsNullOrEmpty(groupId)) return;
            string g = StripSkillRankSuffix(groupId);
            if (!MacroAttackQueue.Contains(g) && MacroAttackQueue.Count < 8)
            {
                MacroAttackQueue.Add(g);
                SaveMacroPrefs();
                OnWorldStateChanged?.Invoke();
            }
        }

        public void RemoveMacroAttackAt(int idx)
        {
            if (idx < 0 || idx >= MacroAttackQueue.Count) return;
            MacroAttackQueue.RemoveAt(idx);
            SaveMacroPrefs();
            OnWorldStateChanged?.Invoke();
        }

        public void MoveMacroAttack(int idx, int dir)
        {
            int dst = idx + dir;
            if (idx < 0 || idx >= MacroAttackQueue.Count || dst < 0 || dst >= MacroAttackQueue.Count) return;
            string tmp = MacroAttackQueue[idx];
            MacroAttackQueue[idx] = MacroAttackQueue[dst];
            MacroAttackQueue[dst] = tmp;
            SaveMacroPrefs();
            OnWorldStateChanged?.Invoke();
        }

        public void AddMacroBuffSkill(string groupId)
        {
            if (string.IsNullOrEmpty(groupId)) return;
            string g = StripSkillRankSuffix(groupId);
            if (!MacroBuffQueue.Contains(g) && MacroBuffQueue.Count < 8)
            {
                MacroBuffQueue.Add(g);
                SaveMacroPrefs();
                OnWorldStateChanged?.Invoke();
            }
        }

        public void RemoveMacroBuffAt(int idx)
        {
            if (idx < 0 || idx >= MacroBuffQueue.Count) return;
            MacroBuffQueue.RemoveAt(idx);
            SaveMacroPrefs();
            OnWorldStateChanged?.Invoke();
        }

        private string MacroPrefKey(string suffix)
        {
            string c = string.IsNullOrEmpty(SelfName) ? "default" : SelfName.ToLowerInvariant().Trim();
            return $"elsaidy_macro_{c}_{suffix}";
        }

        private void SaveMacroPrefs()
        {
            PlayerPrefs.SetInt(MacroPrefKey("tgt"), AutoTargetEnabled ? 1 : 0);
            PlayerPrefs.SetInt(MacroPrefKey("loot"), AutoLootEnabled ? 1 : 0);
            PlayerPrefs.SetInt(MacroPrefKey("zerk"), AutoZerkEnabled ? 1 : 0);
            PlayerPrefs.SetInt(MacroPrefKey("ret"), AutoReturnNoPots ? 1 : 0);
            PlayerPrefs.SetFloat(MacroPrefKey("rad"), AutoHuntRadius);
            PlayerPrefs.SetInt(MacroPrefKey("hp_on"), AutoHpPotEnabled ? 1 : 0);
            PlayerPrefs.SetInt(MacroPrefKey("hp_pct"), AutoHpThreshold);
            PlayerPrefs.SetInt(MacroPrefKey("mp_on"), AutoMpPotEnabled ? 1 : 0);
            PlayerPrefs.SetInt(MacroPrefKey("mp_pct"), AutoMpThreshold);
            PlayerPrefs.SetInt(MacroPrefKey("uni"), AutoUniPillEnabled ? 1 : 0);
            PlayerPrefs.SetInt(MacroPrefKey("petr"), AutoPetRecoveryEnabled ? 1 : 0);
            PlayerPrefs.SetString(MacroPrefKey("imbue"), MacroImbueSkill ?? string.Empty);
            PlayerPrefs.SetString(MacroPrefKey("atk_q"), string.Join(",", MacroAttackQueue));
            PlayerPrefs.SetString(MacroPrefKey("buf_q"), string.Join(",", MacroBuffQueue));
            PlayerPrefs.Save();
        }

        private void LoadMacroPrefsForSelf()
        {
            AutoTargetEnabled = PlayerPrefs.GetInt(MacroPrefKey("tgt"), 1) != 0;
            AutoLootEnabled = PlayerPrefs.GetInt(MacroPrefKey("loot"), PlayerPrefs.GetInt("elsaidy_auto_loot", 1)) != 0;
            AutoZerkEnabled = PlayerPrefs.GetInt(MacroPrefKey("zerk"), PlayerPrefs.GetInt("elsaidy_auto_zerk", 1)) != 0;
            AutoReturnNoPots = PlayerPrefs.GetInt(MacroPrefKey("ret"), 0) != 0;
            AutoHuntRadius = PlayerPrefs.GetFloat(MacroPrefKey("rad"), PlayerPrefs.GetFloat("elsaidy_auto_radius", 35f));
            AutoHpPotEnabled = PlayerPrefs.GetInt(MacroPrefKey("hp_on"), PlayerPrefs.GetInt("elsaidy_auto_hp", 1)) != 0;
            AutoHpThreshold = PlayerPrefs.GetInt(MacroPrefKey("hp_pct"), PlayerPrefs.GetInt("elsaidy_auto_hp_pct", 65));
            AutoMpPotEnabled = PlayerPrefs.GetInt(MacroPrefKey("mp_on"), PlayerPrefs.GetInt("elsaidy_auto_mp", 1)) != 0;
            AutoMpThreshold = PlayerPrefs.GetInt(MacroPrefKey("mp_pct"), PlayerPrefs.GetInt("elsaidy_auto_mp_pct", 40));
            AutoUniPillEnabled = PlayerPrefs.GetInt(MacroPrefKey("uni"), 1) != 0;
            AutoPetRecoveryEnabled = PlayerPrefs.GetInt(MacroPrefKey("petr"), 0) != 0;
            MacroImbueSkill = PlayerPrefs.GetString(MacroPrefKey("imbue"), string.Empty);

            MacroAttackQueue.Clear();
            string atkRaw = PlayerPrefs.GetString(MacroPrefKey("atk_q"), string.Empty);
            if (!string.IsNullOrEmpty(atkRaw))
            {
                var parts = atkRaw.Split(',');
                for (int i = 0; i < parts.Length && MacroAttackQueue.Count < 8; i++)
                    if (!string.IsNullOrEmpty(parts[i])) MacroAttackQueue.Add(parts[i]);
            }
            MacroBuffQueue.Clear();
            string bufRaw = PlayerPrefs.GetString(MacroPrefKey("buf_q"), string.Empty);
            if (!string.IsNullOrEmpty(bufRaw))
            {
                var parts = bufRaw.Split(',');
                for (int i = 0; i < parts.Length && MacroBuffQueue.Count < 8; i++)
                    if (!string.IsNullOrEmpty(parts[i])) MacroBuffQueue.Add(parts[i]);
            }
        }

        private bool IsBuffActiveOrFresh(string groupId)
        {
            if (string.IsNullOrEmpty(groupId)) return true;
            string norm = StripSkillRankSuffix(groupId);
            for (int i = 0; i < ActiveBuffs.Count; i++)
            {
                var b = ActiveBuffs[i];
                if (b == null || string.IsNullOrEmpty(b.groupId)) continue;
                string bn = StripSkillRankSuffix(b.groupId);
                if (string.Equals(bn, norm, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(b.groupId, norm, StringComparison.OrdinalIgnoreCase))
                {
                    if (b.expiresAt <= 0d || GetBuffRemainingSeconds(b) > 6f) return true;
                }
            }
            return false;
        }

        public void UseQuickUniversalPill()
        {
            if (!InWorld || _ws == null || InventoryBag == null) return;
            for (int i = 0; i < InventoryBag.Length; i++)
            {
                var item = InventoryBag[i];
                if (item != null && !string.IsNullOrEmpty(item.itemId) && item.itemId.StartsWith("pill_universal", StringComparison.OrdinalIgnoreCase))
                {
                    _ws.SendInvUse(i);
                    _sfx?.PlayPotion();
                    return;
                }
            }
        }

        public void SetMusicEnabled(bool enabled)
        {
            MusicEnabled = enabled;
            PlayerPrefs.SetInt("elsaidy_music_on", enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (_bgmSource != null) _bgmSource.mute = !MusicEnabled;
            OnStatusMessage?.Invoke(enabled ? "Music ON" : "Music OFF");
            OnWorldStateChanged?.Invoke();
        }

        public void SetSfxEnabled(bool enabled)
        {
            SfxEnabled = enabled;
            PlayerPrefs.SetInt("elsaidy_sfx_on", enabled ? 1 : 0);
            PlayerPrefs.Save();
            OnStatusMessage?.Invoke(enabled ? "SFX ON" : "SFX OFF");
            OnWorldStateChanged?.Invoke();
        }

        public void SetGraphicsQuality(int level)
        {
            GraphicsQuality = Mathf.Clamp(level, 0, 2);
            PlayerPrefs.SetInt("elsaidy_gfx_q", GraphicsQuality);
            PlayerPrefs.Save();
            ApplyGraphicsQuality();
            string lbl = GraphicsQuality == 0 ? "Low (30 FPS • 65m)" : GraphicsQuality == 1 ? "Medium (60 FPS • 105m)" : "High (60 FPS • 150m)";
            OnStatusMessage?.Invoke($"Graphics: {lbl}");
            OnWorldStateChanged?.Invoke();
        }

        private void ApplyGraphicsQuality()
        {
            QualitySettings.vSyncCount = 0;
            int fps = GraphicsQuality == 0 ? 30 : 60;
            float drawDist = GraphicsQuality == 0 ? 65f : GraphicsQuality == 1 ? 105f : 150f;
            bool high = GraphicsQuality == 2;
            Application.targetFrameRate = fps;
            _janganLoader?.SetStaticLoadDistance(drawDist);
            _janganLoader?.SetShadowsEnabled(high);
            if (_sunLight != null)
            {
                _sunLight.shadows = high ? LightShadows.Soft : LightShadows.None;
                _sunLight.shadowStrength = high ? 0.48f : 0f;
            }
            if (_vfx != null) _vfx.LowParticles = (GraphicsQuality == 0);
            SyncFogToCull(drawDist);
        }

        private static void SyncFogToCull(float cullDist)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = cullDist * 0.52f;
            RenderSettings.fogEndDistance = cullDist * 0.94f;
        }

        // Gate-aware Auto-Walk waypoints for Jangan City walls (avoids walking straight into city walls)
        private static readonly Rect JanganTownWallRect = new Rect(9420f, 1340f, 460f, 480f); // X:9420..9880, Z:1340..1820
        private static readonly Vector2[] JanganGateWaypoints =
        {
            new Vector2(9650f, 1280f), // South Gate
            new Vector2(9650f, 1875f), // North Gate
            new Vector2(9360f, 1600f), // West Gate
            new Vector2(9940f, 1600f), // East Gate
        };
        private readonly Queue<Vector3> _autoWalkQueue = new Queue<Vector3>();
        private Vector3 _currentWalkLeg;

        public void StartAutoWalk(float worldX, float worldZ, string label)
        {
            if (!InWorld || SelfDead || _ws == null || !_ws.IsConnected) return;
            _autoWalkQueue.Clear();
            float finalY = ResolveGroundY(worldX, worldZ, SelfPosition.y);
            var finalTarget = new Vector3(worldX, finalY, worldZ);

            // Gate-aware routing when crossing Jangan city walls (inside <-> outside)
            bool startIn = JanganTownWallRect.Contains(new Vector2(SelfPosition.x, SelfPosition.z));
            bool endIn = JanganTownWallRect.Contains(new Vector2(worldX, worldZ));
            if (startIn != endIn)
            {
                Vector2 refPt = endIn ? new Vector2(SelfPosition.x, SelfPosition.z) : new Vector2(worldX, worldZ);
                Vector2 bestGate = JanganGateWaypoints[0];
                float bestSq = float.MaxValue;
                for (int i = 0; i < JanganGateWaypoints.Length; i++)
                {
                    float dSq = (JanganGateWaypoints[i] - refPt).sqrMagnitude;
                    if (dSq < bestSq) { bestSq = dSq; bestGate = JanganGateWaypoints[i]; }
                }
                float gy = ResolveGroundY(bestGate.x, bestGate.y, SelfPosition.y);
                _autoWalkQueue.Enqueue(new Vector3(bestGate.x, gy, bestGate.y));
            }
            _autoWalkQueue.Enqueue(finalTarget);

            _currentWalkLeg = _autoWalkQueue.Dequeue();
            AutoWalkTarget = finalTarget;
            AutoWalkLabel = string.IsNullOrEmpty(label) ? $"({worldX:F0}, {worldZ:F0})" : label;
            AutoWalkActive = true;
            _autoWalkSendTimer = 0f;
            _ws.SendMoveClick(_currentWalkLeg.x, _currentWalkLeg.z);
            OnStatusMessage?.Invoke(_autoWalkQueue.Count > 0 ? $"Routing via Jangan Gate to {AutoWalkLabel}..." : $"Auto-walking to {AutoWalkLabel}...");
            OnWorldStateChanged?.Invoke();
        }

        public void CancelAutoWalk(bool silent = false)
        {
            _autoWalkQueue.Clear();
            _pendingOpenNpcId = 0;
            if (!AutoWalkActive) return;
            AutoWalkActive = false;
            AutoWalkLabel = string.Empty;
            if (!silent) OnStatusMessage?.Invoke("Auto-walk stopped");
            OnWorldStateChanged?.Invoke();
        }

        public WorldEntity FindNearestNpc(float maxRange = 45f)
        {
            WorldEntity best = null;
            float bestSq = maxRange * maxRange;
            foreach (var kv in _entities)
            {
                var e = kv.Value;
                if (e == null || e.Kind != "npc") continue;
                float dSq = (e.Position - SelfPosition).sqrMagnitude;
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    best = e;
                }
            }
            return best;
        }

        private void StepAutoWalk(float dt)
        {
            if (!AutoWalkActive || !InWorld || SelfDead || _ws == null || !_ws.IsConnected) return;
            if (_controls != null && _controls.IsJoystickActive)
            {
                CancelAutoWalk(false);
                return;
            }
            float dx = _currentWalkLeg.x - SelfPosition.x;
            float dz = _currentWalkLeg.z - SelfPosition.z;
            float reach = _autoWalkQueue.Count > 0 ? 5.5f : 3f;
            if (dx * dx + dz * dz <= reach * reach)
            {
                if (_autoWalkQueue.Count > 0)
                {
                    _currentWalkLeg = _autoWalkQueue.Dequeue();
                    _autoWalkSendTimer = 0f;
                    _ws.SendMoveClick(_currentWalkLeg.x, _currentWalkLeg.z);
                    return;
                }
                string arrived = AutoWalkLabel;
                int openNpc = _pendingOpenNpcId;
                CancelAutoWalk(true);
                _ws.SendMoveStop();
                if (openNpc != 0 && _entities.TryGetValue(openNpc, out var npcEnt) && npcEnt != null && npcEnt.Kind == "npc")
                {
                    SelectTarget(openNpc);
                    RequestOpenNpc(npcEnt);
                }
                else
                {
                    OnStatusMessage?.Invoke($"Arrived at {arrived}");
                }
                return;
            }

            _autoWalkSendTimer -= dt;
            if (_autoWalkSendTimer <= 0f)
            {
                _autoWalkSendTimer = 1.6f;
                _ws.SendMoveClick(_currentWalkLeg.x, _currentWalkLeg.z);
            }
        }

        private void HandleEntityTeleport(EntityTeleportDto dto)
        {
            if (dto == null || !_entities.TryGetValue(dto.id, out var e)) return;
            float y = ResolveGroundY(dto.x, dto.z, dto.y);
            e.Position = new Vector3(dto.x, y, dto.z);
            e.IsMoving = false;
            if (e.Root != null) e.Root.transform.position = e.Position;
            if (e.Id == SelfEntityId)
            {
                SelfPosition = e.Position;
                SnapCameraToTarget();
            }
        }

        private void LateUpdate()
        {
            UpdateCamera();
        }

        public void ClearWorld(bool keepTerrain = false)
        {
            InWorld = false;
            _controls.InputEnabled = false;
            SelectedTargetId = 0;
            SelfEntityId = 0;
            ZoneId = string.Empty;
            ZoneName = "Disconnected";
            ZoneKind = string.Empty;

            foreach (var kv in _entities)
            {
                if (kv.Value.Root != null)
                    Destroy(kv.Value.Root);
            }
            _entities.Clear();

            if (_targetRing != null)
                _targetRing.SetActive(false);

            if (_groundPlane != null && !keepTerrain)
                _groundPlane.SetActive(true);

            AutoHuntEnabled = false;
            AutoWalkActive = false;
            AutoWalkLabel = string.Empty;
            _autoWalkQueue.Clear();
            _hasWallState = false;
            SelfZerkOrbs = 0;
            ZerkActive = false;
            ZerkRemainingSec = 0f;
            TracingEntityId = 0;
            TracingName = string.Empty;
            ActiveDuelOpponentId = 0;
            DuelCountdownEndUnscaled = 0f;
            BankOpen = false;
            BankSlots.Clear();
            ActivePet = null;
            ActiveGrowthPet = null;
            ActiveMount = null;
            ReturnActive = false;
            PendingReviveOffer = null;
            if (_mountVisualRoot != null) { Destroy(_mountVisualRoot); _mountVisualRoot = null; }
            _selfVisualComposer = null;
            _vfx?.SetBerserkAura(null, false);
            _trailTimer = 0f;
            _combatStanceTimer = 0f;
            IsSitting = false;
            OwnStall = null;
            StallBoards.Clear();
            _stallMatRenderers.Clear();

            if (!keepTerrain)
                _janganLoader?.Unload();

            OnWorldStateChanged?.Invoke();
        }

        public void ToggleAutoHunt()
        {
            AutoHuntEnabled = !AutoHuntEnabled;
            OnStatusMessage?.Invoke(AutoHuntEnabled ? "AUTO HUNT: ON" : "AUTO HUNT: OFF");
            OnWorldStateChanged?.Invoke();
        }

        public void ToggleMute()
        {
            bool enable = IsMuted;
            MusicEnabled = enable;
            SfxEnabled = enable;
            PlayerPrefs.SetInt("elsaidy_music_on", enable ? 1 : 0);
            PlayerPrefs.SetInt("elsaidy_sfx_on", enable ? 1 : 0);
            PlayerPrefs.Save();
            if (_bgmSource != null)
                _bgmSource.mute = !MusicEnabled;
            OnStatusMessage?.Invoke(enable ? "Audio ON" : "Audio MUTED");
            OnWorldStateChanged?.Invoke();
        }

        public void LootNearest()
        {
            if (!InWorld || _ws == null || !_ws.IsConnected) return;
            WorldEntity best = null;
            float bestSq = 12f * 12f;
            foreach (var kv in _entities)
            {
                var e = kv.Value;
                if (e.Kind != "ground_item") continue;
                float dSq = (e.Position - SelfPosition).sqrMagnitude;
                if (dSq < bestSq) { bestSq = dSq; best = e; }
            }
            if (best != null)
            {
                _ws.SendLootPickup(best.Id);
                _sfx?.PlayLootPickup();
                if (_entities.TryGetValue(SelfEntityId, out var selfEnt) && !selfEnt.Dead)
                    PlayEntityAnim(selfEnt, new[] { "pickup" }, false);
                OnStatusMessage?.Invoke($"Picking up {best.Name}");
            }
            else
            {
                OnStatusMessage?.Invoke("No drops nearby");
            }
        }

        public void UseQuickHpPotion()
        {
            if (!InWorld || _ws == null || InventoryBag == null || _hpPotCd > 0f) return;
            for (int i = 0; i < InventoryBag.Length; i++)
            {
                var item = InventoryBag[i];
                if (item != null && !string.IsNullOrEmpty(item.itemId) && item.itemId.StartsWith("hp_potion", StringComparison.OrdinalIgnoreCase))
                {
                    _hpPotCd = 0.8f;
                    _ws.SendInvUse(i);
                    _sfx?.PlayPotion();
                    OnFloatingDamage?.Invoke(SelfPosition + Vector3.up * 2.5f, "+HP", new Color(0.30f, 1f, 0.48f));
                    OnStatusMessage?.Invoke("Used HP potion");
                    return;
                }
            }
            OnStatusMessage?.Invoke("No HP potion in bag");
        }

        private void StepAlwaysOnAutoPot(float dt)
        {
            if (!InWorld || SelfDead || _ws == null || !_ws.IsConnected) return;
            _autoPotAlwaysTimer -= dt;
            if (_autoPotAlwaysTimer > 0f) return;
            _autoPotAlwaysTimer = 0.35f;
            if (AutoHpPotEnabled && AutoHpThreshold > 0 && _hpPotCd <= 0f && SelfMaxHp > 0 && ((float)SelfHp / SelfMaxHp) * 100f < AutoHpThreshold)
                UseQuickHpPotion();
            if (AutoMpPotEnabled && AutoMpThreshold > 0 && _mpPotCd <= 0f && SelfMaxMp > 0 && ((float)SelfMp / SelfMaxMp) * 100f < AutoMpThreshold)
                UseQuickMpPotion();
        }

        public void UseBagSlot(int bagSlot)
        {
            if (!InWorld || _ws == null || bagSlot < 0) return;
            _ws.SendInvUse(bagSlot);
        }

        private void StepAutoHunt(float dt)
        {
            if (!AutoHuntEnabled || !InWorld || SelfDead || _ws == null || !_ws.IsConnected) return;
            if (_autoPotCooldown > 0f) _autoPotCooldown -= dt;
            if (_autoMpPotCooldown > 0f) _autoMpPotCooldown -= dt;
            if (_autoLootCooldown > 0f) _autoLootCooldown -= dt;
            if (_macroBuffCooldown > 0f) _macroBuffCooldown -= dt;
            if (_macroPillCooldown > 0f) _macroPillCooldown -= dt;
            if (_macroImbueCooldown > 0f) _macroImbueCooldown -= dt;

            _autoHuntTimer -= dt;
            if (_autoHuntTimer > 0f) return;
            _autoHuntTimer = 0.45f;

            // 1. Auto HP / MP / Universal Pill / Pet Recovery
            if (AutoHpPotEnabled && AutoHpThreshold > 0 && _autoPotCooldown <= 0f && SelfMaxHp > 0 && ((float)SelfHp / SelfMaxHp) * 100f < AutoHpThreshold)
            {
                _autoPotCooldown = 2.0f;
                UseQuickHpPotion();
            }
            if (AutoMpPotEnabled && AutoMpThreshold > 0 && _autoMpPotCooldown <= 0f && SelfMaxMp > 0 && ((float)SelfMp / SelfMaxMp) * 100f < AutoMpThreshold)
            {
                _autoMpPotCooldown = 2.0f;
                UseQuickMpPotion();
            }
            if (AutoUniPillEnabled && _macroPillCooldown <= 0f && SelfMaxHp > 0 && ((float)SelfHp / SelfMaxHp) < 0.72f)
            {
                _macroPillCooldown = 6.0f;
                UseQuickUniversalPill();
            }
            if (AutoReturnNoPots && !_macroNoPotsReturned && GetPotionCount("hp_potion") == 0 && GetPotionCount("mp_potion") == 0)
            {
                _macroNoPotsReturned = true;
                OnStatusMessage?.Invoke("Out of potions — returning to town!");
                StartReturnScroll();
                return;
            }
            if (GetPotionCount("hp_potion") > 0 || GetPotionCount("mp_potion") > 0)
                _macroNoPotsReturned = false;

            // 2. Auto Berserk when 5 orbs full
            if (AutoZerkEnabled && !ZerkActive && SelfZerkOrbs >= 5)
                ActivateZerk();

            // 3. Auto loot nearby ground drops
            if (AutoLootEnabled && _autoLootCooldown <= 0f)
            {
                foreach (var kv in _entities)
                {
                    var e = kv.Value;
                    if (e.Kind == "ground_item" && (e.Position - SelfPosition).sqrMagnitude <= 12f * 12f)
                    {
                        _autoLootCooldown = 1.0f;
                        _ws.SendLootPickup(e.Id);
                        break;
                    }
                }
            }

            // Pause combat/buffs while manually steering or auto-walking
            if (AutoWalkActive || (_controls != null && _controls.IsJoystickActive)) return;

            // 4. Auto-Rebuff Queue (monitors active buffs and recasts missing/expired ones!)
            if (_macroBuffCooldown <= 0f && MacroBuffQueue.Count > 0)
            {
                for (int i = 0; i < MacroBuffQueue.Count; i++)
                {
                    string bg = MacroBuffQueue[i];
                    if (string.IsNullOrEmpty(bg) || !HasLearnedSkillGroup(bg) || SkillCooldowns.ContainsKey(bg)) continue;
                    if (!IsBuffActiveOrFresh(bg))
                    {
                        _macroBuffCooldown = 1.8f;
                        CastSkillGroup(bg);
                        return;
                    }
                }
            }

            // 5. Target selection (strictly alive & hp > 0)
            WorldEntity target = SelectedTarget;
            if (target == null || target.Dead || target.Hp <= 0 || target.Kind != "monster" ||
                (target.Position - SelfPosition).sqrMagnitude > AutoHuntRadius * AutoHuntRadius)
            {
                if (!AutoTargetEnabled) return;
                target = FindNearestMonster(AutoHuntRadius);
                if (target != null) SelectTarget(target.Id);
            }
            if (target == null || target.Dead || target.Hp <= 0) return;

            float dx = target.Position.x - SelfPosition.x;
            float dz = target.Position.z - SelfPosition.z;
            float distXZ = Mathf.Sqrt(dx * dx + dz * dz);
            if (distXZ > 4.8f)
            {
                _ws.SendMoveClick(target.Position.x, target.Position.z);
                return;
            }

            if (_macroGcdTimer > 0f) return;

            // 6. Auto-Imbue before attacking
            if (!string.IsNullOrEmpty(MacroImbueSkill) && _macroImbueCooldown <= 0f &&
                HasLearnedSkillGroup(MacroImbueSkill) && !SkillCooldowns.ContainsKey(MacroImbueSkill) && !IsBuffActiveOrFresh(MacroImbueSkill))
            {
                _macroImbueCooldown = 2.2f;
                CastSkillGroup(MacroImbueSkill);
                return;
            }

            // 7. Ordered Attack Skill Rotation Queue (falls back to basic attack when on cooldown/low MP)
            if (MacroAttackQueue.Count > 0 && SelfMp > 30)
            {
                for (int tries = 0; tries < MacroAttackQueue.Count; tries++)
                {
                    int idx = (_macroAttackCursor + tries) % MacroAttackQueue.Count;
                    string sg = MacroAttackQueue[idx];
                    if (!string.IsNullOrEmpty(sg) && HasLearnedSkillGroup(sg) && !SkillCooldowns.ContainsKey(sg))
                    {
                        _macroAttackCursor = (idx + 1) % MacroAttackQueue.Count;
                        CastSkillGroup(sg);
                        return;
                    }
                }
            }
            _macroGcdTimer = 0.35f;
            _ws.SendCombatAttack(target.Id);
        }

        private void HandleInvUpdate(InvUpdateDto dto)
        {
            if (dto == null) return;
            if (dto.hasGold || dto.gold > 0)
            {
                SelfGold = dto.gold;
                if (dto.gold > 0) _cachedCharGold = dto.gold;
            }
            if (dto.bag != null) InventoryBag = dto.bag;
            if (dto.equip != null)
            {
                EquippedSlots = dto.equip;
                SaveEquippedLoadoutCache(SelfName, EquippedSlots);
                ApplySelfEquipmentVisuals(false);
                OnEquipmentChanged?.Invoke();
            }
            SaveCharStatsCache(SelfName, SelfGold, SelfMaxHp, SelfMaxMp);
            OnWorldStateChanged?.Invoke();
        }

        public static void SaveCharStatsCache(string charName, long gold, int maxHp, int maxMp)
        {
            if (string.IsNullOrEmpty(charName)) return;
            string pfx = "elsaidy_cstat_" + charName.ToLowerInvariant().Trim();
            if (gold > 0) PlayerPrefs.SetString(pfx + "_gold", gold.ToString());
            if (maxHp > 0) PlayerPrefs.SetInt(pfx + "_maxhp", maxHp);
            if (maxMp > 0) PlayerPrefs.SetInt(pfx + "_maxmp", maxMp);
            PlayerPrefs.Save();
        }

        public static void LoadCharStatsCache(string charName, out long gold, out int maxHp, out int maxMp)
        {
            gold = 0; maxHp = 0; maxMp = 0;
            if (string.IsNullOrEmpty(charName)) return;
            string pfx = "elsaidy_cstat_" + charName.ToLowerInvariant().Trim();
            string gs = PlayerPrefs.GetString(pfx + "_gold", "0");
            long.TryParse(gs, out gold);
            maxHp = PlayerPrefs.GetInt(pfx + "_maxhp", 0);
            maxMp = PlayerPrefs.GetInt(pfx + "_maxmp", 0);
        }

        public static void SaveEquippedLoadoutCache(string charName, EquipSlotsDto eq)
        {
            if (string.IsNullOrEmpty(charName) || eq == null) return;
            try
            {
                string key = "elsaidy_equip_" + charName.ToLowerInvariant().Trim();
                PlayerPrefs.SetString(key, JsonUtility.ToJson(eq));
                PlayerPrefs.Save();
            }
            catch { }
        }

        public static EquipSlotsDto LoadEquippedLoadoutCache(string charName)
        {
            if (string.IsNullOrEmpty(charName)) return null;
            try
            {
                string key = "elsaidy_equip_" + charName.ToLowerInvariant().Trim();
                string json = PlayerPrefs.GetString(key, string.Empty);
                if (string.IsNullOrEmpty(json)) return null;
                return JsonUtility.FromJson<EquipSlotsDto>(json);
            }
            catch { return null; }
        }

        private void ApplySelfEquipmentVisuals(bool force)
        {
            if (_cache == null || EquippedSlots == null) return;
            if (!_entities.TryGetValue(SelfEntityId, out var selfEnt) || selfEnt.LoadedModel == null) return;
            if (_selfVisualComposer == null)
                _selfVisualComposer = new CharacterVisualComposer(_cache, selfEnt.LoadedModel);
            _ = _selfVisualComposer.ApplyEquipmentAsync(SelfGender, EquippedSlots, force);
        }

        public void StartLobbyMusic()
        {
            if (_cache == null || _bgmSource == null) return;
            CrossfadeMusic("music/maintheme_cut.ogg");
        }

        private void LoadZoneMusicAsync(string zoneId, string zoneKind)
        {
            if (_cache == null || _bgmSource == null) return;
            bool isSafe = string.Equals(zoneKind, "safe", StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(zoneId) && zoneId.IndexOf("donwhang", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                bool inDwTown = SelfPosition.x >= 5100f && SelfPosition.x <= 5560f && SelfPosition.z >= 2850f && SelfPosition.z <= 3500f;
                CrossfadeMusic((inDwTown || isSafe) ? "music/donwhang_town.ogg" : "music/donwhang_field.ogg");
                return;
            }
            bool inTownWalls = JanganTownWallRect.Contains(new Vector2(SelfPosition.x, SelfPosition.z));
            string track = (inTownWalls || isSafe)
                ? "music/v36b_jangan_town.ogg"
                : "music/v36b_jangan_field.ogg";
            CrossfadeMusic(track);
        }

        public void CrossfadeMusic(string track)
        {
            if (_cache == null || _bgmSource == null || string.IsNullOrEmpty(track)) return;
            if (_loadedMusicPath == track && _bgmSource.isPlaying) return;
            if (_bgmFadeCo != null) StopCoroutine(_bgmFadeCo);
            _bgmFadeCo = StartCoroutine(CrossfadeMusicCoroutine(track));
        }

        private System.Collections.IEnumerator CrossfadeMusicCoroutine(string track)
        {
            _loadedMusicPath = track;
            if (_bgmSource.isPlaying)
            {
                float startVol = _bgmSource.volume;
                for (float t = 0f; t < 0.45f; t += Time.unscaledDeltaTime)
                {
                    _bgmSource.volume = Mathf.Lerp(startVol, 0f, t / 0.45f);
                    yield return null;
                }
            }
            var task = _cache.LoadAudioClipAsync(track, AudioType.OGGVORBIS);
            while (!task.IsCompleted) yield return null;
            var clip = task.Status == TaskStatus.RanToCompletion ? task.Result : null;
            if (clip == null && (track == "music/maintheme_cut.ogg" || track == "music/v36b_jangan_town.ogg"))
            {
                var fb = _cache.LoadAudioClipAsync("music/jangan_town.ogg", AudioType.OGGVORBIS);
                while (!fb.IsCompleted) yield return null;
                clip = fb.Status == TaskStatus.RanToCompletion ? fb.Result : null;
            }
            else if (clip == null && track == "music/v36b_jangan_field.ogg")
            {
                var fb = _cache.LoadAudioClipAsync("music/jangan_field.ogg", AudioType.OGGVORBIS);
                while (!fb.IsCompleted) yield return null;
                clip = fb.Status == TaskStatus.RanToCompletion ? fb.Result : null;
            }
            if (clip == null || _bgmSource == null) yield break;
            _bgmSource.clip = clip;
            _bgmSource.loop = true;
            _bgmSource.mute = !MusicEnabled;
            _bgmSource.volume = 0f;
            _bgmSource.Play();
            for (float t = 0f; t < 0.55f; t += Time.unscaledDeltaTime)
            {
                _bgmSource.volume = Mathf.Lerp(0f, 0.35f, t / 0.55f);
                yield return null;
            }
            _bgmSource.volume = 0.35f;
        }

        public void SelectNearestMonster()
        {
            if (!InWorld) return;
            var m = FindNearestMonster(45f);
            if (m != null)
            {
                SelectTarget(m.Id);
                OnStatusMessage?.Invoke($"Target: {m.Name}");
            }
            else
            {
                OnStatusMessage?.Invoke("No monster nearby");
            }
        }

        public void StartTracing(int entityId, string name)
        {
            if (entityId <= 0 || entityId == SelfEntityId) return;
            TracingEntityId = entityId;
            TracingName = string.IsNullOrEmpty(name) ? "Player" : name;
            _traceSendTimer = 0f;
            OnStatusMessage?.Invoke($"Tracing {TracingName}");
            OnWorldStateChanged?.Invoke();
        }

        public void StopTracing()
        {
            if (TracingEntityId == 0) return;
            TracingEntityId = 0;
            TracingName = string.Empty;
            _ws?.SendMoveStop();
            OnStatusMessage?.Invoke("Trace cancelled");
            OnWorldStateChanged?.Invoke();
        }

        private void StepTrace(float dt)
        {
            if (TracingEntityId == 0 || SelfDead || !InWorld || _ws == null || !_ws.IsConnected) return;
            if (!_entities.TryGetValue(TracingEntityId, out var tgt) || tgt == null)
            {
                StopTracing();
                return;
            }
            _traceSendTimer -= dt;
            if (_traceSendTimer > 0f) return;
            _traceSendTimer = 0.28f;
            Vector3 diff = tgt.Position - SelfPosition;
            diff.y = 0f;
            float dist = diff.magnitude;
            if (dist > 2.4f)
            {
                Vector3 goal = tgt.Position - (diff / dist) * 2.1f;
                if (_janganLoader != null) goal = _janganLoader.ResolveSolidCollision(SelfPosition, goal, 0.45f);
                _ws.SendMoveClick(goal.x, goal.z);
            }
        }

        public bool IsHostilePlayer(WorldEntity e)
        {
            if (e == null || e.Kind != "player" || e.Id == SelfEntityId || e.Dead) return false;
            if (ActiveDuelOpponentId != 0 && e.Id == ActiveDuelOpponentId) return true;
            string c1 = (SelfCape ?? "none").ToLowerInvariant();
            string c2 = (e.Cape ?? "none").ToLowerInvariant();
            return c1 != "none" && c2 != "none" && c1 != c2;
        }

        public WorldEntity TargetNearestHostile(float maxRange = 30f)
        {
            if (!InWorld) return null;
            WorldEntity best = null;
            float bestSq = maxRange * maxRange;
            foreach (var kv in _entities)
            {
                var e = kv.Value;
                if (e == null || e.Dead || e.Id == SelfEntityId) continue;
                if (e.MaxHp > 0 && e.Hp <= 0) continue;
                if (e.Root != null && !e.Root.activeInHierarchy) continue;
                if (e.Kind != "monster" && !IsHostilePlayer(e)) continue;
                float dx = e.Position.x - SelfPosition.x;
                float dz = e.Position.z - SelfPosition.z;
                float dSq = dx * dx + dz * dz;
                if (dSq <= bestSq) { bestSq = dSq; best = e; }
            }
            if (best != null)
            {
                SelectTarget(best.Id);
                OnStatusMessage?.Invoke($"Target: {best.Name}");
            }
            else
            {
                OnStatusMessage?.Invoke($"No hostile target within {maxRange:0}m");
            }
            return best;
        }

        public void SetPvpCape(string color)
        {
            string c = string.IsNullOrEmpty(color) ? "none" : color.ToLowerInvariant();
            SelfCape = c;
            _ws?.SendPvpCape(c);
            OnStatusMessage?.Invoke(c == "none" ? "PvP Cape removed" : $"Equipped {char.ToUpperInvariant(c[0])}{c.Substring(1)} PvP Cape");
            OnWorldStateChanged?.Invoke();
        }

        public void RequestDuel(int targetId) { _ws?.SendDuelRequest(targetId); }
        public void RespondDuel(bool accept) { _ws?.SendDuelRespond(accept); }
        public void CancelDuel() { _ws?.SendDuelCancel(); ActiveDuelOpponentId = 0; OnWorldStateChanged?.Invoke(); }
        public void RequestInspect(int targetId) { _ws?.SendCharInspect(targetId); }

        private void HandlePvpCapeUpdate(PvpCapeUpdateDto dto)
        {
            if (dto == null) return;
            string cape = string.IsNullOrEmpty(dto.cape) ? "none" : dto.cape.ToLowerInvariant();
            if (dto.id == SelfEntityId) SelfCape = cape;
            if (_entities.TryGetValue(dto.id, out var ent))
            {
                ent.Cape = cape;
                ApplyCapeAura(ent);
            }
            OnWorldStateChanged?.Invoke();
        }

        private void ApplyCapeAura(WorldEntity ent)
        {
            if (ent?.Root == null) return;
            if (ent.CapeAuraGo != null) { Destroy(ent.CapeAuraGo); ent.CapeAuraGo = null; }
            string c = (ent.Cape ?? "none").ToLowerInvariant();
            if (c == "none" || string.IsNullOrEmpty(c)) return;

            // Run #44 Fix 2 (41197.mp4): Subtle hollow colored ring (alpha 0.35), NEVER a solid white disc!
            Color col = c == "red" ? new Color(0.95f, 0.16f, 0.16f, 0.35f)
                : c == "blue" ? new Color(0.18f, 0.50f, 1.00f, 0.35f)
                : c == "yellow" ? new Color(1.00f, 0.84f, 0.14f, 0.35f)
                : new Color(0.16f, 0.16f, 0.22f, 0.42f);

            var go = new GameObject("CapeAura");
            go.transform.SetParent(ent.Root.transform, false);
            go.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetSharedCapeRingMesh();
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var shader = Shader.Find("Mobile/Particles/Alpha Blended") ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", col);
            if (mat.HasProperty("_Color")) mat.color = col;
            mr.material = mat;
            ent.CapeAuraGo = go;
        }

        private static Mesh _sharedCapeRingMesh;
        private static Mesh GetSharedCapeRingMesh()
        {
            if (_sharedCapeRingMesh != null) return _sharedCapeRingMesh;
            const int segs = 36;
            const float innerR = 0.58f;
            const float outerR = 0.78f;
            var verts = new Vector3[segs * 2];
            var tris = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                verts[i * 2] = new Vector3(cs * innerR, 0f, sn * innerR);
                verts[i * 2 + 1] = new Vector3(cs * outerR, 0f, sn * outerR);
                int ni = ((i + 1) % segs) * 2;
                int t = i * 6;
                tris[t] = i * 2; tris[t + 1] = i * 2 + 1; tris[t + 2] = ni + 1;
                tris[t + 3] = i * 2; tris[t + 4] = ni + 1; tris[t + 5] = ni;
            }
            _sharedCapeRingMesh = new Mesh { name = "CapeAuraRing" };
            _sharedCapeRingMesh.vertices = verts;
            _sharedCapeRingMesh.triangles = tris;
            _sharedCapeRingMesh.RecalculateNormals();
            return _sharedCapeRingMesh;
        }

        private void HandleDuelIncoming(DuelIncomingDto dto) { OnDuelInviteReceived?.Invoke(dto); }
        private void HandleDuelStart(DuelStartDto dto)
        {
            if (dto == null) return;
            ActiveDuelOpponentId = dto.aId == SelfEntityId ? dto.bId : dto.aId;
            DuelCountdownEndUnscaled = Time.unscaledTime + Mathf.Max(1f, dto.countdownMs / 1000f);
            OnDuelStarted?.Invoke(dto);
            OnWorldStateChanged?.Invoke();
        }
        private void HandleDuelEnd(DuelEndDto dto)
        {
            ActiveDuelOpponentId = 0;
            DuelCountdownEndUnscaled = 0f;
            OnDuelEnded?.Invoke(dto);
            OnWorldStateChanged?.Invoke();
        }
        private void HandleDuelDeclined(DuelDeclinedDto dto)
        {
            OnStatusMessage?.Invoke($"{dto?.byName ?? "Player"} declined your Duel.");
        }
        private void HandleCharInspectData(InspectDataDto dto)
        {
            LastInspected = dto;
            OnInspectReceived?.Invoke(dto);
        }

        public void AttackCurrentOrNearest()
        {
            if (!InWorld || _ws == null || !_ws.IsConnected) return;

            if (SelfDead)
            {
                _ws.SendRespawnRequest();
                OnStatusMessage?.Invoke("Respawn requested...");
                return;
            }

            WorldEntity target = SelectedTarget;
            if (target == null || target.Dead || (target.Kind != "monster" && !IsHostilePlayer(target)))
            {
                target = TargetNearestHostile(25f);
            }

            if (target == null)
            {
                OnStatusMessage?.Invoke("No hostile target in range");
                return;
            }

            // Auto-face target immediately
            if (_entities.TryGetValue(SelfEntityId, out var se))
            {
                Vector3 d = target.Position - se.Position; d.y = 0f;
                if (d.sqrMagnitude > 0.04f) se.RotY = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            }

            float range = GetEquippedWeaponClass() == "bow" ? 11.5f : 3.2f;
            float distXZ = Vector2.Distance(new Vector2(SelfPosition.x, SelfPosition.z), new Vector2(target.Position.x, target.Position.z));
            if (distXZ > range + 0.35f)
            {
                Vector3 dest = target.Position;
                if (_janganLoader != null) dest = _janganLoader.ResolveSolidCollision(SelfPosition, dest, 0.45f);
                _ws.SendMoveClick(dest.x, dest.z);
                OnStatusMessage?.Invoke($"Approaching {target.Name}...");
                return;
            }

            if (target.Kind == "player")
                _ws.SendPvpAttack(target.Id);
            else
                _ws.SendCombatAttack(target.Id);
            if (_entities.TryGetValue(SelfEntityId, out var selfEnt) && Time.time >= selfEnt.SkillAnimLockUntil)
            {
                TriggerWeaponTrail(0.38f);
                PlaySelfAttackCombo(selfEnt);
            }
            OnStatusMessage?.Invoke($"Attacking {target.Name}");
        }

        public void SelectTarget(int entityId)
        {
            if (entityId == SelectedTargetId) return;
            SelectedTargetId = entityId;
            if (entityId == 0)
            {
                _ws?.SendTargetClear();
            }
            else
            {
                _sfx?.PlayUiTap();
                // Server gameloop rejects target.set for NPCs/drops with ERR_NOT_FOUND!
                // Only send target.set for combat-targetable entities (monsters/players).
                if (_entities.TryGetValue(entityId, out var ent) && (ent.Kind == "monster" || ent.Kind == "player"))
                    _ws?.SendTargetSet(entityId);
                else
                    _ws?.SendTargetClear();
            }
            OnWorldStateChanged?.Invoke();
        }

        /// <summary>
        /// Hook for Phase 2: asynchronously load Jangan or zone/model .glb files via glTFast.
        /// Example URL: ProtocolConfig.AssetsBaseUrl + "/models/CentralAsiaShop_01.glb"
        /// </summary>
        public async Task<bool> LoadZoneGlbAsync(string glbUrl, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            if (string.IsNullOrEmpty(glbUrl)) return false;

            try
            {
                var gltf = new GltfImport(materialGenerator: AndroidSafeMaterialGenerator.Instance);
                bool loaded = await gltf.Load(glbUrl);
                if (!loaded)
                {
                    Debug.LogWarning($"[WorldManager] glTFast failed loading {glbUrl}");
                    return false;
                }

                var host = new GameObject($"GLB_{System.IO.Path.GetFileNameWithoutExtension(glbUrl)}");
                host.transform.SetParent(_zoneGeoContainer, false);
                host.transform.SetPositionAndRotation(position, rotation);
                host.transform.localScale = scale;

                bool instantiated = await gltf.InstantiateMainSceneAsync(host.transform);
                if (!instantiated)
                {
                    Destroy(host);
                    return false;
                }

                Debug.Log($"[WorldManager] Loaded glTFast asset: {glbUrl}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WorldManager] glTFast exception for {glbUrl}: {ex.Message}");
                return false;
            }
        }

        #region Server Message Handlers

        private void HandleZoneInit(ZoneInitDto dto)
        {
            ClearWorld();

            ZoneId = dto.zoneId ?? string.Empty;
            ZoneName = !string.IsNullOrEmpty(dto.zoneName) ? dto.zoneName : ZoneId;
            ZoneKind = dto.kind ?? string.Empty;

            if (dto.self != null)
            {
                SelfEntityId = dto.self.entityId;
                SelfCharId = dto.self.charId ?? string.Empty;
                SelfName = dto.self.name ?? "Player";
                SelfHeroReady = false;
                SelfRace = !string.IsNullOrEmpty(dto.self.race) ? dto.self.race : "chinese";
                SelfGender = !string.IsNullOrEmpty(dto.self.gender) ? dto.self.gender : "male";
                SelfStyle = !string.IsNullOrEmpty(dto.self.style) ? dto.self.style : "chinaman_warrior";
                SelfLevel = dto.self.level;
                _lastKnownLevel = dto.self.level;
                SelfHp = dto.self.hp;
                SelfMaxHp = Mathf.Max(1, dto.self.derived != null && dto.self.derived.maxHp > 0 ? dto.self.derived.maxHp : Mathf.Max(1, dto.self.hp));
                SelfMp = dto.self.mp;
                SelfMaxMp = Mathf.Max(1, dto.self.derived != null && dto.self.derived.maxMp > 0 ? dto.self.derived.maxMp : Mathf.Max(1, dto.self.mp));
                SelfDead = dto.self.dead;
                SelfXp = dto.self.xp;
                SelfXpToNext = dto.self.xpToNext > 0 ? dto.self.xpToNext : 1;
                SelfSp = dto.self.sp;
                SelfStatPoints = dto.self.statPoints;
                SelfStr = dto.self.str;
                SelfInt = dto.self.@int;
                SelfJade = dto.self.jade;
                SelfMasteries.Clear();
                if (dto.self.masteries != null)
                {
                    for (int i = 0; i < dto.self.masteries.Length; i++)
                    {
                        var m = dto.self.masteries[i];
                        string mid = !string.IsNullOrEmpty(m.masteryId) ? m.masteryId : m.id;
                        if (!string.IsNullOrEmpty(mid))
                            SelfMasteries[mid] = m.level;
                    }
                }
                KnownSkills.Clear();
                if (dto.self.knownSkills != null)
                {
                    for (int i = 0; i < dto.self.knownSkills.Length; i++)
                    {
                        if (!string.IsNullOrEmpty(dto.self.knownSkills[i]))
                            KnownSkills.Add(dto.self.knownSkills[i]);
                    }
                }
                ActiveBuffs.Clear();
                if (dto.self.buffs != null) ActiveBuffs.AddRange(dto.self.buffs);
                LoadCharStatsCache(SelfName, out long cachedG, out _, out _);
                _cachedCharGold = cachedG;
                if (dto.self.inventory != null)
                {
                    SelfGold = dto.self.inventory.gold > 0 ? dto.self.inventory.gold : (dto.self.gold > 0 ? dto.self.gold : _cachedCharGold);
                    if (SelfGold > 0) _cachedCharGold = SelfGold;
                    InventoryBag = dto.self.inventory.bag;
                    EquippedSlots = dto.self.inventory.equip;
                    SaveEquippedLoadoutCache(SelfName, EquippedSlots);
                }
                else if (dto.self.gold > 0)
                {
                    SelfGold = dto.self.gold;
                    _cachedCharGold = SelfGold;
                }
                else if (_cachedCharGold > 0)
                {
                    SelfGold = _cachedCharGold;
                }
                SaveCharStatsCache(SelfName, SelfGold, SelfMaxHp, SelfMaxMp);
                LoadMacroPrefsForSelf();
            }

            if (dto.entities != null)
            {
                for (int i = 0; i < dto.entities.Length; i++)
                {
                    UpsertEntity(dto.entities[i]);
                }
            }

            if (!_entities.ContainsKey(SelfEntityId) && SelfEntityId != 0)
            {
                // Fallback self marker so player camera always anchors cleanly
                UpsertEntity(new EntityDto
                {
                    id = SelfEntityId,
                    kind = "player",
                    modelKey = dto.self?.style ?? "chinaman_warrior",
                    name = SelfName,
                    level = SelfLevel,
                    hp = SelfHp,
                    maxHp = SelfMaxHp,
                    dead = SelfDead,
                    x = 0f,
                    y = 0f,
                    z = 0f
                });
            }

            if (_entities.TryGetValue(SelfEntityId, out var selfEntity))
            {
                SelfPosition = selfEntity.Position;
                PositionGroundUnder(SelfPosition);
            }

            ExitLobby3DStage(false);
            InWorld = true;
            _controls.InputEnabled = true;

            // Run #39 Bug 3a: Frame hero horizontally on spawn (never looking straight down at the floor!)
            if (_controls != null && _controls.Mode != CameraMode.Mode2D)
                _controls.SetCameraAngles(_controls.Yaw, 18f, 13.5f);
            // Snap camera immediately to player so frame 1 looks at the character instead of lerping from (0,0,0)
            SnapCameraToTarget();

            // Tell server client finished loading zone state
            _ws.SendZoneReady();
            // Fetch live Silk/Jade wallet balance from WebWallet via exch.wallet (closes right after receipt)
            RefreshWalletBalance();
            OnStatusMessage?.Invoke($"Entered {ZoneName}");
            OnWorldStateChanged?.Invoke();

            // Stream authentic Jangan/Donwhang 3D terrain & apply balanced per-zone lighting!
            ApplyZoneLighting(ZoneId);
            if (_janganLoader != null && _janganLoader.SupportsZone(ZoneId))
            {
                _ = _janganLoader.LoadZoneAsync(ZoneId, SelfPosition);
                LoadZoneMusicAsync(ZoneId, ZoneKind);
            }
        }

        private void HandleZoneTransfer(ZoneTransferDto dto)
        {
            OnStatusMessage?.Invoke($"Transferring to {dto.zoneId}...");
            if (!string.IsNullOrEmpty(dto.wsUrl) && !string.IsNullOrEmpty(dto.ticket))
            {
                _ws.ConnectWithTicket(dto.wsUrl, dto.ticket);
            }
        }

        private void HandleStateDelta(StateDeltaDto dto)
        {
            if (dto.add != null)
            {
                for (int i = 0; i < dto.add.Length; i++)
                    UpsertEntity(dto.add[i]);
            }

            if (dto.rem != null)
            {
                for (int i = 0; i < dto.rem.Length; i++)
                    RemoveEntity(dto.rem[i]);
            }
        }

        private void HandleEntityMove(EntityMoveDto dto)
        {
            if (!_entities.TryGetValue(dto.id, out var e)) return;
            float fy = ResolveGroundY(dto.fx, dto.fz, dto.fy);
            float ty = ResolveGroundY(dto.tx, dto.tz, dto.fy);
            e.Position = new Vector3(dto.fx, fy, dto.fz);
            e.MoveTarget = new Vector3(dto.tx, ty, dto.tz);
            e.MoveSpeed = dto.speed > 0.1f ? dto.speed : 8f;
            e.IsMoving = true;

            Vector3 dir = e.MoveTarget - e.Position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                e.RotY = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            }
        }

        private void HandleEntityStop(EntityStopDto dto)
        {
            if (!_entities.TryGetValue(dto.id, out var e)) return;
            float y = ResolveGroundY(dto.x, dto.z, dto.y);
            e.Position = new Vector3(dto.x, y, dto.z);
            e.IsMoving = false;
            if (e.Root != null)
                e.Root.transform.position = e.Position;

            if (e.Id == SelfEntityId)
            {
                SelfPosition = e.Position;
                PositionGroundUnder(SelfPosition);
            }
        }

        private void HandleEntityHp(EntityHpDto dto)
        {
            if (_entities.TryGetValue(dto.id, out var e))
            {
                e.Hp = dto.hp;
                if (dto.maxHp > 0) e.MaxHp = dto.maxHp;
            }

            if (dto.id == SelfEntityId)
            {
                SelfHp = dto.hp;
                if (dto.maxHp > 0) SelfMaxHp = dto.maxHp;
            }
            OnWorldStateChanged?.Invoke();
        }

        private void HandleCombatEvent(CombatEventDto dto)
        {
            if (_entities.TryGetValue(dto.dst, out var dst))
            {
                dst.Hp = dto.dstHp;
                if (dto.dst == SelfEntityId)
                    SelfHp = dto.dstHp;
            }

            if (dto.src == SelfEntityId || dto.dst == SelfEntityId)
            {
                string hitText = dto.miss
                    ? "MISS"
                    : dto.blocked
                        ? "BLOCK"
                        : dto.crit
                            ? $"{dto.dmg}!"
                            : dto.dmg.ToString();
                string dir = dto.src == SelfEntityId ? "Hit" : "Took";
                OnStatusMessage?.Invoke($"{dir}: {hitText}");

                if (_entities.TryGetValue(dto.dst, out var hitTarget))
                {
                    Color dmgCol = dto.dst == SelfEntityId
                        ? new Color(1f, 0.30f, 0.26f)
                        : dto.crit
                            ? new Color(1f, 0.44f, 0.14f)
                            : new Color(1f, 0.88f, 0.34f);
                    OnFloatingDamage?.Invoke(hitTarget.Position + Vector3.up * 2.5f, hitText, dmgCol);

                    if (!dto.miss)
                    {
                        string wClass = GetEquippedWeaponClass();
                        _sfx?.PlayCombatHit(wClass, dto.crit, dto.blocked);
                        _vfx?.SpawnHitSparks(hitTarget.Position + Vector3.up * 1.15f, dto.crit);
                        if (!hitTarget.Dead)
                        {
                            if (dto.dst == SelfEntityId)
                            {
                                hitTarget.CombatAnimLock = 0.35f;
                                PlayEntityAnim(hitTarget, dto.blocked ? new[] { "block", "hit" } : new[] { "hit", "hit_hard" }, false, true);
                            }
                            else if (hitTarget.Kind == "monster")
                            {
                                hitTarget.CombatAnimLock = 0.38f;
                                PlayEntityAnim(hitTarget, new[] { "damage01", "damage02", "hit", "hit_hard" }, false, true);
                            }
                        }
                    }
                }
            }
            if (_entities.TryGetValue(dto.src, out var srcEnt) && !srcEnt.Dead)
            {
                if (Time.time < srcEnt.SkillAnimLockUntil)
                {
                    if (dto.src == SelfEntityId)
                    {
                        _combatStanceTimer = 4.5f;
                        TriggerWeaponTrail(0.38f);
                    }
                }
                else if (dto.src == SelfEntityId)
                {
                    _combatStanceTimer = 4.5f;
                    srcEnt.CombatAnimLock = 0.62f;
                    TriggerWeaponTrail(0.38f);
                    PlaySelfAttackCombo(srcEnt);
                }
                else
                {
                    srcEnt.CombatAnimLock = 0.65f;
                    PlayEntityAnim(srcEnt, new[] { "attack01", "attack02", "attack01_unarmed", "attack" }, false, true);
                }
            }
            OnWorldStateChanged?.Invoke();
        }

        private void HandleCombatDeath(CombatDeathDto dto)
        {
            if (_entities.TryGetValue(dto.id, out var e))
            {
                e.Dead = true;
                e.IsMoving = false;
                e.Hp = 0;
                if (e.Root != null && e.LoadedModel == null)
                    e.Root.transform.localScale = new Vector3(e.Root.transform.localScale.x, 0.3f, e.Root.transform.localScale.z);
                PlayEntityAnim(e, new[] { "die", "die_loop" }, false);
            }

            if (dto.id == SelfEntityId)
            {
                SelfDead = true;
                SelfHp = 0;
                HasLastDeath = true;
                LastDeathPos = SelfPosition;
                OnStatusMessage?.Invoke("You have died.");
            }
            else
            {
                if (dto.killerId == SelfEntityId && SelfZerkOrbs < 5)
                    SelfZerkOrbs++;
                if (dto.id == SelectedTargetId)
                    SelectedTargetId = 0;
            }
            OnWorldStateChanged?.Invoke();
        }

        private void HandleServerError(ErrDto dto)
        {
            if (dto == null) return;
            if (dto.code == "ERR_COOLDOWN" || dto.code == "ERR_BUSY")
            {
                // Run #44 Fix 5 (41197.mp4): Suppress repetitive "Please wait" / cooldown toast spam during normal taps!
                return;
            }
            if (AutoHuntEnabled && dto.code == "ERR_NOT_FOUND")
            {
                SelectedTargetId = 0;
                _pendingCastGroup = null;
                return;
            }
            if (dto.code == "ERR_RANGE")
            {
                var tgt = SelectedTarget;
                if (tgt != null && tgt.Kind == "npc")
                {
                    OnStatusMessage?.Invoke($"Too far from {tgt.Name} — walking closer...");
                    StartAutoWalk(tgt.Position.x, tgt.Position.z, tgt.Name);
                    return;
                }
                OnStatusMessage?.Invoke("Too far away — move closer.");
                return;
            }
            if (dto.code == "ERR_AUTH")
            {
                // Run #39 Bug 6: Suppress raw ERR_AUTH spam during silent auto-reconnect (fresh ticket handles recovery!)
                if (IsReconnecting) return;
                OnStatusMessage?.Invoke("Session expired — please reconnect.");
                return;
            }
            OnStatusMessage?.Invoke(FormatServerErrorToast(dto.code, dto.key));
        }

        private static string FormatServerErrorToast(string code, string key = null)
        {
            if (!string.IsNullOrEmpty(key))
            {
                switch (key)
                {
                    case "err.skill.requires_downed": return "Target must be knocked down first";
                    case "err.skill.requires_shield": return "Equip a shield first";
                    case "err.skill.shield_broken": return "Your shield is broken";
                    case "err.skill.weapon_broken": return "Your weapon is broken";
                    case "err.profession.tool_no_combat": return "Unequip gathering tool first";
                }
            }
            if (string.IsNullOrEmpty(code)) return "Action unavailable right now.";
            switch (code)
            {
                case "ERR_VALIDATION": return "Action requirements not met";
                case "ERR_REQ_WEAPON": return "Equip required weapon or shield first";
                case "ERR_NO_GOLD": return "Not enough Gold";
                case "ERR_NO_JADE": return "Not enough Silk";
                case "ERR_BAG_FULL": return "Inventory bag is full";
                case "ERR_LOW_MP": return "Not enough MP";
                case "ERR_DEAD": return "Cannot do that while dead";
                case "ERR_LEVEL": return "Level requirement not met";
                case "ERR_BUSY": return "Please wait a moment and try again";
                case "ERR_COOLDOWN": return "Still on cooldown";
                case "ERR_NOT_FOUND": return "Target or item not found";
                case "ERR_UNKNOWN_SKILL": return "Learn this skill first in Skills (S)";
                case "ERR_RATE": return "Too fast — slow down slightly";
                default: return "Action could not be completed";
            }
        }

        private void HandleKick(KickDto dto)
        {
            IsReconnecting = false;
            OnStatusMessage?.Invoke($"Kicked: {dto.reason}");
            ClearWorld();
        }

        private void HandleDisconnected(string reason)
        {
            if (IsReconnecting)
            {
                // Preserve live Jangan scene while RuntimeUI performs silent backoff auto-reconnect
                _pendingCastGroup = null;
                return;
            }
            OnStatusMessage?.Invoke($"Disconnected: {reason}");
            ClearWorld();
        }

        // =================== Run #33: Guild / Party / Trade / Stall / Quest Handlers ===================
        private void HandleGuildState(GuildStateDto dto)
        {
            if (dto == null) return;
            CurrentGuild = dto.hasGuild ? dto.guild : null;
            GuildMyPerms = dto.myPerms;
            GuildMembers.Clear();
            if (dto.hasGuild && dto.members != null) GuildMembers.AddRange(dto.members);
            GuildApps.Clear();
            if (dto.hasGuild && dto.applications != null) GuildApps.AddRange(dto.applications);
            OnSocialStateChanged?.Invoke();
        }

        private void HandleGuildInvited(GuildInvitedDto dto)
        {
            PendingGuildInvite = dto;
            OnStatusMessage?.Invoke($"Guild invite from {dto?.fromName} ({dto?.guildName})");
            OnSocialStateChanged?.Invoke();
        }

        private void HandleGuildLeft(GuildLeftDto dto)
        {
            CurrentGuild = null;
            GuildMembers.Clear();
            GuildApps.Clear();
            GuildBank = null;
            OnStatusMessage?.Invoke($"Left guild ({dto?.reason})");
            OnSocialStateChanged?.Invoke();
        }

        private void HandleGuildBankState(GuildBankStateDto dto)
        {
            GuildBank = dto;
            OnSocialStateChanged?.Invoke();
        }

        private void HandleGuildDirectory(GuildDirectoryDto dto)
        {
            GuildDirRows.Clear();
            GuildDirTotal = dto != null ? dto.total : 0;
            if (dto?.guilds != null) GuildDirRows.AddRange(dto.guilds);
            OnSocialStateChanged?.Invoke();
        }

        private void HandleGuildLog(GuildLogDto dto)
        {
            GuildLogEntries.Clear();
            if (dto?.entries != null) GuildLogEntries.AddRange(dto.entries);
            OnSocialStateChanged?.Invoke();
        }

        private void HandlePartyInvited(PartyInvitedDto dto)
        {
            PendingPartyInvite = dto;
            OnStatusMessage?.Invoke($"Party invite from {dto?.fromName} (Lv.{dto?.fromLevel})");
            OnSocialStateChanged?.Invoke();
        }

        private void HandlePartyUpdate(PartyUpdateDto dto)
        {
            CurrentParty = (dto != null && !string.IsNullOrEmpty(dto.partyId)) ? dto : null;
            OnSocialStateChanged?.Invoke();
            OnWorldStateChanged?.Invoke();
        }

        private void HandlePartyLeft(PartyLeftDto dto)
        {
            CurrentParty = null;
            OnStatusMessage?.Invoke($"Party ended ({dto?.reason})");
            OnSocialStateChanged?.Invoke();
            OnWorldStateChanged?.Invoke();
        }

        private void HandlePartyMatchBoard(PartyMatchBoardDto dto)
        {
            PartyMatchRows.Clear();
            PartyAppliedMatchId = dto != null ? dto.appliedMatchId : 0;
            if (dto?.rows != null) PartyMatchRows.AddRange(dto.rows);
            OnSocialStateChanged?.Invoke();
        }

        private void HandlePartyMatchApplication(PartyApplicantDto dto)
        {
            PendingPartyApplicant = dto;
            if (dto != null) OnStatusMessage?.Invoke($"Party match applicant: {dto.name} Lv.{dto.level}");
            OnSocialStateChanged?.Invoke();
        }

        private void HandleTradeIncoming(TradeIncomingDto dto)
        {
            PendingTradeIncoming = dto;
            OnStatusMessage?.Invoke($"Trade request from {dto?.fromName}");
            OnSocialStateChanged?.Invoke();
        }

        private void HandleTradeUpdate(TradeUpdateDto dto)
        {
            PendingTradeIncoming = null;
            ActiveTrade = dto;
            OnSocialStateChanged?.Invoke();
        }

        private void HandleTradeClose(TradeCloseDto dto)
        {
            PendingTradeIncoming = null;
            ActiveTrade = null;
            OnStatusMessage?.Invoke($"Trade closed: {dto?.reason}");
            OnSocialStateChanged?.Invoke();
        }

        private void HandleStallOwn(StallOwnDto dto)
        {
            bool wasOpen = OwnStall != null;
            OwnStall = (dto != null && dto.hasStall) ? dto.stall : null;
            bool isOpen = OwnStall != null;
            if (_entities.TryGetValue(SelfEntityId, out var selfEnt))
            {
                SyncEntityStallVisual(selfEnt, isOpen);
                if (isOpen && !wasOpen)
                {
                    IsSitting = true;
                    selfEnt.IsMoving = false;
                    CancelAutoWalk(true);
                    selfEnt.CombatAnimLock = 0.55f;
                    PlayEntityAnim(selfEnt, new[] { "sit", "sit_breath" }, false, true);
                }
                else if (!isOpen && wasOpen)
                {
                    IsSitting = false;
                    selfEnt.CombatAnimLock = 0.55f;
                    PlayEntityAnim(selfEnt, new[] { "sit_stand", "idle" }, false, true);
                }
            }
            OnSocialStateChanged?.Invoke();
        }

        private void HandleStallView(StallViewDto dto)
        {
            ViewingStall = dto;
            OnSocialStateChanged?.Invoke();
        }

        private void HandleStallViewClosed(StallViewClosedDto dto)
        {
            ViewingStall = null;
            OnStatusMessage?.Invoke($"Stall closed ({dto?.reason})");
            OnSocialStateChanged?.Invoke();
        }

        private void HandleStallBoard(StallBoardDto dto)
        {
            if (dto == null) return;
            bool has = dto.hasStall && dto.stall != null;
            if (has) StallBoards[dto.id] = dto.stall;
            else StallBoards.Remove(dto.id);
            if (_entities.TryGetValue(dto.id, out var ent))
                SyncEntityStallVisual(ent, has);
            OnSocialStateChanged?.Invoke();
        }

        private void HandleQuestCatalog(QuestCatalogDto dto)
        {
            QuestCatalog.Clear();
            if (dto?.available != null) QuestCatalog.AddRange(dto.available);
            OnSocialStateChanged?.Invoke();
        }

        private void HandleQuestState(QuestStateListDto dto)
        {
            QuestStates.Clear();
            if (dto?.mine != null) QuestStates.AddRange(dto.mine);
            OnSocialStateChanged?.Invoke();
        }

        private void HandleQuestProgress(QuestProgressDto dto)
        {
            if (dto == null || string.IsNullOrEmpty(dto.questId)) return;
            for (int i = 0; i < QuestStates.Count; i++)
            {
                if (QuestStates[i]?.def != null && QuestStates[i].def.id == dto.questId)
                {
                    QuestStates[i].units = dto.units;
                    QuestStates[i].state = dto.state;
                    if (dto.state == "completed")
                        OnStatusMessage?.Invoke($"Quest complete: {QuestStates[i].def.title}!");
                    break;
                }
            }
            OnSocialStateChanged?.Invoke();
        }

        public void ClearPendingGuildInvite() { PendingGuildInvite = null; OnSocialStateChanged?.Invoke(); }
        public void ClearPendingPartyInvite() { PendingPartyInvite = null; OnSocialStateChanged?.Invoke(); }
        public void ClearPendingTradeInvite() { PendingTradeIncoming = null; OnSocialStateChanged?.Invoke(); }
        public void ClearPendingPartyApplicant() { PendingPartyApplicant = null; OnSocialStateChanged?.Invoke(); }

        #endregion

        #region Entity Spawning & Movement

        private void UpsertEntity(EntityDto dto)
        {
            if (dto == null || dto.id == 0) return;

            bool isNew = !_entities.TryGetValue(dto.id, out var e);
            if (isNew)
            {
                e = new WorldEntity { Id = dto.id };
                _entities[dto.id] = e;
            }

            e.Kind = string.IsNullOrEmpty(dto.kind) ? "monster" : dto.kind;
            e.Name = !string.IsNullOrEmpty(dto.name) ? dto.name : $"{e.Kind}_{dto.id}";
            e.ModelKey = dto.modelKey ?? string.Empty;
            e.NpcId = dto.npcId ?? string.Empty;
            e.Rarity = dto.rarity ?? string.Empty;
            e.Level = dto.level;
            e.Hp = dto.hp;
            e.MaxHp = Mathf.Max(1, dto.maxHp > 0 ? dto.maxHp : Mathf.Max(1, dto.hp));
            e.Dead = dto.dead;
            float y = ResolveGroundY(dto.x, dto.z, dto.y);
            e.Position = ProtocolConfig.GameToUnity(dto.x, y, dto.z);
            e.RotY = dto.rotY;

            if (dto.moving != null && dto.moving.speed > 0.01f)
            {
                e.IsMoving = true;
                float ty = ResolveGroundY(dto.moving.tx, dto.moving.tz, y);
                e.MoveTarget = new Vector3(dto.moving.tx, ty, dto.moving.tz);
                e.MoveSpeed = dto.moving.speed;
            }
            else
            {
                e.IsMoving = false;
            }

            if (e.Root == null)
            {
                e.Root = CreatePlaceholderVisual(e, out var rend, out var nose);
                e.PrimaryRenderer = rend;
                e.FacingNose = nose;
            }

            if (!e.ModelLoadStarted && _cache != null && e.Kind != "ground_item")
            {
                e.ModelLoadStarted = true;
                _ = LoadEntityModelAsync(e);
            }

            e.Root.transform.position = e.Position;
            e.Root.transform.rotation = Quaternion.Euler(0f, e.RotY, 0f);
            if (e.Dead)
                e.Root.transform.localScale = new Vector3(e.Root.transform.localScale.x, 0.3f, e.Root.transform.localScale.z);

            if (e.Id == SelfEntityId)
            {
                SelfPosition = e.Position;
                if (e.Hp > 0) SelfHp = e.Hp;
                if (e.MaxHp > 1) SelfMaxHp = e.MaxHp;
            }
            if (dto.stall != null && !string.IsNullOrEmpty(dto.stall.title))
                StallBoards[e.Id] = dto.stall;
            if (!string.IsNullOrEmpty(dto.guild))
                e.GuildName = dto.guild;
            if (!string.IsNullOrEmpty(dto.cape) && e.Cape != dto.cape)
            {
                e.Cape = dto.cape;
                ApplyCapeAura(e);
            }
            if (e.Kind == "ground_item" && !e.SoxPillarSpawned)
            {
                string check = $"{dto.name} {dto.itemId} {dto.rarity}".ToLowerInvariant();
                if (check.Contains("seal") || check.Contains("sox") || check.Contains("star") || check.Contains("moon") || check.Contains("sun") || check.Contains("rare"))
                {
                    e.SoxPillarSpawned = true;
                    _vfx?.SpawnSoxDropPillar(e.Position);
                    _sfx?.PlayLevelUp();
                    OnStatusMessage?.Invoke($"★ SOX Drop: {e.Name}!");
                }
            }
        }

        private void RemoveEntity(int id)
        {
            if (!_entities.TryGetValue(id, out var e)) return;
            if (e.Root != null)
                Destroy(e.Root);
            _entities.Remove(id);
            if (id == SelectedTargetId)
            {
                SelectedTargetId = 0;
                OnWorldStateChanged?.Invoke();
            }
        }

        private void StepEntityMovement(float dt)
        {
            foreach (var kv in _entities)
            {
                WorldEntity e = kv.Value;
                if (e.Root == null) continue;
                if (e.CombatAnimLock > 0f) e.CombatAnimLock = Mathf.Max(0f, e.CombatAnimLock - dt);
                bool hasStall = (e.Id == SelfEntityId && OwnStall != null) || StallBoards.ContainsKey(e.Id);
                SyncEntityStallVisual(e, hasStall);

                if (e.IsMoving && !hasStall)
                {
                    Vector3 target = new Vector3(e.MoveTarget.x, e.Position.y, e.MoveTarget.z);
                    float moveStep = e.MoveSpeed * (e.Kind == "player" ? 1.30f : 1.0f) * dt;
                    Vector3 next = Vector3.MoveTowards(e.Position, target, moveStep);
                    if (e.Id == SelfEntityId && _janganLoader != null)
                        next = _janganLoader.ResolveSolidCollision(e.Position, next, 0.45f);
                    float surfY = ResolveGroundY(next.x, next.z, e.Position.y);
                    // Smooth Y transitions across Jangan & Donwhang stairs, bridges, and elevated plazas
                    next.y = Mathf.MoveTowards(e.Position.y, surfY, 18f * dt);
                    e.Position = next;
                    Vector3 delta = target - e.Position;
                    delta.y = 0f;
                    float distXZ = Mathf.Sqrt(delta.x * delta.x + delta.z * delta.z);
                    bool animUnlocked = e.CombatAnimLock <= 0f && Time.time >= e.SkillAnimLockUntil;
                    if (distXZ <= 0.12f)
                    {
                        e.Position = new Vector3(e.MoveTarget.x, e.Position.y, e.MoveTarget.z);
                        e.IsMoving = false;
                        if (animUnlocked)
                            PlayEntityAnim(e, new[] { "idle", "stand01", "stand02" }, true, true);
                    }
                    else
                    {
                        e.RotY = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                        if (animUnlocked)
                            PlayEntityAnim(e, new[] { "run", "walk" }, true);
                    }
                }
                else if (!e.Dead && e.CombatAnimLock <= 0f && Time.time >= e.SkillAnimLockUntil)
                {
                    if (hasStall || (e.Id == SelfEntityId && IsSitting))
                    {
                        if (e.AnimComponent == null || !e.AnimComponent.isPlaying || e.ActiveAnimState != "sit_breath")
                            PlayEntityAnim(e, new[] { "sit_breath", "sit" }, true);
                    }
                    else if (e.AnimComponent != null && !e.AnimComponent.isPlaying)
                    {
                        if (e.Id == SelfEntityId && _combatStanceTimer > 0f)
                        {
                            string wc = GetEquippedWeaponClass();
                            string[] readyAnims = wc == "spear"
                                ? new[] { "ready_spear", "ready", "idle_spear", "idle" }
                                : wc == "bow"
                                    ? new[] { "ready_bow", "ready", "idle_bow", "idle" }
                                    : new[] { "ready", "idle" };
                            PlayEntityAnim(e, readyAnims, true);
                        }
                        else
                        {
                            PlayEntityAnim(e, new[] { "idle", "stand01", "stand02" }, true);
                        }
                    }
                    else if (e.Id == SelfEntityId && !ReturnActive)
                    {
                        _idleFidgetTimer += dt;
                        if (_idleFidgetTimer >= 18f)
                        {
                            _idleFidgetTimer = 0f;
                            e.CombatAnimLock = 1.6f;
                            PlayEntityAnim(e, new[] { "idle_alt", "idle" }, false, true);
                        }
                    }
                }

                e.Root.transform.position = e.Position;
                e.Root.transform.rotation = Quaternion.Euler(0f, e.RotY, 0f);

                if (e.Id == SelfEntityId)
                {
                    SelfPosition = e.Position;
                    PositionGroundUnder(SelfPosition);
                    // Detect crossing Jangan Town walls for ornate zone/gate entry banner (ONLY inside Jangan!)
                    bool inJangan = !string.IsNullOrEmpty(ZoneId) && ZoneId.IndexOf("jangan", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (inJangan)
                    {
                        bool inWalls = JanganTownWallRect.Contains(new Vector2(SelfPosition.x, SelfPosition.z));
                        if (!_hasWallState)
                        {
                            _hasWallState = true;
                            _wasInJanganWalls = inWalls;
                        }
                        else if (inWalls != _wasInJanganWalls)
                        {
                            _wasInJanganWalls = inWalls;
                            CrossfadeMusic(inWalls ? "music/v36b_jangan_town.ogg" : "music/v36b_jangan_field.ogg");
                            string gateName = SelfPosition.z < 1400f ? "Jangan South Gate"
                                : SelfPosition.z > 1750f ? "Jangan North Gate"
                                : SelfPosition.x < 9480f ? "Jangan West Gate"
                                : "Jangan East Gate";
                            OnZoneBannerRequested?.Invoke(inWalls ? "JANGAN" : "JANGAN FIELD", gateName);
                        }
                    }
                }
            }
        }

        private void StepJoystickMovement(float dt)
        {
            Vector2 joy = _controls.MoveVector;
            bool steering = _controls.IsJoystickActive && joy.magnitude >= 0.08f;

            if (_stallMoveToastCooldown > 0f) _stallMoveToastCooldown -= dt;
            if (steering && !SelfDead)
            {
                if (TracingEntityId != 0) StopTracing();
                if (OwnStall != null)
                {
                    if (_stallMoveToastCooldown <= 0f)
                    {
                        _stallMoveToastCooldown = 2.0f;
                        OnStatusMessage?.Invoke("Close your stall to move");
                    }
                    return;
                }
                if (IsSitting)
                {
                    IsSitting = false;
                    if (_entities.TryGetValue(SelfEntityId, out var seSit))
                        PlayEntityAnim(seSit, new[] { "sit_stand", "run" }, false, true);
                }
                _idleFidgetTimer = 0f;
                _moveSendTimer -= dt;
                if (_moveSendTimer <= 0f)
                {
                    _moveSendTimer = MoveSendIntervalSec;

                    Quaternion camYaw = Quaternion.Euler(0f, _controls.Yaw, 0f);
                    Vector3 forward = camYaw * Vector3.forward;
                    Vector3 right = camYaw * Vector3.right;
                    Vector3 dir = (forward * joy.y + right * joy.x).normalized;

                    Vector3 targetPos = SelfPosition + dir * MoveLookAheadDist;
                    if (_janganLoader != null)
                        targetPos = _janganLoader.ResolveSolidCollision(SelfPosition, targetPos, 0.45f);
                    if (!_wasSteering || Vector3.Distance(targetPos, _lastSentMoveTarget) > 0.5f)
                    {
                        _lastSentMoveTarget = targetPos;
                        _ws.SendMoveClick(targetPos.x, targetPos.z);
                    }
                }
                _wasSteering = true;
            }
            else if (_wasSteering)
            {
                _wasSteering = false;
                _moveSendTimer = 0f;
                _ws.SendMoveStop();
                if (!AutoWalkActive && _entities.TryGetValue(SelfEntityId, out var selfEnt))
                {
                    selfEnt.IsMoving = false;
                    selfEnt.MoveTarget = selfEnt.Position;
                    if (selfEnt.CombatAnimLock <= 0f && Time.time >= selfEnt.SkillAnimLockUntil)
                        PlayEntityAnim(selfEnt, new[] { "idle", "stand01", "stand02" }, true, true);
                }
            }
        }

        private void HandleWorldTap(Vector2 screenPos)
        {
            if (!InWorld || _mainCam == null) return;

            Ray ray = _mainCam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 220f))
            {
                var tag = hit.collider.GetComponentInParent<EntityTag>();
                if (tag != null && tag.EntityId == SelfEntityId && OwnStall != null)
                {
                    OnStallReopenRequested?.Invoke();
                    return;
                }
                if (tag != null && tag.EntityId != 0 && tag.EntityId != SelfEntityId)
                {
                    if (tag.Kind == "stall" || (tag.Kind == "player" && StallBoards.ContainsKey(tag.EntityId)))
                    {
                        _ws?.SendStallEnter(tag.EntityId);
                        OnStatusMessage?.Invoke("Opening stall...");
                        return;
                    }
                    SelectTarget(tag.EntityId);
                    OnStatusMessage?.Invoke($"Target: {tag.EntityName}");
                    if (tag.Kind == "npc" && _entities.TryGetValue(tag.EntityId, out var npcEnt))
                    {
                        float dNpc = Vector3.Distance(SelfPosition, npcEnt.Position);
                        if (dNpc <= 14f)
                        {
                            _pendingOpenNpcId = 0;
                            RequestOpenNpc(npcEnt);
                        }
                        else
                        {
                            OnStatusMessage?.Invoke($"Walking to {npcEnt.Name}...");
                            StartAutoWalk(npcEnt.Position.x, npcEnt.Position.z, npcEnt.Name);
                            _pendingOpenNpcId = npcEnt.Id;
                        }
                    }
                    return;
                }

                // Ground, Jangan Terrain, OR WalkableSurface marble plaza/bridge/stairs (ignore vertical walls!)
                bool isWalkableHit = hit.collider.gameObject == _groundPlane
                                  || hit.collider.gameObject.name.StartsWith("Terrain_")
                                  || hit.collider.GetComponent<WalkableSurface>() != null;
                if (!SelfDead && isWalkableHit && hit.normal.y >= 0.55f)
                {
                    if (OwnStall != null)
                    {
                        OnStatusMessage?.Invoke("Close your stall to move");
                        return;
                    }
                    if (IsSitting) IsSitting = false;
                    _idleFidgetTimer = 0f;
                    CancelAutoWalk(true);
                    _vfx?.SpawnAuraRing(new Vector3(hit.point.x, hit.point.y + 0.08f, hit.point.z),
                        new Color(0.98f, 0.86f, 0.36f, 0.85f), 0.55f);
                    _ws.SendMoveClick(hit.point.x, hit.point.z);
                }
            }
        }

        private WorldEntity FindNearestMonster(float maxRange)
        {
            WorldEntity best = null;
            float bestDistSq = maxRange * maxRange;
            foreach (var kv in _entities)
            {
                var e = kv.Value;
                if (e.Kind != "monster" || e.Dead) continue;
                float dSq = (e.Position - SelfPosition).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = e;
                }
            }
            return best;
        }

        #endregion

        #region Visuals & Environment

        private async Task LoadEntityModelAsync(WorldEntity e)
        {
            if (e == null || _cache == null) return;
            if (!TryResolveEntityGlb(e, out string relPath, out float scale)) return;

            var proto = await GetOrLoadEntityPrototypeAsync(relPath);
            if (proto == null || e.Root == null)
            {
                // Only show fallback capsule if GLB genuinely failed to load
                if (e.PrimaryRenderer != null) e.PrimaryRenderer.enabled = true;
                if (e.FacingNose != null) e.FacingNose.SetActive(true);
                if (e.Id == SelfEntityId) SelfHeroReady = true;
                return;
            }

            // Entity may have been removed while downloading
            if (!_entities.TryGetValue(e.Id, out var current) || current != e) return;

            var model = Instantiate(proto, e.Root.transform, false);
            model.name = "GlbModel";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one * scale;
            model.SetActive(true);
            e.LoadedModel = model;

            // Keep collider active for tap-to-target raycasts, hide temporary capsule meshes
            if (e.PrimaryRenderer != null) e.PrimaryRenderer.enabled = false;
            if (e.FacingNose != null) e.FacingNose.SetActive(false);

            e.AnimComponent = model.GetComponentInChildren<Animation>();
            if (e.Dead)
                PlayEntityAnim(e, new[] { "die_loop", "die" }, false);
            else if (e.IsMoving)
                PlayEntityAnim(e, new[] { "run", "walk" }, true);
            else
                PlayEntityAnim(e, new[] { "idle", "stand01", "stand02" }, true);

            if (e.Id == SelfEntityId)
            {
                _selfVisualComposer = new CharacterVisualComposer(_cache, model);
                if (EquippedSlots != null)
                {
                    await _selfVisualComposer.ApplyEquipmentAsync(SelfGender, EquippedSlots, true);
                }
                SelfHeroReady = true;
            }
        }

        private static void PlayEntityAnim(WorldEntity e, string[] preferred, bool loop, bool forceRestart = false)
        {
            if (e == null || e.AnimComponent == null) return;
            Animation anim = e.AnimComponent;

            string chosen = null;
            for (int i = 0; i < preferred.Length; i++)
            {
                if (anim.GetClip(preferred[i]) != null)
                {
                    chosen = preferred[i];
                    break;
                }
            }
            if (chosen == null && loop)
            {
                foreach (AnimationState st in anim)
                {
                    chosen = st.name;
                    break;
                }
            }
            if (chosen == null) return;
            if (loop && !forceRestart && e.ActiveAnimState == chosen && anim.isPlaying) return;

            bool isSameClip = string.Equals(e.ActiveAnimState, chosen, StringComparison.Ordinal);
            var state = anim[chosen];
            if (state != null)
            {
                state.wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
                if (forceRestart && isSameClip) state.time = 0f;
            }
            e.ActiveAnimState = chosen;
            if (forceRestart && isSameClip)
                anim.Play(chosen);
            else
                anim.CrossFade(chosen, 0.08f);
        }

        private static bool TryResolveEntityGlb(WorldEntity e, out string relPath, out float scale)
        {
            relPath = null;
            scale = 0.15f;
            if (e == null) return false;

            if (e.Kind == "player")
            {
                string style = string.IsNullOrEmpty(e.ModelKey) ? "chinaman_warrior" : e.ModelKey.Trim();
                relPath = $"characters/{style}/base.glb";
                scale = 0.15f;
                return true;
            }

            string mk = e.ModelKey ?? string.Empty;
            if (string.IsNullOrEmpty(mk)) return false;

            if (ModelMap.TryGetValue(mk, out var mapped))
            {
                relPath = $"models/{mapped.file}.glb";
                scale = mapped.scale;
                return true;
            }

            if (e.Kind == "monster")
            {
                string stripped = mk.StartsWith("mob_", StringComparison.OrdinalIgnoreCase)
                    ? mk.Substring(4)
                    : mk;
                relPath = $"models/{stripped.ToLowerInvariant()}.glb";
                scale = 0.15f;
                return true;
            }

            if (e.Kind == "npc")
            {
                relPath = $"models/{mk}.glb";
                scale = 0.15f;
                return true;
            }

            if (e.Kind == "pet" || e.Kind == "growth_pet")
            {
                relPath = $"models/{mk}.glb";
                scale = 0.13f;
                return true;
            }

            return false;
        }

        private Task<GameObject> GetOrLoadEntityPrototypeAsync(string relPath)
        {
            if (_entityProtoCache.TryGetValue(relPath, out var cached) && cached != null)
                return Task.FromResult(cached);

            if (_entityProtoLoads.TryGetValue(relPath, out var existing))
                return existing;

            var task = LoadEntityPrototypeInternalAsync(relPath);
            _entityProtoLoads[relPath] = task;
            return task;
        }

        private async Task WaitForEntityDecodeSlotAsync()
        {
            while (true)
            {
                int f = Time.frameCount;
                if (f != _entityDecodeFrame)
                {
                    _entityDecodeFrame = f;
                    _entityDecodesThisFrame = 0;
                }
                if (_entityDecodesThisFrame < MaxEntityDecodesPerFrame)
                {
                    _entityDecodesThisFrame++;
                    return;
                }
                await Task.Yield();
            }
        }

        private async Task<GameObject> LoadEntityPrototypeInternalAsync(string relPath)
        {
            try
            {
                string localPath = await _cache.EnsureFileAsync(relPath);
                if (string.IsNullOrEmpty(localPath)) return null;

                await WaitForEntityDecodeSlotAsync();
                var gltf = new GltfImport(materialGenerator: AndroidSafeMaterialGenerator.Instance);
                string fileUri = new Uri(localPath).AbsoluteUri;
                bool ok = await gltf.Load(fileUri);
                if (!ok)
                {
                    Debug.LogWarning($"[WorldManager] glTFast failed loading entity {relPath}");
                    return null;
                }

                await WaitForEntityDecodeSlotAsync();
                var proto = new GameObject($"EntProto_{System.IO.Path.GetFileNameWithoutExtension(relPath)}");
                proto.transform.SetParent(_entityProtoRoot, false);
                bool instOk = await gltf.InstantiateMainSceneAsync(proto.transform);
                if (!instOk)
                {
                    Destroy(proto);
                    return null;
                }

                proto.SetActive(false);
                _entityProtoCache[relPath] = proto;
                return proto;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WorldManager] Entity GLB error ({relPath}): {ex.Message}");
                return null;
            }
            finally
            {
                _entityProtoLoads.Remove(relPath);
            }
        }

        private GameObject CreatePlaceholderVisual(WorldEntity e, out Renderer rend, out GameObject nose)
        {
            PrimitiveType shape = PrimitiveType.Capsule;
            Vector3 scale = Vector3.one;
            float yOffset = 1f;
            Color color = new Color(0.75f, 0.25f, 0.25f);

            if (e.Id == SelfEntityId)
            {
                shape = PrimitiveType.Capsule;
                scale = new Vector3(0.95f, 1.05f, 0.95f);
                yOffset = 1.05f;
                color = new Color(0.72f, 0.60f, 0.35f); // antique gold #b89858
            }
            else if (e.Kind == "player")
            {
                color = new Color(0.32f, 0.56f, 0.85f);
            }
            else if (e.Kind == "npc")
            {
                scale = new Vector3(1.55f, 1.35f, 1.55f); // generous tap collider on 3D NPCs
                yOffset = 1.35f;
                color = new Color(0.24f, 0.72f, 0.56f);
            }
            else if (e.Kind == "ground_item")
            {
                shape = PrimitiveType.Cube;
                scale = new Vector3(0.55f, 0.55f, 0.55f);
                yOffset = 0.28f;
                color = new Color(0.95f, 0.78f, 0.25f);
            }
            else if (e.Kind == "pet" || e.Kind == "growth_pet")
            {
                shape = PrimitiveType.Sphere;
                scale = new Vector3(0.75f, 0.75f, 0.75f);
                yOffset = 0.45f;
                color = new Color(0.45f, 0.82f, 0.90f);
            }
            else
            {
                // Monster
                if (e.Rarity == "unique")
                {
                    scale = new Vector3(1.8f, 1.8f, 1.8f);
                    yOffset = 1.8f;
                    color = new Color(0.70f, 0.16f, 0.85f);
                }
                else if (e.Rarity == "giant")
                {
                    scale = new Vector3(1.45f, 1.45f, 1.45f);
                    yOffset = 1.45f;
                    color = new Color(0.88f, 0.22f, 0.16f);
                }
                else if (e.Rarity == "champion")
                {
                    scale = new Vector3(1.22f, 1.22f, 1.22f);
                    yOffset = 1.22f;
                    color = new Color(0.92f, 0.48f, 0.18f);
                }
            }

            var root = new GameObject($"Entity_{e.Kind}_{e.Id}_{e.Name}");
            root.transform.SetParent(_entityContainer, false);

            var meshGo = GameObject.CreatePrimitive(shape);
            meshGo.name = "Placeholder";
            meshGo.transform.SetParent(root.transform, false);
            meshGo.transform.localPosition = new Vector3(0f, yOffset, 0f);
            meshGo.transform.localScale = scale;

            rend = meshGo.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material = CreateSafeMaterial(color);
                // Hide brown capsule flash while real cached GLB streams in (collider remains active for taps!)
                if (e.Kind != "ground_item" && _cache != null && _cache.HasAnyBasePackInstalled())
                    rend.enabled = false;
            }

            var tag = meshGo.AddComponent<EntityTag>();
            tag.EntityId = e.Id;
            tag.Kind = e.Kind;
            tag.EntityName = e.Name;

            // Facing nose cube for player / NPC orientation clarity
            nose = null;
            if (e.Kind == "player" || e.Kind == "npc")
            {
                nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
                nose.name = "Facing";
                nose.transform.SetParent(root.transform, false);
                nose.transform.localPosition = new Vector3(0f, yOffset + 0.3f, 0.48f);
                nose.transform.localScale = new Vector3(0.28f, 0.18f, 0.28f);
                var nr = nose.GetComponent<Renderer>();
                if (nr != null) nr.material = CreateSafeMaterial(new Color(0.95f, 0.92f, 0.80f));
                var nc = nose.GetComponent<Collider>();
                if (nc != null) Destroy(nc);
                if (_cache != null && _cache.HasAnyBasePackInstalled())
                    nose.SetActive(false);
            }

            if (e.Kind != "ground_item")
                AttachContactShadow(root.transform, e);

            return root;
        }

        private Material _contactShadowMat;
        private Mesh _contactShadowQuad;

        private void AttachContactShadow(Transform parent, WorldEntity e)
        {
            if (parent == null || e == null) return;
            if (_contactShadowQuad == null)
            {
                _contactShadowQuad = new Mesh { name = "ContactShadowQuad" };
                _contactShadowQuad.vertices = new[]
                {
                    new Vector3(-0.5f, 0f, -0.5f),
                    new Vector3(0.5f, 0f, -0.5f),
                    new Vector3(-0.5f, 0f, 0.5f),
                    new Vector3(0.5f, 0f, 0.5f)
                };
                _contactShadowQuad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                _contactShadowQuad.triangles = new[] { 0, 2, 1, 1, 2, 3 };
                _contactShadowQuad.RecalculateBounds();
            }
            if (_contactShadowMat == null)
            {
                Shader sh = Shader.Find("Mobile/Particles/Alpha Blended") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Texture");
                _contactShadowMat = new Material(sh);
                Color sc = new Color(0.04f, 0.03f, 0.02f, 0.52f);
                if (_contactShadowMat.HasProperty("_TintColor")) _contactShadowMat.SetColor("_TintColor", sc);
                if (_contactShadowMat.HasProperty("_Color")) _contactShadowMat.color = sc;
                if (_vfx != null) _ = BindContactShadowTextureAsync();
            }

            var shGo = new GameObject("ContactShadow");
            shGo.transform.SetParent(parent, false);
            shGo.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            float sz = e.Rarity == "unique" ? 2.4f : e.Rarity == "giant" ? 1.8f : (e.Kind == "mount" ? 2.0f : (e.Kind == "pet" || e.Kind == "gpet" ? 0.9f : 1.35f));
            shGo.transform.localScale = new Vector3(sz, 1f, sz);
            var mf = shGo.AddComponent<MeshFilter>();
            mf.sharedMesh = _contactShadowQuad;
            var mr = shGo.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sharedMaterial = _contactShadowMat;
        }

        private async Task BindContactShadowTextureAsync()
        {
            if (_vfx == null || _contactShadowMat == null) return;
            var tex = await _vfx.LoadTextureAsync("fx/v40_contact_shadow.png");
            if (tex != null && _contactShadowMat != null)
            {
                _contactShadowMat.mainTexture = tex;
                Color whiteTint = new Color(1f, 1f, 1f, 0.86f);
                if (_contactShadowMat.HasProperty("_TintColor")) _contactShadowMat.SetColor("_TintColor", whiteTint);
                if (_contactShadowMat.HasProperty("_Color")) _contactShadowMat.color = whiteTint;
            }
        }

        private Material CreateSafeMaterial(Color color)
        {
            if (_cachedShader == null)
            {
                _cachedShader = Shader.Find("Unlit/Color")
                    ?? Shader.Find("Mobile/Diffuse");
            }
            var mat = new Material(_cachedShader);
            if (mat.HasProperty("_Color"))
                mat.color = color;
            return mat;
        }

        private void EnsureContainers()
        {
            // Explicit type references so IL2CPP linker preserves colliders used by CreatePrimitive & terrain
            _ = typeof(CapsuleCollider);
            _ = typeof(MeshCollider);
            if (_bgmSource == null)
            {
                _bgmSource = gameObject.AddComponent<AudioSource>();
                _bgmSource.playOnAwake = false;
                _bgmSource.spatialBlend = 0f;
            }
            if (_entityContainer == null)
            {
                var go = new GameObject("[Entities]");
                go.transform.SetParent(transform, false);
                _entityContainer = go.transform;
            }
            if (_zoneGeoContainer == null)
            {
                var go = new GameObject("[ZoneGeometry]");
                go.transform.SetParent(transform, false);
                _zoneGeoContainer = go.transform;
            }
            if (_entityProtoRoot == null)
            {
                var go = new GameObject("[EntityPrototypes]");
                go.transform.SetParent(transform, false);
                go.SetActive(false);
                _entityProtoRoot = go.transform;
            }
        }

        private void EnsureLightingAndCamera()
        {
            _mainCam = Camera.main;
            if (_mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                _mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            // Crisp daytime Silkroad sky (#5E7EA3), balanced sunlight, ambient & atmospheric horizon fog
            _mainCam.clearFlags = CameraClearFlags.SolidColor;
            _mainCam.backgroundColor = new Color(0.369f, 0.494f, 0.639f, 1f);
            _mainCam.fieldOfView = 48f; // Classic Silkroad PC Camera FOV (preserves SphereCast 0.35f & minDistance 2.2f)
            _mainCam.nearClipPlane = 0.2f;
            _mainCam.farClipPlane = 600f;
            _mainCam.transform.position = new Vector3(0f, 10f, -16f);
            _mainCam.transform.LookAt(Vector3.zero);

            // Primary warm sunlight
            _sunLight = FindObjectOfType<Light>();
            if (_sunLight == null)
            {
                var lightGo = new GameObject("Directional Light");
                _sunLight = lightGo.AddComponent<Light>();
                _sunLight.type = LightType.Directional;
            }
            _sunLight.transform.rotation = Quaternion.Euler(46f, -38f, 0f);

            // Second opposite-azimuth soft fill directional light so back sides are never pitch black
            var fillGoFound = GameObject.Find("FillLight");
            if (fillGoFound == null)
            {
                fillGoFound = new GameObject("FillLight");
                _fillLight = fillGoFound.AddComponent<Light>();
                _fillLight.type = LightType.Directional;
                _fillLight.color = new Color(0.84f, 0.90f, 1.00f);
                _fillLight.intensity = 0.50f;
                _fillLight.shadows = LightShadows.None;
                fillGoFound.transform.rotation = Quaternion.Euler(25f, -135f, 0f);
            }
            else _fillLight = fillGoFound.GetComponent<Light>();

            bool high = GraphicsQuality == 2;
            if (_sunLight != null)
            {
                _sunLight.shadows = high ? LightShadows.Soft : LightShadows.None;
                _sunLight.shadowStrength = high ? 0.48f : 0f;
            }
            ApplyZoneLighting("jangan_province");
        }

        private void ApplyZoneLighting(string zoneId)
        {
            bool isDw = !string.IsNullOrEmpty(zoneId) && zoneId.IndexOf("donwhang", StringComparison.OrdinalIgnoreCase) >= 0;
            if (_sunLight != null)
            {
                _sunLight.color = isDw ? new Color(1.00f, 0.878f, 0.659f) : new Color(1.00f, 0.941f, 0.816f); // #FFE0A8 DW / #FFF0D0 JG
                _sunLight.intensity = isDw ? 0.88f : 1.05f;
            }
            if (_fillLight != null) _fillLight.intensity = isDw ? 0.40f : 0.52f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            if (isDw)
            {
                RenderSettings.ambientSkyColor = new Color(0.541f, 0.588f, 0.659f);     // #8A96A8
                RenderSettings.ambientEquatorColor = new Color(0.690f, 0.580f, 0.408f); // #B09468
                RenderSettings.ambientGroundColor = new Color(0.431f, 0.337f, 0.220f);  // #6E5638
                RenderSettings.fogColor = new Color(0.847f, 0.780f, 0.659f);            // #D8C7A8 matched to DW horizon
            }
            else
            {
                RenderSettings.ambientSkyColor = new Color(0.72f, 0.78f, 0.88f);
                RenderSettings.ambientEquatorColor = new Color(0.68f, 0.66f, 0.60f);
                RenderSettings.ambientGroundColor = new Color(0.50f, 0.46f, 0.39f);
                RenderSettings.fogColor = new Color(0.722f, 0.788f, 0.847f);            // #B8C9D8 matched to JG azure horizon
            }
            float drawDist = GraphicsQuality == 0 ? 65f : GraphicsQuality == 1 ? 105f : 150f;
            SyncFogToCull(drawDist);
            _vfx?.EnsureSilkroadSkyDome(_mainCam);
        }

        private void EnsureAudioAndVfx()
        {
            if (_sfx == null)
            {
                var sfxGo = new GameObject("[SfxManager]");
                sfxGo.transform.SetParent(transform, false);
                _sfx = sfxGo.AddComponent<SfxManager>();
                _sfx.Initialize(_cache, () => SfxEnabled);
                _sfx.PrewarmCoreSfx();
            }
            if (_vfx == null)
            {
                var vfxGo = new GameObject("[VfxManager]");
                vfxGo.transform.SetParent(transform, false);
                _vfx = vfxGo.AddComponent<VfxManager>();
                _vfx.Initialize(_cache);
                _vfx.HideOtherPlayersVfx = HideOtherPlayersVfx;
                _vfx.EnsureSilkroadSkyDome(_mainCam);
            }
        }

        private void TriggerWeaponTrail(float duration)
        {
            _trailTimer = Mathf.Max(_trailTimer, duration);
            _selfVisualComposer?.SetWeaponTrailEmitting(true);
        }

        private string GetEquippedWeaponClass()
        {
            string id = EquippedSlots?.weapon?.itemId ?? string.Empty;
            string low = id.ToLowerInvariant();
            if (low.Contains("spear") || low.Contains("tblade") || low.Contains("glaive") || low.Contains("glavie")) return "spear";
            if (low.Contains("bow") || low.Contains("cbow")) return "bow";
            if (low.Contains("staff") || low.Contains("rod") || low.Contains("wand")) return "staff";
            if (string.IsNullOrEmpty(low)) return "unarmed";
            return "sword";
        }

        private void PlaySelfAttackCombo(WorldEntity selfEnt)
        {
            if (Time.time < selfEnt.SkillAnimLockUntil) return;
            string wc = GetEquippedWeaponClass();
            int idx = (_attackComboIndex % 4) + 1;
            _attackComboIndex++;
            _sfx?.PlayWeaponSwing(wc);

            string[] anims;
            if (wc == "spear")
                anims = new[] { $"attack0{idx}_spear", "attack01_spear", "attack01" };
            else if (wc == "bow")
                anims = new[] { "attack01_bow", "attack01" };
            else if (wc == "unarmed")
                anims = new[] { $"attack0{idx}_unarmed", "attack01_unarmed" };
            else
                anims = new[] { $"attack0{idx}", "attack01" };
            selfEnt.CombatAnimLock = 0.62f;
            PlayEntityAnim(selfEnt, anims, false, true);
        }

        private void PlaySkillAnimation(WorldEntity ent, string skillOrGroup)
        {
            if (_vfx != null && _vfx.TryGetSkillAnimProfile(skillOrGroup, out string clip1, out string clip2, out float lockSec))
            {
                float lockDur = Mathf.Clamp(lockSec, 0.55f, 1.15f);
                ent.CombatAnimLock = lockDur;
                ent.SkillAnimLockUntil = Time.time + lockDur;
                PlayEntityAnim(ent, new[] { clip1, clip2, "attack03", "attack02", "cut", "ready" }, false, true);
                return;
            }
            string s = (skillOrGroup ?? string.Empty).ToLowerInvariant();
            float fbDur = 0.78f;
            ent.CombatAnimLock = fbDur;
            ent.SkillAnimLockUntil = Time.time + fbDur;
            if (s.Contains("spear") || s.Contains("heuksal"))
                PlayEntityAnim(ent, new[] { "attack02_spear", "attack03_spear", "attack01_spear", "attack01" }, false, true);
            else if (s.Contains("bow") || s.Contains("pacheon"))
                PlayEntityAnim(ent, new[] { "attack01_bow", "ready_bow", "attack01" }, false, true);
            else if (s.Contains("shield") || s.Contains("wall") || s.Contains("bingbyeok"))
                PlayEntityAnim(ent, new[] { "block", "ready", "idle" }, false, true);
            else if (s.Contains("buff") || s.Contains("heal") || s.Contains("ganggi") || s.Contains("gongup"))
                PlayEntityAnim(ent, new[] { "sit_stand", "wakeup", "ready" }, false, true);
            else if (s.Contains("chain") || s.Contains("heaven"))
                PlayEntityAnim(ent, new[] { "skill_chain", "attack03", "skill_smash", "attack02" }, false, true);
            else
                PlayEntityAnim(ent, new[] { "skill_smash", "attack03", "attack04", "cut" }, false, true);
        }

        public void ToggleSit()
        {
            if (SelfDead || !_entities.TryGetValue(SelfEntityId, out var selfEnt)) return;
            if (OwnStall != null) { OnStatusMessage?.Invoke("Close your stall to stand up"); return; }
            if (IsSitting)
            {
                IsSitting = false;
                selfEnt.CombatAnimLock = 0.65f;
                PlayEntityAnim(selfEnt, new[] { "sit_stand", "idle" }, false, true);
                OnStatusMessage?.Invoke("Standing up");
            }
            else
            {
                IsSitting = true;
                CancelAutoWalk(true);
                _ws?.SendMoveStop();
                selfEnt.IsMoving = false;
                selfEnt.CombatAnimLock = 0.65f;
                PlayEntityAnim(selfEnt, new[] { "sit", "sit_breath" }, false, true);
                OnStatusMessage?.Invoke("Sitting down to rest (HP/MP regen)");
            }
        }

        public void PlayEmote(string key)
        {
            if (SelfDead || !_entities.TryGetValue(SelfEntityId, out var selfEnt)) return;
            if (OwnStall != null) { OnStatusMessage?.Invoke("Close your stall first"); return; }
            string k = (key ?? string.Empty).ToLowerInvariant();
            if (k == "sad")
            {
                IsSitting = true;
                selfEnt.CombatAnimLock = 0.7f;
                PlayEntityAnim(selfEnt, new[] { "sit", "sit_breath" }, false, true);
            }
            else if (k == "angry")
            {
                selfEnt.CombatAnimLock = 0.8f;
                PlayEntityAnim(selfEnt, new[] { "hit_hard", "attack01_unarmed", "ready" }, false, true);
            }
            else if (k == "rush")
            {
                selfEnt.CombatAnimLock = 0.8f;
                PlayEntityAnim(selfEnt, new[] { "skill_smash", "ready", "attack01" }, false, true);
            }
            else
            {
                selfEnt.CombatAnimLock = 1.2f;
                PlayEntityAnim(selfEnt, new[] { "idle_alt", "ready", "idle" }, false, true);
            }
            OnStatusMessage?.Invoke($"Emote: {char.ToUpperInvariant(k[0])}{k.Substring(1)}");
        }

        private void SyncEntityStallVisual(WorldEntity e, bool hasStall)
        {
            if (e == null || e.Root == null) return;
            if (!hasStall)
            {
                if (e.StallPropGo != null) { Destroy(e.StallPropGo); e.StallPropGo = null; }
                return;
            }
            if (e.StallPropGo != null) return;

            var prop = new GameObject($"StallProp_{e.Id}");
            prop.transform.SetParent(e.Root.transform, false);
            prop.transform.localPosition = Vector3.zero;
            var tag = prop.AddComponent<EntityTag>();
            tag.EntityId = e.Id;
            tag.Kind = "stall";
            tag.EntityName = StallBoards.TryGetValue(e.Id, out var sb) && !string.IsNullOrEmpty(sb.title) ? sb.title : "Player Stall";

            // Generous clickable trigger collider covering whole stall for effortless mobile tapping
            var bc = prop.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 1.15f, 0.75f);
            bc.size = new Vector3(2.8f, 2.5f, 2.4f);

            e.StallPropGo = prop;
            _ = LoadRealStallGlbAsync(prop);
        }

        private async Task LoadRealStallGlbAsync(GameObject propHost)
        {
            if (propHost == null || _cache == null) return;
            try
            {
                string local = await _cache.EnsureFileAsync("models/stall_real.glb");
                if (propHost == null || string.IsNullOrEmpty(local)) return;
                var gltf = new GltfImport(materialGenerator: AndroidSafeMaterialGenerator.Instance);
                if (!await gltf.Load(new Uri(local).AbsoluteUri)) return;
                if (propHost == null) return;

                var holder = new GameObject("StallRealMesh");
                holder.transform.SetParent(propHost.transform, false);
                // Center real Data.pk2 euro_streetstall01.glb cleanly framing the seated vendor!
                holder.transform.localPosition = new Vector3(1.10f, 0f, 0.95f);
                holder.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                holder.transform.localScale = Vector3.one * 0.21f;
                if (await gltf.InstantiateMainSceneAsync(holder.transform))
                {
                    var rends = holder.GetComponentsInChildren<Renderer>(true);
                    for (int i = 0; i < rends.Length; i++)
                    {
                        rends[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        rends[i].receiveShadows = false;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WorldManager] stall_real.glb load failed: {ex.Message}");
            }
        }

        public void NotifyLevelUp(int newLevel)
        {
            if (newLevel > _lastKnownLevel && _lastKnownLevel > 0)
            {
                _sfx?.PlayLevelUp();
                if (_entities.TryGetValue(SelfEntityId, out var selfEnt))
                    _vfx?.SpawnLevelUpAura(selfEnt.Position);
            }
            _lastKnownLevel = newLevel;
        }

        private void EnsureFallbackGround()
        {
            if (_groundPlane != null) return;
            _groundPlane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            _groundPlane.name = "FallbackGround";
            _groundPlane.transform.SetParent(transform, false);
            _groundPlane.transform.position = Vector3.zero;
            _groundPlane.transform.localScale = new Vector3(60f, 1f, 60f);

            var r = _groundPlane.GetComponent<Renderer>();
            if (r != null)
            {
                var mat = CreateSafeMaterial(new Color(0.14f, 0.17f, 0.22f));
                r.material = mat;
            }
        }

        private void PositionGroundUnder(Vector3 pos)
        {
            if (_groundPlane == null) return;
            // Snap plane in 20m increments to avoid sliding shimmer while always keeping ground underfoot
            float gx = Mathf.Round(pos.x / 20f) * 20f;
            float gz = Mathf.Round(pos.z / 20f) * 20f;
            _groundPlane.transform.position = new Vector3(gx, pos.y - 0.05f, gz);
        }

        private void EnsureTargetRing()
        {
            if (_targetRing != null) return;
            _targetRing = new GameObject("TargetRing");
            _targetRing.transform.SetParent(transform, false);

            var mf = _targetRing.AddComponent<MeshFilter>();
            var quad = new Mesh { name = "TargetRingQuad" };
            quad.vertices = new[]
            {
                new Vector3(-1.35f, 0f, -1.35f),
                new Vector3( 1.35f, 0f, -1.35f),
                new Vector3(-1.35f, 0f,  1.35f),
                new Vector3( 1.35f, 0f,  1.35f),
            };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            quad.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            quad.RecalculateBounds();
            mf.sharedMesh = quad;

            var mr = _targetRing.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            if (_vfx != null)
            {
                _targetRingMat = _vfx.GetParticleMaterial("fx/particles_v23/target_ring_soft.png", true, new Color(1f, 0.28f, 0.18f, 0.92f));
            }
            else
            {
                _targetRingMat = CreateSafeMaterial(new Color(0.95f, 0.24f, 0.18f, 0.85f));
            }
            mr.sharedMaterial = _targetRingMat;

            _targetRing.SetActive(false);
        }

        private static Mesh BuildFlatRingMesh(int segments, float innerRadius, float outerRadius)
        {
            var mesh = new Mesh { name = "TargetRingMesh" };
            var verts = new Vector3[segments * 2];
            var tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * innerRadius, 0f, s * innerRadius);
                verts[i * 2 + 1] = new Vector3(c * outerRadius, 0f, s * outerRadius);

                int next = (i + 1) % segments;
                int v0 = i * 2;
                int v1 = v0 + 1;
                int v2 = next * 2;
                int v3 = v2 + 1;
                int t = i * 6;
                // Upward (+Y) winding in Unity left-handed coords
                tris[t] = v0;
                tris[t + 1] = v3;
                tris[t + 2] = v1;
                tris[t + 3] = v0;
                tris[t + 4] = v2;
                tris[t + 5] = v3;
            }
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void UpdateTargetRing()
        {
            if (_targetRing == null) return;
            var target = SelectedTarget;
            if (target == null || target.Dead)
            {
                if (_targetRing.activeSelf) _targetRing.SetActive(false);
                return;
            }

            if (!_targetRing.activeSelf) _targetRing.SetActive(true);
            // Auto-clear NPC target when player walks > 18m away (hides TALK/OPEN + target bar)
            if (target.Kind == "npc" && Vector3.Distance(SelfPosition, target.Position) > 18f)
            {
                SelectedTargetId = 0;
                _targetRing.SetActive(false);
                OnWorldStateChanged?.Invoke();
                return;
            }
            float scale = target.Rarity == "unique" ? 1.85f : target.Rarity == "giant" ? 1.45f : 1.0f;
            float pulse = 1f + Mathf.Sin(Time.time * 3.8f) * 0.045f;
            _targetRing.transform.position = new Vector3(target.Position.x, target.Position.y + 0.09f, target.Position.z);
            _targetRing.transform.localScale = new Vector3(scale * pulse, 1f, scale * pulse);
            _targetRing.transform.Rotate(0f, 38f * Time.deltaTime, 0f, Space.Self);
            if (_targetRingMat != null)
            {
                Color c = target.Kind == "npc"
                    ? new Color(0.32f, 0.96f, 0.58f, 0.88f)
                    : target.Kind == "player"
                        ? new Color(0.38f, 0.78f, 1f, 0.88f)
                        : new Color(1f, 0.30f, 0.18f, 0.92f);
                if (_targetRingMat.HasProperty("_TintColor")) _targetRingMat.SetColor("_TintColor", c);
                if (_targetRingMat.HasProperty("_Color")) _targetRingMat.color = c;
            }
        }

        private void UpdateCamera()
        {
            if (_mainCam == null) return;
            if (!InWorld && LobbyStage != LobbyStageMode.Off)
            {
                float dt = Time.unscaledDeltaTime;
                if (LobbyStage == LobbyStageMode.LoginOrbit)
                {
                    ComputeLoginOrbitCamera(out Vector3 camPos, out Vector3 pivot);
                    _mainCam.transform.position = Vector3.Lerp(_mainCam.transform.position, camPos, Mathf.Clamp01(dt * 2.5f));
                    _mainCam.transform.LookAt(pivot);
                    return;
                }
                if (LobbyStage == LobbyStageMode.CharHero || LobbyStage == LobbyStageMode.CreateHero)
                {
                    float gy = ResolveGroundY(LobbyPlazaAnchor.x, LobbyPlazaAnchor.z, LobbyPlazaAnchor.y);
                    Vector3 heroBase = new Vector3(LobbyPlazaAnchor.x, gy, LobbyPlazaAnchor.z);
                    if (_lobbyHeroRoot != null)
                        _lobbyHeroRoot.transform.position = Vector3.Lerp(_lobbyHeroRoot.transform.position, heroBase, Mathf.Clamp01(dt * 12f));
                    bool shiftRight = LobbyStage == LobbyStageMode.CreateHero;
                    Vector3 pivot = heroBase + new Vector3(shiftRight ? 1.15f : 0f, 2.35f, 1.5f);
                    Vector3 camPos = heroBase + new Vector3(shiftRight ? 1.15f : 0f, 1.55f, -6.4f);
                    _mainCam.transform.position = Vector3.Lerp(_mainCam.transform.position, camPos, Mathf.Clamp01(dt * 5f));
                    _mainCam.transform.LookAt(pivot);
                    return;
                }
            }
            Vector3 wPivot = InWorld ? SelfPosition + Vector3.up * 1.6f : Vector3.up * 1.5f;
            Quaternion rot = Quaternion.Euler(_controls.Pitch, _controls.Yaw, 0f);
            Vector3 desired = wPivot + rot * new Vector3(0f, 0f, -_controls.Distance);
            if (InWorld)
            {
                // SphereCast camera collision so walls, trees, gates & stairs NEVER clip the camera
                Vector3 dir = desired - wPivot;
                float dist = dir.magnitude;
                if (dist > 0.5f)
                {
                    int hits = Physics.SphereCastNonAlloc(wPivot, 0.35f, dir / dist, _camHits, dist);
                    float bestDist = dist;
                    for (int i = 0; i < hits; i++)
                    {
                        var h = _camHits[i];
                        if (h.collider == null || h.distance < 0.25f) continue;
                        if (h.collider.GetComponentInParent<EntityTag>() != null) continue;
                        if (h.distance < bestDist) bestDist = h.distance;
                    }
                    if (bestDist < dist)
                        desired = wPivot + (dir / dist) * Mathf.Max(2.2f, bestDist - 0.35f);
                }
                float groundAtCam = ResolveGroundY(desired.x, desired.z, SelfPosition.y);
                desired.y = Mathf.Max(desired.y, groundAtCam + 1.35f);
            }
            _mainCam.transform.position = Vector3.Lerp(_mainCam.transform.position, desired, InWorld ? 14f * Time.deltaTime : 4f * Time.deltaTime);
            _mainCam.transform.LookAt(wPivot);
        }

        #endregion
    }
}
