using System;
using System.Collections.Generic;
using System.Linq;
using Game.Confront;
using Game.Dialogue;
using Game.Explore;
using Game.Notebook;
using Game.Puzzle;
using Game.UI;
using TMPro;
using UnityEngine;

namespace Game.Core
{
    public enum GameMode
    {
        Dialogue,
        Explore,
        Move,
        Puzzle,
        Confront,
        Chat,
        Title,
        Ending,
        /// <summary>Waiting for the player to pick one of the answers a dialogue ends with.</summary>
        Choice,
    }

    /// <summary>
    /// Runs the game: loads the chapter, holds the game state and moves between the screens
    /// (dialogue, explore, move list, puzzle, confrontation). Runs the actions listed in a dialogue's "then".
    /// </summary>
    public sealed class GameRoot : MonoBehaviour
    {
        [SerializeField] ContentCatalog catalog;
        [SerializeField] string chapterId = "ch1";
        [SerializeField] DialoguePlayer dialogue;
        [SerializeField] ExploreView explore;
        [SerializeField] ChoiceBar choices;
        [SerializeField] FloorPanel floors;
        [SerializeField] FloorRide ride;
        [SerializeField] PuzzleView puzzle;
        [SerializeField] ContradictionMark mark;
        [SerializeField] NotebookView notebook;
        [SerializeField] Toast toast;
        [SerializeField] TitleScreen title;
        [SerializeField] EndingScreen ending;
        [SerializeField] ChatView chat;
        [SerializeField] TMP_Text chapterLabel;
        [SerializeField] TMP_Text locationLabel;
        [SerializeField] AudioPlayer sound;
        [SerializeField] ImpactEffect impact;
        [SerializeField] SceneMood mood;

        public ChapterData Data { get; private set; }
        public GameState State { get; private set; }
        /// <summary>Which screen the game is on. Changing it also settles which music plays.</summary>
        public GameMode Mode
        {
            get => mode;
            private set { mode = value; RefreshMusic(); }
        }
        GameMode mode;
        public AudioPlayer Sound => sound;
        public ImpactEffect Impact => impact;
        public SceneMood Mood => mood;
        /// <summary>True while the card about the next chapter is up.</summary>
        public bool ShowingPreview { get; private set; }
        DialogueDef playing;

        // The music follows the screen: see SoundRules. Null means "leave it as it is".
        void RefreshMusic()
        {
            if (sound == null) return;
            string music = SoundRules.MusicFor(mode, Data, State, playing, CurrentConfront, CurrentEndingCard);
            if (music != null) sound.PlayMusic(music);
            sound.PlayAmbience(SoundRules.AmbienceFor(mode, Data, State));
        }

        // Buttons send their hover and press sounds to whoever listens; that is this game's audio player.
        void ListenForButtons() => UiSound.Play = sound != null ? sound.PlayUi : (Action<string>)null;

        // The interface's own sounds: quieter, on their own layer.
        void PlayUi(string name)
        {
            if (sound != null) sound.PlayUi(name);
        }

        void PlaySfx(string name)
        {
            if (sound != null) sound.PlaySfx(name);
        }

        /// <summary>The sound button on the title screen: everything off, or back on.</summary>
        public void ToggleSound()
        {
            if (sound == null) return;
            sound.Muted = !sound.Muted;
            title.ShowSound(!sound.Muted);
        }
        public DialoguePlayer Dialogue => dialogue;
        public ExploreView Explore => explore;
        public ChoiceBar Choices => choices;
        /// <summary>The move list: the places of this chapter by floor.</summary>
        public FloorPanel Floors => floors;
        /// <summary>The second in the lift when a move changes floors.</summary>
        public FloorRide Ride => ride;
        public PuzzleView Puzzle => puzzle;
        /// <summary>The puzzle being solved, or null.</summary>
        public PuzzleDef CurrentPuzzle { get; private set; }
        /// <summary>The confrontation in progress, or null.</summary>
        public ConfrontDef CurrentConfront { get; private set; }
        public int StageIndex { get; private set; }
        public int StatementIndex { get; private set; }
        public ContradictionMark Mark => mark;
        public NotebookView Notebook => notebook;
        public Toast Toast => toast;
        public TitleScreen Title => title;
        public EndingScreen Ending => ending;
        public ChatView Chat => chat;
        /// <summary>The chat being read, or null.</summary>
        public ChatDef CurrentChat => chatRun?.Chat;
        /// <summary>True while the chat waits for the player to pick an answer.</summary>
        public bool ChatChoosing => chatRun != null && chatRun.Waiting != null;
        /// <summary>The save slot. Tests point it at a file of their own.</summary>
        public SaveStore Saves
        {
            get => saves ??= new SaveStore(SaveStore.DefaultPath);
            set => saves = value;
        }
        /// <summary>Whether "continue" on the title screen can be pressed: there is a usable save.</summary>
        public bool CanContinue => LoadSave(out _) != null;

        SaveStore saves;
        public string LocationLabel => locationLabel.text;
        public LocationDef CurrentLocation => Data.FindLocation(State.location);

        int hintsShown;
        ChatRun chatRun;
        Action chatFinished;

        void Start() => ShowTitle();

        // ---- title and ending ----

        /// <summary>Shows the title screen over everything. Nothing underneath can be pressed.</summary>
        public void ShowTitle()
        {
            ShowingPreview = false;
            ListenForButtons();
            Mode = GameMode.Title;
            floors.Hide();
            ride.Cancel();
            ending.Hide();
            title.Show(CanContinue);
            title.ShowSound(sound == null || !sound.Muted);
        }

