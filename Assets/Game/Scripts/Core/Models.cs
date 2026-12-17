using System.Collections.Generic;

namespace Game.Core
{
    // Plain data read from Assets/Game/Data/<chapter>/*.json. See docs/game-spec.md section 4.

    public sealed class ChapterDef
    {
        public string id = "";
        public int number;
        public string title = "";
        public string intro = "";
        public string startLocation = "";
        /// <summary>Id of the chapter that follows, or "" when this is the last one made so far.</summary>
        public string next = "";
        /// <summary>Music played in this chapter wherever nothing else names one. "" is silence.</summary>
        public string music = "";
        /// <summary>
        /// Evidence of earlier chapters that this chapter counts on the player holding. Each one
        /// must be something the earlier chapter cannot be finished without.
        /// </summary>
        public List<string> requires = new List<string>();
        /// <summary>
        /// Evidence of earlier chapters the player may or may not hold. The chapter may look at it
        /// in a condition, but must be finishable without it.
        /// </summary>
        public List<string> mayHave = new List<string>();
        /// <summary>Flags of earlier chapters the player may or may not have. Same rule as mayHave.</summary>
        public List<string> mayHaveFlags = new List<string>();
        public List<TriggerDef> triggers = new List<TriggerDef>();
        public EndingDef ending = new EndingDef();
        /// <summary>Endings that can be shown in the middle of the chapter without closing it.</summary>
        public List<EndingCardDef> endings = new List<EndingCardDef>();
    }

    /// <summary>
    /// One ending shown as a card: a title, a body and one button that leads back to the game.
    /// The chapter goes on from where it was.
    /// </summary>
    public sealed class EndingCardDef
    {
        public string id = "";
        public string title = "";
        public string body = "";
        /// <summary>What the button that closes the card says.</summary>
        public string button = "";
        /// <summary>Music while the card is up. "" keeps what was playing.</summary>
        public string music = "";
    }

    /// <summary>Dialogue played once, the first time its condition holds on the explore screen.</summary>
    public sealed class TriggerDef
    {
        public string id = "";
        public string condition = "";
        public string dialogue = "";
    }

    public sealed class EndingDef
    {
        public string title = "";
        public string body = "";
        /// <summary>Music on the closing screen. "" keeps what was playing.</summary>
        public string music = "";
        /// <summary>A few lines about what comes next, shown on a card of its own before the next chapter. "" shows no card.</summary>
        public string preview = "";
    }

    /// <summary>
    /// A question the story leaves in the notebook (questions.json). The player answers it by
    /// putting the right pieces of evidence into its slots. A core question has to be answered
    /// to finish its chapter; any other may stay open and is carried into the next chapter.
    /// </summary>
    public sealed class QuestionDef
    {
        public string id = "";
        public string text = "";
        public bool core;
        /// <summary>The evidence that answers it, in any order.</summary>
        public List<string> answer = new List<string>();
        /// <summary>The answer in a sentence or two. Written into the notebook in red pen.</summary>
        public string note = "";
        public List<string> hints = new List<string>();
        /// <summary>Said about a wrong piece of evidence that has no reaction of its own.</summary>
        public string wrong = "";
        public List<QuestionReactionDef> reactions = new List<QuestionReactionDef>();
        /// <summary>
        /// The lines played when it is answered, and what follows them. Kept in the question itself,
        /// not in dialogues.json, so it can still be played in a later chapter.
        /// </summary>
        public DialogueDef scene = new DialogueDef();
    }

    /// <summary>What one wrong piece of evidence gets: a line in the notebook, or a short scene.</summary>
    public sealed class QuestionReactionDef
    {
        public string evidence = "";
        public string text = "";
        public DialogueDef scene = new DialogueDef();

        public bool IsScene => scene.lines.Count > 0;
    }

    public sealed class EvidenceDef
    {
        public string id = "";
        public string name = "";
        public string desc = "";
        public string image = "";
    }

    public sealed class LocationDef
    {
        public string id = "";
        public string name = "";
        /// <summary>Where in the building: "17", "B1", or "out" for outside. See FloorRules.</summary>
        public string floor = "";
        public string background = "";
        public string unlock = "";
        public string lockedLabel = "";
        public string enterOnce = "";
        /// <summary>Music of this place. "" uses the chapter's.</summary>
        public string music = "";
        /// <summary>The air of the place, a loop under the music: "amb_office". "" is none.</summary>
        public string ambience = "";
        /// <summary>How dark the place is, 0 (as drawn) to 0.9. A corridor at night is dim before anything happens.</summary>
        public float dark;
        public List<HotspotDef> hotspots = new List<HotspotDef>();
    }

    public sealed class HotspotDef
    {
        public string id = "";
        public string label = "";
        /// <summary>Left, top, width, height as fractions of the background.</summary>
        public float[] rect = new float[0];
        /// <summary>
        /// Picture of a person standing at this spot, or "". The background itself has no
        /// people drawn in it, so the same person is never on screen twice.
        /// </summary>
        public string figure = "";
        /// <summary>Condition for the figure to be there. Empty means always.</summary>
        public string figureIf = "";
        public List<ReactionDef> reactions = new List<ReactionDef>();
    }

