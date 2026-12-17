using System;
using System.Collections.Generic;
using System.IO;

namespace Game.Core
{
    /// <summary>Raw JSON text of one chapter folder.</summary>
    public sealed class ChapterFiles
    {
        public string chapter;
        public string evidence;
        public string locations;
        public string dialogues;
        public string puzzles;
        public string confronts;
        public string chats;
        public string questions;
    }

    public sealed class DataException : Exception
    {
        public DataException(string message) : base(message) { }
    }

    /// <summary>All data of one chapter, as loaded. Use ChapterValidator to check it.</summary>
    public sealed class ChapterData
    {
        public ChapterDef chapter = new ChapterDef();
        public List<EvidenceDef> evidence = new List<EvidenceDef>();
        public List<LocationDef> locations = new List<LocationDef>();
        public List<DialogueDef> dialogues = new List<DialogueDef>();
        public List<PuzzleDef> puzzles = new List<PuzzleDef>();
        public List<ConfrontDef> confronts = new List<ConfrontDef>();
        public List<ChatDef> chats = new List<ChatDef>();
        /// <summary>
        /// Evidence of the chapters before this one. The notebook is carried from chapter to chapter,
        /// so it can hold these too. Filled by ContentCatalog; empty when a folder is loaded on its own.
        /// </summary>
        public List<EvidenceDef> carriedEvidence = new List<EvidenceDef>();
        /// <summary>The questions this chapter leaves in the notebook.</summary>
        public List<QuestionDef> questions = new List<QuestionDef>();
        /// <summary>The questions of the chapters before this one, oldest first. Filled by ContentCatalog.</summary>
        public List<QuestionDef> carriedQuestions = new List<QuestionDef>();
        public IEnumerable<QuestionDef> AllQuestions
        {
            get
            {
                foreach (var q in carriedQuestions) yield return q;
                foreach (var q in questions) yield return q;
            }
        }

        /// <summary>A question of this chapter or an earlier one.</summary>
        public QuestionDef FindQuestion(string id) =>
            questions.Find(q => q.id == id) ?? carriedQuestions.Find(q => q.id == id);

        /// <summary>Evidence of this chapter or an earlier one.</summary>
        public EvidenceDef FindEvidence(string id) =>
            evidence.Find(e => e.id == id) ?? carriedEvidence.Find(e => e.id == id);

        /// <summary>How much evidence the notebook can hold by the end of this chapter.</summary>
        public int EvidenceTotal => evidence.Count + carriedEvidence.Count;
        public LocationDef FindLocation(string id) => locations.Find(l => l.id == id);
        public DialogueDef FindDialogue(string id) => dialogues.Find(d => d.id == id);
        public PuzzleDef FindPuzzle(string id) => puzzles.Find(p => p.id == id);
        public ConfrontDef FindConfront(string id) => confronts.Find(c => c.id == id);
        public ChatDef FindChat(string id) => chats.Find(c => c.id == id);
    }

    public static class ChapterLoader
    {
        /// <summary>Reads the six JSON files of a chapter folder. puzzles and confronts may be absent.</summary>
        public static ChapterFiles ReadFolder(string folder)
        {
            return new ChapterFiles
            {
                chapter = Read(folder, "chapter.json", true),
                evidence = Read(folder, "evidence.json", true),
                locations = Read(folder, "locations.json", true),
                dialogues = Read(folder, "dialogues.json", true),
                puzzles = Read(folder, "puzzles.json", false),
                confronts = Read(folder, "confronts.json", false),
                chats = ReadObject(folder, "chats.json"),
                questions = Read(folder, "questions.json", false),
            };
        }

        public static ChapterData LoadFolder(string folder) => Parse(ReadFolder(folder));

        // An optional file whose root is { } rather than [ ].
        static string ReadObject(string folder, string name)
        {
            string path = Path.Combine(folder, name);
            return File.Exists(path) ? File.ReadAllText(path) : "{}";
        }

        static string Read(string folder, string name, bool required)
        {
            string path = Path.Combine(folder, name);
            if (File.Exists(path)) return File.ReadAllText(path);
            if (required) throw new DataException($"{name} 파일이 없다: {folder}");
            return "[]";
        }

        /// <summary>Only chapter.json: enough to know a chapter's number and what follows it.</summary>
        public static ChapterDef ParseChapterFile(string text) => ParseChapter(Root(text, "chapter.json"));