        /// <summary>"처음부터" on the title screen.</summary>
        public void NewGame()
        {
            if (Mode != GameMode.Title) return;
            PlayUi(SoundRules.UiStart);
            Begin();
        }

        /// <summary>"이어하기" on the title screen: back to the saved place with the saved evidence.</summary>
        public void ContinueGame()
        {
            if (Mode != GameMode.Title) return;
            var saved = LoadSave(out var data);
            if (saved == null) return;
            PlayUi(SoundRules.UiStart);

            Data = data;
            State = saved;
            ResetScreens();
            locationLabel.text = CurrentLocation.name;
            ShowExplore();
        }

        // The saved state and its chapter, or null when there is no save or it no longer fits the data.
        GameState LoadSave(out ChapterData data)
        {
            data = null;
            var saved = Saves.Load();
            if (saved == null || !catalog.HasChapter(saved.chapter)) return null;
            try
            {
                data = catalog.LoadChapter(saved.chapter);
            }
            catch (DataException e)
            {
                Debug.LogWarning("[Save] 저장된 장을 읽을 수 없다: " + e.Message);
                return null;
            }
            if (SaveStore.Fits(saved, data)) return saved;
            Debug.LogWarning("[Save] 저장 파일이 지금 데이터와 맞지 않아 쓰지 않는다.");
            return null;
        }

        void AutoSave()
        {
            if (State != null && Mode != GameMode.Title) Saves.Save(State);
        }

        /// <summary>Whether the chapter that follows this one has been made.</summary>
        public bool HasNextChapter => Data != null && Data.chapter.next != "" && catalog.HasChapter(Data.chapter.next);

        /// <summary>The ending card on screen, or null. The chapter's own closing screen is not a card.</summary>
        public EndingCardDef CurrentEndingCard { get; private set; }
        Action afterEndingCard;

        /// <summary>
        /// Shows one ending as a card over the game without closing the chapter. Its button
        /// leads back: whatever was to follow happens then. Nothing is saved or lost by looking.
        /// </summary>
        public void ShowEndingCard(string id, Action finished = null)
        {
            var def = Data.chapter.endings.Find(e => e.id == id);
            if (def == null)
            {
                Debug.LogError($"[데이터] 없는 결말 id \"{id}\".");
                if (finished != null) finished(); else ShowExplore();
                return;
            }
            CurrentEndingCard = def;
            afterEndingCard = finished;
            Mode = GameMode.Ending;
            explore.Hide();
            floors.Hide();
            choices.Clear();
            CloseNotebook();
            toast.Hide();
            ending.Show(def.title, def.body, "", new string[0], def.button);
        }

        /// <summary>
        /// The button on the closing screen. On an ending card it goes back to the game; at the
        /// end of a chapter it goes on to the next chapter, or back to the title.
        /// </summary>
        public void LeaveEnding()
        {
            if (Mode != GameMode.Ending) return;
            // The preview's button sits where the closing screen's was: a double click must not go through both.
            if (ShowingPreview && Application.isPlaying && Time.unscaledTime - previewShownAt < PreviewGuardSeconds) return;
            if (CurrentEndingCard != null)
            {
                var next = afterEndingCard;
                CurrentEndingCard = null;
                afterEndingCard = null;
                ending.Hide();
                next?.Invoke();
                // Whatever followed, the card never leaves the player on a blank screen. If what
                // followed put up a closing screen of its own, that screen stays.
                if (Mode == GameMode.Ending && !ending.IsVisible) ShowExplore();
                return;
            }
            if (HasNextChapter && !ShowingPreview && Data.chapter.ending.preview != "")
            {
                // One more card before the next chapter: a glimpse of what is coming.
                ShowingPreview = true;
                previewShownAt = Time.unscaledTime;
                ending.Show(UiText.PreviewTitle, Data.chapter.ending.preview, "", new string[0], UiText.NextChapter);
                return;
            }
            ShowingPreview = false;
            if (HasNextChapter) StartChapter(Data.chapter.next, State);
            else ShowTitle();
        }

        float previewShownAt;
        const float PreviewGuardSeconds = 0.35f;

        /// <summary>Back to the title screen from the closing screen.</summary>
        public void ReturnToTitle()
        {
            if (Mode != GameMode.Ending) return;
            ShowTitle();
        }

        /// <summary>Closes the chapter: its title and body, and the evidence left in the notebook.</summary>
        public void EndChapter()
        {
            CurrentEndingCard = null;
            afterEndingCard = null;
            ShowingPreview = false;
            Mode = GameMode.Ending;
            PlaySfx(SoundRules.SfxChapter);
            mood.SetBlack(false);
            explore.Hide();
            floors.Hide();
            choices.Clear();
            puzzle.Hide();
            CloseNotebook();
            toast.Hide();
            chat.Close();
            chatRun = null;
            var names = State.evidence.Select(id => Data.FindEvidence(id)?.name ?? id);
            ending.Show(Data.chapter.ending.title, Data.chapter.ending.body,
                string.Format(UiText.EndingEvidence, State.evidence.Count, Data.EvidenceTotal),
                names, HasNextChapter ? UiText.NextChapter : UiText.BackToTitle,
                QuestionRules.Open(Data, State).Select(q => q.text));
        }

        /// <summary>Starts the first chapter from the beginning with nothing in hand.</summary>
        public void Begin() => StartChapter(chapterId, new GameState());

