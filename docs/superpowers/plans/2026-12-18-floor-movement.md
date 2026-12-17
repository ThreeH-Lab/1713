# 층별 이동 (엘리베이터 버튼판) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** "이동"을 누르면 장소가 층별로 묶인 버튼판이 뜨고, 다른 층으로 갈 때 층 숫자가 바뀌는 짧은 전환이 나온다.

**Architecture:** 장소 데이터에 `floor` 하나를 더한다. 묶기, 정렬, "엘리베이터를 타는가"의 판정은 `Game.Core`의 순수 함수로 두고 EditMode 테스트로 고정한다. 화면은 새 뷰 둘(`FloorPanel`, `FloorRide`)이 맡고, `GameRoot.OpenMoveMenu`/`MoveTo`가 `ChoiceBar` 대신 이 둘을 쓴다. 전환은 장소가 이미 바뀐 뒤 그 위에 덮이는 그림일 뿐이라서, 게임 상태는 전환을 기다리지 않는다.

**Tech Stack:** Unity 6000.6.11f1, C#, uGUI + TextMeshPro, NUnit EditMode 테스트. 외부 패키지를 넣지 않는다.

**Spec:** `docs/superpowers/specs/2026-12-18-floor-movement-design.md`

## Global Constraints

- 화면의 글은 모두 한국어, 코드와 데이터 키는 영어. 화면 문구는 `Assets/Game/Scripts/UI/UiText.cs`에 둔다.
- 수치 게이지를 만들지 않는다. 층 표시는 이름표일 뿐이다.
- 장을 추가할 때 C#을 고치지 않아도 되어야 한다. 층 목록을 코드에 적지 않는다.
- `floor` 값: 지상 층은 숫자(`"17"`), 지하 층은 `B`+숫자(`"B1"`), 건물 밖은 `"out"`. 표시는 숫자 그대로, `B1`, `밖`.
- 정렬: 지상 층 큰 수가 위 → 지하 층(B1이 B2보다 위) → `out`이 맨 아래. 한 층 안의 장소는 JSON 순서.
- 잠금 규칙과 문구(`이름 (잠긴 이유)`)는 그대로다. 4장 로비의 `elevator` 조사 지점은 건드리지 않는다.
- 층 전환은 약 1초, 누르면 건너뛴다. `out`이 끼거나 같은 층이거나 대화의 `goTo`로 옮길 때는 나오지 않는다. `sfx_move`는 지금처럼 `MoveTo`에서 한 번.
- 그림은 임시다. 단색 도형과 글자로 만들고 `GameSceneBuilder`의 기존 색 상수와 `Make…` 도우미를 쓴다.

**테스트 돌리는 법:** Unity 에디터가 이 폴더를 열고 있으면 Test Runner(EditMode)나 에디터 연결(unity-mcp)로 돌린다. 명령줄로는 아래와 같다(에디터가 같은 폴더를 열고 있으면 거부된다).

```
"C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter <테스트 클래스 이름> -testResults Temp/results.xml -logFile Temp/test.log
```

돌리지 못했으면 못 했다고 보고한다.

## Review Focus

1. **한 층에 장소가 많고 잠긴 이유가 길다**(4·5장의 17층: 다섯 곳). 버튼이 화면 밖으로 나가거나 겹치지 않아야 한다. → Task 3의 `SeventeenthFloorRowFitsOnScreenInChapterFour`.
2. **이동 화면에서 수첩을 열거나, 대화가 장소를 옮기거나, 장이 끝난다.** 버튼판이 남아 있으면 안 된다. → Task 3의 `FloorPanelIsHiddenWheneverMoveModeEnds`.
3. **전환 도중에 누른다 / 전환 도중에 또 이동한다.** 전환이 멈춰 화면을 가린 채 남으면 안 된다. → Task 4의 `PressingTheRideEndsIt`, `ASecondRideReplacesTheFirst`.
4. **검증을 통과하지 못한 `floor`가 실행 중에 들어온다**(빈 값, `"옥상"`). 게임은 멈추지 않고 그 장소를 맨 아래 줄에 적힌 그대로 보여야 한다. → Task 1의 `UnknownFloorSortsLastAndShowsAsWritten`.
5. **이어하기 직후 이동한다.** 저장에는 층이 없고 장소 id만 있으므로 출발 층은 지금 장소의 데이터에서 읽어야 한다. → Task 4의 `RideAfterContinueStartsFromTheSavedPlacesFloor`.

