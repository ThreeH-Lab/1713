# 수첩의 물음 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 수첩에 "물음"을 만들어 플레이어가 증거를 꽂아 답하게 하고, 1장의 17층 복도를 핵심 물음의 답으로 열며, 지금의 단서 잇기를 덤 물음으로 옮긴다.

**Architecture:** 물음은 장 폴더의 `questions.json`에서 읽는 데이터다. 생겼는지와 답했는지는 플래그(`asked_<id>`, `answered_<id>`)로만 남기므로 조건식, 장소 잠금, 저장이 지금 틀 그대로 쓰인다. 규칙은 화면 없는 `QuestionRules`에 두고, `GameRoot`가 흐름을 잡고, `NotebookView`가 두 쪽(증거, 물음)을 보여 준다.

**Tech Stack:** Unity 6000.6.11f1, C#, uGUI + TextMeshPro, NUnit EditMode 테스트. 외부 패키지를 넣지 않는다.

**Spec:** `docs/superpowers/specs/2026-12-16-notebook-questions-design.md`. 이 계획과 함께 읽는다. `CLAUDE.md`와 `docs/game-spec.md`도 읽는다.

## Global Constraints

- 숫자 게이지, 점수, 맞힌 개수를 화면에 보이지 않는다. 수첩 버튼의 새 물음 표시는 숫자 없는 점이다.
- 화면의 모든 글은 한국어다. 고정 문구는 `UiText`에, 이야기 문구는 JSON에 둔다. 코드에 대사를 넣지 않는다.
- 틀려도 불이익이 없다. 횟수 제한이 없다. 모든 물음에 힌트가 하나 이상 있다.
- 조작은 누르기 한 가지다. 끌어 놓기를 만들지 않는다.
- 답의 증거는 2~3개다. 꽂는 순서는 따지지 않는다.
- 새 증거를 만들지 않는다. 스토리 사실을 새로 만들지 않는다. 이 계획에 적힌 문장 밖의 대사가 필요해지면 멈추고 사용자에게 묻는다.
- 물음을 추가하는 데 C# 수정이 필요 없어야 한다.
- 장면(`Assets/Game/Scenes/Game.unity`)은 손으로 고치지 않는다. `Assets/Game/Editor/GameSceneBuilder.cs`를 고치고 메뉴 `Tools > 1713 > Build Game Scene`의 메서드로 다시 만든다.
- UI는 "야간 사옥" 규칙(game-spec 5절)을 따른다. 빨간 펜 답은 `ContradictionMark`가 쓰는 빨간색과 같은 색이다.
- 커밋 메시지는 저장소의 방식대로 한국어 한 줄로 쓴다.

**테스트 돌리는 법:** Unity 에디터에서 이 폴더를 열고 있으면 Test Runner(EditMode)로 돌린다. 명령줄로는 아래와 같다. Unity 경로는 Unity Hub의 설치 위치에서 확인한다. 같은 프로젝트 폴더를 에디터가 열고 있으면 명령줄 실행이 거부된다.

```
"C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter <테스트 클래스 이름> -testResults Temp/results.xml -logFile Temp/test.log
```

돌리지 못했으면 못 했다고 사용자에게 말한다(`CLAUDE.md`의 작업 방식).

## Review Focus

1. **한 대화가 증거와 물음을 함께 준다**(서랍: 쪽지 + 물음). 알림 둘 다 읽을 수 있어야 한다. 지금 `Toast.Show`는 앞의 글을 덮어쓴다. → Task 3.
2. **물음이 없던 때의 저장 파일로 이어한다.** 17층을 열 방법이 없는 상태가 되면 안 된다. "이어하기"가 눌리지 않고 "처음부터"는 되어야 한다. → Task 3.
3. **가진 증거가 빈자리보다 적다 / 답하다가 수첩을 닫는다 / 이미 답한 물음을 다시 누른다.** 어느 경우에도 멈추거나 플래그가 잘못 서지 않아야 한다. → Task 5.
4. **앞 장의 덤 물음을 뒤 장에서 답한다.** 뒤 장에는 앞 장의 대화가 없다. 물음 안에 적힌 장면이 그대로 나와야 한다. → Task 5.
5. **틀린 증거의 반응이 장면일 때.** 수첩이 닫히고 장면이 나온 뒤 조사 화면으로 돌아와야 하고, 다시 물음을 열 수 있어야 한다. → Task 5.

## 파일 구조

| 파일 | 하는 일 | 작업 |
|---|---|---|
| `Assets/Game/Scripts/Core/Models.cs` | `QuestionDef`, `QuestionReactionDef`, `ActionDef.AskQuestion` | 1 |
| `Assets/Game/Scripts/Core/ChapterData.cs` | `questions.json` 읽기, 앞 장의 물음 싣기 | 1 |
| `Assets/Game/Scripts/Core/ContentCatalog.cs`, `Assets/Game/Editor/ContentCatalogBuilder.cs` | 목록에 `questions` 넣기 | 1 |
| `Assets/Game/Scripts/Core/QuestionRules.cs` (새 파일) | 화면 없는 규칙 | 1 |
| `Assets/Game/Scripts/Core/ChapterValidator.cs` | 물음 검증, 도달 검사 | 2 |
| `Assets/Game/Scripts/Core/SaveStore.cs`, `GameState.cs`, `UI/Toast.cs` | 저장 판 번호, 본 표시 지우기, 알림 쌓기 | 3 |
| `Assets/Game/Data/ch1/questions.json` (새 파일), `ch1/dialogues.json` | 1장의 물음 셋 | 4 |
| `Assets/Game/Scripts/Notebook/QuestionCard.cs` (새 파일), `NotebookView.cs`, `UI/EndingScreen.cs`, `UI/UiText.cs`, `Core/GameRoot.cs`, `Editor/GameSceneBuilder.cs` | 물음 쪽, 답하는 흐름, 마무리 화면 | 5 |
| `Assets/Game/Data/ch1/*.json` | 17층 잠금, 결론 문장, 다시 가 본 곳 | 6 |
| `Assets/Game/Data/ch2~ch5/questions.json` (새 파일), `links.json` 삭제, `LinkRules.cs` 삭제 | 잇기 옮기기 | 7 |
| `docs/game-spec.md`, `docs/chapter-1.md`, `docs/milestones.md` | 문서 | 8 |

---

### Task 1: 물음 데이터와 규칙

