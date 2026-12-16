using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Game.EditorTools
{
    /// <summary>
    /// M0 project setup. Rebuilds the Korean font assets and the title scene.
    /// Menu: Tools/1713/...  Batch: -executeMethod Game.EditorTools.ProjectSetup.&lt;Method&gt;
    /// </summary>
    public static class ProjectSetup
    {
        const string FontDir = "Assets/Game/Fonts";
        const string ScenePath = "Assets/Game/Scenes/Title.unity";
        const string TmpEssentials = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        [MenuItem("Tools/1713/Import TMP Essentials")]
        public static void ImportTmpEssentials()
        {
            if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                Debug.Log("[Setup] TMP essentials already present.");
                return;
            }
            // The import finishes on a later editor tick. In batch mode, run this
            // method without -quit; the editor exits once the import is done.
            AssetDatabase.importPackageCompleted += _ =>
            {
                Debug.Log("[Setup] TMP essentials imported.");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            };
            AssetDatabase.importPackageFailed += (_, error) =>
            {
                Debug.LogError("[Setup] TMP essentials import failed: " + error);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            };
            UnityEditor.AssetPackage.Package.Import(TmpEssentials, false);
        }

        [MenuItem("Tools/1713/Set Up URP 2D Renderer")]
        public static void SetUpUrp2D()
        {
            const string dir = "Assets/Game/Settings";
            const string rendererPath = dir + "/Renderer2D.asset";
            const string pipelinePath = dir + "/URP.asset";
            Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
                ResourceReloader.ReloadAllNullIn(renderer, "Packages/com.unity.render-pipelines.universal");
                EditorUtility.SetDirty(renderer);

                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] URP 2D renderer assigned: " + GraphicsSettings.currentRenderPipeline);
        }

        [MenuItem("Tools/1713/Build Fonts And Title Scene")]
        public static void BuildFontsAndTitleScene()
        {
            var regular = CreateFontAsset("Pretendard-Regular");
            var bold = CreateFontAsset("Pretendard-Bold");
            SetDefaultFont(regular);
            BuildTitleScene(bold);
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Done.");
        }

        static TMP_FontAsset CreateFontAsset(string fontName)
        {
            string assetPath = $"{FontDir}/{fontName} SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            var font = AssetDatabase.LoadAssetAtPath<Font>($"{FontDir}/{fontName}.otf");
            if (font == null) throw new Exception($"Font file not found: {fontName}.otf");

            var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048,
                AtlasPopulationMode.Dynamic, true);
            if (asset == null) throw new Exception($"Could not create font asset: {fontName}");

            AssetDatabase.CreateAsset(asset, assetPath);
            asset.material.name = fontName + " Material";
            asset.atlasTexture.name = fontName + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            EditorUtility.SetDirty(asset);

            bool ok = asset.HasCharacters("1713호 한서진", out var missing, false, true);
            Debug.Log($"[Setup] {fontName}: Korean glyph check = {ok}" +
                      (ok ? "" : $" (missing {missing.Length})"));
            if (!ok) throw new Exception($"{fontName} is missing Korean glyphs.");
            return asset;
        }

        static void SetDefaultFont(TMP_FontAsset font)
        {
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            if (settings == null) throw new Exception("TMP Settings not found. Run Import TMP Essentials first.");
            var so = new SerializedObject(settings);
            so.FindProperty("m_defaultFontAsset").objectReferenceValue = font;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        static void BuildTitleScene(TMP_FontAsset titleFont)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.08f, 0.11f);
            camGo.transform.position = new Vector3(0, 0, -10);

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var textGo = new GameObject("TitleText", typeof(RectTransform));
            textGo.transform.SetParent(canvasGo.transform, false);
            var rt = (RectTransform)textGo.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var text = textGo.AddComponent<TextMeshProUGUI>();
            text.font = titleFont;
            text.text = "1713호";
            text.fontSize = 180;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.93f, 0.91f, 0.85f);
            text.raycastTarget = false;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            // Font check scene only. The game's own title screen is in Game.unity, and
            // GameSceneBuilder owns the build scene list.

            string shot = Environment.GetEnvironmentVariable("SETUP_SCREENSHOT");
            if (!string.IsNullOrEmpty(shot)) Capture(canvas, cam, shot);
        }

        // Verification only: renders the unsaved camera-space copy of the canvas to a PNG.
        internal static void Capture(Canvas canvas, Camera cam, string path)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5;
            // SETUP_SIZE=1600x1200 shoots another window shape, to see how the screen holds up there.
            int width = 1920, height = 1080;
            string[] size = (Environment.GetEnvironmentVariable("SETUP_SIZE") ?? "").Split('x');
            if (size.Length == 2 && int.TryParse(size[0], out int w) && int.TryParse(size[1], out int h)) { width = w; height = h; }
            var target = new RenderTexture(width, height, 24);
            cam.targetTexture = target;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = target;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Debug.Log("[Setup] Screenshot written: " + path);
        }
    }
}