        // Opens a chapter at its beginning. The state brings along the evidence and flags gathered so far.
        void StartChapter(string id, GameState carried)
        {
            Data = catalog.LoadChapter(id);
            foreach (string error in ChapterValidator.Validate(Data)) Debug.LogError("[데이터] " + error);

            State = carried;
            State.StartChapter(Data.chapter.id, Data.chapter.startLocation);
            Mode = GameMode.Dialogue;
            ResetScreens();

            string start = Data.chapter.startLocation;
            if (Data.chapter.intro != "") PlayDialogue(Data.chapter.intro, () => EnterLocation(start));
            else EnterLocation(start);
        }

        // Every screen closed, the status bar showing the chapter and the current evidence count.
        void ResetScreens()
        {
            chapterLabel.text = $"{Data.chapter.number}장 {Data.chapter.title}";
            locationLabel.text = "";
            dialogue.BackgroundChanged = ShowWhereTheSceneIs;
            dialogue.LineShown = StageLine;
            ListenForButtons();
            mood.ResetAll();
            explore.Hide();
            floors.Hide();
            ride.Cancel();
            choices.Clear();
            puzzle.Hide();
            CurrentPuzzle = null;
            CurrentConfront = null;
            mark.Hide();
            CloseNotebook();
            notebook.SetCount(State.evidence.Count);
            RefreshNotebookDot();
            toast.Hide();
            toast.ResetCount();
            chat.Close();
            chatRun = null;
            title.Hide();
            ending.Hide();
            CurrentEndingCard = null;
            afterEndingCard = null;
            offeredChoices.Clear();
            afterChoice = null;
        }

        // The status bar names the place only while the scene shows that place. A dialogue that
        // cuts to somewhere else (the street, the office on another day) leaves the name blank.
        void ShowWhereTheSceneIs(string backgroundImage)
        {
            var location = State != null ? Data.FindLocation(State.location) : null;
            bool here = location != null && location.background == backgroundImage;
            locationLabel.text = here ? location.name : "";
            // The place brings its own darkness; a cut to somewhere else is lit as drawn.
            mood.SetLevel(here ? location.dark : 0f);
        }

        /// <summary>How dark a line that says "dark" makes the scene, when the place is not darker already.</summary>
        const float DarkLine = 0.6f;

        // What a line does besides being read: a sound, the music, the lights (game-spec 4.3).
        void StageLine(LineDef line)
        {
            if (!string.IsNullOrEmpty(line.sfx)) PlaySfx(line.sfx);
            if (sound != null)
            {
                // "" is the story going quiet: the music and the air of the place stop dead, with no fade.
                if (line.music == "") sound.CutToSilence();
                else if (line.music != null) sound.PlayMusic(line.music);
                // A scene set somewhere else brings that place's air with it.
                if (line.ambience != null) sound.PlayAmbience(line.ambience);
            }
            // The soft sound of reading on. A line that brings its own sound, or that is held back
            // or read in the dark, is left alone: the quiet around it is the point.
            bool staged = !string.IsNullOrEmpty(line.sfx) || line.music != null || line.pace != "" || line.fx == LineFx.Black;
            if (!staged) PlayUi(SoundRules.UiNext);

            // A blackout is for one line: the next one brings the scene back.
            mood.SetBlack(line.fx == LineFx.Black);
            switch (line.fx)
            {
                case LineFx.Flicker: mood.Flicker(); break;
                case LineFx.Jolt: if (impact != null) impact.Play(0.6f); break;
                case LineFx.Dark: mood.SetLevel(Mathf.Max(mood.Level, DarkLine)); break;
                case LineFx.Light: mood.SetLevel(CurrentLocation != null ? CurrentLocation.dark : 0f); break;
            }
        }

        // ---- dialogue ----

        public void PlayDialogue(string id, Action finished = null)
        {
            var def = Data.FindDialogue(id);
            if (def == null)
            {
                Debug.LogError($"[데이터] 없는 대화 id \"{id}\".");
                finished?.Invoke();
                return;
            }
            Play(def, finished);
        }

        /// <summary>Plays the lines, then runs the dialogue's actions, then calls finished.</summary>
        public void Play(DialogueDef def, Action finished = null)
        {
            playing = def;
            Mode = GameMode.Dialogue;
            explore.Hide();
            floors.Hide();
            choices.Clear();
            if (def.choices.Count == 0) dialogue.Play(def, () => RunActions(def.then, 0, finished));
            else dialogue.Play(def, () => RunActions(def.then, 0, () => OfferChoices(def, finished)));
        }

        /// <summary>The answers on offer at the end of a dialogue, or an empty list.</summary>
        public IReadOnlyList<ChoiceDef> DialogueChoices => offeredChoices;
        readonly List<ChoiceDef> offeredChoices = new List<ChoiceDef>();
        Action afterChoice;

        // The dialogue's last question stays open until one answer is picked. Nothing is lost by
        // closing the game here: the save is from before the dialogue.
        void OfferChoices(DialogueDef def, Action finished)
        {
            offeredChoices.Clear();
            offeredChoices.AddRange(ExploreRules.ChoicesFor(def, State));
            if (offeredChoices.Count == 0)
            {
                finished?.Invoke();
                return;
            }
            Mode = GameMode.Choice;
            afterChoice = finished;
            dialogue.View.ShowPrompt(UiText.ChoicePrompt);
            choices.Show(offeredChoices.Select((c, index) => new Choice(c.label, () => ChooseAnswer(index))));
        }