**Files:**
- Modify: `Assets/Game/Scripts/Core/Models.cs`, `Assets/Game/Scripts/Core/ChapterData.cs`, `Assets/Game/Scripts/Core/ContentCatalog.cs`, `Assets/Game/Editor/ContentCatalogBuilder.cs`
- Create: `Assets/Game/Scripts/Core/QuestionRules.cs`
- Test: `Assets/Tests/EditMode/QuestionRulesTests.cs` (새 파일. `PuzzleRulesTests.cs`처럼 장면 없이 돈다)

**Interfaces:**
- Produces:

```csharp
// Models.cs
public sealed class QuestionDef {
    public string id = "", text = "", note = "", wrong = "";
    public bool core;
    public List<string> answer = new List<string>();
    public List<string> hints = new List<string>();
    public List<QuestionReactionDef> reactions = new List<QuestionReactionDef>();
    public DialogueDef scene = new DialogueDef();   // "lines" and "then" of the question itself
}
public sealed class QuestionReactionDef {
    public string evidence = "", text = "";
    public DialogueDef scene = new DialogueDef();   // empty lines: the reaction is the one line in "text"
    public bool IsScene => scene.lines.Count > 0;
}
// ActionDef
public const string AskQuestion = "askQuestion";

// ChapterData
public List<QuestionDef> questions;          // this chapter's
public List<QuestionDef> carriedQuestions;   // earlier chapters', oldest first; filled by ContentCatalog
public IEnumerable<QuestionDef> AllQuestions // carried first, then this chapter's
public QuestionDef FindQuestion(string id)   // searches AllQuestions
// ChapterFiles.questions (string), ChapterLoader.ParseQuestionsFile(string text) -> List<QuestionDef>

// QuestionRules.cs (static, namespace Game.Core)
public static string AskedFlag(string id)     // "asked_" + id
public static string AnsweredFlag(string id)  // "answered_" + id
public static string SeenFlag(string id)      // "qseen_" + id
public static bool IsAsked(GameState s, QuestionDef q)
public static bool IsAnswered(GameState s, QuestionDef q)
public static bool IsPast(ChapterData d, QuestionDef q)             // q is one of d.carriedQuestions
public static List<QuestionDef> Open(ChapterData d, GameState s)    // asked, not answered: this chapter's in data order, then past ones
public static List<QuestionDef> Answered(ChapterData d, GameState s)// in AllQuestions order
public static bool HasUnseen(ChapterData d, GameState s)            // an asked question without its SeenFlag
/// null when every placed id is in q.answer and placed.Count == q.answer.Count; otherwise the first placed id that is not in q.answer.
public static string FirstWrong(QuestionDef q, IReadOnlyList<string> placed)
public static QuestionReactionDef ReactionFor(QuestionDef q, string evidenceId) // or null
public static string Hint(QuestionDef q, int shown)   // cycles like PuzzleRules.Hint; "" when there are none
/// Keys (GameState.HotspotKey) of this chapter's hotspots with a reaction whose condition has the non-negated term flag:answered_<q.id>.
public static List<string> HotspotsWaitingFor(ChapterData d, QuestionDef q)
```

`questions.json`의 형식은 Spec의 "데이터" 절과 같다. 장면의 대화 id는 `"q_" + id`, 반응 장면은 `"q_" + id + "_" + evidence`로 붙인다(`ParseLinksFile`이 `"link_" + id`로 붙이는 것과 같은 방식으로 `ParseDialogue`에 넘긴다). 파일이 없으면 빈 목록이다.

- [ ] **Step 1: 실패하는 테스트를 쓴다**

`QuestionRulesTests.cs`. 데이터는 `ChapterLoader.Parse(new ChapterFiles{...})`에 테스트 안의 짧은 JSON 문자열을 넣어 만든다(필수 파일 넷은 최소 내용으로).

```csharp
const string Questions = @"[
 { ""id"": ""room"", ""text"": ""무엇이 있나"", ""core"": true, ""answer"": [""a"", ""b"", ""c""],
   ""note"": ""답"", ""hints"": [""하나"", ""둘""], ""wrong"": ""아니다"",
   ""reactions"": [ { ""evidence"": ""d"", ""text"": ""d는 아니다"" },
                    { ""evidence"": ""e"", ""lines"": [ { ""who"": """", ""text"": ""장면"" } ],
                      ""then"": [ { ""do"": ""askQuestion"", ""id"": ""side"" } ] } ],
   ""lines"": [ { ""who"": """", ""text"": ""맞았다"" } ] },
 { ""id"": ""side"", ""text"": ""덤"", ""answer"": [""a"", ""d""], ""note"": ""n"", ""hints"": [""h""],
   ""lines"": [ { ""who"": """", ""text"": ""x"" } ] } ]";

[Test] public void ParsesAQuestion()            // room: core true, answer a,b,c, 2 hints, 2 reactions; reactions[1].IsScene; scene.id == "q_room"; reactions[1].scene.then[0].type == ActionDef.AskQuestion
[Test] public void MissingFileMeansNoQuestions()// files.questions = null -> data.questions.Count == 0
[Test] public void OrderOfPlacingDoesNotMatter()// FirstWrong(room, [c,a,b]) == null
[Test] public void FirstWrongNamesTheOneThatDoesNotFit() // FirstWrong(room, [a,d,b]) == "d"
[Test] public void TooFewIsNotAnAnswer()        // FirstWrong(room, [a,b]) != null
[Test] public void OpenListsOnlyAskedAndUnanswered() // nothing asked -> empty; set asked_room -> [room]; set answered_room -> empty, Answered == [room]
[Test] public void PastQuestionsComeLast()      // data.carriedQuestions = [old], both asked -> Open == [room, old]; IsPast(old)
[Test] public void HintsGoRound()               // Hint(room,0)=="하나", (room,1)=="둘", (room,2)=="하나"
[Test] public void UnseenUntilItsFlagIsSet()    // asked_room -> HasUnseen true; qseen_room -> false
[Test] public void FindsHotspotsThatWaitForAnAnswer() // a location "desk" with hotspot "next" whose first reaction has "if": "flag:answered_room" -> ["desk.next"]; "!flag:answered_room" does not count
```

- [ ] **Step 2: 테스트가 컴파일되지 않아 실패하는 것을 확인한다** (`-testFilter QuestionRulesTests`)

- [ ] **Step 3: 위 Interfaces대로 구현한다**

`ContentCatalog.Chapter`에 `public TextAsset questions;`를 넣고, `LoadChapter`에서 앞 장의 증거와 잇기를 싣는 자리에 물음도 같은 방식(장 번호 순)으로 `carriedQuestions`에 싣는다. `ContentCatalogBuilder`는 `links`를 다루는 두 곳(52행, 106행 근처)에 `questions`를 같은 모양으로 넣는다.

