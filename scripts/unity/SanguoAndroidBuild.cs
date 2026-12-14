using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class SanguoAndroidBuild
{
    // Scene indices are part of the original game's navigation.
    private static readonly string[] SceneNames =
    {
        "StartScene", "ContinueGame", "HowToPlay", "SelectKing", "InternalAffairs",
        "Strategy", "SelectGeneralToWar", "WarScene", "GameVictory", "GameOver", "CheatMaker"
    };

    public static void Build()
    {
        var output = Environment.GetEnvironmentVariable("SANGUO_ANDROID_OUTPUT");
        if (string.IsNullOrEmpty(output) || !Path.IsPathRooted(output))
            throw new BuildFailedException("Set SANGUO_ANDROID_OUTPUT to the output APK's absolute path.");

        var group = BuildTargetGroup.Android;
        var tools = Environment.GetEnvironmentVariable("SANGUO_ANDROID_TOOLS");
        if (!string.IsNullOrEmpty(tools))
        {
            AndroidExternalToolsSettings.sdkRootPath = Path.Combine(tools, "SDK");
            AndroidExternalToolsSettings.ndkRootPath = Path.Combine(tools, "NDK");
            AndroidExternalToolsSettings.jdkRootPath = Path.Combine(tools, "OpenJDK");
        }
        var scenes = SceneNames.Select(name => "Assets/Scenes/" + name + ".unity").ToArray();
        foreach (var path in scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var objects = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            if (objects.Length == 0)
                throw new BuildFailedException("Empty scene: " + path);
            foreach (var t in objects)
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
                    Debug.LogWarning("Missing serialized script: " + path + " / " + t.name);
            }
            Debug.Log("Import verified: " + path + ", objects: " + objects.Length);
        }
        EditorBuildSettings.scenes = scenes.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
        PlayerSettings.SetApplicationIdentifier(group, "com.castle6.sanguo.sangx");
        PlayerSettings.productName = "丧x版三国群英传";
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Platform/Android/AppIcon.png");
        if (icon == null)
            throw new BuildFailedException("The original Android app icon could not be imported.");
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
        var legacyIconSizes = PlayerSettings.GetIconSizesForTargetGroup(group, IconKind.Application);
        if (legacyIconSizes.Length > 0)
            PlayerSettings.SetIconsForTargetGroup(group, legacyIconSizes.Select(_ => icon).ToArray(), IconKind.Application);
        PlayerSettings.bundleVersion = "1.10.3";
        PlayerSettings.Android.bundleVersionCode = 19;
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
        PlayerSettings.Android.optimizedFramePacing = true;
        PlayerSettings.SetMobileMTRendering(NamedBuildTarget.Android, true);
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.SplashScreen.show = false;
        if (PlayerSettings.SplashScreen.show || PlayerSettings.SplashScreen.showUnityLogo)
            throw new BuildFailedException("Could not disable the Unity startup splash in Player settings.");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;
        PlayerSettings.SetScriptingBackend(group, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
        AssetDatabase.SaveAssets();

        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            target = BuildTarget.Android,
            locationPathName = output,
            options = BuildOptions.StrictMode
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Android build " + report.summary.result + " (" + report.summary.totalErrors + " errors).");
    }
}

// Unity's Android player reads its own switch before the first managed scene.
public sealed class AndroidStartupSettings : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1000;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        var manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
        var document = XDocument.Load(manifest);
        XNamespace android = "http://schemas.android.com/apk/res/android";
        var app = document.Root.Element("application");
        var splash = app.Elements("meta-data")
            .SingleOrDefault(entry => (string)entry.Attribute(android + "name") == "unity.splash-enable");
        if (splash == null)
        {
            splash = new XElement("meta-data", new XAttribute(android + "name", "unity.splash-enable"));
            app.Add(splash);
        }
        splash.SetAttributeValue(android + "value", "false");
        document.Save(manifest);
    }
}
