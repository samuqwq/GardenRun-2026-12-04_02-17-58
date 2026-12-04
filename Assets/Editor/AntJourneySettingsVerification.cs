using UnityEditor;
using UnityEngine;

internal static class AntJourneySettingsVerification
{
    [MenuItem("AntJourney/Verificar ajustes Windows")]
    private static void BuildAndRun()
    {
        string folder = System.IO.Path.GetFullPath("Builds/AntJourney_Settings");
        System.IO.Directory.CreateDirectory(folder);
        string executable = System.IO.Path.Combine(folder, "AntJourney.exe");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/GameLevel.unity", "Assets/game.unity" },
            target = BuildTarget.StandaloneWindows64,
            locationPathName = executable,
            options = BuildOptions.None
        });
        Debug.Log("[SettingsBuild] " + report.summary.result + " errors=" + report.summary.totalErrors + " warnings=" + report.summary.totalWarnings);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) return;
        var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = executable,
            Arguments = "--ant-settings-test --ant-settings-output=\"" + folder + "\" -logFile \"" + System.IO.Path.Combine(folder,"SettingsPlayer.log") + "\" -screen-width 1280 -screen-height 720 -popupwindow",
            WorkingDirectory = folder,
            UseShellExecute = false
        });
        SessionState.SetInt("AntJourney.SettingsTestPid", process.Id);
        Debug.Log("[SettingsTest] Executable PID=" + process.Id);
    }

    [MenuItem("AntJourney/Leer prueba de ajustes Windows")]
    private static void Read()
    {
        string file = System.IO.Path.GetFullPath("Builds/AntJourney_Settings/SettingsResult.json");
        Debug.Log(System.IO.File.Exists(file) ? System.IO.File.ReadAllText(file) : "Prueba todavía no completada.");
    }
}
