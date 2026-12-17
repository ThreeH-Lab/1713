using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>What the data check says about questions. Tried on chapter 1 with questions added in code.</summary>
    public class QuestionDataTests
    {
        static string DataRoot => Path.Combine(Application.dataPath, "Game", "Data");

        // Chapter 1 without the questions it ships with, so each test starts from none.
        static ChapterData Ch1()
        {
            var files = ChapterLoader.ReadFolder(Path.Combine(DataRoot, "ch1"));
            files.questions = "[]";
            var data = ChapterLoader.Parse(files);
            foreach (var dlg in data.dialogues) dlg.then.RemoveAll(a => a.type == ActionDef.AskQuestion);
            foreach (var loc in data.locations)
            {
                if (loc.unlock.Contains("answered_")) loc.unlock = "has:note & has:power & has:plan";
                foreach (var h in loc.hotspots) h.reactions.RemoveAll(r => r.condition.Contains("answered_"));
            }
            data.dialogues.RemoveAll(dlg => dlg.id == "desk_next_after" || dlg.id == "common_water_after");
            return data;
        }

        static DialogueDef Scene(params ActionDef[] then)
        {
            var scene = new DialogueDef();
            scene.lines.Add(new LineDef { who = "", text = "장면" });
            scene.then.AddRange(then);
            return scene;
        }

        static QuestionDef Good(string id) => new QuestionDef
        {
            id = id, text = "물음", note = "답", wrong = "아니다",
            answer = { "memo", "order" }, hints = { "힌트" }, scene = Scene(),
        };

        // The intro leaves the question in the notebook.
        static void Ask(ChapterData data, string id) =>
            data.FindDialogue(data.chapter.intro).then.Add(new ActionDef { type = ActionDef.AskQuestion, id = id });

        static ChapterData With(QuestionDef q, bool ask = true)
        {
            var data = Ch1();
            data.questions.Add(q);
            if (ask) Ask(data, q.id);
            return data;
        }

        static void AssertError(ChapterData data, string part)
        {
            var errors = ChapterValidator.Validate(data);
            Assert.That(errors.Any(e => e.Contains(part)), Is.True,
                $"\"{part}\"가 들어간 오류가 나와야 한다. 실제 오류:\n" + string.Join("\n", errors));
        }

        static void AssertClean(ChapterData data) =>
            Assert.That(ChapterValidator.Validate(data), Is.Empty);

        [Test]
        public void ChapterOneWithoutQuestionsIsSound() => AssertClean(Ch1());

        [Test]
        public void AGoodQuestionPasses() => AssertClean(With(Good("x")));

        [Test]
        public void QuestionNobodyAsksIsCaught() =>
            AssertError(With(Good("x"), ask: false), "questions.json x: 띄우는 곳이 없다.");

        [Test]
        public void AskingAnUnknownQuestionIsCaught()
        {
            var data = Ch1();
            Ask(data, "nope");
            AssertError(data, "없는 물음 id \"nope\"");
        }

        [Test]
        public void OneEvidenceAnswerIsCaught()
        {
            var q = Good("x");
            q.answer.RemoveAt(1);
            AssertError(With(q), "questions.json x: 답의 증거는 2개나 3개여야 한다.");
        }

        [Test]
        public void FourEvidenceAnswerIsCaught()
        {
            var q = Good("x");
            q.answer.AddRange(new[] { "note", "power" });
            AssertError(With(q), "questions.json x: 답의 증거는 2개나 3개여야 한다.");
        }

        [Test]
        public void TheSameEvidenceTwiceIsCaught()
        {
            var q = Good("x");
            q.answer[1] = "memo";
            AssertError(With(q), "questions.json x: 답에 같은 증거가 두 번 나온다.");
        }

        [Test]
        public void QuestionWithoutAHintIsCaught()
        {
            var q = Good("x");
            q.hints.Clear();
            AssertError(With(q), "questions.json x: 힌트가 없다.");
        }

        [Test]
        public void QuestionWithoutASceneIsCaught()
        {
            var q = Good("x");
            q.scene = new DialogueDef();
            AssertError(With(q), "questions.json x: lines가 비어 있다.");
        }

        [Test]
        public void UnknownEvidenceInACoreAnswerIsCaught()
        {
            var q = Good("x");
            q.core = true;
            q.answer[1] = "report";
            AssertError(With(q), "questions.json x: 없는 증거 id \"report\"");
        }

        [Test]
        public void ReactionToAnAnswerEvidenceIsCaught()
        {
            var q = Good("x");
            q.reactions.Add(new QuestionReactionDef { evidence = "memo", text = "말" });
            AssertError(With(q), "questions.json x: 답에 들어가는 증거 \"memo\"에는 반응을 달 수 없다.");
        }

        [Test]
        public void ReactionWithNothingToSayIsCaught()
        {
            var q = Good("x");
            q.reactions.Add(new QuestionReactionDef { evidence = "note" });
            AssertError(With(q), "questions.json x: 증거 \"note\"의 반응에 글이 없다.");
        }

        [Test]
        public void SideQuestionMayNotGiveEvidence()
        {
            var q = Good("x");
            q.scene = Scene(new ActionDef { type = ActionDef.GiveEvidence, id = "talk" });
            AssertError(With(q), "questions.json x: 덤 물음의 then에는 askQuestion과 setFlag만 쓸 수 있다.");

            var fine = Good("x");
            fine.scene = Scene(new ActionDef { type = ActionDef.SetFlag, id = "thought_it_through" });
            AssertClean(With(fine));
        }

        [Test]
        public void CoreQuestionMayNotNeedAnOptionalConfront()
        {
            var q = Good("x");
            q.core = true;
            q.answer = new List<string> { "note", "talk" };
            AssertError(With(q), "questions.json x: 핵심 물음인데 선택 사항을 건너뛰면 답할 수 없다.");
        }

        [Test]
        public void ACoreQuestionTheChapterCanEndWithoutIsCaught()
        {
            // Asked, answerable, but nothing waits for the answer: the corridor still opens on the evidence.
            var q = Good("x");
            q.core = true;
            q.answer = new List<string> { "note", "power", "plan" };
            AssertError(With(q), "questions.json x: 핵심 물음인데 답하지 않아도 장을 끝낼 수 있다.");
        }

        static ChapterData CorridorWaitsFor(bool core)
        {
            var q = Good("x");
            q.core = core;
            q.answer = new List<string> { "note", "power", "plan" };
            var data = With(q);
            data.FindLocation("corr").unlock = "flag:answered_x";
            return data;
        }

        [Test]
        public void LockedPlaceCanWaitForACoreAnswer() => AssertClean(CorridorWaitsFor(core: true));

        [Test]
        public void LockedPlaceMayNotWaitForASideAnswer() =>
            AssertError(CorridorWaitsFor(core: false), "선택 사항(추궁, 덤 물음)을 하지 않으면 이 장을 끝낼 수 없다.");

        [Test]
        public void ConditionOnAnUnknownAnswerIsCaught()
        {
            var data = Ch1();
            data.FindLocation("corr").unlock = "flag:answered_nope";
            AssertError(data, "플래그 \"answered_nope\"를 설정하는 곳이 없다.");
        }

        [Test]
        public void AReactionSceneMayAskAnotherQuestion()
        {
            var first = Good("x");
            first.reactions.Add(new QuestionReactionDef
            {
                evidence = "note",
                scene = Scene(new ActionDef { type = ActionDef.AskQuestion, id = "y" }),
            });
            var data = With(first);
            data.questions.Add(Good("y"));
            AssertClean(data);
        }

        [Test]
        public void EarlierQuestionsCountAsMaybe()
        {
            var data = Ch1();
            data.carriedQuestions.Add(Good("old"));
            var water = data.FindLocation("common").hotspots.Find(h => h.id == "water");
            water.reactions.Insert(0, new ReactionDef { condition = "flag:answered_old", dialogue = water.reactions[0].dialogue });
            AssertClean(data);

            data.FindLocation("corr").unlock = "flag:answered_old";
            AssertError(data, "mayHave");
        }

        [Test]
        public void AnIdUsedByAnEarlierChapterIsCaught()
        {
            var data = With(Good("x"));
            data.carriedQuestions.Add(Good("x"));
            AssertError(data, "questions.json x: id가 겹친다.");
        }

        // Every chapter the way the game loads it: knowing the evidence and questions before it.
        static List<ChapterData> AllChapters()
        {
            var all = Directory.GetDirectories(DataRoot).Select(ChapterLoader.LoadFolder)
                .OrderBy(c => c.chapter.number).ToList();
            for (int i = 0; i < all.Count; i++)
                for (int j = 0; j < i; j++)
                {
                    all[i].carriedEvidence.AddRange(all[j].evidence);
                    all[i].carriedQuestions.AddRange(all[j].questions);
                }
            return all;
        }

        [Test]
        public void EveryOldPairIsNowASideQuestion()
        {
            var expected = new Dictionary<string, string[]>
            {
                { "ch2", new[] { "lives", "another" } },
                { "ch3", new[] { "household", "pattern" } },
                { "ch4", new[] { "pen", "notfire" } },
                { "ch5", new[] { "moves", "piece" } },
            };
            foreach (var data in AllChapters().Where(c => expected.ContainsKey(c.chapter.id)))
            {
                string id = data.chapter.id;
                Assert.That(data.questions.Select(q => q.id).ToArray(), Is.EqualTo(expected[id]), id);
                Assert.That(data.questions.All(q => !q.core && q.answer.Count == 2), Is.True, id);
                Assert.That(ChapterValidator.Validate(data), Is.Empty, id);
            }
        }

        [Test]
        public void NoChapterKeepsALinksFile()
        {
            Assert.That(Directory.GetFiles(DataRoot, "links.json", SearchOption.AllDirectories), Is.Empty);
        }

        [Test]
        public void SideQuestionEvidenceExistsSomewhere()
        {
            var all = AllChapters();
            var last = all[all.Count - 1];
            foreach (var data in all)
                foreach (var q in data.questions)
                    foreach (string e in q.answer.Concat(q.reactions.Select(r => r.evidence)))
                        Assert.That(last.FindEvidence(e), Is.Not.Null, $"{data.chapter.id} {q.id}: 없는 증거 id \"{e}\"");
        }

        [Test]
        public void TheWelcomeMemoSceneAgreesWithWhoseHandItIs()
        {
            // The memo and directive 「나」 are Haewon's: her signature ends in a dot, it does not rise.
            var hand = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch1")).FindQuestion("hand");
            Assert.That(hand.scene.lines.Any(l => l.text.Contains("올려 긋는")), Is.False);
            Assert.That(hand.scene.lines.Any(l => l.text == "서명 끝을 점으로 찍는 버릇이 같다. 획을 위로 올려 긋지 않는다."), Is.True);
            // The pictures differ only in how the signature ends: nothing may say the letters lean.
            Assert.That(hand.scene.lines.Any(l => l.text.Contains("누운") || l.text.Contains("누워")), Is.False);
        }
    }
}
