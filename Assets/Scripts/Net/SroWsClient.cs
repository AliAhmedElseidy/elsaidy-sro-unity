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
    public class InvItemDto
    {
        public string itemId;
        public int qty;
        public int plus;
        public int dur;
        public int maxDur;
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
    }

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
        public int q;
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
        private const float PingIntervalSeconds = 15f;

        private WebSocket _ws;
        private string _pendingTicket;
        private string _resumeToken;
        private int _seq;
        private float _pingTimer;
        private bool _intentionalClose;

        public bool IsConnected => _ws != null && _ws.State == WebSocketState.Open;
        public bool IsAuthenticated { get; private set; }
        public string LastResumeToken => _resumeToken;
        public string StateLabel { get; private set; } = "Disconnected";

        public event Action OnConnected;
        public event Action<string> OnDisconnected;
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

        private void Update()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            _ws?.DispatchMessageQueue();
#endif
            if (IsConnected && IsAuthenticated)
            {
                _pingTimer += Time.unscaledDeltaTime;
                if (_pingTimer >= PingIntervalSeconds)
                {
                    _pingTimer = 0f;
                    long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    SendFrame(ProtocolConfig.MsgPing, new PingPayload { t = nowMs });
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
            _pingTimer = 0f;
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
                string json = Encoding.UTF8.GetString(bytes);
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

        public int SendBuffCancel(string groupId) =>
            SendFrame("buff.cancel", new GroupIdPayload { groupId = groupId });

        public int SendExchOpen() => SendEnvelope("exch.open", "{}");
        public int SendExchClose() => SendEnvelope("exch.close", "{}");

        public int SendStatsAllocate(int addStr, int addInt)
        {
            int s = Mathf.Clamp(addStr, 0, 1000);
            int i = Mathf.Clamp(addInt, 0, 1000);
            return SendEnvelope("stats.allocate", $"{{\"str\":{s},\"int\":{i}}}");
        }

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
                    break;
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
                    if (dto != null) OnInvUpdate?.Invoke(dto);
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
