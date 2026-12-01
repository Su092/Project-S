using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using S.Battle;

public static class BattleFrameDiagnostics
{
    [MenuItem("Tools/Battle Diagnostics/Record current Play session (30 seconds)",true)]
    static bool CanRecord() => EditorApplication.isPlaying;

    [MenuItem("Tools/Battle Diagnostics/Record current Play session (30 seconds)")]
    static void Record()
    {
        string dir = Path.Combine("workspace","Logs","BattleFrameTrace",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"),"manual");
        BattleFrameSimulation.Begin("manual",dir);
    }

    // Entry point for a separate, windowed Editor copy with -battleTrace and -traceDir.
    public static void RunEditorSimulation()
    {
        if (!Array.Exists(Environment.GetCommandLineArgs(), arg => arg == "-battleTrace"))
            throw new ArgumentException("A simulation mode is required");
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Res/Scene/Arena/Arena_Scene_Map01.unity");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem("Tools/Battle Diagnostics/Build diagnostic player (Windows)")]
    public static void Build() => Build(false);

    [MenuItem("Tools/Battle Diagnostics/Build CPU profiler player (Windows)")]
    public static void BuildProfiler() => Build(true);

    static void Build(bool profiler)
    {
        string path = Path.GetFullPath(Path.Combine("workspace","Logs","BattleFrameTrace",profiler ? "ProfilerPlayer" : "Player","BattleFrame.exe"));
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        bool previous = PlayerSettings.enableFrameTimingStats;
        try
        {
            PlayerSettings.enableFrameTimingStats = true;
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[]{"Assets/_Game/Res/Scene/Arena/Arena_Scene_Map01.unity"},
                target = BuildTarget.StandaloneWindows64,
                locationPathName = path,
                extraScriptingDefines = new[]{"BATTLE_FRAME_TRACE"},
                options = profiler ? BuildOptions.Development : BuildOptions.None
            });
            if (result.summary.result != BuildResult.Succeeded) throw new Exception("Diagnostic player build failed");
            Debug.Log("FRAME TRACE BUILD PASS " + path);
        }
        finally { PlayerSettings.enableFrameTimingStats = previous; }
    }
}
