using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Headless build script invoked by CI via -executeMethod BuildScript.BuildAndroid.
/// </summary>
public static class BuildScript
{
    private const string MainScenePath = "Assets/Scenes/Main.unity";
    private const string OutputApkPath = "Builds/Android/Elsaidy-Unity.apk";

    public static void BuildAndroid()
    {
        Debug.Log("[BuildScript] Preparing Android build...");

        int versionCode = ResolveVersionCode();
        string versionName = ResolveVersionName(versionCode);
        WriteBuildInfoIfChanged(versionCode, versionName);

        EnsureMainScene();
        ConfigureAndroidPlayerSettings(versionCode, versionName);
        ApplyAndroidAppIcon();
        ConfigureAndroidSigning();
        EnsureAlwaysIncludedShaders();
        AssetDatabase.SaveAssets();

        string outputDir = Path.GetDirectoryName(OutputApkPath);
        if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
        {
            Directory.CreateDirectory(outputDir);
        }

        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

        var buildOptions = new BuildPlayerOptions
        {
            scenes = new[] { MainScenePath },
            locationPathName = OutputApkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
        BuildSummary summary = report.summary;

        if (summary.result != BuildResult.Succeeded)
        {
            throw new Exception($"[BuildScript] Android build failed: {summary.result} (errors: {summary.totalErrors})");
        }

        Debug.Log($"[BuildScript] Android build succeeded: {OutputApkPath} v{versionName} (code {versionCode}, {summary.totalSize} bytes)");
    }

    private const string BuildInfoPath = "Assets/Scripts/Core/BuildInfo.cs";

    private static int ResolveVersionCode()
    {
        string raw = Environment.GetEnvironmentVariable("APP_VERSION_CODE");
        if (!string.IsNullOrWhiteSpace(raw) && int.TryParse(raw.Trim(), out int parsed) && parsed > 0)
            return parsed;
        return 1;
    }

    private static string ResolveVersionName(int versionCode)
    {
        string raw = Environment.GetEnvironmentVariable("APP_VERSION_NAME");
        if (!string.IsNullOrWhiteSpace(raw))
            return raw.Trim();
        return $"0.1.{versionCode}";
    }

    private static void WriteBuildInfoIfChanged(int versionCode, string versionName)
    {
        string safeName = versionName.Replace("\\", string.Empty).Replace("\"", string.Empty);
        string content =
            "namespace Elsaidy.Sro.Core\n" +
            "{\n" +
            "    /// <summary>\n" +
            "    /// Auto-updated by CI (.github/workflows/build-unity-apk.yml) and BuildScript.BuildAndroid()\n" +
            "    /// from github.run_number.\n" +
            "    /// </summary>\n" +
            "    public static class BuildInfo\n" +
            "    {\n" +
            $"        public const int VersionCode = {versionCode};\n" +
            $"        public const string VersionName = \"{safeName}\";\n" +
            "    }\n" +
            "}\n";

        string dir = Path.GetDirectoryName(BuildInfoPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        if (File.Exists(BuildInfoPath) && File.ReadAllText(BuildInfoPath) == content)
            return;

        File.WriteAllText(BuildInfoPath, content);
        AssetDatabase.ImportAsset(BuildInfoPath, ImportAssetOptions.ForceSynchronousImport);
        Debug.Log($"[BuildScript] Updated {BuildInfoPath} -> v{safeName} (code {versionCode})");
    }

    private static void ConfigureAndroidSigning()
    {
        string ksPath = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
        string ksPass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
        string keyAlias = Environment.GetEnvironmentVariable("ANDROID_KEY_ALIAS");
        string keyPass = Environment.GetEnvironmentVariable("ANDROID_KEY_PASS");

        if (!string.IsNullOrEmpty(ksPath) && File.Exists(ksPath) &&
            !string.IsNullOrEmpty(ksPass) && !string.IsNullOrEmpty(keyAlias))
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ksPath;
            PlayerSettings.Android.keystorePass = ksPass;
            PlayerSettings.Android.keyaliasName = keyAlias;
            PlayerSettings.Android.keyaliasPass = !string.IsNullOrEmpty(keyPass) ? keyPass : ksPass;
            Debug.Log($"[BuildScript] Using permanent release keystore (alias: {keyAlias}).");
        }
        else
        {
            PlayerSettings.Android.useCustomKeystore = false;
            Debug.Log("[BuildScript] Keystore secrets not set — falling back to default Unity debug keystore.");
        }
    }

    private static void EnsureMainScene()
    {
        string scenesDir = Path.GetDirectoryName(MainScenePath);
        if (!string.IsNullOrEmpty(scenesDir) && !Directory.Exists(scenesDir))
        {
            Directory.CreateDirectory(scenesDir);
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.48f, 0.68f, 0.88f, 1f);
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0f, 10f, -16f);
        camGo.transform.LookAt(Vector3.zero);

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.95f, 0.85f);
        light.intensity = 1.1f;
        lightGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