        /// <summary>Picks one of the offered answers and plays its dialogue.</summary>
        public void ChooseAnswer(int index)
        {
            if (Mode != GameMode.Choice || notebook.IsOpen) return;
            if (index < 0 || index >= offeredChoices.Count) return;
            var choice = offeredChoices[index];
            var finished = afterChoice;
            offeredChoices.Clear();
            afterChoice = null;
            choices.Clear();
            PlayDialogue(choice.dialogue, finished);
        }

        /// <summary>Picks the offered answer with this label. False when it is not on offer.</summary>
        public bool ChooseAnswer(string label)
        {
            int index = offeredChoices.FindIndex(c => c.label == label);
            if (Mode != GameMode.Choice || index < 0) return false;
            ChooseAnswer(index);
            return true;
        }

        // One dialogue can leave both evidence and a question. Their notices are gathered while its
        // actions run and shown as one, so the second does not wipe out the first.
        readonly List<string> pendingNotices = new List<string>();
        bool gatheringNotices;

        void Notice(string text)
        {
            if (gatheringNotices) pendingNotices.Add(text);
            else toast.Show(text);
        }

        void ShowGatheredNotices()
        {
            gatheringNotices = false;
            if (pendingNotices.Count == 0) return;
            string all = string.Join("\n", pendingNotices);
            pendingNotices.Clear();
            toast.Show(all);
        }

        void RunActions(List<ActionDef> actions, int from, Action finished)
        {
            // The lines are over. A blackout was for the line it was on, whatever comes next.
            mood.SetBlack(false);
            gatheringNotices = true;
            for (int i = from; i < actions.Count; i++)
            {
                var action = actions[i];
                // Anything that hands the screen to something else shows the notices first.
                if (action.type != ActionDef.GiveEvidence && action.type != ActionDef.SetFlag &&
                    action.type != ActionDef.AskQuestion) ShowGatheredNotices();
                switch (action.type)
                {
                    case ActionDef.AskQuestion:
                        AskQuestion(action.id);
                        break;
                    case ActionDef.GiveEvidence:
                        GiveEvidence(action.id);
                        break;
                    case ActionDef.SetFlag:
                        State.SetFlag(action.id);
                        break;
                    case ActionDef.PlayDialogue:
                        int next = i + 1;
                        PlayDialogue(action.id, () => RunActions(actions, next, finished));
                        return;
                    case ActionDef.GoTo:
                        // Moving takes over: whatever would have followed this dialogue is dropped.
                        EnterLocation(action.id);
                        return;
                    case ActionDef.StartPuzzle:
                        // The puzzle takes over. It returns to the explore screen by itself.
                        StartPuzzle(action.id);
                        return;
                    case ActionDef.StartConfront:
                        // The confrontation takes over. It returns to the explore screen by itself.
                        StartConfront(action.id);
                        return;
                    case ActionDef.StartChat:
                        int afterChat = i + 1;
                        StartChat(action.id, () => RunActions(actions, afterChat, finished));
                        return;
                    case ActionDef.EndChapter:
                        // The closing screen takes over. Whatever would have followed is dropped.
                        EndChapter();
                        return;
                    case ActionDef.ShowEnding:
                        int afterCard = i + 1;
                        ShowEndingCard(action.id, () => RunActions(actions, afterCard, finished));
                        return;
                    default:
                        Debug.LogError($"[데이터] 모르는 동작: {action.type} {action.id}");
                        break;
                }
            }
            ShowGatheredNotices();
            finished?.Invoke();
        }

        // ---- chat ----

        /// <summary>Opens the message board and shows the chat's first message.</summary>
        public void StartChat(string id, Action finished = null)
        {
            var def = Data.FindChat(id);
            if (def == null)
            {
                Debug.LogError($"[데이터] 없는 채팅 id \"{id}\".");
                finished?.Invoke();
                return;
            }

            Mode = GameMode.Chat;
            explore.Hide();
            floors.Hide();
            choices.Clear();
            chatRun = new ChatRun(def);
            chatFinished = finished ?? ShowExplore;
            chat.Open(def.title != "" ? def.title : UiText.ChatTitle);
            AdvanceChat();
        }

        /// <summary>A press on the screen during a chat: the next message, or the answers to pick from.</summary>
        public void AdvanceChat()
        {
            if (Mode != GameMode.Chat || chatRun == null || ChatChoosing || notebook.IsOpen) return;
            var step = chatRun.Next();
            if (step == null)
            {
                FinishChat();
                return;
            }
            if (step.IsChoice)
            {
                dialogue.View.ShowPrompt(UiText.ChatChoose);
                var options = step.options;
                choices.Show(options.Select((o, index) => new Choice(o.label, () => ChooseChatOption(index))));
                return;
            }
            ShowChatMessage(step);
            dialogue.View.ShowPrompt(UiText.ChatPrompt);
        }

        /// <summary>Sends one of the offered answers. Its flag is kept, then what comes back is shown.</summary>
        public void ChooseChatOption(int index)
        {
            if (Mode != GameMode.Chat || chatRun == null || notebook.IsOpen) return;
            var option = chatRun.Choose(index);
            if (option == null) return;
            choices.Clear();
            if (option.flag != "") State.SetFlag(option.flag);
            PlaySfx(SoundRules.SfxSend);
            chat.Add(ChatSide.Me, UiText.ChatMe, option.label);
            dialogue.View.ShowPrompt(UiText.ChatPrompt);
        }

