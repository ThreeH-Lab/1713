using System.IO;
using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// M19: an ending shown as a card in the middle of a chapter. Its button leads back to the
    /// game, and whatever was to follow the card happens then.
    /// </summary>
    public class EndingCardSceneTests : SceneTestBase
    {
        static EndingCardDef Card() => new EndingCardDef
        {
            id = "t_dropout", title = "탈락", body = "그날 밤 나는 집으로 갔다.", button = "로비로 돌아간다",
        };

        static DialogueDef Leaving() => new DialogueDef
        {
            id = "t_leave",
            lines = { new LineDef { who = "", text = "회전문 밖은 조용하다." } },
            then =
            {
                new ActionDef { type = ActionDef.ShowEnding, id = "t_dropout" },
                new ActionDef { type = ActionDef.SetFlag, id = "seen_dropout" },
            },
        };

        [SetUp]
        public void AddTheCard()
        {
            PressToEnd();
            root.Data.chapter.endings.Add(Card());
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        [Test]
        public void TheCardShowsItsOwnTitleBodyAndButtonWithoutTheEvidenceCount()
        {
            root.Play(Leaving(), root.ShowExplore);
            PressToEnd();

            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            Assert.That(root.CurrentEndingCard.id, Is.EqualTo("t_dropout"));
            Assert.That(root.Ending.IsVisible, Is.True);
            Assert.That(root.Ending.Title, Is.EqualTo("탈락"));
            Assert.That(root.Ending.Body, Is.EqualTo("그날 밤 나는 집으로 갔다."));
            Assert.That(root.Ending.ButtonLabel, Is.EqualTo("로비로 돌아간다"));
            Assert.That(root.Ending.Count, Is.EqualTo(""));
            Assert.That(root.Ending.List, Is.EqualTo(""));
            Assert.That(root.Explore.IsVisible, Is.False);
            Assert.That(root.State.HasFlag("seen_dropout"), Is.False, "카드 뒤에 올 일은 카드를 닫은 뒤에 일어난다.");
        }

        [Test]
        public void TheButtonLeadsBackToTheSamePlaceAndTheChapterGoesOn()
        {
            string chapter = root.Data.chapter.id;
            string location = root.State.location;
            int evidence = root.State.evidence.Count;

            root.Play(Leaving(), root.ShowExplore);
            PressToEnd();
            root.LeaveEnding();

            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.CurrentEndingCard, Is.Null);
            Assert.That(root.Ending.IsVisible, Is.False);
            Assert.That(root.Explore.IsVisible, Is.True);
            Assert.That(root.Data.chapter.id, Is.EqualTo(chapter));
            Assert.That(root.State.location, Is.EqualTo(location));
            Assert.That(root.State.evidence.Count, Is.EqualTo(evidence));
            Assert.That(root.State.HasFlag("seen_dropout"), Is.True);
        }

        [Test]
        public void TheChaptersOwnClosingScreenStillGoesOnToTheNextChapter()
        {
            root.Play(Leaving(), root.ShowExplore);
            PressToEnd();
            root.LeaveEnding();

            root.EndChapter();
            Assert.That(root.CurrentEndingCard, Is.Null);
            Assert.That(root.Ending.Title, Is.EqualTo(root.Data.chapter.ending.title));
            root.LeaveEnding();
            PressToEnd();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch2"));
        }

        // ---- data rules ----

        static ChapterData Ch1() =>
            ChapterLoader.LoadFolder(Path.Combine(Application.dataPath, "Game", "Data", "ch1"));

        [Test]
        public void ValidatorRefusesAnEndingThatDoesNotExist()
        {
            var data = Ch1();
            data.dialogues[0].then.Add(new ActionDef { type = ActionDef.ShowEnding, id = "nope" });
            Assert.That(ChapterValidator.Validate(data).Any(e => e.Contains("없는 결말 id \"nope\"")), Is.True);
        }

        [Test]
        public void ValidatorRefusesACardWithoutAButton()
        {
            var data = Ch1();
            var card = Card();
            card.button = "";
            data.chapter.endings.Add(card);
            Assert.That(ChapterValidator.Validate(data).Any(e => e.Contains("button이 모두 있어야 한다")), Is.True);
        }

        [Test]
        public void ACardDoesNotCountAsTheEndOfTheChapter()
        {
            // The chapter must still be finishable by its own ending after a card has been shown.
            var data = Ch1();
            data.chapter.endings.Add(Card());
            data.dialogues[0].then.Insert(0, new ActionDef { type = ActionDef.ShowEnding, id = "t_dropout" });
            Assert.That(ChapterValidator.Validate(data), Is.Empty);
        }
    }
}
