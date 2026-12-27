using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Builder
{
    const string Scene = "Assets/Main.unity";

    public static void Setup()
    {
        PlayerSettings.companyName = "GeceVolt"; PlayerSettings.productName = "GeceVolt"; PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.defaultScreenWidth = 540; PlayerSettings.defaultScreenHeight = 960; PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = true;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait; PlayerSettings.forceSingleInstance = false; PlayerSettings.usePlayerLog = true;
        PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Low);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.gecevolt.game");
        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); var ih = ps.FindProperty("activeInputHandler"); if (ih != null) { ih.intValue = 0; ps.ApplyModifiedPropertiesWithoutUndo(); }
        QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, true); QualitySettings.shadowDistance = 85; QualitySettings.antiAliasing = 4;
        if (!File.Exists(Scene)) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorSceneManager.SaveScene(s, Scene); }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        if (!File.Exists("Assets/Resources/Audio/m_menu.wav")) SynthBake.Run();      // sounds are not in git, they are computed
        AssetDatabase.SaveAssets();
    }

    public static void Build()
    {
        Setup();
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Kayit/Son-Surum")); Directory.CreateDirectory(dir);
        var o = new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = Path.Combine(dir, "GeceVolt.exe"), target = BuildTarget.StandaloneWindows64, options = BuildOptions.CompressWithLz4HC };
        var r = BuildPipeline.BuildPlayer(o); Debug.Log("BUILD " + r.summary.result + " size " + r.summary.totalSize / 1048576 + " MB, errors " + r.summary.totalErrors + ", time " + r.summary.totalTime);
        foreach (var st in r.steps) foreach (var m in st.messages) if (m.type == LogType.Error) Debug.Log("BUILD ERROR " + m.content);
        if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