- [ ] **Step 4: 테스트가 통과하는 것을 확인한다.** 기존 테스트 전체도 돌려 깨진 것이 없는지 본다.

- [ ] **Step 5: 커밋** `물음: 데이터 형식과 규칙`

---

### Task 2: 물음 검증

**Files:**
- Modify: `Assets/Game/Scripts/Core/ChapterValidator.cs`
- Test: `Assets/Tests/EditMode/QuestionDataTests.cs` (새 파일)

**Interfaces:**
- Consumes: Task 1의 `QuestionDef`, `ChapterData.questions/carriedQuestions/AllQuestions`, `QuestionRules.AskedFlag/AnsweredFlag`, `ActionDef.AskQuestion`
- Produces: `ChapterValidator.Validate`가 아래 오류를 낸다. 문구는 모두 `questions.json <id>:`로 시작한다(테스트가 이 머리말로 찾는다).

검증 규칙:

1. `ActionTypes`에 `askQuestion`을 넣는다. 대화, 채팅, 물음 장면의 `then`에 있는 `askQuestion`의 id가 `AllQuestions`에 없으면 오류.
2. `CheckQuestions()`(이 장의 `d.questions`만): id가 비었거나 겹침(앞 장의 물음과도) / `text`, `note` 비어 있음 / `hints` 없음 / `scene.lines` 없음 / `answer`가 2개 미만이거나 3개 초과이거나 같은 증거가 두 번 / `answer`, `reactions`의 증거 id가 `evidenceIds`에 없음(단, 덤 물음의 `answer`는 뒤 장의 증거일 수 있으므로 **핵심 물음만** 이 장의 증거와 `requires`로 제한한다. 덤 물음의 모르는 증거 id는 여기서 잡지 않고 Task 7의 전체 장 테스트가 잡는다) / 반응의 증거가 그 물음의 `answer`에 들어 있음 / 반응에 `text`도 장면도 없음 / 덤 물음(`core == false`)과 그 반응의 `then`에 `askQuestion`, `setFlag` 말고 다른 동작 / 장면에 `choices`.
3. `CheckFlags`: 이 장과 앞 장의 모든 물음에 대해 `asked_<id>`, `answered_<id>`를 아는 플래그로 넣는다. 물음과 반응의 `then`에 있는 `setFlag`도 넣는다. 조건식이 없는 물음의 `answered_…`를 쓰면 지금의 "설정하는 곳이 없다" 오류가 그대로 잡는다.
4. `Simulate`:
   - `Act`의 `AskQuestion`: `r.flags.Add(AskedFlag(id))`.
   - `withMaybe`가 참이면 앞 장 물음의 `asked_…`와 `answered_…`를 처음부터 넣는다(앞 장에서 답했을 수도, 안 했을 수도 있다).
   - 반복 안에서, 이 장의 물음마다: `asked_…`가 있고 `answer`가 모두 `r.evidence`에 있으며 (`core`이거나 `skipOptionalConfronts`가 거짓)이면 `answered_…`를 넣고 장면의 `then`을 `Act`한다. `asked_…`가 있으면, 가진 증거에 딸린 반응 장면의 `then`도 `Act`한다(덤 건너뛰기일 때는 하지 않는다).
   - 인자 이름 `skipOptionalConfronts`를 `skipOptional`로 바꾼다. 이제 추궁과 덤 물음 둘 다를 뜻한다.
5. `CheckReachability`:
   - 이 장의 물음 중 `Simulate(false, null, true)`에 `asked_…`가 없는 것: `questions.json <id>: 띄우는 곳이 없다.`
   - 핵심 물음 중 `Simulate(true, null, false)`에 `answered_…`가 없는 것: `questions.json <id>: 핵심 물음인데 선택 사항을 건너뛰면 답할 수 없다.`
   - 셋째 검사의 오류 문구를 `선택 사항(추궁, 덤 물음)을 하지 않으면 이 장을 끝낼 수 없다.`로 바꾼다. 이 문구를 찾는 기존 테스트가 있으면 함께 고친다.

- [ ] **Step 1: 실패하는 테스트를 쓴다**

`QuestionDataTests.cs`. `ChapterLoader.LoadFolder(ch1)`로 읽은 데이터에 `QuestionDef`를 코드로 더해 가며 본다(`LinkSceneTests.LinkToEvidenceOfAnotherChapterIsCaught`와 같은 방식). 도우미 `QuestionDef Good(string id)`는 `core = false`, `answer = [memo, order]`, 힌트 하나, 장면 한 줄을 가진 물음을 만들고, `Ask(data, id)`는 `intro` 대화의 `then`에 `askQuestion`을 더한다.

```csharp
[Test] public void AGoodQuestionPasses()                 // Good + Ask -> no error containing "questions.json"
[Test] public void QuestionNobodyAsksIsCaught()          // Good without Ask -> "questions.json x: 띄우는 곳이 없다."
[Test] public void AskingAnUnknownQuestionIsCaught()     // askQuestion id "nope"
[Test] public void OneEvidenceAnswerIsCaught()           // answer = [memo]
[Test] public void FourEvidenceAnswerIsCaught()
[Test] public void QuestionWithoutAHintIsCaught()
[Test] public void ReactionToAnAnswerEvidenceIsCaught()  // reaction.evidence = "memo"
[Test] public void SideQuestionMayNotGiveEvidence()      // scene.then = giveEvidence -> caught; setFlag -> passes
[Test] public void CoreQuestionMayNotNeedAnOptionalConfront() // core, answer = [note, talk] -> "핵심 물음인데"
[Test] public void LockedPlaceCanWaitForACoreAnswer()    // core answer [note, power, plan], asked in intro, corr.unlock = "flag:answered_x" -> no errors at all
[Test] public void LockedPlaceMayNotWaitForASideAnswer() // same but core = false -> "선택 사항(추궁, 덤 물음)을 하지 않으면"
[Test] public void ConditionOnAnUnknownAnswerIsCaught()  // corr.unlock = "flag:answered_nope" -> "설정하는 곳이 없다"
[Test] public void EarlierQuestionsCountAsMaybe()        // data.carriedQuestions = [old]; a hotspot reaction "if": "flag:answered_old" -> no "설정하는 곳이 없다"; a location unlock on it -> "mayHave" error (cannot finish without it)
```

- [ ] **Step 2: 실패를 확인한다** (`-testFilter QuestionDataTests`)
- [ ] **Step 3: 위 규칙대로 `ChapterValidator`를 고친다**
- [ ] **Step 4: 통과를 확인한다.** `ChapterDataTests`를 포함해 전체를 돌린다.
- [ ] **Step 5: 커밋** `물음: 데이터 검증`