        void ShowChatMessage(ChatStep step)
        {
            if (step.from == ChatStep.Me)
            {
                PlaySfx(SoundRules.SfxSend);
                chat.Add(ChatSide.Me, UiText.ChatMe, step.text);
            }
            else if (step.from == "") chat.Add(ChatSide.Note, "", step.text);
            else
            {
                PlaySfx(SoundRules.SfxMessage);
                chat.Add(ChatSide.Other, step.from, step.text);
            }
        }

        void FinishChat()
        {
            var def = chatRun.Chat;
            var finished = chatFinished;
            chatRun = null;
            chatFinished = null;
            chat.Close();
            RunActions(def.then, 0, finished);
        }

        // ---- evidence and notebook ----

        /// <summary>Adds evidence to the notebook. New evidence updates the count and shows a notice.</summary>
        public void GiveEvidence(string id)
        {
            if (!State.AddEvidence(id)) return;
            // Found in a silence the story made: the notice still shows, but nothing breaks the quiet.
            if (sound == null || !sound.WasCut) PlaySfx(SoundRules.SfxEvidence);
            AutoSave();
            notebook.SetCount(State.evidence.Count);
            var evidence = Data.FindEvidence(id);
            Notice(string.Format(UiText.EvidenceAdded, evidence != null ? evidence.name : id));
        }

        /// <summary>Opens the notebook. While questioning someone, each card can be presented.</summary>
        public void OpenNotebook()
        {
            // The move list is part of looking around: with the notebook open the player is back
            // on the explore screen, where questions can be answered.
            if (Mode == GameMode.Move) ShowExplore();
            PlayUi(notebook.IsOpen ? SoundRules.UiTab : SoundRules.UiNotebookOpen);
            bool canPresent = Mode == GameMode.Confront && !mark.IsPlaying;
            CurrentQuestion = null;
            placed.Clear();
            notebook.Open(Data, State, canPresent ? PresentEvidence : (Action<string>)null);
        }

        /// <summary>Closes the notebook. A question that was being answered is let go, its slots emptied.</summary>
        public void CloseNotebook()
        {
            if (notebook.IsOpen) PlayUi(SoundRules.UiNotebookClose);
            notebook.Close();
            CurrentQuestion = null;
            placed.Clear();
        }

        // ---- questions ----

        /// <summary>The question being answered in the notebook, or null.</summary>
        public QuestionDef CurrentQuestion { get; private set; }
        /// <summary>The evidence put into its slots so far, in the order it was placed.</summary>
        public IReadOnlyList<string> Placed => placed;
        /// <summary>Whether every slot of the question is filled.</summary>
        public bool CanAnswer => CurrentQuestion != null && placed.Count == CurrentQuestion.answer.Count;

        readonly List<string> placed = new List<string>();
        int questionHintsShown;

        // The dot on the notebook button: a question the player has not looked at yet, or a core
        // question that could be answered now. It is never a number.
        void RefreshNotebookDot() =>
            notebook.SetUnseen(QuestionRules.HasUnseen(Data, State) || QuestionRules.ReadyToAnswer(Data, State) != null);

        // Answering is for the quiet moments, like everything else that takes thought: only while looking around.
        bool CanWorkOnQuestions => Mode == GameMode.Explore && notebook.IsOpen;

        /// <summary>The story leaves a question in the notebook. Asking it twice changes nothing.</summary>
        public void AskQuestion(string id)
        {
            var question = Data.FindQuestion(id);
            if (question == null)
            {
                Debug.LogError($"[데이터] 없는 물음 id \"{id}\".");
                return;
            }
            if (!State.SetFlag(QuestionRules.AskedFlag(id))) return;
            PlaySfx(SoundRules.SfxQuestion);
            notebook.SetUnseen(true);
            Notice(string.Format(UiText.QuestionAdded, question.text));
        }

        /// <summary>The notebook's evidence page, from its tab.</summary>
        public void ShowNotebookEvidence()
        {
            if (notebook.IsOpen) OpenNotebook();
        }

        /// <summary>
        /// The notebook's questions page, from its tab: the open questions with their empty slots,
        /// then the answered ones. Looking at the page clears the dot on the notebook button.
        /// </summary>
        public void ShowNotebookQuestions()
        {
            if (!notebook.IsOpen) return;
            PlayUi(SoundRules.UiTab);
            CurrentQuestion = null;
            placed.Clear();

            var entries = new List<QuestionEntry>();
            foreach (var q in QuestionRules.Open(Data, State))
                entries.Add(new QuestionEntry
                {
                    Question = q, Past = QuestionRules.IsPast(Data, q),
                    Slots = q.answer.Select(_ => "").ToList(),
                });
            foreach (var q in QuestionRules.Answered(Data, State))
                entries.Add(new QuestionEntry
                {
                    Question = q, Answered = true, Past = QuestionRules.IsPast(Data, q),
                    Slots = q.answer.Select(e => Data.FindEvidence(e)?.name ?? e).ToList(),
                });
            foreach (var entry in entries) State.SetFlag(QuestionRules.SeenFlag(entry.Question.id));
            RefreshNotebookDot();

            bool canAnswer = Mode == GameMode.Explore;
            notebook.ShowQuestions(entries, canAnswer ? OpenQuestion : (Action<string>)null);
            notebook.SetHint(entries.Count == 0 ? "" : canAnswer ? UiText.QuestionsHint : UiText.QuestionsLookOnly);
        }

        /// <summary>Opens one open question to answer it: its slots, and the evidence to put into them.</summary>
        public void OpenQuestion(string id)
        {
            if (!CanWorkOnQuestions || notebook.Page == NotebookPage.Evidence) return;
            var question = Data.FindQuestion(id);
            if (question == null || !QuestionRules.IsAsked(State, question) || QuestionRules.IsAnswered(State, question)) return;
            CurrentQuestion = question;
            placed.Clear();
            questionHintsShown = 0;
            notebook.SetHint(UiText.QuestionPick);
            RefreshAnswering();
        }

