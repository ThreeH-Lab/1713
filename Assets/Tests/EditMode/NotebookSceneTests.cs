using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class NotebookSceneTests : SceneTestBase
    {
        [Test]
        public void StartsEmpty()
        {
            Assert.That(root.Notebook.CountLabel, Is.EqualTo("수첩 0"));
            Assert.That(root.Notebook.IsOpen, Is.False);

            root.OpenNotebook();
            Assert.That(root.Notebook.IsOpen, Is.True);
            Assert.That(root.Notebook.Cards, Is.Empty);
            Assert.That(root.Notebook.EmptyNoteVisible, Is.True);

            root.CloseNotebook();
            Assert.That(root.Notebook.IsOpen, Is.False);
        }

        [Test]
        public void MemoAndDrawerGoIntoTheNotebookAndTheCountChanges()
        {
            PressToEnd();
            Assert.That(root.Toast.ShownCount, Is.EqualTo(1), "도입은 물음 하나를 남긴다.");

            root.PressHotspot("memo");
            Assert.That(root.Notebook.CountLabel, Is.EqualTo("수첩 0"), "증거는 대화가 끝난 뒤에 들어간다.");
            PressToEnd();
            Assert.That(root.Notebook.CountLabel, Is.EqualTo("수첩 1"));
            Assert.That(root.Toast.IsVisible, Is.True);
            Assert.That(root.Toast.Text, Is.EqualTo("수첩에 적었다: 환영 메모"));

            root.PressHotspot("drawer");
            PressToEnd();
            Assert.That(root.Notebook.CountLabel, Is.EqualTo("수첩 2"));
            Assert.That(root.Toast.Text, Does.StartWith("수첩에 적었다: 전임자의 쪽지\n"), "쪽지와 함께 물음도 생긴다.");
            Assert.That(root.Toast.ShownCount, Is.EqualTo(3));

            root.OpenNotebook();
            Assert.That(root.Notebook.EmptyNoteVisible, Is.False);
            Assert.That(root.Notebook.Cards.Select(c => c.Name), Is.EqualTo(new[] { "환영 메모", "전임자의 쪽지" }));
            var memo = root.Notebook.Cards[0];
            Assert.That(memo.Description, Is.EqualTo(root.Data.FindEvidence("memo").desc));
            Assert.That(memo.PictureName, Is.EqualTo("ev_memo"));
        }

        [Test]
        public void SameEvidenceTwiceIsCountedOnceAndNotAnnouncedAgain()
        {
            PressToEnd();
            root.PressHotspot("memo");
            PressToEnd();
            root.PressHotspot("memo");
            PressToEnd();

            Assert.That(root.Notebook.CountLabel, Is.EqualTo("수첩 1"));
            Assert.That(root.Toast.ShownCount, Is.EqualTo(2), "도입의 물음 하나, 메모 하나.");
            root.OpenNotebook();
            Assert.That(root.Notebook.Cards.Count, Is.EqualTo(1));
        }

        [Test]
        public void CanOpenDuringDialogueWithoutMovingItOn()
        {
            // The intro is still playing.
            Assert.That(root.Dialogue.IsPlaying, Is.True);
            int line = root.Dialogue.LineIndex;

            root.OpenNotebook();
            Assert.That(root.Notebook.IsOpen, Is.True);
            root.CloseNotebook();

            Assert.That(root.Dialogue.IsPlaying, Is.True);
            Assert.That(root.Dialogue.LineIndex, Is.EqualTo(line));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Dialogue));
        }

        [Test]
        public void HotspotsDoNotReactWhileTheNotebookIsOpen()
        {
            PressToEnd();
            root.OpenNotebook();
            root.PressHotspot("drawer");
            Assert.That(root.Dialogue.IsPlaying, Is.False);
            Assert.That(root.State.IsSeen("desk", "drawer"), Is.False);

            root.CloseNotebook();
            root.PressHotspot("drawer");
            Assert.That(root.Dialogue.IsPlaying, Is.True);
        }
    }
}