---

### Task 1: 층 규칙과 장소의 `floor`

**Files:**
- Create: `Assets/Game/Scripts/Core/FloorRules.cs`
- Modify: `Assets/Game/Scripts/Core/Models.cs`(`LocationDef`), `Assets/Game/Scripts/Core/ChapterData.cs`(`ParseLocation`), `Assets/Game/Scripts/Core/ExploreRules.cs`, `Assets/Game/Scripts/UI/UiText.cs`
- Test: `Assets/Tests/EditMode/FloorRulesTests.cs`

**Interfaces:**
- Produces:
  - `LocationDef.floor` (`string`, 기본 `""`), `ParseLocation`이 `Str(o, "floor", w)`로 읽는다.
  - `UiText.FloorOutside = "밖"`.
  - `static class FloorRules` (namespace `Game.Core`):
    - `const string Outside = "out"`
    - `static bool IsValid(string floor)` — `^[1-9][0-9]*$`, `^B[1-9][0-9]*$`, `out`만 참.
    - `static int Rank(string floor)` — 작을수록 위. 지상 n층 `-n`, 지하 n층 `n`, `out`은 `int.MaxValue - 1`, 그 밖은 `int.MaxValue`.
    - `static string Label(string floor)` — `out`은 `UiText.FloorOutside`, 나머지는 적힌 그대로.
    - `static bool RidesElevator(string from, string to)` — 둘 다 `IsValid`이고 둘 다 `out`이 아니고 서로 다를 때만 참.
  - `sealed class FloorRow { string Floor; string Label; bool Current; List<MoveOption> Options; }` (`ExploreRules.cs`)
  - `ExploreRules.MoveFloors(ChapterData data, GameState state) → List<FloorRow>` — `MoveOptions`를 `floor`로 묶어 `Rank` 순으로(같은 순위는 처음 나온 순서) 돌려준다. `Current`는 `state.location`의 장소가 그 줄에 있을 때 참.

- [ ] **Step 1: 실패하는 테스트를 쓴다.** 데이터는 다른 규칙 테스트(`QuestionRulesTests.cs`)처럼 `ChapterLoader.Parse(new ChapterFiles{...})`에 짧은 JSON을 넣어 만든다. 장소는 JSON 순서로 `desk`(12), `guard`(B1), `street`(out), `corr`(17, `unlock: "flag:x"`, `lockedLabel: "단서 부족"`), `common`(12).