        void RefreshAnswering() => notebook.ShowAnswering(Data, State, CurrentQuestion, placed, PlaceEvidence);

        /// <summary>"꽂기" on a card: into the first empty slot. On a card already placed it comes out again.</summary>
        public void PlaceEvidence(string evidenceId)
        {
            if (!CanWorkOnQuestions || CurrentQuestion == null || !State.HasEvidence(evidenceId)) return;
            if (placed.Remove(evidenceId)) PlayUi(SoundRules.UiUnplace);
            else
            {
                if (CanAnswer) return;
                placed.Add(evidenceId);
                PlayUi(SoundRules.UiPlace);
            }
            RefreshAnswering();
        }

        /// <summary>A hint for the open question. Costs nothing. Pressing again shows the next one.</summary>
        public void ShowQuestionHint()
        {
            if (!CanWorkOnQuestions || CurrentQuestion == null) return;
            string hint = QuestionRules.Hint(CurrentQuestion, questionHintsShown);
            if (hint == "") return;
            questionHintsShown++;
            PlayUi(SoundRules.UiHint);
            notebook.SetHint(string.Format(UiText.HintLine, hint));
        }

        /// <summary>Back from one question to the list. The question stays open.</summary>
        public void CloseQuestion()
        {
            if (CurrentQuestion != null) ShowNotebookQuestions();
        }

        /// <summary>
        /// "답한다". The right evidence writes the answer into the notebook and plays the question's
        /// scene. A wrong piece only gets a line about why it does not fit; nothing is lost.
        /// </summary>
        public void AnswerQuestion()
        {
            if (!CanWorkOnQuestions || !CanAnswer) return;
            var question = CurrentQuestion;
            string wrong = QuestionRules.FirstWrong(question, placed);
            if (wrong != null)
            {
                PlaySfx(SoundRules.SfxWrong);
                var reaction = QuestionRules.ReactionFor(question, wrong);
                if (reaction != null && reaction.IsScene)
                {
                    CloseNotebook();
                    Play(reaction.scene, ShowExplore);
                    return;
                }
                string line = reaction != null && reaction.text != "" ? reaction.text : question.wrong;
                notebook.SetHint(line != "" ? line : UiText.QuestionWrong);
                return;
            }

            State.SetFlag(QuestionRules.AnsweredFlag(question.id));
            // A place that has something new to say because of this answer looks unvisited again.
            var waiting = QuestionRules.HotspotsWaitingFor(Data, question);
            foreach (var location in Data.locations)
                foreach (var hotspot in location.hotspots)
                    if (waiting.Contains(GameState.HotspotKey(location.id, hotspot.id)))
                        State.Unsee(location.id, hotspot.id);

            PlaySfx(SoundRules.SfxAnswer);
            CloseNotebook();
            if (impact != null) impact.Play(0.5f);
            toast.Show(string.Format(UiText.QuestionAnswered, question.text));
            Play(question.scene, ShowExplore);
        }

        // ---- puzzle ----

        /// <summary>Opens the puzzle board. The question goes in the dialogue box, with a hint button.</summary>
        public void StartPuzzle(string id)
        {
            var def = Data.FindPuzzle(id);
            if (def == null)
            {
                Debug.LogError($"[데이터] 없는 퍼즐 id \"{id}\".");
                ShowExplore();
                return;
            }
            if (!puzzle.CanShow(def))
            {
                Debug.Log($"[Game] 아직 만들지 않은 퍼즐: {def.id} ({def.type})");
                ShowExplore();
                return;
            }

            Mode = GameMode.Puzzle;
            CurrentPuzzle = def;
            hintsShown = 0;
            explore.Hide();
            floors.Hide();
            puzzle.Show(def, AnswerPuzzle, PuzzleProgressed);
            dialogue.View.ShowPrompt(def.question);
            choices.Show(new[] { new Choice(UiText.Later, LeavePuzzle), new Choice(UiText.Hint, ShowPuzzleHint) });
        }

        /// <summary>Shows a hint in the dialogue box. Costs nothing. Pressing again shows the next one.</summary>
        public void ShowPuzzleHint()
        {
            if (Mode != GameMode.Puzzle || notebook.IsOpen) return;
            string hint = PuzzleRules.Hint(CurrentPuzzle, hintsShown);
            if (hint == "") return;
            hintsShown++;
            PlayUi(SoundRules.UiHint);
            // The question stays on screen under the hint.
            dialogue.View.ShowPrompt(string.Format(UiText.HintLine, hint), CurrentPuzzle.question);
        }

        /// <summary>
        /// "나중에 푼다": leaves the puzzle unsolved. Nothing is lost; it opens again from the same
        /// place. A puzzle that cannot be guessed through must never hold the player on its screen.
        /// </summary>
        public void LeavePuzzle()
        {
            if (Mode != GameMode.Puzzle || notebook.IsOpen) return;
            CurrentPuzzle = null;
            puzzle.Hide();
            LeaveUnfinished();
            ShowExplore();
        }

        // The hotspot whose press is still being played out, and where it was pressed.
        string lastPressedHotspot, lastPressedAt;

        // Put aside, not done: the place it was opened from still looks unfinished.
        void LeaveUnfinished()
        {
            if (!string.IsNullOrEmpty(lastPressedHotspot) && lastPressedAt == State.location)
                State.Unsee(State.location, lastPressedHotspot);
            lastPressedHotspot = null;
        }

