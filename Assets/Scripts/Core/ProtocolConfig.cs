using UnityEngine;

namespace Elsaidy.Sro.Core
{
    public struct VsroCoords
    {
        public int region;
        public int regionX;
        public int regionZ;
        public float localX;
        public float localZ;
    }

    /// <summary>
    /// Live server constants and vSRO &lt;-&gt; Unity coordinate conversions.
    /// Verified against /opt/sro-mobile/UNITY_PROTOCOL.md.
    /// </summary>
    public static class ProtocolConfig
    {
        public const string BaseUrl = "https://hag.elsaidy.org";
        public const string DefaultWsUrl = "wss://hag.elsaidy.org/ws";
        public const string AssetsBaseUrl = "https://hag.elsaidy.org/assets";
        public const string WorldId = "world1";
        public const int ProtoVersion = 10;

        // Coordinate conversion (from server/db.js)
        public const float Scale = 0.15f;
        public const float OffX = -38880f;
        public const float OffZ = -26496f;
        public const float RegionSize = 1920f;

        // REST endpoints
        public const string PathServerInfo = "/api/v1/public/server-info";
        public const string PathStatus = "/api/v1/public/status";
        public const string PathSecurityQuestions = "/api/v1/public/security-questions";
        public const string PathRegister = "/api/v1/auth/register";
        public const string PathLogin = "/api/v1/auth/login";
        public const string PathSession = "/api/v1/auth/session";
        public const string PathLogout = "/api/v1/auth/logout";
        public const string PathMe = "/api/v1/auth/me";
        public const string PathCharacters = "/api/v1/characters";

        public static string EnterCharacterPath(string charId) =>
            $"/api/v1/characters/{UnityEngine.Networking.UnityWebRequest.EscapeURL(charId)}/enter";

        // WebSocket message names (C2S)
        public const string MsgAuth = "auth";
        public const string MsgPing = "ping";
        public const string MsgMoveClick = "move.click";
        public const string MsgMoveStop = "move.stop";
        public const string MsgTargetSet = "target.set";
        public const string MsgTargetClear = "target.clear";
        public const string MsgCombatAttack = "combat.attack";
        public const string MsgCombatStop = "combat.stop";
        public const string MsgZoneReady = "zone.ready";
        public const string MsgRespawnRequest = "respawn.request";

        // WebSocket message names (S2C / SYS)
        public const string MsgHello = "hello";
        public const string MsgAuthOk = "auth.ok";
        public const string MsgPong = "pong";
        public const string MsgZoneInit = "zone.init";
        public const string MsgZoneTransfer = "zone.transfer";
        public const string MsgStateDelta = "state.delta";
        public const string MsgEntityMove = "entity.move";
        public const string MsgEntityStop = "entity.stop";
        public const string MsgEntityHp = "entity.hp";
        public const string MsgCombatEvent = "combat.event";
        public const string MsgCombatDeath = "combat.death";
        public const string MsgSysNotice = "sys.notice";
        public const string MsgError = "err";
        public const string MsgKick = "kick";

        // Close codes
        public const int CloseErrAuth = 4001;
        public const int CloseErrVersion = 4007;

        public static Vector2 VsroToGame(int regionX, int regionZ, float localX, float localZ)
        {
            float gameX = Scale * (regionX * RegionSize + localX) + OffX;
            float gameZ = Scale * (regionZ * RegionSize + localZ) + OffZ;
            return new Vector2(gameX, gameZ);
        }

        public static Vector2 VsroToGame(int region, float localX, float localZ)
        {
            int regionX = region & 0xFF;
            int regionZ = (region >> 8) & 0xFF;
            return VsroToGame(regionX, regionZ, localX, localZ);
        }

        public static VsroCoords GameToVsro(float gameX, float gameZ)
        {
            float worldX = (gameX - OffX) / Scale;
            float worldZ = (gameZ - OffZ) / Scale;
            int regionX = Mathf.FloorToInt(worldX / RegionSize);
            int regionZ = Mathf.FloorToInt(worldZ / RegionSize);
            float localX = worldX - regionX * RegionSize;
            float localZ = worldZ - regionZ * RegionSize;

            return new VsroCoords
            {
                region = ((regionZ & 0xFF) << 8) | (regionX & 0xFF),
                regionX = regionX,
                regionZ = regionZ,
                localX = localX,
                localZ = localZ
            };
        }

        public static Vector3 GameToUnity(float x, float y, float z) => new Vector3(x, y, z);
    }
}