```csharp
[Test] public void ValidFloors() {
    foreach (var f in new[] { "1", "17", "20", "B1", "B2", "out" }) Assert.That(FloorRules.IsValid(f), Is.True, f);
    foreach (var f in new[] { "", "0", "017", "b1", "B0", "17층", "옥상", "OUT" }) Assert.That(FloorRules.IsValid(f), Is.False, f);
}
[Test] public void LabelsAreAsWrittenExceptOutside() {
    Assert.That(FloorRules.Label("17"), Is.EqualTo("17"));
    Assert.That(FloorRules.Label("B1"), Is.EqualTo("B1"));
    Assert.That(FloorRules.Label("out"), Is.EqualTo("밖"));
}
[Test] public void ElevatorRunsOnlyBetweenTwoDifferentFloorsInside() {
    Assert.That(FloorRules.RidesElevator("12", "17"), Is.True);
    Assert.That(FloorRules.RidesElevator("17", "B1"), Is.True);
    Assert.That(FloorRules.RidesElevator("17", "17"), Is.False);
    Assert.That(FloorRules.RidesElevator("12", "out"), Is.False);
    Assert.That(FloorRules.RidesElevator("out", "12"), Is.False);
    Assert.That(FloorRules.RidesElevator("", "12"), Is.False);
}
[Test] public void FloorsAreListedTopDownWithPlacesInDataOrder() {
    state.location = "common";
    var rows = ExploreRules.MoveFloors(data, state);
    Assert.That(rows.Select(r => r.Label), Is.EqualTo(new[] { "17", "12", "B1", "밖" }));
    Assert.That(rows[1].Options.Select(o => o.Location.id), Is.EqualTo(new[] { "desk", "common" }));
    Assert.That(rows.Select(r => r.Current), Is.EqualTo(new[] { false, true, false, false }));
    Assert.That(rows[0].Options[0].Label, Is.EqualTo("17층 복도 (단서 부족)"));
    Assert.That(rows[0].Options[0].Unlocked, Is.False);
}
[Test] public void UnknownFloorSortsLastAndShowsAsWritten() {
    // 장소 하나의 floor를 "옥상"으로, 하나를 ""로 바꾼 데이터
    var rows = ExploreRules.MoveFloors(odd, state);
    Assert.That(rows.Select(r => r.Label).Skip(rows.Count - 2), Is.EquivalentTo(new[] { "옥상", "" }));
    Assert.That(rows.Sum(r => r.Options.Count), Is.EqualTo(odd.locations.Count));
}
```

- [ ] **Step 2: 컴파일되지 않아 실패하는 것을 확인한다** (`-testFilter FloorRulesTests`).
- [ ] **Step 3: 위 Interfaces대로 구현한다.** `MoveOptions`는 그대로 두고 `MoveFloors`가 그것을 부른다.
- [ ] **Step 4: `FloorRulesTests`가 통과하는 것을 확인한다.**
- [ ] **Step 5: 커밋** — `층 규칙과 장소의 floor를 더함`

---

### Task 2: 검증 규칙과 다섯 장의 데이터

검증 규칙과 데이터는 함께 들어가야 전체 테스트가 초록으로 남는다.

**Files:**
- Modify: `Assets/Game/Scripts/Core/ChapterValidator.cs`(`CheckLocations`), `Assets/Game/Data/ch1..ch5/locations.json`
- Test: `Assets/Tests/EditMode/ChapterDataTests.cs`와, 테스트 안에 장소 JSON을 직접 적은 다른 파일들

**Interfaces:**
- Consumes: `FloorRules.IsValid`.
- Produces: `floor`가 `IsValid`가 아니면 오류 `장소 <id>: floor(층)가 없거나 형식이 틀리다. "17", "B1", "out"처럼 적는다.`

- [ ] **Step 1: 실패하는 테스트를 쓴다** (`ChapterDataTests.cs`, 기존 검증 테스트의 방식대로 최소 데이터에서 한 군데만 망가뜨린다).

```csharp
[TestCase("")] [TestCase("17층")] [TestCase("b1")]
public void LocationNeedsAFloor(string floor) {
    var errors = Validate(WithLocationFloor("desk", floor));
    Assert.That(errors, Has.Some.StartsWith("장소 desk: floor(층)가 없거나 형식이 틀리다."));
}
[Test] public void EveryShippedLocationHasItsFloor() {
    var expected = new Dictionary<string, string> {
        ["desk"] = "12", ["common"] = "12",
        ["sec"] = "17", ["chair"] = "17", ["corr"] = "17", ["night"] = "17", ["room"] = "17",
        ["advisor"] = "20", ["mail"] = "1", ["lobby"] = "1", ["guard"] = "B1",
        ["street"] = "out", ["grave"] = "out" };
    foreach (var chapter in AllChapters())           // 기존 전체 장 검사가 쓰는 로더
        foreach (var loc in chapter.locations)
            Assert.That(loc.floor, Is.EqualTo(expected[loc.id]), $"{chapter.chapter.id} {loc.id}");
}
```