---

### Task 3: 저장 판 번호, 본 표시 지우기, 알림 쌓기

**Files:**
- Modify: `Assets/Game/Scripts/Core/GameState.cs`, `Assets/Game/Scripts/Core/SaveStore.cs`, `Assets/Game/Scripts/UI/Toast.cs`
- Test: `Assets/Tests/EditMode/SaveSceneTests.cs`(더하기), `Assets/Tests/EditMode/NotebookSceneTests.cs`(더하기)

**Interfaces:**
- Produces:
  - `GameState.version` (`public int version;` 기본값 0. 초기값을 주지 않는다. `JsonUtility`는 파일에 없는 칸을 초기값으로 채우므로, 초기값이 지금 번호면 예전 파일이 통과해 버린다)
  - `SaveStore.Version = 2` (`public const int`). `Save`는 쓰기 전에 `state.version = Version`으로 맞춘다. `Load`는 `state.version != Version`이면 `null`을 돌려준다.
  - `GameState.Unsee(string locationId, string hotspotId)`: 본 표시를 지운다. 없으면 아무 일도 없다.
  - `Toast.Show(text)`: 알림이 보이는 중에 다시 불리면 앞의 글 아래에 새 줄로 붙이고 시간을 다시 센다. 보이지 않을 때는 지금과 같다. `ShownCount`는 불릴 때마다 오른다.

- [ ] **Step 1: 실패하는 테스트를 쓴다**

```csharp
// SaveSceneTests
[Test] public void SaveFromBeforeQuestionsIsNotContinued()
// PressToEnd(); press hotspot "memo"; PressToEnd()  -> a save exists.
// Rewrite the test save file with its "version" line removed (read text, parse with JsonUtility into GameState, set version = 0, write JsonUtility.ToJson).
// RestartGame(); Assert root.CanContinue is false; root.NewGame(); Assert root.Mode == GameMode.Dialogue.
[Test] public void ASaveWrittenNowIsContinued()   // same without the rewrite -> CanContinue true

// NotebookSceneTests
[Test] public void TwoNoticesAtOnceAreBothReadable()
// root.Toast.Show("가"); root.Toast.Show("나"); Assert root.Toast.Text == "가\n나"; root.Toast.Hide(); root.Toast.Show("다"); Assert Text == "다".
[Test] public void UnseeingAHotspotBrightensItAgain()
// PressToEnd(); press "next"; PressToEnd(); root.State.Unsee("desk", "next"); root.ShowExplore();
// Assert root.Explore.Buttons.First(b => b.Id == "next").Seen is false.
```

- [ ] **Step 2: 실패를 확인한다**
- [ ] **Step 3: 구현한다**
- [ ] **Step 4: 통과를 확인한다.** `SaveSceneTests`, `ChapterChainSceneTests` 전체가 여전히 통과해야 한다.
- [ ] **Step 5: 커밋** `저장에 판 번호를 두고, 알림이 겹치면 쌓는다`

---

### Task 4: 1장의 물음 셋

아직 아무것도 잠그지 않는다. 물음이 생기기만 한다. 17층의 잠금은 Task 6에서 바꾼다.

**Files:**
- Create: `Assets/Game/Data/ch1/questions.json`
- Modify: `Assets/Game/Data/ch1/dialogues.json`
- Test: `Assets/Tests/EditMode/ChapterDataTests.cs`(지금도 모든 장을 검증한다. 더할 것은 아래 하나)

**Interfaces:**
- Consumes: Task 1, 2
- Produces: 물음 id `corridor`(핵심), `hand`(덤), `former`(덤). Task 5와 6의 테스트가 이 id와 아래 문장을 쓴다.

- [ ] **Step 1: 실패하는 테스트를 쓴다**

```csharp
[Test] public void ChapterOneAsksItsThreeQuestions()
// data = LoadFolder(ch1); ids == ["corridor", "hand", "former"]; corridor.core, answer equivalent to [note, power, plan];
// hand.answer equivalent to [order, memo]; former.answer equivalent to [note, talk];
// Validate(data) has no error containing "questions.json".
```

- [ ] **Step 2: 실패를 확인한다**

- [ ] **Step 3: `questions.json`을 쓴다.** 문장은 아래 그대로다.

| id | text | answer | note |
|---|---|---|---|
| `corridor` | 17층 복도 끝에는 무엇이 있나 | `note`, `power`, `plan` | 벽을 두드리라는 쪽지, 남는 전기 380kWh, 3m 두께의 벽. 셋 다 17층 복도 끝을 가리킨다. 그 벽 안에 방이 하나 더 있고, 그 방은 지금도 전기를 쓴다. |
| `hand` | 회장의 것이 아닌 글씨. 어디서 또 봤나 | `order`, `memo` | (지금 `links.json`의 `hand`의 `note` 그대로) |
| `former` | 전에 이 자리를 쓰던 사람은 어떻게 됐나 | `note`, `talk` | 전에 이 자리를 쓰던 사람도 지시서 글씨를 물었고, 석 달 뒤 회사를 나갔다. |

`corridor`:
- `hints`: "복도 끝을 가리키는 것이 세 가지 있다. 글 하나, 숫자 하나, 그림 하나." / "누군가 남긴 말, 남는 전기, 두꺼운 벽."
- `wrong`: "이것은 17층 복도 끝과 이어지지 않는다."
- `reactions`(모두 `text`): `memo` "환영 메모는 12층 내 책상의 일이다. 17층과는 닿지 않는다." / `order` "지시서의 글씨는 이상하다. 하지만 복도 끝을 가리키지는 않는다." / `talk` "사수는 전임자 이야기를 했다. 복도 끝을 가리킨 것은 그 사람이 남긴 다른 것이다."
- `lines`: (지문) "쪽지와 전력 명세와 평면도를 나란히 놓는다." / 한서진 "전기는 방 하나만큼 남고, 벽은 방 하나만큼 두껍다." / 한서진 "둘 다 복도 끝이다. 그리고 전에 이 자리를 쓰던 사람은 그 벽을 두드려 보라고 적었다." / 한서진 "…비어 있는 방이라면 전기를 쓸 리가 없다." / 한서진 "직접 가 보자."

`hand`:
- `hints`: "내 책상에서 처음 본 것을 다시 본다."
- `wrong`: "이 둘은 같은 글씨가 아니다."
- `lines`: 지금 `links.json`의 `hand`의 `lines` 그대로.

