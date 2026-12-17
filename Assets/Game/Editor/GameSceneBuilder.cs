using System;
using System.Linq;
using Game.Confront;
using Game.Core;
using Game.Dialogue;
using Game.Explore;
using Game.Notebook;
using Game.Puzzle;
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
    /// Change the layout here, not in the scene: the scene is overwritten on every build.
    /// </summary>
    public static class GameSceneBuilder
    {
        public const string ScenePath = "Assets/Game/Scenes/Game.unity";

        const float BarHeight = 80f;
        const float BoxHeight = 280f;
        const float PuzzleHeader = 88f;

        // "Night office" look (game-spec section 5): dark, cool panels that sit back so the pictures
        // lead, light text, one amber accent like an elevator indicator. Rounded corners throughout.
        // Things that are documents in the story (handwriting, tables, puzzle cards) stay light paper.
        /// <summary>Dark text on paper.</summary>
        static readonly Color Ink = Hex("1B2433");
        /// <summary>Raised dark surface: buttons, tags, cards on a panel.</summary>
        static readonly Color Edge = Hex("222D42");
        /// <summary>Cool paper for documents, and the light text colour on dark panels.</summary>
        static readonly Color Paper = Hex("E8ECF3");
        static readonly Color BarColor = Hex("0C111B");
        /// <summary>Amber. As a fill it carries dark text (Night), never light.</summary>
        static readonly Color Accent = Hex("E3B866");
        /// <summary>Amber dark enough to read as text on paper.</summary>
        static readonly Color AccentInk = Hex("7A5A12");
        static readonly Color RedPen = Hex("E5534B");
        /// <summary>The dark panel text is read on: dialogue box, notebook, chat window.</summary>
        static readonly Color Surface = Hex("151D2C");
        /// <summary>Thin outline around a dark panel.</summary>
        static readonly Color Line = Hex("344158");
        /// <summary>Quieter light text.</summary>
        static readonly Color Muted = Hex("A9B4C6");
        static readonly Color Night = Hex("0C111B");
        const string RoundSpritePath = "Assets/Game/Art/UI/round.png";
        static Sprite round;
        // Panels that fill their parent edge to edge keep square corners; so do these by name.
        static readonly System.Collections.Generic.HashSet<string> SquarePanels = new System.Collections.Generic.HashSet<string>
        {
            "StatusBar", "DialogueBox", "Rule", "LineTemplate",
        };
        // How far the placeholder handwriting leans when a paper asks for it (TMP italic, in percent).
        const byte WritingSlant = 16;
        static readonly Color SceneBack = Hex("0C111B");
        static readonly Color Clear = new Color(0, 0, 0, 0);

        static TMP_FontAsset regular, bold;

        [MenuItem("Tools/1713/Build Game Scene")]
        public static void Build()
        {
            ContentCatalogBuilder.Rebuild();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Loaded after the new scene exists: creating a scene unloads assets nothing refers to yet.
            var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(ContentCatalogBuilder.CatalogPath);
            if (catalog == null) throw new Exception("ContentCatalog.asset missing.");
            regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Pretendard-Regular SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Pretendard-Bold SDF.asset");
            if (regular == null || bold == null) throw new Exception("Font assets missing. Run Build Fonts And Title Scene first.");
            round = AssetDatabase.LoadAssetAtPath<Sprite>(RoundSpritePath);
            if (round == null) throw new Exception("Rounded corner sprite missing: " + RoundSpritePath);
            if (regular.italicStyle != WritingSlant)
            {
                regular.italicStyle = WritingSlant;
                EditorUtility.SetDirty(regular);
            }

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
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
            // The game is drawn for 16:9 (game-spec 5). In a window of any other shape the canvas
            // grows to hold a whole 1920x1080 frame, and the frame keeps its shape with dark bars
            // around it. Nothing is stretched, so pictures and hotspots stay where they were drawn.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            // The bars also take the presses that land outside the frame.
            MakePanel("Letterbox", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.black, true);
            var screenFrame = MakeRect("Frame", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var frameShape = screenFrame.gameObject.AddComponent<AspectRatioFitter>();
            frameShape.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            frameShape.aspectRatio = 16f / 9f;
            // What slides past the edge of the frame (the scene when it jolts) is cut off, not drawn on the bars.
            screenFrame.gameObject.AddComponent<RectMask2D>();
            // Everything on screen hangs from the frame. It is called canvas below because it stands in for it.
            Transform canvas = screenFrame;

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            // ---- scene area: between the status bar and the dialogue box ----
            var stage = MakeRect("Stage", canvas, Vector2.zero, Vector2.one, new Vector2(0, BoxHeight), new Vector2(0, -BarHeight));
            var background = MakeArtSlot("Background", stage, catalog, 44);
            Stretch((RectTransform)background.transform);

            var hotspotLayer = MakeRect("Hotspots", stage, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var hotspotTemplate = MakeHotspotTemplate(hotspotLayer, catalog);

            var portrait = MakeArtSlot("Portrait", stage, catalog, 32);
            var portraitRect = (RectTransform)portrait.transform;
            portraitRect.anchorMin = portraitRect.anchorMax = new Vector2(0.5f, 0f);
            portraitRect.pivot = new Vector2(0.5f, 0f);
            portraitRect.sizeDelta = new Vector2(520, 640);
            portraitRect.anchoredPosition = Vector2.zero;

            // The shade that makes a scene dark: over the picture, the hotspots and the person, under the puzzle board.
            var shade = MakePanel("Shade", stage, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.01f, 0.02f, 0.05f, 0f));
            shade.gameObject.SetActive(false);

            // Puzzle board: covers the whole scene area. Number and title on top, content below.
            var puzzlePanel = MakePanel("Puzzle", stage, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Hex("101826"), true);
            var puzzleBadge = MakePanel("Number", puzzlePanel, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero, Accent);
            puzzleBadge.pivot = new Vector2(0, 1);
            puzzleBadge.sizeDelta = new Vector2(190, 56);
            puzzleBadge.anchoredPosition = new Vector2(40, -16);
            var puzzleNumber = MakeText("Label", puzzleBadge, bold, 32, Ink, TextAlignmentOptions.Center);
            Stretch(puzzleNumber.rectTransform);
            var puzzleTitle = MakeText("Title", puzzlePanel, bold, 42, Paper, TextAlignmentOptions.MidlineLeft);
            puzzleTitle.rectTransform.anchorMin = new Vector2(0, 1);
            puzzleTitle.rectTransform.anchorMax = new Vector2(1, 1);
            puzzleTitle.rectTransform.pivot = new Vector2(0.5f, 1);
            puzzleTitle.rectTransform.offsetMin = new Vector2(254, -80);
            puzzleTitle.rectTransform.offsetMax = new Vector2(-40, -8);

            // pick_one: a table or a row of papers, and under it a row of options that are only words.
            var pickContent = MakeRect("PickOne", puzzlePanel, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -PuzzleHeader));
            var pickLayout = pickContent.gameObject.AddComponent<VerticalLayoutGroup>();
            pickLayout.padding = new RectOffset(40, 40, 6, 24);
            pickLayout.spacing = 16;
            pickLayout.childAlignment = TextAnchor.MiddleCenter;
            pickLayout.childControlWidth = true;
            pickLayout.childControlHeight = true;
            pickLayout.childForceExpandWidth = true;
            pickLayout.childForceExpandHeight = false;

            var tableView = MakeTable(pickContent);

            var paperRow = MakeRect("Papers", pickContent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            paperRow.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            var paperLayout = paperRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            paperLayout.childAlignment = TextAnchor.MiddleCenter;
            paperLayout.spacing = 40;
            paperLayout.childControlWidth = false;
            paperLayout.childControlHeight = false;
            paperLayout.childForceExpandWidth = false;
            paperLayout.childForceExpandHeight = false;
            var paperTemplate = MakePaperTemplate(paperRow, catalog);

            var textRow = MakeRect("TextOptions", pickContent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            // Fixed height: without flexibleHeight 0 the row's own layout group asks for a share of the spare room.
            var textRowSize = textRow.gameObject.AddComponent<LayoutElement>();
            textRowSize.preferredHeight = 88;
            textRowSize.flexibleHeight = 0;
            var textLayout = textRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            textLayout.childAlignment = TextAnchor.MiddleCenter;
            textLayout.spacing = 24;
            textLayout.childControlWidth = true;
            textLayout.childControlHeight = true;
            textLayout.childForceExpandWidth = false;
            textLayout.childForceExpandHeight = true;
            var textOptionTemplate = MakeTextOptionTemplate(textRow);

            var pickOne = pickContent.gameObject.AddComponent<PickOneBoard>();
            Set(pickOne, "content", pickContent.gameObject);
            Set(pickOne, "table", tableView);
            Set(pickOne, "paperRow", paperRow);
            Set(pickOne, "paperTemplate", paperTemplate);
            Set(pickOne, "textRow", textRow);
            Set(pickOne, "textTemplate", textOptionTemplate);
            pickContent.gameObject.SetActive(false);

            // spot_region: one picture with pressable areas on it. PlaceholderArtBuilder draws
            // the floor plan in the same 1400 x 600 proportion.
            var spotContent = MakeRect("SpotRegion", puzzlePanel, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -PuzzleHeader));
            var spotFrame = MakePanel("Frame", spotContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Line);
            spotFrame.sizeDelta = new Vector2(1416, 616);
            spotFrame.anchoredPosition = new Vector2(0, 2);
            var spotPicture = MakeArtSlot("Picture", spotFrame, catalog, 30);
            Stretch((RectTransform)spotPicture.transform, 8, 8, 8, 8);
            var regionLayer = MakeRect("Regions", spotFrame, Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -8));
            var regionTemplate = MakeRegionTemplate(regionLayer);

            var spotRegion = spotContent.gameObject.AddComponent<SpotRegionBoard>();
            Set(spotRegion, "content", spotContent.gameObject);
            Set(spotRegion, "picture", spotPicture);
            Set(spotRegion, "layer", regionLayer);
            Set(spotRegion, "template", regionTemplate);
            spotContent.gameObject.SetActive(false);

            // enter_number: a table or a picture to work from on the left, the number pad on the right.
            const float padWidth = 440f;
            var numberContent = MakeRect("EnterNumber", puzzlePanel, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -PuzzleHeader));
            var numberSource = MakeRect("Source", numberContent, Vector2.zero, Vector2.one, new Vector2(40, 16), new Vector2(-(padWidth + 80), -6));
            var numberTable = MakeTable(numberSource);
            // The floor plan is 1400 x 600; it is shown as large as the room beside the pad allows.
            var numberFrame = MakePanel("PictureFrame", numberSource, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Line);
            numberFrame.sizeDelta = new Vector2(1336, 580);
            var numberPicture = MakeArtSlot("Picture", numberFrame, catalog, 30);
            Stretch((RectTransform)numberPicture.transform, 8, 8, 8, 8);
            numberFrame.gameObject.SetActive(false);

            var pad = MakeRect("Pad", numberContent, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, Vector2.zero);
            pad.pivot = new Vector2(1, 0.5f);
            pad.sizeDelta = new Vector2(padWidth, 566);
            pad.anchoredPosition = new Vector2(-40, 4);
            var numberBox = MakePanel("Entry", pad, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -112), Vector2.zero, Edge);
            var entryText = MakeText("Number", numberBox, bold, 76, Paper, TextAlignmentOptions.MidlineRight);
            Stretch(entryText.rectTransform, 24, 0, 150, 0);
            entryText.textWrappingMode = TextWrappingModes.NoWrap;
            var unitText = MakeText("Unit", numberBox, regular, 40, Muted, TextAlignmentOptions.MidlineLeft);
            unitText.rectTransform.anchorMin = new Vector2(1, 0);
            unitText.rectTransform.anchorMax = new Vector2(1, 1);
            unitText.rectTransform.pivot = new Vector2(1, 0.5f);
            unitText.rectTransform.sizeDelta = new Vector2(134, 0);
            unitText.rectTransform.anchoredPosition = Vector2.zero;
            unitText.textWrappingMode = TextWrappingModes.NoWrap;
            var keys = MakeRect("Keys", pad, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 432));
            var keyGrid = keys.gameObject.AddComponent<GridLayoutGroup>();
            keyGrid.cellSize = new Vector2(136, 96);
            keyGrid.spacing = new Vector2(16, 16);
            keyGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            keyGrid.constraintCount = 3;
            keyGrid.childAlignment = TextAnchor.MiddleCenter;

            var enterNumber = numberContent.gameObject.AddComponent<EnterNumberBoard>();
            // Laid out as a telephone pad is not: 7 8 9 on top, as on a calculator, since this is for sums.
            foreach (int digit in new[] { 7, 8, 9, 4, 5, 6, 1, 2, 3 })
                UnityEventTools.AddIntPersistentListener(MakeKey(keys, digit.ToString(), Edge, Paper).onClick, enterNumber.PressDigit, digit);
            UnityEventTools.AddPersistentListener(MakeKey(keys, UiText.Erase, Surface, Paper).onClick, enterNumber.Erase);
            UnityEventTools.AddIntPersistentListener(MakeKey(keys, "0", Edge, Paper).onClick, enterNumber.PressDigit, 0);
            var confirmKey = MakeKey(keys, UiText.Confirm, Accent, Night);
            UnityEventTools.AddPersistentListener(confirmKey.onClick, enterNumber.Confirm);
            Set(enterNumber, "content", numberContent.gameObject);
            Set(enterNumber, "table", numberTable);
            Set(enterNumber, "pictureFrame", numberFrame.gameObject);
            Set(enterNumber, "picture", numberPicture);
            Set(enterNumber, "entryText", entryText);
            Set(enterNumber, "unitText", unitText);
            Set(enterNumber, "confirmButton", confirmKey);
            Set(enterNumber, "confirmGroup", confirmKey.gameObject.AddComponent<CanvasGroup>());
            numberContent.gameObject.SetActive(false);

            // find_differences: two pictures side by side, a row of marks over them. The second is pressed.
            var diffContent = MakeRect("FindDifferences", puzzlePanel, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -PuzzleHeader));
            var tallyRow = MakeRect("Tally", diffContent, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            tallyRow.pivot = new Vector2(0.5f, 1);
            tallyRow.sizeDelta = new Vector2(600, 30);
            tallyRow.anchoredPosition = new Vector2(0, -34);
            var tallyLayout = tallyRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            tallyLayout.childAlignment = TextAnchor.MiddleCenter;
            tallyLayout.spacing = 16;
            tallyLayout.childControlWidth = false;
            tallyLayout.childControlHeight = false;
            tallyLayout.childForceExpandWidth = false;
            tallyLayout.childForceExpandHeight = false;
            var tallyMark = MakePanel("MarkTemplate", tallyRow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Line);
            tallyMark.sizeDelta = new Vector2(26, 26);
            tallyMark.gameObject.SetActive(false);

            // The plans are 1400 x 600. Two of them fit across the screen at 900 wide.
            var diffSize = new Vector2(916, 402);
            var diffFirst = MakePanel("First", diffContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Line);
            diffFirst.sizeDelta = diffSize;
            diffFirst.anchoredPosition = new Vector2(-474, -30);
            var diffFirstPicture = MakeArtSlot("Picture", diffFirst, catalog, 30);
            Stretch((RectTransform)diffFirstPicture.transform, 8, 8, 8, 8);
            // The one that is pressed carries the amber frame.
            var diffSecond = MakePanel("Second", diffContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Accent);
            diffSecond.sizeDelta = diffSize;
            diffSecond.anchoredPosition = new Vector2(474, -30);
            var diffSecondPicture = MakeArtSlot("Picture", diffSecond, catalog, 30);
            Stretch((RectTransform)diffSecondPicture.transform, 8, 8, 8, 8);
            diffSecondPicture.GetComponent<Image>().raycastTarget = true;
            var ringLayer = MakeRect("Rings", diffSecond, Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -8));
            var ring = MakeRing(ringLayer);

            var findDifferences = diffContent.gameObject.AddComponent<FindDifferencesBoard>();
            Set(findDifferences, "content", diffContent.gameObject);
            Set(findDifferences, "first", diffFirstPicture);
            Set(findDifferences, "second", diffSecondPicture);
            Set(findDifferences, "layer", ringLayer);
            Set(findDifferences, "ringTemplate", ring.gameObject);
            Set(findDifferences, "tally", tallyRow);
            Set(findDifferences, "tallyTemplate", tallyMark.GetComponent<Image>());
            SetColor(findDifferences, "foundColor", RedPen);
            SetColor(findDifferences, "openColor", Line);
            Set(diffSecondPicture.gameObject.AddComponent<PicturePress>(), "board", findDifferences);
            diffContent.gameObject.SetActive(false);

            // pick_part: sheets side by side, each divided into parts that can be pressed.
            var partContent = MakeRect("PickPart", puzzlePanel, Vector2.zero, Vector2.one, new Vector2(40, 24), new Vector2(-40, -(PuzzleHeader + 6)));
            var partRowLayout = partContent.gameObject.AddComponent<HorizontalLayoutGroup>();
            partRowLayout.childAlignment = TextAnchor.MiddleCenter;
            partRowLayout.spacing = 40;
            partRowLayout.childControlWidth = false;
            partRowLayout.childControlHeight = false;
            partRowLayout.childForceExpandWidth = false;
            partRowLayout.childForceExpandHeight = false;
            var partPaperTemplate = MakePaperTemplate(partContent, catalog);
            var partTemplate = MakePartTemplate(partContent);
            var pickPart = partContent.gameObject.AddComponent<PickPartBoard>();
            Set(pickPart, "content", partContent.gameObject);
            Set(pickPart, "paperRow", partContent);
            Set(pickPart, "paperTemplate", partPaperTemplate);
            Set(pickPart, "partTemplate", partTemplate);
            partContent.gameObject.SetActive(false);

            // order_cards: a row of cards to swap into order, and a button to hand the row in.
            var orderContent = MakeRect("OrderCards", puzzlePanel, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -PuzzleHeader));
            var orderRow = MakeRect("Row", orderContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            orderRow.sizeDelta = new Vector2(1760, 380);
            orderRow.anchoredPosition = new Vector2(0, 62);
            var orderLayout = orderRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            orderLayout.spacing = 20;
            orderLayout.childAlignment = TextAnchor.MiddleCenter;
            orderLayout.childControlWidth = true;
            orderLayout.childControlHeight = true;
            orderLayout.childForceExpandWidth = false;
            orderLayout.childForceExpandHeight = true;
            var orderTemplate = MakeOrderCardTemplate(orderRow);
            var orderConfirm = MakeBigButton("Confirm", orderContent, UiText.Confirm);
            var confirmRect = (RectTransform)orderConfirm.transform;
            confirmRect.anchorMin = confirmRect.anchorMax = new Vector2(0.5f, 0);
            confirmRect.pivot = new Vector2(0.5f, 0);
            confirmRect.sizeDelta = new Vector2(320, 88);
            confirmRect.anchoredPosition = new Vector2(0, 22);

            var orderCards = orderContent.gameObject.AddComponent<OrderCardsBoard>();
            Set(orderCards, "content", orderContent.gameObject);
            Set(orderCards, "row", orderRow);
            Set(orderCards, "template", orderTemplate);
            Set(orderCards, "confirmButton", orderConfirm);
            orderContent.gameObject.SetActive(false);

            // match_pairs: a column of cards on each side and a button to hand the pairs in.
            var matchContent = MakeRect("MatchPairs", puzzlePanel, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -PuzzleHeader));
            var matchLeft = MakeMatchColumn("Left", matchContent, -470);
            var matchRight = MakeMatchColumn("Right", matchContent, 470);
            var matchTemplate = MakeMatchCardTemplate(matchContent);
            var matchConfirm = MakeBigButton("Confirm", matchContent, UiText.Confirm);
            var matchConfirmRect = (RectTransform)matchConfirm.transform;
            matchConfirmRect.anchorMin = matchConfirmRect.anchorMax = new Vector2(0.5f, 0);
            matchConfirmRect.pivot = new Vector2(0.5f, 0);
            matchConfirmRect.sizeDelta = new Vector2(320, 88);
            matchConfirmRect.anchoredPosition = new Vector2(0, 22);

            var matchPairs = matchContent.gameObject.AddComponent<MatchPairsBoard>();
            Set(matchPairs, "content", matchContent.gameObject);
            Set(matchPairs, "leftColumn", matchLeft);
            Set(matchPairs, "rightColumn", matchRight);
            Set(matchPairs, "template", matchTemplate);
            Set(matchPairs, "confirmButton", matchConfirm);
            matchContent.gameObject.SetActive(false);

            // fill_blanks: sentences with blanks in them, a row of word cards, and a button to hand them in.
            var fillContent = MakeRect("FillBlanks", puzzlePanel, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -PuzzleHeader));
            var fillLines = MakeRect("Lines", fillContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            fillLines.sizeDelta = new Vector2(1800, 340);
            fillLines.anchoredPosition = new Vector2(0, 112);
            var fillLinesLayout = fillLines.gameObject.AddComponent<VerticalLayoutGroup>();
            fillLinesLayout.spacing = 12;
            fillLinesLayout.childAlignment = TextAnchor.MiddleCenter;
            fillLinesLayout.childControlWidth = true;
            fillLinesLayout.childControlHeight = true;
            fillLinesLayout.childForceExpandWidth = true;
            fillLinesLayout.childForceExpandHeight = false;
            var fillRow = MakeRect("RowTemplate", fillLines, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            fillRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 72;
            var fillRowLayout = fillRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            fillRowLayout.spacing = 12;
            fillRowLayout.childAlignment = TextAnchor.MiddleCenter;
            fillRowLayout.childControlWidth = true;
            fillRowLayout.childControlHeight = true;
            fillRowLayout.childForceExpandWidth = false;
            fillRowLayout.childForceExpandHeight = false;
            fillRow.gameObject.SetActive(false);
            var fillText = MakeText("TextTemplate", fillContent, regular, 38, Paper, TextAlignmentOptions.Midline);
            fillText.textWrappingMode = TextWrappingModes.NoWrap;
            fillText.gameObject.SetActive(false);
            var fillCard = MakeFillCardTemplate(fillContent);
            var fillWords = MakeRect("Words", fillContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            fillWords.sizeDelta = new Vector2(1800, 80);
            fillWords.anchoredPosition = new Vector2(0, -132);
            var fillWordsLayout = fillWords.gameObject.AddComponent<HorizontalLayoutGroup>();
            fillWordsLayout.spacing = 20;
            fillWordsLayout.childAlignment = TextAnchor.MiddleCenter;
            fillWordsLayout.childControlWidth = true;
            fillWordsLayout.childControlHeight = true;
            fillWordsLayout.childForceExpandWidth = false;
            fillWordsLayout.childForceExpandHeight = false;
            var fillConfirm = MakeBigButton("Confirm", fillContent, UiText.Confirm);
            var fillConfirmRect = (RectTransform)fillConfirm.transform;
            fillConfirmRect.anchorMin = fillConfirmRect.anchorMax = new Vector2(0.5f, 0);
            fillConfirmRect.pivot = new Vector2(0.5f, 0);
            fillConfirmRect.sizeDelta = new Vector2(320, 88);
            fillConfirmRect.anchoredPosition = new Vector2(0, 22);

            var fillBlanks = fillContent.gameObject.AddComponent<FillBlanksBoard>();
            Set(fillBlanks, "content", fillContent.gameObject);
            Set(fillBlanks, "linesColumn", fillLines);
            Set(fillBlanks, "rowTemplate", fillRow);
            Set(fillBlanks, "textTemplate", fillText);
            Set(fillBlanks, "cardTemplate", fillCard);
            Set(fillBlanks, "wordsRow", fillWords);
            Set(fillBlanks, "confirmButton", fillConfirm);
            fillContent.gameObject.SetActive(false);

            background.gameObject.SetActive(false);
            portrait.gameObject.SetActive(false);
            hotspotLayer.gameObject.SetActive(false);
            puzzlePanel.gameObject.SetActive(false);

            // Chat: an office PC window over the whole scene area. Messages pile up from the bottom
            // and older ones slide out of sight at the top.
            var chatPanel = MakePanel("Chat", stage, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Night, true);
            var chatWindow = MakePanel("Window", chatPanel, Vector2.zero, Vector2.one, new Vector2(120, 24), new Vector2(-120, -24), Surface);
            var chatHeader = MakePanel("Header", chatWindow, new Vector2(0, 1), Vector2.one, new Vector2(0, -72), Vector2.zero, Edge);
            var chatTitle = MakeText("Title", chatHeader, bold, 32, Paper, TextAlignmentOptions.MidlineLeft);
            Stretch(chatTitle.rectTransform, 32, 0, 32, 0);
            var chatViewport = MakeRect("Viewport", chatWindow, Vector2.zero, Vector2.one, new Vector2(36, 20), new Vector2(-36, -92));
            chatViewport.gameObject.AddComponent<RectMask2D>();
            var chatList = MakeRect("Messages", chatViewport, Vector2.zero, new Vector2(1, 0), Vector2.zero, Vector2.zero);
            chatList.pivot = new Vector2(0.5f, 0);
            var chatLayout = chatList.gameObject.AddComponent<VerticalLayoutGroup>();
            chatLayout.spacing = 14;
            chatLayout.childAlignment = TextAnchor.LowerCenter;
            chatLayout.childControlWidth = true;
            chatLayout.childControlHeight = true;
            chatLayout.childForceExpandWidth = true;
            chatLayout.childForceExpandHeight = false;
            chatList.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var chatOther = MakeChatBubbleTemplate(chatList, ChatSide.Other);
            var chatMe = MakeChatBubbleTemplate(chatList, ChatSide.Me);
            var chatNote = MakeChatBubbleTemplate(chatList, ChatSide.Note);
            chatPanel.gameObject.SetActive(false);

            // ---- status bar: chapter name, current location ----
            var bar = MakePanel("StatusBar", canvas, new Vector2(0, 1), Vector2.one, new Vector2(0, -BarHeight), Vector2.zero, BarColor);
            var chapterLabel = MakeText("ChapterLabel", bar, bold, 34, Paper, TextAlignmentOptions.MidlineLeft);
            Stretch(chapterLabel.rectTransform, 40, 0, 40, 0);
            var locationLabel = MakeText("LocationLabel", bar, regular, 32, Muted, TextAlignmentOptions.Center);
            Stretch(locationLabel.rectTransform, 40, 0, 40, 0);

            // ---- dialogue box: dark edge, paper inside, name tag on the top-left edge ----
            var box = MakePanel("DialogueBox", canvas, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, BoxHeight), SceneBack);
            var frame = MakePanel("Frame", box, Vector2.zero, Vector2.one, new Vector2(24, 20), new Vector2(-24, -16), Line);
            var paper = MakePanel("Paper", frame, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2), Surface);
            var body = MakeText("Body", paper, regular, 44, Paper, TextAlignmentOptions.TopLeft);
            Stretch(body.rectTransform, 50, 52, 50, 24);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.lineSpacing = 8;

            // A smaller line kept at the bottom of the box while the body changes: a puzzle's question
            // stays here under a hint or a wrong answer. It ends left of the buttons.
            var note = MakeText("Note", paper, regular, 28, Muted, TextAlignmentOptions.BottomLeft);
            Stretch(note.rectTransform, 50, 156, 620, 14);
            note.textWrappingMode = TextWrappingModes.Normal;
            note.overflowMode = TextOverflowModes.Ellipsis;

            // Red pen mark for a contradiction. Same rectangle as the body text, drawn over it.
            var markLayer = MakeRect("ContradictionMark", paper, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Stretch(markLayer, 50, 52, 50, 24);
            var topLeft = new Vector2(0, 1);
            var markLine = MakePanel("LineTemplate", markLayer, topLeft, topLeft, Vector2.zero, Vector2.zero, RedPen);
            markLine.pivot = new Vector2(0, 1);
            markLine.gameObject.SetActive(false);
            var markNote = MakeText("Note", markLayer, bold, 36, RedPen, TextAlignmentOptions.TopRight);
            markNote.rectTransform.anchorMin = markNote.rectTransform.anchorMax = topLeft;
            markNote.rectTransform.pivot = new Vector2(1, 1);
            markNote.rectTransform.sizeDelta = new Vector2(600, 52);
            markNote.rectTransform.localRotation = Quaternion.Euler(0, 0, 3);
            markNote.textWrappingMode = TextWrappingModes.NoWrap;
            markLayer.gameObject.SetActive(false);

            var nameTag = MakePanel("NameTag", frame, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero, Edge);
            nameTag.pivot = new Vector2(0, 0.5f);
            nameTag.sizeDelta = new Vector2(300, 72);
            nameTag.anchoredPosition = new Vector2(44, 0);
            var nameText = MakeText("Name", nameTag, bold, 36, Accent, TextAlignmentOptions.Center);
            // The tag is at least 300 wide and grows to the right for a longer name ("청소 여사님의 말 1/3").
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            nameText.gameObject.AddComponent<LayoutElement>().minWidth = 220;
            var nameLayout = nameTag.gameObject.AddComponent<HorizontalLayoutGroup>();
            nameLayout.padding = new RectOffset(40, 40, 0, 0);
            nameLayout.childAlignment = TextAnchor.MiddleCenter;
            nameLayout.childControlWidth = true;
            nameLayout.childControlHeight = true;
            nameLayout.childForceExpandWidth = true;
            nameLayout.childForceExpandHeight = true;
            nameTag.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            var next = MakePanel("NextMarker", paper, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, Vector2.zero, Edge);
            next.pivot = new Vector2(1, 0);
            next.sizeDelta = new Vector2(132, 54);
            next.anchoredPosition = new Vector2(-20, 16);
            var nextText = MakeText("Label", next, bold, 30, Accent, TextAlignmentOptions.Center);
            Stretch(nextText.rectTransform);
            nextText.text = "다음";

            // Whole-screen press area for dialogue. Sits under the buttons so they stay pressable.
            // Stops below the status bar, so the notebook button works during dialogue too.
            var press = MakePanel("PressArea", canvas, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -BarHeight), Clear, true);
            var pressButton = press.gameObject.AddComponent<Button>();
            pressButton.transition = Selectable.Transition.None;
            press.gameObject.SetActive(false);

            // The same for the chat screen: a press anywhere brings the next message.
            var chatPress = MakePanel("ChatPressArea", canvas, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -BarHeight), Clear, true);
            var chatPressButton = chatPress.gameObject.AddComponent<Button>();
            chatPressButton.transition = Selectable.Transition.None;
            chatPress.gameObject.SetActive(false);

            // Button row at the bottom right of the dialogue box. Its own layer, above the press area.
            var choiceLayer = MakeRect("Choices", canvas, Vector2.zero, new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, BoxHeight));
            var row = MakeRect("Row", choiceLayer, Vector2.zero, new Vector2(1, 0), Vector2.zero, Vector2.zero);
            row.pivot = new Vector2(1, 0);
            row.offsetMin = new Vector2(80, 42);
            row.offsetMax = new Vector2(-50, 42 + 64);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.LowerRight;
            layout.spacing = 16;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            var choiceTemplate = MakeChoiceTemplate(row);
            row.gameObject.SetActive(false);

            // The move list: the floors of the building over the scene area, dimmed behind.
            var floorPanel = MakePanel("FloorPanel", canvas, Vector2.zero, Vector2.one, new Vector2(0, BoxHeight), new Vector2(0, -BarHeight), new Color(Night.r, Night.g, Night.b, 0.72f), true);
            var floorArea = MakeRect("Area", floorPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            floorArea.sizeDelta = new Vector2(1640, 640);
            var floorTag = MakeText("TagTemplate", floorArea, bold, 44, Muted, TextAlignmentOptions.Right);
            floorTag.textWrappingMode = TextWrappingModes.NoWrap;
            floorTag.gameObject.SetActive(false);
            var floorPlace = MakeChoiceTemplate(floorArea);
            floorPlace.gameObject.name = "PlaceTemplate";
            floorPanel.gameObject.SetActive(false);

            // Notebook button on the status bar, with the evidence count.
            var notebookButtonRect = MakePanel("NotebookButton", bar, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, Vector2.zero, Edge, true);
            notebookButtonRect.pivot = new Vector2(1, 0.5f);
            notebookButtonRect.sizeDelta = new Vector2(200, 56);
            notebookButtonRect.anchoredPosition = new Vector2(-30, 0);
            var notebookButton = notebookButtonRect.gameObject.AddComponent<Button>();
            notebookButton.transition = Selectable.Transition.None;
            var countLabel = MakeText("Label", notebookButtonRect, bold, 30, Paper, TextAlignmentOptions.Center);
            Stretch(countLabel.rectTransform);
            // A dot, not a number: a question has come up that the player has not looked at yet.
            var unseenDot = MakePanel("UnseenDot", notebookButtonRect, new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero, Accent);
            unseenDot.pivot = new Vector2(1, 1);
            unseenDot.sizeDelta = new Vector2(16, 16);
            unseenDot.anchoredPosition = new Vector2(-12, -10);
            unseenDot.gameObject.SetActive(false);

            // The ride between floors: over everything below the notices. A press ends it.
            var rideVeil = MakePanel("FloorRide", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Night, true);
            var rideFade = rideVeil.gameObject.AddComponent<CanvasGroup>();
            var rideButton = rideVeil.gameObject.AddComponent<Button>();
            rideButton.transition = Selectable.Transition.None;
            var rideLabel = MakeText("Floor", rideVeil, bold, 260, Paper, TextAlignmentOptions.Center);
            rideLabel.textWrappingMode = TextWrappingModes.NoWrap;
            rideVeil.gameObject.SetActive(false);

            // Notice for new evidence: top of the scene area.
            var toastLayer = MakeRect("Toast", canvas, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            toastLayer.pivot = new Vector2(0.5f, 1);
            toastLayer.anchoredPosition = new Vector2(0, -(BarHeight + 24));
            var toastBox = MakePanel("Box", toastLayer, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero, Edge);
            toastBox.pivot = new Vector2(0.5f, 1);
            var toastLayout = toastBox.gameObject.AddComponent<HorizontalLayoutGroup>();
            toastLayout.padding = new RectOffset(36, 36, 14, 14);
            toastLayout.childControlWidth = true;
            toastLayout.childControlHeight = true;
            toastLayout.childForceExpandWidth = false;
            toastLayout.childForceExpandHeight = false;
            var toastFitter = toastBox.gameObject.AddComponent<ContentSizeFitter>();
            toastFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            toastFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var toastLabel = MakeText("Label", toastBox, bold, 32, Paper, TextAlignmentOptions.Center);
            toastLabel.textWrappingMode = TextWrappingModes.NoWrap;
            toastBox.gameObject.SetActive(false);

            // Notebook panel: over the scene area. The dim backdrop blocks presses on what is behind.
            var notebookPanel = MakePanel("Notebook", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.55f), true);
            var bookFrame = MakePanel("Frame", notebookPanel, Vector2.zero, Vector2.one, new Vector2(60, BoxHeight + 10), new Vector2(-60, -(BarHeight + 20)), Line);
            var bookPaper = MakePanel("Paper", bookFrame, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2), Surface);
            var bookTitle = MakeText("Title", bookPaper, bold, 40, Paper, TextAlignmentOptions.MidlineLeft);
            bookTitle.rectTransform.anchorMin = new Vector2(0, 1);
            bookTitle.rectTransform.anchorMax = new Vector2(1, 1);
            bookTitle.rectTransform.pivot = new Vector2(0.5f, 1);
            bookTitle.rectTransform.offsetMin = new Vector2(40, -84);
            bookTitle.rectTransform.offsetMax = new Vector2(-40, -12);
            bookTitle.text = UiText.Notebook;

            var closeRect = MakePanel("CloseButton", bookPaper, new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero, Edge, true);
            closeRect.pivot = new Vector2(1, 1);
            closeRect.sizeDelta = new Vector2(150, 56);
            closeRect.anchoredPosition = new Vector2(-30, -20);
            var closeButton = closeRect.gameObject.AddComponent<Button>();
            closeButton.transition = Selectable.Transition.None;
            var closeLabel = MakeText("Label", closeRect, bold, 30, Paper, TextAlignmentOptions.Center);
            Stretch(closeLabel.rectTransform);
            closeLabel.text = UiText.NotebookClose;

            var bookHint = MakeText("Hint", bookPaper, regular, 28, Accent, TextAlignmentOptions.MidlineRight);
            bookHint.rectTransform.anchorMin = new Vector2(0, 1);
            bookHint.rectTransform.anchorMax = new Vector2(1, 1);
            bookHint.rectTransform.pivot = new Vector2(0.5f, 1);
            bookHint.rectTransform.offsetMin = new Vector2(560, -84);
            bookHint.rectTransform.offsetMax = new Vector2(-210, -12);
            bookHint.textWrappingMode = TextWrappingModes.NoWrap;
            bookHint.overflowMode = TextOverflowModes.Ellipsis;

            var emptyNote = MakeText("EmptyNote", bookPaper, regular, 36, Muted, TextAlignmentOptions.Center);
            Stretch(emptyNote.rectTransform, 40, 96, 40, 30);
            emptyNote.text = UiText.NotebookEmpty;

            // Scrolling list of cards, two across.
            var scrollRect = MakeRect("Scroll", bookPaper, Vector2.zero, Vector2.one, new Vector2(30, 24), new Vector2(-30, -96));
            scrollRect.gameObject.AddComponent<RectMask2D>();
            var scrollCatcher = scrollRect.gameObject.AddComponent<Image>();
            scrollCatcher.color = Clear;
            scrollCatcher.raycastTarget = true;
            var cardList = MakeRect("List", scrollRect, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            cardList.pivot = new Vector2(0.5f, 1);
            var grid = cardList.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(850, 170);
            grid.spacing = new Vector2(20, 16);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;
            var listFitter = cardList.gameObject.AddComponent<ContentSizeFitter>();
            listFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
            scroll.content = cardList;
            scroll.viewport = scrollRect;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40;
            var cardTemplate = MakeCardTemplate(cardList, catalog);

            // The two pages of the notebook, picked beside its title.
            var evidenceTab = MakeTab("EvidenceTab", bookPaper, 180, UiText.TabEvidence, out var evidenceTabMark);
            var questionsTab = MakeTab("QuestionsTab", bookPaper, 360, UiText.TabQuestions, out var questionsTabMark);

            // Questions page: one card per row.
            var questionScrollRect = MakeRect("QuestionScroll", bookPaper, Vector2.zero, Vector2.one, new Vector2(30, 24), new Vector2(-30, -96));
            questionScrollRect.gameObject.AddComponent<RectMask2D>();
            var questionCatcher = questionScrollRect.gameObject.AddComponent<Image>();
            questionCatcher.color = Clear;
            questionCatcher.raycastTarget = true;
            var questionList = MakeRect("List", questionScrollRect, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            questionList.pivot = new Vector2(0.5f, 1);
            var questionColumn = questionList.gameObject.AddComponent<VerticalLayoutGroup>();
            questionColumn.spacing = 16;
            questionColumn.childControlWidth = true;
            questionColumn.childControlHeight = true;
            questionColumn.childForceExpandWidth = true;
            questionColumn.childForceExpandHeight = false;
            questionList.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var questionScroll = questionScrollRect.gameObject.AddComponent<ScrollRect>();
            questionScroll.content = questionList;
            questionScroll.viewport = questionScrollRect;
            questionScroll.horizontal = false;
            questionScroll.movementType = ScrollRect.MovementType.Clamped;
            questionScroll.scrollSensitivity = 40;
            var questionTemplate = MakeQuestionTemplate(questionList);
            var pastHeader = MakeText("PastHeader", questionList, bold, 28, Muted, TextAlignmentOptions.MidlineLeft);
            pastHeader.text = UiText.PastQuestions;
            pastHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 52;
            pastHeader.gameObject.SetActive(false);
            questionScrollRect.gameObject.SetActive(false);

            // Answering page: the question and its slots sit above the evidence list.
            const float answerHeight = 168f;
            var answerHeader = MakePanel("AnswerHeader", bookPaper, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(30, -(96 + answerHeight)), new Vector2(-30, -96), Edge);
            var answerQuestion = MakeText("Question", answerHeader, bold, 36, Paper, TextAlignmentOptions.TopLeft);
            Stretch(answerQuestion.rectTransform, 28, 16, 560, 104);
            answerQuestion.textWrappingMode = TextWrappingModes.NoWrap;
            answerQuestion.overflowMode = TextOverflowModes.Ellipsis;
            var answerSlots = MakeText("Slots", answerHeader, regular, 30, Paper, TextAlignmentOptions.TopLeft);
            Stretch(answerSlots.rectTransform, 28, 70, 28, 56);
            answerSlots.textWrappingMode = TextWrappingModes.NoWrap;
            var answerMessage = MakeText("Message", answerHeader, regular, 28, Accent, TextAlignmentOptions.TopLeft);
            Stretch(answerMessage.rectTransform, 28, 118, 28, 8);
            answerMessage.textWrappingMode = TextWrappingModes.NoWrap;
            answerMessage.overflowMode = TextOverflowModes.Ellipsis;
            var answerButton = MakeHeaderButton("Answer", answerHeader, -24, UiText.Answer, Accent, Night);
            var answerButtonGroup = answerButton.gameObject.AddComponent<CanvasGroup>();
            var questionHintButton = MakeHeaderButton("Hint", answerHeader, -190, UiText.Hint, Surface, Paper);
            var questionBackButton = MakeHeaderButton("Back", answerHeader, -356, UiText.Back, Surface, Paper);
            answerHeader.gameObject.SetActive(false);
            notebookPanel.gameObject.SetActive(false);

            // ---- title and closing screens: over the whole canvas, status bar included ----
            var titlePanel = MakePanel("TitleScreen", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, SceneBack, true);
            // The title picture, when there is one (Art/Final/bg_title.png). Without the file the screen is plain.
            var titlePicture = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Final/bg_title.png");
            if (titlePicture != null)
            {
                var picture = MakePanel("Picture", titlePanel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
                var pictureImage = picture.GetComponent<Image>();
                pictureImage.sprite = titlePicture;
                pictureImage.raycastTarget = false;
                // A veil over it, so the name and the buttons read on any picture.
                var veil = MakePanel("Veil", titlePanel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.05f, 0.09f, 0.45f));
                veil.GetComponent<Image>().raycastTarget = false;
            }
            var titleText = MakeText("Title", titlePanel, bold, 180, Paper, TextAlignmentOptions.Center);
            Stretch(titleText.rectTransform, 0, 150, 0, 610);
            titleText.text = UiText.GameTitle;
            var titleRule = MakePanel("Rule", titlePanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Accent);
            titleRule.sizeDelta = new Vector2(520, 6);
            titleRule.anchoredPosition = new Vector2(0, 80);
            // Three buttons of 96 with 24 between them: 336 high. Starting 40 below the middle leaves 164 under the last one.
            var titleButtons = MakeButtonColumn("Buttons", titlePanel, new Vector2(0, -40));
            var newGameButton = MakeBigButton("NewGame", titleButtons, UiText.NewGame);
            var continueButton = MakeBigButton("Continue", titleButtons, UiText.ContinueGame);
            var soundButton = MakeBigButton("Sound", titleButtons, UiText.SoundOn);
            titlePanel.gameObject.SetActive(false);

            var endingPanel = MakePanel("EndingScreen", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, SceneBack, true);
            var endingTitle = MakeText("Title", endingPanel, bold, 84, Paper, TextAlignmentOptions.Center);
            Stretch(endingTitle.rectTransform, 80, 110, 80, 850);
            var endingRule = MakePanel("Rule", endingPanel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero, Accent);
            endingRule.sizeDelta = new Vector2(420, 6);
            endingRule.anchoredPosition = new Vector2(0, -250);
            var endingBody = MakeText("Body", endingPanel, regular, 44, Paper, TextAlignmentOptions.Top);
            Stretch(endingBody.rectTransform, 200, 290, 200, 660);
            endingBody.textWrappingMode = TextWrappingModes.Normal;
            var endingCount = MakeText("Count", endingPanel, bold, 38, Accent, TextAlignmentOptions.Center);
            Stretch(endingCount.rectTransform, 200, 450, 200, 570);
            var endingList = MakeText("List", endingPanel, regular, 34, Muted, TextAlignmentOptions.Top);
            Stretch(endingList.rectTransform, 200, 530, 200, 220);
            endingList.lineSpacing = 6;
            endingList.textWrappingMode = TextWrappingModes.Normal;
            // Twelve names and four open questions still have to end above the button.
            endingList.enableAutoSizing = true;
            endingList.fontSizeMax = 34;
            endingList.fontSizeMin = 20;
            var endingButtons = MakeButtonColumn("Buttons", endingPanel, Vector2.zero);
            var endingRowRect = (RectTransform)endingButtons;
            endingRowRect.anchorMin = endingRowRect.anchorMax = new Vector2(0.5f, 0);
            endingRowRect.pivot = new Vector2(0.5f, 0);
            endingRowRect.anchoredPosition = new Vector2(0, 90);
            var endingButton = MakeBigButton("Back", endingButtons, UiText.BackToTitle);
            endingPanel.gameObject.SetActive(false);

            // ---- logic ----
            var game = new GameObject("Game");
            var view = game.AddComponent<DialogueView>();
            Set(view, "box", box.gameObject);
            Set(view, "nameTag", nameTag.gameObject);
            Set(view, "nameText", nameText);
            Set(view, "bodyText", body);
            Set(view, "nextMarker", next.gameObject);
            Set(view, "noteText", note);

            var player = game.AddComponent<DialoguePlayer>();
            Set(player, "view", view);
            Set(player, "background", background);
            Set(player, "portrait", portrait);
            Set(player, "pressArea", press.gameObject);

            var explore = game.AddComponent<ExploreView>();
            Set(explore, "layer", hotspotLayer);
            Set(explore, "template", hotspotTemplate);

            var choices = game.AddComponent<ChoiceBar>();
            Set(choices, "row", row);
            Set(choices, "template", choiceTemplate);

            var floors = game.AddComponent<FloorPanel>();
            Set(floors, "panel", floorPanel.gameObject);
            Set(floors, "area", floorArea);
            Set(floors, "tagTemplate", floorTag);
            Set(floors, "placeTemplate", floorPlace);
            SetColor(floors, "currentFloorColor", Accent);
            SetColor(floors, "otherFloorColor", Muted);

            var ride = game.AddComponent<FloorRide>();
            Set(ride, "veil", rideVeil.gameObject);
            Set(ride, "fade", rideFade);
            Set(ride, "label", rideLabel);
            UnityEventTools.AddPersistentListener(rideButton.onClick, ride.Skip);

            var puzzle = game.AddComponent<PuzzleView>();
            Set(puzzle, "panel", puzzlePanel.gameObject);
            Set(puzzle, "numberText", puzzleNumber);
            Set(puzzle, "titleText", puzzleTitle);
            SetList(puzzle, "boards", pickOne, spotRegion, orderCards, matchPairs, fillBlanks, enterNumber, pickPart, findDifferences);

            var mark = game.AddComponent<ContradictionMark>();
            Set(mark, "layer", markLayer);
            Set(mark, "lineTemplate", markLine.GetComponent<Image>());
            Set(mark, "note", markNote);

            var notebook = game.AddComponent<NotebookView>();
            Set(notebook, "panel", notebookPanel.gameObject);
            Set(notebook, "list", cardList);
            Set(notebook, "template", cardTemplate);
            Set(notebook, "emptyNote", emptyNote.gameObject);
            Set(notebook, "countLabel", countLabel);
            Set(notebook, "hint", bookHint);
            Set(notebook, "unseenDot", unseenDot.gameObject);
            Set(notebook, "evidenceScroll", scrollRect);
            Set(notebook, "questionScroll", questionScrollRect.gameObject);
            Set(notebook, "questionList", questionList);
            Set(notebook, "questionTemplate", questionTemplate);
            Set(notebook, "pastHeaderTemplate", pastHeader.gameObject);
            Set(notebook, "answerHeader", answerHeader.gameObject);
            Set(notebook, "answerQuestion", answerQuestion);
            Set(notebook, "answerSlots", answerSlots);
            Set(notebook, "answerMessage", answerMessage);
            Set(notebook, "answerButton", answerButton);
            Set(notebook, "answerButtonGroup", answerButtonGroup);
            Set(notebook, "evidenceTabMark", evidenceTabMark);
            Set(notebook, "questionsTabMark", questionsTabMark);

            // A white sheet over everything that flashes once, and the scene area that jolts with it.
            var flashRect = MakePanel("Flash", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1, 1, 1, 0));
            flashRect.GetComponent<Image>().raycastTarget = false;
            flashRect.gameObject.SetActive(false);
            var impactEffect = game.AddComponent<ImpactEffect>();
            Set(impactEffect, "flash", flashRect.GetComponent<Image>());
            Set(impactEffect, "shaken", stage);

            var toast = game.AddComponent<Toast>();
            Set(toast, "box", toastBox.gameObject);
            Set(toast, "label", toastLabel);

            var titleScreen = game.AddComponent<TitleScreen>();
            Set(titleScreen, "panel", titlePanel.gameObject);
            Set(titleScreen, "newGameButton", newGameButton);
            Set(titleScreen, "continueButton", continueButton);
            Set(titleScreen, "soundLabel", soundButton.GetComponentInChildren<TMP_Text>(true));

            // Two music sources so one track can fade out while the next fades in, and one for effects.
            var audioGo = new GameObject("Audio");
            var audioPlayer = audioGo.AddComponent<AudioPlayer>();
            Set(audioPlayer, "catalog", catalog);
            Set(audioPlayer, "musicA", MakeAudioSource("MusicA", audioGo.transform, true));
            Set(audioPlayer, "musicB", MakeAudioSource("MusicB", audioGo.transform, true));
            Set(audioPlayer, "sfx", MakeAudioSource("Sfx", audioGo.transform, false));
            Set(audioPlayer, "ambience", MakeAudioSource("Ambience", audioGo.transform, true));
            Set(audioPlayer, "ui", MakeAudioSource("Ui", audioGo.transform, false));

            var endingScreen = game.AddComponent<EndingScreen>();
            Set(endingScreen, "panel", endingPanel.gameObject);
            Set(endingScreen, "titleText", endingTitle);
            Set(endingScreen, "bodyText", endingBody);
            Set(endingScreen, "countText", endingCount);
            Set(endingScreen, "listText", endingList);
            Set(endingScreen, "buttonLabel", endingButton.GetComponentInChildren<TMP_Text>(true));

            var chatView = game.AddComponent<ChatView>();
            Set(chatView, "panel", chatPanel.gameObject);
            Set(chatView, "titleText", chatTitle);
            Set(chatView, "list", chatList);
            Set(chatView, "otherTemplate", chatOther);
            Set(chatView, "meTemplate", chatMe);
            Set(chatView, "noteTemplate", chatNote);
            Set(chatView, "pressArea", chatPress.gameObject);

            var root = game.AddComponent<GameRoot>();
            Set(root, "chat", chatView);
            UnityEventTools.AddPersistentListener(chatPressButton.onClick, root.AdvanceChat);
            Set(root, "title", titleScreen);
            Set(root, "sound", audioPlayer);
            Set(root, "impact", impactEffect);
            var sceneMood = game.AddComponent<SceneMood>();
            Set(sceneMood, "shade", shade.GetComponent<Image>());
            Set(root, "mood", sceneMood);
            UnityEventTools.AddPersistentListener(soundButton.onClick, root.ToggleSound);
            Set(root, "ending", endingScreen);
            UnityEventTools.AddPersistentListener(newGameButton.onClick, root.NewGame);
            UnityEventTools.AddPersistentListener(continueButton.onClick, root.ContinueGame);
            UnityEventTools.AddPersistentListener(endingButton.onClick, root.LeaveEnding);
            Set(root, "puzzle", puzzle);
            Set(root, "mark", mark);
            Set(root, "notebook", notebook);
            Set(root, "toast", toast);
            UnityEventTools.AddPersistentListener(notebookButton.onClick, root.OpenNotebook);
            UnityEventTools.AddPersistentListener(closeButton.onClick, root.CloseNotebook);
            UnityEventTools.AddPersistentListener(evidenceTab.onClick, root.ShowNotebookEvidence);
            UnityEventTools.AddPersistentListener(questionsTab.onClick, root.ShowNotebookQuestions);
            UnityEventTools.AddPersistentListener(answerButton.onClick, root.AnswerQuestion);
            UnityEventTools.AddPersistentListener(questionHintButton.onClick, root.ShowQuestionHint);
            UnityEventTools.AddPersistentListener(questionBackButton.onClick, root.CloseQuestion);
            Set(root, "catalog", catalog);
            Set(root, "dialogue", player);
            Set(root, "explore", explore);
            Set(root, "choices", choices);
            Set(root, "floors", floors);
            Set(root, "ride", ride);
            Set(root, "chapterLabel", chapterLabel);
            Set(root, "locationLabel", locationLabel);

            UnityEventTools.AddPersistentListener(pressButton.onClick, player.Advance);
            box.gameObject.SetActive(false);

            // Every button shows when the pointer is on it. Small ones grow as well; a whole card
            // or a region of a picture only gets the pale veil.
            foreach (var pressable in canvasGo.GetComponentsInChildren<Button>(true))
            {
                if (pressable.GetComponent<HoverTint>() != null) continue;
                // The whole screen pressed to read on is not a button: no veil over the scene, no click.
                if (pressable.name == "PressArea" || pressable.name == "ChatPressArea" || pressable.name == "FloorRide") continue;
                var hover = pressable.gameObject.AddComponent<HoverTint>();
                bool large = pressable.GetComponent<QuestionCard>() != null || pressable.GetComponent<PaperCard>() != null ||
                             pressable.GetComponent<RegionButton>() != null;
                if (!large) Set(hover, "grow", pressable.transform);
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            // The title screen lives in this scene, so this is the only scene the game needs.
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Game scene built.");
        }

        static AudioSource MakeAudioSource(string name, Transform parent, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0;
            return source;
        }

        static HotspotButton MakeHotspotTemplate(Transform parent, ContentCatalog catalog)
        {
            var rt = MakePanel("HotspotTemplate", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1, 1, 1, 0.16f), true);
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            // A person standing at the spot. As tall as the spot, standing on its bottom edge,
            // and as wide as the picture needs; only the spot itself is pressed.
            var figure = MakeArtSlot("Figure", rt, catalog, 22);
            var figureRect = (RectTransform)figure.transform;
            figureRect.anchorMin = new Vector2(0.5f, 0f);
            figureRect.anchorMax = new Vector2(0.5f, 1f);
            figureRect.pivot = new Vector2(0.5f, 0f);
            figureRect.sizeDelta = Vector2.zero;
            figure.GetComponent<Image>().preserveAspect = true;
            var figureShape = figure.gameObject.AddComponent<AspectRatioFitter>();
            figureShape.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            figureShape.aspectRatio = 520f / 640f;
            figure.gameObject.SetActive(false);

            var tag = MakePanel("Tag", rt, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero, Edge);
            tag.pivot = new Vector2(0, 1);
            tag.anchoredPosition = Vector2.zero;
            var tagLayout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
            tagLayout.padding = new RectOffset(18, 18, 8, 8);
            tagLayout.childControlWidth = true;
            tagLayout.childControlHeight = true;
            tagLayout.childForceExpandWidth = false;
            tagLayout.childForceExpandHeight = false;
            var fitter = tag.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var label = MakeText("Label", tag, bold, 30, Paper, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;

            // On a hotspot only the name tag answers the pointer: its area is a patch of the picture, not a button face.
            var hotspotHover = rt.gameObject.AddComponent<HoverTint>();
            Set(hotspotHover, "grow", tag);
            SetFlag(hotspotHover, "veil", false);

            var hotspot = rt.gameObject.AddComponent<HotspotButton>();
            Set(hotspot, "button", button);
            Set(hotspot, "fill", rt.GetComponent<Image>());
            Set(hotspot, "tagImage", tag.GetComponent<Image>());
            Set(hotspot, "label", label);
            Set(hotspot, "figure", figure);
            rt.gameObject.SetActive(false);
            return hotspot;
        }

        // A tab beside the notebook's title. The amber line under it marks the page that is open.
        static Button MakeTab(string name, Transform parent, float x, string text, out GameObject mark)
        {
            var rt = MakePanel(name, parent, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero, Edge, true);
            rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(160, 56);
            rt.anchoredPosition = new Vector2(x, -20);
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var label = MakeText("Label", rt, bold, 30, Paper, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            label.text = text;
            var line = MakePanel("Rule", rt, new Vector2(0, 0), new Vector2(1, 0), new Vector2(18, 4), new Vector2(-18, 8), Accent);
            mark = line.gameObject;
            return button;
        }

        // A button at the top right of the answering page.
        static Button MakeHeaderButton(string name, Transform parent, float x, string text, Color fill, Color ink)
        {
            var rt = MakePanel(name, parent, new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero, fill, true);
            rt.pivot = new Vector2(1, 1);
            rt.sizeDelta = new Vector2(150, 56);
            rt.anchoredPosition = new Vector2(x, -14);
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var label = MakeText("Label", rt, bold, 30, ink, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            label.text = text;
            return button;
        }

        // One question on the questions page: a mark while it is open, the question, its slots,
        // and the answer in red pen once there is one.
        static QuestionCard MakeQuestionTemplate(Transform parent)
        {
            var rt = MakePanel("QuestionTemplate", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Edge, true);
            var row = rt.gameObject.AddComponent<LayoutElement>();
            row.preferredHeight = 200;
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var group = rt.gameObject.AddComponent<CanvasGroup>();

            var mark = MakeText("Mark", rt, bold, 44, Accent, TextAlignmentOptions.Center);
            mark.rectTransform.anchorMin = mark.rectTransform.anchorMax = new Vector2(0, 1);
            mark.rectTransform.pivot = new Vector2(0, 1);
            mark.rectTransform.sizeDelta = new Vector2(60, 60);
            mark.rectTransform.anchoredPosition = new Vector2(20, -12);
            mark.text = "?";

            var question = MakeText("Question", rt, bold, 34, Paper, TextAlignmentOptions.TopLeft);
            PinTop(question.rectTransform, 92, 16, 200, 46);
            question.textWrappingMode = TextWrappingModes.NoWrap;
            question.overflowMode = TextOverflowModes.Ellipsis;
            var slots = MakeText("Slots", rt, regular, 28, Muted, TextAlignmentOptions.TopLeft);
            PinTop(slots.rectTransform, 92, 68, 200, 40);
            slots.textWrappingMode = TextWrappingModes.NoWrap;
            var note = MakeText("Note", rt, regular, 26, RedPen, TextAlignmentOptions.TopLeft);
            PinTop(note.rectTransform, 92, 114, 24, 76);
            note.textWrappingMode = TextWrappingModes.Normal;

            // Says the card can be pressed. Hidden where a question can only be read.
            var openRect = MakePanel("OpenButton", rt, new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero, Accent, true);
            openRect.pivot = new Vector2(1, 1);
            openRect.sizeDelta = new Vector2(150, 60);
            openRect.anchoredPosition = new Vector2(-24, -34);
            var openButton = openRect.gameObject.AddComponent<Button>();
            openButton.transition = Selectable.Transition.None;
            var openLabel = MakeText("Label", openRect, bold, 30, Night, TextAlignmentOptions.Center);
            Stretch(openLabel.rectTransform);
            openLabel.text = UiText.AnswerThis;
            openRect.gameObject.SetActive(false);

            var card = rt.gameObject.AddComponent<QuestionCard>();
            Set(card, "openButton", openButton);
            Set(card, "markText", mark);
            Set(card, "questionText", question);
            Set(card, "slotsText", slots);
            Set(card, "noteText", note);
            Set(card, "button", button);
            Set(card, "group", group);
            Set(card, "row", row);
            rt.gameObject.SetActive(false);
            return card;
        }

        static EvidenceCard MakeCardTemplate(Transform parent, ContentCatalog catalog)
        {
            var rt = MakePanel("CardTemplate", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Edge);

            var picture = MakeArtSlot("Picture", rt, catalog, 22);
            var pictureRect = (RectTransform)picture.transform;
            pictureRect.anchorMin = new Vector2(0, 0.5f);
            pictureRect.anchorMax = new Vector2(0, 0.5f);
            pictureRect.pivot = new Vector2(0, 0.5f);
            pictureRect.sizeDelta = new Vector2(140, 140);
            pictureRect.anchoredPosition = new Vector2(15, 0);

            var nameText = MakeText("Name", rt, bold, 34, Paper, TextAlignmentOptions.TopLeft);
            Stretch(nameText.rectTransform, 175, 14, 20, 110);
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            var descText = MakeText("Desc", rt, regular, 26, Muted, TextAlignmentOptions.TopLeft);
            Stretch(descText.rectTransform, 175, 62, 20, 10);
            descText.textWrappingMode = TextWrappingModes.Normal;

            // Shown only while questioning someone.
            var presentRect = MakePanel("PresentButton", rt, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, Vector2.zero, Accent, true);
            presentRect.pivot = new Vector2(1, 0.5f);
            presentRect.sizeDelta = new Vector2(130, 64);
            presentRect.anchoredPosition = new Vector2(-18, -24);
            var presentButton = presentRect.gameObject.AddComponent<Button>();
            presentButton.transition = Selectable.Transition.None;
            var presentLabel = MakeText("Label", presentRect, bold, 30, Night, TextAlignmentOptions.Center);
            Stretch(presentLabel.rectTransform);
            presentLabel.text = UiText.Present;
            presentRect.gameObject.SetActive(false);

            var card = rt.gameObject.AddComponent<EvidenceCard>();
            Set(card, "picture", picture);
            Set(card, "nameText", nameText);
            Set(card, "descText", descText);
            Set(card, "presentButton", presentButton);
            rt.gameObject.SetActive(false);
            return card;
        }

        // A sheet of paper on the puzzle board: caption strip, picture, the words written on it.
        // The picture area is 484 x 468; PlaceholderArtBuilder draws its sheets in that proportion.
        static PaperCard MakePaperTemplate(Transform parent, ContentCatalog catalog)
        {
            const float captionHeight = 64f, edge = 8f;
            var rt = MakePanel("PaperTemplate", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Line, true);
            rt.sizeDelta = new Vector2(500, 540);
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            var strip = MakePanel("Caption", rt, new Vector2(0, 1), Vector2.one, new Vector2(0, -captionHeight), Vector2.zero, Edge);
            var caption = MakeText("Label", strip, bold, 30, Paper, TextAlignmentOptions.Center);
            Stretch(caption.rectTransform, 12, 0, 12, 0);
            caption.textWrappingMode = TextWrappingModes.NoWrap;

            var picture = MakeArtSlot("Picture", rt, catalog, 26);
            Stretch((RectTransform)picture.transform, edge, captionHeight, edge, edge);

            // Upper part of the sheet. The lower part is left for the signature in the picture.
            var writing = MakeText("Writing", rt, regular, 38, Ink, TextAlignmentOptions.TopLeft);
            Stretch(writing.rectTransform, edge + 40, captionHeight + 40, edge + 40, edge + 150);
            writing.textWrappingMode = TextWrappingModes.Normal;
            writing.lineSpacing = 10;

            var card = rt.gameObject.AddComponent<PaperCard>();
            Set(card, "picture", picture);
            Set(card, "caption", caption);
            Set(card, "writing", writing);
            Set(card, "captionBack", strip.GetComponent<Image>());
            Set(card, "button", button);
            rt.gameObject.SetActive(false);
            return card;
        }

        // A table on the puzzle board. The sheet grows to fit its rows and stays centered.
        static TableView MakeTable(Transform parent)
        {
            var area = MakeRect("Table", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            area.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;

            var frame = MakePanel("Frame", area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Line);
            FitToChildren(frame, new RectOffset(6, 6, 6, 6), 0);
            var sheet = MakePanel("Sheet", frame, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Paper);
            FitToChildren(sheet, new RectOffset(36, 36, 20, 20), 12);

            var gridRect = MakeRect("Grid", sheet, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.spacing = Vector2.zero;
            var header = MakeText("HeaderTemplate", gridRect, bold, 32, Ink, TextAlignmentOptions.Center);
            header.gameObject.SetActive(false);
            var cell = MakeText("CellTemplate", gridRect, regular, 34, Ink, TextAlignmentOptions.Center);
            cell.gameObject.SetActive(false);

            var footer = MakeText("Footer", sheet, bold, 36, Ink, TextAlignmentOptions.Center);
            footer.textWrappingMode = TextWrappingModes.NoWrap;

            var table = area.gameObject.AddComponent<TableView>();
            Set(table, "grid", grid);
            Set(table, "headerTemplate", header);
            Set(table, "cellTemplate", cell);
            Set(table, "footer", footer);
            area.gameObject.SetActive(false);
            return table;
        }

        static void FitToChildren(RectTransform rt, RectOffset padding, float spacing)
        {
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = padding;
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var fitter = rt.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        static RegionButton MakeRegionTemplate(Transform parent)
        {
            var rt = MakePanel("RegionTemplate", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.85f, 0.64f, 0.25f, 0.22f), true);
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            var tag = MakePanel("Tag", rt, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero, Edge);
            tag.pivot = new Vector2(0, 1);
            tag.anchoredPosition = Vector2.zero;
            var tagLayout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
            tagLayout.padding = new RectOffset(10, 10, 6, 6);
            tagLayout.childControlWidth = true;
            tagLayout.childControlHeight = true;
            tagLayout.childForceExpandWidth = false;
            tagLayout.childForceExpandHeight = false;
            var fitter = tag.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var label = MakeText("Label", tag, bold, 24, Paper, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;

            var region = rt.gameObject.AddComponent<RegionButton>();
            Set(region, "button", button);
            Set(region, "label", label);
            rt.gameObject.SetActive(false);
            return region;
        }

        // A red pen box around something found on a picture: four strokes, set a little askew as a hand draws.
        static RectTransform MakeRing(Transform parent)
        {
            var rt = MakeRect("RingTemplate", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            rt.localRotation = Quaternion.Euler(0, 0, -1.5f);
            const float pen = 5f;
            MakePanel("Top", rt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -pen), Vector2.zero, RedPen).GetComponent<Image>().sprite = null;
            MakePanel("Bottom", rt, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, pen), RedPen).GetComponent<Image>().sprite = null;
            MakePanel("Left", rt, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(pen, 0), RedPen).GetComponent<Image>().sprite = null;
            MakePanel("Right", rt, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-pen, 0), Vector2.zero, RedPen).GetComponent<Image>().sprite = null;
            rt.gameObject.SetActive(false);
            return rt;
        }

        // One key of the number pad.
        static Button MakeKey(Transform parent, string text, Color fill, Color ink)
        {
            var rt = MakePanel("Key" + text, parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, fill, true);
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var label = MakeText("Label", rt, bold, text.Length > 1 ? 34 : 44, ink, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            label.text = text;
            return button;
        }

        // One part of a sheet of paper that can be pressed. A thin frame shows where it is even
        // without a pointer; with one on it, the part turns amber.
        static RegionButton MakePartTemplate(Transform parent)
        {
            var rt = MakePanel("PartTemplate", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.02f), true);
            rt.GetComponent<Image>().sprite = null;
            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            // Four thin lines rather than an outline effect, which would shade the whole part.
            var edge = new Color(Ink.r, Ink.g, Ink.b, 0.38f);
            const float thin = 3f;
            MakePanel("Top", rt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -thin), Vector2.zero, edge).GetComponent<Image>().sprite = null;
            MakePanel("Bottom", rt, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, thin), edge).GetComponent<Image>().sprite = null;
            MakePanel("Left", rt, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(thin, 0), edge).GetComponent<Image>().sprite = null;
            MakePanel("Right", rt, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-thin, 0), Vector2.zero, edge).GetComponent<Image>().sprite = null;
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            // A part has no name tag: the label is kept only because RegionButton writes to it.
            var label = MakeText("Label", rt, bold, 24, Clear, TextAlignmentOptions.Center);
            label.gameObject.SetActive(false);

            var hover = rt.gameObject.AddComponent<HoverTint>();
            SetColor(hover, "veilColor", new Color(Accent.r, Accent.g, Accent.b, 0.30f));

            var part = rt.gameObject.AddComponent<RegionButton>();
            Set(part, "button", button);
            Set(part, "label", label);
            rt.gameObject.SetActive(false);
            return part;
        }

        // One message of the chat screen. The row spans the window; the bubble sits left, right or centre in it.
        static ChatBubble MakeChatBubbleTemplate(Transform parent, ChatSide side)
        {
            var row = MakeRect(side + "Template", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.childAlignment = side == ChatSide.Me ? TextAnchor.MiddleRight
                : side == ChatSide.Note ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;

            Color back = side == ChatSide.Me ? Hex("2F5D8C") : side == ChatSide.Note ? Clear : Edge;
            Color ink = side == ChatSide.Note ? Muted : Paper;
            var bubble = MakePanel("Bubble", row, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, back);
            var bubbleLayout = bubble.gameObject.AddComponent<VerticalLayoutGroup>();
            bubbleLayout.padding = new RectOffset(26, 26, 14, 16);
            bubbleLayout.spacing = 4;
            bubbleLayout.childAlignment = TextAnchor.UpperLeft;
            bubbleLayout.childControlWidth = true;
            bubbleLayout.childControlHeight = true;
            bubbleLayout.childForceExpandWidth = false;
            bubbleLayout.childForceExpandHeight = false;

            TextMeshProUGUI sender = null;
            if (side == ChatSide.Other)
            {
                sender = MakeText("Name", bubble, bold, 24, Accent, TextAlignmentOptions.TopLeft);
                sender.textWrappingMode = TextWrappingModes.NoWrap;
            }
            var body = MakeText("Body", bubble, regular, side == ChatSide.Note ? 28 : 36, ink,
                side == ChatSide.Note ? TextAlignmentOptions.Center : TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            var bodySize = body.gameObject.AddComponent<LayoutElement>();

            var chatBubble = row.gameObject.AddComponent<ChatBubble>();
            if (sender != null) Set(chatBubble, "nameText", sender);
            Set(chatBubble, "bodyText", body);
            Set(chatBubble, "bodySize", bodySize);
            var so = new SerializedObject(chatBubble);
            so.FindProperty("side").enumValueIndex = (int)side;
            so.ApplyModifiedPropertiesWithoutUndo();
            row.gameObject.SetActive(false);
            return chatBubble;
        }

        // One side of a match_pairs puzzle: cards stacked top to bottom.
        static RectTransform MakeMatchColumn(string name, Transform parent, float x)
        {
            var column = MakeRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            column.sizeDelta = new Vector2(860, 440);
            column.anchoredPosition = new Vector2(x, 56);
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return column;
        }

        // A card of a fill_blanks puzzle. The same card is a blank inside a sentence and a word in
        // the row below: as wide as its word, and never narrower than an empty blank.
        static FillCard MakeFillCardTemplate(Transform parent)
        {
            var rt = MakePanel("FillCardTemplate", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Paper, true);
            var size = rt.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 170;
            size.minHeight = 68;
            // As wide as its word and no wider; without this the row would stretch the blanks.
            size.flexibleWidth = 0;
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(26, 26, 10, 10);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            // Drawn first, so it lies under the word: the blank turns warm while it is chosen.
            var highlight = MakePanel("Highlight", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(Accent.r, Accent.g, Accent.b, 0.55f));
            highlight.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            highlight.GetComponent<Image>().sprite = round;
            highlight.GetComponent<Image>().type = Image.Type.Sliced;
            highlight.gameObject.SetActive(false);

            var label = MakeText("Label", rt, bold, 34, Ink, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;

            var card = rt.gameObject.AddComponent<FillCard>();
            Set(card, "button", button);
            Set(card, "label", label);
            Set(card, "highlight", highlight.gameObject);
            rt.gameObject.SetActive(false);
            return card;
        }

        // A card of a match_pairs column: a number badge on the left once it is joined, then the words.
        static MatchCard MakeMatchCardTemplate(Transform parent)
        {
            var rt = MakePanel("MatchCardTemplate", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Paper, true);
            rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 96;
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            var highlight = MakePanel("Highlight", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(Accent.r, Accent.g, Accent.b, 0.30f));
            highlight.gameObject.SetActive(false);

            var badge = MakePanel("Badge", rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero, Accent);
            badge.pivot = new Vector2(0, 0.5f);
            badge.sizeDelta = new Vector2(60, 60);
            badge.anchoredPosition = new Vector2(18, 0);
            var badgeText = MakeText("Number", badge, bold, 34, Night, TextAlignmentOptions.Center);
            Stretch(badgeText.rectTransform);
            badge.gameObject.SetActive(false);

            var label = MakeText("Label", rt, bold, 32, Ink, TextAlignmentOptions.MidlineLeft);
            Stretch(label.rectTransform, 96, 0, 20, 0);
            label.textWrappingMode = TextWrappingModes.Normal;

            var card = rt.gameObject.AddComponent<MatchCard>();
            Set(card, "button", button);
            Set(card, "label", label);
            Set(card, "badge", badge.gameObject);
            Set(card, "badgeText", badgeText);
            Set(card, "highlight", highlight.gameObject);
            rt.gameObject.SetActive(false);
            return card;
        }

        // A card of the order_cards row: its place number, what happened, and the time as written.
        static OrderCard MakeOrderCardTemplate(Transform parent)
        {
            var rt = MakePanel("OrderCardTemplate", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Paper, true);
            var size = rt.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = 336;
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            // Drawn first, so it lies under the words: the whole card turns warm while it is picked up.
            var highlight = MakePanel("Highlight", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(Accent.r, Accent.g, Accent.b, 0.30f));
            highlight.gameObject.SetActive(false);

            var position = MakeText("Position", rt, bold, 30, AccentInk, TextAlignmentOptions.TopLeft);
            Stretch(position.rectTransform, 22, 16, 22, 0);
            var title = MakeText("Title", rt, bold, 32, Ink, TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = new Vector2(0, 0.42f);
            title.rectTransform.anchorMax = new Vector2(1, 0.86f);
            title.rectTransform.offsetMin = new Vector2(22, 0);
            title.rectTransform.offsetMax = new Vector2(-22, 0);
            var note = MakeText("Note", rt, regular, 28, Ink, TextAlignmentOptions.Center);
            note.rectTransform.anchorMin = new Vector2(0, 0.06f);
            note.rectTransform.anchorMax = new Vector2(1, 0.40f);
            note.rectTransform.offsetMin = new Vector2(22, 0);
            note.rectTransform.offsetMax = new Vector2(-22, 0);

            var card = rt.gameObject.AddComponent<OrderCard>();
            Set(card, "button", button);
            Set(card, "positionText", position);
            Set(card, "titleText", title);
            Set(card, "noteText", note);
            Set(card, "highlight", highlight.gameObject);
            rt.gameObject.SetActive(false);
            return card;
        }

        static Button MakeTextOptionTemplate(Transform parent)
        {
            var rt = MakePanel("TextOptionTemplate", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Paper, true);
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 0, 0);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            var label = MakeText("Label", rt, bold, 38, Ink, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            rt.gameObject.SetActive(false);
            return button;
        }

        // A centered column of large buttons.
        static Transform MakeButtonColumn(string name, Transform parent, Vector2 position)
        {
            var rt = MakeRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.pivot = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(420, 0);
            rt.anchoredPosition = position;
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 24;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = rt.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return rt;
        }

        static Button MakeBigButton(string name, Transform parent, string text)
        {
            var rt = MakePanel(name, parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Accent, true);
            rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 96;
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var label = MakeText("Label", rt, bold, 44, Night, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            label.text = text;
            return button;
        }

        static Button MakeChoiceTemplate(Transform parent)
        {
            var rt = MakePanel("ChoiceTemplate", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Edge, true);
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(36, 36, 0, 0);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            var label = MakeText("Label", rt, bold, 32, Paper, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            rt.gameObject.SetActive(false);
            return button;
        }

        /// <summary>
        /// Verification only. Opens the game scene, plays the steps in SETUP_SCRIPT and writes the
        /// screen to SETUP_SCREENSHOT. Nothing is saved. Steps, separated by ';':
        /// line (one line on), end (to the end of the dialogue), press:hotspotId, move, go:locationId,
        /// title (the title screen), flag:id and evidence:id (to skip ahead), puzzle:id (opens a puzzle of this chapter), leave (the closing screen's button), chat (next message), say:n (send the nth answer), notebook, questions (the notebook's questions page), question:id (open one to answer),
        /// place:evidenceId, answer, endchapter, pick:optionIndex (answer a pick_one puzzle), region:regionIndex (answer a
        /// spot_region puzzle), hint, solve (right answer to the open puzzle), next (next statement),
        /// present:evidenceId, mark (show the finished contradiction mark).
        /// </summary>
        public static void CaptureScreen()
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
            string script = Environment.GetEnvironmentVariable("SETUP_SCRIPT") ?? "";
            foreach (string raw in script.Split(';'))
            {
                string step = raw.Trim();
                if (step == "line") { root.Dialogue.Advance(); root.Dialogue.Advance(); }
                else if (step == "end")
                    for (int guard = 0; guard < 500 && root.Dialogue.IsPlaying; guard++) root.Dialogue.Advance();
                else if (step.StartsWith("press:")) root.PressHotspot(step.Substring(6));
                else if (step == "move") root.OpenMoveMenu();
                else if (step == "notebook") root.OpenNotebook();
                else if (step == "title") root.ShowTitle();
                else if (step.StartsWith("flag:")) root.State.SetFlag(step.Substring(5));
                else if (step.StartsWith("evidence:")) root.State.AddEvidence(step.Substring(9));
                else if (step.StartsWith("puzzle:")) root.StartPuzzle(step.Substring(7));
                else if (step == "leave") root.LeaveEnding();
                else if (step == "chat") root.AdvanceChat();
                else if (step.StartsWith("say:")) root.ChooseChatOption(int.Parse(step.Substring(4)));
                else if (step == "questions") root.ShowNotebookQuestions();
                else if (step.StartsWith("question:")) root.OpenQuestion(step.Substring(9));
                else if (step.StartsWith("place:")) root.PlaceEvidence(step.Substring(6));
                else if (step == "answer") root.AnswerQuestion();
                else if (step == "endchapter") root.EndChapter();
                else if (step.StartsWith("pick:")) root.Puzzle.Board<PickOneBoard>().Pick(int.Parse(step.Substring(5)));
                else if (step.StartsWith("region:")) root.Puzzle.Board<SpotRegionBoard>().Pick(int.Parse(step.Substring(7)));
                else if (step == "hint") root.ShowPuzzleHint();
                else if (step.StartsWith("digit:")) root.Puzzle.Board<EnterNumberBoard>().PressDigit(int.Parse(step.Substring(6)));
                else if (step == "confirm") root.Puzzle.Board<EnterNumberBoard>().Confirm();
                else if (step.StartsWith("spot:"))
                {
                    // spot:index finds that difference; spot:x,y presses that point of the picture.
                    string[] at = step.Substring(5).Split(',');
                    var differences = root.Puzzle.Board<FindDifferencesBoard>();
                    if (at.Length == 1)
                    {
                        var r = root.CurrentPuzzle.spots[int.Parse(at[0])].rects[0];
                        differences.Press(r[0] + r[2] / 2f, r[1] + r[3] / 2f);
                    }
                    else differences.Press(float.Parse(at[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(at[1], System.Globalization.CultureInfo.InvariantCulture));
                }
                else if (step.StartsWith("part:"))
                {
                    string[] at = step.Substring(5).Split(',');
                    root.Puzzle.Board<PickPartBoard>().PickPart(int.Parse(at[0]), int.Parse(at[1]));
                }
                else if (step == "solve")
                {
                    var open = root.CurrentPuzzle;
                    if (open.type == PuzzleDef.FindDifferences)
                    {
                        foreach (var spot in open.spots)
                            root.Puzzle.Board<FindDifferencesBoard>().Press(spot.rects[0][0] + spot.rects[0][2] / 2f, spot.rects[0][1] + spot.rects[0][3] / 2f);
                    }
                    else if (open.type == PuzzleDef.EnterNumber)
                    {
                        var number = root.Puzzle.Board<EnterNumberBoard>();
                        foreach (char c in open.answer.ToString()) number.PressDigit(c - '0');
                        number.Confirm();
                    }
                    else if (open.type == PuzzleDef.PickPart)
                    {
                        int sheet = open.papers.FindIndex(p => p.parts.Exists(x => x.correct));
                        root.Puzzle.Board<PickPartBoard>().PickPart(sheet, open.papers[sheet].parts.FindIndex(x => x.correct));
                    }
                    else if (open.type == PuzzleDef.FillBlanks)
                    {
                        var fill = root.Puzzle.Board<FillBlanksBoard>();
                        for (int blank = 0; blank < open.blanks.Count; blank++)
                        {
                            if (fill.SelectedBlank != blank) fill.PressBlank(blank);
                            fill.PressWord(open.words.IndexOf(open.blanks[blank]));
                        }
                        fill.Confirm();
                    }
                    else if (open.type == PuzzleDef.MatchPairs)
                    {
                        var match = root.Puzzle.Board<MatchPairsBoard>();
                        for (int left = 0; left < open.pairs.Count; left++)
                        {
                            match.PressLeft(left);
                            match.PressRight(open.rightOrder.IndexOf(left));
                        }
                        match.Confirm();
                    }
                    else if (open.type == PuzzleDef.OrderCards)
                    {
                        var order = root.Puzzle.Board<OrderCardsBoard>();
                        for (int place = 0; place < order.Arrangement.Count; place++)
                        {
                            int at = order.Arrangement.ToList().IndexOf(place);
                            if (at != place) { order.Press(at); order.Press(place); }
                        }
                        order.Confirm();
                    }
                    else if (open.type == PuzzleDef.SpotRegion) root.Puzzle.Board<SpotRegionBoard>().Pick(open.regions.FindIndex(r => r.correct));
                    else root.Puzzle.Board<PickOneBoard>().Pick(open.options.FindIndex(o => o.correct));
                }
                else if (step == "next") root.NextStatement();
                else if (step.StartsWith("present:")) root.PresentEvidence(step.Substring(8));
                else if (step == "mark") root.Mark.DrawAll();
                else if (step.StartsWith("go:")) root.MoveTo(step.Substring(3));
                else if (step != "") throw new Exception("Unknown capture step: " + step);
            }
            if (root.Dialogue.View.IsTyping) root.Dialogue.Advance();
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

        static RectTransform MakePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color, bool pressable = false)
        {
            var rt = MakeRect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = pressable;
            bool fillsParent = anchorMin == Vector2.zero && anchorMax == Vector2.one && offsetMin == Vector2.zero && offsetMax == Vector2.zero;
            if (round != null && color.a > 0 && !fillsParent && !SquarePanels.Contains(name))
            {
                image.sprite = round;
                image.type = Image.Type.Sliced;
            }
            return rt;
        }

        // Full width, hanging from the top edge at a fixed height: stays put when the parent grows or shrinks.
        static void PinTop(RectTransform rt, float left, float top, float right, float height)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(left, -(top + height));
            rt.offsetMax = new Vector2(-right, -top);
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
            var label = MakeText("FileName", rt, regular, labelSize, new Color(1, 1, 1, 0.75f), TextAlignmentOptions.Center);
            var slot = rt.gameObject.AddComponent<ArtSlot>();
            Set(slot, "catalog", catalog);
            Set(slot, "image", image);
            Set(slot, "label", label);
            return slot;
        }

        static void SetList(UnityEngine.Object target, string property, params UnityEngine.Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(property);
            if (prop == null || !prop.isArray) throw new Exception($"{target.GetType().Name} has no list '{property}'.");
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetColor(UnityEngine.Object target, string property, Color value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(property);
            if (prop == null) throw new Exception($"{target.GetType().Name} has no field '{property}'.");
            prop.colorValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetFlag(UnityEngine.Object target, string property, bool value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(property);
            if (prop == null) throw new Exception($"{target.GetType().Name} has no field '{property}'.");
            prop.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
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
