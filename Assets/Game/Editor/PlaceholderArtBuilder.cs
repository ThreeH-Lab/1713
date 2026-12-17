using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.EditorTools
{
    /// <summary>
    /// Draws the placeholder pictures that need more than a plain colored box, and writes them
    /// to Assets/Game/Art/Placeholder. Puzzle 01 needs three sheets whose signatures can really
    /// be told apart. The words on each sheet come from the puzzle data, not from the picture.
    /// Puzzle 03 needs a floor plan whose measurements can be read and added up.
    /// A file of the same name in Art/Final replaces any of these.
    /// </summary>
    public static class PlaceholderArtBuilder
    {
        const string Folder = "Assets/Game/Art/Placeholder";

        // Same proportions as the picture area of a paper card on the puzzle board.
        const int Width = 968, Height = 936;

        static readonly Color32 Sheet = new Color32(0xFB, 0xF8, 0xEE, 0xFF);
        static readonly Color32 Ink32 = new Color32(0x22, 0x25, 0x2E, 0xFF);
        static readonly Color Ink = Ink32;

        [MenuItem("Tools/1713/Build Placeholder Art")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            // The chairman's hand: the signature ends with an upward flick.
            WriteSheet("p01_ref", false);
            WriteSheet("p01_a", false);
            // Haewon's hand: the signature ends flat, with a dot.
            WriteSheet("p01_b", true);
            WritePlan("p03_plan");
            // Puzzle 03: the floor below and the 17th floor, to be told apart. The 16th is drawn
            // flipped left to right, as a sheet copied from its back.
            WriteFloor("p03_floor16", 16, true);
            WriteFloor("p03_floor17", 17, false);
            // Puzzle 05: two printouts of the night's screens, nine minutes apart.
            WriteScreens("p05_screens");
            // Puzzle 12: two floors of the new building. The 13th hides a room beside the freight lift.
            WriteNewFloor("p12_floor12", 12);
            WriteNewFloor("p12_floor13", 13);
            AssetDatabase.Refresh();
            Debug.Log("[Setup] Placeholder art built.");
        }

        static void WriteSheet(string name, bool endsWithDot)
        {
            var pixels = new Color32[Width * Height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Sheet;

            // The signature sits in the lower right. Coordinates follow a 118 x 28 box, y down.
            const float scale = 4.4f, left = 389f, top = 743f, radius = 5.5f;
            Vector2 P(float x, float y) => new Vector2(left + x * scale, top + y * scale);

            Stroke(pixels, P(6, 19), P(22, 3), P(40, 29), P(62, 13), radius);
            if (endsWithDot)
            {
                Stroke(pixels, P(62, 13), P(84, -3), P(98, 21), P(104, 18), radius);
                Dot(pixels, P(112, 18), radius * 1.3f);
            }
            else
            {
                Stroke(pixels, P(62, 13), P(84, -3), P(98, 21), P(112, 5), radius);
            }

            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            SaveSprite(name, texture);
        }

        // ---- puzzle 03: the 17th floor plan ----
        // Laid out in fractions of the picture, the same way puzzles.json places the regions:
        // hall and stairs 6m wide on the left, six rooms of 6m above and below the corridor,
        // and a wall on the right that is 3m thick but has no measurement written on it.

        const int PlanWidth = 1400, PlanHeight = 600;

        static void WritePlan(string name)
        {
            var regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Pretendard-Regular SDF.asset");
            var bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Pretendard-Bold SDF.asset");
            if (regular == null || bold == null) throw new Exception("Font assets missing. Run Build Fonts And Title Scene first.");

            var target = new RenderTexture(PlanWidth, PlanHeight, 24);
            var camGo = new GameObject("PlanCamera") { hideFlags = HideFlags.HideAndDontSave };
            var canvasGo = new GameObject("PlanCanvas", typeof(Canvas)) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Sheet;
                cam.transform.position = new Vector3(0, 0, -10);
                cam.targetTexture = target;

                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5;
                var root = canvasGo.transform;

                Color room = new Color32(0xEF, 0xE8, 0xD6, 0xFF);
                Color core = new Color32(0xD5, 0xDD, 0xE2, 0xFF);
                Color hall = new Color32(0xFB, 0xF8, 0xEE, 0xFF);
                Color wall = new Color32(0x9A, 0x9F, 0xA8, 0xFF);

                Box(root, 0.05f, 0.20f, 0.12f, 0.30f, core);
                Box(root, 0.05f, 0.50f, 0.12f, 0.30f, core);
                Box(root, 0.17f, 0.42f, 0.72f, 0.16f, hall);
                for (int i = 0; i < 6; i++)
                {
                    float left = 0.17f + 0.12f * i;
                    var top = Box(root, left, 0.20f, 0.12f, 0.22f, room);
                    Label(top, (1701 + i).ToString(), regular, 34);
                    var bottom = Box(root, left, 0.58f, 0.12f, 0.22f, room);
                    Label(bottom, (1707 + i).ToString(), regular, 34);
                }
                Box(root, 0.89f, 0.20f, 0.06f, 0.60f, wall);

                // Measurement line over the whole building, with a tick at each end.
                Fill(root, 0.05f, 0.145f, 0.90f, 0.006f, Ink);
                Fill(root, 0.05f, 0.115f, 0.003f, 0.066f, Ink);
                Fill(root, 0.947f, 0.115f, 0.003f, 0.066f, Ink);
                Label(Area(root, 0.05f, 0.02f, 0.90f, 0.11f), "건물 전체 길이 45m", bold, 38);
                Label(Area(root, 0.05f, 0.84f, 0.90f, 0.12f), "홀과 계단실 폭 6m · 호실 폭 6m씩 여섯 칸", regular, 34);

                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active = target;
                var texture = new Texture2D(PlanWidth, PlanHeight, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0, 0, PlanWidth, PlanHeight), 0, 0);
                texture.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                SaveSprite(name, texture);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);
                UnityEngine.Object.DestroyImmediate(camGo);
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        // One floor of the head office as a plan. The two floors are the same building, so they
        // agree in everything but five things: the end of the corridor (a room on 16, a wall on
        // 17), where the camera hangs, a pillar, a window and a door. puzzles.json marks the
        // same five places on the 17th floor's plan; the fractions here are what it copies.
        static void WriteFloor(string name, int floor, bool mirrored)
        {
            var regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Pretendard-Regular SDF.asset");
            var bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Pretendard-Bold SDF.asset");
            if (regular == null || bold == null) throw new Exception("Font assets missing. Run Build Fonts And Title Scene first.");
            bool top17 = floor == 17;

            var target = new RenderTexture(PlanWidth, PlanHeight, 24);
            var camGo = new GameObject("PlanCamera") { hideFlags = HideFlags.HideAndDontSave };
            var canvasGo = new GameObject("PlanCanvas", typeof(Canvas)) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Sheet;
                cam.transform.position = new Vector3(0, 0, -10);
                cam.targetTexture = target;

                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5;
                var root = canvasGo.transform;

                Color room = new Color32(0xEF, 0xE8, 0xD6, 0xFF);
                Color core = new Color32(0xD5, 0xDD, 0xE2, 0xFF);
                Color hall = new Color32(0xFB, 0xF8, 0xEE, 0xFF);
                Color wall = new Color32(0x3A, 0x40, 0x4C, 0xFF);
                Color glass = new Color32(0x4F, 0x86, 0xB8, 0xFF);
                Color door = new Color32(0xA8, 0x6B, 0x32, 0xFF);

                // Everything is placed by its left edge; a flipped sheet places it from the right instead.
                float X(float left, float width) => mirrored ? 1f - left - width : left;

                const float rowTop = 0.24f, rowHeight = 0.22f, corridorTop = 0.46f, corridorHeight = 0.14f;
                const float rowBottom = corridorTop + corridorHeight, cell = 0.12f, first = 0.17f, end = 0.89f, endWidth = 0.06f;

                Label(Area(root, 0.05f, 0.015f, 0.30f, 0.10f), floor + "층 평면도", bold, 40);

                // Lift and stairs.
                Label(Box(root, X(0.05f, cell), rowTop, cell, 0.29f, core), "엘리베이터", regular, 24);
                Label(Box(root, X(0.05f, cell), rowTop + 0.29f, cell, 0.29f, core), "계단", regular, 28);

                Box(root, X(first, end - first), corridorTop, end - first, corridorHeight, hall);
                for (int i = 0; i < 6; i++)
                {
                    float left = first + cell * i;
                    Label(Box(root, X(left, cell), rowTop, cell, rowHeight, room), (floor * 100 + 1 + i).ToString(), regular, 32);
                    Label(Box(root, X(left, cell), rowBottom, cell, rowHeight, room), (floor * 100 + 7 + i).ToString(), regular, 32);

                    // A window in the outer wall of every room. On 17, room 1704 has none.
                    const float pane = 0.06f, paneThick = 0.014f;
                    if (!(top17 && i == 3))
                        Fill(root, X(left + (cell - pane) / 2f, pane), rowTop - paneThick / 2f, pane, paneThick, glass);
                    Fill(root, X(left + (cell - pane) / 2f, pane), rowBottom + rowHeight - paneThick / 2f, pane, paneThick, glass);

                    // A door onto the corridor near the lift side of each room. On 17, room 1709's is at the far side.
                    const float leaf = 0.03f, leafThick = 0.016f;
                    Fill(root, X(left + 0.015f, leaf), corridorTop - leafThick / 2f, leaf, leafThick, door);
                    float bottomDoor = top17 && i == 2 ? cell - 0.015f - leaf : 0.015f;
                    Fill(root, X(left + bottomDoor, leaf), rowBottom - leafThick / 2f, leaf, leafThick, door);
                }

                // The end of the corridor: a small room on 16, solid wall on 17.
                if (top17) Box(root, X(end, endWidth), rowTop, endWidth, rowHeight * 2 + corridorHeight, wall);
                else
                {
                    Label(Box(root, X(end, endWidth), rowTop, endWidth, rowHeight * 2 + corridorHeight, room), "1613", regular, 26);
                    Fill(root, X(end - 0.004f, 0.008f), corridorTop + 0.045f, 0.008f, 0.05f, door);
                }

                // The camera: at the far end looking down the corridor on 16, by the lift on 17.
                float camLeft = top17 ? first + 0.008f : end - 0.008f - 0.04f;
                Label(Box(root, X(camLeft, 0.04f), corridorTop + 0.03f, 0.04f, 0.08f, Ink), "CAM", bold, 17, Sheet);

                // A pillar in the corridor, on 17 only.
                if (top17) Fill(root, X(0.30f, 0.012f), corridorTop + 0.055f, 0.012f, 0.03f, Ink);

                // Measurement line over the whole building, with a tick at each end.
                Fill(root, 0.05f, 0.165f, 0.90f, 0.006f, Ink);
                Fill(root, 0.05f, 0.14f, 0.003f, 0.056f, Ink);
                Fill(root, 0.947f, 0.14f, 0.003f, 0.056f, Ink);
                Label(Area(root, 0.40f, 0.03f, 0.20f, 0.11f), "45m", bold, 34);

                // Widths under each bay. The end of 16 is 3m wide; the plan of 17 gives no width there.
                const float dimTop = 0.84f, dimHeight = 0.09f;
                Label(Area(root, X(0.05f, cell), dimTop, cell, dimHeight), "6m", regular, 26);
                for (int i = 0; i < 6; i++) Label(Area(root, X(first + cell * i, cell), dimTop, cell, dimHeight), "6m", regular, 26);
                if (!top17) Label(Area(root, X(end, endWidth), dimTop, endWidth, dimHeight), "3m", regular, 26);

                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active = target;
                var texture = new Texture2D(PlanWidth, PlanHeight, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0, 0, PlanWidth, PlanHeight), 0, 0);
                texture.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                SaveSprite(name, texture);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);
                UnityEngine.Object.DestroyImmediate(camGo);
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        // ---- puzzle 05: the security screens, printed twice ----
        // Four screens at 02:15 above, the same four at 02:24 below. Three are live (something moved,
        // or at least the clock did). The 17th floor shows 02:13 both times.

        static void WriteScreens(string name)
        {
            Color night = new Color32(0x14, 0x18, 0x20, 0xFF);
            Color screen = new Color32(0x2A, 0x32, 0x3E, 0xFF);
            Color floor = new Color32(0x3A, 0x45, 0x54, 0xFF);
            Color shut = new Color32(0x1C, 0x22, 0x2B, 0xFF);
            Color lit = new Color32(0xE8, 0xD2, 0x7A, 0xFF);
            Color person = new Color32(0x9F, 0xB4, 0xD0, 0xFF);
            Color pale = new Color32(0xD8, 0xDE, 0xE6, 0xFF);

            Paint(name, night, (root, regular, bold) =>
            {
                string[] names = { "1층 로비", "15층 복도", "16층 복도", "17층 복도" };
                string[][] stamps =
                {
                    new[] { "02:15", "02:15", "02:14", "02:13" },
                    new[] { "02:24", "02:24", "02:23", "02:13" },
                };
                string[] printed = { "02:15\n출력", "02:24\n출력" };
                for (int row = 0; row < 2; row++)
                {
                    float top = row == 0 ? 0.08f : 0.54f;
                    Label(Area(root, 0.005f, top, 0.11f, 0.38f), printed[row], bold, 30, pale);
                    for (int i = 0; i < 4; i++)
                    {
                        var box = Box(root, 0.12f + 0.215f * i, top, 0.20f, 0.38f, screen);
                        Fill(box, 0f, 0.64f, 1f, 0.36f, floor);
                        // The name sits at the bottom: the game puts its own tag in the top corner.
                        Label(Area(box, 0.02f, 0.78f, 0.46f, 0.20f), names[i], regular, 21, pale);
                        if (i == 0)
                        {
                            // The lobby: the night guard has walked across.
                            Fill(box, 0.05f, 0.44f, 0.30f, 0.20f, shut);
                            Fill(box, row == 0 ? 0.42f : 0.74f, 0.36f, 0.07f, 0.40f, person);
                        }
                        else
                        {
                            // A corridor: two doors. On 15 a light goes out between the printouts.
                            Fill(box, 0.22f, 0.30f, 0.13f, 0.34f, i == 1 && row == 0 ? lit : shut);
                            Fill(box, 0.60f, 0.30f, 0.13f, 0.34f, shut);
                        }
                        Label(Area(box, 0.52f, 0.78f, 0.46f, 0.20f), stamps[row][i], bold, 26, lit);
                    }
                }
            });
        }

        // ---- puzzle 12: two floors of the new building ----
        // Same bays as the old building, not flipped. On 13 the last room of the upper row is narrow and
        // a windowless block stands between it and the freight lift, which has a second door onto it.

        static void WriteNewFloor(string name, int floor)
        {
            bool hidden = floor == 13;
            Color room = new Color32(0xEF, 0xE8, 0xD6, 0xFF);
            Color core = new Color32(0xD5, 0xDD, 0xE2, 0xFF);
            Color hall = new Color32(0xFB, 0xF8, 0xEE, 0xFF);
            Color wall = new Color32(0x3A, 0x40, 0x4C, 0xFF);
            Color glass = new Color32(0x4F, 0x86, 0xB8, 0xFF);
            Color door = new Color32(0xA8, 0x6B, 0x32, 0xFF);
            Color hydrant = new Color32(0xC0, 0x3A, 0x2E, 0xFF);

            Paint(name, Sheet, (root, regular, bold) =>
            {
                const float rowTop = 0.24f, rowHeight = 0.22f, corridorTop = 0.46f, corridorHeight = 0.14f;
                const float rowBottom = corridorTop + corridorHeight, cell = 0.12f, first = 0.17f, end = 0.89f, endWidth = 0.06f;
                const float pane = 0.06f, paneThick = 0.014f, leaf = 0.03f, leafThick = 0.016f;

                Label(Area(root, 0.05f, 0.015f, 0.36f, 0.10f), "신사옥 " + floor + "층 평면도", bold, 40);

                Label(Box(root, 0.05f, rowTop, cell, 0.29f, core), "엘리베이터", regular, 24);
                Label(Box(root, 0.05f, rowTop + 0.29f, cell, 0.29f, core), "계단", regular, 28);
                Box(root, first, corridorTop, end - first, corridorHeight, hall);

                for (int i = 0; i < 6; i++)
                {
                    float left = first + cell * i;
                    // The last room of the upper row gives up 2.5m of its width on 13.
                    float width = hidden && i == 5 ? 0.07f : cell;
                    Label(Box(root, left, rowTop, width, rowHeight, room), (floor * 100 + 1 + i).ToString(), regular, 32);
                    Label(Box(root, left, rowBottom, cell, rowHeight, room), (floor * 100 + 7 + i).ToString(), regular, 32);
                    float paneWidth = Mathf.Min(pane, width - 0.02f);
                    Fill(root, left + (width - paneWidth) / 2f, rowTop - paneThick / 2f, paneWidth, paneThick, glass);
                    Fill(root, left + (cell - pane) / 2f, rowBottom + rowHeight - paneThick / 2f, pane, paneThick, glass);
                    Fill(root, left + 0.015f, corridorTop - leafThick / 2f, leaf, leafThick, door);
                    Fill(root, left + 0.015f, rowBottom - leafThick / 2f, leaf, leafThick, door);
                }
                if (hidden)
                    Label(Box(root, first + cell * 5 + 0.07f, rowTop, 0.05f, rowHeight, wall), "설비\n벽체", regular, 17, Sheet);

                // The freight lift at the far end. Its door opens onto the corridor; on 13 there is one more.
                Label(Box(root, end, rowTop, endWidth, rowHeight * 2 + corridorHeight, core), "화물", regular, 24);
                Fill(root, end - 0.004f, corridorTop + 0.045f, 0.008f, 0.05f, door);
                if (hidden) Fill(root, end - 0.004f, rowTop + 0.085f, 0.008f, 0.05f, door);

                // The camera looks down the corridor from the far end on 12, and stands by the lift on 13.
                float camLeft = hidden ? first + 0.008f : end - 0.008f - 0.04f;
                Label(Box(root, camLeft, corridorTop + 0.03f, 0.04f, 0.08f, Ink), "CAM", bold, 17, Sheet);

                // A fire hydrant box on the corridor wall, on 12 only.
                if (!hidden) Fill(root, 0.47f, corridorTop + 0.006f, 0.03f, 0.03f, hydrant);

                Fill(root, 0.05f, 0.165f, 0.90f, 0.006f, Ink);
                Fill(root, 0.05f, 0.14f, 0.003f, 0.056f, Ink);
                Fill(root, 0.947f, 0.14f, 0.003f, 0.056f, Ink);
                Label(Area(root, 0.40f, 0.03f, 0.20f, 0.11f), "45m", bold, 34);
            });
        }

        // Draws a picture of the plan size with uGUI and saves it.
        static void Paint(string name, Color background, Action<Transform, TMP_FontAsset, TMP_FontAsset> draw)
        {
            var regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Pretendard-Regular SDF.asset");
            var bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Pretendard-Bold SDF.asset");
            if (regular == null || bold == null) throw new Exception("Font assets missing. Run Build Fonts And Title Scene first.");

            var target = new RenderTexture(PlanWidth, PlanHeight, 24);
            var camGo = new GameObject("PlanCamera") { hideFlags = HideFlags.HideAndDontSave };
            var canvasGo = new GameObject("PlanCanvas", typeof(Canvas)) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = background;
                cam.transform.position = new Vector3(0, 0, -10);
                cam.targetTexture = target;

                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5;

                draw(canvasGo.transform, regular, bold);

                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active = target;
                var texture = new Texture2D(PlanWidth, PlanHeight, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0, 0, PlanWidth, PlanHeight), 0, 0);
                texture.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                SaveSprite(name, texture);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);
                UnityEngine.Object.DestroyImmediate(camGo);
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        // left, top, width, height as fractions of the picture.
        static RectTransform Area(Transform parent, float left, float top, float width, float height)
        {
            var go = new GameObject("Area", typeof(RectTransform)) { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(left, 1f - (top + height));
            rt.anchorMax = new Vector2(left + width, 1f - top);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        static RectTransform Fill(Transform parent, float left, float top, float width, float height, Color color)
        {
            var rt = Area(parent, left, top, width, height);
            rt.gameObject.AddComponent<Image>().color = color;
            return rt;
        }

        // A room: dark outline, colored inside.
        static RectTransform Box(Transform parent, float left, float top, float width, float height, Color color)
        {
            var outline = Fill(parent, left, top, width, height, Ink);
            var inside = Fill(outline, 0, 0, 1, 1, color);
            inside.offsetMin = new Vector2(2, 2);
            inside.offsetMax = new Vector2(-2, -2);
            return inside;
        }

        static void Label(RectTransform area, string text, TMP_FontAsset font, float size) =>
            Label(area, text, font, size, Ink);

        static void Label(RectTransform area, string text, TMP_FontAsset font, float size, Color color)
        {
            var rt = Area(area, 0, 0, 1, 1);
            var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.text = text;
        }

        static void SaveSprite(string name, Texture2D texture)
        {
            string path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new Exception("Could not import " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        // One cubic curve drawn with a round pen.
        static void Stroke(Color32[] pixels, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float radius)
        {
            const int steps = 400;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, u = 1f - t;
                Dot(pixels, u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d, radius);
            }
        }

        // Center is in picture coordinates with y down; the texture's rows run bottom up.
        static void Dot(Color32[] pixels, Vector2 center, float radius)
        {
            int reach = Mathf.CeilToInt(radius + 1f);
            int cx = Mathf.RoundToInt(center.x), cy = Mathf.RoundToInt(center.y);
            for (int y = cy - reach; y <= cy + reach; y++)
            {
                if (y < 0 || y >= Height) continue;
                for (int x = cx - reach; x <= cx + reach; x++)
                {
                    if (x < 0 || x >= Width) continue;
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float cover = Mathf.Clamp01(radius + 0.5f - distance);
                    if (cover <= 0f) continue;
                    int index = (Height - 1 - y) * Width + x;
                    pixels[index] = Color32.Lerp(pixels[index], Ink32, cover);
                }
            }
        }
    }
}
