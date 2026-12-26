using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Elsaidy.Sro.World;
using UnityEngine;

namespace Elsaidy.Sro.UI
{
    [Serializable]
    public class ResInfoSpriteEntryDto
    {
        public string id;
        public string path;
        public int w;
        public int h;
        public int[] border;
        public bool nineSlice;
        public string source;
        public string resinfoFile;
        public string category;
        public string role;
        public int touchMinPx;
    }

    [Serializable]
    public class ResInfoScreenEntryDto
    {
        public string screen;
        public string[] resinfo;
        public string[] sprites;
        public string unity;
    }

    [Serializable]
    public class ResInfoSkinManifestDto
    {
        public int version;
        public string stamp;
        public int resinfoCount;
        public int uniqueDdjRefs;
        public int matchedPngRefs;
        public int touchMinPx;
        public int spriteCount;
        public int screenCount;
        public ResInfoSpriteEntryDto[] sprites;
        public ResInfoScreenEntryDto[] screens;
    }

    /// <summary>
    /// Run #43 Authentic Silkroad ResInfo &amp; Media/interface UI Skin Loader.
    /// Reads data/resinfo_skin_manifest_v43.json from local CDN cache and builds cached
    /// 9-sliced Unity Sprites using exact (left, bottom, right, top) borders so every frame,
    /// button, tab, and loading bar scales crisply to mobile touch sizes with zero distortion.
    /// ZERO LayoutGroup, ContentSizeFitter, ScrollRect, Mask, or RectMask2D usage.
    /// </summary>
    public static class ResInfoSkinLoader
    {
        public const string ManifestAssetPath = "data/resinfo_skin_manifest_v43.json";
        public const string ManifestV45AssetPath = "data/resinfo_skin_manifest_v45.json";
        public const string ManifestLoginV48AssetPath = "data/login_skin_manifest_v48.json";
        public const string LoginV48StampName = "vsro_login_ui_v48.done";
        public const float DefaultSlicePpuMult = 0.40f;

        public static bool IsLoaded { get; private set; }
        public static bool IsV45Loaded { get; private set; }
        public static bool IsLoginV48Loaded { get; private set; }
        public static int SpriteCount => _sprites.Count;
        public static int ScreenCount => Manifest?.screens != null ? Manifest.screens.Length : 0;
        public static int MinTouchPx => Manifest != null && Manifest.touchMinPx > 0 ? Manifest.touchMinPx : 48;
        public static ResInfoSkinManifestDto Manifest { get; private set; }

        private static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, ResInfoSpriteEntryDto> _entries = new Dictionary<string, ResInfoSpriteEntryDto>(StringComparer.OrdinalIgnoreCase);
        private static bool _loading;

        public static Sprite TryGet(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return _sprites.TryGetValue(id, out var sp) ? sp : null;
        }

        public static Sprite Get(string id, Sprite fallback = null)
        {
            var sp = TryGet(id);
            return sp != null ? sp : fallback;
        }

        public static int GetTouchMinPx(string id)
        {
            if (!string.IsNullOrEmpty(id) && _entries.TryGetValue(id, out var e) && e.touchMinPx > 0)
                return e.touchMinPx;
            return MinTouchPx;
        }

