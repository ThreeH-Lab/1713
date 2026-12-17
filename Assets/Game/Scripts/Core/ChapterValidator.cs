using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    /// <summary>
    /// Checks one chapter's data for broken references, puzzles that cannot be solved,
    /// places that cannot be reached and chapters that cannot be finished.
    /// Returns a list of problems; an empty list means the data is sound.
    /// </summary>
    public static class ChapterValidator
    {
        static readonly HashSet<string> ActionTypes = new HashSet<string>
        {
            ActionDef.GiveEvidence, ActionDef.SetFlag, ActionDef.StartPuzzle, ActionDef.StartConfront,
            ActionDef.GoTo, ActionDef.PlayDialogue, ActionDef.EndChapter, ActionDef.StartChat, ActionDef.ShowEnding, ActionDef.AskQuestion,
        };

        /// <summary>Longest fill_blanks sentence, not counting its blanks. It has to fit on one row.</summary>
        public const int MaxFillLine = 30;

        static readonly HashSet<string> PuzzleTypes = new HashSet<string> { PuzzleDef.PickOne, PuzzleDef.SpotRegion, PuzzleDef.OrderCards, PuzzleDef.MatchPairs, PuzzleDef.FillBlanks, PuzzleDef.EnterNumber, PuzzleDef.PickPart, PuzzleDef.FindDifferences };

        /// <summary>
        /// Whether the chapter cannot be finished without getting this piece of evidence.
        /// A later chapter may only count on evidence for which this holds.
        /// </summary>
        public static bool IsNeededToFinish(ChapterData d, string evidenceId)
        {
            var run = new Run(d, new List<string>());
            return !run.Simulate(false, evidenceId, true).ended;
        }

        public static List<string> Validate(ChapterData d)
        {
            var errors = new List<string>();
            var v = new Run(d, errors);
            v.CheckIds();
            v.CheckChapter();
            v.CheckLocations();
            v.CheckDialogues();
            v.CheckPuzzles();
            v.CheckConfronts();
            v.CheckChats();
            v.CheckQuestions();
            v.CheckFlags();
            // Reachability only means something when the references are sound.
            if (errors.Count == 0) v.CheckReachability();
            return errors;
        }

        sealed class Run
        {
            // Questions of this chapter: something to ask, two or three pieces of evidence to answer
            // with, a hint, and a scene of their own. See game-spec 4.7.
            public void CheckQuestions()
            {
                var seen = new HashSet<string>(d.carriedQuestions.Select(q => q.id));
                foreach (var q in d.questions)
                {
                    string w = $"questions.json {q.id}";
                    if (q.id == "") Add("questions.json: id가 없는 항목이 있다.");
                    if (!seen.Add(q.id)) Add($"{w}: id가 겹친다.");
                    if (q.text == "") Add($"{w}: text가 비어 있다.");
                    if (q.note == "") Add($"{w}: note가 비어 있다.");
                    if (q.hints.Count == 0) Add($"{w}: 힌트가 없다.");
                    if (q.hints.Any(string.IsNullOrWhiteSpace)) Add($"{w}: 내용이 빈 힌트가 있다.");
                    if (q.answer.Count < 2 || q.answer.Count > 3) Add($"{w}: 답의 증거는 2개나 3개여야 한다.");
                    if (q.answer.Distinct().Count() != q.answer.Count) Add($"{w}: 답에 같은 증거가 두 번 나온다.");
                    // A side question may be answered in a later chapter with evidence this one does not know yet.
                    if (q.core)
                        foreach (string e in q.answer) NeedEvidence(e, w);
                    CheckQuestionScene(q, q.scene, w);
                    if (q.scene.lines.Count == 0) Add($"{w}: lines가 비어 있다.");

                    var reacted = new HashSet<string>();
                    foreach (var reaction in q.reactions)
                    {
                        if (q.core) NeedEvidence(reaction.evidence, w);
                        if (reaction.evidence == "") Add($"{w}: 증거가 없는 반응이 있다.");
                        if (!reacted.Add(reaction.evidence)) Add($"{w}: 증거 \"{reaction.evidence}\"의 반응이 두 번 나온다.");
                        if (q.answer.Contains(reaction.evidence))
                            Add($"{w}: 답에 들어가는 증거 \"{reaction.evidence}\"에는 반응을 달 수 없다.");
                        if (!reaction.IsScene && reaction.text == "") Add($"{w}: 증거 \"{reaction.evidence}\"의 반응에 글이 없다.");
                        CheckQuestionScene(q, reaction.scene, w);
                    }
                }
            }

            // A side question can be answered chapters later, where this chapter's places and
            // dialogues are gone. So its scenes may only do what works anywhere.
            void CheckQuestionScene(QuestionDef q, DialogueDef scene, string w)
            {
                foreach (var line in scene.lines)
                    if (string.IsNullOrWhiteSpace(line.text)) Add($"{w}: 본문이 빈 줄이 있다.");
                if (scene.choices.Count > 0) Add($"{w}: choices는 쓸 수 없다.");
                if (!q.core && scene.then.Any(a => a.type != ActionDef.AskQuestion && a.type != ActionDef.SetFlag))
                    Add($"{w}: 덤 물음의 then에는 askQuestion과 setFlag만 쓸 수 있다.");
                else CheckActions(scene.then, w);
            }

            IEnumerable<DialogueDef> QuestionScenes(QuestionDef q)
            {
                yield return q.scene;
                foreach (var reaction in q.reactions) yield return reaction.scene;
            }

            readonly ChapterData d;
            readonly List<string> errors;
            readonly HashSet<string> evidenceIds, locationIds, dialogueIds, puzzleIds, confrontIds, chatIds;
            readonly HashSet<string> usedFlags = new HashSet<string>();
            string bannedEvidence;
            // A question to pretend is never answered, to see whether the chapter waits for it.
            string bannedQuestion;

            public Run(ChapterData data, List<string> errorList)
            {
                d = data;
                errors = errorList;
                evidenceIds = new HashSet<string>(d.evidence.Concat(d.carriedEvidence).Select(e => e.id));
                locationIds = new HashSet<string>(d.locations.Select(l => l.id));
                dialogueIds = new HashSet<string>(d.dialogues.Select(x => x.id));
                puzzleIds = new HashSet<string>(d.puzzles.Select(p => p.id));
                confrontIds = new HashSet<string>(d.confronts.Select(c => c.id));
                chatIds = new HashSet<string>(d.chats.Select(c => c.id));
            }

            void Add(string message) => errors.Add(message);

            // ---- ids ----

            public void CheckIds()
            {
                Unique("증거", d.evidence.Select(e => e.id));
                Unique("장소", d.locations.Select(l => l.id));
                Unique("퍼즐", d.puzzles.Select(p => p.id));
                Unique("추궁", d.confronts.Select(c => c.id));
                Unique("트리거", d.chapter.triggers.Select(t => t.id));
                foreach (var e in d.evidence)
                {
                    if (e.name == "") Add($"증거 {e.id}: 이름이 없다.");
                    if (e.desc == "") Add($"증거 {e.id}: 설명이 없다.");
                }
            }

            void Unique(string kind, IEnumerable<string> ids)
            {
                var seen = new HashSet<string>();
                foreach (string id in ids)
                {
                    if (id == "") Add($"{kind}: id가 비어 있는 항목이 있다.");
                    else if (!seen.Add(id)) Add($"{kind} id \"{id}\"가 두 번 나온다.");
                }
            }

            // ---- references ----

            void NeedDialogue(string id, string where)
            {
                if (id == "") Add($"{where}: 대화 id가 비어 있다.");
                else if (!dialogueIds.Contains(id)) Add($"{where}: 없는 대화 id \"{id}\".");
            }

            void NeedEvidence(string id, string where)
            {
                if (!evidenceIds.Contains(id)) Add($"{where}: 없는 증거 id \"{id}\".");
            }

            void CheckCondition(string expression, string where)
            {
                if (!Condition.TryParse(expression, out var condition, out string error))
                {
                    Add($"{where}: {error}");
                    return;
                }
                foreach (var term in condition.Terms)
                {
                    if (term.IsFlag) usedFlags.Add(term.Id);
                    else NeedEvidence(term.Id, $"{where} 조건식");
                }
            }

            void CheckRect(float[] rect, string where)
            {
                if (rect.Length != 4)
                {
                    Add($"{where}: rect는 숫자 네 개(왼쪽, 위, 너비, 높이)여야 한다.");
                    return;
                }
                if (rect[0] < 0 || rect[1] < 0 || rect[2] <= 0 || rect[3] <= 0 ||
                    rect[0] + rect[2] > 1.0001f || rect[1] + rect[3] > 1.0001f)
                    Add($"{where}: rect가 그림 밖으로 나가거나 크기가 0이다.");
            }

            static bool Overlap(float[] a, float[] b) =>
                a.Length == 4 && b.Length == 4 &&
                a[0] + Eps < b[0] + b[2] && b[0] + Eps < a[0] + a[2] &&
                a[1] + Eps < b[1] + b[3] && b[1] + Eps < a[1] + a[3];

            // Rects that only touch at an edge do not count as overlapping.
            const float Eps = 0.0001f;

            public void CheckChapter()
            {
                var c = d.chapter;
                if (c.id == "") Add("chapter.json: id가 없다.");
                if (c.title == "") Add("chapter.json: title이 없다.");
                if (c.intro != "") NeedDialogue(c.intro, "chapter.json intro");
                if (!locationIds.Contains(c.startLocation))
                    Add($"chapter.json: startLocation \"{c.startLocation}\"은 없는 장소다.");
                foreach (var t in c.triggers)
                {
                    CheckCondition(t.condition, $"트리거 {t.id}");
                    NeedDialogue(t.dialogue, $"트리거 {t.id}");
                    if (string.IsNullOrWhiteSpace(t.condition)) Add($"트리거 {t.id}: 조건식이 비어 있다.");
                }
                if (c.ending.title == "" || c.ending.body == "") Add("chapter.json: ending의 title과 body가 있어야 한다.");
                Unique("결말 카드", c.endings.Select(e => e.id));
                foreach (var e in c.endings)
                    if (e.id == "" || e.title == "" || e.body == "" || e.button == "")
                        Add($"chapter.json endings \"{e.id}\": id, title, body, button이 모두 있어야 한다.");
                foreach (string id in c.requires)
                    if (!d.carriedEvidence.Exists(e => e.id == id))
                        Add($"chapter.json requires: \"{id}\"는 앞 장의 증거가 아니다.");
                foreach (string id in c.mayHave)
                {
                    if (!d.carriedEvidence.Exists(e => e.id == id))
                        Add($"chapter.json mayHave: \"{id}\"는 앞 장의 증거가 아니다.");
                    if (c.requires.Contains(id))
                        Add($"chapter.json mayHave: \"{id}\"는 requires에도 있다. 한쪽에만 적는다.");
                }
                foreach (string flag in c.mayHaveFlags)
                    if (flag == "") Add("chapter.json mayHaveFlags: 빈 플래그가 있다.");
            }

            public void CheckLocations()
            {
                foreach (var loc in d.locations)
                {
                    if (loc.dark < 0f || loc.dark > 0.9f) Add($"장소 {loc.id}: dark는 0부터 0.9까지여야 한다. 그보다 어두우면 조사 지점이 보이지 않는다.");
                    string lw = $"장소 {loc.id}";
                    if (loc.name == "") Add($"{lw}: 이름이 없다.");
                    if (loc.background == "") Add($"{lw}: 배경 그림 이름이 없다.");
                    if (!FloorRules.IsValid(loc.floor)) Add($"{lw}: floor(층)가 없거나 형식이 틀리다. \"17\", \"B1\", \"out\"처럼 적는다.");
                    CheckCondition(loc.unlock, $"{lw} unlock");
                    if (!string.IsNullOrWhiteSpace(loc.unlock) && loc.lockedLabel == "")
                        Add($"{lw}: 잠금 조건이 있으면 lockedLabel(잠긴 이유)이 있어야 한다.");
                    if (loc.enterOnce != "") NeedDialogue(loc.enterOnce, $"{lw} enterOnce");
                    if (loc.hotspots.Count == 0) Add($"{lw}: 조사 지점이 없다.");
                    Unique($"{lw}의 조사 지점", loc.hotspots.Select(h => h.id));

                    for (int i = 0; i < loc.hotspots.Count; i++)
                    {
                        var h = loc.hotspots[i];
                        string hw = $"{lw} 조사 지점 {h.id}";
                        if (h.label == "") Add($"{hw}: 이름표가 없다.");
                        CheckRect(h.rect, hw);
                        if (h.figure != "")
                        {
                            CheckCondition(h.figureIf, $"{hw} figureIf");
                            // Figures are drawn from the waist up, so they have to stand on the bottom edge.
                            if (h.rect.Length == 4 && h.rect[1] + h.rect[3] < 0.999f)
                                Add($"{hw}: 인물 그림(figure)이 있으면 rect가 그림 아래 끝까지 닿아야 한다.");
                        }
                        else if (h.figureIf != "")
                            Add($"{hw}: figureIf는 figure가 있을 때만 쓴다.");
                        for (int k = 0; k < i; k++)
                            if (Overlap(h.rect, loc.hotspots[k].rect))
                                Add($"{hw}: 조사 지점 {loc.hotspots[k].id}와 영역이 겹친다.");

                        if (h.reactions.Count == 0) { Add($"{hw}: 반응이 없다."); continue; }
                        foreach (var r in h.reactions)
                        {
                            CheckCondition(r.condition, hw);
                            NeedDialogue(r.dialogue, hw);
                        }
                        // The last reaction has no condition, so pressing a hotspot always does something.
                        if (!string.IsNullOrWhiteSpace(h.reactions[h.reactions.Count - 1].condition))
                            Add($"{hw}: 마지막 반응은 조건이 없어야 한다. 그렇지 않으면 눌러도 아무 일이 없을 수 있다.");
                    }
                }
            }

            public void CheckDialogues()
            {
                foreach (var dlg in d.dialogues)
                {
                    string w = $"대화 {dlg.id}";
                    if (dlg.lines.Count == 0) Add($"{w}: 줄이 없다.");
                    foreach (var line in dlg.lines)
                    {
                        if (string.IsNullOrWhiteSpace(line.text)) Add($"{w}: 본문이 빈 줄이 있다.");
                        if (line.fx != "" && !LineFx.All.Contains(line.fx))
                            Add($"{w}: 알 수 없는 연출 \"{line.fx}\". 쓸 수 있는 연출: {string.Join(", ", LineFx.All)}");
                        if (line.pace != "" && line.pace != LineFx.SlowPace) Add($"{w}: 알 수 없는 속도 \"{line.pace}\". slow만 쓸 수 있다.");
                    }

                    CheckActions(dlg.then, w);
                    CheckChoices(dlg, w);
                }
            }

            // Answers at the end of a dialogue. There is always at least one to press, and nothing
            // in "then" may take the screen away before they are offered.
            void CheckChoices(DialogueDef dlg, string w)
            {
                if (dlg.choices.Count == 0) return;
                if (dlg.choices.Select(c => c.label).Distinct().Count() < 2)
                    Add($"{w}: 고르기에는 서로 다른 답이 두 개 이상 있어야 한다.");
                if (!dlg.choices.Any(c => string.IsNullOrWhiteSpace(c.condition)))
                    Add($"{w}: 고르기에는 조건이 없는 답이 하나는 있어야 한다. 그렇지 않으면 고를 것이 없을 수 있다.");
                foreach (var c in dlg.choices)
                {
                    if (c.label == "") Add($"{w}: 글이 없는 답이 있다.");
                    CheckCondition(c.condition, $"{w} 고르기 \"{c.label}\"");
                    NeedDialogue(c.dialogue, $"{w} 고르기 \"{c.label}\"");
                }
                foreach (var a in dlg.then)
                    if (a.type == ActionDef.GoTo || a.type == ActionDef.StartPuzzle ||
                        a.type == ActionDef.StartConfront || a.type == ActionDef.EndChapter)
                        Add($"{w}: 고르기가 있는 대화의 then에는 {a.type}을 쓸 수 없다. 고르기가 나오지 않는다.");
            }

            void CheckActions(List<ActionDef> actions, string w)
            {
                foreach (var a in actions)
                {
                    switch (a.type)
                    {
                        case ActionDef.GiveEvidence: NeedEvidence(a.id, $"{w} giveEvidence"); break;
                        case ActionDef.SetFlag:
                            if (a.id == "") Add($"{w} setFlag: 플래그 id가 없다.");
                            break;
                        case ActionDef.StartPuzzle:
                            if (!puzzleIds.Contains(a.id)) Add($"{w} startPuzzle: 없는 퍼즐 id \"{a.id}\".");
                            break;
                        case ActionDef.StartConfront:
                            if (!confrontIds.Contains(a.id)) Add($"{w} startConfront: 없는 추궁 id \"{a.id}\".");
                            break;
                        case ActionDef.StartChat:
                            if (!chatIds.Contains(a.id)) Add($"{w} startChat: 없는 채팅 id \"{a.id}\".");
                            break;
                        case ActionDef.GoTo:
                            if (!locationIds.Contains(a.id)) Add($"{w} goTo: 없는 장소 id \"{a.id}\".");
                            break;
                        case ActionDef.PlayDialogue: NeedDialogue(a.id, $"{w} playDialogue"); break;
                        case ActionDef.EndChapter: break;
                        case ActionDef.AskQuestion:
                            if (d.FindQuestion(a.id) == null) Add($"{w} askQuestion: 없는 물음 id \"{a.id}\".");
                            break;
                        case ActionDef.ShowEnding:
                            if (!d.chapter.endings.Exists(e => e.id == a.id)) Add($"{w} showEnding: 없는 결말 id \"{a.id}\".");
                            break;
                        default:
                            Add($"{w}: 알 수 없는 동작 \"{a.type}\". 쓸 수 있는 동작: {string.Join(", ", ActionTypes)}");
                            break;
                    }
                }
            }

            public void CheckChats()
            {
                foreach (var chat in d.chats)
                {
                    string w = $"채팅 {chat.id}";
                    if (chat.steps.Count == 0) Add($"{w}: 메시지가 없다.");
                    foreach (var step in chat.steps)
                    {
                        if (!step.IsChoice)
                        {
                            if (string.IsNullOrWhiteSpace(step.text)) Add($"{w}: 내용이 빈 메시지가 있다.");
                            continue;
                        }
                        if (step.options.Count < 2) Add($"{w}: 고르기에는 답이 두 개 이상 있어야 한다.");
                        foreach (var option in step.options)
                        {
                            if (option.label == "") Add($"{w}: 내용이 없는 답이 있다.");
                            foreach (var reply in option.reply)
                            {
                                if (reply.IsChoice) Add($"{w}: 답에 딸린 메시지 안에는 고르기를 넣을 수 없다.");
                                else if (string.IsNullOrWhiteSpace(reply.text)) Add($"{w}: 내용이 빈 메시지가 있다.");
                            }
                        }
                    }
                    CheckActions(chat.then, w);
                }
            }

            public void CheckPuzzles()
            {
                Unique("퍼즐 번호", d.puzzles.Select(p => p.number.ToString()));
                foreach (var p in d.puzzles)
                {
                    string w = $"퍼즐 {p.id}";
                    if (p.number <= 0) Add($"{w}: 번호가 없다.");
                    if (p.title == "") Add($"{w}: 제목이 없다.");
                    if (p.question == "") Add($"{w}: 문제 문장이 없다.");
                    if (p.hints.Count == 0 || p.hints.Any(string.IsNullOrWhiteSpace)) Add($"{w}: 힌트가 최소 한 개 있어야 한다.");
                    NeedDialogue(p.solved, $"{w} solved");

                    if (!PuzzleTypes.Contains(p.type))
                    {
                        Add($"{w}: 알 수 없는 퍼즐 종류 \"{p.type}\".");
                        continue;
                    }

                    if (p.type == PuzzleDef.OrderCards)
                    {
                        if (p.cards.Count < 3) Add($"{w}: 카드가 세 장 이상 있어야 한다.");
                        if (p.cards.Any(c => c.title == "")) Add($"{w}: 내용이 없는 카드가 있다.");
                        if (p.wrong == "") Add($"{w}: 틀렸을 때 보여줄 문구가 없다.");
                        bool permutation = p.start.Count == p.cards.Count &&
                                           p.start.OrderBy(i => i).SequenceEqual(Enumerable.Range(0, p.cards.Count));
                        if (!permutation) Add($"{w}: start에는 0부터 {p.cards.Count - 1}까지가 한 번씩 있어야 한다.");
                        else if (PuzzleRules.IsInOrder(p.start)) Add($"{w}: start가 이미 정답 순서다.");
                        continue;
                    }

                    if (p.type == PuzzleDef.MatchPairs)
                    {
                        if (p.pairs.Count < 3) Add($"{w}: 짝이 세 개 이상 있어야 한다.");
                        if (p.pairs.Any(x => x.left == "" || x.right == "")) Add($"{w}: 한쪽이 빈 짝이 있다.");
                        if (p.wrong == "") Add($"{w}: 틀렸을 때 보여줄 문구가 없다.");
                        bool permutation = p.rightOrder.Count == p.pairs.Count &&
                                           p.rightOrder.OrderBy(i => i).SequenceEqual(Enumerable.Range(0, p.pairs.Count));
                        if (!permutation) Add($"{w}: rightOrder에는 0부터 {p.pairs.Count - 1}까지가 한 번씩 있어야 한다.");
                        else if (PuzzleRules.IsInOrder(p.rightOrder)) Add($"{w}: rightOrder가 왼쪽과 같은 순서다. 섞어서 놓는다.");
                        continue;
                    }

                    if (p.type == PuzzleDef.FillBlanks)
                    {
                        if (p.lines.Count == 0) Add($"{w}: 글이 없다.");
                        if (p.blanks.Count < 2) Add($"{w}: 빈칸이 두 개 이상 있어야 한다.");
                        if (p.wrong == "") Add($"{w}: 틀렸을 때 보여줄 문구가 없다.");
                        if (p.words.Any(string.IsNullOrWhiteSpace)) Add($"{w}: 글자가 없는 낱말 카드가 있다.");
                        if (p.words.Distinct().Count() != p.words.Count) Add($"{w}: 같은 낱말 카드가 두 번 있다.");
                        if (p.words.Count <= p.blanks.Distinct().Count()) Add($"{w}: 정답이 아닌 낱말 카드가 하나 이상 있어야 한다.");
                        foreach (string word in p.blanks.Distinct())
                            if (!p.words.Contains(word)) Add($"{w}: 정답 \"{word}\"가 낱말 카드에 없다.");
                        var marks = p.lines.SelectMany(PuzzleRules.SplitLine).Where(x => x.blank >= 0).Select(x => x.blank).ToList();
                        if (!marks.OrderBy(i => i).SequenceEqual(Enumerable.Range(0, p.blanks.Count)))
                            Add($"{w}: 글 속의 빈칸 번호는 {{0}}부터 {{{p.blanks.Count - 1}}}까지 한 번씩 있어야 한다.");
                        // A sentence is shown on one row and is never wrapped.
                        foreach (string line in p.lines)
                            if (PuzzleRules.SplitLine(line).Where(x => x.blank < 0).Sum(x => x.text.Length) > MaxFillLine)
                                Add($"{w}: 한 줄이 너무 길다(빈칸을 빼고 {MaxFillLine}자까지): \"{line}\"");
                        continue;
                    }

                    if (p.type == PuzzleDef.EnterNumber)
                    {
                        if (p.wrong == "") Add($"{w}: 틀렸을 때 보여줄 문구가 없다.");
                        if (p.digits < 1 || p.digits > 6) Add($"{w}: digits는 1부터 6까지여야 한다.");
                        else if (p.answer < 0 || p.answer.ToString().Length > p.digits)
                            Add($"{w}: 정답 {p.answer}이 {p.digits}자리에 들어가지 않는다.");
                        continue;
                    }

                    if (p.type == PuzzleDef.FindDifferences)
                    {
                        if (p.wrong == "") Add($"{w}: 틀렸을 때 보여줄 문구가 없다.");
                        if (p.image == "") Add($"{w}: 누를 그림(image)이 없다.");
                        if (p.reference.Count != 1 || p.reference[0].image == "") Add($"{w}: 견줄 그림(reference)이 정확히 한 장 있어야 한다.");
                        if (p.spots.Count < 3) Add($"{w}: 다른 곳이 세 군데 이상 있어야 한다.");
                        var all = new List<float[]>();
                        foreach (var spot in p.spots)
                        {
                            if (spot.rects.Count == 0) Add($"{w}: 자리가 없는 다른 곳이 있다.");
                            foreach (var rect in spot.rects)
                            {
                                CheckRect(rect, w);
                                // A press has to mean one difference, never two.
                                if (rect.Length == 4 && all.Any(other => Overlap(rect, other))) Add($"{w}: 다른 곳의 자리가 서로 겹친다.");
                                if (rect.Length == 4) all.Add(rect);
                            }
                        }
                        continue;
                    }

                    if (p.type == PuzzleDef.PickPart)
                    {
                        if (p.papers.Count == 0) Add($"{w}: 누를 종이가 없다.");
                        int right = p.papers.Sum(sheet => sheet.parts.Count(part => part.correct));
                        if (right != 1) Add($"{w}: 정답인 부분이 정확히 하나여야 한다. 지금은 {right}개다.");
                        foreach (var sheet in p.papers)
                        {
                            if (sheet.label == "") Add($"{w}: 이름이 없는 종이가 있다.");
                            if (sheet.parts.Count == 0) Add($"{w} 종이 \"{sheet.label}\": 누를 부분이 없다.");
                            for (int i = 0; i < sheet.parts.Count; i++)
                            {
                                var part = sheet.parts[i];
                                CheckRect(part.rect, $"{w} 종이 \"{sheet.label}\"");
                                if (!part.correct && part.wrong == "" && p.wrong == "")
                                    Add($"{w} 종이 \"{sheet.label}\": 틀렸을 때 보여줄 문구가 없다.");
                                for (int j = 0; j < i; j++)
                                    if (part.rect.Length == 4 && sheet.parts[j].rect.Length == 4 && Overlap(part.rect, sheet.parts[j].rect))
                                        Add($"{w} 종이 \"{sheet.label}\": 부분이 서로 겹친다.");
                            }
                        }
                        continue;
                    }

                    if (p.type == PuzzleDef.PickOne)
                    {
                        if (p.options.Count < 2) Add($"{w}: 보기가 두 개 이상 있어야 한다.");
                        int correct = p.options.Count(o => o.correct);
                        if (correct != 1) Add($"{w}: 정답인 보기가 정확히 하나여야 한다. 지금은 {correct}개다.");
                        foreach (var o in p.options)
                        {
                            if (o.label == "") Add($"{w}: 이름이 없는 보기가 있다.");
                            if (!o.correct && o.wrong == "" && p.wrong == "")
                                Add($"{w} 보기 \"{o.label}\": 틀렸을 때 보여줄 문구가 없다.");
                        }
                    }
                    else
                    {
                        if (p.image == "") Add($"{w}: 영역을 올릴 그림(image)이 없다.");
                        if (p.regions.Count < 2) Add($"{w}: 누를 수 있는 영역이 두 개 이상 있어야 한다.");
                        int correct = p.regions.Count(r => r.correct);
                        if (correct != 1) Add($"{w}: 정답인 영역이 정확히 하나여야 한다. 지금은 {correct}개다.");
                        for (int i = 0; i < p.regions.Count; i++)
                        {
                            var r = p.regions[i];
                            CheckRect(r.rect, $"{w} 영역 \"{r.label}\"");
                            if (r.label == "") Add($"{w}: 이름이 없는 영역이 있다.");
                            if (!r.correct && r.wrong == "" && p.wrong == "")
                                Add($"{w} 영역 \"{r.label}\": 틀렸을 때 보여줄 문구가 없다.");
                            for (int k = 0; k < i; k++)
                                if (Overlap(r.rect, p.regions[k].rect))
                                    Add($"{w}: 영역 \"{r.label}\"와 \"{p.regions[k].label}\"가 겹친다.");
                        }
                    }

                    if (p.table != null)
                        foreach (var row in p.table.rows)
                            if (row.Count != p.table.columns.Count)
                                Add($"{w}: 표의 줄마다 칸 수가 제목 줄과 같아야 한다.");
                }
            }

            public void CheckConfronts()
            {
                foreach (var c in d.confronts)
                {
                    string w = $"추궁 {c.id}";
                    if (c.target == "") Add($"{w}: 상대 이름(target)이 없다.");
                    if (c.stages.Count == 0) Add($"{w}: 단계가 없다.");
                    for (int i = 0; i < c.stages.Count; i++)
                    {
                        var s = c.stages[i];
                        string sw = $"{w} {i + 1}단계";
                        NeedDialogue(s.wrongEvidence, $"{sw} wrongEvidence");
                        NeedDialogue(s.win, $"{sw} win");
                        if (s.statements.Count == 0) Add($"{sw}: 문장이 없다.");
                        if (s.statements.Count(st => st.contradiction != "") != 1)
                            Add($"{sw}: 모순이 있는 문장이 정확히 하나여야 한다.");
                        foreach (var st in s.statements)
                        {
                            if (st.text == "") Add($"{sw}: 본문이 빈 문장이 있다.");
                            NeedDialogue(st.press, $"{sw} press");
                            if (st.contradiction != "") NeedEvidence(st.contradiction, $"{sw} contradiction");
                            foreach (string other in st.also) NeedEvidence(other, $"{sw} also");
                            if (st.contradiction == "" && st.also.Count > 0) Add($"{sw}: 모순이 없는 문장에 also가 있다.");
                        }
                    }
                }
            }

            public void CheckFlags()
            {
                var known = new HashSet<string>();
                foreach (var dlg in d.dialogues)
                    foreach (var a in dlg.then)
                        if (a.type == ActionDef.SetFlag) known.Add(a.id);
                foreach (var chat in d.chats)
                {
                    foreach (var a in chat.then)
                        if (a.type == ActionDef.SetFlag) known.Add(a.id);
                    foreach (var step in chat.steps)
                        foreach (var option in step.options)
                            if (option.flag != "") known.Add(option.flag);
                }
                foreach (var loc in d.locations) known.Add(GameState.EnteredFlag(loc.id));
                foreach (var t in d.chapter.triggers) known.Add(GameState.FiredFlag(t.id));
                foreach (string flag in d.chapter.mayHaveFlags) known.Add(flag);
                foreach (var q in d.AllQuestions)
                {
                    known.Add(QuestionRules.AskedFlag(q.id));
                    known.Add(QuestionRules.AnsweredFlag(q.id));
                }
                foreach (var q in d.questions)
                    foreach (var scene in QuestionScenes(q))
                        foreach (var a in scene.then)
                            if (a.type == ActionDef.SetFlag) known.Add(a.id);
                foreach (string flag in usedFlags)
                    if (!known.Contains(flag)) Add($"조건식에 쓰인 플래그 \"{flag}\"를 설정하는 곳이 없다.");
            }

            // ---- reachability ----

            public void CheckReachability()
            {
                var all = Simulate(false, null, true);
                foreach (var loc in d.locations)
                    if (!all.locations.Contains(loc.id)) Add($"장소 {loc.id}: 갈 수 없는 장소다. 잠금 조건을 채울 방법이 없다.");
                foreach (var e in d.evidence)
                    if (!all.evidence.Contains(e.id)) Add($"증거 {e.id}: 얻을 방법이 없다.");
                foreach (var p in d.puzzles)
                    if (!all.puzzles.Contains(p.id)) Add($"퍼즐 {p.id}: 시작할 방법이 없다.");
                foreach (var c in d.confronts)
                    if (!all.confronts.Contains(c.id)) Add($"추궁 {c.id}: 시작할 방법이 없다.");
                foreach (var chat in d.chats)
                    if (!all.chats.Contains(chat.id)) Add($"채팅 {chat.id}: 시작할 방법이 없다.");
                foreach (var dlg in d.dialogues)
                    if (!all.dialogues.Contains(dlg.id)) Add($"대화 {dlg.id}: 어디에서도 재생되지 않는다.");
                foreach (var q in d.questions)
                    if (!all.flags.Contains(QuestionRules.AskedFlag(q.id))) Add($"questions.json {q.id}: 띄우는 곳이 없다.");
                var must = Simulate(true, null, false);
                foreach (var q in d.questions)
                    if (q.core && all.flags.Contains(QuestionRules.AskedFlag(q.id)) && !must.flags.Contains(QuestionRules.AnsweredFlag(q.id)))
                        Add($"questions.json {q.id}: 핵심 물음인데 선택 사항을 건너뛰면 답할 수 없다.");
                // A core question left open would be carried on, and its scene may do things that only
                // work in this chapter. So the chapter has to wait for its answer.
                foreach (var q in d.questions)
                {
                    if (!q.core || !all.ended) continue;
                    bannedQuestion = q.id;
                    bool endsWithout = Simulate(false, null, true).ended;
                    bannedQuestion = null;
                    if (endsWithout) Add($"questions.json {q.id}: 핵심 물음인데 답하지 않아도 장을 끝낼 수 있다.");
                }
                if (!all.ended) Add("이 장을 끝낼 방법이 없다. endChapter에 닿는 길이 없다.");
                else if (!Simulate(false, null, false).ended)
                    Add("앞 장에서 얻었을 수도 있는 것(mayHave, mayHaveFlags) 없이는 이 장을 끝낼 수 없다.");
                else if (!Simulate(true, null, false).ended)
                    Add("선택 사항(추궁, 덤 물음)을 하지 않으면 이 장을 끝낼 수 없다.");
            }

            public sealed class Reached
            {
                public readonly HashSet<string> evidence = new HashSet<string>();
                public readonly HashSet<string> flags = new HashSet<string>();
                public readonly HashSet<string> locations = new HashSet<string>();
                public readonly HashSet<string> dialogues = new HashSet<string>();
                public readonly HashSet<string> puzzles = new HashSet<string>();
                public readonly HashSet<string> confronts = new HashSet<string>();
                public readonly HashSet<string> chats = new HashSet<string>();
                public bool ended;

                public int Size => evidence.Count + flags.Count + locations.Count + dialogues.Count +
                                   puzzles.Count + confronts.Count + chats.Count + (ended ? 1 : 0);
            }

            // Collects everything a player could ever reach. A negated term (!has:, !flag:) counts as
            // possible, because there is some earlier moment when the player does not have it yet.
            // banned: a piece of evidence to pretend can never be had, to see whether the chapter needs it.
            // withMaybe: also count what the player may or may not bring from earlier chapters.
            // skipOptional: leave out what a player may skip: optional confrontations and side questions.
            public Reached Simulate(bool skipOptional, string banned = null, bool withMaybe = false)
            {
                bannedEvidence = banned;
                var r = new Reached();
                // What the chapter is promised from earlier chapters is in hand from the start.
                foreach (string id in d.chapter.requires) r.evidence.Add(id);
                if (withMaybe)
                {
                    foreach (string id in d.chapter.mayHave) r.evidence.Add(id);
                    foreach (string flag in d.chapter.mayHaveFlags) r.flags.Add(flag);
                    // A question of an earlier chapter may or may not have been answered there.
                    foreach (var q in d.carriedQuestions)
                    {
                        r.flags.Add(QuestionRules.AskedFlag(q.id));
                        r.flags.Add(QuestionRules.AnsweredFlag(q.id));
                    }
                }
                Play(r, d.chapter.intro, skipOptional);
                r.locations.Add(d.chapter.startLocation);

                int before;
                do
                {
                    before = r.Size;
                    foreach (var loc in d.locations)
                    {
                        if (!r.locations.Contains(loc.id) && Possible(r, loc.unlock)) r.locations.Add(loc.id);
                        if (!r.locations.Contains(loc.id)) continue;
                        r.flags.Add(GameState.EnteredFlag(loc.id));
                        Play(r, loc.enterOnce, skipOptional);
                        foreach (var h in loc.hotspots)
                            foreach (var reaction in h.reactions)
                                if (Possible(r, reaction.condition)) Play(r, reaction.dialogue, skipOptional);
                    }
                    foreach (var t in d.chapter.triggers)
                    {
                        if (!Possible(r, t.condition)) continue;
                        r.flags.Add(GameState.FiredFlag(t.id));
                        Play(r, t.dialogue, skipOptional);
                    }
                    // An answer may open later than the dialogue that offers it was first heard.
                    foreach (var dlg in d.dialogues)
                    {
                        if (dlg.choices.Count == 0 || !r.dialogues.Contains(dlg.id)) continue;
                        foreach (var choice in dlg.choices)
                            if (Possible(r, choice.condition)) Play(r, choice.dialogue, skipOptional);
                    }
                    foreach (var q in d.questions)
                    {
                        if (!r.flags.Contains(QuestionRules.AskedFlag(q.id)) || (skipOptional && !q.core)) continue;
                        // Trying a wrong piece of evidence can set something off too.
                        foreach (var reaction in q.reactions)
                            if (r.evidence.Contains(reaction.evidence)) Act(r, reaction.scene.then, skipOptional);
                        if (q.id == bannedQuestion || !q.answer.All(r.evidence.Contains)) continue;
                        r.flags.Add(QuestionRules.AnsweredFlag(q.id));
                        Act(r, q.scene.then, skipOptional);
                    }
                    foreach (var c in d.confronts)
                    {
                        if (!r.confronts.Contains(c.id)) continue;
                        foreach (var stage in c.stages)
                        {
                            foreach (var st in stage.statements) Play(r, st.press, skipOptional);
                            Play(r, stage.wrongEvidence, skipOptional);
                            // Later stages open only after this one is won.
                            if (!stage.statements.Any(st => r.evidence.Any(st.Contradicts)))
                                break;
                            Play(r, stage.win, skipOptional);
                        }
                    }
                } while (r.Size != before);
                return r;
            }

            static bool Possible(Reached r, string expression)
            {
                foreach (var term in Condition.Parse(expression).Terms)
                {
                    if (term.Negated) continue;
                    if (!(term.IsFlag ? r.flags : r.evidence).Contains(term.Id)) return false;
                }
                return true;
            }

            void Play(Reached r, string dialogueId, bool skipOptional)
            {
                if (string.IsNullOrEmpty(dialogueId) || !r.dialogues.Add(dialogueId)) return;
                var dlg = d.FindDialogue(dialogueId);
                if (dlg == null) return;
                Act(r, dlg.then, skipOptional);
            }

            void Act(Reached r, List<ActionDef> actions, bool skipOptional)
            {
                foreach (var a in actions)
                {
                    switch (a.type)
                    {
                        case ActionDef.GiveEvidence:
                            if (a.id != bannedEvidence) r.evidence.Add(a.id);
                            break;
                        case ActionDef.SetFlag: r.flags.Add(a.id); break;
                        case ActionDef.GoTo: r.locations.Add(a.id); break;
                        case ActionDef.PlayDialogue: Play(r, a.id, skipOptional); break;
                        case ActionDef.EndChapter: r.ended = true; break;
                        case ActionDef.AskQuestion: r.flags.Add(QuestionRules.AskedFlag(a.id)); break;
                        // An ending card comes back to the game, so what follows it still happens.
                        case ActionDef.ShowEnding: break;
                        case ActionDef.StartChat:
                            var chat = d.FindChat(a.id);
                            if (chat == null || !r.chats.Add(a.id)) break;
                            foreach (var step in chat.steps)
                                foreach (var option in step.options)
                                    if (option.flag != "") r.flags.Add(option.flag);
                            Act(r, chat.then, skipOptional);
                            break;
                        case ActionDef.StartPuzzle:
                            r.puzzles.Add(a.id);
                            Play(r, d.FindPuzzle(a.id)?.solved, skipOptional);
                            break;
                        case ActionDef.StartConfront:
                            var confront = d.FindConfront(a.id);
                            if (confront != null && !(skipOptional && confront.optional))
                                r.confronts.Add(a.id);
                            break;
                    }
                }
            }
        }
    }
}