    public sealed class ReactionDef
    {
        public string condition = "";
        public string dialogue = "";
    }

    public sealed class DialogueDef
    {
        public string id = "";
        /// <summary>Music while this dialogue plays. "" leaves the music as it is.</summary>
        public string music = "";
        public List<LineDef> lines = new List<LineDef>();
        public List<ActionDef> then = new List<ActionDef>();
        /// <summary>
        /// Answers the player picks from once the lines and "then" are done. Empty for an
        /// ordinary dialogue. Each answer plays a dialogue of its own.
        /// </summary>
        public List<ChoiceDef> choices = new List<ChoiceDef>();
    }

    /// <summary>One answer at the end of a dialogue.</summary>
    public sealed class ChoiceDef
    {
        /// <summary>What the button says.</summary>
        public string label = "";
        /// <summary>The answer is offered only while this holds. Empty means always.</summary>
        public string condition = "";
        /// <summary>The dialogue played when this answer is picked.</summary>
        public string dialogue = "";
    }

    public sealed class LineDef
    {
        /// <summary>Empty means narration; the name tag is hidden.</summary>
        public string who = "";
        public string text = "";
        /// <summary>null keeps the current background.</summary>
        public string background;
        /// <summary>null keeps the current portrait, "" hides it.</summary>
        public string portrait;
        /// <summary>null means "normal".</summary>
        public string face;
        /// <summary>A sound played as the line appears. null or "" plays none.</summary>
        public string sfx;
        /// <summary>
        /// Music from this line to the end of the dialogue. null leaves it as it is, "" is silence:
        /// the moment the piano stops.
        /// </summary>
        public string music;
        /// <summary>
        /// The air of a place from this line on, for a scene played somewhere other than where the
        /// player stands. null leaves it as it is, "" is none.
        /// </summary>
        public string ambience;
        /// <summary>What the scene does as the line appears: one of LineFx, or "" for nothing.</summary>
        public string fx = "";
        /// <summary>"slow" lets the words come out slowly. "" is the usual pace.</summary>
        public string pace = "";

        /// <summary>Image name for the portrait on this line, or null when the line does not set one.</summary>
        public string PortraitImage =>
            string.IsNullOrEmpty(portrait) ? null : portrait + "_" + (string.IsNullOrEmpty(face) ? "normal" : face);
    }

    /// <summary>What a line of dialogue can do to the scene (the "fx" of a line).</summary>
    public static class LineFx
    {
        /// <summary>The lights stutter once.</summary>
        public const string Flicker = "flicker";
        /// <summary>The scene jolts, as when something lands.</summary>
        public const string Jolt = "jolt";
        /// <summary>The scene dims and stays dim until the dialogue ends or a line says "light".</summary>
        public const string Dark = "dark";
        /// <summary>Back to how bright the place is by itself.</summary>
        public const string Light = "light";
        /// <summary>The scene is black for this one line. Only the words are left.</summary>
        public const string Black = "black";

        public const string SlowPace = "slow";

        public static readonly string[] All = { Flicker, Jolt, Dark, Light, Black };
    }

    public sealed class ActionDef
    {
        public const string GiveEvidence = "giveEvidence";
        public const string SetFlag = "setFlag";
        public const string StartPuzzle = "startPuzzle";
        public const string StartConfront = "startConfront";
        public const string GoTo = "goTo";
        public const string PlayDialogue = "playDialogue";
        public const string EndChapter = "endChapter";
        public const string StartChat = "startChat";
        public const string ShowEnding = "showEnding";
        public const string AskQuestion = "askQuestion";

        public string type = "";
        public string id = "";
    }

    /// <summary>A talk on the office message board (chats.json).</summary>
    public sealed class ChatDef
    {
        public string id = "";
        /// <summary>What the window is called. Empty means the office message board.</summary>
        public string title = "";
        public List<ChatStep> steps = new List<ChatStep>();
        public List<ActionDef> then = new List<ActionDef>();
    }

    /// <summary>One step of a chat: a message, or a choice between answers.</summary>
    public sealed class ChatStep
    {
        public const string Me = "me";

        /// <summary>"me" for the player, "" for a line nobody typed, anything else is the sender's name.</summary>
        public string from = "";
        public string text = "";
        /// <summary>Answers to pick from. Empty for a plain message.</summary>
        public List<ChatOption> options = new List<ChatOption>();

        public bool IsChoice => options.Count > 0;
    }

    public sealed class ChatOption
    {
        /// <summary>What the player sends when this answer is picked.</summary>
        public string label = "";
        /// <summary>Flag set when this answer is picked, or "".</summary>
        public string flag = "";
        /// <summary>Messages that come back before the chat goes on.</summary>
        public List<ChatStep> reply = new List<ChatStep>();
    }