`former`:
- `hints`: "그 사람을 아는 누군가에게 물어야 한다. 12층에 있다."
- `wrong`: "이것으로는 그 사람이 어떻게 됐는지 알 수 없다."
- `lines`: (지문) "쪽지를 다시 편다." / 한서진 "이 쪽지를 쓴 사람도 지시서 글씨를 물었다. 그리고 석 달 뒤에 나갔다." / 한서진 "나는 지금 그 사람이 앉던 자리에 앉아 있다."

- [ ] **Step 4: `dialogues.json`의 세 대화 `then`에 `askQuestion`을 더한다.** 도입 대화(`chapter.json`의 `intro`가 가리키는 것)에 `corridor`, 퍼즐 01의 `solved` 대화에 `hand`(`giveEvidence` 뒤), 서랍의 대화(증거 `note`를 주는 것)에 `former`(`giveEvidence` 뒤).

- [ ] **Step 5: 통과를 확인한다.** 전체 테스트를 돌린다. `ContentCatalog.asset`이 `questions`를 싣고 다시 만들어졌는지 본다(에디터가 자동으로 한다. 명령줄에서는 테스트 실행이 임포트를 일으킨다).

- [ ] **Step 6: 커밋** `1장: 물음 셋`

---

### Task 5: 수첩의 물음 쪽과 답하는 흐름

**Files:**
- Create: `Assets/Game/Scripts/Notebook/QuestionCard.cs`
- Modify: `Assets/Game/Scripts/Notebook/NotebookView.cs`, `Assets/Game/Scripts/UI/EndingScreen.cs`, `Assets/Game/Scripts/UI/UiText.cs`, `Assets/Game/Scripts/Core/GameRoot.cs`, `Assets/Game/Editor/GameSceneBuilder.cs`
- Test: `Assets/Tests/EditMode/QuestionSceneTests.cs` (새 파일, `SceneTestBase`를 잇는다), `Assets/Tests/EditMode/SceneTestBase.cs`(도우미 하나)

**Interfaces:**
- Consumes: Task 1의 `QuestionRules`, Task 3의 `GameState.Unsee`와 `Toast`, Task 4의 1장 물음
- Produces:

```csharp
// UiText
public const string TabEvidence = "증거";
public const string TabQuestions = "물음";
public const string QuestionAdded = "수첩에 물음을 적었다: {0}";
public const string QuestionAnswered = "물음에 답했다: {0}";
public const string QuestionsEmpty = "아직 적은 물음이 없다.";
public const string QuestionsHint = "물음을 눌러 증거를 꽂고 답한다.";
public const string QuestionsLookOnly = "지금은 볼 수만 있다.";
public const string QuestionPick = "이 물음에 맞는 증거를 꽂는다.";
public const string QuestionWrong = "맞지 않는 증거가 있다. 다시 본다.";
public const string Place = "꽂기";
public const string Unplace = "빼기";
public const string Answer = "답한다";
public const string Back = "돌아간다";
public const string PastQuestions = "지난 물음";
public const string OpenQuestions = "남은 물음";

// NotebookView
public enum NotebookPage { Evidence, Questions, Answering }
public NotebookPage Page { get; }
public IReadOnlyList<QuestionCard> Questions { get; }   // as listed: open ones of this chapter, past open ones, then answered
public bool UnseenMark { get; }                         // the dot on the status bar button
public void SetUnseen(bool on)
public IReadOnlyList<string> SlotLabels { get; }        // Answering page: evidence name per slot, "" for an empty one
public bool AnswerEnabled { get; }

// QuestionCard
public string Id, Text; public bool Answered, Past;
public IReadOnlyList<string> Slots;   // open: "" per needed evidence; answered: the evidence names
public string Note;                   // red-pen answer, "" while open

// EndingScreen
public void Show(string title, string body, string count, IEnumerable<string> evidenceNames, string button,
                 IEnumerable<string> openQuestions = null)
public string Questions { get; }      // "" when there are none; otherwise UiText.OpenQuestions + one question per line

// GameRoot
public QuestionDef CurrentQuestion { get; }             // the one being answered, or null
public IReadOnlyList<string> Placed { get; }
public bool CanAnswer { get; }                          // every slot filled
public void AskQuestion(string id)
public void ShowNotebookQuestions()                     // the questions page; sets every asked question's SeenFlag and clears the dot
public void ShowNotebookEvidence()
public void OpenQuestion(string id)
public void PlaceEvidence(string evidenceId)            // puts it in the first empty slot; pressed again, takes it out
public void ShowQuestionHint()
public void AnswerQuestion()
public void CloseQuestion()                             // back to the questions page, slots emptied
```

흐름의 규칙(Spec "답한다" 절):

- `RunActions`의 `AskQuestion`: `AskQuestion(id)`를 부르고 다음 동작으로 간다. 이미 생긴 물음이면 아무 일도 없다. 새 물음이면 `asked_…`를 세우고 `toast.Show(QuestionAdded)`, `notebook.SetUnseen(true)`.
- `OpenNotebook()`은 지금처럼 증거 쪽을 연다. 이 작업에서는 잇기를 건드리지 않는다(Task 7에서 없앤다).
- `OpenQuestion`은 `Mode == Explore`이고 수첩이 물음 쪽이며 그 물음이 열려 있을(`Open`에 있을) 때만 듣는다. 다른 화면에서는 물음 쪽의 안내가 `QuestionsLookOnly`이고 눌러도 아무 일이 없다.
- `PlaceEvidence`는 가진 증거만 받는다. 빈자리가 없으면 새 증거를 받지 않는다.
- `AnswerQuestion`은 `CanAnswer`일 때만 듣는다.
  - 맞으면: `answered_…`를 세우고, `QuestionRules.HotspotsWaitingFor`의 본 표시를 `Unsee`로 지우고, `SfxSolved`, `impact.Play(0.5f)`, 수첩을 닫고, `toast.Show(QuestionAnswered)`, `Play(q.scene, ShowExplore)`.
  - 틀리면: `SfxWrong`. `FirstWrong`의 증거에 대한 반응을 찾는다. 반응이 장면이면 수첩을 닫고 `Play(reaction.scene, ShowExplore)`. 아니면 수첩의 안내(`SetHint`)에 `reaction.text`, 없으면 `q.wrong`, 그것도 없으면 `UiText.QuestionWrong`을 보이고 꽂은 것은 그대로 둔다.
- 수첩을 닫으면(`CloseNotebook`, 다른 화면으로 넘어감) `CurrentQuestion`과 `Placed`가 비워진다.
- `ResetScreens()`와 `ContinueGame()` 뒤에 `notebook.SetUnseen(QuestionRules.HasUnseen(Data, State))`.
- `EndChapter()`는 `ending.Show`에 `QuestionRules.Open(Data, State).Select(q => q.text)`를 넘긴다. 결말 카드와 예고는 넘기지 않는다.

