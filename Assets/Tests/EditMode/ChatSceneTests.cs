using System.IO;
using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// M13: the chat screen. A press brings the next message, a choice waits for an answer,
    /// the answer leaves a flag and brings its own reply, and the game goes on afterwards.
    /// </summary>
    public class ChatSceneTests : SceneTestBase
    {
        ChatDef Def => root.Data.FindChat("chat1");

        // Chapter 2 opens with its intro, and the intro leads into the first chat.
        void OpenChat1()
        {
            PressToEnd();
            root.EndChapter();
            root.LeaveEnding();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch2"));
            for (int guard = 0; guard < 500 && root.Dialogue.IsPlaying; guard++) PressThroughLine();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Chat), "2장 도입 대화가 끝나면 채팅이 열려야 한다.");
        }

        void AdvanceToChoice()
        {
            for (int guard = 0; guard < 100 && !root.ChatChoosing; guard++) root.AdvanceChat();
            Assert.That(root.ChatChoosing, Is.True);
        }

        [Test]
        public void IntroLeadsIntoTheChatWithItsFirstMessage()
        {
            OpenChat1();
            Assert.That(root.Chat.IsOpen, Is.True);
            Assert.That(root.Chat.Title, Is.EqualTo(UiText.ChatTitle));
            Assert.That(root.CurrentChat, Is.SameAs(Def));
            Assert.That(root.Explore.IsVisible, Is.False);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(UiText.ChatPrompt));

            Assert.That(root.Chat.Bubbles.Count, Is.EqualTo(1));
            Assert.That(root.Chat.Bubbles[0].Side, Is.EqualTo(ChatSide.Me));
            Assert.That(root.Chat.Bubbles[0].Text, Is.EqualTo(Def.steps[0].text));
        }

        [Test]
        public void EachPressAddsOneMessageOnItsOwnSide()
        {
            OpenChat1();
            root.AdvanceChat();
            Assert.That(root.Chat.Bubbles.Count, Is.EqualTo(2));
            var second = root.Chat.Bubbles[1];
            Assert.That(second.Side, Is.EqualTo(ChatSide.Other));
            Assert.That(second.Sender, Is.EqualTo("13"));
            Assert.That(second.Text, Is.EqualTo(Def.steps[1].text));
            // Earlier messages stay on the screen.
            Assert.That(root.Chat.Bubbles[0].Text, Is.EqualTo(Def.steps[0].text));
        }

        [Test]
        public void ChoiceWaitsForAnAnswer()
        {
            OpenChat1();
            AdvanceToChoice();
            var choice = Def.steps.First(s => s.IsChoice);
            int shown = root.Chat.Bubbles.Count;

            Assert.That(root.Dialogue.View.Body, Is.EqualTo(UiText.ChatChoose));
            Assert.That(root.Choices.Current.Select(c => c.Label), Is.EqualTo(choice.options.Select(o => o.label)));

            root.AdvanceChat();
            root.AdvanceChat();
            Assert.That(root.Chat.Bubbles.Count, Is.EqualTo(shown), "답을 고르기 전에는 눌러도 넘어가지 않는다.");
            Assert.That(root.ChatChoosing, Is.True);
        }

        [TestCase(0, "chat1_vault", "chat1_who")]
        [TestCase(1, "chat1_who", "chat1_vault")]
        public void AnswerIsSentLeavesItsFlagAndBringsItsReply(int pick, string set, string notSet)
        {
            OpenChat1();
            AdvanceToChoice();
            var option = Def.steps.First(s => s.IsChoice).options[pick];

            Assert.That(root.Choices.Press(option.label), Is.True);
            Assert.That(root.ChatChoosing, Is.False);
            Assert.That(root.Choices.Current, Is.Empty);
            Assert.That(root.State.HasFlag(set), Is.True);
            Assert.That(root.State.HasFlag(notSet), Is.False);

            var mine = root.Chat.Bubbles.Last();
            Assert.That(mine.Side, Is.EqualTo(ChatSide.Me));
            Assert.That(mine.Text, Is.EqualTo(option.label));

            root.AdvanceChat();
            var reply = root.Chat.Bubbles.Last();
            Assert.That(reply.Side, Is.EqualTo(ChatSide.Other));
            Assert.That(reply.Text, Is.EqualTo(option.reply[0].text));

            // Then the chat goes on with what follows the choice, whichever answer was given.
            root.AdvanceChat();
            int after = Def.steps.FindIndex(s => s.IsChoice) + 1;
            Assert.That(root.Chat.Bubbles.Last().Text, Is.EqualTo(Def.steps[after].text));
        }

        [Test]
        public void AfterTheLastMessageTheGameGoesOn()
        {
            OpenChat1();
            PressToEnd();
            Assert.That(root.Chat.IsOpen, Is.False);
            Assert.That(root.CurrentChat, Is.Null);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.location, Is.EqualTo("desk"));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(UiText.ExplorePrompt));
        }

        [Test]
        public void TheAnswerIsStillThereAfterContinuing()
        {
            OpenChat1();
            AdvanceToChoice();
            root.ChooseChatOption(1);
            PressToEnd();

            RestartGame();
            root.ContinueGame();
            Assert.That(root.State.HasFlag("chat1_who"), Is.True, "고른 답은 세이브에 남는다.");
        }

        [Test]
        public void NotebookCanBeOpenedDuringAChatAndBlocksIt()
        {
            OpenChat1();
            int shown = root.Chat.Bubbles.Count;
            root.OpenNotebook();
            root.AdvanceChat();
            Assert.That(root.Chat.Bubbles.Count, Is.EqualTo(shown), "수첩이 열려 있으면 채팅이 넘어가지 않는다.");
            root.CloseNotebook();
            root.AdvanceChat();
            Assert.That(root.Chat.Bubbles.Count, Is.EqualTo(shown + 1));
        }

        // ---- data rules ----

        static ChapterFiles Ch2Files() =>
            ChapterLoader.ReadFolder(Path.Combine(Application.dataPath, "Game", "Data", "ch2"));

        static void AssertError(ChapterFiles files, string part)
        {
            var errors = ChapterValidator.Validate(ChapterLoader.Parse(files));
            Assert.That(errors.Any(e => e.Contains(part)), Is.True, "나온 오류:\n" + string.Join("\n", errors));
        }

        [Test]
        public void ValidatorCatchesAChatThatIsNeverStarted()
        {
            var f = Ch2Files();
            Assert.That(f.dialogues, Does.Contain("\"startChat\", \"id\": \"chat1\""));
            f.dialogues = f.dialogues.Replace("{ \"do\": \"startChat\", \"id\": \"chat1\" }", "");
            AssertError(f, "채팅 chat1: 시작할 방법이 없다");
        }

        [Test]
        public void ValidatorCatchesAMissingChatId()
        {
            var f = Ch2Files();
            f.dialogues = f.dialogues.Replace("\"startChat\", \"id\": \"chat1\"", "\"startChat\", \"id\": \"chat9\"");
            AssertError(f, "없는 채팅 id \"chat9\"");
        }

        [Test]
        public void ValidatorCatchesAChoiceWithOneAnswer()
        {
            var f = Ch2Files();
            f.chats = "{ \"chat1\": { \"steps\": [ { \"from\": \"me\", \"text\": \"가\" }, " +
                      "{ \"choose\": [ { \"label\": \"나\" } ] } ] } }";
            AssertError(f, "답이 두 개 이상 있어야 한다");
        }
    }
}