    public sealed class PuzzleDef
    {
        public const string PickOne = "pick_one";
        public const string SpotRegion = "spot_region";
        public const string OrderCards = "order_cards";
        public const string MatchPairs = "match_pairs";
        public const string FillBlanks = "fill_blanks";
        public const string EnterNumber = "enter_number";
        public const string PickPart = "pick_part";
        public const string FindDifferences = "find_differences";

        public string id = "";
        public int number;
        public string title = "";
        public string type = "";
        public string question = "";
        /// <summary>Picture the regions sit on (spot_region).</summary>
        public string image = "";
        /// <summary>Message for a wrong answer that has no message of its own.</summary>
        public string wrong = "";
        public string solved = "";
        public List<PaperDef> reference = new List<PaperDef>();
        public List<OptionDef> options = new List<OptionDef>();
        public List<RegionDef> regions = new List<RegionDef>();
        public TableDef table;
        /// <summary>The cards of an order_cards puzzle, listed in the right order.</summary>
        public List<CardDef> cards = new List<CardDef>();
        /// <summary>How the cards lie at first: positions in "cards", left to right (order_cards).</summary>
        public List<int> start = new List<int>();
        /// <summary>What belongs together in a match_pairs puzzle. Left cards are shown in this order.</summary>
        public List<PairDef> pairs = new List<PairDef>();
        /// <summary>The order the right cards are shown in, top to bottom: positions in "pairs" (match_pairs).</summary>
        public List<int> rightOrder = new List<int>();
        /// <summary>The sentences of a fill_blanks puzzle. "{0}", "{1}" mark where the blanks are.</summary>
        public List<string> lines = new List<string>();
        /// <summary>The word cards to choose from, as shown (fill_blanks).</summary>
        public List<string> words = new List<string>();
        /// <summary>The right word for each blank, by the blank's number (fill_blanks).</summary>
        public List<string> blanks = new List<string>();
        /// <summary>The number to enter (enter_number).</summary>
        public int answer;
        /// <summary>What the number is counted in, shown beside it: "kWh", "m". May be empty (enter_number).</summary>
        public string unit = "";
        /// <summary>How many digits can be entered (enter_number).</summary>
        public int digits;
        /// <summary>The sheets whose parts can be pressed (pick_part). Reference papers are in "reference".</summary>
        public List<PaperDef> papers = new List<PaperDef>();
        /// <summary>The places where the pressable picture differs from the one beside it (find_differences).</summary>
        public List<SpotDef> spots = new List<SpotDef>();
        public List<string> hints = new List<string>();
    }

    /// <summary>
    /// One difference between two pictures. Usually one place; a thing that has moved leaves two,
    /// where it was and where it is, and pressing either finds it.
    /// </summary>
    public sealed class SpotDef
    {
        /// <summary>Each is left, top, width, height as fractions of the picture that is pressed.</summary>
        public List<float[]> rects = new List<float[]>();
    }

    public sealed class PairDef
    {
        public string left = "";
        public string right = "";
    }

    public sealed class CardDef
    {
        /// <summary>What happened.</summary>
        public string title = "";
        /// <summary>The smaller line under it: the time as written, and where it was read.</summary>
        public string note = "";
    }

    public sealed class PaperDef
    {
        public string label = "";
        public string image = "";
        /// <summary>What is written on the paper. Shown by the placeholder art.</summary>
        public string text = "";
        /// <summary>The placeholder art shows the words leaning a little.</summary>
        public bool slant;
        /// <summary>Areas of this sheet that can be pressed, as fractions of its picture (pick_part).</summary>
        public List<RegionDef> parts = new List<RegionDef>();
    }

    public sealed class OptionDef
    {
        public string label = "";
        public string image = "";
        public string text = "";
        public bool slant;
        public bool correct;
        public string wrong = "";
    }

    public sealed class RegionDef
    {
        public string label = "";
        public float[] rect = new float[0];
        public bool correct;
        public string wrong = "";
    }

    public sealed class TableDef
    {
        public List<string> columns = new List<string>();
        public List<List<string>> rows = new List<List<string>>();
        public string footer = "";
    }

    public sealed class ConfrontDef
    {
        public string id = "";
        public string target = "";
        public string portrait = "";
        /// <summary>Music while questioning. "" leaves the place's music on.</summary>
        public string music = "";
        public bool optional;
        public List<StageDef> stages = new List<StageDef>();
    }

    public sealed class StageDef
    {
        public List<StatementDef> statements = new List<StatementDef>();
        public string wrongEvidence = "";
        public string win = "";
    }

    public sealed class StatementDef
    {
        public string text = "";
        public string press = "";
        /// <summary>Evidence id that exposes this statement. Empty when there is none.</summary>
        public string contradiction = "";
        /// <summary>Other evidence that exposes it just as well. The player is never told "no" for a right answer.</summary>
        public List<string> also = new List<string>();

        public bool Contradicts(string evidenceId) =>
            contradiction != "" && (contradiction == evidenceId || also.Contains(evidenceId));
    }
}
