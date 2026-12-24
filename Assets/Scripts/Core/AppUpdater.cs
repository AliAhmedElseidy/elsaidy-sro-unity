using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Elsaidy.Sro.Core
{
    [Serializable]
    public class AppVersionDto
    {
        public int versionCode;
        public string versionName;
        public string apkUrl;
        public string notes;
    }

    /// <summary>
    /// In-app APK auto-updater checking GitHub Releases (primary, public repo)
    /// with VPS mirror fallback at hag.elsaidy.org/assets/downloads/app-version.json.
    /// Streams APK to Application.persistentDataPath/update/Elsaidy.apk via DownloadHandlerFile
    /// and invokes Android's package installer via dependency-free UpdateFileProvider
    /// (with safe fallback to Application.OpenURL).
    /// </summary>
    public static class AppUpdater
    {
        public const string UpdateManifestUrl =
            "https://github.com/AliAhmedElseidy/elsaidy-sro-unity/releases/download/latest/app-version.json";
        public const string FallbackManifestUrl =
            "https://hag.elsaidy.org/assets/downloads/app-version.json";
        public const string FileProviderAuthority = "com.elsaidy.sromobile.fileprovider";

        private const int ManifestTimeoutSec = 15;
        private const int ApkDownloadTimeoutSec = 600;

        public static string LastCheckStatus { get; private set; } = string.Empty;
        private static int _downloadedVersionCode = -1;

        public static string GetLocalApkPath()
        {
            return Path.Combine(Application.persistentDataPath, "update", "Elsaidy.apk");
        }

        public static async Task<AppVersionDto> CheckForUpdateAsync()
        {
            LastCheckStatus = "Checking for updates...";
            string cacheBuster = DateTime.UtcNow.Ticks.ToString();

            var dto = await FetchManifestAsync($"{UpdateManifestUrl}?t={cacheBuster}");
            if (dto == null)
                dto = await FetchManifestAsync($"{FallbackManifestUrl}?t={cacheBuster}");

            if (dto == null)
            {
                LastCheckStatus = $"Up to date (v{BuildInfo.VersionName}) — no release feed yet";
                return null;
            }

            if (dto.versionCode > BuildInfo.VersionCode && !string.IsNullOrEmpty(dto.apkUrl))
            {
                LastCheckStatus = $"Update available: v{dto.versionName} (current v{BuildInfo.VersionName})";
                return dto;
            }

            LastCheckStatus = $"You're on the latest version (v{BuildInfo.VersionName})";
            return null;
        }

        private static async Task<AppVersionDto> FetchManifestAsync(string url)
        {
            try
            {
                using (var req = UnityWebRequest.Get(url))
                {
                    req.timeout = ManifestTimeoutSec;
                    req.SetRequestHeader("Cache-Control", "no-cache");
                    var op = req.SendWebRequest();
                    while (!op.isDone)
                        await Task.Yield();

                    if (req.result != UnityWebRequest.Result.Success || req.responseCode < 200 || req.responseCode >= 300)
                        return null;

                    string json = req.downloadHandler != null ? req.downloadHandler.text : null;
                    if (string.IsNullOrWhiteSpace(json))
                        return null;

                    var parsed = JsonUtility.FromJson<AppVersionDto>(json);
                    if (parsed == null || parsed.versionCode <= 0)
                        return null;
                    return parsed;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AppUpdater] Manifest check failed for {url}: {ex.Message}");
                return null;
            }
        }

        public static async Task<bool> DownloadAndInstallAsync(AppVersionDto info, Action<float, string> onProgress)
        {
            if (info == null || string.IsNullOrEmpty(info.apkUrl))
            {
                onProgress?.Invoke(0f, "Invalid update info.");
                return false;
            }

            string apkPath = GetLocalApkPath();
            string updateDir = Path.GetDirectoryName(apkPath);
            string partPath = apkPath + ".part";

            try
            {
                if (!string.IsNullOrEmpty(updateDir) && !Directory.Exists(updateDir))
                    Directory.CreateDirectory(updateDir);

                // Reuse already-downloaded APK if user is returning after granting "Install unknown apps"
                if (_downloadedVersionCode == info.versionCode && File.Exists(apkPath) && new FileInfo(apkPath).Length > 1024 * 1024)
                {
                    onProgress?.Invoke(1f, "Opening Android installer...");
                    return TryInstallApk(apkPath, info.apkUrl, onProgress);
                }

                if (File.Exists(partPath)) File.Delete(partPath);
                if (File.Exists(apkPath)) File.Delete(apkPath);

                onProgress?.Invoke(0.01f, $"Connecting to v{info.versionName}...");

                using (var req = new UnityWebRequest(info.apkUrl, UnityWebRequest.kHttpVerbGET))
                {
                    req.timeout = ApkDownloadTimeoutSec;
                    req.downloadHandler = new DownloadHandlerFile(partPath) { removeFileOnAbort = true };
                    var op = req.SendWebRequest();

                    while (!op.isDone)
                    {
                        float p = Mathf.Clamp01(req.downloadProgress);
                        ulong downloaded = req.downloadedBytes;
                        float mbDown = downloaded / (1024f * 1024f);
                        string contentLenHeader = req.GetResponseHeader("Content-Length");
                        if (ulong.TryParse(contentLenHeader, out ulong totalBytes) && totalBytes > 0)
                        {
                            float mbTotal = totalBytes / (1024f * 1024f);
                            p = Mathf.Clamp01((float)((double)downloaded / totalBytes));
                            onProgress?.Invoke(p, $"Downloading v{info.versionName}... {mbDown:F1} / {mbTotal:F1} MB ({Mathf.RoundToInt(p * 100f)}%)");
                        }
                        else
                        {
                            onProgress?.Invoke(Mathf.Max(0.05f, p), $"Downloading v{info.versionName}... {mbDown:F1} MB");
                        }
                        await Task.Yield();
                    }

                    if (req.result != UnityWebRequest.Result.Success || req.responseCode < 200 || req.responseCode >= 300)
                    {
                        string err = $"Download failed ({req.responseCode}): {req.error}";
                        Debug.LogWarning($"[AppUpdater] {err}");
                        onProgress?.Invoke(0f, "Download failed — opening browser fallback");
                        Application.OpenURL(info.apkUrl);
                        return false;
                    }
                }

                if (!File.Exists(partPath) || new FileInfo(partPath).Length < 1024 * 100)
                {
                    onProgress?.Invoke(0f, "Downloaded file invalid — opening browser");
                    Application.OpenURL(info.apkUrl);
                    return false;
                }

                File.Move(partPath, apkPath);
                _downloadedVersionCode = info.versionCode;
                onProgress?.Invoke(1f, "Starting Android installer...");
                return TryInstallApk(apkPath, info.apkUrl, onProgress);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AppUpdater] Update error: {ex.Message}");
                onProgress?.Invoke(0f, "Update error — opening browser fallback");
                Application.OpenURL(info.apkUrl);
                return false;
            }
        }

        private static bool TryInstallApk(string apkPath, string fallbackUrl, Action<float, string> onProgress)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var context = activity.Call<AndroidJavaObject>("getApplicationContext"))
                using (var versionClass = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    int sdkInt = versionClass.GetStatic<int>("SDK_INT");
                    string pkgName = context.Call<string>("getPackageName");

                    // Android 8.0+ (API 26+): ensure "Install unknown apps" permission is granted first
                    if (sdkInt >= 26)
                    {
                        using (var pm = context.Call<AndroidJavaObject>("getPackageManager"))
                        {
                            bool canInstall = pm.Call<bool>("canRequestPackageInstalls");
                            if (!canInstall)
                            {
                                using (var uriClass = new AndroidJavaClass("android.net.Uri"))
                                using (var pkgUri = uriClass.CallStatic<AndroidJavaObject>("parse", "package:" + pkgName))
                                using (var settingsIntent = new AndroidJavaObject("android.content.Intent",
                                    "android.settings.MANAGE_UNKNOWN_APP_SOURCES", pkgUri))
                                {
                                    settingsIntent.Call<AndroidJavaObject>("addFlags", 268435456); // FLAG_ACTIVITY_NEW_TASK
                                    activity.Call("startActivity", settingsIntent);
                                }
                                onProgress?.Invoke(1f, "Allow 'Install unknown apps', then tap UPDATE again");
                                return true;
                            }
                        }
                    }

                    using (var fileObj = new AndroidJavaObject("java.io.File", apkPath))
                    using (var providerClass = new AndroidJavaClass("com.elsaidy.sromobile.UpdateFileProvider"))
                    using (var uriObj = providerClass.CallStatic<AndroidJavaObject>(
                        "getUriForFile", context, FileProviderAuthority, fileObj))
                    using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW"))
                    {
                        intent.Call<AndroidJavaObject>("setDataAndType", uriObj, "application/vnd.android.package-archive");
                        intent.Call<AndroidJavaObject>("addFlags", 1);          // FLAG_GRANT_READ_URI_PERMISSION
                        intent.Call<AndroidJavaObject>("addFlags", 268435456);  // FLAG_ACTIVITY_NEW_TASK
                        activity.Call("startActivity", intent);
                    }
                    onProgress?.Invoke(1f, "Installer opened — confirm update");
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AppUpdater] Native install intent failed, opening URL fallback: {ex.Message}");
                onProgress?.Invoke(1f, "Opening download link in browser...");
                Application.OpenURL(fallbackUrl);
                return false;
            }
#else
            Debug.Log($"[AppUpdater] Editor/Non-Android preview: downloaded APK to {apkPath}");
            onProgress?.Invoke(1f, "Downloaded (install runs on Android device)");
            return true;
#endif
        }
    }
}
