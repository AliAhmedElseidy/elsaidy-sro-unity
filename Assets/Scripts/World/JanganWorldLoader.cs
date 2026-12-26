using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using GLTFast;
using GLTFast.Logging;
using GLTFast.Materials;
using MaterialBase = GLTFast.Schema.MaterialBase;
using UnityEngine;

namespace Elsaidy.Sro.World
{
    /// <summary>
    /// Custom glTFast material generator that reads decoded baseColorTexture directly
    /// (works for PNG, JPEG, AND KTX2 via com.unity.cloud.ktx) and binds it to lightweight
    /// always-included Android Built-in RP shaders (Mobile/Diffuse, Unlit/Transparent Cutout, Unlit/Color).
    /// Zero dependency on glTF/PbrMetallicRoughness or Standard shaders.
    /// </summary>
    public class AndroidSafeMaterialGenerator : IMaterialGenerator
    {
        public static readonly AndroidSafeMaterialGenerator Instance = new AndroidSafeMaterialGenerator();

        private Shader _opaqueTextured;
        private Shader _cutoutTextured;
        private Shader _unlitColor;
        private Material _defaultMat;

        private void EnsureShaders()
        {
            if (_opaqueTextured == null)
                _opaqueTextured = Shader.Find("Mobile/Diffuse") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Unlit/Color");
            if (_cutoutTextured == null)
                // Run #46 Part 2: Lit cutout foliage reacts to directional sunlight & fog (1 custom shader, 9 total!)
                _cutoutTextured = Shader.Find("Elsaidy/SroTerrainDetail") ?? Shader.Find("Unlit/Transparent Cutout") ?? _opaqueTextured;
            if (_unlitColor == null)
                _unlitColor = Shader.Find("Unlit/Color") ?? _opaqueTextured;
        }

        public Material GetDefaultMaterial(bool pointsSupport = false)
        {
            EnsureShaders();
            if (_defaultMat == null)
            {
                _defaultMat = new Material(_unlitColor);
                if (_defaultMat.HasProperty("_Color"))
                    _defaultMat.color = new Color(0.75f, 0.72f, 0.65f, 1f);
            }
            return _defaultMat;
        }

        public UnityEngine.Material GenerateMaterial(MaterialBase gltfMaterial, IGltfReadable gltf, bool pointsSupport = false)
        {
            EnsureShaders();
            Texture tex = null;
            Color tint = Color.white;
            bool isMask = false;
            float cutoff = 0.5f;

            if (gltfMaterial != null)
            {
                if (gltfMaterial.PbrMetallicRoughness != null)
                {
                    tint = gltfMaterial.PbrMetallicRoughness.BaseColor;
                    var texInfo = gltfMaterial.PbrMetallicRoughness.BaseColorTexture;
                    if (texInfo != null && texInfo.index >= 0 && gltf != null)
                    {
                        tex = gltf.GetTexture(texInfo.index);
                    }
                }

                if (gltfMaterial.GetAlphaMode() == MaterialBase.AlphaMode.Mask)
                {
                    isMask = true;
                    cutoff = Mathf.Clamp01(gltfMaterial.alphaCutoff > 0.001f ? gltfMaterial.alphaCutoff : 0.35f);
                }
            }

            if (tex != null)
            {
                Shader sh = isMask ? _cutoutTextured : _opaqueTextured;
                var mat = new UnityEngine.Material(sh);
                mat.mainTexture = tex;
                if (isMask && mat.HasProperty("_Cutoff"))
                    mat.SetFloat("_Cutoff", cutoff);
                if (mat.HasProperty("_Color"))
                    mat.color = tint;
                return mat;
            }
            else
            {
                var mat = new UnityEngine.Material(_unlitColor);
                if (mat.HasProperty("_Color"))
                    mat.color = tint;
                return mat;
            }
        }

        public void SetLogger(ICodeLogger logger) { }
    }
    [Serializable]
    internal class StaticPlacementDto
    {
        public string modelKey;
        public float x;
        public float z;
        public float rotY;
        public float[] scale;
        public float yOffset;
    }

    [Serializable]
    internal class StaticPlacementListWrapper
    {
        public StaticPlacementDto[] items;
    }

    [Serializable]
    public class ObstacleBoxDto
    {
        public float x;
        public float z;
        public float hx;
        public float hz;
        public float c; // cos(rotY)
        public float s; // sin(rotY)
    }

    [Serializable]
    internal class ObstaclePackDto
    {
        public int version;
        public string zoneId;
        public int count;
        public ObstacleBoxDto[] boxes;
    }

    [Serializable]
    internal class ZonePaletteDto
    {
        public int version;
        public string zoneId;
        public string[] tiles;
    }

    /// <summary>
    /// Marker component on walkable static architectural MeshColliders (stairs, bridges, plazas, gates)
    /// so ResolveGroundY raycasts keep players standing solidly on elevated Jangan geometry.
    /// </summary>
    public class WalkableSurface : MonoBehaviour { }

    /// <summary>
    /// Streams real Jangan (jangan_province) 3D terrain and static buildings/props:
    /// - Parses exact MMHF v1 heights.bin (originX=5760, originZ=-864, cell=3, 1920x1344, int32/100f).
    /// - Parses exact splat/jangan_province.bin (1921x1345x2 bytes) with real ground/tiles/*.png palette.
    /// - Builds chunked terrain meshes with lightweight Mobile/Diffuse shader (never magenta).
    /// - Spatial-bucket streams nearby statics.json buildings/trees via glTFast from persistent cache.
    /// </summary>
    public class JanganWorldLoader : MonoBehaviour
    {
        // Exact MMHF magic: "MMHF" little-endian (0x46484D4D = 1179143501)
        private const uint HeightsMagic = 0x46484D4Du;
        private const int HeightsHeaderSize = 32;
        private const float HeightIntToWorld = 0.01f; // verified against spawns.json (~100 int32 per world Y unit)

        // Terrain chunk streaming (VRAM-safe: 1024x1024 ONLY on immediate 3x3 near chunks, 512x512 distant + tex.Apply(true, true)!)
        private const int ChunkCells = 32; // 32 * 3 = 96m per chunk
        private const int TerrainLoadRadiusChunks = 2;
        private const int TerrainUnloadRadiusChunks = 3;
        private const int ChunkTexSizeNear = 1024;
        private const int ChunkTexSizeFar = 512;
        private const float TileTexPixelsPerCell = 32f; // Continuous 128px tile every 4 cells (12m) — ZERO 3m cell seam!
        private bool _shadowsEnabled;
        private Transform _waterRoot;
        private Material _waterMat;
        private Texture2D _waterTex;
        private Texture2D _southGateLightmapTex; // Run #47: Map/97/168.t 512x512 DXT1 baked lightmap (region 168,97 ONLY)
        private const float SgLmX0 = 9504f, SgLmZ0 = 1440f, SgLmSize = 288f;
        private static readonly int PropLightmapTex = Shader.PropertyToID("_LightmapTex");
        private static readonly int PropLightmapRect = Shader.PropertyToID("_LightmapRect");
        private static readonly int PropUseLightmap = Shader.PropertyToID("_UseLightmap");
        private float _waterScrollU;
        private float _waterScrollV;
        private readonly HashSet<int> _majorBuildingIndices = new HashSet<int>();

        // Static prop streaming (Run #31: higher local-disk budgets eliminate Jangan pop-in!)
        private const float BucketSize = 64f;
        private float _staticLoadRadius = 110f;
        private float _staticUnloadRadius = 150f;
        private const int MaxConcurrentStaticLoads = 8;
        private const int MaxStaticOpsPerFrame = 8;
        private const int MaxPrototypeCache = 128;

        private struct PendingStaticSpawn
        {
            public int Index;
            public StaticPlacementDto Placement;
            public GameObject Proto;
        }

        private readonly Queue<PendingStaticSpawn> _pendingStaticSpawns = new Queue<PendingStaticSpawn>();
        private int _lastDecodeFrame = -1;
        private int _decodesThisFrame;

        // Exact 102-tile palette verified from client JS for jangan_province
        private static readonly string[] JanganPalette =
        {
            "c_grass_hmfld_01.png","c_dust_fld_01.png","wc_stone_don_04.png","c_stone_hmfld_01.png",
            "c_dust_fld_06.png","wc_stone_don_05.png","c_stone_hmfld_02.png","c_grass_hmfld_02.png",
            "c_grass_hmfld_03.png","c_grass_fld_03.png","c_stone_jinfild_01.png","c_dust_hmfld_02.png",
            "c_dust_swmp_08.png","c_grass_fld_08.png","c_grass_hmfld_05.png","c_dust_hmfld_01.png",
            "c_grass_hmfld_04.png","c_grass_fld_04.png","c_dust_swmp_06.png","c_dust_hmfld_03.png",
            "stormdesert_stone05.png","c_dust_fld_07.png","stormdesert_stone06.png","c_stone_jinfild_06.png",
            "c_dust_fld_02.png","c_dust_swmp_03.png","c_grass_fld_05.png","c_grass_fld_10.png",
            "c_stone_jinfild_05.png","c_stone_jinfild_04.png","c_grass_fld_11.png","c_dust_fld_03.png",
            "c_dust_swmp_01.png","alex_stone02.png","c_dust_swmp_07.png","c_dust_swmp_05.png",
            "wc_dust_don_03.png","oaho_dust_earth06.png","c_dust_fld_08.png","c_grass_fld_09.png",
            "wc_stone_don_00.png","wc_stone_don_08.png","c_marble_jang_04.png","c_marble_jang_02.png",
            "c_marble_jang_01.png","c_marble_jang_07.png","c_marble_jang_08.png","c_marble_jang_09.png",
            "stormdesert_stone07.png","c_marble_jang_07_1.png","c_marble_jang_08_1.png","c_marble_jang_03.png",
            "wc_dust_don12.png","wc_dust_don_07.png","wc_dust_don_06.png","wc_grass_don_01.png",
            "rok_stone_02.png","c_marble_jang_10.png","oaho_grass_05.png","c_marble_jang_05.png",
            "oaho_water_04.png","oaho_dust_earth03.png","wc_grass02.png","c_marble_jang_06.png",
            "wc_dust_don_10.png","oaho_water_01.png","wc_dust_don_09.png","wc_dust_don_08.png",
            "oaho_water_03.png","oaho_water_02.png","wc_dust_don_01.png","w_earthgst_dust_08.png",
            "wc_grass02_01.png","wc_stone_don_06.png","wc_dust_don_05.png","wc_dust_don_00.png",
            "wc_dust_don_16.png","c_dust_swmp_02.png","c_dust_swmp_04.png","w_earthgst_dust_01.png",
            "ruin_takl_dest_05.png","ruin_takl_dest_05-1.png","w_earthgst_dust_05.png","stormdesert_stone04.png",
            "wc_dust_don00_1.png","pha_grass_01.png","stormdesert_salt_01.png","wc_grass_don_00.png",
            "w_earthgst_dust_04.png","wc_dust_don_18.png","wc_dust_don_17.png","w_earthgst_dust_09.png",
            "wc_dust_don08.png","wc_dust_don07.png","wc_dust_stone03.png","w_earthgst_dust_06.png",
            "stormdesert_salt_03.png","wc_stone_don_07.png","wc_dust_don_14.png","wc_dust_don_15.png",
            "wc_stone_don_09.png","wc_dust_don_11.png"
        };

