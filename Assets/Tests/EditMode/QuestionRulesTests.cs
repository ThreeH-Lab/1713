using System.Collections.Generic;
using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Questions in the notebook: reading questions.json and the rules that need no screen.</summary>
    public class QuestionRulesTests
    {
        const string Questions = @"[
 { ""id"": ""room"", ""text"": ""무엇이 있나"", ""core"": true, ""answer"": [""a"", ""b"", ""c""],
   ""note"": ""답"", ""hints"": [""하나"", ""둘""], ""wrong"": ""아니다"",
   ""reactions"": [ { ""evidence"": ""d"", ""text"": ""d는 아니다"" },
                    { ""evidence"": ""e"", ""lines"": [ { ""who"": """", ""text"": ""장면"" } ],
                      ""then"": [ { ""do"": ""askQuestion"", ""id"": ""side"" } ] } ],
   ""lines"": [ { ""who"": """", ""text"": ""맞았다"" } ] },
 { ""id"": ""side"", ""text"": ""덤"", ""answer"": [""a"", ""d""], ""note"": ""n"", ""hints"": [""h""],
   ""lines"": [ { ""who"": """", ""text"": ""x"" } ] } ]";

        const string Locations = @"[
 { ""id"": ""desk"", ""name"": ""내 자리"", ""floor"": ""12"", ""background"": ""bg"", ""hotspots"": [
   { ""id"": ""next"", ""label"": ""옆자리"", ""rect"": [0, 0, 0.1, 0.1],
     ""reactions"": [ { ""if"": ""flag:answered_room"", ""dialogue"": ""after"" }, { ""if"": """", ""dialogue"": ""before"" } ] },
   { ""id"": ""tray"", ""label"": ""결재함"", ""rect"": [0.5, 0, 0.1, 0.1],
     ""reactions"": [ { ""if"": ""!flag:answered_room"", ""dialogue"": ""before"" }, { ""if"": """", ""dialogue"": ""after"" } ] } ] } ]";

        static ChapterData Data(string questions = Questions) => ChapterLoader.Parse(new ChapterFiles
        {
            chapter = @"{ ""id"": ""t"", ""number"": 1, ""title"": ""t"", ""startLocation"": ""desk"" }",
            evidence = "[]",
            locations = Locations,
            dialogues = "{}",
            questions = questions,
        });

        static QuestionDef Room(ChapterData d) => d.FindQuestion("room");

        [Test]
        public void ParsesAQuestion()
        {
            var room = Room(Data());
            Assert.That(room.text, Is.EqualTo("무엇이 있나"));
            Assert.That(room.core, Is.True);
            Assert.That(room.answer, Is.EqualTo(new[] { "a", "b", "c" }));
            Assert.That(room.hints.Count, Is.EqualTo(2));
            Assert.That(room.note, Is.EqualTo("답"));
            Assert.That(room.wrong, Is.EqualTo("아니다"));
            Assert.That(room.scene.id, Is.EqualTo("q_room"));
            Assert.That(room.scene.lines[0].text, Is.EqualTo("맞았다"));
            Assert.That(room.reactions.Count, Is.EqualTo(2));
            Assert.That(room.reactions[0].IsScene, Is.False);
            Assert.That(room.reactions[0].text, Is.EqualTo("d는 아니다"));
            Assert.That(room.reactions[1].IsScene, Is.True);
            Assert.That(room.reactions[1].scene.id, Is.EqualTo("q_room_e"));
            Assert.That(room.reactions[1].scene.then[0].type, Is.EqualTo(ActionDef.AskQuestion));
            Assert.That(Data().FindQuestion("side").core, Is.False);
        }

        [Test]
        public void MissingFileMeansNoQuestions()
        {
            Assert.That(Data(null).questions, Is.Empty);
        }

        [Test]
        public void OrderOfPlacingDoesNotMatter()
        {
            Assert.That(QuestionRules.FirstWrong(Room(Data()), new[] { "c", "a", "b" }), Is.Null);
        }

        [Test]
        public void FirstWrongNamesTheOneThatDoesNotFit()
        {
            Assert.That(QuestionRules.FirstWrong(Room(Data()), new[] { "a", "d", "b" }), Is.EqualTo("d"));
        }

        [Test]
        public void TooFewIsNotAnAnswer()
        {
            Assert.That(QuestionRules.FirstWrong(Room(Data()), new[] { "a", "b" }), Is.Not.Null);
        }

        [Test]
        public void OpenListsOnlyAskedAndUnanswered()
        {
            var data = Data();
            var state = new GameState();
            Assert.That(QuestionRules.Open(data, state), Is.Empty);

            state.SetFlag(QuestionRules.AskedFlag("room"));
            Assert.That(QuestionRules.Open(data, state).Select(q => q.id), Is.EqualTo(new[] { "room" }));
            Assert.That(QuestionRules.Answered(data, state), Is.Empty);

            state.SetFlag(QuestionRules.AnsweredFlag("room"));
            Assert.That(QuestionRules.Open(data, state), Is.Empty);
            Assert.That(QuestionRules.Answered(data, state).Select(q => q.id), Is.EqualTo(new[] { "room" }));
        }

        [Test]
        public void PastQuestionsComeLast()
        {
            var data = Data();
            var old = new QuestionDef { id = "old", text = "앞 장의 물음" };
            data.carriedQuestions.Add(old);
            var state = new GameState();
            state.SetFlag(QuestionRules.AskedFlag("old"));
            state.SetFlag(QuestionRules.AskedFlag("room"));

            Assert.That(QuestionRules.Open(data, state).Select(q => q.id), Is.EqualTo(new[] { "room", "old" }));
            Assert.That(QuestionRules.IsPast(data, old), Is.True);
            Assert.That(QuestionRules.IsPast(data, Room(data)), Is.False);
            Assert.That(data.FindQuestion("old"), Is.SameAs(old));
        }

        [Test]
        public void HintsGoRound()
        {
            var room = Room(Data());
            Assert.That(QuestionRules.Hint(room, 0), Is.EqualTo("하나"));
            Assert.That(QuestionRules.Hint(room, 1), Is.EqualTo("둘"));
            Assert.That(QuestionRules.Hint(room, 2), Is.EqualTo("하나"));
            Assert.That(QuestionRules.Hint(new QuestionDef(), 0), Is.EqualTo(""));
        }

        [Test]
        public void UnseenUntilItsFlagIsSet()
        {
            var data = Data();
            var state = new GameState();
            Assert.That(QuestionRules.HasUnseen(data, state), Is.False);
            state.SetFlag(QuestionRules.AskedFlag("room"));
            Assert.That(QuestionRules.HasUnseen(data, state), Is.True);
            state.SetFlag(QuestionRules.SeenFlag("room"));
            Assert.That(QuestionRules.HasUnseen(data, state), Is.False);
        }

        [Test]
        public void ReactionIsFoundByItsEvidence()
        {
            var room = Room(Data());
            Assert.That(QuestionRules.ReactionFor(room, "d").text, Is.EqualTo("d는 아니다"));
            Assert.That(QuestionRules.ReactionFor(room, "z"), Is.Null);
        }

        [Test]
        public void FindsHotspotsThatWaitForAnAnswer()
        {
            var data = Data();
            Assert.That(QuestionRules.HotspotsWaitingFor(data, Room(data)), Is.EqualTo(new List<string> { "desk.next" }));
        }

        [Test]
        public void ACoreQuestionIsReadyOnceItsEvidenceIsAllInHand()
        {
            var data = Data();
            var state = new GameState();
            state.SetFlag(QuestionRules.AskedFlag("room"));
            state.AddEvidence("a");
            state.AddEvidence("b");
            Assert.That(QuestionRules.ReadyToAnswer(data, state), Is.Null);

            state.AddEvidence("c");
            Assert.That(QuestionRules.ReadyToAnswer(data, state).id, Is.EqualTo("room"));

            state.SetFlag(QuestionRules.AnsweredFlag("room"));
            Assert.That(QuestionRules.ReadyToAnswer(data, state), Is.Null);
        }

        [Test]
        public void ASideQuestionNeverCallsThePlayerToTheNotebook()
        {
            var data = Data();
            var state = new GameState();
            state.SetFlag(QuestionRules.AskedFlag("side"));
            state.AddEvidence("a");
            state.AddEvidence("d");
            Assert.That(QuestionRules.ReadyToAnswer(data, state), Is.Null);
        }
    }
}