        // Back on the explore screen after a press has run its course. What that press itself changed
        // (its own puzzle solved, its own evidence taken) is not news: the place stays looked at.
        // Only what happens elsewhere afterwards makes it look new again.
        void SettleLastPress()
        {
            if (string.IsNullOrEmpty(lastPressedHotspot)) return;
            if (lastPressedAt == State.location && State.IsSeen(State.location, lastPressedHotspot))
            {
                var hotspot = CurrentLocation.hotspots.Find(h => h.id == lastPressedHotspot);
                var now = hotspot != null ? ExploreRules.ReactionFor(hotspot, State) : null;
                if (now != null) State.MarkHeard(State.location, hotspot.id, now.dialogue);
            }
            lastPressedHotspot = null;
        }

        // Part of the way there: one of several things found. A small jolt and a sound; the board stays open.
        void PuzzleProgressed()
        {
            if (Mode != GameMode.Puzzle) return;
            PlaySfx(SoundRules.SfxFind);
            if (impact != null) impact.Play(0.3f);
            dialogue.View.ShowPrompt(UiText.DifferenceFound, CurrentPuzzle.question);
        }

        // A wrong answer only says why and leaves the board open. A right one plays the solved dialogue.
        void AnswerPuzzle(PuzzleAnswer answer)
        {
            if (Mode != GameMode.Puzzle || notebook.IsOpen) return;
            var def = CurrentPuzzle;
            if (!answer.Correct)
            {
                PlaySfx(SoundRules.SfxWrong);
                string wrong = PuzzleRules.WrongMessage(def, answer.Wrong);
                dialogue.View.ShowPrompt(wrong != "" ? wrong : UiText.PuzzleWrong, def.question);
                return;
            }

            PlaySfx(SoundRules.SfxSolved);
            CurrentPuzzle = null;
            puzzle.Hide();
            if (def.solved != "") PlayDialogue(def.solved, ShowExplore);
            else ShowExplore();
        }

        // ---- confrontation ----

        StageDef CurrentStage => CurrentConfront.stages[StageIndex];
        StatementDef CurrentStatement => CurrentStage.statements[StatementIndex];

        // Statement buttons do nothing during a dialogue, behind the notebook, or while the mark plays.
        bool ConfrontIdle => Mode == GameMode.Confront && !notebook.IsOpen && !mark.IsPlaying;

        /// <summary>Starts questioning someone, from the first statement.</summary>
        public void StartConfront(string id)
        {
            var def = Data.FindConfront(id);
            if (def == null)
            {
                Debug.LogError($"[데이터] 없는 추궁 id \"{id}\".");
                ShowExplore();
                return;
            }
            if (def.stages.Count == 0 || def.stages[0].statements.Count == 0)
            {
                ShowExplore();
                return;
            }

            CurrentConfront = def;
            StageIndex = 0;
            StatementIndex = 0;
            explore.Hide();
            floors.Hide();
            ShowStatement();
        }

        // One statement in the dialogue box, with the buttons to move between statements and act on this one.
        void ShowStatement()
        {
            Mode = GameMode.Confront;
            var def = CurrentConfront;
            int count = CurrentStage.statements.Count;
            if (def.portrait != "") dialogue.Portrait.Show(def.portrait + "_normal");
            dialogue.View.ShowStatement(
                string.Format(UiText.StatementTag, def.target, StatementIndex + 1, count), CurrentStatement.text);
            choices.Show(new[]
            {
                new Choice(UiText.Previous, PreviousStatement, StatementIndex > 0),
                new Choice(UiText.Next, NextStatement, StatementIndex < count - 1),
                new Choice(UiText.PressStatement, PressStatement),
                new Choice(UiText.PresentEvidence, OpenNotebook),
                new Choice(UiText.StopAsking, LeaveConfront),
            });
        }

        public void PreviousStatement()
        {
            if (!ConfrontIdle || StatementIndex == 0) return;
            StatementIndex--;
            ShowStatement();
        }

        public void NextStatement()
        {
            if (!ConfrontIdle || StatementIndex >= CurrentStage.statements.Count - 1) return;
            StatementIndex++;
            ShowStatement();
        }

        /// <summary>Asks more about the current statement, then comes back to it.</summary>
        public void PressStatement()
        {
            if (!ConfrontIdle || CurrentStatement.press == "") return;
            PlayDialogue(CurrentStatement.press, ShowStatement);
        }

        /// <summary>
        /// Holds a piece of evidence against the current statement. The right one exposes the
        /// statement and moves the confrontation on. A wrong one is shrugged off; nothing is lost.
        /// </summary>
        public void PresentEvidence(string evidenceId)
        {
            if (Mode != GameMode.Confront || mark.IsPlaying || !State.HasEvidence(evidenceId)) return;
            CloseNotebook();
            var stage = CurrentStage;

            if (!CurrentStatement.Contradicts(evidenceId))
            {
                PlaySfx(SoundRules.SfxWrong);
                if (stage.wrongEvidence != "") PlayDialogue(stage.wrongEvidence, ShowStatement);
                else ShowStatement();
                return;
            }

            choices.Clear();
            PlaySfx(SoundRules.SfxContradiction);
            // The moment lands: the music drops away, the screen jolts, and the face changes.
            if (sound != null) sound.Duck(1.6f);
            if (impact != null) impact.Play(1f);
            string caught = CurrentConfront.portrait + "_troubled";
            if (CurrentConfront.portrait != "" && catalog.FindSprite(caught) != null) dialogue.Portrait.Show(caught);
            mark.Play(dialogue.View.BodyText, () =>
            {
                if (stage.win != "") PlayDialogue(stage.win, AfterStageWon);
                else AfterStageWon();
            });
        }