- [ ] **Step 2: 실패를 확인한다** (`-testFilter ChapterDataTests`).
- [ ] **Step 3: `CheckLocations`에 검사를 더한다.**
- [ ] **Step 4: 다섯 장의 `locations.json` 모든 장소에 `"floor"`를 적는다.** 위 표의 값 그대로. `"unlock"` 줄 바로 앞, `"id"`/`"name"`이 있는 줄 끝에 둔다.
- [ ] **Step 5: 테스트 안의 장소 JSON을 고친다.** `Assets/Tests/EditMode`에서 `"hotspots"`를 직접 적은 JSON 문자열을 모두 찾아 `"floor": "12"`를 더한다(오류가 없어야 통과하는 테스트가 깨지지 않게).
- [ ] **Step 6: EditMode 테스트 전체가 통과하는 것을 확인한다.**
- [ ] **Step 7: 커밋** — `모든 장소에 층을 적고 검증함`

---

### Task 3: 층 버튼판

**Files:**
- Create: `Assets/Game/Scripts/UI/FloorPanel.cs`
- Modify: `Assets/Game/Scripts/Core/GameRoot.cs`(`OpenMoveMenu`, `MoveTo`, `ShowExplore`, 직렬화 필드), `Assets/Game/Editor/GameSceneBuilder.cs`, `Assets/Game/Scenes/Game.unity`(도구로 다시 만든다)
- Test: `Assets/Tests/EditMode/ExploreSceneTests.cs`, `Assets/Tests/EditMode/Chapter4FlowSceneTests.cs`

**Interfaces:**
- Consumes: `ExploreRules.MoveFloors`, `FloorRow`, `MoveOption`.
- Produces:
  - `sealed class FloorPanel : MonoBehaviour` (namespace `Game.UI`)
    - `void Show(IReadOnlyList<FloorRow> rows, Action<string> onPick)` — `onPick`은 장소 id를 받는다.
    - `void Hide()`, `bool IsVisible`
    - `IReadOnlyList<FloorRow> Rows` — 지금 그려진 줄.
    - `bool Press(string locationId)` — 그 장소 버튼을 누른다. 없거나 잠겼으면 `false`.
    - `IReadOnlyList<RectTransform> PlaceButtons` — 그려진 장소 버튼(배치 테스트용).
  - `GameRoot.Floors => floors` (`[SerializeField] FloorPanel floors`)

**화면 규칙(이 Task가 정한다):**
- 버튼판은 대화 상자 위, 장면 영역 가운데에 뜬다. 대화 상자의 문구 `UiText.MovePrompt`("어디로 갈까?")는 그대로다. 이동 화면 동안 `ChoiceBar`는 비운다.
- 한 줄 = 왼쪽의 층 이름표(누를 수 없음, 폭 고정) + 오른쪽의 장소 버튼들. 지금 있는 층의 이름표는 `Accent` 색, 나머지는 `Muted`.
- 장소 버튼의 글자, 잠긴 버튼의 색과 흐림은 `ChoiceBar`와 같게 한다(`enabledColor`, `disabledColor`, 글자 알파 0.4).
- 한 층의 장소가 셋을 넘으면 같은 이름표 아래 다음 줄로 넘긴다(한 줄에 최대 셋).
- 지금 있는 장소도 누를 수 있다. 그것이 이동 화면을 닫는 방법이다(지금과 같다).

- [ ] **Step 1: 실패하는 테스트를 쓴다.** `ExploreSceneTests.MoveListShowsLockedCorridorWithReason`을 아래로 바꾸고 나머지를 더한다.