        /// <summary>Only evidence.json.</summary>
        public static List<EvidenceDef> ParseEvidenceFile(string text)
        {
            var list = new List<EvidenceDef>();
            foreach (object n in Arr(Root(text, "evidence.json"), "evidence.json"))
                list.Add(ParseEvidence(Obj(n, "evidence.json")));
            return list;
        }

        public static ChapterData Parse(ChapterFiles files)
        {
            var data = new ChapterData();
            data.chapter = ParseChapter(Root(files.chapter, "chapter.json"));
            foreach (object n in Arr(Root(files.evidence, "evidence.json"), "evidence.json"))
                data.evidence.Add(ParseEvidence(Obj(n, "evidence.json")));
            foreach (object n in Arr(Root(files.locations, "locations.json"), "locations.json"))
                data.locations.Add(ParseLocation(Obj(n, "locations.json")));
            foreach (var pair in Obj(Root(files.dialogues, "dialogues.json"), "dialogues.json"))
                data.dialogues.Add(ParseDialogue(pair.Key, Obj(pair.Value, $"dialogues.json {pair.Key}")));
            foreach (object n in Arr(Root(files.puzzles ?? "[]", "puzzles.json"), "puzzles.json"))
                data.puzzles.Add(ParsePuzzle(Obj(n, "puzzles.json")));
            foreach (object n in Arr(Root(files.confronts ?? "[]", "confronts.json"), "confronts.json"))
                data.confronts.Add(ParseConfront(Obj(n, "confronts.json")));
            foreach (var pair in Obj(Root(files.chats ?? "{}", "chats.json"), "chats.json"))
                data.chats.Add(ParseChat(pair.Key, Obj(pair.Value, $"chats.json {pair.Key}")));
            data.questions = ParseQuestionsFile(files.questions ?? "[]");
            return data;
        }

        /// <summary>Reads a questions.json on its own. Used to carry the questions of earlier chapters.</summary>
        public static List<QuestionDef> ParseQuestionsFile(string text)
        {
            const string file = "questions.json";
            var list = new List<QuestionDef>();
            foreach (object n in Arr(Root(text, file), file))
            {
                var o = Obj(n, file);
                string id = Str(o, "id", file);
                string w = file + " " + id;
                var def = new QuestionDef
                {
                    id = id, text = Str(o, "text", w), core = Bool(o, "core", w),
                    note = Str(o, "note", w), wrong = Str(o, "wrong", w),
                    scene = ParseDialogue("q_" + id, o),
                };
                foreach (object a in Arr(Get(o, "answer"), w + " answer")) def.answer.Add(AsString(a, w + " answer"));
                foreach (object h in Arr(Get(o, "hints"), w + " hints")) def.hints.Add(AsString(h, w + " hints"));
                foreach (object rn in Arr(Get(o, "reactions"), w + " reactions"))
                {
                    var r = Obj(rn, w + " reactions");
                    string evidence = Str(r, "evidence", w);
                    def.reactions.Add(new QuestionReactionDef
                    {
                        evidence = evidence, text = Str(r, "text", w),
                        scene = ParseDialogue("q_" + id + "_" + evidence, r),
                    });
                }
                list.Add(def);
            }
            return list;
        }

        static object Root(string text, string file)
        {
            try { return Json.Parse(text); }
            catch (JsonException e) { throw new DataException($"{file}: {e.Message}"); }
        }

        static ChapterDef ParseChapter(object node)
        {
            const string w = "chapter.json";
            var o = Obj(node, w);
            var def = new ChapterDef
            {
                id = Str(o, "id", w),
                number = Int(o, "number", w),
                title = Str(o, "title", w),
                intro = Str(o, "intro", w),
                startLocation = Str(o, "startLocation", w),
                next = Str(o, "next", w),
                music = Str(o, "music", w),
            };
            foreach (object n in Arr(Get(o, "requires"), w + " requires")) def.requires.Add(AsString(n, w + " requires"));
            foreach (object n in Arr(Get(o, "mayHave"), w + " mayHave")) def.mayHave.Add(AsString(n, w + " mayHave"));
            foreach (object n in Arr(Get(o, "mayHaveFlags"), w + " mayHaveFlags")) def.mayHaveFlags.Add(AsString(n, w + " mayHaveFlags"));
            foreach (object n in Arr(Get(o, "triggers"), w + " triggers"))
            {
                var t = Obj(n, w + " triggers");
                def.triggers.Add(new TriggerDef
                {
                    id = Str(t, "id", w),
                    condition = Str(t, "if", w),
                    dialogue = Str(t, "dialogue", w),
                });
            }
            if (Get(o, "ending") != null)
            {
                var e = Obj(Get(o, "ending"), w + " ending");
                def.ending = new EndingDef { title = Str(e, "title", w), body = Str(e, "body", w), music = Str(e, "music", w), preview = Str(e, "preview", w) };
            }
            foreach (object n in Arr(Get(o, "endings"), w + " endings"))
            {
                var e = Obj(n, w + " endings");
                def.endings.Add(new EndingCardDef
                {
                    id = Str(e, "id", w), title = Str(e, "title", w),
                    body = Str(e, "body", w), button = Str(e, "button", w),
                    music = Str(e, "music", w),
                });
            }
            return def;
        }

