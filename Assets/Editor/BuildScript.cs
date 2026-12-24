using System;
using System.IO;
using UnityEditor;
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

        EnsureMainScene();
        ConfigureAndroidPlayerSettings();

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

        Debug.Log($"[BuildScript] Android build succeeded: {OutputApkPath} ({summary.totalSize} bytes)");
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
        cam.backgroundColor = new Color(0.08f, 0.10f, 0.14f);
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

    private static void ConfigureAndroidPlayerSettings()
    {
        PlayerSettings.companyName = "Elsaidy";
        PlayerSettings.productName = "Elsaidy";
        PlayerSettings.bundleVersion = "0.1.0";

        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "org.elsaidy.sro.unity");
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

        // Mono backend for fast first APK (ARMv7 is required for Mono2x on Unity 2022.3 Android)
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.Mono2x);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;

        // Landscape orientation
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
    }
}
