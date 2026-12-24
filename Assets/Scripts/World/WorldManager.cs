using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Elsaidy.Sro.Controls;
using Elsaidy.Sro.Core;
using Elsaidy.Sro.Net;
using GLTFast;
using UnityEngine;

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
        public string Rarity;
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
    }

    /// <summary>
    /// Manages entities, safe colored placeholder meshes, fallback ground/camera/light,
    /// joystick steering, tap targeting, and async glTFast hooks for Jangan .glb assets.
    /// </summary>
    public class WorldManager : MonoBehaviour
    {
        private SroWsClient _ws;
        private TouchControls _controls;

        private readonly Dictionary<int, WorldEntity> _entities = new Dictionary<int, WorldEntity>();
        private Transform _entityContainer;
        private Transform _zoneGeoContainer;
        private GameObject _groundPlane;
        private GameObject _targetRing;
        private Camera _mainCam;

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
        public string SelfName { get; private set; } = string.Empty;
        public int SelfLevel { get; private set; }
        public int SelfHp { get; private set; }
        public int SelfMaxHp { get; private set; } = 1;
        public int SelfMp { get; private set; }
        public int SelfMaxMp { get; private set; } = 1;
        public bool SelfDead { get; private set; }
        public Vector3 SelfPosition { get; private set; }

        public int SelectedTargetId { get; private set; }
        public WorldEntity SelectedTarget =>
            SelectedTargetId != 0 && _entities.TryGetValue(SelectedTargetId, out var e) ? e : null;

        public event Action OnWorldStateChanged;
        public event Action<string> OnStatusMessage;

        private Shader _cachedShader;

        public void Initialize(SroWsClient ws, TouchControls controls)
        {
            _ws = ws;
            _controls = controls;

            EnsureContainers();
            EnsureLightingAndCamera();
            EnsureFallbackGround();
            EnsureTargetRing();

            _ws.OnZoneInit += HandleZoneInit;
            _ws.OnZoneTransfer += HandleZoneTransfer;
            _ws.OnStateDelta += HandleStateDelta;
            _ws.OnEntityMove += HandleEntityMove;
            _ws.OnEntityStop += HandleEntityStop;
            _ws.OnEntityHp += HandleEntityHp;
            _ws.OnCombatEvent += HandleCombatEvent;
            _ws.OnCombatDeath += HandleCombatDeath;
            _ws.OnServerError += HandleServerError;
            _ws.OnKick += HandleKick;
            _ws.OnDisconnected += HandleDisconnected;

            _controls.OnWorldTap += HandleWorldTap;
        }

        private void OnDestroy()
        {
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
                _ws.OnServerError -= HandleServerError;
                _ws.OnKick -= HandleKick;
                _ws.OnDisconnected -= HandleDisconnected;
            }
            if (_controls != null)
            {
                _controls.OnWorldTap -= HandleWorldTap;
            }
        }

        private void Update()
        {
            if (!InWorld) return;

            float dt = Time.deltaTime;
            StepEntityMovement(dt);
            StepJoystickMovement(dt);
            UpdateTargetRing();
        }

        private void LateUpdate()
        {
            UpdateCamera();
        }

        public void ClearWorld()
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

            OnWorldStateChanged?.Invoke();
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
            if (target == null || target.Dead || target.Kind != "monster")
            {
                target = FindNearestMonster(35f);
                if (target != null)
                    SelectTarget(target.Id);
            }

            if (target == null)
            {
                OnStatusMessage?.Invoke("No monster in range");
                return;
            }

            _ws.SendCombatAttack(target.Id);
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
                _ws?.SendTargetSet(entityId);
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
                var gltf = new GltfImport();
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
                SelfName = dto.self.name ?? "Player";
                SelfLevel = dto.self.level;
                SelfHp = dto.self.hp;
                SelfMaxHp = Mathf.Max(1, dto.self.derived != null && dto.self.derived.maxHp > 0 ? dto.self.derived.maxHp : Mathf.Max(1, dto.self.hp));
                SelfMp = dto.self.mp;
                SelfMaxMp = Mathf.Max(1, dto.self.derived != null && dto.self.derived.maxMp > 0 ? dto.self.derived.maxMp : Mathf.Max(1, dto.self.mp));
                SelfDead = dto.self.dead;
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

            InWorld = true;
            _controls.InputEnabled = true;

            // Tell server client finished loading zone geometry/entities
            _ws.SendZoneReady();
            OnStatusMessage?.Invoke($"Entered {ZoneName}");
            OnWorldStateChanged?.Invoke();

            // Phase 2 hook example (intentionally disabled until zone asset manifest wiring):
            // _ = LoadZoneGlbAsync($"{ProtocolConfig.AssetsBaseUrl}/models/<model>.glb", SelfPosition, Quaternion.identity, Vector3.one);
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
            e.Position = new Vector3(dto.fx, dto.fy, dto.fz);
            e.MoveTarget = new Vector3(dto.tx, dto.fy, dto.tz);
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
            e.Position = new Vector3(dto.x, dto.y, dto.z);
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
                            ? $"CRIT {dto.dmg}"
                            : dto.dmg.ToString();
                string dir = dto.src == SelfEntityId ? "Hit" : "Took";
                OnStatusMessage?.Invoke($"{dir}: {hitText}");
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
                if (e.Root != null)
                    e.Root.transform.localScale = new Vector3(e.Root.transform.localScale.x, 0.3f, e.Root.transform.localScale.z);
            }

            if (dto.id == SelfEntityId)
            {
                SelfDead = true;
                SelfHp = 0;
                OnStatusMessage?.Invoke("You died. Tap ATTACK to respawn.");
            }
            else if (dto.id == SelectedTargetId)
            {
                SelectedTargetId = 0;
            }
            OnWorldStateChanged?.Invoke();
        }

        private void HandleServerError(ErrDto dto)
        {
            OnStatusMessage?.Invoke($"Server: {dto.code}");
        }

        private void HandleKick(KickDto dto)
        {
            OnStatusMessage?.Invoke($"Kicked: {dto.reason}");
            ClearWorld();
        }

        private void HandleDisconnected(string reason)
        {
            OnStatusMessage?.Invoke($"Disconnected: {reason}");
            ClearWorld();
        }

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
            e.Rarity = dto.rarity ?? string.Empty;
            e.Level = dto.level;
            e.Hp = dto.hp;
            e.MaxHp = Mathf.Max(1, dto.maxHp > 0 ? dto.maxHp : Mathf.Max(1, dto.hp));
            e.Dead = dto.dead;
            e.Position = ProtocolConfig.GameToUnity(dto.x, dto.y, dto.z);
            e.RotY = dto.rotY;

            if (dto.moving != null && dto.moving.speed > 0.01f)
            {
                e.IsMoving = true;
                e.MoveTarget = new Vector3(dto.moving.tx, dto.y, dto.moving.tz);
                e.MoveSpeed = dto.moving.speed;
            }
            else
            {
                e.IsMoving = false;
            }

            if (e.Root == null)
            {
                e.Root = CreatePlaceholderVisual(e, out var rend);
                e.PrimaryRenderer = rend;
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

                if (e.IsMoving)
                {
                    Vector3 target = new Vector3(e.MoveTarget.x, e.Position.y, e.MoveTarget.z);
                    e.Position = Vector3.MoveTowards(e.Position, target, e.MoveSpeed * dt);
                    Vector3 delta = target - e.Position;
                    delta.y = 0f;
                    if (delta.sqrMagnitude < 0.002f)
                    {
                        e.IsMoving = false;
                    }
                    else
                    {
                        e.RotY = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                    }
                }

                e.Root.transform.position = e.Position;
                e.Root.transform.rotation = Quaternion.Euler(0f, e.RotY, 0f);

                if (e.Id == SelfEntityId)
                {
                    SelfPosition = e.Position;
                    PositionGroundUnder(SelfPosition);
                }
            }
        }

        private void StepJoystickMovement(float dt)
        {
            Vector2 joy = _controls.MoveVector;
            bool steering = _controls.IsJoystickActive && joy.sqrMagnitude > 0.04f;

            if (steering && !SelfDead)
            {
                _moveSendTimer -= dt;
                if (_moveSendTimer <= 0f)
                {
                    _moveSendTimer = MoveSendIntervalSec;

                    Quaternion camYaw = Quaternion.Euler(0f, _controls.Yaw, 0f);
                    Vector3 forward = camYaw * Vector3.forward;
                    Vector3 right = camYaw * Vector3.right;
                    Vector3 dir = (forward * joy.y + right * joy.x).normalized;

                    Vector3 targetPos = SelfPosition + dir * MoveLookAheadDist;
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
            }
        }

        private void HandleWorldTap(Vector2 screenPos)
        {
            if (!InWorld || _mainCam == null) return;

            Ray ray = _mainCam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f))
            {
                var tag = hit.collider.GetComponentInParent<EntityTag>();
                if (tag != null && tag.EntityId != 0 && tag.EntityId != SelfEntityId)
                {
                    SelectTarget(tag.EntityId);
                    OnStatusMessage?.Invoke($"Target: {tag.EntityName}");
                    return;
                }

                // Ground tap -> click-to-move
                if (!SelfDead && hit.collider.gameObject == _groundPlane)
                {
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

        private GameObject CreatePlaceholderVisual(WorldEntity e, out Renderer rend)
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
            }

            var tag = meshGo.AddComponent<EntityTag>();
            tag.EntityId = e.Id;
            tag.Kind = e.Kind;
            tag.EntityName = e.Name;

            // Facing nose cube for player / NPC orientation clarity
            if (e.Kind == "player" || e.Kind == "npc")
            {
                var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
                nose.name = "Facing";
                nose.transform.SetParent(root.transform, false);
                nose.transform.localPosition = new Vector3(0f, yOffset + 0.3f, 0.48f);
                nose.transform.localScale = new Vector3(0.28f, 0.18f, 0.28f);
                var nr = nose.GetComponent<Renderer>();
                if (nr != null) nr.material = CreateSafeMaterial(new Color(0.95f, 0.92f, 0.80f));
                var nc = nose.GetComponent<Collider>();
                if (nc != null) Destroy(nc);
            }

            return root;
        }

        private Material CreateSafeMaterial(Color color)
        {
            if (_cachedShader == null)
            {
                _cachedShader = Shader.Find("Standard")
                    ?? Shader.Find("Universal Render Pipeline/Lit")
                    ?? Shader.Find("Diffuse")
                    ?? Shader.Find("Sprites/Default");
            }
            var mat = new Material(_cachedShader);
            mat.color = color;
            return mat;
        }

        private void EnsureContainers()
        {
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
            _mainCam.clearFlags = CameraClearFlags.SolidColor;
            _mainCam.backgroundColor = new Color(0.08f, 0.10f, 0.14f);
            _mainCam.nearClipPlane = 0.2f;
            _mainCam.farClipPlane = 600f;
            _mainCam.transform.position = new Vector3(0f, 10f, -16f);
            _mainCam.transform.LookAt(Vector3.zero);

            if (FindObjectOfType<Light>() == null)
            {
                var lightGo = new GameObject("Directional Light");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(1f, 0.95f, 0.85f);
                light.intensity = 1.1f;
                lightGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            }

            RenderSettings.ambientLight = new Color(0.32f, 0.35f, 0.42f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.09f, 0.11f, 0.15f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 240f;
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
            _targetRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _targetRing.name = "TargetRing";
            _targetRing.transform.SetParent(transform, false);
            _targetRing.transform.localScale = new Vector3(2.2f, 0.04f, 2.2f);
            var col = _targetRing.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = _targetRing.GetComponent<Renderer>();
            if (r != null) r.material = CreateSafeMaterial(new Color(0.72f, 0.60f, 0.35f));
            _targetRing.SetActive(false);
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
            _targetRing.transform.position = new Vector3(target.Position.x, target.Position.y + 0.06f, target.Position.z);
        }

        private void UpdateCamera()
        {
            if (_mainCam == null) return;
            Vector3 pivot = InWorld ? SelfPosition + Vector3.up * 1.6f : Vector3.up * 1.5f;
            Quaternion rot = Quaternion.Euler(_controls.Pitch, _controls.Yaw, 0f);
            Vector3 desired = pivot + rot * new Vector3(0f, 0f, -_controls.Distance);
            _mainCam.transform.position = Vector3.Lerp(_mainCam.transform.position, desired, InWorld ? 14f * Time.deltaTime : 4f * Time.deltaTime);
            _mainCam.transform.LookAt(pivot);
        }

        #endregion
    }
}
