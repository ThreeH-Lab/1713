using UnityEngine;

namespace Game.UI
{
    /// <summary>Fixed interface wording. Story text lives in the JSON data, not here.</summary>
    public static class UiText
    {
        public const string SoundOn = "소리 켬";
        public const string SoundOff = "소리 끔";

        public const string ExplorePrompt = "조사할 곳을 누른다. 다른 곳으로 가려면 이동을 누른다.";
        /// <summary>The explore prompt while a core question could be answered with what is in hand.</summary>
        public const string ExploreCanAnswer = "수첩의 물음에 답할 수 있다. 수첩을 연다.";
        public const string MovePrompt = "어디로 갈까?";
        public const string Move = "이동";
        public const string FloorOutside = "밖";

        public const string Notebook = "수첩";
        /// <summary>{0} is the number of pieces of evidence.</summary>
        public const string NotebookButton = "수첩 {0}";
        public const string NotebookClose = "닫기";
        public const string NotebookEmpty = "아직 적은 것이 없다.";
        /// <summary>{0} is the evidence name.</summary>
        public const string EvidenceAdded = "수첩에 적었다: {0}";

        /// <summary>{0} is the puzzle number.</summary>
        public const string PuzzleNumber = "퍼즐 {0:00}";
        public const string Hint = "힌트";
        /// <summary>{0} is the hint sentence.</summary>
        public const string HintLine = "힌트: {0}";
        /// <summary>Used only when the data gives no sentence for a wrong answer.</summary>
        public const string PuzzleWrong = "아니다. 다시 본다.";
        /// <summary>Button that hands in the answer of a puzzle the player arranges.</summary>
        public const string Confirm = "확인";
        /// <summary>Leaves a puzzle for now. It opens again from the same place.</summary>
        public const string Later = "나중에 푼다";
        /// <summary>Takes back the last digit on the number pad.</summary>
        public const string Erase = "지움";
        /// <summary>Said when one difference is found and more are left. How many is not said.</summary>
        public const string DifferenceFound = "찾았다. 다른 곳이 더 있다.";

        /// <summary>{0} is who is being questioned, {1} the statement's number, {2} how many there are.</summary>
        public const string StatementTag = "{0}의 말 {1}/{2}";
        public const string Previous = "이전";
        public const string Next = "다음";
        public const string PressStatement = "캐묻는다";
        public const string PresentEvidence = "증거 제시";
        public const string StopAsking = "그만 묻는다";
        /// <summary>Button on an evidence card while questioning someone.</summary>
        public const string Present = "제시";
        public const string TabEvidence = "증거";
        public const string TabQuestions = "물음";
        /// <summary>{0} is the question.</summary>
        public const string QuestionAdded = "수첩에 물음을 적었다: {0}";
        /// <summary>{0} is the question.</summary>
        public const string QuestionAnswered = "물음에 답했다: {0}";
        public const string QuestionsHint = "물음을 눌러 증거를 꽂고 답한다.";
        /// <summary>On the questions page while something else is going on.</summary>
        public const string QuestionsLookOnly = "지금은 볼 수만 있다.";
        public const string QuestionPick = "이 물음에 맞는 증거를 꽂는다.";
        /// <summary>Used only when the data gives no sentence for a wrong piece of evidence.</summary>
        public const string QuestionWrong = "맞지 않는 증거가 있다. 다시 본다.";
        /// <summary>Buttons on an evidence card while a question is being answered.</summary>
        public const string Place = "꽂기";
        public const string Unplace = "빼기";
        public const string Answer = "답한다";
        /// <summary>Button on an open question card: go and answer this one.</summary>
        public const string AnswerThis = "답하기";
        public const string Back = "돌아간다";
        /// <summary>Heads the questions left open in earlier chapters.</summary>
        public const string PastQuestions = "지난 물음";
        /// <summary>Heads the open questions on the chapter's closing screen.</summary>
        public const string OpenQuestions = "남은 물음";
        public const string PreviewTitle = "예고";
        /// <summary>Written in red pen beside a statement the evidence contradicts.</summary>
        public const string ContradictionNote = "앞뒤가 맞지 않는다";

        /// <summary>Shown in the dialogue box while the player picks an answer at the end of a dialogue.</summary>
        public const string ChoicePrompt = "어느 쪽으로 할지 고른다.";

        public const string ChatTitle = "사내 익명 게시판";
        public const string ChatPrompt = "화면을 누르면 다음 메시지가 나온다.";
        public const string ChatChoose = "보낼 말을 고른다.";
        /// <summary>What the player's own messages are signed with.</summary>
        public const string ChatMe = "나";

        public const string GameTitle = "1713호";
        public const string NewGame = "처음부터";
        public const string ContinueGame = "이어하기";
        /// <summary>{0} is the evidence in the notebook, {1} how much the chapter has.</summary>
        public const string EndingEvidence = "수첩에 남은 증거 {0}/{1}";
        public const string BackToTitle = "제목으로";
        public const string NextChapter = "다음 장으로";
    }

    public static class UiUtil
    {
        /// <summary>Removes an object now, in play mode and in the editor alike.</summary>
        public static void Kill(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }
    }
}