```csharp
[Test] public void MoveListShowsFloorsWithLockedCorridorAndReason() {
    root.Choices.Press(UiText.Move);
    Assert.That(root.Mode, Is.EqualTo(GameMode.Move));
    Assert.That(root.Explore.IsVisible, Is.False);
    Assert.That(root.Dialogue.View.Body, Is.EqualTo(UiText.MovePrompt));
    Assert.That(root.Choices.Current, Is.Empty);
    Assert.That(root.Floors.IsVisible, Is.True);

    var rows = root.Floors.Rows;
    Assert.That(rows.Select(r => r.Label), Is.EqualTo(new[] { "17", "12" }));
    Assert.That(rows.Select(r => r.Current), Is.EqualTo(new[] { false, true }));
    Assert.That(rows[0].Options.Select(o => o.Label), Is.EqualTo(new[] { "17층 복도 (답하지 못한 물음이 있다)" }));
    Assert.That(rows[1].Options.Select(o => o.Label), Is.EqualTo(new[] { "내 자리", "12층 공용 공간" }));

    Assert.That(root.Floors.Press("corr"), Is.False);
    Assert.That(root.MoveTo("corr"), Is.False);
    Assert.That(root.Mode, Is.EqualTo(GameMode.Move));
    Assert.That(root.State.location, Is.EqualTo("desk"));
}
[Test] public void PressingAPlaceOnThePanelGoesThere() {
    root.OpenMoveMenu();
    Assert.That(root.Floors.Press("common"), Is.True);
    Assert.That(root.State.location, Is.EqualTo("common"));
    Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
    Assert.That(root.Floors.IsVisible, Is.False);
}
[Test] public void FloorPanelIsHiddenWheneverMoveModeEnds() {
    root.OpenMoveMenu(); root.OpenNotebook();              // 수첩을 열면 조사 화면으로
    Assert.That(root.Floors.IsVisible, Is.False);
    root.CloseNotebook();                                   // 실제 닫는 메서드 이름을 쓴다
    root.OpenMoveMenu(); root.MoveTo("desk");              // 제자리를 눌러 닫는다
    Assert.That(root.Floors.IsVisible, Is.False);
    Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
}
```

`Chapter4FlowSceneTests`에(4장을 1713호가 목록에 나올 때까지 진행한 상태에서, 기존 `Chapter4Steps`를 쓴다):

```csharp
[Test] public void SeventeenthFloorRowFitsOnScreenInChapterFour() {
    root.OpenMoveMenu();
    var row = root.Floors.Rows.Single(r => r.Label == "17");
    Assert.That(row.Options.Count, Is.GreaterThanOrEqualTo(4));
    Canvas.ForceUpdateCanvases();
    var buttons = root.Floors.PlaceButtons;
    var screen = new Rect(0, 0, 1920, 1080);                // 캔버스 기준 좌표로 바꿔 잰다
    foreach (var b in buttons) Assert.That(Contains(screen, WorldRect(b)), b.name);
    for (int i = 0; i < buttons.Count; i++)
        for (int j = i + 1; j < buttons.Count; j++)
            Assert.That(WorldRect(buttons[i]).Overlaps(WorldRect(buttons[j])), Is.False);
}
```

- [ ] **Step 2: 실패를 확인한다.**
- [ ] **Step 3: `FloorPanel`을 구현한다.** `ChoiceBar`처럼 템플릿을 복제하고 `UiUtil.Kill`로 지운다. 직렬화 필드: `panel`(GameObject), `rowParent`(RectTransform), `rowTemplate`, `floorLabelTemplate`(TMP_Text), `placeTemplate`(Button), 색 넷.
- [ ] **Step 4: `GameSceneBuilder`에 버튼판을 만들고 `GameRoot`의 `floors`에 잇는다.** `MakeChoiceTemplate`과 색 상수를 쓴다. 층 이름표 글자는 장소 버튼보다 크게.
- [ ] **Step 5: `GameRoot`를 고친다.** `OpenMoveMenu`: `choices.Clear()` 뒤 `floors.Show(ExploreRules.MoveFloors(Data, State), id => MoveTo(id))`. `MoveTo`: 성공하면 `EnterLocation` 전에 `floors.Hide()`. `ShowExplore`: 맨 앞에서 `floors.Hide()`. `MoveTo`의 잠금 판정은 지금처럼 `MoveOptions`로 한다.
- [ ] **Step 6: 장면을 다시 만든다.** 에디터에서 `Tools/1713/Build Game Scene`.
- [ ] **Step 7: 이동 목록을 `ChoiceBar`로 누르던 테스트를 고친다.** `Assets/Tests/EditMode`에서 이동 화면 중의 `root.Choices.Press("<장소 이름>")`과 `root.Choices.Current` 검사를 찾아 `root.Floors.Press("<id>")`/`root.Floors.Rows`로 바꾼다. `root.MoveTo(id)`를 쓰는 테스트는 그대로다.
- [ ] **Step 8: EditMode 테스트 전체가 통과하고 콘솔에 컴파일 오류가 없는 것을 확인한다.**
- [ ] **Step 9: 커밋** — `이동 목록을 층 버튼판으로 바꿈`