화면(만드는 사람에게 맡기는 것, Spec의 그림 참고): 수첩 제목 줄에 `TabEvidence`와 `TabQuestions` 버튼 둘을 두고 `GameRoot.ShowNotebookEvidence/ShowNotebookQuestions`에 잇는다. 물음 쪽은 카드 목록(한 줄에 하나)이다. 답하는 쪽은 위에 물음과 빈자리, 아래에 증거 카드(`EvidenceCard`를 그대로 쓰고 버튼 글을 `Place`/`Unplace`로), 제목 줄에 `Answer`, `Hint`, `Back` 버튼. `GameSceneBuilder.CaptureScreen`의 단계에 `questions`, `question:<id>`, `place:<evidenceId>`, `answer`를 더해 화면을 찍어 볼 수 있게 한다.

- [ ] **Step 1: 실패하는 테스트를 쓴다**

`SceneTestBase`에 더한다:

```csharp
/// Opens the questions page, the question, places the right evidence and answers. The scene is left playing.
protected void AnswerQuestion(string id)
```

`QuestionSceneTests.cs`. 도우미 `HoldThree()`는 도입을 넘기고 서랍(쪽지), 게시판 퍼즐, 복사기 퍼즐을 풀어 `note`, `power`, `plan`을 가진 조사 화면까지 간다(`PuzzleTwoThreeSceneTests`의 흐름을 따른다).

```csharp
[Test] public void TheIntroLeavesAQuestionAndADot()
// PressToEnd(); State has asked_corridor; root.Notebook.UnseenMark true; Toast.Text contains "17층 복도 끝에는 무엇이 있나".
// root.OpenNotebook(); root.ShowNotebookQuestions(); Page == Questions; Questions.Single().Id == "corridor"; Slots == ["", "", ""]; UnseenMark false.
[Test] public void EvidenceAndQuestionFromOneDialogueAreBothAnnounced()
// PressToEnd(); press "drawer"; PressToEnd(); Toast.Text contains "전임자의 쪽지" and contains "전에 이 자리를 쓰던 사람은 어떻게 됐나".
[Test] public void QuestionsCanOnlyBeReadDuringADialogue()
// PressToEnd(); press "memo" (dialogue playing); OpenNotebook(); ShowNotebookQuestions(); Notebook.Hint == UiText.QuestionsLookOnly;
// OpenQuestion("corridor"); CurrentQuestion is null.
[Test] public void TooLittleEvidenceCannotAnswer()
// PressToEnd(); press "drawer"; PressToEnd(); open corridor; PlaceEvidence("note"); CanAnswer false; Notebook.AnswerEnabled false;
// AnswerQuestion(); State lacks answered_corridor; Mode == Explore.
[Test] public void PressingAPlacedCardTakesItOut()   // Place note, place note again -> Placed is empty
[Test] public void AWrongCardGetsItsOwnLine()
// HoldThree() plus "memo"; open corridor; place note, memo, power; AnswerQuestion();
// Notebook.Hint == "환영 메모는 12층 내 책상의 일이다. 17층과는 닿지 않는다."; Placed.Count == 3; Notebook.IsOpen; Sound.LastSfx == SoundRules.SfxWrong.
[Test] public void TheRightThreeAnswerTheQuestion()
// HoldThree(); jolts = Impact.PlayCount; open corridor; place plan, note, power (any order); CanAnswer; AnswerQuestion();
// State has answered_corridor; Notebook.IsOpen false; Mode == Dialogue; Dialogue.View.Body == corridor.scene.lines[0].text;
// Impact.PlayCount == jolts + 1; Sound.LastSfx == SfxSolved. PressToEnd(); Mode == Explore.
// OpenNotebook(); ShowNotebookQuestions(); the corridor card: Answered, Note == corridor.note, Slots equivalent to the three evidence names.
[Test] public void AnAnsweredQuestionCannotBeOpenedAgain()   // after the above: OpenQuestion("corridor") -> CurrentQuestion null
[Test] public void ClosingTheNotebookEmptiesTheSlots()        // open corridor, place note, CloseNotebook(), OpenNotebook(), ShowNotebookQuestions(), OpenQuestion -> Placed empty
[Test] public void HintsCostNothingAndGoRound()               // open corridor; ShowQuestionHint() x3 -> Notebook.Hint is HintLine of hint 0, 1, 0
[Test] public void AnAnswerIsKeptAcrossASave()                // answer corridor, PressToEnd, RestartGame, ContinueGame -> State has answered_corridor; UnseenMark false
[Test] public void AReactionThatIsASceneClosesTheNotebookAndComesBack()
// The chapter is already loaded (SetUp calls Begin). Add to the loaded root.Data.FindQuestion("corridor").reactions a scene reaction for "order" (one line "x", then askQuestion "hand").
// Hold note, power, order (tray puzzle); open corridor; place note, power, order; AnswerQuestion();
// Notebook.IsOpen false; Mode == Dialogue; Body == "x"; PressToEnd(); Mode == Explore; State lacks answered_corridor; OpenQuestion works again.
[Test] public void AnEarlierQuestionCanBeAnsweredInALaterChapter()
// Go to chapter 2 the way ChapterChainSceneTests does, with asked_former set and evidence note, talk in State and former unanswered.
// OpenNotebook(); ShowNotebookQuestions(); the former card has Past == true; AnswerQuestion("former") (helper); Mode == Dialogue; Body == "쪽지를 다시 편다."; PressToEnd(); State has answered_former.
[Test] public void TheClosingScreenListsWhatIsStillOpen()
// PressToEnd(); press "drawer"; PressToEnd(); root.EndChapter(); Ending.Questions contains UiText.OpenQuestions, "17층 복도 끝에는 무엇이 있나", "전에 이 자리를 쓰던 사람은 어떻게 됐나".
[Test] public void TheClosingScreenSaysNothingWhenAllIsAnswered()
// Set answered_ for every asked question in State; EndChapter(); Ending.Questions == "".
```

