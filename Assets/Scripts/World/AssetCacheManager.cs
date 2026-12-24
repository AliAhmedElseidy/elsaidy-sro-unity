using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using Elsaidy.Sro.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Elsaidy.Sro.World
{
    /// <summary>
    /// Persistent local disk cache at Application.persistentDataPath/sro_cache/.
    /// Downloads assets from https://hag.elsaidy.org/assets/... once, decompresses .gz
    /// when requested, deduplicates concurrent downloads, and serves files from disk afterward.
    /// </summary>
    public class AssetCacheManager : MonoBehaviour
    {
        private const int DefaultRetries = 2;
        private const int TimeoutSeconds = 30;

        public string CacheRoot { get; private set; }

        private readonly Dictionary<string, Task<string>> _inFlight = new Dictionary<string, Task<string>>();
        private readonly HashSet<string> _knownMissing = new HashSet<string>();
        private readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Task<Sprite>> _spriteLoads = new Dictionary<string, Task<Sprite>>();

        private void Awake()
        {
            CacheRoot = Path.Combine(Application.persistentDataPath, "sro_cache");
            try
            {
                if (!Directory.Exists(CacheRoot))
                    Directory.CreateDirectory(CacheRoot);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AssetCacheManager] Failed creating cache root: {ex.Message}");
            }
        }

        public string GetLocalPath(string relativeAssetPath)
        {
            EnsureRoot();
            string clean = CleanRelative(relativeAssetPath);
            return Path.Combine(CacheRoot, clean.Replace('/', Path.DirectorySeparatorChar));
        }

        public bool IsCached(string relativeAssetPath)
        {
            string local = GetLocalPath(relativeAssetPath);
            return File.Exists(local) && new FileInfo(local).Length > 0;
        }

        public long GetCachedSize(string relativeAssetPath)
        {
            string local = GetLocalPath(relativeAssetPath);
            return File.Exists(local) ? new FileInfo(local).Length : 0;
        }

        public bool HasStamp(string stampFileName)
        {
            EnsureRoot();
            return File.Exists(Path.Combine(CacheRoot, stampFileName));
        }

        public void WriteStamp(string stampFileName)
        {
            EnsureRoot();
            try
            {
                if (!Directory.Exists(CacheRoot))
                    Directory.CreateDirectory(CacheRoot);
                File.WriteAllText(Path.Combine(CacheRoot, stampFileName), DateTime.UtcNow.ToString("O"));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AssetCacheManager] WriteStamp error: {ex.Message}");
            }
        }

        public void ClearAllCache()
        {
            EnsureRoot();
            _spriteCache.Clear();
            _knownMissing.Clear();
            try
            {
                if (Directory.Exists(CacheRoot))
                    Directory.Delete(CacheRoot, true);
                Directory.CreateDirectory(CacheRoot);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AssetCacheManager] ClearAllCache error: {ex.Message}");
            }
        }

        public async Task<Sprite> LoadAbsoluteSpriteAsync(string absoluteUrl, string cacheRelativePath)
        {
            string clean = CleanRelative(cacheRelativePath);
            if (_spriteCache.TryGetValue(clean, out var cached) && cached != null)
                return cached;

            string localPath = GetLocalPath(clean);
            if (!File.Exists(localPath) || new FileInfo(localPath).Length == 0)
            {
                string dir = Path.GetDirectoryName(localPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                using (var req = UnityWebRequest.Get(absoluteUrl))
                {
                    req.timeout = TimeoutSeconds;
                    var op = req.SendWebRequest();
                    while (!op.isDone) await Task.Yield();
                    if (req.result == UnityWebRequest.Result.Success && req.downloadHandler.data != null && req.downloadHandler.data.Length > 0)
                    {
                        try { File.WriteAllBytes(localPath, req.downloadHandler.data); } catch { }
                    }
                    else return null;
                }
            }

            try
            {
                byte[] bytes = await Task.Run(() => File.ReadAllBytes(localPath));
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                if (!tex.LoadImage(bytes, false)) { Destroy(tex); return null; }
                var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                _spriteCache[clean] = sp;
                return sp;
            }
            catch { return null; }
        }

        public string GetFileUri(string relativeAssetPath)
        {
            string local = GetLocalPath(relativeAssetPath);
            return new Uri(local).AbsoluteUri;
        }

        /// <summary>
        /// Ensures relativeAssetPath exists locally in sro_cache/ and returns its absolute local file path.
        /// If gzUrlRelative is provided, downloads the .gz version first and decompresses directly to disk.
        /// Returns null on permanent failure.
        /// </summary>
        public Task<string> EnsureFileAsync(
            string relativeAssetPath,
            string gzUrlRelative = null,
            Action<float> onProgress = null,
            int maxRetries = DefaultRetries)
        {
            string clean = CleanRelative(relativeAssetPath);
            if (_knownMissing.Contains(clean))
                return Task.FromResult<string>(null);

            string localPath = GetLocalPath(clean);
            if (File.Exists(localPath) && new FileInfo(localPath).Length > 0)
            {
                onProgress?.Invoke(1f);
                return Task.FromResult(localPath);
            }

            if (_inFlight.TryGetValue(clean, out var existing))
                return existing;

            Task<string> task = DownloadAndCacheAsync(clean, localPath, gzUrlRelative, onProgress, maxRetries);
            _inFlight[clean] = task;
            return task;
        }

        public async Task<byte[]> LoadBytesAsync(
            string relativeAssetPath,
            string gzUrlRelative = null,
            Action<float> onProgress = null)
        {
            string localPath = await EnsureFileAsync(relativeAssetPath, gzUrlRelative, onProgress);
            if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath))
                return null;

            try
            {
                return await Task.Run(() => File.ReadAllBytes(localPath));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AssetCacheManager] Read failed for {relativeAssetPath}: {ex.Message}");
                return null;
            }
        }

        public async Task<string> LoadTextAsync(
            string relativeAssetPath,
            string gzUrlRelative = null,
            Action<float> onProgress = null)
        {
            string localPath = await EnsureFileAsync(relativeAssetPath, gzUrlRelative, onProgress);
            if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath))
                return null;

            try
            {
                return await Task.Run(() => File.ReadAllText(localPath));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AssetCacheManager] ReadText failed for {relativeAssetPath}: {ex.Message}");
                return null;
            }
        }

        public Task<Sprite> LoadSpriteAsync(string relativeAssetPath)
        {
            string clean = CleanRelative(relativeAssetPath);
            if (string.IsNullOrEmpty(clean))
                return Task.FromResult<Sprite>(null);

            if (_spriteCache.TryGetValue(clean, out var cached) && cached != null)
                return Task.FromResult(cached);

            if (_spriteLoads.TryGetValue(clean, out var existing))
                return existing;

            var task = LoadSpriteInternalAsync(clean);
            _spriteLoads[clean] = task;
            return task;
        }

        private async Task<Sprite> LoadSpriteInternalAsync(string cleanRelative)
        {
            try
            {
                byte[] bytes = await LoadBytesAsync(cleanRelative);
                if (bytes == null || bytes.Length == 0)
                    return null;

                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                if (!tex.LoadImage(bytes, false))
                {
                    Destroy(tex);
                    return null;
                }

                var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                _spriteCache[cleanRelative] = sprite;
                return sprite;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AssetCacheManager] Sprite load error ({cleanRelative}): {ex.Message}");
                return null;
            }
            finally
            {
                _spriteLoads.Remove(cleanRelative);
            }
        }

        public async Task<AudioClip> LoadAudioClipAsync(string relativeAssetPath, AudioType audioType = AudioType.OGGVORBIS)
        {
            string localPath = await EnsureFileAsync(relativeAssetPath);
            if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath))
                return null;

            string uri = new Uri(localPath).AbsoluteUri;
            using (var req = UnityWebRequestMultimedia.GetAudioClip(uri, audioType))
            {
                req.timeout = TimeoutSeconds;
                var op = req.SendWebRequest();
                while (!op.isDone)
                    await Task.Yield();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    return DownloadHandlerAudioClip.GetContent(req);
                }

                Debug.LogWarning($"[AssetCacheManager] AudioClip error ({relativeAssetPath}): {req.error}");
                return null;
            }
        }

        public void Invalidate(string relativeAssetPath)
        {
            string local = GetLocalPath(relativeAssetPath);
            try
            {
                if (File.Exists(local))
                    File.Delete(local);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AssetCacheManager] Invalidate error for {relativeAssetPath}: {ex.Message}");
            }
        }

        private async Task<string> DownloadAndCacheAsync(
            string cleanRelative,
            string localPath,
            string gzUrlRelative,
            Action<float> onProgress,
            int maxRetries)
        {
            try
            {
                string dir = Path.GetDirectoryName(localPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                bool useGz = !string.IsNullOrEmpty(gzUrlRelative);
                string downloadRelative = useGz ? CleanRelative(gzUrlRelative) : cleanRelative;
                string url = $"{ProtocolConfig.AssetsBaseUrl.TrimEnd('/')}/{downloadRelative}";

                for (int attempt = 0; attempt <= maxRetries; attempt++)
                {
                    using (var req = UnityWebRequest.Get(url))
                    {
                        req.timeout = TimeoutSeconds;
                        // Prevent intermediary proxies from double-decoding or mangling raw .gz binaries
                        if (useGz)
                            req.SetRequestHeader("Accept-Encoding", "identity");
                        var op = req.SendWebRequest();

                        while (!op.isDone)
                        {
                            onProgress?.Invoke(Mathf.Clamp01(req.downloadProgress));
                            await Task.Yield();
                        }

                        if (req.result == UnityWebRequest.Result.Success && req.responseCode >= 200 && req.responseCode < 300)
                        {
                            byte[] raw = req.downloadHandler.data;
                            if (raw == null || raw.Length == 0)
                                continue;

                            string tmpPath = localPath + ".tmp";
                            bool saved = await Task.Run(() =>
                            {
                                try
                                {
                                    if (useGz && raw.Length >= 2 && raw[0] == 0x1F && raw[1] == 0x8B)
                                    {
                                        using (var ms = new MemoryStream(raw))
                                        using (var gz = new GZipStream(ms, CompressionMode.Decompress))
                                        using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
                                        {
                                            gz.CopyTo(fs);
                                        }
                                    }
                                    else
                                    {
                                        // Server/proxy may have transparently decoded gzip or sent raw bytes
                                        File.WriteAllBytes(tmpPath, raw);
                                    }

                                    if (File.Exists(localPath))
                                        File.Delete(localPath);
                                    File.Move(tmpPath, localPath);
                                    return true;
                                }
                                catch (Exception ex)
                                {
                                    Debug.LogWarning($"[AssetCacheManager] Write error for {cleanRelative}: {ex.Message}");
                                    try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
                                    return false;
                                }
                            });

                            if (saved)
                            {
                                onProgress?.Invoke(1f);
                                return localPath;
                            }
                        }
                        else if (req.responseCode == 404)
                        {
                            // Fallback to non-gz URL if .gz returned 404
                            if (useGz)
                            {
                                useGz = false;
                                url = $"{ProtocolConfig.AssetsBaseUrl.TrimEnd('/')}/{cleanRelative}";
                                continue;
                            }
                            _knownMissing.Add(cleanRelative);
                            Debug.LogWarning($"[AssetCacheManager] 404 not found: {url}");
                            return null;
                        }
                        else
                        {
                            Debug.LogWarning($"[AssetCacheManager] Attempt {attempt + 1} failed ({req.responseCode}) for {url}: {req.error}");
                        }
                    }

                    if (attempt < maxRetries)
                        await Task.Delay(350 * (attempt + 1));
                }

                return null;
            }
            finally
            {
                _inFlight.Remove(cleanRelative);
            }
        }

        private void EnsureRoot()
        {
            if (string.IsNullOrEmpty(CacheRoot))
                CacheRoot = Path.Combine(Application.persistentDataPath, "sro_cache");
        }

        private static string CleanRelative(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;
            string p = path.Replace('\\', '/').TrimStart('/');
            if (p.StartsWith("assets/"))
                p = p.Substring("assets/".Length);
            return p;
        }
    }
}