---

### Task 4: 층 전환과 문서

**Files:**
- Create: `Assets/Game/Scripts/UI/FloorRide.cs`
- Modify: `Assets/Game/Scripts/Core/GameRoot.cs`(`MoveTo`, 직렬화 필드), `Assets/Game/Editor/GameSceneBuilder.cs`, `Assets/Game/Scenes/Game.unity`, `docs/game-spec.md`(3.3 이동, 4.2 장소)
- Test: `Assets/Tests/EditMode/ExploreSceneTests.cs`, `Assets/Tests/EditMode/Chapter2FlowSceneTests.cs`, `Assets/Tests/EditMode/SaveSceneTests.cs`

**Interfaces:**
- Consumes: `FloorRules.RidesElevator`, `FloorRules.Label`, `GameRoot.CurrentLocation`.
- Produces:
  - `sealed class FloorRide : MonoBehaviour` (namespace `Game.UI`), `ImpactEffect`와 같은 꼴(`Update`에서 `Time.unscaledDeltaTime`).
    - `const float Seconds = 1f`
    - `void Play(string fromLabel, string toLabel)` — 화면 전체를 덮는 어두운 막과 가운데의 큰 층 글자를 켠다. 앞 절반은 `fromLabel`, 뒤 절반은 `toLabel`을 보이고 끝나면 스스로 꺼진다. 도는 중에 다시 부르면 처음부터 새로 돈다.
    - `void Skip()` — 바로 끈다. 막은 누를 수 있고 누르면 `Skip`.
    - `bool IsPlaying`, `int PlayCount`, `string From`, `string To`, `string Shown`(지금 보이는 글자)
  - `GameRoot.Ride => ride` (`[SerializeField] FloorRide ride`)

전환은 덮개일 뿐이다. `MoveTo`는 전환을 켠 뒤 곧바로 `EnterLocation`을 부르고, 게임의 `Mode`는 전환을 기다리지 않는다. 그래서 전환이 어떤 이유로 멈춰도 진행이 막히지 않는다. 막은 장면 맨 위(토스트 아래)에 둔다.

- [ ] **Step 1: 실패하는 테스트를 쓴다.**

`ExploreSceneTests`(1장: `desk`와 `common`은 12층, `corr`은 17층. `corr`을 여는 데는 기존 `ThreeCluesTriggerOneLineThenUnlockTheCorridor`의 준비 단계를 쓴다. `corr`에 처음 들어갈 때 도입 대화가 나오면 `PressToEnd()`로 넘긴 뒤 다음 이동을 한다. 전환 덮개는 대화 진행을 막지 않는다):

