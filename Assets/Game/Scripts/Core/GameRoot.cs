using System;
using System.Collections.Generic;
using Game.Dialogue;
using TMPro;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Starts the game: loads the chapter, holds the game state, plays dialogues and runs
    /// the actions listed in a dialogue's "then".
    /// </summary>
    public sealed class GameRoot : MonoBehaviour
    {
        [SerializeField] ContentCatalog catalog;
        [SerializeField] string chapterId = "ch1";
        [SerializeField] DialoguePlayer dialogue;
        [SerializeField] TMP_Text chapterLabel;

        public ChapterData Data { get; private set; }
        public GameState State { get; private set; }
        public DialoguePlayer Dialogue => dialogue;

        /// <summary>True once the intro dialogue and its actions have finished.</summary>
        public bool IntroFinished { get; private set; }

        void Start() => Begin();

        public void Begin()
        {
            Data = catalog.LoadChapter(chapterId);
            foreach (string error in ChapterValidator.Validate(Data)) Debug.LogError("[데이터] " + error);

            State = new GameState { chapter = Data.chapter.id, location = Data.chapter.startLocation };
            chapterLabel.text = $"{Data.chapter.number}장 {Data.chapter.title}";
            IntroFinished = false;
            PlayDialogue(Data.chapter.intro, () => IntroFinished = true);
        }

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
            dialogue.Play(def, () => RunActions(def.then, 0, finished));
        }

        void RunActions(List<ActionDef> actions, int from, Action finished)
        {
            for (int i = from; i < actions.Count; i++)
            {
                var action = actions[i];
                switch (action.type)
                {
                    case ActionDef.GiveEvidence:
                        State.AddEvidence(action.id);
                        break;
                    case ActionDef.SetFlag:
                        State.SetFlag(action.id);
                        break;
                    case ActionDef.PlayDialogue:
                        int next = i + 1;
                        PlayDialogue(action.id, () => RunActions(actions, next, finished));
                        return;
                    default:
                        // startPuzzle, startConfront, goTo, endChapter arrive in later milestones.
                        Debug.Log($"[Game] 아직 만들지 않은 동작: {action.type} {action.id}");
                        break;
                }
            }
            finished?.Invoke();
        }
    }
}
