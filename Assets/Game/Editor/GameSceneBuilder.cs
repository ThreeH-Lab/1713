using System;
using Game.Core;
using Game.Dialogue;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.EditorTools
{
    /// <summary>
    /// Builds Assets/Game/Scenes/Game.unity from scratch: status bar, scene area, dialogue box.
    /// Layout follows docs/game-spec.md section 5 (1920x1080, bar 80 high, box 280 high).
    /// </summary>
    public static class GameSceneBuilder
    {
        public const string ScenePath = "Assets/Game/Scenes/Game.unity";
        const string TitleScenePath = "Assets/Game/Scenes/Title.unity";

        const float BarHeight = 80f;
        const float BoxHeight = 280f;

        static readonly Color Ink = Hex("22252E");
        static readonly Color Edge = Hex("2A2F3D");
        static readonly Color Paper = Hex("F3EEDF");
        static readonly Color BarColor = Hex("1B2233");
        static readonly Color Accent = Hex("B4472E");
        static readonly Color SceneBack = Hex("11141C");

        static TMP_FontAsset regular, bold;

        [MenuItem("Tools/1713/Build Game Scene")]
        public static void Build()
        {
            ContentCatalogBuilder.Rebuild();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Loaded after the new scene exists: creating a scene unloads assets nothing refers to yet.
            var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(ContentCatalogBuilder.CatalogPath);
            if (catalog == null) throw new Exception("ContentCatalog.asset missing.");
            regular =AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Pretendard-Regular SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Pretendard-Bold SDF.asset");
            if (regular == null || bold == null) throw new Exception("Font assets missing. Run Build Fonts And Title Scene first.");

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SceneBack;
            camGo.transform.position = new Vector3(0, 0, -10);

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var canvas = canvasGo.transform;

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            // Scene area: between the status bar and the dialogue box.
            var stage = MakeRect("Stage", canvas, Vector2.zero, Vector2.one, new Vector2(0, BoxHeight), new Vector2(0, -BarHeight));
            var background = MakeArtSlot("Background", stage, catalog, 44);
            Stretch((RectTransform)background.transform);
            var portrait = MakeArtSlot("Portrait", stage, catalog, 32);
            var portraitRect = (RectTransform)portrait.transform;
            portraitRect.anchorMin = portraitRect.anchorMax = new Vector2(0.5f, 0f);
            portraitRect.pivot = new Vector2(0.5f, 0f);
            portraitRect.sizeDelta = new Vector2(520, 640);
            portraitRect.anchoredPosition = Vector2.zero;
            background.gameObject.SetActive(false);
            portrait.gameObject.SetActive(false);

            // Status bar.
            var bar = MakePanel("StatusBar", canvas, new Vector2(0, 1), Vector2.one, new Vector2(0, -BarHeight), Vector2.zero, BarColor);
            var chapterLabel = MakeText("ChapterLabel", bar, bold, 34, Paper, TextAlignmentOptions.MidlineLeft);
            Stretch(chapterLabel.rectTransform, 40, 0, 40, 0);

            // Dialogue box: dark edge, paper inside, name tag sitting on the top-left edge.
            var box = MakePanel("DialogueBox", canvas, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, BoxHeight), SceneBack);
            var frame = MakePanel("Frame", box, Vector2.zero, Vector2.one, new Vector2(24, 20), new Vector2(-24, -16), Edge);
            var paper = MakePanel("Paper", frame, Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -6), Paper);
            var body = MakeText("Body", paper, regular, 44, Ink, TextAlignmentOptions.TopLeft);
            Stretch(body.rectTransform, 50, 52, 50, 24);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.lineSpacing = 8;

            var nameTag = MakePanel("NameTag", frame, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero, Accent);
            nameTag.pivot = new Vector2(0, 0.5f);
            nameTag.sizeDelta = new Vector2(300, 72);
            nameTag.anchoredPosition = new Vector2(44, 0);
            var nameText = MakeText("Name", nameTag, bold, 38, Paper, TextAlignmentOptions.Center);
            Stretch(nameText.rectTransform);

            var next = MakePanel("NextMarker", paper, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, Vector2.zero, Edge);
            next.pivot = new Vector2(1, 0);
            next.sizeDelta = new Vector2(132, 54);
            next.anchoredPosition = new Vector2(-20, 16);
            var nextText = MakeText("Label", next, bold, 30, Paper, TextAlignmentOptions.Center);
            Stretch(nextText.rectTransform);
            nextText.text = "다음";

            // Whole-screen press area. One press, mouse or touch, moves the dialogue on.
            var press = MakePanel("PressArea", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            var button = press.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            // Logic.
            var game = new GameObject("Game");
            var view = game.AddComponent<DialogueView>();
            Set(view, "box", box.gameObject);
            Set(view, "nameTag", nameTag.gameObject);
            Set(view, "nameText", nameText);
            Set(view, "bodyText", body);
            Set(view, "nextMarker", next.gameObject);

            var player = game.AddComponent<DialoguePlayer>();
            Set(player, "view", view);
            Set(player, "background", background);
            Set(player, "portrait", portrait);

            var root = game.AddComponent<GameRoot>();
            Set(root, "catalog", catalog);
            Set(root, "dialogue", player);
            Set(root, "chapterLabel", chapterLabel);

            UnityEventTools.AddPersistentListener(button.onClick, player.Advance);
            box.gameObject.SetActive(false);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(TitleScenePath, true),
                new EditorBuildSettingsScene(ScenePath, true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Game scene built.");
        }

        /// <summary>
        /// Verification only. Opens the game scene, starts the intro, moves SETUP_ADVANCE lines on
        /// and writes the screen to SETUP_SCREENSHOT. Nothing is saved.
        /// </summary>
        public static void CaptureDialogue()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameRoot root = null;
            Canvas canvas = null;
            Camera cam = null;
            foreach (var go in scene.GetRootGameObjects())
            {
                root = root != null ? root : go.GetComponentInChildren<GameRoot>(true);
                canvas = canvas != null ? canvas : go.GetComponentInChildren<Canvas>(true);
                cam = cam != null ? cam : go.GetComponentInChildren<Camera>(true);
            }

            root.Begin();
            int.TryParse(Environment.GetEnvironmentVariable("SETUP_ADVANCE"), out int lines);
            for (int i = 0; i < lines; i++)
            {
                root.Dialogue.Advance(); // finish the line
                root.Dialogue.Advance(); // next line
            }
            root.Dialogue.Advance();
            ProjectSetup.Capture(canvas, cam, Environment.GetEnvironmentVariable("SETUP_SCREENSHOT"));
        }

        // ---- small UI helpers ----

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color;
        }

        static RectTransform MakeRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        static RectTransform MakePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var rt = MakeRect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = color.a == 0f;
            return rt;
        }

        static void Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        static TextMeshProUGUI MakeText(string name, Transform parent, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment)
        {
            var rt = MakeRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.text = "";
            return text;
        }

        static ArtSlot MakeArtSlot(string name, Transform parent, ContentCatalog catalog, float labelSize)
        {
            var rt = MakeRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var image = rt.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = false;
            var label = MakeText("FileName", rt, regular, labelSize, new Color(1, 1, 1, 0.75f), TextAlignmentOptions.Center);
            var slot = rt.gameObject.AddComponent<ArtSlot>();
            Set(slot, "catalog", catalog);
            Set(slot, "image", image);
            Set(slot, "label", label);
            return slot;
        }

        static void Set(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(property);
            if (prop == null) throw new Exception($"{target.GetType().Name} has no field '{property}'.");
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (value != null && prop.objectReferenceValue == null)
                throw new Exception($"{target.GetType().Name}.{property} could not be set.");
        }
    }
}