```csharp
[Test] public void SameFloorMoveHasNoRide() {
    root.OpenMoveMenu(); root.MoveTo("common");
    Assert.That(root.Ride.PlayCount, Is.EqualTo(0));
    Assert.That(root.Ride.IsPlaying, Is.False);
}
[Test] public void MovingToAnotherFloorPlaysTheRideOverTheNewPlace() {
    UnlockCorridor();
    root.OpenMoveMenu(); root.MoveTo("corr");
    Assert.That(root.State.location, Is.EqualTo("corr"));   // 장소는 이미 바뀌었다
    Assert.That(root.Ride.IsPlaying, Is.True);
    Assert.That((root.Ride.From, root.Ride.To, root.Ride.Shown), Is.EqualTo(("12", "17", "12")));
    Assert.That(root.Ride.PlayCount, Is.EqualTo(1));
}
[Test] public void PressingTheRideEndsIt() {
    UnlockCorridor(); root.OpenMoveMenu(); root.MoveTo("corr");
    root.Ride.Skip();
    Assert.That(root.Ride.IsPlaying, Is.False);
    Assert.That(root.State.location, Is.EqualTo("corr"));
}
[Test] public void ASecondRideReplacesTheFirst() {
    UnlockCorridor(); root.OpenMoveMenu(); root.MoveTo("corr");
    root.Ride.Skip();                                        // 덮개를 걷고
    root.OpenMoveMenu(); root.MoveTo("desk");
    root.OpenMoveMenu(); root.MoveTo("corr");               // 앞 전환이 도는 중에 다시
    Assert.That((root.Ride.From, root.Ride.To), Is.EqualTo(("12", "17")));
    Assert.That(root.Ride.PlayCount, Is.EqualTo(3));
    Assert.That(root.Ride.IsPlaying, Is.True);
}
[Test] public void RefusedMoveHasNoRide() {
    root.OpenMoveMenu();
    Assert.That(root.MoveTo("corr"), Is.False);
    Assert.That(root.Ride.PlayCount, Is.EqualTo(0));
}
```

`Chapter2FlowSceneTests`(지하와 대화 이동):

```csharp
[Test] public void RideToTheBasementShowsB1() {
    root.OpenMoveMenu(); root.MoveTo("guard");              // 2장 시작 장소 desk(12) → guard(B1)
    Assert.That((root.Ride.From, root.Ride.To), Is.EqualTo(("12", "B1")));
}
```

대화의 `goTo`로 층이 바뀌는 곳을 지나는 기존 흐름 테스트 하나(4장 로비의 엘리베이터 → 밤의 17층)에 `Assert.That(root.Ride.PlayCount, Is.EqualTo(before))`를 더한다. `out`이 끼는 이동은 3장 흐름 테스트에서 `street`로 갈 때 같은 식으로 확인한다.

`SaveSceneTests`:

```csharp
[Test] public void RideAfterContinueStartsFromTheSavedPlacesFloor() {
    // 2장에서 guard(B1)로 가서 저장된 뒤 RestartGame()으로 이어하기
    root.OpenMoveMenu(); root.MoveTo("desk");
    Assert.That((root.Ride.From, root.Ride.To), Is.EqualTo(("B1", "12")));
}
```

- [ ] **Step 2: 실패를 확인한다.**
- [ ] **Step 3: `FloorRide`를 구현하고 `GameSceneBuilder`에서 만들어 `GameRoot`의 `ride`에 잇는다.** `Shown`을 바꾸는 계산은 `Update`가 부르는 메서드 하나에 두어, 테스트 밖에서도 절반 시점에 글자가 바뀌는 것을 눈으로 확인한다.
- [ ] **Step 4: `GameRoot.MoveTo`를 고친다.** `EnterLocation` 전에 출발 층(`CurrentLocation.floor`)과 도착 층을 `FloorRules.RidesElevator`에 넣어, 참이면 `ride.Play(FloorRules.Label(from), FloorRules.Label(to))`. `EnterLocation`과 `goTo` 처리에는 손대지 않는다.
- [ ] **Step 5: 장면을 다시 만들고**(`Tools/1713/Build Game Scene`) **EditMode 테스트 전체가 통과하는 것을 확인한다.**
- [ ] **Step 6: `docs/game-spec.md`를 고친다.** 3.3 이동을 스펙의 "화면" 절 내용으로 바꾸고(층 버튼판, 한 줄 최대 셋, 다른 층일 때만 전환, 밖과 `goTo`는 전환 없음, 제자리를 누르면 닫힘), 4.2의 예시 JSON과 설명에 `floor`와 값 형식을 더한다. 날짜 `(2026-12-18, 사용자 결정)`을 적는다.
- [ ] **Step 7: 에디터에서 1장을 직접 돌려 본다.** 이동 → 버튼판 → 같은 층 이동(전환 없음) → 17층 이동(전환, 눌러 건너뛰기). 돌려 보지 못했으면 못 했다고 보고한다.
- [ ] **Step 8: 커밋** — `다른 층으로 갈 때 층 전환을 보임`