- [ ] **Step 2: 실패를 확인한다** (`-testFilter QuestionSceneTests`)
- [ ] **Step 3: `UiText`, `QuestionCard`, `NotebookView`, `EndingScreen`을 고친다**
- [ ] **Step 4: `GameSceneBuilder`를 고치고 장면을 다시 만든다.** 메뉴 `Tools > 1713 > Build Game Scene`의 메서드를 실행한다(명령줄에서는 `-executeMethod`에 그 메서드의 전체 이름을 준다. 이름은 `GameSceneBuilder.cs`의 `[MenuItem]`에서 확인한다).
- [ ] **Step 5: `GameRoot`를 고친다**
- [ ] **Step 6: 통과를 확인한다.** 전체 테스트를 돌린다.
- [ ] **Step 7: 화면을 찍어 본다.** `CaptureScreen`으로 물음 쪽, 답하는 쪽(둘 꽂은 상태), 답한 뒤의 물음 쪽, 마무리 화면을 찍는다. 글이 잘리거나 겹치지 않는지, 본문 글자가 game-spec의 크기 규칙을 지키는지 본다. 찍은 그림을 사용자에게 보낸다.
- [ ] **Step 8: 커밋** `수첩: 물음 쪽과 답하기`

---

### Task 6: 1장을 물음에 묶는다

**Files:**
- Modify: `Assets/Game/Data/ch1/locations.json`, `ch1/dialogues.json`, `ch1/evidence.json`
- Test: `Assets/Tests/EditMode/QuestionSceneTests.cs`(더하기). 깨지는 기존 테스트: `ExploreSceneTests`, `PuzzleTwoThreeSceneTests`, `ChapterFlowSceneTests`, `SaveSceneTests`, `ChapterChainSceneTests`, 2~5장의 흐름 테스트 중 1장을 끝까지 가는 것들.

**Interfaces:**
- Consumes: Task 5의 `SceneTestBase.AnswerQuestion(string id)`
- Produces: 17층 복도는 `flag:answered_corridor`로 열린다.

- [ ] **Step 1: 실패하는 테스트를 쓴다**

```csharp
[Test] public void TheCorridorWaitsForTheAnswerNotTheEvidence()
// HoldThree(); (the all_clues trigger has played) OpenMoveMenu();
// labels == ["내 자리", "12층 공용 공간", "17층 복도 (답하지 못한 물음이 있다)"]; MoveTo("corr") false.
// Back to explore, AnswerQuestion("corridor"); PressToEnd(); OpenMoveMenu(); MoveTo("corr") true.
[Test] public void HavingAllThreeSendsThePlayerToTheNotebook()
// HoldThree() stops on the trigger: Dialogue.View.Body == "쪽지, 전력 명세, 평면도. 수첩에 적어 둔 물음을 다시 본다."
[Test] public void AnsweringBrightensThePlaceWorthASecondLook()
// Hold memo and order; press "next"; PressToEnd(); the "next" button is Seen. AnswerQuestion("hand"); PressToEnd();
// "next" is not Seen; press "next"; Body == FirstLineOf("desk_next_after").
[Test] public void EvidenceNoLongerStatesTheConclusion()
// power.desc and plan.desc do not contain "방 하나".
```

- [ ] **Step 2: 실패를 확인한다**

- [ ] **Step 3: 데이터를 고친다.** 문장은 아래 그대로다.

`locations.json`:
- `corr`: `"unlock": "flag:answered_corridor"`, `"lockedLabel": "답하지 못한 물음이 있다"`.
- `desk`의 `next`(옆자리): `reactions` 맨 앞에 `{ "if": "flag:answered_hand", "dialogue": "desk_next_after" }`.
- `common`의 `water`(정수기): `reactions` 맨 앞에 `{ "if": "flag:answered_corridor", "dialogue": "common_water_after" }`.

`dialogues.json`:
- `all_clues`의 줄: 한서진 "쪽지, 전력 명세, 평면도. 수첩에 적어 둔 물음을 다시 본다."
- 퍼즐 02의 풀이 대화, 서진의 줄: "호실 하나가 쓰는 만큼이야. 이 전기는 누가 쓰는 거지?"
- 퍼즐 03의 풀이 대화, 서진의 줄: "벽이 3m일 리가 없지."
- 새 대화 `desk_next_after`: (지문) "옆자리 신입의 책상. 메모는 없다." / 한서진 "신입 중에 나만 받았다. 회장님이 아닌 누군가에게서."
- 새 대화 `common_water_after`(동기의 그림은 지금 정수기 대화와 같게): 동기 "17층 금고 얘기, 아직도 궁금해요?" / 한서진 "금고는 아닐 거예요." / (지문) "금고는 전기를 그렇게 쓰지 않는다. 더는 말하지 않는다."

`evidence.json`:
- `power`의 `desc`: "호실 12개와 공용 공간이 쓴 것을 다 빼고도 380kWh가 남는다."
- `plan`의 `desc`: "복도 끝 벽의 두께가 3m다."

- [ ] **Step 4: 깨진 기존 테스트를 고친다.** 1장에서 17층으로 가는 테스트는 `MoveTo("corr")` 앞에 `AnswerQuestion("corridor"); PressToEnd();`를 넣는다. 잠긴 이유의 문구("단서 부족")와 `all_clues`의 첫 줄을 보는 단정은 새 문구로 바꾼다. 2~5장의 테스트가 1장을 건너뛰려고 상태를 직접 만드는 곳은 손대지 않는다. 테스트의 뜻을 바꾸지 않는다. "세 단서가 있으면 17층에 간다"를 보던 테스트는 "세 단서로 답하면 17층에 간다"가 된다.

- [ ] **Step 5: 전체 테스트가 통과하는 것을 확인한다**

- [ ] **Step 6: 커밋** `1장: 17층은 물음에 답해야 열린다`

---

### Task 7: 잇기를 덤 물음으로 옮기고 없앤다

**이 작업은 사용자의 확인을 한 번 받는다.** 물음 문장 여덟 개는 새로 쓰는 글이다.

**Files:**
- Create: `Assets/Game/Data/ch2/questions.json`, `ch3/…`, `ch4/…`, `ch5/…`
- Modify: `ch2~ch5/dialogues.json`(`askQuestion`만 더한다), `Assets/Game/Scripts/Core/GameRoot.cs`, `ChapterData.cs`, `ChapterValidator.cs`, `ContentCatalog.cs`, `Assets/Game/Editor/ContentCatalogBuilder.cs`, `Models.cs`, `Notebook/NotebookView.cs`, `Notebook/EvidenceCard.cs`, `UI/UiText.cs`, `Editor/GameSceneBuilder.cs`
- Delete: `Assets/Game/Data/ch1~ch5/links.json`(과 `.meta`), `Assets/Game/Scripts/Core/LinkRules.cs`(과 `.meta`)
- Test: `Assets/Tests/EditMode/LinkSceneTests.cs` → 이름을 `ImpactSceneTests.cs`로 바꾸고 잇기 테스트를 지운다. `QuestionDataTests.cs`(더하기)

