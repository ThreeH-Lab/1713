# Gemini 그림 요청 프롬프트 (1장)

Gemini에 붙여 넣어 1장 그림을 만드는 문서다. 그림의 파일 이름, 크기, 넣는 방법은 `art-list.md`가 기준이고, 이 문서는 그것을 그림 생성용 프롬프트로 옮긴 것이다.

프롬프트는 영어로 썼다. 그림 생성 모델이 영어 지시를 더 정확히 따르기 때문이다.

## 쓰는 순서

1. **화풍부터 정한다.** 아래 "사수 평소" 프롬프트로 한 장을 뽑는다. 마음에 들 때까지 "공통 화풍" 문단을 고쳐 가며 다시 뽑는다.
2. **확정한 그림을 기준 그림으로 삼는다.** 이후 모든 요청에 그 그림을 첨부하고 프롬프트 맨 앞에 이 문장을 붙인다.
   `Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly.`
3. **한 번에 한 장만 요청한다.** 여러 장을 한꺼번에 요청하면 화풍이 흔들린다.
4. 받은 그림을 아래 "파일 이름"으로 저장해 넘겨주면, 크기 맞추기와 배경 지우기는 Claude가 한다.

## Gemini로 만들 때 알아둘 점

- **비율**: 게임의 칸과 똑같은 비율은 고를 수 없다. 가장 가까운 비율로 뽑고 남는 부분을 잘라낸다. 그래서 중요한 것은 가장자리에 두지 않는다.

  | 종류 | 게임의 칸 | Gemini에 요청할 비율 | 잘라낼 곳 |
  |---|---|---|---|
  | 배경 | 1920 × 720 (8:3) | 21:9 | 위아래 조금 |
  | 인물 | 1040 × 1280 (13:16) | 4:5 | 거의 없음 |
  | 증거 | 280 × 280 (1:1) | 1:1 | 없음 |

- **투명 배경**: Gemini는 투명 배경을 만들지 못한다. 인물과 증거는 단색 초록 배경으로 뽑고 나중에 지운다.
- **한글**: 그림 속 한글은 자주 틀린다. 글자가 필요한 곳은 비워서 뽑고 나중에 얹는 쪽이 안전하다. 아래 프롬프트는 그렇게 쓰여 있다.
- **조사 지점 위치**: 배경의 물건이 `art-list.md`의 좌표와 조금 달라도 된다. 조사 지점의 위치는 데이터(JSON)에 있어서, 그림이 나온 뒤 그림에 맞춰 옮길 수 있다.
- **다른 게임의 이름을 프롬프트에 쓰지 않는다.** 특정 게임의 화면이나 캐릭터를 닮게 만들지 않는다(작업 규칙 3).

## 공통 화풍

모든 프롬프트 끝에 붙인다. 화풍을 바꾸고 싶으면 이 문단만 고친다.

```
Art style: modern Japanese visual-novel illustration for a mystery adventure game. Clean, confident ink line art with slightly varied line weight. Cel shading with two tones plus soft gradient accents. Realistic adult proportions, not chibi, not moe. Muted, slightly cool colour palette (slate blue, grey, off-white) with one warm accent colour. Sharp, expressive faces. Contemporary Seoul, South Korea, in 2026. No text, no letters, no logos, no watermark, no user interface.
```

## 인물 (3장)

사수는 30대 남성, 동기는 20대 후반 여성이다(`story-bible.md`의 주변 인물).

### `senior_normal` 사수, 평소

```
Character sprite for a visual novel. A Korean man in his mid-30s, an experienced office worker at a large Korean conglomerate. Competent and a little tired, kind but careful about what he says. Neat business attire: dress shirt with a loosened tie, dark slacks, an employee ID card on a lanyard around the neck with a blank card face. Short, tidy, natural black hair.

Pose: standing, facing the viewer, body turned very slightly to one side, arms relaxed, one hand holding a slim folder. Framed from the waist up, centred, with a little empty space above the head.

Expression: calm, a faint polite smile.

Background: a single flat pure green (#00FF00) with no shadows and no gradient, so the character can be cut out. No green anywhere on the character.

Aspect ratio 4:5, portrait.

[공통 화풍]
```

### `senior_troubled` 사수, 곤란함