        private AssetCacheManager _cache;
        private Transform _terrainRoot;
        private Transform _staticsRoot;
        private Transform _protoRoot;

        // Parsed heightfield data
        private bool _hasHeights;
        private int _originX;
        private int _originZ;
        private int _cellSizeU = 3;
        private int _cols;
        private int _rows;
        private int[] _heights;

        // Parsed splat data (stride = (cols + 1) * 2 bytes, lo=tileIdx, hi=rotation)
        private byte[] _splatBytes;
        private int _splatStride;
        private string[] _activePalette = JanganPalette;
        private readonly Color32[] _tileColors = new Color32[JanganPalette.Length];
        private readonly Color32[][] _tilePatterns = new Color32[JanganPalette.Length][];
        private readonly bool[] _tileIsSharpCourtyard = new bool[JanganPalette.Length];
        private const int TilePatternSize = 128; // authentic Map.pk2 tile2d resolution
        private readonly bool[] _tileColorRequested = new bool[JanganPalette.Length];
        private readonly bool[] _tileColorLoaded = new bool[JanganPalette.Length];

        // Run #41 Solid 2D OBB obstacle colliders (spatial grid, 16m cells)
        private const float ColBucketSize = 16f;
        private readonly Dictionary<Vector2Int, List<ObstacleBoxDto>> _colBuckets = new Dictionary<Vector2Int, List<ObstacleBoxDto>>();
        private int _loadedColliderCount;
        public int LoadedColliderCount => _loadedColliderCount;

        // Active terrain chunks
        private readonly Dictionary<Vector2Int, GameObject> _chunks = new Dictionary<Vector2Int, GameObject>();

        // Static placements spatial buckets
        private StaticPlacementDto[] _placements;
        private readonly Dictionary<Vector2Int, List<int>> _buckets = new Dictionary<Vector2Int, List<int>>();
        private readonly Dictionary<int, GameObject> _activeStatics = new Dictionary<int, GameObject>();
        private readonly HashSet<int> _loadingStaticIndices = new HashSet<int>();
        private readonly Dictionary<string, GameObject> _staticPrototypes = new Dictionary<string, GameObject>();
        private readonly List<string> _prototypeOrder = new List<string>();
        private readonly Dictionary<string, Task<GameObject>> _prototypeLoads = new Dictionary<string, Task<GameObject>>();
        private int _activeLoadCount;

        private bool _isLoaded;
        private bool _isLoading;
        private string _loadedZoneId;
        private float _streamTimer;
        private Vector3 _lastStreamPos = new Vector3(float.MinValue, 0f, float.MinValue);

        public bool IsLoaded => _isLoaded;
        public bool HasHeights => _hasHeights;
        public bool IsTerrainReady => _chunks.Count > 0;
        public bool CenterChunkReady { get; private set; }
        public float StaticLoadRadius => _staticLoadRadius;
        public event Action<bool, float, string> OnLoadingProgress;
        public event Action OnFirstTerrainReady;
        public event Action OnCenterChunkReady;
        public event Action OnWalkableStaticsSpawned;
        private bool _walkableSpawnDirty;

        public void SetStaticLoadDistance(float loadRadius)
        {
            _staticLoadRadius = Mathf.Clamp(loadRadius, 55f, 220f);
            _staticUnloadRadius = _staticLoadRadius + 40f;
        }

        private void Update()
        {
            if (!_isLoaded) return;
            if (_waterMat != null)
            {
                _waterScrollU = (_waterScrollU + Time.deltaTime * 0.032f) % 1f;
                _waterScrollV = (_waterScrollV + Time.deltaTime * 0.018f) % 1f;
                _waterMat.mainTextureOffset = new Vector2(_waterScrollU, _waterScrollV);
            }
            if (_pendingStaticSpawns.Count == 0) return;
            int spawned = 0;
            while (spawned < MaxStaticOpsPerFrame && _pendingStaticSpawns.Count > 0)
            {
                var req = _pendingStaticSpawns.Dequeue();
                if (_activeStatics.ContainsKey(req.Index) || req.Proto == null)
                {
                    _loadingStaticIndices.Remove(req.Index);
                    continue;
                }
                float dx = req.Placement.x - _lastStreamPos.x;
                float dz = req.Placement.z - _lastStreamPos.z;
                if (dx * dx + dz * dz <= _staticUnloadRadius * _staticUnloadRadius)
                {
                    SpawnStaticInstance(req.Index, req.Placement, req.Proto);
                    spawned++;
                }
                _loadingStaticIndices.Remove(req.Index);
            }
            if (_walkableSpawnDirty)
            {
                _walkableSpawnDirty = false;
                OnWalkableStaticsSpawned?.Invoke();
            }
        }

        /// <summary>
        /// Permanent unified Ground-Snap helper (Run #38B).
        /// Raycasts downward from (pos.x, pos.y + 40f, pos.z) across WalkableSurface static plaza/bridge/stairs
        /// and Terrain_* colliders, picking the highest valid upward-facing walkable surface Y so elevated
        /// Jangan stone plaza floors always win over raw dirt terrain underneath (while skipping tall roofs).
        /// </summary>
        public float SnapToGroundSurface(Vector3 pos, float fallbackY)
        {
            float terrainY = _hasHeights ? SampleHeight(pos.x, pos.z) : fallbackY;
            float bestY = terrainY;
            bool foundWalkable = false;
            float maxWalkableY = Mathf.Max(terrainY, pos.y) + 12f;
            float minWalkableY = _hasHeights ? (terrainY - 2f) : (pos.y - 60f);

            var hits = Physics.RaycastAll(new Vector3(pos.x, pos.y + 40f, pos.z), Vector3.down, 120f);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                var col = h.collider;
                if (col == null) continue;
                if (h.normal.y < 0.35f) continue;

                bool isStaticFloor = col.GetComponent<WalkableSurface>() != null;
                bool isTerrainChunk = !isStaticFloor && col.gameObject.name.StartsWith("Terrain_", StringComparison.Ordinal);
                if (!isStaticFloor && !isTerrainChunk) continue;

                float hy = h.point.y;
                if (hy < minWalkableY || hy > maxWalkableY) continue;

                if (isStaticFloor)
                {
                    if (!foundWalkable || hy > bestY)
                    {
                        bestY = hy;
                        foundWalkable = true;
                    }
                }
                else if (!foundWalkable && hy > bestY)
                {
                    bestY = hy;
                }
            }
            return bestY;
        }

        private async Task WaitForDecodeSlotAsync()
        {
            while (true)
            {
                int f = Time.frameCount;
                if (f != _lastDecodeFrame)
                {
                    _lastDecodeFrame = f;
                    _decodesThisFrame = 0;
                }
                if (_decodesThisFrame < MaxStaticOpsPerFrame)
                {
                    _decodesThisFrame++;
                    return;
                }
                await Task.Yield();
            }
        }

        private static Shader _safeTerrainShader;
        private static Shader _safeTexturedShader;
        private static Shader _safeUnlitColorShader;

        public void Initialize(AssetCacheManager cache)
        {
            _cache = cache;
            InitializePaletteFallbacks();

            var tGo = new GameObject("[JanganTerrain]");
            tGo.transform.SetParent(transform, false);
            _terrainRoot = tGo.transform;

            var sGo = new GameObject("[JanganStatics]");
            sGo.transform.SetParent(transform, false);
            _staticsRoot = sGo.transform;

            var pGo = new GameObject("[StaticPrototypes]");
            pGo.transform.SetParent(transform, false);
            pGo.SetActive(false);
            _protoRoot = pGo.transform;
        }

        private void InitializePaletteFallbacks()
        {
            bool isDw = !string.IsNullOrEmpty(_loadedZoneId) && _loadedZoneId.IndexOf("donwhang", StringComparison.OrdinalIgnoreCase) >= 0;
            for (int i = 0; i < _tileColors.Length; i++)
            {
                string n = (_activePalette != null && i < _activePalette.Length) ? _activePalette[i].ToLowerInvariant() : string.Empty;
                _tileIsSharpCourtyard[i] = n.Contains("marble_jang") || n.Contains("wc_stone_don_01") || n.Contains("wc_stone_don_04");
                _tilePatterns[i] = null;
                _tileColorRequested[i] = false;
                _tileColorLoaded[i] = false;
                if (n.Contains("grass"))
                    _tileColors[i] = new Color32(78, 98, 52, 255);
                else if (n.Contains("marble"))
                    _tileColors[i] = new Color32(168, 158, 138, 255);
                else if (n.Contains("stone"))
                    _tileColors[i] = new Color32(142, 130, 112, 255);
                else if (n.Contains("water"))
                    _tileColors[i] = new Color32(52, 86, 112, 255);
                else if (n.Contains("salt"))
                    _tileColors[i] = new Color32(182, 178, 164, 255);
                else
                    _tileColors[i] = isDw ? new Color32(184, 152, 108, 255) : new Color32(138, 116, 82, 255);
            }
        }

