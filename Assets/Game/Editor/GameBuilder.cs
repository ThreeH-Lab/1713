using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Makes the version handed to testers: a Windows program in Builds/Windows, which is not
    /// kept in git. The scene is rebuilt first so the build never carries a stale one.
    /// </summary>
    public static class GameBuilder
    {
        public const string WindowsFolder = "Builds/Windows";
        public const string WindowsExe = WindowsFolder + "/1713.exe";

        [MenuItem("Tools/1713/Build Windows Test Version")]
        public static void BuildWindowsFromMenu()
        {
            var report = BuildWindows();
            if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(WindowsExe);
        }

        public static BuildReport BuildWindows()
        {
            // The last build may still be running. Stop before anything of it is removed.
            if (File.Exists(WindowsExe))
            {
                try { using (File.Open(WindowsExe, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { } }
                catch (IOException) { throw new System.InvalidOperationException("[빌드] 1713.exe가 켜져 있다. 게임 창을 닫고 다시 빌드한다."); }
                catch (System.UnauthorizedAccessException) { throw new System.InvalidOperationException("[빌드] 1713.exe가 켜져 있다. 게임 창을 닫고 다시 빌드한다."); }
            }

            GameSceneBuilder.Build();

            // A window testers can move and resize. The game keeps its 16:9 picture inside it.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;

            if (Directory.Exists(WindowsFolder)) Directory.Delete(WindowsFolder, true);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { GameSceneBuilder.ScenePath },
                locationPathName = WindowsExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            var s = report.summary;
            Debug.Log($"[빌드] {s.result}: {s.outputPath}, {s.totalSize / (1024 * 1024)} MB, 오류 {s.totalErrors}개");
            return report;
        }
    }
}
