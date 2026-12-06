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

## 퍼즐 그림 (4장)

퍼즐 그림은 글자와 모양이 정확해야 해서 다른 그림보다 실패하기 쉽다. 받은 그림을 아래 "꼭 확인할 것"과 대조하고, 틀리면 다시 뽑는다. 계속 틀리면 지금의 임시 그림(메뉴 `Tools > 1713 > Build Placeholder Art`)을 그대로 쓴다.

### 퍼즐 01 손글씨 종이: `p01_ref`, `p01_a`, `p01_b`

세 장을 **한 그림에 나란히** 뽑는다. 한 장씩 따로 뽑으면 펜, 종이, 서명이 장마다 달라져서 퍼즐이 되지 않는다(실제로 그렇게 실패했다). 한 그림으로 받은 뒤 Claude가 세 장으로 자른다.

- 비율 21:9로 뽑는다. 화풍 문단은 붙이지 않는다.
- 저장할 이름: `p01_all`

```
A flat, top-down scan of three separate square sheets of the same cream-coloured paper, laid side by side in one row with a clear gap between them, on a plain dark grey surface. All three sheets are the same size, the same paper, and written with the same black fountain pen. No hands, no pens, no other objects. Aspect ratio 21:9.

Each sheet has one handwritten Korean sentence in its upper half and one handwritten signature in its lower right. There is no other writing, printing, logo, letterhead or stamp on any sheet.

LEFT sheet. Sentence, exactly: "해원의 새 식구를 환영합니다."
MIDDLE sheet. Sentence, exactly: "연말 회식은 본사 강당에서 진행할 것."
RIGHT sheet. Sentence, exactly, wrapped onto two lines: "회식을 취소하고 그 비용을 유가족 장학재단에 보낼 것."

Write the Korean characters exactly as given.

Handwriting: the LEFT and MIDDLE sheets are written by the same elderly man, in identical upright handwriting. The RIGHT sheet is written by a different person carefully imitating him: it looks almost the same, but the letters lean slightly more to the right.

Signature: an abstract scribble of three connected loops that is not readable as any letters, Korean or Latin. On the LEFT and MIDDLE sheets the signature is IDENTICAL, and its last stroke sweeps clearly upward to the right like a rising tail, with no dot. On the RIGHT sheet the signature has the same three loops, but its last stroke stays level, does not rise, and ends in one small round dot.
```

#### 꼭 확인할 것

- [ ] 세 장의 한글 문장이 위의 문장과 글자 하나까지 같다.
- [ ] `p01_ref`와 `p01_a`의 서명이 같은 모양이고, 끝이 위로 올라간다.
- [ ] `p01_b`의 서명은 끝이 올라가지 않고 점으로 끝난다.
- [ ] `p01_b`의 글씨가 조금 더 누워 있지만, 한눈에 딴 사람 글씨로 보이지는 않는다.
- [ ] 문장과 서명 말고 다른 글자가 없다.

### 퍼즐 03 평면도: `p03_plan`

- 비율 21:9로 뽑는다. 게임의 칸(1400 × 600)과 같은 비율이라 자르지 않는다.
- **글자와 숫자는 넣지 않고 뽑는다.** 호실 번호와 치수는 정확해야 하므로 Claude가 그림 위에 얹는다. 오른쪽 끝 벽에는 치수를 적지 않는다(퍼즐의 정답).
- 누르는 영역의 위치는 그림이 나온 뒤 그림에 맞춰 데이터에서 옮긴다.

```
An architectural floor plan of one floor of an office tower, drawn as a clean technical blueprint: thin dark navy lines on off-white paper, flat top-down orthographic view, no perspective. The plan is one long horizontal rectangle that fills most of the image, with an even margin of blank paper on all four sides. Aspect ratio 21:9.

Layout from left to right, all inside the one long rectangle:
1. Far left, a narrow block split into two stacked rooms: an elevator hall on top (drawn with two elevator shaft squares) and a stairwell below (drawn with stair steps).
2. In the middle, a long straight corridor running horizontally through the centre of the building. Above the corridor, exactly SIX identical rectangular rooms in a row. Below the corridor, exactly SIX identical rectangular rooms in a row. Each room has one door opening onto the corridor. All twelve rooms are the same width, and each room is as wide as the left block.
3. Far right, the corridor ends at a solid wall. This end wall is drawn as a solid filled band that is unusually thick: half as wide as one room, and several times thicker than every other wall. It has no door and no window.

Above the building, one long thin dimension line with end ticks spanning the full length of the building. Below the building, a row of short dimension lines with end ticks: one under the left block and one under each of the six room columns, and NONE under the thick end wall.

Absolutely no text: no letters, no numbers, no room labels, no title block, no compass, no scale bar, no furniture. Only lines and the filled wall band.
```

#### 꼭 확인할 것

- [ ] 복도 위에 방이 정확히 6개, 아래에 정확히 6개다.
- [ ] 왼쪽에 엘리베이터 홀과 계단실이 위아래로 있다.
- [ ] 오른쪽 끝 벽이 다른 벽보다 눈에 띄게 두껍고, 문이 없다.
- [ ] 글자와 숫자가 하나도 없다.
- [ ] 두꺼운 벽 아래에는 치수선이 없다.

## 받은 그림 점검

- [ ] 그림 안에 엉뚱한 글자나 로고가 없다.
- [ ] 인물의 손가락 수와 사원증 줄이 자연스럽다.
- [ ] `senior_normal`과 `senior_troubled`를 겹쳐 봤을 때 얼굴 말고는 움직이지 않는다.
- [ ] 초록 배경이 인물의 옷이나 머리에 번지지 않았다.
- [ ] `bg_desk`, `bg_common`, `bg_corr`의 조사 물건이 모두 보이고 서로 겹치지 않는다.
- [ ] `bg_corr`의 CCTV가 복도 끝이 아니라 엘리베이터 쪽을 본다.
- [ ] `bg_street`의 직원들이 노인을 보지 않는다.
- [ ] 퍼즐 그림은 위 "퍼즐 그림" 절의 확인 항목을 따로 본다.
