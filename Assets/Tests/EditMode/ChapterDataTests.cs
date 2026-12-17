using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Data validation. Every chapter folder under Assets/Game/Data is checked, so a new
    /// chapter is covered as soon as its folder exists.
    /// </summary>
    public class ChapterDataTests
    {
        static string DataRoot => Path.Combine(Application.dataPath, "Game", "Data");

        static IEnumerable<string> ChapterFolders()
        {
            if (!Directory.Exists(DataRoot)) return new string[0];
            return Directory.GetDirectories(DataRoot).Select(Path.GetFileName).OrderBy(n => n).ToArray();
        }

        static ChapterFiles Ch1Files() => ChapterLoader.ReadFolder(Path.Combine(DataRoot, "ch1"));

        static string Replace(string text, string from, string to)
        {
            Assert.That(text, Does.Contain(from), "테스트가 바꾸려는 글자가 데이터에 없다: " + from);
            return text.Replace(from, to);
        }

        static List<string> Errors(ChapterFiles files) => ChapterValidator.Validate(ChapterLoader.Parse(files));

        static void AssertHasError(ChapterFiles files, string expectedPart)
        {
            var errors = Errors(files);
            Assert.That(errors.Any(e => e.Contains(expectedPart)), Is.True,
                $"\"{expectedPart}\"가 들어간 오류가 나와야 한다. 실제 오류:\n" + string.Join("\n", errors));
        }

        // ---- real data ----

        [Test]
        public void AtLeastOneChapterExists()
        {
            Assert.That(ChapterFolders(), Is.Not.Empty);
        }

        // A chapter the way the game loads it: knowing the evidence of the chapters before it.
        static ChapterData LoadWithEarlier(string folder)
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, folder));
            foreach (var other in ChapterFolders().Where(f => f != folder)
                         .Select(f => ChapterLoader.LoadFolder(Path.Combine(DataRoot, f)))
                         .Where(c => c.chapter.number < data.chapter.number)
                         .OrderBy(c => c.chapter.number))
                data.carriedEvidence.AddRange(other.evidence);
            return data;
        }

        [TestCaseSource(nameof(ChapterFolders))]
        public void WhatAChapterCountsOnCannotBeMissedEarlier(string folder)
        {
            var data = LoadWithEarlier(folder);
            var earlier = ChapterFolders().Select(f => ChapterLoader.LoadFolder(Path.Combine(DataRoot, f)))
                .Where(c => c.chapter.number < data.chapter.number).ToList();
            foreach (string id in data.chapter.requires)
            {
                var owner = earlier.FirstOrDefault(c => c.evidence.Any(e => e.id == id));
                Assert.That(owner, Is.Not.Null, $"{folder}: requires의 \"{id}\"는 앞 장의 증거가 아니다.");
                Assert.That(ChapterValidator.IsNeededToFinish(owner, id), Is.True,
                    $"{folder}: \"{id}\"는 {owner.chapter.id}에서 얻지 않고도 장을 끝낼 수 있다. 그러면 여기서 막힌다.");
            }
        }

        [Test]
        public void OptionalEvidenceIsNotNeededToFinish()
        {
            // The check above must be able to tell the difference: chapter 1's "talk" comes from an optional talk.
            var ch1 = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch1"));
            Assert.That(ChapterValidator.IsNeededToFinish(ch1, "talk"), Is.False);
            Assert.That(ChapterValidator.IsNeededToFinish(ch1, "plan"), Is.True);
        }

        [TestCaseSource(nameof(ChapterFolders))]
        public void ChapterLoadsAndPassesValidation(string folder)
        {
            var data = LoadWithEarlier(folder);
            var errors = ChapterValidator.Validate(data);
            Assert.That(errors, Is.Empty, "데이터 오류:\n" + string.Join("\n", errors));
            Assert.That(data.chapter.id, Is.EqualTo(folder), "chapter.json의 id는 폴더 이름과 같아야 한다.");
        }

        [TestCase("")]
        [TestCase("17층")]
        [TestCase("b1")]
        public void LocationNeedsAFloor(string floor)
        {
            var files = Ch1Files();
            files.locations = Replace(files.locations, @"""id"": ""desk"", ""name"": ""내 자리"", ""floor"": ""12""",
                $@"""id"": ""desk"", ""name"": ""내 자리"", ""floor"": ""{floor}""");
            Assert.That(Errors(files), Has.Some.StartsWith("장소 desk: floor(층)가 없거나 형식이 틀리다."));
        }

        [Test]
        public void EveryShippedLocationHasItsFloor()
        {
            var expected = new Dictionary<string, string>
            {
                ["desk"] = "12", ["common"] = "12",
                ["sec"] = "17", ["chair"] = "17", ["corr"] = "17", ["night"] = "17", ["room"] = "17",
                ["advisor"] = "20", ["mail"] = "1", ["lobby"] = "1", ["guard"] = "B1",
                ["street"] = "out", ["grave"] = "out",
            };
            foreach (var folder in ChapterFolders())
                foreach (var loc in ChapterLoader.LoadFolder(Path.Combine(DataRoot, folder)).locations)
                {
                    Assert.That(expected.ContainsKey(loc.id), Is.True, $"{folder} {loc.id}: 층을 정하지 않은 장소다.");
                    Assert.That(loc.floor, Is.EqualTo(expected[loc.id]), $"{folder} {loc.id}");
                }
        }

        [Test]
        public void ChaptersChainTogether()
        {
            var chapters = ChapterFolders()
                .Select(f => ChapterLoader.LoadFolder(Path.Combine(DataRoot, f))).ToList();
            var ids = chapters.Select(c => c.chapter.id).ToList();

            Assert.That(chapters.Select(c => c.chapter.number), Is.Unique, "장 번호가 겹친다.");
            foreach (var c in chapters)
            {
                if (c.chapter.next == "") continue;
                Assert.That(ids, Does.Contain(c.chapter.next), $"{c.chapter.id}: 없는 다음 장 \"{c.chapter.next}\".");
                var next = chapters.First(x => x.chapter.id == c.chapter.next);
                Assert.That(next.chapter.number, Is.GreaterThan(c.chapter.number), $"{c.chapter.id}: 다음 장의 번호가 더 커야 한다.");
            }

            // The notebook is carried from chapter to chapter, so an id may be used only once in the whole game.
            Assert.That(chapters.SelectMany(c => c.evidence.Select(e => e.id)), Is.Unique, "증거 id가 장끼리 겹친다.");
        }

        [Test]
        public void Chapter2HasExpectedContent()
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch2"));
            Assert.That(data.evidence.Select(e => e.id),
                Is.EquivalentTo(new[] { "empno", "flight", "loop", "parcel", "sheet", "nanny" }));
            Assert.That(data.locations.Select(l => l.id), Is.EqualTo(new[] { "desk", "common", "mail", "guard", "corr" }));
            Assert.That(data.puzzles.Select(p => p.number), Is.EqualTo(new[] { 4, 5, 6 }));
            Assert.That(data.puzzles.Select(p => p.type),
                Is.EqualTo(new[] { PuzzleDef.OrderCards, PuzzleDef.SpotRegion, PuzzleDef.PickOne }));
            Assert.That(data.confronts.Select(c => c.id), Is.EqualTo(new[] { "c_nanny" }));
            Assert.That(data.confronts[0].optional, Is.True);
            Assert.That(data.chats.Select(c => c.id), Is.EqualTo(new[] { "chat1", "chat2" }));
            Assert.That(data.FindLocation("mail").unlock, Is.EqualTo("flag:heard_parcel"));
            Assert.That(data.FindLocation("corr").unlock, Is.EqualTo("has:flight & has:loop & has:parcel"));
            // No leftover of the stand-in exit that M11 used.
            Assert.That(data.dialogues.Any(d => d.id.Contains("stub")), Is.False);
        }

        [Test]
        public void Chapter5HasExpectedContent()
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch5"));
            Assert.That(data.chapter.next, Is.EqualTo(""), "5장이 마지막 장이다.");
            Assert.That(data.evidence.Select(e => e.id), Is.EqualTo(new[] { "newroom", "move_night", "silence", "offer" }));
            Assert.That(data.locations.Select(l => l.id), Is.EqualTo(new[] { "sec", "corr", "guard", "chair", "night", "room" }));
            Assert.That(data.puzzles.Select(p => p.number), Is.EqualTo(new[] { 12, 13, 14 }));
            Assert.That(data.puzzles.Select(p => p.type),
                Is.EqualTo(new[] { PuzzleDef.FindDifferences, PuzzleDef.OrderCards, PuzzleDef.MatchPairs }));

            // What the chapter leans on must be in hand; what it only looks at may be missing.
            Assert.That(data.chapter.requires, Is.EqualTo(new[] { "drafts", "haewon", "sister" }));
            Assert.That(data.chapter.mayHave, Is.EqualTo(new[] { "report" }));
            Assert.That(data.chapter.mayHaveFlags, Is.EqualTo(new[] { "chat4_done", "chat5_done", "stayed" }));

            // The chairman has to be questioned: the offer comes out of it.
            var confront = data.FindConfront("c_chairman");
            Assert.That(confront.optional, Is.False);
            Assert.That(confront.stages.Select(s => s.statements.Single(st => st.contradiction != "").contradiction),
                Is.EqualTo(new[] { "haewon", "drafts", "sister", "newroom" }));

            // Four endings, all cards. Each one is followed by the record that it was seen.
            Assert.That(data.chapter.endings.Select(e => e.id), Is.EqualTo(new[] { "expose", "silence", "inherit", "truth" }));
            foreach (string id in new[] { "expose", "silence", "inherit", "truth" })
            {
                var scene = data.FindDialogue("end_" + id);
                Assert.That(scene.then.Select(a => a.type),
                    Is.EqualTo(new[] { ActionDef.ShowEnding, ActionDef.SetFlag, ActionDef.SetFlag }), id);
                Assert.That(scene.then[0].id, Is.EqualTo(id));
                Assert.That(scene.then[2].id, Is.EqualTo("seen_ending"));
            }

            // The true ending asks for the report and for everything she said to have been heard.
            var first = data.FindDialogue("final_first");
            Assert.That(first.choices.First(c => c.dialogue == "end_truth").condition,
                Is.EqualTo("has:report & flag:chat4_done & flag:chat5_done & flag:stayed"));
            Assert.That(first.choices.Any(c => c.dialogue == "closing"), Is.False, "결말을 하나 보기 전에는 마칠 수 없다.");
            Assert.That(data.FindDialogue("final_again").choices.Last().dialogue, Is.EqualTo("closing"));
        }

        [Test]
        public void AnswerThatLeadsNowhereIsCaught()
        {
            var files = ChapterLoader.ReadFolder(Path.Combine(DataRoot, "ch5"));
            files.dialogues = Replace(files.dialogues, "\"dialogue\": \"end_silence\" }", "\"dialogue\": \"nowhere\" }");
            AssertHasError(files, "없는 대화 id \"nowhere\"");
        }

        [Test]
        public void ChoiceWithNoAnswerAlwaysOnOfferIsCaught()
        {
            var files = ChapterLoader.ReadFolder(Path.Combine(DataRoot, "ch5"));
            files.dialogues = Replace(files.dialogues, "{ \"label\": \"세상에 알린다\", \"dialogue\"", "{ \"label\": \"세상에 알린다\", \"if\": \"has:offer\", \"dialogue\"");
            files.dialogues = Replace(files.dialogues, "{ \"label\": \"제안을 받는다\", \"dialogue\"", "{ \"label\": \"제안을 받는다\", \"if\": \"has:offer\", \"dialogue\"");
            files.dialogues = Replace(files.dialogues, "{ \"label\": \"내가 남는다\", \"dialogue\"", "{ \"label\": \"내가 남는다\", \"if\": \"has:offer\", \"dialogue\"");
            AssertHasError(files, "조건이 없는 답이 하나는 있어야 한다");
        }

        [Test]
        public void MayHaveMustNameEarlierEvidence()
        {
            var files = ChapterLoader.ReadFolder(Path.Combine(DataRoot, "ch5"));
            files.chapter = Replace(files.chapter, "\"mayHave\": [ \"report\" ]", "\"mayHave\": [ \"offer\" ]");
            AssertHasError(files, "mayHave: \"offer\"는 앞 장의 증거가 아니다");
        }

        [Test]
        public void Chapter4HasExpectedContent()
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch4"));
            Assert.That(data.evidence.Select(e => e.id), Is.EqualTo(
                new[] { "thursday", "door", "drafts", "haewon", "sister", "confession", "report" }));
            Assert.That(data.locations.Select(l => l.id),
                Is.EqualTo(new[] { "sec", "corr", "lobby", "night", "room", "advisor" }));
            Assert.That(data.puzzles.Select(p => p.number), Is.EqualTo(new[] { 9, 10, 11 }));
            Assert.That(data.puzzles.Select(p => p.type),
                Is.EqualTo(new[] { PuzzleDef.SpotRegion, PuzzleDef.PickOne, PuzzleDef.FillBlanks }));
            Assert.That(data.chapter.requires, Is.EqualTo(new[] { "former_talk", "driver", "files" }));

            // The fourth twist is a side path: the advisor does not have to be questioned.
            var confront = data.FindConfront("c_advisor");
            Assert.That(confront.optional, Is.True);
            Assert.That(confront.stages.Count, Is.EqualTo(2));
            Assert.That(confront.stages[0].statements.Single(s => s.contradiction != "").contradiction, Is.EqualTo("files"));
            Assert.That(confront.stages[1].statements.Single(s => s.contradiction != "").contradiction, Is.EqualTo("sister"));
            // The father's files say the same thing as the grave: either is taken.
            Assert.That(confront.stages[1].statements.Single(s => s.contradiction != "").also, Is.EqualTo(new[] { "files" }));

            // The only ending that can be seen here is a card, and the game comes back from it.
            Assert.That(data.chapter.endings.Select(e => e.id), Is.EqualTo(new[] { "dropout" }));
            var gate = data.FindDialogue("lobby_gate");
            Assert.That(gate.then.Select(a => a.type), Is.EqualTo(new[] { ActionDef.ShowEnding, ActionDef.SetFlag }));

            Assert.That(data.FindLocation("lobby").unlock, Is.EqualTo("has:thursday"));
            Assert.That(data.FindLocation("room").unlock, Is.EqualTo("has:door"));
            Assert.That(data.FindLocation("advisor").unlock, Is.EqualTo("flag:confessed"));
            // The three things the true ending will look for can all be set in this chapter or the last.
            Assert.That(data.FindChat("chat5").then.Single().id, Is.EqualTo("chat5_done"));
            Assert.That(data.FindDialogue("room_piano_stay").then.Single().id, Is.EqualTo("stayed"));
            // People stand in the scene; the backgrounds are drawn without them.
            Assert.That(data.FindLocation("room").hotspots.Single(h => h.figure != "").figure, Is.EqualTo("haewon_normal"));
            Assert.That(data.FindLocation("advisor").hotspots.Single(h => h.figure != "").figure, Is.EqualTo("advisor_normal"));
        }

        [Test]
        public void Chapter3HasExpectedContent()
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch3"));
            Assert.That(data.evidence.Select(e => e.id), Is.EquivalentTo(
                new[] { "former", "former_talk", "driver", "caretaker", "father", "transfer", "files" }));
            Assert.That(data.locations.Select(l => l.id),
                Is.EqualTo(new[] { "sec", "common", "guard", "corr", "street", "grave" }));
            Assert.That(data.puzzles.Select(p => p.number), Is.EqualTo(new[] { 7, 8 }));
            Assert.That(data.puzzles.Select(p => p.type), Is.EqualTo(new[] { PuzzleDef.PickOne, PuzzleDef.MatchPairs }));

            // The first confrontation that has to be done, and the first with two stages.
            var confront = data.FindConfront("c_guard");
            Assert.That(confront.optional, Is.False);
            Assert.That(confront.stages.Count, Is.EqualTo(2));
            Assert.That(confront.stages[0].statements.Single(s => s.contradiction != "").contradiction, Is.EqualTo("loop"));
            Assert.That(confront.stages[1].statements.Single(s => s.contradiction != "").contradiction, Is.EqualTo("former_talk"));

            Assert.That(data.chats.Select(c => c.id), Is.EqualTo(new[] { "chat3", "chat4" }));
            Assert.That(data.FindChat("chat3").title, Is.EqualTo("사내 메신저"));
            Assert.That(data.FindChat("chat4").title, Is.Empty);
            Assert.That(data.FindLocation("street").unlock, Is.EqualTo("has:former_talk & has:driver & has:caretaker"));
            Assert.That(data.FindLocation("grave").unlock, Is.EqualTo("flag:chairman_knows & has:transfer"));
            Assert.That(data.dialogues.Any(d => d.id.Contains("stub")), Is.False);
        }

        [Test]
        public void Chapter1HasExpectedContent()
        {
            var data = ChapterLoader.Parse(Ch1Files());
            Assert.That(data.evidence.Select(e => e.id),
                Is.EquivalentTo(new[] { "memo", "order", "note", "power", "plan", "talk" }));
            Assert.That(data.locations.Select(l => l.id), Is.EqualTo(new[] { "desk", "common", "corr" }));
            Assert.That(data.puzzles.Count, Is.EqualTo(3));
            Assert.That(data.confronts.Count, Is.EqualTo(1));
            Assert.That(data.FindDialogue("intro").lines.Count, Is.EqualTo(5));
            Assert.That(data.FindDialogue("intro").lines[2].PortraitImage, Is.EqualTo("senior_normal"));
            Assert.That(data.FindLocation("corr").unlock, Is.EqualTo("flag:answered_corridor"));
        }

        // ---- broken data must be caught ----

        [Test]
        public void CatchesAFigureThatDoesNotStandOnTheBottomEdge()
        {
            var f = Ch1Files();
            f.locations = Replace(f.locations, "[0.38, 0.28, 0.095, 0.72]", "[0.38, 0.10, 0.095, 0.72]");
            AssertHasError(f, "rect가 그림 아래 끝까지 닿아야 한다");
        }

        [Test]
        public void CatchesFigureIfWithoutAFigure()
        {
            var f = Ch1Files();
            f.locations = Replace(f.locations, "\"figure\": \"senior_normal\"", "\"figureIf\": \"has:note\"");
            AssertHasError(f, "figureIf는 figure가 있을 때만 쓴다");
        }

        [Test]
        public void AFigureIsThereOnlyWhileItsConditionHolds()
        {
            var spot = new HotspotDef { figure = "senior_normal", figureIf = "!has:transfer" };
            var state = new GameState();
            Assert.That(ExploreRules.FigureFor(spot, state), Is.EqualTo("senior_normal"));
            state.AddEvidence("transfer");
            Assert.That(ExploreRules.FigureFor(spot, state), Is.EqualTo(""));
            Assert.That(ExploreRules.FigureFor(new HotspotDef(), state), Is.EqualTo(""));
        }

        [Test]
        public void CatchesUnknownEvidenceId()
        {
            var f = Ch1Files();
            f.dialogues = Replace(f.dialogues, "{ \"do\": \"giveEvidence\", \"id\": \"note\" }",
                "{ \"do\": \"giveEvidence\", \"id\": \"nope\" }");
            AssertHasError(f, "없는 증거 id \"nope\"");
        }

        [Test]
        public void CatchesUnknownEvidenceInCondition()
        {
            var f = Ch1Files();
            f.locations = Replace(f.locations, "\"if\": \"!has:order\", \"dialogue\": \"desk_tray_before\"",
                "\"if\": \"!has:ordr\", \"dialogue\": \"desk_tray_before\"");
            AssertHasError(f, "없는 증거 id \"ordr\"");
        }

        [Test]
        public void CatchesUnknownDialogueId()
        {
            var f = Ch1Files();
            f.locations = Replace(f.locations, "\"dialogue\": \"desk_drawer\"", "\"dialogue\": \"desk_drawerx\"");
            AssertHasError(f, "없는 대화 id \"desk_drawerx\"");
        }

        [Test]
        public void CatchesUnknownPuzzleAndAction()
        {
            var f = Ch1Files();
            f.dialogues = Replace(f.dialogues, "\"id\": \"p01\"", "\"id\": \"p99\"");
            AssertHasError(f, "없는 퍼즐 id \"p99\"");

            f = Ch1Files();
            f.dialogues = Replace(f.dialogues, "\"do\": \"endChapter\"", "\"do\": \"finish\"");
            AssertHasError(f, "알 수 없는 동작 \"finish\"");
        }

        [Test]
        public void CatchesLocationThatCannotBeUnlocked()
        {
            var f = Ch1Files();
            // "ghost" exists as evidence but nothing ever gives it.
            f.evidence = Replace(f.evidence, "{ \"id\": \"memo\"",
                "{ \"id\": \"ghost\", \"name\": \"x\", \"desc\": \"x\", \"image\": \"\" }, { \"id\": \"memo\"");
            f.locations = Replace(f.locations, "\"unlock\": \"flag:answered_corridor\"",
                "\"unlock\": \"has:note & has:power & has:ghost\"");
            AssertHasError(f, "장소 corr: 갈 수 없는 장소");
            AssertHasError(f, "증거 ghost: 얻을 방법이 없다");
            AssertHasError(f, "이 장을 끝낼 방법이 없다");
        }

        [Test]
        public void CatchesPuzzleWithoutCorrectAnswer()
        {
            var f = Ch1Files();
            f.puzzles = Replace(f.puzzles, "\"correct\": true", "\"correct\": false");
            AssertHasError(f, "퍼즐 p01: 정답인 부분이 정확히 하나여야 한다");
        }

        [Test]
        public void CatchesANumberThatDoesNotFitItsDigits()
        {
            var f = Ch1Files();
            f.puzzles = Replace(f.puzzles, "\"answer\": 380,", "\"answer\": 38000,");
            AssertHasError(f, "퍼즐 p02: 정답 38000이 4자리에 들어가지 않는다");
        }

        [Test]
        public void CatchesPartsOfASheetThatOverlap()
        {
            var f = Ch1Files();
            f.puzzles = Replace(f.puzzles, "{ \"rect\": [0.03, 0.62, 0.94, 0.35], \"correct\": true }",
                "{ \"rect\": [0.03, 0.40, 0.94, 0.35], \"correct\": true }");
            AssertHasError(f, "퍼즐 p01 종이 \"지시서 「나」\": 부분이 서로 겹친다");
        }

        [Test]
        public void ChapterOnePuzzlesDoNotSayHowToSolveThem()
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch1"));
            Assert.That(data.puzzles.Select(p => p.type), Is.EqualTo(new[] { PuzzleDef.PickPart, PuzzleDef.EnterNumber, PuzzleDef.FindDifferences }));
            Assert.That(data.FindPuzzle("p02").answer, Is.EqualTo(380));
            Assert.That(data.FindPuzzle("p03").spots.Count, Is.EqualTo(5));
            foreach (var p in data.puzzles)
            {
                Assert.That(p.hints.Count, Is.EqualTo(3), p.id + ": 힌트는 세 단계다.");
                Assert.That(p.question, Does.Not.Contain("빼"), p.id + ": 문제가 방법을 말한다.");
                Assert.That(p.question, Does.Not.Contain("서명"), p.id + ": 문제가 볼 곳을 말한다.");
            }
        }

        [Test]
        public void CatchesPuzzleWithoutHint()
        {
            var f = Ch1Files();
            // The first puzzle's hints, whatever they say.
            int from = f.puzzles.IndexOf("\"hints\": [");
            int to = f.puzzles.IndexOf("]", from);
            f.puzzles = f.puzzles.Substring(0, from) + "\"hints\": []" + f.puzzles.Substring(to + 1);
            AssertHasError(f, "퍼즐 p01: 힌트가 최소 한 개");
        }

        [Test]
        public void CatchesBadConditionSyntax()
        {
            var f = Ch1Files();
            f.locations = Replace(f.locations, "\"unlock\": \"flag:answered_corridor\"",
                "\"unlock\": \"note and power\"");
            AssertHasError(f, "읽을 수 없다");
        }

        [Test]
        public void CatchesChapterBlockedByOptionalConfront()
        {
            var f = Ch1Files();
            // Make the corridor need the evidence that only the optional confront gives.
            f.locations = Replace(f.locations, "\"unlock\": \"flag:answered_corridor\"",
                "\"unlock\": \"has:note & has:power & has:talk\"");
            AssertHasError(f, "선택 사항(추궁, 덤 물음)");
        }

        [Test]
        public void CatchesHotspotThatCanDoNothing()
        {
            var f = Ch1Files();
            f.locations = Replace(f.locations, "{ \"if\": \"\", \"dialogue\": \"desk_tray_after\" }",
                "{ \"if\": \"has:order\", \"dialogue\": \"desk_tray_after\" }");
            AssertHasError(f, "마지막 반응은 조건이 없어야 한다");
        }

        [Test]
        public void BrokenJsonReportsFileAndLine()
        {
            var f = Ch1Files();
            f.evidence = "[\n  { \"id\": \"memo\" \"name\": \"x\" }\n]";
            var e = Assert.Throws<DataException>(() => ChapterLoader.Parse(f));
            Assert.That(e.Message, Does.Contain("evidence.json"));
            Assert.That(e.Message, Does.Contain("2번째 줄"));
        }

        [Test]
        public void ChapterOneAsksItsThreeQuestions()
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch1"));
            Assert.That(data.questions.Select(q => q.id), Is.EqualTo(new[] { "corridor", "hand", "former" }));

            var corridor = data.FindQuestion("corridor");
            Assert.That(corridor.core, Is.True);
            Assert.That(corridor.answer, Is.EquivalentTo(new[] { "note", "power", "plan" }));
            Assert.That(data.FindQuestion("hand").answer, Is.EquivalentTo(new[] { "order", "memo" }));
            Assert.That(data.FindQuestion("hand").core, Is.False);
            Assert.That(data.FindQuestion("former").answer, Is.EquivalentTo(new[] { "note", "talk" }));
            Assert.That(ChapterValidator.Validate(data), Is.Empty);
        }

        [Test]
        public void ChapterOneEvidenceNoLongerStatesTheConclusion()
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch1"));
            Assert.That(data.FindEvidence("power").desc, Does.Not.Contain("방 하나"));
            Assert.That(data.FindEvidence("plan").desc, Does.Not.Contain("방 하나"));
            Assert.That(data.FindLocation("corr").unlock, Is.EqualTo("flag:answered_corridor"));
            Assert.That(data.FindLocation("corr").lockedLabel, Is.EqualTo("답하지 못한 물음이 있다"));
        }

        [Test]
        public void CatchesDifferencesThatShareAPlace()
        {
            var f = Ch1Files();
            f.puzzles = Replace(f.puzzles, "[0.276, 0.47, 0.06, 0.12]", "[0.20, 0.47, 0.06, 0.12]");
            AssertHasError(f, "퍼즐 p03: 다른 곳의 자리가 서로 겹친다");
        }

        [Test]
        public void TheFloorPlanDoesNotNameTheHiddenRoomAsAConclusion()
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch1"));
            // The plan says what is on paper: a room below, a wall above. What that means is the player's to say.
            Assert.That(data.FindEvidence("plan").desc, Does.Contain("1613호").And.Contain("3m"));
            Assert.That(data.FindEvidence("plan").desc, Does.Not.Contain("방이 있다").And.Not.Contain("숨"));
        }
    }
}
