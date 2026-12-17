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

        public const string WebFolder = "Builds/Web";

        [MenuItem("Tools/1713/Build Web Test Version")]
        public static void BuildWebFromMenu()
        {
            var report = BuildWeb();
            if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(WebFolder + "/index.html");
        }

        /// <summary>
        /// The version played in a browser, for testers on any computer: the folder Builds/Web, to be
        /// zipped and uploaded to a page that hosts web games. Needs the Web module of the editor.
        /// </summary>
        public static BuildReport BuildWeb()
        {
            GameSceneBuilder.Build();

            // The page shows the game at 16:9. The game keeps that shape itself when made full screen.
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            // In a page the game sits in a frame that may not have the keyboard's attention. It keeps
            // running there, so it never looks frozen before the first press.
            PlayerSettings.runInBackground = true;
            // Compressed, and able to unpack itself: it then loads from any host, whatever headers it sends.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

            if (Directory.Exists(WebFolder)) Directory.Delete(WebFolder, true);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { GameSceneBuilder.ScenePath },
                locationPathName = WebFolder,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });
            var s = report.summary;
            if (s.result == BuildResult.Succeeded) WriteWebPage();
            Debug.Log($"[빌드] {s.result}: {s.outputPath}, {s.totalSize / (1024 * 1024)} MB, 오류 {s.totalErrors}개");
            return report;
        }

        /// <summary>
        /// Replaces the engine's stock page with the game's own. The stock page has a fixed size and a
        /// footer, and does not keep saved files between visits. This one fills the window (the game
        /// keeps its 16:9 picture inside) and turns on the saving of files to the browser.
        /// </summary>
        static void WriteWebPage()
        {
            string name = Path.GetFileName(WebFolder);
            foreach (string file in new[] { ".loader.js", ".data.unityweb", ".framework.js.unityweb", ".wasm.unityweb" })
                if (!File.Exists($"{WebFolder}/Build/{name}{file}"))
                    throw new System.InvalidOperationException($"[빌드] 웹 빌드에 Build/{name}{file}이 없다. 페이지를 쓸 수 없다.");

            string page = WebPage
                .Replace("{NAME}", name)
                .Replace("{COMPANY}", PlayerSettings.companyName)
                .Replace("{PRODUCT}", PlayerSettings.productName)
                .Replace("{VERSION}", PlayerSettings.bundleVersion);
            File.WriteAllText(WebFolder + "/index.html", page, new System.Text.UTF8Encoding(false));
            if (Directory.Exists(WebFolder + "/TemplateData")) Directory.Delete(WebFolder + "/TemplateData", true);
        }

        const string WebPage = @"<!DOCTYPE html>
<html lang=""ko"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1.0, user-scalable=no"">
<title>{PRODUCT}</title>
<style>
  html, body { margin: 0; height: 100%; background: #0d1220; overflow: hidden; }
  #game { display: block; width: 100vw; height: 100vh; background: #0d1220; outline: none; }
  #loading { position: fixed; left: 0; right: 0; top: 50%; transform: translateY(-50%); text-align: center;
             color: #c9d1e0; font: 16px/1.6 system-ui, 'Malgun Gothic', 'Apple SD Gothic Neo', sans-serif; }
  #bar { width: 240px; height: 4px; margin: 14px auto 0; background: #26304a; }
  #fill { width: 0; height: 100%; background: #e2b85c; }
  #problem { display: none; position: fixed; left: 0; right: 0; bottom: 0; padding: 12px 16px; background: #5a1f1f;
             color: #fff; font: 14px/1.5 system-ui, 'Malgun Gothic', 'Apple SD Gothic Neo', sans-serif; }
</style>
</head>
<body>
<canvas id=""game"" tabindex=""-1""></canvas>
<div id=""loading""><div id=""loading-text"">불러오는 중</div><div id=""bar""><div id=""fill""></div></div></div>
<div id=""problem""></div>
<script>
  var canvas = document.getElementById('game');
  function problem(text) {
    var box = document.getElementById('problem');
    box.textContent = text;
    box.style.display = 'block';
  }
  var config = {
    arguments: [],
    dataUrl: 'Build/{NAME}.data.unityweb',
    frameworkUrl: 'Build/{NAME}.framework.js.unityweb',
    codeUrl: 'Build/{NAME}.wasm.unityweb',
    streamingAssetsUrl: 'StreamingAssets',
    companyName: '{COMPANY}',
    productName: '{PRODUCT}',
    productVersion: '{VERSION}',
    // Saved files are written through to the browser's storage, so the game can be continued on the next visit.
    autoSyncPersistentDataPath: true,
    showBanner: function (message, type) { if (type === 'error') problem(message); }
  };
  var script = document.createElement('script');
  script.src = 'Build/{NAME}.loader.js';
  script.onload = function () {
    createUnityInstance(canvas, config, function (progress) {
      document.getElementById('fill').style.width = Math.round(progress * 100) + '%';
    }).then(function () {
      document.getElementById('loading').style.display = 'none';
      canvas.focus();
    }).catch(function (message) {
      document.getElementById('loading').style.display = 'none';
      problem('게임을 불러오지 못했다. ' + message);
    });
  };
  script.onerror = function () { problem('게임 파일을 찾을 수 없다.'); };
  document.body.appendChild(script);
</script>
</body>
</html>
";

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
            // The Web build turns this on; a window that is put aside stops.
            PlayerSettings.runInBackground = false;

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