        static EvidenceDef ParseEvidence(Dictionary<string, object> o)
        {
            const string w = "evidence.json";
            return new EvidenceDef
            {
                id = Str(o, "id", w),
                name = Str(o, "name", w),
                desc = Str(o, "desc", w),
                image = Str(o, "image", w),
            };
        }

        static LocationDef ParseLocation(Dictionary<string, object> o)
        {
            string w = "locations.json " + Str(o, "id", "locations.json");
            var def = new LocationDef
            {
                id = Str(o, "id", w),
                name = Str(o, "name", w),
                floor = Str(o, "floor", w),
                background = Str(o, "background", w),
                unlock = Str(o, "unlock", w),
                lockedLabel = Str(o, "lockedLabel", w),
                enterOnce = Str(o, "enterOnce", w),
                music = Str(o, "music", w),
                dark = Get(o, "dark") is double shade ? (float)shade : 0f,
                ambience = Str(o, "ambience", w),
            };
            foreach (object n in Arr(Get(o, "hotspots"), w + " hotspots"))
            {
                var h = Obj(n, w + " hotspots");
                var hotspot = new HotspotDef
                {
                    id = Str(h, "id", w),
                    label = Str(h, "label", w),
                    rect = Floats(h, "rect", w),
                    figure = Str(h, "figure", w),
                    figureIf = Str(h, "figureIf", w),
                };
                foreach (object rn in Arr(Get(h, "reactions"), w + " reactions"))
                {
                    var r = Obj(rn, w + " reactions");
                    hotspot.reactions.Add(new ReactionDef
                    {
                        condition = Str(r, "if", w),
                        dialogue = Str(r, "dialogue", w),
                    });
                }
                def.hotspots.Add(hotspot);
            }
            return def;
        }

        static DialogueDef ParseDialogue(string id, Dictionary<string, object> o)
        {
            string w = "dialogues.json " + id;
            var def = new DialogueDef { id = id, music = Str(o, "music", w) };
            foreach (object n in Arr(Get(o, "lines"), w + " lines"))
            {
                var l = Obj(n, w + " lines");
                def.lines.Add(new LineDef
                {
                    who = Str(l, "who", w),
                    text = Str(l, "text", w),
                    background = StrOrNull(l, "background", w),
                    portrait = StrOrNull(l, "portrait", w),
                    face = StrOrNull(l, "face", w),
                    sfx = StrOrNull(l, "sfx", w),
                    music = StrOrNull(l, "music", w),
                    ambience = StrOrNull(l, "ambience", w),
                    fx = Str(l, "fx", w),
                    pace = Str(l, "pace", w),
                });
            }
            def.then.AddRange(ParseActions(o, w));
            foreach (object n in Arr(Get(o, "choices"), w + " choices"))
            {
                var c = Obj(n, w + " choices");
                def.choices.Add(new ChoiceDef
                {
                    label = Str(c, "label", w),
                    condition = Str(c, "if", w),
                    dialogue = Str(c, "dialogue", w),
                });
            }
            return def;
        }

        static List<ActionDef> ParseActions(Dictionary<string, object> o, string w)
        {
            var list = new List<ActionDef>();
            foreach (object n in Arr(Get(o, "then"), w + " then"))
            {
                var a = Obj(n, w + " then");
                list.Add(new ActionDef { type = Str(a, "do", w), id = Str(a, "id", w) });
            }
            return list;
        }

        static ChatDef ParseChat(string id, Dictionary<string, object> o)
        {
            string w = "chats.json " + id;
            var def = new ChatDef { id = id, title = Str(o, "title", w) };
            foreach (object n in Arr(Get(o, "steps"), w + " steps"))
                def.steps.Add(ParseChatStep(Obj(n, w + " steps"), w));
            def.then.AddRange(ParseActions(o, w));
            return def;
        }