        EditorSceneManager.SaveScene(scene, MainScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainScenePath, true)
        };
    }

    private static void ConfigureAndroidPlayerSettings(int versionCode, string versionName)
    {
        PlayerSettings.companyName = "Elsaidy";
        PlayerSettings.productName = "Elsaidy";
        PlayerSettings.bundleVersion = versionName;

        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "org.elsaidy.sro.unity");
        PlayerSettings.Android.bundleVersionCode = versionCode;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

        // Modern 64-bit Android (IL2CPP + ARM64, OptimizeSize for faster CI builds & smaller APK)
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);

        // Landscape orientation
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
    }

    private static void ApplyAndroidAppIcon()
    {
        const string iconPath = "Assets/Textures/AppIcon.png";
        if (!File.Exists(iconPath))
        {
            Debug.LogWarning($"[BuildScript] App icon missing at {iconPath}; using default.");
            return;
        }
        AssetDatabase.ImportAsset(iconPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(iconPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.isReadable = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
        if (tex == null)
        {
            Debug.LogWarning($"[BuildScript] Could not load Texture2D at {iconPath}");
            return;
        }
        var sizes = PlayerSettings.GetIconSizesForTargetGroup(BuildTargetGroup.Android);
        if (sizes != null && sizes.Length > 0)
        {
            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = tex;
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, icons);
            Debug.Log($"[BuildScript] Applied Android AppIcon.png ({tex.width}x{tex.height}) to {icons.Length} icon slots.");
        }
    }

    private static void EnsureAlwaysIncludedShaders()
    {
        var shaderNames = new[]
        {
            "UI/Default",
            "Sprites/Default",
            "Unlit/Color",
            "Unlit/Texture",
            "Unlit/Transparent Cutout",
            "Mobile/Diffuse",
            "Mobile/Particles/Additive",
            "Mobile/Particles/Alpha Blended",
            "Elsaidy/SroTerrainDetail"
        };

        var excludedNames = new[]
        {
            "Standard",
            "StandardSpecular",
            "Legacy Shaders/Diffuse",
            "Particles/Standard Surface"
        };

        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (assets == null || assets.Length == 0)
        {
            Debug.LogWarning("[BuildScript] GraphicsSettings.asset not found; skipping m_AlwaysIncludedShaders update.");
            return;
        }

        var so = new SerializedObject(assets[0]);
        SerializedProperty arrayProp = so.FindProperty("m_AlwaysIncludedShaders");
        if (arrayProp == null)
        {
            Debug.LogWarning("[BuildScript] m_AlwaysIncludedShaders property not found.");
            return;
        }

        bool changed = false;

        // Actively strip heavy shaders whose variant explosion hangs CI builds
        for (int i = arrayProp.arraySize - 1; i >= 0; i--)
        {
            var elem = arrayProp.GetArrayElementAtIndex(i);
            var existingShader = elem.objectReferenceValue as Shader;
            if (existingShader == null) continue;
            if (Array.IndexOf(excludedNames, existingShader.name) >= 0)
            {
                // Unity SerializedProperty: clearing an object reference before deleting guarantees element removal
                elem.objectReferenceValue = null;
                arrayProp.DeleteArrayElementAtIndex(i);
                changed = true;
                Debug.Log($"[BuildScript] Removed heavy shader from always-included: {existingShader.name}");
            }
        }
        foreach (string name in shaderNames)
        {
            Shader shader = Shader.Find(name);
            if (shader == null)
            {
                Debug.LogWarning($"[BuildScript] Shader not found: {name}");
                continue;
            }

            bool exists = false;
            for (int i = 0; i < arrayProp.arraySize; i++)
            {
                if (arrayProp.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                int idx = arrayProp.arraySize;
                arrayProp.InsertArrayElementAtIndex(idx);
                arrayProp.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
                changed = true;
                Debug.Log($"[BuildScript] Added always-included shader: {name}");
            }
        }

        if (changed)
        {
            so.ApplyModifiedProperties();
        }
    }
}