        public const string PatchStampName = "jangan_full_v5.done";
        public const string LatestDeltaStampName = "vsro_resinfo_engine_v49.done";
        private const string CorePackId = "jangan_full_v5";
        private const float EstimatedTotalPackMb = 350.0f;

        public bool SupportsZone(string zoneId)
        {
            return string.Equals(zoneId, "jangan_province", StringComparison.OrdinalIgnoreCase)
                || string.Equals(zoneId, "donwhang_province", StringComparison.OrdinalIgnoreCase);
        }

        public bool HasAllRequiredPacksLocal()
        {
            return _cache != null && _cache.HasAnyBasePackInstalled() && _cache.HasStamp(LatestDeltaStampName);
        }

        /// <summary>
        /// Smart Base + Delta Patcher:
        ///   - Existing v2/v3/v4/v5 installs SKIP the 350 MB base pack and download ONLY tiny delta patches!
        ///   - Brand-new installs download jangan_full_v5.zip once, then apply newer delta patches automatically.
        /// </summary>
        public async Task RunFirstLaunchPatcherAsync(
            Action<float, string> onProgress,
            Func<bool> isCancelled)
        {
            if (_cache == null)
            {
                onProgress?.Invoke(1f, "Game data ready.");
                return;
            }

            var manifest = await _cache.FetchPacksManifestAsync(true);
            bool hasBase = _cache.HasAnyBasePackInstalled();

            // 1. Download permanent base pack ONLY if no full base pack is installed yet
            if (!hasBase && manifest != null && manifest.packs != null)
            {
                bool hasCore = false;
                for (int i = 0; i < manifest.packs.Length; i++)
                {
                    if (manifest.packs[i] != null && string.Equals(manifest.packs[i].id, CorePackId, StringComparison.OrdinalIgnoreCase))
                    {
                        hasCore = true;
                        break;
                    }
                }
                if (hasCore)
                {
                    bool ok = await _cache.DownloadPackAsync(CorePackId, onProgress, isCancelled);
                    if (isCancelled != null && isCancelled()) return;
                    if (ok) hasBase = true;
                    else Debug.LogWarning("[JanganWorldLoader] Base ZIP pack failed, falling back to per-file cache.");
                }
            }

            // 2. Apply any missing tiny delta patches (e.g. ui_patch_v30.zip ~67 KB) right on top of base cache
            if (hasBase && manifest != null && manifest.patches != null)
            {
                for (int i = 0; i < manifest.patches.Length; i++)
                {
                    var patch = manifest.patches[i];
                    if (patch == null || _cache.IsPatchInstalled(patch)) continue;
                    if (isCancelled != null && isCancelled()) return;
                    await _cache.DownloadDeltaPatchAsync(patch, onProgress, isCancelled);
                }
                if (isCancelled == null || !isCancelled())
                {
                    onProgress?.Invoke(1f, "Game data & UI patches up to date!");
                    return;
                }
            }
            if (hasBase)
            {
                onProgress?.Invoke(1f, "Game data ready.");
                return;
            }

            // 1. Download core compressed zone files first
            var coreTasks = new (string rel, string gz)[]
            {
                ("zones/jangan_province/heights.bin", "zones/jangan_province/heights.bin.gz"),
                ("ground/splat/jangan_province.bin", "ground/splat/jangan_province.bin.gz"),
                ("zones/jangan_province/statics.json", "zones/jangan_province/statics.json.gz"),
                ("zones/jangan_province/env.bin", "zones/jangan_province/env.bin.gz")
            };

            long totalBytes = 0;
            for (int i = 0; i < coreTasks.Length; i++)
            {
                if (isCancelled != null && isCancelled()) return;
                onProgress?.Invoke(0.05f + i * 0.05f, $"Downloading core data ({i + 1}/{coreTasks.Length})...");
                string path = await _cache.EnsureFileAsync(coreTasks[i].rel, coreTasks[i].gz);
                if (!string.IsNullOrEmpty(path))
                    totalBytes += _cache.GetCachedSize(coreTasks[i].rel);
            }

            // 2. Build priority download list (Jangan city/gate/dragon statics + NPCs + mobs + music + icons)
            var relList = new List<string>
            {
                "ground/baked/jangan/s_3_2.jpg",
                "music/jangan_town.ogg",
                "music/jangan_field.ogg",
                "models/mangnyang.glb",
                "models/tiger.glb",
                "models/bigeyeghost.glb",
                "models/chinashop_herbalistman.glb",
                "models/chinashop_smith.glb",
                "models/chinashop_dignifiedgirl.glb",
                "models/chinashop_accessoryshopgirl.glb",
                "models/chinasystem_warehousekeeper.glb",
                "icons/sro_item_sword01.png",
                "icons/sro_item_hp_potion_02.png",
                "icons/act_autopotion.png",
                "icons/char_ch_man1.png",
                "icons/char_ch_woman1.png",
                "icons/char_eu_man1.png",
                "icons/char_eu_woman1.png",
                "ui/cursors/pick.png",
                "ui/underbar/ub_new_inventory.png",
                "ui/underbar/ub_new_character.png"
            };

            string staticsJson = await _cache.LoadTextAsync("zones/jangan_province/statics.json", "zones/jangan_province/statics.json.gz");
            if (!string.IsNullOrEmpty(staticsJson))
            {
                ParseStaticsJson(staticsJson);
                if (_placements != null)
                {
                    var uniqueStatic = new HashSet<string>();
                    const float cx = 9650f, cz = 1520f, radSq = 250f * 250f;
                    for (int i = 0; i < _placements.Length; i++)
                    {
                        var p = _placements[i];
                        if (p == null || string.IsNullOrEmpty(p.modelKey)) continue;
                        float dx = p.x - cx, dz = p.z - cz;
                        if (dx * dx + dz * dz <= radSq)
                            uniqueStatic.Add(p.modelKey);
                    }
                    foreach (string mk in uniqueStatic)
                        relList.Add($"models/static/{mk}.glb");
                }
            }

            int totalFiles = relList.Count;
            int doneFiles = 0;
            const int batchSize = 4;
            for (int i = 0; i < totalFiles; i += batchSize)
            {
                if (isCancelled != null && isCancelled()) return;

                var batch = new List<Task<string>>();
                int end = Mathf.Min(i + batchSize, totalFiles);
                for (int j = i; j < end; j++)
                    batch.Add(_cache.EnsureFileAsync(relList[j]));

                await Task.WhenAll(batch);

                for (int j = i; j < end; j++)
                {
                    totalBytes += _cache.GetCachedSize(relList[j]);
                    doneFiles++;
                }

                float mb = totalBytes / (1024f * 1024f);
                float estMb = Mathf.Max(mb + 0.1f, EstimatedTotalPackMb);
                float pct = 0.25f + 0.75f * ((float)doneFiles / Mathf.Max(1, totalFiles));
                onProgress?.Invoke(Mathf.Clamp01(pct), $"Downloading game data... {mb:F1} MB / {estMb:F1} MB ({doneFiles} / {totalFiles} files)");
            }

            if (isCancelled == null || !isCancelled())
            {
                _cache.WriteStamp(PatchStampName);
                onProgress?.Invoke(1f, "All Jangan data cached locally!");
            }
        }

