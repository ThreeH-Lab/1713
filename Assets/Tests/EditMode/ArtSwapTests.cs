using System.IO;
using Game.Core;
using Game.Puzzle;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// M10: a picture with the right name in Art/Final replaces the placeholder with no code change,
    /// and taking it away brings the placeholder back.
    /// </summary>
    public class ArtSwapTests : SceneTestBase
    {
        const string FinalFolder = "Assets/Game/Art/Final";
        // A name no chapter data uses, so the test never touches a real picture.
        const string TestPicture = "zz_test_swap";
        const string BackgroundPath = FinalFolder + "/" + TestPicture + ".png";
        const string PaperPath = FinalFolder + "/p01_b.png";

        // Only pictures this test made are removed afterwards. A real picture already in Art/Final stays.
        static readonly System.Collections.Generic.List<string> made = new System.Collections.Generic.List<string>();

        static void PutPicture(string assetPath, Color color, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            texture.SetPixels(pixels);
            Assert.That(File.Exists(assetPath), Is.False, "시험이 진짜 그림을 덮어쓰면 안 된다: " + assetPath);
            made.Add(assetPath);
            File.WriteAllBytes(assetPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            RebuildCatalog();
        }

        static void RemovePicture(string assetPath)
        {
            if (!made.Remove(assetPath)) return;
            if (AssetDatabase.DeleteAsset(assetPath)) RebuildCatalog();
        }

        static void RebuildCatalog() =>
            Assert.That(EditorApplication.ExecuteMenuItem("Tools/1713/Rebuild Content Catalog"), Is.True);

        [TearDown]
        public void RemoveTestPictures()
        {
            RemovePicture(BackgroundPath);
            RemovePicture(PaperPath);
        }

        [Test]
        public void FinalPictureReplacesTheStandInWithoutCodeChanges()
        {
            PressToEnd();
            var background = root.Dialogue.Background;
            background.Show(TestPicture);
            Assert.That(background.IsStandIn, Is.True, "그림이 없으면 단색 상자를 보여준다.");

            PutPicture(BackgroundPath, new Color(0.2f, 0.5f, 0.3f), 192, 72);
            var importer = (TextureImporter)AssetImporter.GetAtPath(BackgroundPath);
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite), "Art 아래 그림은 저절로 스프라이트가 되어야 한다.");

            // Showing the picture again picks the new file up.
            background.Show(TestPicture);
            Assert.That(background.IsStandIn, Is.False);
            Assert.That(background.IsFinal, Is.True);

            RemovePicture(BackgroundPath);
            background.Show(TestPicture);
            Assert.That(background.IsStandIn, Is.True, "그림을 빼면 다시 단색 상자로 돌아가야 한다.");
        }

        [Test]
        public void FinalPaperShowsNoOverlaidWriting()
        {
            PressToEnd();
            root.PressHotspot("tray");
            PressToEnd();
            var paper = root.Puzzle.Board<PickOneBoard>().OptionPapers[1];
            Assert.That(paper.PictureName, Is.EqualTo("p01_b"));

            // Once the real paper is in Art/Final, leave it alone and check only the final state.
            if (!File.Exists(PaperPath))
            {
                Assert.That(paper.Writing, Is.Not.Empty, "임시 그림에는 글을 겹쳐 보여준다.");
                Assert.That(paper.PictureIsFinal, Is.False);
                PutPicture(PaperPath, Color.white, 121, 117);
            }

            root.StartPuzzle("p01");
            paper = root.Puzzle.Board<PickOneBoard>().OptionPapers[1];
            Assert.That(paper.PictureIsFinal, Is.True);
            Assert.That(paper.Writing, Is.Empty, "최종 그림에는 글이 그림 안에 있으므로 겹치지 않는다.");
        }
    }
}