        void AfterStageWon()
        {
            if (StageIndex < CurrentConfront.stages.Count - 1)
            {
                StageIndex++;
                StatementIndex = 0;
                ShowStatement();
                return;
            }
            CurrentConfront = null;
            dialogue.Portrait.Hide();
            ShowExplore();
        }

        /// <summary>Stops asking. Nothing is lost, and the confrontation can be started again.</summary>
        public void LeaveConfront()
        {
            if (!ConfrontIdle) return;
            CurrentConfront = null;
            dialogue.Portrait.Hide();
            LeaveUnfinished();
            ShowExplore();
        }

        // ---- explore and move ----

        public void EnterLocation(string id)
        {
            var location = Data.FindLocation(id);
            if (location == null)
            {
                Debug.LogError($"[데이터] 없는 장소 id \"{id}\".");
                // Never a blank screen: the player stays where they were.
                if (State != null && CurrentLocation != null) ShowExplore();
                return;
            }
            State.location = id;
            locationLabel.text = location.name;

            bool firstVisit = State.SetFlag(GameState.EnteredFlag(id));
            if (firstVisit && location.enterOnce != "")
            {
                // Not saved yet. A game closed in the middle of this scene continues from the place
                // before, and the scene plays again on the way back in: what it gives is never lost.
                // The save comes when the scene is over and the player can look around.
                // The scene is played in its own place even when its lines name no picture.
                dialogue.Background.Show(location.background);
                mood.SetBlack(false);
                mood.SetLevel(location.dark);
                PlayDialogue(location.enterOnce, ShowExplore);
                return;
            }
            AutoSave();
            ShowExplore();
        }

        /// <summary>Shows the current location's hotspots. Plays a pending chapter trigger first.</summary>
        public void ShowExplore()
        {
            floors.Hide();
            var trigger = ExploreRules.PendingTrigger(Data, State);
            if (trigger != null)
            {
                // What led here is kept even if the game is closed during the trigger's scene.
                // The trigger itself is marked afterwards, so it plays again in that case.
                AutoSave();
                State.SetFlag(GameState.FiredFlag(trigger.id));
                PlayDialogue(trigger.dialogue, ShowExplore);
                return;
            }

            Mode = GameMode.Explore;
            SettleLastPress();
            mood.SetBlack(false);
            mood.SetLevel(CurrentLocation.dark);
            // Also saved here, so flags set at the end of a dialogue are kept.
            AutoSave();
            var location = CurrentLocation;
            locationLabel.text = location.name;
            dialogue.Background.Show(location.background);
            explore.Show(location, State, PressHotspot);
            // With everything for a core question in hand, the prompt sends the player to the notebook.
            dialogue.View.ShowPrompt(QuestionRules.ReadyToAnswer(Data, State) != null ? UiText.ExploreCanAnswer : UiText.ExplorePrompt);
            RefreshNotebookDot();
            choices.Show(new[] { new Choice(UiText.Move, OpenMoveMenu) });
        }

        public void PressHotspot(string hotspotId)
        {
            var hotspot = CurrentLocation.hotspots.Find(h => h.id == hotspotId);
            if (hotspot != null) PressHotspot(hotspot);
        }

        void PressHotspot(HotspotDef hotspot)
        {
            if (Mode != GameMode.Explore || notebook.IsOpen) return;
            State.MarkSeen(State.location, hotspot.id);
            lastPressedHotspot = hotspot.id;
            lastPressedAt = State.location;
            var reaction = ExploreRules.ReactionFor(hotspot, State);
            if (reaction != null) State.MarkHeard(State.location, hotspot.id, reaction.dialogue);
            if (reaction == null)
            {
                ShowExplore();
                return;
            }
            PlayDialogue(reaction.dialogue, ShowExplore);
        }

        public void OpenMoveMenu()
        {
            if (Mode != GameMode.Explore) return;
            Mode = GameMode.Move;
            explore.Hide();
            dialogue.View.ShowPrompt(UiText.MovePrompt);
            // The places are on the floor panel. The current place is among them: pressing it closes the list.
            choices.Clear();
            floors.Show(ExploreRules.MoveFloors(Data, State), id => MoveTo(id));
        }

        /// <summary>Goes to a place from the move list. A locked place is refused.</summary>
        public bool MoveTo(string locationId)
        {
            if (Mode != GameMode.Move || ride.IsPlaying) return false;
            var option = ExploreRules.MoveOptions(Data, State).Find(o => o.Location.id == locationId);
            if (option == null || !option.Unlocked) return false;
            PlaySfx(SoundRules.SfxMove);
            floors.Hide();
            // Between two floors of the building the lift is shown first, and the place opens when
            // the ride is over: its first scene is not played behind the veil. Until then the player
            // is still where they were. A dialogue's goTo never comes this way: its scene is its own.
            string from = CurrentLocation != null ? CurrentLocation.floor : "";
            string to = option.Location.floor;
            if (FloorRules.RidesElevator(from, to))
                ride.Play(FloorRules.Label(from), FloorRules.Label(to), () =>
                {
                    if (Mode == GameMode.Move) EnterLocation(locationId);
                });
            else EnterLocation(locationId);
            return true;
        }
    }
}