`senior_normal`로 확정한 그림을 첨부하고 요청한다. 표정끼리 크기와 위치가 같아야 대화 중에 그림만 바꿔 끼울 수 있다.

```
Edit the attached character image. Keep everything exactly the same: the same person, the same clothes, the same pose, the same framing, the same size and position in the frame, the same flat green background.

Change only the face: a troubled, uneasy expression. Eyebrows drawn together, eyes looking slightly away to the side, lips pressed thin, as if asked about something they are not supposed to talk about. A single small sweat drop is acceptable. Do not exaggerate.
```

### `peer_normal` 동기, 평소

```
Character sprite for a visual novel. A Korean woman in her late 20s, a brand-new employee in her first week at a large Korean conglomerate. Friendly, a little nervous, eager. A new, slightly stiff suit, an employee ID card on a lanyard with a blank card face.

Pose: standing, facing the viewer, shoulders slightly raised, both hands holding a company welcome booklet with a blank cover. Framed from the waist up, centred, with a little empty space above the head.

Expression: an open, slightly awkward smile.

Background: a single flat pure green (#00FF00) with no shadows and no gradient. No green anywhere on the character.

Aspect ratio 4:5, portrait.

[공통 화풍]
```

## 배경 (5장)

배경에는 대화 상자와 인물이 겹친다. 그래서 사람을 크게 그리지 않고, 화면 아래쪽 가운데를 비워 둔다.

모든 배경 프롬프트에 이 문단을 넣는다(아래에는 이미 들어 있다).

```
Wide establishing shot at eye level. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip. Leave the lower centre of the image uncluttered, because a character sprite will stand there.
```

### `bg_street` 본사 정문 앞

피켓의 "28년"은 비워서 뽑고 나중에 얹는다.

```
Background illustration for a visual novel. Morning in front of the headquarters of a large Korean conglomerate in Seoul: a glass-and-stone office tower from the early 2000s, a wide main entrance with revolving doors, a paved plaza.

To the right of the entrance, an elderly Korean man in his late 60s stands alone holding a hand-made protest placard on a wooden stick. The placard is a plain white board with nothing written on it. He wears an old padded jacket and stands very still. He is small in the frame.

Several office workers in suits walk past towards the entrance. None of them look at him. They are small, seen from behind or from the side, with no detailed faces.

Mood: an ordinary, bright morning with something quietly wrong.

Wide establishing shot at eye level. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip. Leave the lower centre of the image uncluttered, because a character sprite will stand there.

[공통 화풍]
```

### `bg_office` 12층 사무실

```
Background illustration for a visual novel. The 12th-floor open-plan office of a large Korean conglomerate, daytime. Rows of desks with low partitions, monitors, office chairs, ceiling panel lights, large windows along one side with a view of the Seoul skyline. Tidy and corporate. No people.

Wide establishing shot at eye level. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip. Leave the lower centre of the image uncluttered, because a character sprite will stand there.

[공통 화풍]
```

### `bg_desk` 내 자리

누를 수 있는 물건 네 개가 서로 겹치지 않아야 한다.

```
Background illustration for a visual novel. A new employee's own desk in a Korean corporate office, seen from the seat, daytime. No people.

Four objects must be clearly visible, large, and well separated from each other:
1. Upper left: a document tray on the desk holding exactly two sheets of paper.
2. Upper centre: a single small handwritten note card lying on the desk. Its writing is only a few illegible pen strokes.
3. Upper right: the neighbouring desk of another new employee, with an empty ID card holder and a welcome booklet with a blank cover.
4. Lower centre: the desk's drawer unit, closed.

Also a monitor, a keyboard and a low partition, kept simple so they do not compete with the four objects.

Slightly elevated view of the desk surface. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip.

[공통 화풍]
```

### `bg_common` 12층 공용 공간

사수가 배경 안에 서 있다. `senior_normal`로 확정한 그림을 함께 첨부한다.

```
Background illustration for a visual novel. The shared common area on the 12th floor of a Korean corporate office, daytime.

Four things must be clearly visible, large, and well separated from each other, from left to right:
1. Left: a cork notice board on the wall with several printed sheets pinned to it. The sheets show only table grids with no readable text. Exactly one sheet has a yellow highlighter stripe across one row.
2. Centre left: a freestanding water dispenser.
3. Centre right: the person from the attached character image, standing beside a desk, seen at medium distance, same clothes and hair.
4. Right: a large office photocopier with a single sheet of paper lying on top.

Wide shot at eye level. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip.

[공통 화풍]
```

