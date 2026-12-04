using UnityEditor;
using UnityEngine;

internal static class AntJourneyBuildVerification
{
    [MenuItem("AntJourney/Verificar ejecutable Windows")]
    private static void Launch()
    {
        string folder = System.IO.Path.GetFullPath("Builds/AntJourney_ES2");
        string executable = System.IO.Path.Combine(folder, "AntJourney.exe");
        if (!System.IO.File.Exists(executable)) { Debug.LogError("No existe el ejecutable: " + executable); return; }
        var info = new System.Diagnostics.ProcessStartInfo
        {
            FileName = executable,
            Arguments = "--ant-smoke-test --ant-results=\"" + System.IO.Path.Combine(folder, "SmokeResult.json") + "\" -logFile \"" + System.IO.Path.Combine(folder, "PlayerSmoke.log") + "\" -screen-width 1280 -screen-height 720 -popupwindow",
            WorkingDirectory = folder,
            UseShellExecute = false
        };
        var process = System.Diagnostics.Process.Start(info);
        SessionState.SetInt("AntJourney.SmokePID", process.Id);
        Debug.Log("Ejecutable iniciado fuera del editor. PID=" + process.Id);
    }

    [MenuItem("AntJourney/Leer resultado Windows")]
    private static void ReadResult()
    {
        string path = System.IO.Path.GetFullPath("Builds/AntJourney_ES2/SmokeResult.json");
        Debug.Log(System.IO.File.Exists(path) ? System.IO.File.ReadAllText(path) : "Resultado del ejecutable todavía no disponible.");
    }
}
