using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Draws the placeholder pictures that need more than a plain colored box, and writes them
    /// to Assets/Game/Art/Placeholder. Puzzle 01 needs three sheets whose signatures can really
    /// be told apart. The words on each sheet come from the puzzle data, not from the picture.
    /// A file of the same name in Art/Final replaces any of these.
    /// </summary>
    public static class PlaceholderArtBuilder
    {
        const string Folder = "Assets/Game/Art/Placeholder";

        // Same proportions as the picture area of a paper card on the puzzle board.
        const int Width = 968, Height = 936;

        static readonly Color32 Sheet = new Color32(0xFB, 0xF8, 0xEE, 0xFF);
        static readonly Color32 Ink = new Color32(0x22, 0x25, 0x2E, 0xFF);

        [MenuItem("Tools/1713/Build Placeholder Art")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            // The chairman's hand: the signature ends with an upward flick.
            WriteSheet("p01_ref", false);
            WriteSheet("p01_a", false);
            // Haewon's hand: the signature ends flat, with a dot.
            WriteSheet("p01_b", true);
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
                    pixels[index] = Color32.Lerp(pixels[index], Ink, cover);
                }
            }
        }
    }
}