### `bg_corr` 17층 복도

명패 "자료 보관실"은 비워서 뽑고 나중에 얹는다. CCTV가 보는 방향이 단서이므로 꼭 확인한다.

```
Background illustration for a visual novel. A corridor on the 17th floor of a Korean corporate office tower at 10 pm. Empty, silent, lit only by dimmed ceiling lights and a green emergency exit glow. No people.

Three things must be clearly visible and well separated:
1. Left: a closed, locked office door with a small blank nameplate beside it.
2. Top centre: a ceiling-mounted CCTV dome camera. Its lens is clearly turned away from the far end of the corridor, pointing back towards the viewer and the elevators.
3. Right: the far end of the corridor, which is a plain, blank wall with no door and no window. The wall should feel slightly wrong: too clean, too wide.

Mood: quiet unease, not horror. No blood, no ghosts.

Wide shot at eye level, one-point perspective pushed to the right so the end wall sits on the right side. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip.

[공통 화풍]
```

## 증거 (6장)

수첩에서 140 × 140으로 작게 보인다. 물건 하나만 크게 그린다. 모든 증거 프롬프트의 앞뒤에 아래 문단을 붙인다.

```
Item icon for a visual-novel evidence notebook. One single object, large, centred, seen from a slight angle, with a thin dark outline. Background: a single flat pure green (#00FF00) with no shadows and no gradient. No green on the object. Aspect ratio 1:1.

OBJECT: [아래 표의 설명]

[공통 화풍]
```

| 파일 이름 | 증거 | `OBJECT`에 넣을 설명 |
|---|---|---|
| `ev_memo` | 환영 메모 | A small cream note card with three lines of handwriting drawn as illegible pen strokes, the strokes slanting to the right. |
| `ev_order` | 지시서 「나」 | A single sheet of formal company paper with a few lines of illegible handwriting and a signature at the bottom. The signature ends in a small dot. |
| `ev_note` | 전임자의 쪽지 | A small, creased scrap of paper with a strip of clear tape still stuck to its top edge, with one line of illegible handwriting. |
| `ev_power` | 17층 전력 명세 | A printed sheet showing a table grid with no readable text, with one row marked by a yellow highlighter stripe. |
| `ev_plan` | 17층 평면도 | A folded architectural floor plan, partly unfolded, showing a long corridor with rooms on both sides drawn in thin blue lines. |
| `ev_talk` | 사수의 말 | An open pocket notebook with a pen lying on it, the page showing two lines of illegible handwriting. |

## Gemini로 만들지 않는 그림

퍼즐 그림 네 장은 Gemini에 맡기지 않는다.

- **`p01_ref`, `p01_a`, `p01_b` (손글씨 종이)**: 정확한 한글 문장이 들어가야 하고, 서명 끝의 작은 차이가 퍼즐의 정답이다. 그림 생성 모델은 이 정도로 글자를 통제하지 못한다.
- **`p03_plan` (평면도)**: 호실 번호와 치수가 정확해야 하고, 누르는 영역의 좌표가 그림과 맞아야 한다.

이 네 장은 지금의 임시 그림(메뉴 `Tools > 1713 > Build Placeholder Art`)을 쓰거나, 손으로 만든다.

## 받은 그림 점검

- [ ] 그림 안에 엉뚱한 글자나 로고가 없다.
- [ ] 인물의 손가락 수와 사원증 줄이 자연스럽다.
- [ ] `senior_normal`과 `senior_troubled`를 겹쳐 봤을 때 얼굴 말고는 움직이지 않는다.
- [ ] 초록 배경이 인물의 옷이나 머리에 번지지 않았다.
- [ ] `bg_desk`, `bg_common`, `bg_corr`의 조사 물건이 모두 보이고 서로 겹치지 않는다.
- [ ] `bg_corr`의 CCTV가 복도 끝이 아니라 엘리베이터 쪽을 본다.
- [ ] `bg_street`의 직원들이 노인을 보지 않는다.
