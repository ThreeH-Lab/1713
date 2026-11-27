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
        const string BackgroundPath = FinalFolder + "/bg_desk.png";
        const string PaperPath = FinalFolder + "/p01_b.png";

        static void PutPicture(string assetPath, Color color, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            texture.SetPixels(pixels);
            File.WriteAllBytes(assetPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            RebuildCatalog();
        }

        static void RemovePicture(string assetPath)
        {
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
            Assert.That(background.CurrentName, Is.EqualTo("bg_desk"));
            Assert.That(background.IsStandIn, Is.True, "시험 전에는 bg_desk 그림이 없어야 한다.");

            PutPicture(BackgroundPath, new Color(0.2f, 0.5f, 0.3f), 192, 72);
            var importer = (TextureImporter)AssetImporter.GetAtPath(BackgroundPath);
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite), "Art 아래 그림은 저절로 스프라이트가 되어야 한다.");

            // Showing the place again picks the new file up.
            root.OpenMoveMenu();
            root.MoveTo("common");
            root.OpenMoveMenu();
            root.MoveTo("desk");
            Assert.That(background.IsStandIn, Is.False);
            Assert.That(background.IsFinal, Is.True);

            RemovePicture(BackgroundPath);
            root.OpenMoveMenu();
            root.MoveTo("common");
            root.OpenMoveMenu();
            root.MoveTo("desk");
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
            Assert.That(paper.Writing, Is.Not.Empty, "임시 그림에는 글을 겹쳐 보여준다.");
            Assert.That(paper.PictureIsFinal, Is.False);

            PutPicture(PaperPath, Color.white, 121, 117);
            root.StartPuzzle("p01");
            paper = root.Puzzle.Board<PickOneBoard>().OptionPapers[1];
            Assert.That(paper.PictureIsFinal, Is.True);
            Assert.That(paper.Writing, Is.Empty, "최종 그림에는 글이 그림 안에 있으므로 겹치지 않는다.");
        }
    }
}