        static ChatStep ParseChatStep(Dictionary<string, object> o, string w)
        {
            var step = new ChatStep { from = Str(o, "from", w), text = Str(o, "text", w) };
            foreach (object n in Arr(Get(o, "choose"), w + " choose"))
            {
                var c = Obj(n, w + " choose");
                var option = new ChatOption { label = Str(c, "label", w), flag = Str(c, "flag", w) };
                foreach (object r in Arr(Get(c, "reply"), w + " reply"))
                    option.reply.Add(ParseChatStep(Obj(r, w + " reply"), w));
                step.options.Add(option);
            }
            return step;
        }

        static PuzzleDef ParsePuzzle(Dictionary<string, object> o)
        {
            string w = "puzzles.json " + Str(o, "id", "puzzles.json");
            var def = new PuzzleDef
            {
                id = Str(o, "id", w),
                number = Int(o, "number", w),
                title = Str(o, "title", w),
                type = Str(o, "type", w),
                question = Str(o, "question", w),
                image = Str(o, "image", w),
                wrong = Str(o, "wrong", w),
                solved = Str(o, "solved", w),
                answer = Int(o, "answer", w),
                unit = Str(o, "unit", w),
                digits = Int(o, "digits", w),
            };
            foreach (object n in Arr(Get(o, "papers"), w + " papers"))
            {
                var p = Obj(n, w + " papers");
                var sheet = new PaperDef
                {
                    label = Str(p, "label", w), image = Str(p, "image", w), text = Str(p, "text", w),
                    slant = Bool(p, "slant", w),
                };
                foreach (object pn in Arr(Get(p, "parts"), w + " parts"))
                {
                    var part = Obj(pn, w + " parts");
                    sheet.parts.Add(new RegionDef
                    {
                        label = Str(part, "label", w), rect = Floats(part, "rect", w),
                        correct = Bool(part, "correct", w), wrong = Str(part, "wrong", w),
                    });
                }
                def.papers.Add(sheet);
            }
            foreach (object n in Arr(Get(o, "spots"), w + " spots"))
            {
                var s = Obj(n, w + " spots");
                var spot = new SpotDef();
                foreach (object rn in Arr(Get(s, "rects"), w + " spots rects"))
                {
                    var numbers = Arr(rn, w + " spots rects");
                    var rect = new float[numbers.Count];
                    for (int i = 0; i < numbers.Count; i++)
                        rect[i] = numbers[i] is double d ? (float)d : throw new DataException($"{w}: rects에는 숫자만 올 수 있다.");
                    spot.rects.Add(rect);
                }
                def.spots.Add(spot);
            }
            foreach (object n in Arr(Get(o, "reference"), w + " reference"))
            {
                var p = Obj(n, w + " reference");
                def.reference.Add(new PaperDef
                {
                    label = Str(p, "label", w), image = Str(p, "image", w), text = Str(p, "text", w),
                    slant = Bool(p, "slant", w),
                });
            }
            foreach (object n in Arr(Get(o, "options"), w + " options"))
            {
                var p = Obj(n, w + " options");
                def.options.Add(new OptionDef
                {
                    label = Str(p, "label", w), image = Str(p, "image", w), text = Str(p, "text", w),
                    slant = Bool(p, "slant", w),
                    correct = Bool(p, "correct", w), wrong = Str(p, "wrong", w),
                });
            }
            foreach (object n in Arr(Get(o, "regions"), w + " regions"))
            {
                var p = Obj(n, w + " regions");
                def.regions.Add(new RegionDef
                {
                    label = Str(p, "label", w), rect = Floats(p, "rect", w),
                    correct = Bool(p, "correct", w), wrong = Str(p, "wrong", w),
                });
            }
            if (Get(o, "table") != null)
            {
                var t = Obj(Get(o, "table"), w + " table");
                def.table = new TableDef { footer = Str(t, "footer", w) };
                foreach (object c in Arr(Get(t, "columns"), w + " table columns"))
                    def.table.columns.Add(AsString(c, w + " table columns"));
                foreach (object rowNode in Arr(Get(t, "rows"), w + " table rows"))
                {
                    var row = new List<string>();
                    foreach (object c in Arr(rowNode, w + " table rows")) row.Add(AsString(c, w + " table rows"));
                    def.table.rows.Add(row);
                }
            }
            foreach (object n in Arr(Get(o, "cards"), w + " cards"))
            {
                var c = Obj(n, w + " cards");
                def.cards.Add(new CardDef { title = Str(c, "title", w), note = Str(c, "note", w) });
            }
            foreach (float f in Floats(o, "start", w)) def.start.Add((int)f);
            foreach (object n in Arr(Get(o, "pairs"), w + " pairs"))
            {
                var p = Obj(n, w + " pairs");
                def.pairs.Add(new PairDef { left = Str(p, "left", w), right = Str(p, "right", w) });
            }
            foreach (float f in Floats(o, "rightOrder", w)) def.rightOrder.Add((int)f);
            foreach (object n in Arr(Get(o, "lines"), w + " lines")) def.lines.Add(AsString(n, w + " lines"));
            foreach (object n in Arr(Get(o, "words"), w + " words")) def.words.Add(AsString(n, w + " words"));
            foreach (object n in Arr(Get(o, "blanks"), w + " blanks")) def.blanks.Add(AsString(n, w + " blanks"));
            foreach (object n in Arr(Get(o, "hints"), w + " hints")) def.hints.Add(AsString(n, w + " hints"));
            return def;
        }