        public async Task LoadZoneAsync(string zoneId, Vector3 initialPlayerPos)
        {
            if (!SupportsZone(zoneId)) return;
            if (_isLoading) return;
            if (_isLoaded && _loadedZoneId == zoneId)
            {
                StreamAround(initialPlayerPos, true);
                return;
            }

            Unload();
            _isLoading = true;
            _loadedZoneId = zoneId;
            string zKey = zoneId.ToLowerInvariant();
            string zLabel = zKey.Contains("donwhang") ? "Donwhang" : "Jangan";
            OnLoadingProgress?.Invoke(true, 0.05f, $"Downloading {zLabel} heightmap...");

            try
            {
                // 1. Download & parse heights.bin (from .gz cache)
                byte[] heightsRaw = await _cache.LoadBytesAsync(
                    $"zones/{zKey}/heights.bin",
                    $"zones/{zKey}/heights.bin.gz",
                    p => OnLoadingProgress?.Invoke(true, 0.05f + p * 0.45f, $"Downloading {zLabel} terrain..."));

                if (heightsRaw != null && ParseHeightsBin(heightsRaw))
                {
                    Debug.Log($"[JanganWorldLoader] {zKey} heights.bin loaded: {_cols}x{_rows} cell={_cellSizeU} origin=({_originX},{_originZ})");
                }
                else
                {
                    Debug.LogWarning($"[JanganWorldLoader] Failed loading/parsing {zKey} heights.bin — invalidating cache");
                    _cache.Invalidate($"zones/{zKey}/heights.bin");
                    OnLoadingProgress?.Invoke(false, 1f, string.Empty);
                    return;
                }

                // 2. Download & parse splat/<zone>.bin (.gz)
                OnLoadingProgress?.Invoke(true, 0.55f, $"Downloading {zLabel} ground map...");
                byte[] splatRaw = await _cache.LoadBytesAsync(
                    $"ground/splat/{zKey}.bin",
                    $"ground/splat/{zKey}.bin.gz",
                    p => OnLoadingProgress?.Invoke(true, 0.55f + p * 0.20f, $"Downloading {zLabel} ground map..."));

                if (splatRaw != null && splatRaw.Length == (_cols + 1) * (_rows + 1) * 2)
                {
                    _splatBytes = splatRaw;
                    _splatStride = (_cols + 1) * 2;
                    Debug.Log($"[JanganWorldLoader] {zKey} splat loaded ({splatRaw.Length} bytes)");
                }

                // 3. Download & parse statics.json (.gz)
                OnLoadingProgress?.Invoke(true, 0.78f, $"Downloading {zLabel} buildings list...");
                string staticsJson = await _cache.LoadTextAsync(
                    $"zones/{zKey}/statics.json",
                    $"zones/{zKey}/statics.json.gz",
                    p => OnLoadingProgress?.Invoke(true, 0.78f + p * 0.14f, $"Downloading {zLabel} buildings list..."));

                if (!string.IsNullOrEmpty(staticsJson))
                {
                    ParseStaticsJson(staticsJson);
                }

                // 3b. Load exact per-zone ground palette (fixes Donwhang desert sand & stone!)
                _activePalette = JanganPalette;
                if (zKey.Contains("donwhang"))
                {
                    var dwPal = await _cache.LoadJsonAsync<ZonePaletteDto>("data/donwhang_palette.json");
                    if (dwPal?.tiles != null && dwPal.tiles.Length > 0)
                        _activePalette = dwPal.tiles;
                }
                InitializePaletteFallbacks();

                // 3c. Load solid rotated 2D OBB obstacle colliders for walls, buildings, fences & statues
                await LoadZoneCollidersAsync(zKey);

                // 3d. Run #47: Load original Map/97/168.t 512x512 baked lightmap ONLY for Jangan region (168, 97)
                if (!zKey.Contains("donwhang"))
                    await LoadSouthGateLightmapAsync();

                // 4. Build initial terrain chunks right under the player immediately
                OnLoadingProgress?.Invoke(true, 0.94f, $"Building {zLabel} terrain...");
                _isLoaded = true;
                StreamAround(initialPlayerPos, true);
                // 4b. Spawn animated water planes at exact Map.pk2 (.m) heights from server/world.json
                _ = SpawnZoneWaterAsync(zoneId);

                // Fetch real PNG tile colors around spawn in background to upgrade chunk textures
                _ = WarmPaletteColorsNearAsync(initialPlayerPos);

                OnLoadingProgress?.Invoke(false, 1f, string.Empty);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JanganWorldLoader] LoadZoneAsync error: {ex.Message}");
                OnLoadingProgress?.Invoke(false, 1f, string.Empty);
            }
            finally
            {
                _isLoading = false;
            }
        }

        public void Unload()
        {
            _isLoaded = false;
            CenterChunkReady = false;
            _hasHeights = false;
            _heights = null;
            _splatBytes = null;
            _placements = null;
            _buckets.Clear();
            _pendingStaticSpawns.Clear();
            _loadingStaticIndices.Clear();
            _colBuckets.Clear();
            _loadedColliderCount = 0;
            _lastStreamPos = new Vector3(float.MinValue, 0f, float.MinValue);

            foreach (var kv in _chunks)
            {
                DestroyChunkObject(kv.Value);
            }
            _chunks.Clear();

            DestroyWaterPlanes();
            if (_southGateLightmapTex != null) { Destroy(_southGateLightmapTex); _southGateLightmapTex = null; }
            _majorBuildingIndices.Clear();

            foreach (var kv in _activeStatics)
            {
                if (kv.Value != null) Destroy(kv.Value);
            }
            _activeStatics.Clear();
        }

        private static void DestroyChunkObject(GameObject go)
        {
            if (go == null) return;
            var mf = go.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mr.sharedMaterial != null)
            {
                if (mr.sharedMaterial.mainTexture != null) Destroy(mr.sharedMaterial.mainTexture);
                Destroy(mr.sharedMaterial);
            }
            Destroy(go);
        }

        private void DestroyWaterPlanes()
        {
            if (_waterRoot != null) { Destroy(_waterRoot.gameObject); _waterRoot = null; }
            if (_waterMat != null) { Destroy(_waterMat); _waterMat = null; }
            if (_waterTex != null) { Destroy(_waterTex); _waterTex = null; }
        }

        private static bool IsMajorBuildingKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            string l = key.ToLowerInvariant();
            if (l.Contains("crate") || l.Contains("box") || l.Contains("barrel") || l.Contains("cart") || l.Contains("jar") ||
                l.Contains("grass") || l.Contains("flower") || l.Contains("weed")) return false;
            return l.Contains("wall") || l.Contains("gate") || l.Contains("palace") || l.Contains("bld_") ||
                   l.Contains("tower") || l.Contains("house") || l.Contains("fort") || l.Contains("statue") || l.Contains("dragon");
        }

        public void SetShadowsEnabled(bool highQuality)
        {
            _shadowsEnabled = highQuality;
            foreach (var kv in _activeStatics)
            {
                if (kv.Value == null) continue;
                bool cast = highQuality && _majorBuildingIndices.Contains(kv.Key);
                var rends = kv.Value.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < rends.Length; r++)
                {
                    if (rends[r] == null) continue;
                    rends[r].shadowCastingMode = cast ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                    rends[r].receiveShadows = cast;
                }
            }
        }

        // Exact Map.pk2 (.m) water rects extracted from /opt/sro-mobile/app/server/world.json (ZERO guessed Y heights!)
        private static readonly (float x0, float z0, float x1, float z1, float y)[] JanganWaterRects =
        {
            (9168f, 1344f, 10080f, 1392f, -3.0f), // Run #47: merged (9168..9600)+(9600..9696)+(9696..10080) South Wall outer moat
            (9168f, 1392f, 9216f, 1680f, -3.0f), (10032f, 1392f, 10080f, 1680f, -3.0f),
            (9600f, 1536f, 9696f, 1584f, -4.95f), (9936f, 1536f, 9984f, 1584f, -3.0f),
            (9264f, 1632f, 9504f, 1680f, -3.0f), (9504f, 1728f, 9600f, 1824f, -0.45f),
            (9888f, 1728f, 9936f, 1824f, -4.5f), (9168f, 1776f, 9216f, 2064f, -3.0f),
            (9792f, 1776f, 9888f, 1824f, -4.5f), (10032f, 1776f, 10080f, 2064f, -3.0f),
            (9216f, 2016f, 10032f, 2064f, -3.0f),
        };
        private static readonly (float x0, float z0, float x1, float z1, float y)[] DonwhangWaterRects =
        {
            (5280f, 3120f, 5376f, 3168f, -18.0f),
            (5280f, 3168f, 5328f, 3216f, -18.0f),
            (5712f, 3552f, 5760f, 3600f, -25.5f),
        };

        private async Task SpawnZoneWaterAsync(string zoneId)
        {
            DestroyWaterPlanes();
            bool isDw = !string.IsNullOrEmpty(zoneId) && zoneId.IndexOf("donwhang", StringComparison.OrdinalIgnoreCase) >= 0;
            var rects = isDw ? DonwhangWaterRects : JanganWaterRects;
            if (rects == null || rects.Length == 0) return;

            var rootGo = new GameObject($"[Water_{zoneId}]");
            rootGo.transform.SetParent(transform, false);
            _waterRoot = rootGo.transform;

            var sh = Shader.Find("Mobile/Particles/Alpha Blended") ?? Shader.Find("Sprites/Default");
            _waterMat = new Material(sh);
            Color tint = isDw ? new Color(0.16f, 0.56f, 0.62f, 0.56f) : new Color(0.14f, 0.48f, 0.62f, 0.54f);
            if (_waterMat.HasProperty("_TintColor")) _waterMat.SetColor("_TintColor", tint);
            if (_waterMat.HasProperty("_Color")) _waterMat.color = tint;

            // Load cached authentic ground/tiles/oaho_water_01.png (ships inside jangan_full_v5.zip)
            if (_cache != null)
            {
                byte[] wb = await _cache.LoadBytesAsync("ground/tiles/oaho_water_01.png");
                if (wb != null && wb.Length > 0 && _waterMat != null)
                {
                    _waterTex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
                    if (_waterTex.LoadImage(wb, false))
                    {
                        _waterTex.Apply(false, true);
                        _waterMat.mainTexture = _waterTex;
                    }
                    else { Destroy(_waterTex); _waterTex = null; }
                }
            }
            if (_waterRoot == null || _waterMat == null) return;

            for (int i = 0; i < rects.Length; i++)
            {
                var r = rects[i];
                float w = Mathf.Max(1f, r.x1 - r.x0);
                float h = Mathf.Max(1f, r.z1 - r.z0);
                var mesh = new Mesh { name = $"WaterPlane_{i}" };
                mesh.vertices = new[]
                {
                    new Vector3(r.x0, r.y, r.z0),
                    new Vector3(r.x1, r.y, r.z0),
                    new Vector3(r.x1, r.y, r.z1),
                    new Vector3(r.x0, r.y, r.z1),
                };
                mesh.uv = new[]
                {
                    new Vector2(0f, 0f), new Vector2(w / 12f, 0f),
                    new Vector2(w / 12f, h / 12f), new Vector2(0f, h / 12f),
                };
                mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                mesh.RecalculateNormals();

                var go = new GameObject($"Water_{i}");
                go.transform.SetParent(_waterRoot, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.sharedMaterial = _waterMat;
            }
        }

        public void UpdateStreaming(Vector3 playerPos)
        {
            if (!_isLoaded) return;

            _streamTimer -= Time.deltaTime;
            if (_streamTimer > 0f) return;
            _streamTimer = 0.45f;

            if (Vector3.Distance(playerPos, _lastStreamPos) > 10f || _chunks.Count == 0)
            {
                StreamAround(playerPos, false);
            }
        }

        public float SampleHeight(float worldX, float worldZ)
        {
            if (!_hasHeights || _heights == null) return 0f;

            float gx = (worldX - _originX) / _cellSizeU;
            float gz = (worldZ - _originZ) / _cellSizeU;
            gx = Mathf.Clamp(gx, 0f, _cols - 0.001f);
            gz = Mathf.Clamp(gz, 0f, _rows - 0.001f);

            int ix = (int)gx;
            int iz = (int)gz;
            float fx = gx - ix;
            float fz = gz - iz;

            int stride = _cols + 1;
            int i00 = iz * stride + ix;
            float h00 = _heights[i00] * HeightIntToWorld;
            float h10 = _heights[i00 + 1] * HeightIntToWorld;
            float h01 = _heights[i00 + stride] * HeightIntToWorld;
            float h11 = _heights[i00 + stride + 1] * HeightIntToWorld;

            float hx0 = Mathf.Lerp(h00, h10, fx);
            float hx1 = Mathf.Lerp(h01, h11, fx);
            return Mathf.Lerp(hx0, hx1, fz);
        }

        #region Parsing

        private bool ParseHeightsBin(byte[] data)
        {
            if (data == null || data.Length < HeightsHeaderSize) return false;
            uint magic = BitConverter.ToUInt32(data, 0);
            if (magic != HeightsMagic)
            {
                Debug.LogWarning($"[JanganWorldLoader] Bad heights.bin magic: 0x{magic:X8}");
                return false;
            }

            ushort version = BitConverter.ToUInt16(data, 4);
            if (version != 1)
            {
                Debug.LogWarning($"[JanganWorldLoader] Unsupported heights.bin version: {version}");
                return false;
            }

            _originX = BitConverter.ToInt32(data, 8);
            _originZ = BitConverter.ToInt32(data, 12);
            _cellSizeU = (int)BitConverter.ToUInt32(data, 16);
            _cols = (int)BitConverter.ToUInt32(data, 20);
            _rows = (int)BitConverter.ToUInt32(data, 24);

            int count = (_cols + 1) * (_rows + 1);
            if (data.Length != HeightsHeaderSize + count * 4)
            {
                Debug.LogWarning($"[JanganWorldLoader] heights.bin size mismatch: {data.Length} != {HeightsHeaderSize + count * 4}");
                return false;
            }

            _heights = new int[count];
            Buffer.BlockCopy(data, HeightsHeaderSize, _heights, 0, count * 4);
            _hasHeights = true;
            return true;
        }

        private void ParseStaticsJson(string json)
        {
            try
            {
                string wrapped = "{\"items\":" + json.Trim() + "}";
                var dto = JsonUtility.FromJson<StaticPlacementListWrapper>(wrapped);
                _placements = dto?.items ?? Array.Empty<StaticPlacementDto>();
                _buckets.Clear();

                for (int i = 0; i < _placements.Length; i++)
                {
                    var p = _placements[i];
                    if (p == null || string.IsNullOrEmpty(p.modelKey)) continue;
                    var key = new Vector2Int(Mathf.FloorToInt(p.x / BucketSize), Mathf.FloorToInt(p.z / BucketSize));
                    if (!_buckets.TryGetValue(key, out var list))
                    {
                        list = new List<int>();
                        _buckets[key] = list;
                    }
                    list.Add(i);
                }

                Debug.Log($"[JanganWorldLoader] statics.json parsed: {_placements.Length} placements in {_buckets.Count} buckets");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JanganWorldLoader] Failed parsing statics.json: {ex.Message}");
            }
        }

        #endregion

        #region Terrain Chunk Streaming

        private void StreamAround(Vector3 pos, bool force)
        {
            if (!force && Vector3.Distance(pos, _lastStreamPos) < 8f) return;
            _lastStreamPos = pos;

            StreamTerrainChunks(pos);
            StreamStatics(pos, force);
        }

        private void StreamTerrainChunks(Vector3 pos)
        {
            if (!_hasHeights) return;

            float chunkWorldSize = ChunkCells * _cellSizeU;
            int centerCx = Mathf.FloorToInt((pos.x - _originX) / chunkWorldSize);
            int centerCz = Mathf.FloorToInt((pos.z - _originZ) / chunkWorldSize);
            int maxCx = Mathf.CeilToInt((float)_cols / ChunkCells) - 1;
            int maxCz = Mathf.CeilToInt((float)_rows / ChunkCells) - 1;

            bool hadChunks = _chunks.Count > 0;

            for (int dz = -TerrainLoadRadiusChunks; dz <= TerrainLoadRadiusChunks; dz++)
            {
                for (int dx = -TerrainLoadRadiusChunks; dx <= TerrainLoadRadiusChunks; dx++)
                {
                    int cx = centerCx + dx;
                    int cz = centerCz + dz;
                    if (cx < 0 || cz < 0 || cx > maxCx || cz > maxCz) continue;

                    var key = new Vector2Int(cx, cz);
                    if (!_chunks.ContainsKey(key))
                    {
                        bool isNear = Mathf.Abs(dx) <= 1 && Mathf.Abs(dz) <= 1;
                        var go = BuildTerrainChunk(cx, cz, isNear);
                        if (go != null) _chunks[key] = go;
                    }
                }
            }

            if (!hadChunks && _chunks.Count > 0)
            {
                OnFirstTerrainReady?.Invoke();
            }

            // Unload distant chunks and explicitly Destroy() mesh/texture/material to guard mobile VRAM!
            var toRemove = new List<Vector2Int>();
            foreach (var kv in _chunks)
            {
                if (Mathf.Abs(kv.Key.x - centerCx) > TerrainUnloadRadiusChunks ||
                    Mathf.Abs(kv.Key.y - centerCz) > TerrainUnloadRadiusChunks)
                {
                    DestroyChunkObject(kv.Value);
                    toRemove.Add(kv.Key);
                }
            }
            for (int i = 0; i < toRemove.Count; i++)
                _chunks.Remove(toRemove[i]);
        }

        private GameObject BuildTerrainChunk(int cx, int cz, bool isNearChunk)
        {
            int startX = cx * ChunkCells;
            int startZ = cz * ChunkCells;
            int cellsX = Mathf.Min(ChunkCells, _cols - startX);
            int cellsZ = Mathf.Min(ChunkCells, _rows - startZ);
            if (cellsX <= 0 || cellsZ <= 0) return null;

            int vCount = (cellsX + 1) * (cellsZ + 1);
            var verts = new Vector3[vCount];
            var uvs = new Vector2[vCount];
            var tris = new int[cellsX * cellsZ * 6];
            int stride = _cols + 1;

            int vi = 0;
            for (int iz = 0; iz <= cellsZ; iz++)
            {
                int gz = startZ + iz;
                float wz = _originZ + gz * _cellSizeU;
                float v = (float)iz / cellsZ;
                for (int ix = 0; ix <= cellsX; ix++)
                {
                    int gx = startX + ix;
                    float wx = _originX + gx * _cellSizeU;
                    float wy = _heights[gz * stride + gx] * HeightIntToWorld;
                    verts[vi] = new Vector3(wx, wy, wz);
                    uvs[vi] = new Vector2((float)ix / cellsX, v);
                    vi++;
                }
            }

            int ti = 0;
            int rowVerts = cellsX + 1;
            for (int iz = 0; iz < cellsZ; iz++)
            {
                for (int ix = 0; ix < cellsX; ix++)
                {
                    int v00 = iz * rowVerts + ix;
                    int v10 = v00 + 1;
                    int v01 = v00 + rowVerts;
                    int v11 = v01 + 1;

                    // Upward (+Y) winding in Unity left-handed space
                    tris[ti++] = v00;
                    tris[ti++] = v01;
                    tris[ti++] = v10;
                    tris[ti++] = v10;
                    tris[ti++] = v01;
                    tris[ti++] = v11;
                }
            }

            var mesh = new Mesh { name = $"JanganChunk_{cx}_{cz}" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject($"Terrain_{cx}_{cz}");
            go.transform.SetParent(_terrainRoot, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            var mr = go.AddComponent<MeshRenderer>();
            int texSz = isNearChunk ? ChunkTexSizeNear : ChunkTexSizeFar;
            var mat = CreateTerrainMaterial(BuildChunkTexture(startX, startZ, cellsX, cellsZ, texSz));
            ApplySouthGateLightmap(mat, startX, startZ, cellsX, cellsZ);
            mr.sharedMaterial = mat;

            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;

            return go;
        }

        private Color32 SampleTilePixel(int tileIdx, float wx, float wz, int gx, int gz)
        {
            Color32[] pat = _tilePatterns[tileIdx];
            if (pat != null)
            {
                // Run #46 Part 2 FIX: Continuous world-space cell sampling — ZERO 3m cell jump/seam!
                int u = Mathf.FloorToInt(wx * TileTexPixelsPerCell) & (TilePatternSize - 1);
                int v = Mathf.FloorToInt(wz * TileTexPixelsPerCell) & (TilePatternSize - 1);
                return pat[v * TilePatternSize + u];
            }
            Color32 baseCol = _tileColors[tileIdx];
            int px = Mathf.FloorToInt(wx * 8f);
            int py = Mathf.FloorToInt(wz * 8f);
            int hash = ((gx * 73856093) ^ (gz * 19349663) ^ (px * 13) ^ (py * 29)) & 15;
            int delta = hash - 8;
            return new Color32(
                (byte)Mathf.Clamp(baseCol.r + delta, 0, 255),
                (byte)Mathf.Clamp(baseCol.g + delta, 0, 255),
                (byte)Mathf.Clamp(baseCol.b + delta, 0, 255),
                255);
        }

        private int GetSplatTile(int gx, int gz)
        {
            if (_splatBytes == null) return 0;
            int cgx = Mathf.Clamp(gx, 0, _cols);
            int cgz = Mathf.Clamp(gz, 0, _rows);
            int off = cgz * _splatStride + cgx * 2;
            if (off < 0 || off >= _splatBytes.Length) return 0;
            int idx = _splatBytes[off];
            return idx < _tileColors.Length ? idx : 0;
        }

        private static Color32 LerpC32(Color32 a, Color32 b, float t)
        {
            return new Color32(
                (byte)(a.r + (b.r - a.r) * t),
                (byte)(a.g + (b.g - a.g) * t),
                (byte)(a.b + (b.b - a.b) * t),
                255);
        }

        private Texture2D BuildChunkTexture(int startX, int startZ, int cellsX, int cellsZ, int texSize)
        {
            var tex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;

            // Pre-fill with warm desert sand (Donwhang) or neutral olive/earth (Jangan) so chunks never flash bright white
            bool isDwZone = !string.IsNullOrEmpty(_loadedZoneId) && _loadedZoneId.IndexOf("donwhang", StringComparison.OrdinalIgnoreCase) >= 0;
            var pixels = new Color32[texSize * texSize];
            var neutralGround = isDwZone ? new Color32(184, 152, 108, 255) : new Color32(94, 108, 66, 255);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = neutralGround;
            for (int py = 0; py < texSize; py++)
            {
                float tz = (float)py / (texSize - 1) * cellsZ;
                float wz = startZ + tz;
                int gz0 = Mathf.Clamp(startZ + Mathf.FloorToInt(tz - 0.5f), 0, _rows);
                int gz1 = Mathf.Clamp(gz0 + 1, 0, _rows);
                float fz = Mathf.Clamp01((tz - 0.5f) - Mathf.Floor(tz - 0.5f));
                // Smoothstep feather across natural ground borders
                float sz = fz * fz * (3f - 2f * fz);
                int gzNearest = Mathf.Clamp(startZ + Mathf.FloorToInt(tz), 0, _rows);

                for (int px = 0; px < texSize; px++)
                {
                    float tx = (float)px / (texSize - 1) * cellsX;
                    float wx = startX + tx;
                    int gxNearest = Mathf.Clamp(startX + Mathf.FloorToInt(tx), 0, _cols);
                    int centerTile = GetSplatTile(gxNearest, gzNearest);

                    Color32 c;
                    if (_tileIsSharpCourtyard[centerTile])
                    {
                        // Keep Jangan stone/marble courtyard crisp with seamless world-space tile UV
                        c = SampleTilePixel(centerTile, wx, wz, gxNearest, gzNearest);
                    }
                    else
                    {
                        // Smooth 4-neighbor bilinear splat blending (zero checkerboard squares & zero cell seams!)
                        int gx0 = Mathf.Clamp(startX + Mathf.FloorToInt(tx - 0.5f), 0, _cols);
                        int gx1 = Mathf.Clamp(gx0 + 1, 0, _cols);
                        float fx = Mathf.Clamp01((tx - 0.5f) - Mathf.Floor(tx - 0.5f));
                        float sx = fx * fx * (3f - 2f * fx);

                        int t00 = GetSplatTile(gx0, gz0);
                        int t10 = GetSplatTile(gx1, gz0);
                        int t01 = GetSplatTile(gx0, gz1);
                        int t11 = GetSplatTile(gx1, gz1);

                        if (t00 == t10 && t00 == t01 && t00 == t11)
                        {
                            c = SampleTilePixel(t00, wx, wz, gxNearest, gzNearest);
                        }
                        else
                        {
                            Color32 c00 = SampleTilePixel(t00, wx, wz, gxNearest, gzNearest);
                            Color32 c10 = (t10 == t00) ? c00 : SampleTilePixel(t10, wx, wz, gxNearest, gzNearest);
                            Color32 c01 = (t01 == t00) ? c00 : SampleTilePixel(t01, wx, wz, gxNearest, gzNearest);
                            Color32 c11 = (t11 == t00) ? c00 : (t11 == t10) ? c10 : (t11 == t01) ? c01 : SampleTilePixel(t11, wx, wz, gxNearest, gzNearest);
                            Color32 top = LerpC32(c00, c10, sx);
                            Color32 bot = LerpC32(c01, c11, sx);
                            c = LerpC32(top, bot, sz);
                        }
                    }
                    pixels[py * texSize + px] = c;
                }
            }

            tex.SetPixels32(pixels);
            // VRAM Guard: generate mipmaps AND pass makeNoLongerReadable=true to immediately free CPU copy!
            tex.Apply(true, true);
            return tex;
        }

        private async Task WarmPaletteColorsNearAsync(Vector3 pos)
        {
            if (_splatBytes == null || !_hasHeights)
            {
                await PreloadPriorityStaticsAsync(pos, 120f);
                if (!CenterChunkReady && _isLoaded)
                {
                    CenterChunkReady = true;
                    OnCenterChunkReady?.Invoke();
                }
                return;
            }

            var usedTiles = new HashSet<int>();
            int cx = Mathf.Clamp(Mathf.FloorToInt((pos.x - _originX) / _cellSizeU), 0, _cols);
            int cz = Mathf.Clamp(Mathf.FloorToInt((pos.z - _originZ) / _cellSizeU), 0, _rows);
            int rad = 110;
            for (int gz = Mathf.Max(0, cz - rad); gz <= Mathf.Min(_rows, cz + rad); gz += 4)
            {
                for (int gx = Mathf.Max(0, cx - rad); gx <= Mathf.Min(_cols, cx + rad); gx += 4)
                {
                    int off = gz * _splatStride + gx * 2;
                    if (off < _splatBytes.Length)
                    {
                        int idx = _splatBytes[off];
                        if (idx < _activePalette.Length) usedTiles.Add(idx);
                    }
                }
            }

            bool updatedAny = false;
            foreach (int idx in usedTiles)
            {
                if (idx >= _tileColorRequested.Length || _tileColorRequested[idx]) continue;
                _tileColorRequested[idx] = true;

                // Prefer authentic Map.pk2 128x128 tile2d JPG from terrain_tiles/, fallback to ground/tiles/*.png
                string tileFn = _activePalette[idx];
                string mapJpg = $"terrain_tiles/{tileFn.Replace(".png", ".jpg").ToLowerInvariant()}";
                byte[] imgBytes = await _cache.LoadBytesAsync(mapJpg);
                if (imgBytes == null || imgBytes.Length == 0)
                    imgBytes = await _cache.LoadBytesAsync($"ground/tiles/{tileFn}");
                if (imgBytes == null || imgBytes.Length == 0) continue;

                var tmp = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tmp.LoadImage(imgBytes, false))
                {
                    Color32[] px = tmp.GetPixels32();
                    if (px != null && px.Length > 0)
                    {
                        int tw = tmp.width;
                        int th = tmp.height;
                        var pat = new Color32[TilePatternSize * TilePatternSize];
                        long r = 0, g = 0, b = 0;
                        int samples = 0;
                        for (int py = 0; py < TilePatternSize; py++)
                        {
                            int sy = Mathf.Clamp((py * th) / TilePatternSize, 0, th - 1);
                            for (int pxIdx = 0; pxIdx < TilePatternSize; pxIdx++)
                            {
                                int sx = Mathf.Clamp((pxIdx * tw) / TilePatternSize, 0, tw - 1);
                                Color32 sample = px[sy * tw + sx];
                                pat[py * TilePatternSize + pxIdx] = sample;
                                r += sample.r;
                                g += sample.g;
                                b += sample.b;
                                samples++;
                            }
                        }
                        if (samples > 0)
                        {
                            _tilePatterns[idx] = pat;
                            _tileColors[idx] = new Color32((byte)(r / samples), (byte)(g / samples), (byte)(b / samples), 255);
                            _tileColorLoaded[idx] = true;
                            updatedAny = true;
                        }
                    }
                }
                Destroy(tmp);
            }

            if (updatedAny && _isLoaded)
            {
                float chunkWorldSize = ChunkCells * _cellSizeU;
                int centerCx = Mathf.FloorToInt((pos.x - _originX) / chunkWorldSize);
                int centerCz = Mathf.FloorToInt((pos.z - _originZ) / chunkWorldSize);
                // Refresh loaded chunk textures with real sampled tile colors from Jangan/Donwhang PNGs (VRAM-safe near-1024 / far-512)
                foreach (var kv in _chunks)
                {
                    if (kv.Value == null) continue;
                    var mr = kv.Value.GetComponent<MeshRenderer>();
                    if (mr == null || mr.sharedMaterial == null) continue;
                    int startX = kv.Key.x * ChunkCells;
                    int startZ = kv.Key.y * ChunkCells;
                    int cellsX = Mathf.Min(ChunkCells, _cols - startX);
                    int cellsZ = Mathf.Min(ChunkCells, _rows - startZ);
                    int texSz = (Mathf.Abs(kv.Key.x - centerCx) <= 1 && Mathf.Abs(kv.Key.y - centerCz) <= 1) ? ChunkTexSizeNear : ChunkTexSizeFar;
                    var oldTex = mr.sharedMaterial.mainTexture;
                    mr.sharedMaterial.mainTexture = BuildChunkTexture(startX, startZ, cellsX, cellsZ, texSz);
                    if (oldTex != null) Destroy(oldTex);
                }
            }

            // Run #37: Burst-preload plaza floor tiles, Dragon Statue & Jangan Gate statics within 120m BEFORE hiding loading screen!
            await PreloadPriorityStaticsAsync(pos, 120f);

            if (!CenterChunkReady && _isLoaded)
            {
                CenterChunkReady = true;
                if (_walkableSpawnDirty) { _walkableSpawnDirty = false; OnWalkableStaticsSpawned?.Invoke(); }
                OnCenterChunkReady?.Invoke();
            }
        }

        private static int GetStaticPreloadPriority(string modelKey)
        {
            if (string.IsNullOrEmpty(modelKey)) return 2;
            string low = modelKey.ToLowerInvariant();
            if (low.Contains("dragon") || low.Contains("gate") || low.Contains("plaza") ||
                low.Contains("floor") || low.Contains("road") || low.Contains("bridge") ||
                low.Contains("stair") || low.Contains("terrace"))
                return 0;
            if (low.Contains("wall") || low.Contains("bld_cj_jang") || low.Contains("palace") ||
                low.Contains("court") || low.Contains("jangan") || low.Contains("tower") ||
                low.Contains("bld_ch"))
                return 1;
            return 2;
        }

        private async Task PreloadPriorityStaticsAsync(Vector3 center, float radiusMeters)
        {
            if (!_isLoaded || _placements == null || _placements.Length == 0) return;

            var sw = System.Diagnostics.Stopwatch.StartNew();
            const long MaxPreloadMs = 5500;
            const int MaxPriorityModels = 64;
            const int MaxBurstSpawns = 220;

            float radSq = radiusMeters * radiusMeters;
            var candidates = new List<(int idx, int prio, float distSq)>();
            for (int i = 0; i < _placements.Length; i++)
            {
                var p = _placements[i];
                if (p == null || string.IsNullOrEmpty(p.modelKey) || _activeStatics.ContainsKey(i)) continue;
                float dx = p.x - center.x;
                float dz = p.z - center.z;
                float dSq = dx * dx + dz * dz;
                if (dSq > radSq) continue;
                candidates.Add((i, GetStaticPreloadPriority(p.modelKey), dSq));
            }
            if (candidates.Count == 0) return;

            candidates.Sort((a, b) =>
            {
                int cp = a.prio.CompareTo(b.prio);
                return cp != 0 ? cp : a.distSq.CompareTo(b.distSq);
            });

            var uniqueKeys = new List<string>();
            var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < candidates.Count && uniqueKeys.Count < MaxPriorityModels; i++)
            {
                string mk = _placements[candidates[i].idx].modelKey;
                if (seenKeys.Add(mk) && (!_staticPrototypes.TryGetValue(mk, out var existing) || existing == null))
                    uniqueKeys.Add(mk);
            }

            const int batchSize = 4;
            for (int i = 0; i < uniqueKeys.Count && _isLoaded && sw.ElapsedMilliseconds < MaxPreloadMs; i += batchSize)
            {
                int count = Mathf.Min(batchSize, uniqueKeys.Count - i);
                var batch = new Task<GameObject>[count];
                for (int b = 0; b < count; b++)
                    batch[b] = GetOrLoadStaticPrototypeAsync(uniqueKeys[i + b]);
                await Task.WhenAll(batch);
            }

            int spawned = 0;
            for (int i = 0; i < candidates.Count && spawned < MaxBurstSpawns && _isLoaded; i++)
            {
                int idx = candidates[i].idx;
                if (_activeStatics.ContainsKey(idx)) continue;
                var p = _placements[idx];
                if (!_staticPrototypes.TryGetValue(p.modelKey, out var proto) || proto == null) continue;
                _loadingStaticIndices.Remove(idx);
                SpawnStaticInstance(idx, p, proto);
                spawned++;
            }

            Debug.Log($"[JanganWorldLoader] Preload burst: {spawned}/{candidates.Count} statics within {radiusMeters:0}m ({sw.ElapsedMilliseconds}ms)");
        }

        #endregion

        #region Static Buildings & Props Streaming

        private void StreamStatics(Vector3 pos, bool immediateCached = false)
        {
            if (_placements == null || _placements.Length == 0) return;

            int minBx = Mathf.FloorToInt((pos.x - _staticLoadRadius) / BucketSize);
            int maxBx = Mathf.FloorToInt((pos.x + _staticLoadRadius) / BucketSize);
            int minBz = Mathf.FloorToInt((pos.z - _staticLoadRadius) / BucketSize);
            int maxBz = Mathf.FloorToInt((pos.z + _staticLoadRadius) / BucketSize);

            float loadSq = _staticLoadRadius * _staticLoadRadius;
            float unloadSq = _staticUnloadRadius * _staticUnloadRadius;

            // Unload far active statics first
            var toUnload = new List<int>();
            foreach (var kv in _activeStatics)
            {
                var p = _placements[kv.Key];
                float dx = p.x - pos.x;
                float dz = p.z - pos.z;
                if (dx * dx + dz * dz > unloadSq)
                {
                    if (kv.Value != null) Destroy(kv.Value);
                    toUnload.Add(kv.Key);
                }
            }
            for (int i = 0; i < toUnload.Count; i++)
            {
                _activeStatics.Remove(toUnload[i]);
                _majorBuildingIndices.Remove(toUnload[i]);
            }

            // Spawn nearby statics (instant burst for already-cached RAM prototypes on zone entry -> zero pop-in!)
            int burstSpawned = 0;
            for (int bz = minBz; bz <= maxBz; bz++)
            {
                for (int bx = minBx; bx <= maxBx; bx++)
                {
                    if (!_buckets.TryGetValue(new Vector2Int(bx, bz), out var list)) continue;
                    for (int k = 0; k < list.Count; k++)
                    {
                        int idx = list[k];
                        if (_activeStatics.ContainsKey(idx) || _loadingStaticIndices.Contains(idx)) continue;

                        var p = _placements[idx];
                        float dx = p.x - pos.x;
                        float dz = p.z - pos.z;
                        if (dx * dx + dz * dz > loadSq) continue;

                        if (_staticPrototypes.TryGetValue(p.modelKey, out var proto) && proto != null)
                        {
                            if (immediateCached && burstSpawned < 220)
                            {
                                SpawnStaticInstance(idx, p, proto);
                                burstSpawned++;
                            }
                            else
                            {
                                _loadingStaticIndices.Add(idx);
                                _pendingStaticSpawns.Enqueue(new PendingStaticSpawn { Index = idx, Placement = p, Proto = proto });
                            }
                        }
                        else if (_activeLoadCount < MaxConcurrentStaticLoads)
                        {
                            _ = LoadAndSpawnStaticAsync(idx, p);
                        }
                    }
                }
            }
        }

        private async Task LoadAndSpawnStaticAsync(int index, StaticPlacementDto p)
        {
            _loadingStaticIndices.Add(index);
            _activeLoadCount++;
            try
            {
                var proto = await GetOrLoadStaticPrototypeAsync(p.modelKey);
                if (proto != null && _isLoaded && !_activeStatics.ContainsKey(index))
                {
                    float dx = p.x - _lastStreamPos.x;
                    float dz = p.z - _lastStreamPos.z;
                    if (dx * dx + dz * dz <= _staticUnloadRadius * _staticUnloadRadius)
                    {
                        _pendingStaticSpawns.Enqueue(new PendingStaticSpawn { Index = index, Placement = p, Proto = proto });
                        return;
                    }
                }
                _loadingStaticIndices.Remove(index);
            }
            finally
            {
                _activeLoadCount--;
            }
        }

        private Task<GameObject> GetOrLoadStaticPrototypeAsync(string modelKey)
        {
            if (_staticPrototypes.TryGetValue(modelKey, out var cached) && cached != null)
                return Task.FromResult(cached);

            if (_prototypeLoads.TryGetValue(modelKey, out var existing))
                return existing;

            var task = LoadStaticPrototypeInternalAsync(modelKey);
            _prototypeLoads[modelKey] = task;
            return task;
        }

        private async Task<GameObject> LoadStaticPrototypeInternalAsync(string modelKey)
        {
            try
            {
                string relPath = $"models/static/{modelKey}.glb";
                string localPath = await _cache.EnsureFileAsync(relPath);
                if (string.IsNullOrEmpty(localPath))
                    return null;

                await WaitForDecodeSlotAsync();
                var gltf = new GltfImport(materialGenerator: AndroidSafeMaterialGenerator.Instance);
                string fileUri = new Uri(localPath).AbsoluteUri;
                bool ok = await gltf.Load(fileUri);
                if (!ok)
                {
                    Debug.LogWarning($"[JanganWorldLoader] glTFast failed loading {relPath}");
                    return null;
                }

                await WaitForDecodeSlotAsync();
                var proto = new GameObject($"Proto_{modelKey}");
                proto.transform.SetParent(_protoRoot, false);
                bool instOk = await gltf.InstantiateMainSceneAsync(proto.transform);
                if (!instOk)
                {
                    Destroy(proto);
                    return null;
                }

                proto.SetActive(false);

                _staticPrototypes[modelKey] = proto;
                _prototypeOrder.Add(modelKey);

                // Simple FIFO eviction to cap mobile RAM
                while (_prototypeOrder.Count > MaxPrototypeCache)
                {
                    string oldest = _prototypeOrder[0];
                    _prototypeOrder.RemoveAt(0);
                    if (_staticPrototypes.TryGetValue(oldest, out var oldGo))
                    {
                        if (oldGo != null) Destroy(oldGo);
                        _staticPrototypes.Remove(oldest);
                    }
                }

                return proto;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JanganWorldLoader] Static GLB load error ({modelKey}): {ex.Message}");
                return null;
            }
            finally
            {
                _prototypeLoads.Remove(modelKey);
            }
        }

        private void SpawnStaticInstance(int idx, StaticPlacementDto p, GameObject proto)
        {
            var go = Instantiate(proto, _staticsRoot, false);
            go.name = $"Static_{p.modelKey}_{idx}";
            float y = SampleHeight(p.x, p.z) + p.yOffset;
            go.transform.position = new Vector3(p.x, y, p.z);
            go.transform.rotation = Quaternion.Euler(0f, p.rotY * Mathf.Rad2Deg, 0f);
            float sx = (p.scale != null && p.scale.Length > 0 && p.scale[0] > 0.001f) ? p.scale[0] : 0.15f;
            float sy = (p.scale != null && p.scale.Length > 1 && p.scale[1] > 0.001f) ? p.scale[1] : sx;
            float sz = (p.scale != null && p.scale.Length > 2 && p.scale[2] > 0.001f) ? p.scale[2] : sx;
            go.transform.localScale = new Vector3(sx, sy, sz);
            if (IsWalkableStaticKey(p.modelKey))
            {
                var mfs = go.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < mfs.Length; i++)
                {
                    var mf = mfs[i];
                    if (mf == null || mf.sharedMesh == null || mf.gameObject.GetComponent<Collider>() != null) continue;
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.convex = false;
                    mc.sharedMesh = mf.sharedMesh;
                    mf.gameObject.AddComponent<WalkableSurface>();
                    _walkableSpawnDirty = true;
                }
            }
            // Run #46 Part 2: Optional soft shadows ONLY on major buildings in High graphics quality (OFF on Low/Med!)
            bool isMajor = IsMajorBuildingKey(p.modelKey);
            if (isMajor) _majorBuildingIndices.Add(idx);
            bool castSh = _shadowsEnabled && isMajor;
            var rends = go.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < rends.Length; r++)
            {
                if (rends[r] == null) continue;
                rends[r].shadowCastingMode = castSh ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                rends[r].receiveShadows = castSh;
            }
            go.SetActive(true);
            _activeStatics[idx] = go;
        }

        private async Task LoadZoneCollidersAsync(string zKey)
        {
            _colBuckets.Clear();
            _loadedColliderCount = 0;
            string colPath = zKey.Contains("donwhang") ? "data/donwhang_colliders_v41.json" : "data/jangan_colliders_v41.json";
            try
            {
                var pack = await _cache.LoadJsonAsync<ObstaclePackDto>(colPath);
                if (pack?.boxes == null) return;
                for (int i = 0; i < pack.boxes.Length; i++)
                {
                    var b = pack.boxes[i];
                    if (b == null || b.hx <= 0.05f || b.hz <= 0.05f) continue;
                    float r = Mathf.Sqrt(b.hx * b.hx + b.hz * b.hz) + 1.5f;
                    int x0 = Mathf.FloorToInt((b.x - r) / ColBucketSize);
                    int x1 = Mathf.FloorToInt((b.x + r) / ColBucketSize);
                    int z0 = Mathf.FloorToInt((b.z - r) / ColBucketSize);
                    int z1 = Mathf.FloorToInt((b.z + r) / ColBucketSize);
                    for (int gz = z0; gz <= z1; gz++)
                        for (int gx = x0; gx <= x1; gx++)
                        {
                            var key = new Vector2Int(gx, gz);
                            if (!_colBuckets.TryGetValue(key, out var list))
                            {
                                list = new List<ObstacleBoxDto>(4);
                                _colBuckets[key] = list;
                            }
                            list.Add(b);
                        }
                }
                _loadedColliderCount = pack.boxes.Length;
                Debug.Log($"[JanganWorldLoader] Loaded {_loadedColliderCount} solid OBB colliders for {zKey}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JanganWorldLoader] Collider load warning ({colPath}): {ex.Message}");
            }
        }

        /// <summary>
        /// Smooth circle-vs-OBB slide resolution so players glide cleanly along walls, buildings, fences & statues
        /// without ghost-walking inside or getting stuck (Run #41).
        /// </summary>
        public Vector3 ResolveSolidCollision(Vector3 fromPos, Vector3 desiredPos, float radius = 0.45f)
        {
            if (_colBuckets.Count == 0) return desiredPos;
            float px = desiredPos.x, pz = desiredPos.z;
            for (int iter = 0; iter < 3; iter++)
            {
                var key = new Vector2Int(Mathf.FloorToInt(px / ColBucketSize), Mathf.FloorToInt(pz / ColBucketSize));
                if (!_colBuckets.TryGetValue(key, out var list)) break;
                bool pushed = false;
                for (int i = 0; i < list.Count; i++)
                {
                    var b = list[i];
                    float dx = px - b.x, dz = pz - b.z;
                    float lx = dx * b.c - dz * b.s;
                    float lz = dx * b.s + dz * b.c;
                    float cx = Mathf.Clamp(lx, -b.hx, b.hx);
                    float cz = Mathf.Clamp(lz, -b.hz, b.hz);
                    float ex = lx - cx, ez = lz - cz;
                    float dSq = ex * ex + ez * ez;
                    if (dSq >= radius * radius) continue;

                    float outLx, outLz;
                    if (dSq > 1e-6f)
                    {
                        float d = Mathf.Sqrt(dSq);
                        float push = radius - d;
                        outLx = lx + (ex / d) * push;
                        outLz = lz + (ez / d) * push;
                    }
                    else
                    {
                        float penX = b.hx - Mathf.Abs(lx);
                        float penZ = b.hz - Mathf.Abs(lz);
                        outLx = penX < penZ ? (lx >= 0f ? 1f : -1f) * (b.hx + radius) : lx;
                        outLz = penX < penZ ? lz : (lz >= 0f ? 1f : -1f) * (b.hz + radius);
                    }
                    px = b.x + outLx * b.c + outLz * b.s;
                    pz = b.z - outLx * b.s + outLz * b.c;
                    pushed = true;
                }
                if (!pushed) break;
            }
            return new Vector3(px, desiredPos.y, pz);
        }

        public Vector3 PushOutIfInsideObstacle(Vector3 pos, float radius = 0.45f)
        {
            return ResolveSolidCollision(pos, pos, radius);
        }

        private static bool IsWalkableStaticKey(string modelKey)
        {
            if (string.IsNullOrEmpty(modelKey)) return false;
            string low = modelKey.ToLowerInvariant();
            // Run #46 Part 3: Exclude props/crates BEFORE walkable keywords so players cannot climb on crates near Storage-Keeper Paedo
            if (low.Contains("crate") || low.Contains("box") || low.Contains("barrel") || low.Contains("cart") ||
                low.Contains("jar") || low.Contains("pot") || low.Contains("sack") || low.Contains("chest") ||
                low.Contains("tree") || low.Contains("bush") || low.Contains("grass") || low.Contains("flower") ||
                low.Contains("lantern") || low.Contains("banner") || low.Contains("flag") || low.Contains("weed"))
                return false;
            return low.Contains("stair") || low.Contains("step") || low.Contains("bridge") || low.Contains("_brid") ||
                   low.Contains("_brg") || low.Contains("gate") || low.Contains("plaza") || low.Contains("floor") ||
                   low.Contains("road") || low.Contains("palace") || low.Contains("ramp") || low.Contains("terrace") ||
                   low.Contains("court") || low.Contains("pier") || low.Contains("dock") || low.Contains("ferry") ||
                   low.Contains("platform") || low.Contains("wall") || low.Contains("bld_ch") || low.Contains("bld_w_cd") ||
                   low.Contains("b_center") || low.Contains("enter") || low.Contains("jangan") || low.Contains("ch_house") ||
                   low.Contains("fort") || low.Contains("tower");
        }

        #endregion

        #region Safe Built-in RP Material Helpers

        private async Task LoadSouthGateLightmapAsync()
        {
            if (_cache == null) return;
            if (_southGateLightmapTex != null) { Destroy(_southGateLightmapTex); _southGateLightmapTex = null; }
            try
            {
                byte[] lmBytes = await _cache.LoadBytesAsync("lightmaps/97_168.jpg");
                if (lmBytes == null || lmBytes.Length == 0) return;
                var tex = new Texture2D(2, 2, TextureFormat.RGB24, true)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    anisoLevel = 4
                };
                if (tex.LoadImage(lmBytes, false))
                {
                    tex.Apply(true, true);
                    _southGateLightmapTex = tex;
                }
                else Destroy(tex);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JanganWorldLoader] South Gate lightmap load error: {ex.Message}");
            }
        }

        private void ApplySouthGateLightmap(Material mat, int startX, int startZ, int cellsX, int cellsZ)
        {
            if (mat == null) return;
            if (_southGateLightmapTex == null)
            {
                if (mat.HasProperty(PropUseLightmap)) mat.SetFloat(PropUseLightmap, 0f);
                return;
            }
            float x0 = _originX + startX * _cellSizeU;
            float z0 = _originZ + startZ * _cellSizeU;
            float x1 = x0 + cellsX * _cellSizeU;
            float z1 = z0 + cellsZ * _cellSizeU;
            bool overlaps = x1 > SgLmX0 && x0 < (SgLmX0 + SgLmSize) && z1 > SgLmZ0 && z0 < (SgLmZ0 + SgLmSize);
            if (!overlaps)
            {
                if (mat.HasProperty(PropUseLightmap)) mat.SetFloat(PropUseLightmap, 0f);
                return;
            }
            if (mat.HasProperty(PropLightmapTex)) mat.SetTexture(PropLightmapTex, _southGateLightmapTex);
            if (mat.HasProperty(PropLightmapRect)) mat.SetVector(PropLightmapRect, new Vector4(SgLmX0, SgLmZ0, 1f / SgLmSize, 1f / SgLmSize));
            if (mat.HasProperty(PropUseLightmap)) mat.SetFloat(PropUseLightmap, 1f);
        }

        private static Material CreateTerrainMaterial(Texture2D mainTex)
        {
            if (_safeTerrainShader == null)
                _safeTerrainShader = Shader.Find("Elsaidy/SroTerrainDetail") ?? Shader.Find("Mobile/Diffuse") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Unlit/Color");

            var mat = new UnityEngine.Material(_safeTerrainShader);
            if (mainTex != null)
                mat.mainTexture = mainTex;
            if (mat.HasProperty("_Cutoff"))
                mat.SetFloat("_Cutoff", 0f);
            return mat;
        }

        /// <summary>
        /// Fallback sanitizer for materials loaded outside AndroidSafeMaterialGenerator.
        /// Preserves albedo textures across all glTF/Built-in property names.
        /// </summary>
        public static void SanitizeGltfMaterials(GameObject root)
        {
            if (root == null) return;
            if (_safeTexturedShader == null)
                _safeTexturedShader = Shader.Find("Mobile/Diffuse") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Unlit/Color");
            if (_safeUnlitColorShader == null)
                _safeUnlitColorShader = Shader.Find("Unlit/Color") ?? Shader.Find("Mobile/Diffuse");

            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                var mats = r.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;

                var newMats = new UnityEngine.Material[mats.Length];
                for (int m = 0; m < mats.Length; m++)
                {
                    UnityEngine.Material src = mats[m];
                    Texture tex = null;
                    Color tint = Color.white;
                    Vector2 texScale = Vector2.one;
                    Vector2 texOffset = Vector2.zero;

                    if (src != null)
                    {
                        if (src.HasProperty("_BaseMap")) tex = src.GetTexture("_BaseMap");
                        if (tex == null && src.HasProperty("baseColorTexture")) tex = src.GetTexture("baseColorTexture");
                        if (tex == null && src.HasProperty("_MainTex")) tex = src.GetTexture("_MainTex");
                        if (tex == null && src.mainTexture != null) tex = src.mainTexture;

                        if (src.HasProperty("_BaseColor")) tint = src.GetColor("_BaseColor");
                        else if (src.HasProperty("baseColorFactor")) tint = src.GetColor("baseColorFactor");
                        else if (src.HasProperty("_Color")) tint = src.GetColor("_Color");

                        if (src.HasProperty("_MainTex"))
                        {
                            texScale = src.GetTextureScale("_MainTex");
                            texOffset = src.GetTextureOffset("_MainTex");
                        }
                    }

                    Shader chosen = tex != null ? _safeTexturedShader : _safeUnlitColorShader;
                    var dst = new UnityEngine.Material(chosen);
                    if (tex != null)
                    {
                        dst.mainTexture = tex;
                        dst.mainTextureScale = texScale;
                        dst.mainTextureOffset = texOffset;
                    }
                    if (dst.HasProperty("_Color"))
                        dst.color = tint;

                    newMats[m] = dst;
                }
                r.sharedMaterials = newMats;
            }
        }

        #endregion
    }
}