        public static async Task<bool> EnsureLoadedLoginV48Async(AssetCacheManager cache, bool forceReload = false)
        {
            if (cache == null) return false;
            if (IsLoginV48Loaded && !forceReload) return true;
            try
            {
                string json = await cache.LoadTextAsync(ManifestLoginV48AssetPath);
                if (string.IsNullOrEmpty(json)) return false;
                var dto = JsonUtility.FromJson<ResInfoSkinManifestDto>(json);
                if (dto == null || dto.sprites == null || dto.sprites.Length == 0) return false;

                int loaded = 0;
                for (int i = 0; i < dto.sprites.Length; i++)
                {
                    var entry = dto.sprites[i];
                    if (entry == null || string.IsNullOrEmpty(entry.id) || string.IsNullOrEmpty(entry.path)) continue;
                    string localPath = await cache.EnsureFileAsync(entry.path);
                    if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath)) continue;
                    byte[] bytes = await Task.Run(() => File.ReadAllBytes(localPath));
                    if (bytes == null || bytes.Length == 0) continue;

                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                    {
                        wrapMode = TextureWrapMode.Clamp,
                        filterMode = FilterMode.Bilinear
                    };
                    if (!tex.LoadImage(bytes, false)) { UnityEngine.Object.Destroy(tex); continue; }

                    Vector4 border = Vector4.zero;
                    if (entry.border != null && entry.border.Length >= 4)
                    {
                        float maxX = Mathf.Max(0f, tex.width * 0.5f - 1f);
                        float maxY = Mathf.Max(0f, tex.height * 0.5f - 1f);
                        border = new Vector4(
                            Mathf.Clamp(entry.border[0], 0f, maxX),
                            Mathf.Clamp(entry.border[1], 0f, maxY),
                            Mathf.Clamp(entry.border[2], 0f, maxX),
                            Mathf.Clamp(entry.border[3], 0f, maxY));
                    }
                    var sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, border);
                    sp.name = "LoginV48_" + entry.id;
                    _sprites[entry.id] = sp;
                    _entries[entry.id] = entry;
                    loaded++;
                }
                IsLoginV48Loaded = loaded > 0;
                Debug.Log($"[ResInfoSkinLoader] Loaded {loaded}/{dto.sprites.Length} authentic pstitle.txt v48 Login sprites.");
                return IsLoginV48Loaded;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ResInfoSkinLoader] Login v48 load warning: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Wires all 4 authentic vSRO button states (Normal, Hover/Focus, Pressed, Disabled) via Unity SpriteSwap.
        /// Note: selectedSprite reuses hover/focus so touch feedback remains crisp across mobile input devices.
        /// </summary>
        public static void Apply4StateButton(UnityEngine.UI.Button btn, Sprite normal, Sprite hover, Sprite pressed, Sprite disabled, bool sliced = true, float ppuMult = DefaultSlicePpuMult)
        {
            if (btn == null || normal == null) return;
            var img = btn.GetComponent<UnityEngine.UI.Image>();
            if (img != null)
            {
                img.sprite = normal;
                img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                if (sliced) img.pixelsPerUnitMultiplier = ppuMult;
                img.color = Color.white;
            }
            btn.targetGraphic = img;
            btn.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;
            var st = btn.spriteState;
            st.highlightedSprite = hover != null ? hover : normal;
            st.selectedSprite = hover != null ? hover : normal;
            st.pressedSprite = pressed != null ? pressed : (hover != null ? hover : normal);
            st.disabledSprite = disabled != null ? disabled : normal;
            btn.spriteState = st;
        }

        public static async Task<bool> EnsureLoadedV45Async(AssetCacheManager cache, bool forceReload = false)
        {
            if (cache == null) return false;
            if (IsV45Loaded && !forceReload) return true;
            try
            {
                string json = await cache.LoadTextAsync(ManifestV45AssetPath);
                if (string.IsNullOrEmpty(json)) return false;
                var dto = JsonUtility.FromJson<ResInfoSkinManifestDto>(json);
                if (dto == null || dto.sprites == null || dto.sprites.Length == 0) return false;

                int loaded = 0;
                for (int i = 0; i < dto.sprites.Length; i++)
                {
                    var entry = dto.sprites[i];
                    if (entry == null || string.IsNullOrEmpty(entry.id) || string.IsNullOrEmpty(entry.path)) continue;
                    string localPath = await cache.EnsureFileAsync(entry.path);
                    if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath)) continue;
                    byte[] bytes = await Task.Run(() => File.ReadAllBytes(localPath));
                    if (bytes == null || bytes.Length == 0) continue;

                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                    {
                        wrapMode = TextureWrapMode.Clamp,
                        filterMode = FilterMode.Bilinear
                    };
                    if (!tex.LoadImage(bytes, false)) { UnityEngine.Object.Destroy(tex); continue; }

                    Vector4 border = Vector4.zero;
                    if (entry.border != null && entry.border.Length >= 4)
                    {
                        float maxX = Mathf.Max(0f, tex.width * 0.5f - 1f);
                        float maxY = Mathf.Max(0f, tex.height * 0.5f - 1f);
                        border = new Vector4(
                            Mathf.Clamp(entry.border[0], 0f, maxX),
                            Mathf.Clamp(entry.border[1], 0f, maxY),
                            Mathf.Clamp(entry.border[2], 0f, maxX),
                            Mathf.Clamp(entry.border[3], 0f, maxY));
                    }
                    var sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, border);
                    sp.name = "ResInfoV45_" + entry.id;
                    _sprites[entry.id] = sp;
                    _entries[entry.id] = entry;
                    loaded++;
                }
                IsV45Loaded = loaded > 0;
                if (IsV45Loaded) IsLoaded = true;
                Debug.Log($"[ResInfoSkinLoader] Loaded {loaded}/{dto.sprites.Length} bold v45 Silkroad UI sprites (ppuMult={DefaultSlicePpuMult:0.00}).");
                return IsV45Loaded;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ResInfoSkinLoader] v45 load warning: {ex.Message}");
                return false;
            }
        }

        public static async Task<bool> EnsureLoadedAsync(AssetCacheManager cache, bool forceReload = false)
        {
            if (cache == null) return false;
            if (IsLoaded && !forceReload && _sprites.Count > 0) return true;
            if (_loading && !forceReload) return false;
            _loading = true;
            try
            {
                string json = await cache.LoadTextAsync(ManifestAssetPath);
                if (string.IsNullOrEmpty(json)) return false;

                var dto = JsonUtility.FromJson<ResInfoSkinManifestDto>(json);
                if (dto == null || dto.sprites == null || dto.sprites.Length == 0) return false;

                Manifest = dto;
                if (forceReload)
                {
                    _sprites.Clear();
                    _entries.Clear();
                }

                int loaded = 0;
                for (int i = 0; i < dto.sprites.Length; i++)
                {
                    var entry = dto.sprites[i];
                    if (entry == null || string.IsNullOrEmpty(entry.id) || string.IsNullOrEmpty(entry.path))
                        continue;
                    _entries[entry.id] = entry;
                    if (!forceReload && _sprites.TryGetValue(entry.id, out var existing) && existing != null)
                    {
                        loaded++;
                        continue;
                    }

                    string localPath = await cache.EnsureFileAsync(entry.path);
                    if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath))
                        continue;

                    byte[] bytes = await Task.Run(() => File.ReadAllBytes(localPath));
                    if (bytes == null || bytes.Length == 0) continue;

                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                    {
                        wrapMode = TextureWrapMode.Clamp,
                        filterMode = FilterMode.Bilinear
                    };
                    if (!tex.LoadImage(bytes, false))
                    {
                        UnityEngine.Object.Destroy(tex);
                        continue;
                    }

                    Vector4 border = Vector4.zero;
                    if (entry.border != null && entry.border.Length >= 4)
                    {
                        float maxX = Mathf.Max(0f, tex.width * 0.5f - 1f);
                        float maxY = Mathf.Max(0f, tex.height * 0.5f - 1f);
                        border = new Vector4(
                            Mathf.Clamp(entry.border[0], 0f, maxX),
                            Mathf.Clamp(entry.border[1], 0f, maxY),
                            Mathf.Clamp(entry.border[2], 0f, maxX),
                            Mathf.Clamp(entry.border[3], 0f, maxY));
                    }

                    var sp = Sprite.Create(
                        tex,
                        new Rect(0f, 0f, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f),
                        100f,
                        0u,
                        SpriteMeshType.FullRect,
                        border);
                    sp.name = "ResInfo_" + entry.id;
                    _sprites[entry.id] = sp;
                    loaded++;
                }

                IsLoaded = loaded > 0;
                Debug.Log($"[ResInfoSkinLoader] Loaded {loaded}/{dto.sprites.Length} authentic ResInfo sprites across {ScreenCount} screens.");
                return IsLoaded;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ResInfoSkinLoader] Load warning: {ex.Message}");
                return false;
            }
            finally
            {
                _loading = false;
            }
        }
    }
}