        static ConfrontDef ParseConfront(Dictionary<string, object> o)
        {
            string w = "confronts.json " + Str(o, "id", "confronts.json");
            var def = new ConfrontDef
            {
                id = Str(o, "id", w),
                target = Str(o, "target", w),
                portrait = Str(o, "portrait", w),
                music = Str(o, "music", w),
                optional = Bool(o, "optional", w),
            };
            foreach (object n in Arr(Get(o, "stages"), w + " stages"))
            {
                var s = Obj(n, w + " stages");
                var stage = new StageDef { wrongEvidence = Str(s, "wrongEvidence", w), win = Str(s, "win", w) };
                foreach (object sn in Arr(Get(s, "statements"), w + " statements"))
                {
                    var st = Obj(sn, w + " statements");
                    var statement = new StatementDef
                    {
                        text = Str(st, "text", w),
                        press = Str(st, "press", w),
                        contradiction = Str(st, "contradiction", w),
                    };
                    foreach (object a in Arr(Get(st, "also"), w + " also")) statement.also.Add(AsString(a, w + " also"));
                    stage.statements.Add(statement);
                }
                def.stages.Add(stage);
            }
            return def;
        }

        // ---- node helpers: a missing key gives a default, a wrong type is an error ----

        static object Get(Dictionary<string, object> o, string key) =>
            o.TryGetValue(key, out object value) ? value : null;

        static Dictionary<string, object> Obj(object node, string where) =>
            node as Dictionary<string, object> ?? throw new DataException($"{where}: {{ }} 묶음이 와야 한다.");

        static List<object> Arr(object node, string where)
        {
            if (node == null) return new List<object>();
            return node as List<object> ?? throw new DataException($"{where}: [ ] 목록이 와야 한다.");
        }

        static string AsString(object node, string where) =>
            node as string ?? throw new DataException($"{where}: 글자 값이 와야 한다.");

        static string Str(Dictionary<string, object> o, string key, string where) =>
            StrOrNull(o, key, where) ?? "";

        static string StrOrNull(Dictionary<string, object> o, string key, string where)
        {
            object value = Get(o, key);
            if (value == null) return null;
            return value as string ?? throw new DataException($"{where}: \"{key}\"는 글자 값이어야 한다.");
        }

        static bool Bool(Dictionary<string, object> o, string key, string where)
        {
            object value = Get(o, key);
            if (value == null) return false;
            if (value is bool b) return b;
            throw new DataException($"{where}: \"{key}\"는 true 또는 false여야 한다.");
        }

        static int Int(Dictionary<string, object> o, string key, string where)
        {
            object value = Get(o, key);
            if (value == null) return 0;
            if (value is double d) return (int)d;
            throw new DataException($"{where}: \"{key}\"는 숫자여야 한다.");
        }

        static float[] Floats(Dictionary<string, object> o, string key, string where)
        {
            var list = Arr(Get(o, key), $"{where} {key}");
            var result = new float[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                if (!(list[i] is double d)) throw new DataException($"{where}: \"{key}\"에는 숫자만 올 수 있다.");
                result[i] = (float)d;
            }
            return result;
        }
    }
}
