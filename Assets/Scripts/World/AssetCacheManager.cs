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
    [Serializable]
    public class PackInfoDto
    {
        public string id;
        public string name;
        public string description;
        public string url;
        public long sizeBytes;
        public int fileCount;
        public int version;
        public bool required;
    }

    [Serializable]
    public class PatchInfoDto
    {
        public string id;
        public string name;
        public string description;
        public string url;
        public long sizeBytes;
        public int fileCount;
        public int version;
        public string stamp;
        public bool required;
    }

    [Serializable]
    public class PacksManifestDto
    {
        public int version;
        public PackInfoDto[] packs;
        public PatchInfoDto[] patches;
    }

    /// <summary>
    /// Persistent local disk cache at Application.persistentDataPath/sro_cache/.
    /// Supports versioned ZIP resource packs (packs.json -> background Task.Run extraction)
    /// plus transparent single-file fallback downloads from https://hag.elsaidy.org/assets/...
    /// </summary>
    public class AssetCacheManager : MonoBehaviour
    {
        private const int DefaultRetries = 2;
        private const int TimeoutSeconds = 30;
        private const int PackTimeoutSeconds = 600;

        public string CacheRoot { get; private set; }
        public PacksManifestDto LastManifest { get; private set; }
        public string PacksManifestUrl => $"{ProtocolConfig.AssetsBaseUrl.TrimEnd('/')}/packs/packs.json";

        private readonly Dictionary<string, Task<string>> _inFlight = new Dictionary<string, Task<string>>();
        private readonly HashSet<string> _knownMissing = new HashSet<string>();
        private readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Task<Sprite>> _spriteLoads = new Dictionary<string, Task<Sprite>>();
        private readonly HashSet<string> _activePackDownloads = new HashSet<string>();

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

        public bool IsPackInstalled(string packId)
        {
            return !string.IsNullOrEmpty(packId) && HasStamp($"{packId}.done");
        }

        public bool IsPatchInstalled(PatchInfoDto patch)
        {
            if (patch == null) return true;
            string st = !string.IsNullOrEmpty(patch.stamp) ? patch.stamp : $"{patch.id}.done";
            return HasStamp(st);
        }

        public async Task<T> LoadJsonAsync<T>(string relativeAssetPath) where T : class
        {
            string json = await LoadTextAsync(relativeAssetPath);
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<T>(json); }
            catch { return null; }
        }

        public bool HasAnyBasePackInstalled()
        {
            return HasStamp("jangan_full_v5.done") || HasStamp("jangan_full_v4.done") || HasStamp("jangan_full_v3.done") || HasStamp("jangan_full_v2.done");
        }

        public string GetInstalledBasePackLabel()
        {
            if (HasStamp("jangan_full_v5.done")) return "Jangan Full Pack v5";
            if (HasStamp("jangan_full_v4.done")) return "Jangan Full Pack v4";
            if (HasStamp("jangan_full_v3.done")) return "Jangan Full Pack v3";
            if (HasStamp("jangan_full_v2.done")) return "Jangan Full Pack v2";
            if (HasStamp("jangan_core_v3.done")) return "Jangan Core Pack v3 (Lite)";
            return "None";
        }

        public async Task<Sprite> LoadNineSliceSpriteAsync(string relativeAssetPath, Vector4 border)
        {
            if (string.IsNullOrEmpty(relativeAssetPath)) return null;
            string cacheKey = $"{relativeAssetPath}#9s";
            if (_spriteCache.TryGetValue(cacheKey, out var cached) && cached != null)
                return cached;

            string localPath = await EnsureFileAsync(relativeAssetPath);
            if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath)) return null;
            try
            {
                byte[] bytes = await Task.Run(() => File.ReadAllBytes(localPath));
                if (bytes == null || bytes.Length == 0) return null;
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                if (!tex.LoadImage(bytes, false)) { Destroy(tex); return null; }
                tex.Apply(false, true);
                var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f),
                    100f, 0, SpriteMeshType.FullRect, border);
                _spriteCache[cacheKey] = sp;
                return sp;
            }
            catch
            {
                return null;
            }
        }

        public async Task<bool> DownloadDeltaPatchAsync(
            PatchInfoDto patch,
            Action<float, string> onProgress = null,
            Func<bool> isCancelled = null)
        {
            EnsureRoot();
            if (patch == null || string.IsNullOrEmpty(patch.id) || string.IsNullOrEmpty(patch.url))
                return false;
            if (_activePackDownloads.Contains(patch.id))
                return false;

            _activePackDownloads.Add(patch.id);
            string tmpZip = Path.Combine(CacheRoot, $"{patch.id}.zip.tmp");
            try
            {
                if (!Directory.Exists(CacheRoot))
                    Directory.CreateDirectory(CacheRoot);

                float totalKb = Mathf.Max(1f, patch.sizeBytes / 1024f);
                onProgress?.Invoke(0.05f, $"Downloading {patch.name} ({totalKb:F0} KB)...");

                using (var req = new UnityWebRequest(patch.url, UnityWebRequest.kHttpVerbGET))
                {
                    req.downloadHandler = new DownloadHandlerFile(tmpZip) { removeFileOnAbort = true };
                    req.timeout = 120;
                    var op = req.SendWebRequest();
                    while (!op.isDone)
                    {
                        if (isCancelled != null && isCancelled()) { req.Abort(); return false; }
                        float dl = Mathf.Clamp01(req.downloadProgress);
                        onProgress?.Invoke(dl * 0.65f, $"Patching {patch.name}... {dl * 100f:F0}%");
                        await Task.Yield();
                    }
                    if (req.result != UnityWebRequest.Result.Success || req.responseCode < 200 || req.responseCode >= 300)
                    {
                        onProgress?.Invoke(0f, $"Patch failed: {req.error}");
                        return false;
                    }
                }

                string extractError = null;
                string rootFull = Path.GetFullPath(CacheRoot);
                if (!rootFull.EndsWith(Path.DirectorySeparatorChar.ToString()))
                    rootFull += Path.DirectorySeparatorChar;
                string cacheRootCopy = CacheRoot;
                int done = 0;

                await Task.Run(() =>
                {
                    try
                    {
                        using (var archive = ZipFile.OpenRead(tmpZip))
                        {
                            for (int i = 0; i < archive.Entries.Count; i++)
                            {
                                var entry = archive.Entries[i];
                                if (string.IsNullOrEmpty(entry.Name) || entry.FullName.EndsWith("/") || entry.FullName.EndsWith("\\"))
                                    continue;
                                string rel = CleanRelative(entry.FullName);
                                if (string.IsNullOrEmpty(rel)) continue;
                                string destPath = Path.Combine(cacheRootCopy, rel.Replace('/', Path.DirectorySeparatorChar));
                                string destFull = Path.GetFullPath(destPath);
                                if (!destFull.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase)) continue;
                                string dir = Path.GetDirectoryName(destFull);
                                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                                entry.ExtractToFile(destFull, true);
                                done++;
                            }
                        }
                    }
                    catch (Exception ex) { extractError = ex.Message; }
                });

                if (!string.IsNullOrEmpty(extractError))
                {
                    onProgress?.Invoke(0f, $"Patch extract error: {extractError}");
                    return false;
                }

                _spriteCache.Clear();
                _knownMissing.Clear();
                string st = !string.IsNullOrEmpty(patch.stamp) ? patch.stamp : $"{patch.id}.done";
                WriteStamp(st);
                onProgress?.Invoke(1f, $"{patch.name} installed ({done} files)!");
                return true;
            }
            catch (Exception ex)
            {
                onProgress?.Invoke(0f, $"Patch error: {ex.Message}");
                return false;
            }
            finally
            {
                _activePackDownloads.Remove(patch.id);
                try { if (File.Exists(tmpZip)) File.Delete(tmpZip); } catch { }
            }
        }

        public long GetTotalCacheBytes()
        {
            EnsureRoot();
            try
            {
                if (!Directory.Exists(CacheRoot)) return 0;
                long total = 0;
                foreach (string f in Directory.EnumerateFiles(CacheRoot, "*", SearchOption.AllDirectories))
                {
                    try { total += new FileInfo(f).Length; } catch { }
                }
                return total;
            }
            catch
            {
                return 0;
            }
        }

        public async Task<PacksManifestDto> FetchPacksManifestAsync(bool forceRefresh = false)
        {
            if (!forceRefresh && LastManifest != null && LastManifest.packs != null && LastManifest.packs.Length > 0)
                return LastManifest;

            try
            {
                using (var req = UnityWebRequest.Get(PacksManifestUrl))
                {
                    req.timeout = 15;
                    var op = req.SendWebRequest();
                    while (!op.isDone) await Task.Yield();
                    if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(req.downloadHandler.text))
                    {
                        var dto = JsonUtility.FromJson<PacksManifestDto>(req.downloadHandler.text);
                        if (dto != null && dto.packs != null && dto.packs.Length > 0)
                        {
                            LastManifest = dto;
                            return dto;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AssetCacheManager] FetchPacksManifestAsync error: {ex.Message}");
            }
            return null;
        }

        public async Task<bool> DownloadPackAsync(
            string packId,
            Action<float, string> onProgress = null,
            Func<bool> isCancelled = null)
        {
            EnsureRoot();
            if (string.IsNullOrEmpty(packId) || _activePackDownloads.Contains(packId))
                return false;

            PacksManifestDto manifest = await FetchPacksManifestAsync(false);
            PackInfoDto pack = null;
            if (manifest != null && manifest.packs != null)
            {
                for (int i = 0; i < manifest.packs.Length; i++)
                {
                    if (manifest.packs[i] != null && string.Equals(manifest.packs[i].id, packId, StringComparison.OrdinalIgnoreCase))
                    {
                        pack = manifest.packs[i];
                        break;
                    }
                }
            }
            if (pack == null || string.IsNullOrEmpty(pack.url))
            {
                Debug.LogWarning($"[AssetCacheManager] Pack not found in manifest: {packId}");
                return false;
            }

            _activePackDownloads.Add(packId);
            string tmpZip = Path.Combine(CacheRoot, $"{packId}.zip.tmp");
            try
            {
                if (!Directory.Exists(CacheRoot))
                    Directory.CreateDirectory(CacheRoot);

                float totalMb = Mathf.Max(0.1f, pack.sizeBytes / (1024f * 1024f));
                onProgress?.Invoke(0.01f, $"Downloading {pack.name} (0.0 / {totalMb:F1} MB)...");

                // Stream straight to disk (low mobile RAM even for 288 MB HD pack)
                using (var req = new UnityWebRequest(pack.url, UnityWebRequest.kHttpVerbGET))
                {
                    req.downloadHandler = new DownloadHandlerFile(tmpZip) { removeFileOnAbort = true };
                    req.timeout = PackTimeoutSeconds;
                    var op = req.SendWebRequest();
                    while (!op.isDone)
                    {
                        if (isCancelled != null && isCancelled())
                        {
                            req.Abort();
                            return false;
                        }
                        float dl = Mathf.Clamp01(req.downloadProgress);
                        float gotMb = dl * totalMb;
                        onProgress?.Invoke(dl * 0.74f, $"Downloading {pack.name}... {gotMb:F1} / {totalMb:F1} MB");
                        await Task.Yield();
                    }

                    if (req.result != UnityWebRequest.Result.Success || req.responseCode < 200 || req.responseCode >= 300)
                    {
                        Debug.LogWarning($"[AssetCacheManager] Pack download failed ({req.responseCode}): {req.error}");
                        onProgress?.Invoke(0f, $"Download failed: {req.error}");
                        return false;
                    }
                }

                if (isCancelled != null && isCancelled())
                    return false;

                // Extract zip off the main thread (zero UI freeze!)
                int extractedCount = 0;
                int totalEntries = Mathf.Max(1, pack.fileCount);
                string extractError = null;
                string rootFull = Path.GetFullPath(CacheRoot);
                if (!rootFull.EndsWith(Path.DirectorySeparatorChar.ToString()))
                    rootFull += Path.DirectorySeparatorChar;
                string cacheRootCopy = CacheRoot;

                Task extractTask = Task.Run(() =>
                {
                    try
                    {
                        using (var archive = ZipFile.OpenRead(tmpZip))
                        {
                            int count = archive.Entries.Count;
                            if (count > 0) System.Threading.Interlocked.Exchange(ref totalEntries, count);

                            for (int i = 0; i < count; i++)
                            {
                                var entry = archive.Entries[i];
                                if (string.IsNullOrEmpty(entry.Name) || entry.FullName.EndsWith("/") || entry.FullName.EndsWith("\\"))
                                    continue;

                                string rel = CleanRelative(entry.FullName);
                                if (string.IsNullOrEmpty(rel)) continue;

                                string destPath = Path.Combine(cacheRootCopy, rel.Replace('/', Path.DirectorySeparatorChar));
                                string destFull = Path.GetFullPath(destPath);
                                if (!destFull.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
                                    continue; // zip-slip safety check

                                string dir = Path.GetDirectoryName(destFull);
                                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                                    Directory.CreateDirectory(dir);

                                entry.ExtractToFile(destFull, true);
                                System.Threading.Interlocked.Increment(ref extractedCount);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        extractError = ex.Message;
                    }
                });

                while (!extractTask.IsCompleted)
                {
                    int done = System.Threading.Volatile.Read(ref extractedCount);
                    int tot = Mathf.Max(1, System.Threading.Volatile.Read(ref totalEntries));
                    float ep = Mathf.Clamp01((float)done / tot);
                    onProgress?.Invoke(0.75f + ep * 0.24f, $"Extracting {pack.name}... {done} / {tot} files");
                    await Task.Yield();
                }

                await extractTask;
                if (!string.IsNullOrEmpty(extractError))
                {
                    Debug.LogWarning($"[AssetCacheManager] Pack extract failed ({packId}): {extractError}");
                    onProgress?.Invoke(0f, $"Extract failed: {extractError}");
                    return false;
                }

                _knownMissing.Clear();
                WriteStamp($"{packId}.done");
                onProgress?.Invoke(1f, $"{pack.name} installed!");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AssetCacheManager] DownloadPackAsync exception ({packId}): {ex.Message}");
                onProgress?.Invoke(0f, $"Error: {ex.Message}");
                return false;
            }
            finally
            {
                _activePackDownloads.Remove(packId);
                try { if (File.Exists(tmpZip)) File.Delete(tmpZip); } catch { }
            }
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