**Interfaces:**
- Consumes: Task 1, 2, 5
- Produces: `LinkDef`, `LinkRules`, `ChapterData.links/carriedLinks/AllLinks`, `ChapterFiles.links`, `ContentCatalog.Chapter.links`, `GameRoot.PickForLink`, `NotebookView.Linking/Insights/SetPicked`, `EvidenceCard.Picked/SetPicked`, `UiText.Link*`/`Insight*`가 없어진다. `NotebookView.Open(ChapterData, GameState, Action<string> onPresent = null)`.

- [ ] **Step 1: 물음 문장 여덟 개의 초안을 쓰고 사용자에게 보여 준다.** 2~5장의 `links.json` 여덟 짝마다: 물음 문장(결론을 말하지 않는다. `note`에 있는 낱말로 답을 흘리지 않는다), 힌트 하나, 기본 `wrong` 한 줄. 표로 보여 주고 확인을 받는다. 확인받기 전에는 데이터에 넣지 않는다. 확인을 기다리는 동안 Step 3~4(코드에서 잇기를 걷어내는 일)를 먼저 해도 된다.

- [ ] **Step 2: 실패하는 테스트를 쓴다**

```csharp
// QuestionDataTests
[Test] public void EveryOldPairIsNowASideQuestion()
// For ch2..ch5 loaded through the ContentCatalog asset (so earlier chapters are carried): each has exactly 2 questions of its own, all core == false,
// each with 2 answer ids; Validate(data) is empty.
[Test] public void NoChapterKeepsALinksFile()   // no Assets/Game/Data/*/links.json on disk
[Test] public void SideQuestionEvidenceExistsSomewhere()
// For every chapter's own questions: every answer and reaction evidence id is found by FindEvidence on the LAST chapter's data (which carries all earlier evidence).
```

- [ ] **Step 3: 확인받은 문장으로 `questions.json` 넷을 쓴다.** 짝마다: `answer`는 그 짝의 두 증거, `note`와 `lines`는 `links.json`의 것 그대로, `core`는 적지 않는다. 그 두 증거를 주는 대화 **양쪽**의 `then`에 `askQuestion`을 더한다(`giveEvidence` 뒤). 그 밖에는 2~5장의 대화를 건드리지 않는다.

- [ ] **Step 4: 잇기를 걷어낸다.** 위 Produces에 적힌 것을 지우고, `links.json` 다섯 개와 `LinkRules.cs`를 지운다. `OpenNotebook()`은 `notebook.Open(Data, State, canPresent ? PresentEvidence : null)`이 된다. `LinkSceneTests.cs`에서 잇기를 다루는 테스트 여덟 개를 지우고, 남는 둘(`CatchingAContradictionJoltsTheScreenAndChangesTheFace`, `ClosingScreenShowsWhatComesNextBeforeTheNextChapter`)을 `ImpactSceneTests.cs`로 옮긴다. `HoldMemoAndOrder`는 남는 테스트가 쓰므로 함께 옮긴다. 장면을 다시 만든다.

- [ ] **Step 5: 전체 테스트가 통과하는 것을 확인한다.** `grep -ri "link" Assets/Game/Scripts Assets/Tests`에 잇기의 흔적이 남지 않았는지 본다.

- [ ] **Step 6: 커밋** `잇기를 덤 물음으로 옮김`

---

### Task 8: 문서

**Files:**
- Modify: `docs/game-spec.md`, `docs/chapter-1.md`, `docs/milestones.md`

- [ ] **Step 1: `game-spec.md`를 고친다.**
  - 2절의 표: 수첩 행을 "모은 증거를 보고, 물음에 답한다"로.
  - 3.5: "단서 잇기" 문단을 지우고 "물음"을 쓴다. Spec의 "플레이어가 보는 것"과 "규칙" 절의 내용을 game-spec의 말투로 옮긴다. 날짜(2026-12-16)와 "12월 10일의 잇기를 바꿨다"를 적는다.
  - 3.2: "한 번 본 조사 지점은 표시를 바꾼다"에 "물음에 답해 새로 볼 것이 생긴 곳은 다시 밝아진다"를 더한다.
  - 3.6: "단서를 이었을 때도 같은 번쩍임이 약하게 나온다"를 "물음에 답했을 때도"로.
  - 3.7: 게임이 스스로 세우는 플래그에 `asked_<id>`, `answered_<id>`, `qseen_<id>`를 더한다.
  - 3.8: 저장의 판 번호와 "번호가 다른 저장은 없는 것으로 본다"를 더한다.
  - 4절 머리말의 검증 목록에 물음을 더한다. 4.3의 동작 목록에 `askQuestion`. 4.7을 "물음 `questions.json`"으로 다시 쓴다(Spec의 "데이터" 절).
  - 5절: 수첩의 두 쪽, 수첩 버튼의 점, 장 마무리 화면의 "남은 물음".
- [ ] **Step 2: `chapter-1.md`를 고친다.** "흐름" 3번, 증거 표의 `power`와 `plan` 설명, 옆자리와 정수기의 새 반응, 17층의 잠금 조건과 표시, 트리거 대사, 퍼즐 02와 03의 풀이 대사. 새 절 "물음"에 Task 4의 표와 문장을 옮긴다.
- [ ] **Step 3: `milestones.md`를 고친다.** "재미를 더하는 장치 세 가지" 줄에 잇기가 물음으로 바뀌었다고 적는다. "단서 잇기와 예고의 내용"의 잇기 표를 물음 표(장, 물음, 답, 수첩에 남는 글)로 바꾼다. 남은 일에 "2단계: 2, 3, 5장의 핵심 물음과 결론 문장 정리, 추궁의 템포. 1장을 눌러 본 뒤 따로 설계한다"를 더한다.
- [ ] **Step 4: 커밋** `문서: 수첩의 물음`

---

## 끝난 뒤 사용자에게 알릴 것

- 전체 테스트를 돌렸는지와 결과. 돌리지 못했으면 그 사실.
- 직접 눌러 볼 순서: 1장을 처음부터 시작한다. 도입 뒤 수첩에 물음이 생겼는지, 서랍과 퍼즐 뒤에 물음이 늘어나는지, 세 단서를 모은 뒤 17층이 잠겨 있고 물음에 답해야 열리는지, 틀린 증거를 꽂았을 때의 말이 증거마다 다른지, "회장의 것이 아닌 글씨" 물음에 답한 뒤 옆자리 이름표가 다시 밝아지는지, 장 마무리 화면에 남은 물음이 적히는지.
- 예전 저장 파일은 쓰이지 않는다는 것.
