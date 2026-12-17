namespace Game.Core
{
    /// <summary>
    /// Which music belongs to the screen the game is on. The names are file names under
    /// Assets/Game/Audio; a name with no file is silence. See docs/game-spec.md, "소리".
    /// </summary>
    public static class SoundRules
    {
        public const string TitleMusic = "bgm_title";

        // Sound effects are part of the interface, so their names are fixed here and not in the data.
        public const string SfxEvidence = "sfx_evidence";
        public const string SfxSolved = "sfx_solved";
        public const string SfxWrong = "sfx_wrong";
        public const string SfxContradiction = "sfx_contradiction";
        public const string SfxMove = "sfx_move";
        /// <summary>One of several things found on a puzzle board.</summary>
        public const string SfxFind = "sfx_find";
        /// <summary>A question left in the notebook: something is not known yet.</summary>
        public const string SfxQuestion = "sfx_question";
        /// <summary>A question answered: the player put it together.</summary>
        public const string SfxAnswer = "sfx_answer";
        /// <summary>A message arriving on the board, and one sent.</summary>
        public const string SfxMessage = "sfx_message";
        public const string SfxSend = "sfx_send";
        /// <summary>A chapter closing.</summary>
        public const string SfxChapter = "sfx_chapter";

        // The interface's own small sounds. They are played on a quieter layer of their own.
        public const string UiHover = "ui_hover";
        public const string UiClick = "ui_click";
        /// <summary>A line of dialogue read on.</summary>
        public const string UiNext = "ui_next";
        public const string UiNotebookOpen = "ui_notebook_open";
        public const string UiNotebookClose = "ui_notebook_close";
        public const string UiTab = "ui_tab";
        /// <summary>Evidence put into a question's slot, and taken out again.</summary>
        public const string UiPlace = "ui_place";
        public const string UiUnplace = "ui_unplace";
        public const string UiHint = "ui_hint";
        /// <summary>The game beginning from the title screen.</summary>
        public const string UiStart = "ui_start";

        /// <summary>
        /// The air of the place right now: the room's own quiet under the music. "" is none.
        /// The title, the closing screens and the message board have none.
        /// </summary>
        public static string AmbienceFor(GameMode mode, ChapterData data, GameState state)
        {
            if (mode == GameMode.Title || mode == GameMode.Ending || mode == GameMode.Chat) return "";
            if (data == null || state == null) return "";
            var location = data.FindLocation(state.location);
            return location != null ? location.ambience : "";
        }

        // Sounds that belong to a moment of the story are named in the data, on the line they go with
        // (sfx_knock, sfx_beep). Only the interface's own sounds are fixed here.

        /// <summary>
        /// The music to play now. "" means silence, null means leave whatever is playing.
        /// </summary>
        public static string MusicFor(GameMode mode, ChapterData data, GameState state,
            DialogueDef playing, ConfrontDef confront, EndingCardDef card)
        {
            if (mode == GameMode.Title) return TitleMusic;
            if (data == null || state == null) return null;

            if (mode == GameMode.Ending)
            {
                string music = card != null ? card.music : data.chapter.ending.music;
                return music != "" ? music : null;
            }
            if (mode == GameMode.Dialogue && playing != null && playing.music != "") return playing.music;
            // A dialogue in the middle of questioning keeps the questioning's music.
            if (confront != null && confront.music != "") return confront.music;
            // A scene dialogue named its own music: what follows it (the answers, a card) keeps that.
            if (mode == GameMode.Dialogue || mode == GameMode.Choice) return playing != null && playing.music != "" ? playing.music : PlaceMusic(data, state);
            return PlaceMusic(data, state);
        }

        static string PlaceMusic(ChapterData data, GameState state)
        {
            var location = data.FindLocation(state.location);
            return location != null && location.music != "" ? location.music : data.chapter.music;
        }
    }
}
