# Gemini 그림 요청 프롬프트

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
- [ ] `p01_b`의 서명 끝이 점으로 끝나지만, 한눈에 딴 사람 글씨로 보이지는 않는다.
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

## 받은 그림 점검 (1장)

- [ ] 그림 안에 엉뚱한 글자나 로고가 없다.
- [ ] 인물의 손가락 수와 사원증 줄이 자연스럽다.
- [ ] `senior_normal`과 `senior_troubled`를 겹쳐 봤을 때 얼굴 말고는 움직이지 않는다.
- [ ] 초록 배경이 인물의 옷이나 머리에 번지지 않았다.
- [ ] `bg_desk`, `bg_common`, `bg_corr`의 조사 물건이 모두 보이고 서로 겹치지 않는다.
- [ ] `bg_corr`의 CCTV가 복도 끝이 아니라 엘리베이터 쪽을 본다.
- [ ] `bg_street`의 직원들이 노인을 보지 않는다.
- [ ] 퍼즐 그림은 위 "퍼즐 그림" 절의 확인 항목을 따로 본다.

## 2장 그림 (14장)

2장에 새로 필요한 그림이다. 1장에서 확정한 그림을 기준 그림으로 첨부해서 화풍을 맞춘다. 쓰는 순서와 주의할 점은 이 문서 맨 위와 같다.

| 종류 | 첨부할 기준 그림 | 비율 |
|---|---|---|
| 인물 | `senior_normal` | 4:5 |
| 배경 | `bg_office` (새 장소), 또는 고칠 그림 그 자체 | 21:9 |
| 증거 | `ev_note` | 1:1 |

모든 프롬프트 맨 앞에 이 문장을 붙이고(아래에는 이미 들어 있다), 맨 끝에 "공통 화풍" 문단을 붙인다. 그림을 고치는 요청(`bg_corr_cart`, `bg_desk`, `nanny_troubled`)에는 화풍 문단을 붙이지 않는다.

### 인물 (4장)

#### `guard_normal` 경비실장

1998년에는 회장의 운전기사였고 지금은 경비실장이다. 회장에게 충성하고 입이 무겁다.

```
Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly. Draw a different person.

Character sprite for a visual novel. A Korean man in his mid-60s, the head of security at a large Korean conglomerate's headquarters. He was the chairman's driver decades ago and is completely loyal. Stocky, upright posture, short grey hair, a weathered face with watchful eyes. A dark navy security uniform jacket with plain shoulder tabs, a plain tie, an employee ID card on a lanyard with a blank card face. No badges with text.

Pose: standing, facing the viewer, hands clasped behind his back. Framed from the waist up, centred, with a little empty space above the head.

Expression: polite but guarded, a faint fixed smile that does not reach the eyes.

Background: a single flat pure green (#00FF00) with no shadows and no gradient. No green anywhere on the character.

Aspect ratio 4:5, portrait.

[공통 화풍]
```

#### `nanny_normal` 청소 여사님, 평소

25년째 17층만 맡아 온 청소 담당이다. (해원의 유모라는 것은 이 장에서 밝히지 않는다. 그림에도 단서를 넣지 않는다.)

```
Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly. Draw a different person.

Character sprite for a visual novel. A Korean woman in her late 60s who has cleaned the same office floor for twenty-five years. Small, slightly stooped, strong hands. Grey hair tied back in a neat low bun. A plain light-blue cleaning uniform tunic with an apron, an employee ID card on a lanyard with a blank card face. A kind, tired face that has learned to give nothing away.

Pose: standing, facing the viewer, both hands resting on the handle of a mop that stands upright beside her. Framed from the waist up, centred, with a little empty space above the head.

Expression: calm and closed, lips together, looking straight at the viewer.

Background: a single flat pure green (#00FF00) with no shadows and no gradient. No green anywhere on the character.

Aspect ratio 4:5, portrait.

[공통 화풍]
```

#### `nanny_troubled` 청소 여사님, 곤란함

`nanny_normal`로 확정한 그림을 첨부하고 요청한다. 화풍 문단은 붙이지 않는다.

```
Edit the attached character image. Keep everything exactly the same: the same person, the same clothes, the same pose, the same framing, the same size and position in the frame, the same flat green background.

Change only the face: she has been caught out and is sad about it. Eyes lowered to one side, eyebrows slightly raised in the middle, lips pressed together. Not angry, not frightened. Do not exaggerate.
```

#### `chairman_normal` 회장 도윤식

따뜻하고 소탈해서 직원들에게 존경받는 창업주다. 이 그림만 보면 좋은 사람으로 보여야 한다. 악당처럼 그리지 않는다.

```
Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly. Draw a different person.

Character sprite for a visual novel. A Korean man in his late 60s, the founder and chairman of a large Korean conglomerate. Warm, modest and well loved by his employees. Silver hair neatly combed, a gentle lined face, kind eyes behind thin-rimmed glasses. A well-made but plain charcoal suit with no tie pin and no pocket square, a simple white shirt, a quiet tie. He looks like a favourite uncle, not like a tycoon.

Pose: standing, facing the viewer, leaning very slightly forward, both hands held out a little in front of him as if about to take someone's hand in both of his. Framed from the waist up, centred, with a little empty space above the head.

Expression: a warm, sincere smile.

Background: a single flat pure green (#00FF00) with no shadows and no gradient. No green anywhere on the character.

Aspect ratio 4:5, portrait.

[공통 화풍]
```

### 배경 (4장)

#### `bg_mail` 1층 우편실

`bg_office`를 첨부한다.

```
Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly.

Background illustration for a visual novel. The mail room on the ground floor of a Korean corporate office tower, daytime. No people.

Three things must be clearly visible, large, and well separated from each other, from left to right:
1. Left, in the lower half: a service counter with an open receipt ledger lying on it. The ledger shows only ruled lines, no readable writing.
2. Centre, in the upper half: tall metal shelving divided into compartments, one compartment for each floor, most of them holding parcels. Exactly one compartment in the middle is completely empty.
3. Right, in the lower half: a flat parcel weighing scale on a low table.

Also cardboard boxes and mail trolleys, kept simple so they do not compete with the three things.

Wide shot at eye level. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip.

[공통 화풍]
```

#### `bg_guard` 지하 1층 경비실

`bg_office`를 첨부한다. 경비실장이 배경 안에 앉아 있다. `guard_normal`을 확정한 뒤라면 그 그림도 함께 첨부한다.

```
Use the first attached image as the art style reference. Match its line weight, shading and colour palette exactly. If a second image of a man in a security uniform is attached, the man in this scene is that person.

Background illustration for a visual novel. The security office in the basement of a Korean corporate office tower. Windowless, lit by ceiling lights and the glow of screens.

Four things must be clearly visible, large, and well separated from each other:
1. Far left: a man in his mid-60s in a dark navy security uniform, sitting in an office chair, seen at medium distance.
2. Centre left, in the lower half: the end of a desk with a closed ring-binder logbook lying on it. Its cover is blank.
3. Centre, in the upper half: a wall of CCTV monitors, three rows of screens showing empty corridors and lobbies. No readable text on the screens.
4. Far right, in the lower half: a cardboard box on a low shelf holding a few umbrellas and a tumbler.

Wide shot at eye level. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip.

[공통 화풍]
```

#### `bg_corr_cart` 17층 복도 (카트)

1장의 `bg_corr`(게임에 넣은 그림)을 첨부하고 고쳐 달라고 한다. 화풍 문단은 붙이지 않는다. `nanny_normal`을 확정한 뒤에 뽑고, 그 그림도 함께 첨부한다.

```
Edit the first attached image, a corridor in an office tower. Keep the corridor exactly as it is: the same walls, doors, ceiling camera, end wall, perspective and drawing style. Do not move or redraw anything that is already there.

Change the time of day: early evening, the ceiling lights fully on, a little brighter than now.

Add two things:
1. In the middle of the corridor floor, between the left door and the end wall, a janitor's cleaning cart with a mop, a bucket and spray bottles. One taped cardboard parcel box sits on the cart among the cleaning things.
2. On the far right, standing against the right-hand wall, the woman from the second attached image, seen at medium distance, same clothes and hair, watching the cart.

Nothing may cover the blank end wall, the left door or the ceiling camera.
```

#### `bg_desk` 내 자리 (모니터 추가)

지금의 `bg_desk`에는 모니터가 없어서 2장의 "모니터" 조사 지점을 놓을 곳이 없다. 게임에 넣은 `bg_desk`를 첨부하고 고쳐 달라고 한다. 화풍 문단은 붙이지 않는다. 이 그림은 1장에서도 쓰인다.

```
Edit the attached image, an office desk seen from the seat. Keep everything exactly as it is: the document tray with two sheets on the left, the note card in the middle, the neighbouring desk with the ID card holder and booklet on the right, the drawer unit below, the partition, the perspective and the drawing style. Do not move or redraw any of them.

Add one thing: a computer monitor standing on the desk at the back, against the partition, in the empty space between the document tray and the note card. Its screen faces the viewer and shows only a soft pale glow with a few grey bars, no readable text. Add a thin keyboard in front of it.

The monitor must not cover or touch the tray, the note card or the neighbouring desk.
```

### 증거 (6장)

1장의 증거와 같은 틀을 쓴다. `ev_note`를 첨부하고, 아래 틀의 `OBJECT` 자리에 표의 설명을 넣는다.

```
Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly.

Item icon for a visual-novel evidence notebook. One single object, large, centred, seen from a slight angle, with a thin dark outline. Background: a single flat pure green (#00FF00) with no shadows and no gradient. No green on the object. Aspect ratio 1:1.

OBJECT: [아래 표의 설명]

Very important: there must be no readable writing of any kind. No Korean characters, no English words, no numbers. Any writing is an abstract scribble that cannot be read.

[공통 화풍]
```

| 파일 이름 | 증거 | `OBJECT`에 넣을 설명 |
|---|---|---|
| `ev_empno` | 내 사번 | An employee ID card in a clear holder on a dark lanyard. The card shows a grey silhouette where the photo would be and a few grey bars where the text would be. |
| `ev_flight` | 출장 중의 지시서 | A single sheet of formal company paper with a few lines of illegible handwriting and a signature ending in a dot, stamped at the top corner with a round red ink receipt stamp whose marks cannot be read. |
| `ev_loop` | 새벽의 13분 | A small security monitor on a stand, its screen showing an empty office corridor in pale blue-grey, with a thin curved arrow bending back on itself drawn across the screen. |
| `ev_parcel` | 없는 호실의 택배 | A closed cardboard parcel box sealed with brown tape, with a white shipping label covered in illegible scribbles. |
| `ev_sheet` | 상자 속 악보 | A thin, worn piano sheet-music booklet lying open, showing staff lines and notes, with a small plain shampoo bottle lying beside it. |
| `ev_nanny` | 청소 여사님의 말 | A pair of yellow rubber cleaning gloves folded over the rim of a small grey bucket. |

### Gemini로 만들지 않는 그림

- **`p05_screens` (CCTV 화면 출력물)**: 시각과 자리가 정확해야 한다. `PlaceholderArtBuilder`가 그린 그림을 쓴다. 자리는 `art-list.md`의 "2026-12-17에 더한 퍼즐 그림"에 있다. (`p06_ledger`는 퍼즐 06이 표로 바뀌어 쓰이지 않는다.)

### 받은 그림 점검 (2장)

- [ ] 인물 네 장이 1장의 사수, 동기와 같은 그림체로 보인다.
- [ ] `nanny_normal`과 `nanny_troubled`를 겹쳐 봤을 때 얼굴 말고는 움직이지 않는다.
- [ ] 회장이 따뜻한 사람으로 보인다. 음흉하거나 위압적으로 보이면 다시 뽑는다.
- [ ] `bg_corr_cart`가 1장의 `bg_corr`와 같은 복도다. 문, CCTV, 끝 벽이 그대로 있고 카트와 여사님이 그것들을 가리지 않는다.
- [ ] `bg_desk`의 결재함, 메모지, 옆자리, 서랍이 그대로 있고 모니터가 그것들을 가리지 않는다.
- [ ] `bg_mail`의 선반에 빈 칸이 하나 있다.
- [ ] 어느 그림에도 읽히는 글자가 없다.

## 3장 그림 (12장)

3장에 새로 필요한 그림이다. 쓰는 순서와 주의할 점은 이 문서 맨 위와 같고, 기준 그림을 첨부하는 방식은 2장과 같다.

| 종류 | 첨부할 기준 그림 | 비율 |
|---|---|---|
| 인물 | `senior_normal`, 또는 고칠 그림 그 자체 | 4:5 |
| 배경 | `bg_office` | 21:9 |
| 증거 | `ev_note` | 1:1 |

그림을 고치는 요청(`father_soft`, `guard_troubled`)에는 화풍 문단을 붙이지 않는다.

### 인물 (3장)

#### `father_normal` 서진의 아버지

28년째 본사 앞에서 피켓을 들고 서 있는 사람이다. 1장 `bg_street`의 노인과 같은 사람이어야 한다. `senior_normal`(화풍)과 `bg_street`(같은 사람)를 함께 첨부한다.

미친 사람이나 불쌍한 사람으로 그리지 않는다. 28년 동안 한 가지를 놓지 않은 사람이다.

```
Use the first attached image as the art style reference. Match its line weight, shading and colour palette exactly. Draw a different person.

The second attached image shows a small figure of an old man holding a placard beside a building entrance. Draw that same man, close up: the same grey hair, the same dark padded jacket.

Character sprite for a visual novel. A Korean man in his late 60s who has stood alone in front of a company headquarters every day for twenty-eight years. A former factory worker. Thin, weathered by the sun and wind, a straight back, rough hands. Short grey hair, deep lines around the eyes and mouth. An old dark grey-green padded jacket, worn but clean, zipped to the collar. No placard in this image.

Pose: standing, facing the viewer, hands at his sides. Framed from the waist up, centred, with a little empty space above the head.

Expression: steady and unbending. Tired eyes that do not look away. Not angry, not pitiful.

Background: a single flat pure green (#00FF00) with no shadows and no gradient. No green anywhere on the character.

Aspect ratio 4:5, portrait.

[공통 화풍]
```

#### `father_soft` 아버지, 누그러진 얼굴

`father_normal`로 확정한 그림을 첨부하고 요청한다. 딸에게 "한 번만 와라"고 할 때와, 묘지에서 "서두르지 않으마"라고 할 때 쓴다.

```
Edit the attached character image. Keep everything exactly the same: the same person, the same clothes, the same pose, the same framing, the same size and position in the frame, the same flat green background.

Change only the face: the hardness goes out of it. He is looking at his grown daughter. Eyebrows relaxed, eyes softer and a little wet, the mouth almost a smile but not quite. Do not exaggerate. He does not cry.
```

#### `guard_troubled` 경비실장, 곤란함

2장의 `guard_normal`(게임에 넣은 그림)을 첨부하고 요청한다.

```
Edit the attached character image. Keep everything exactly the same: the same person, the same uniform, the same pose, the same framing, the same size and position in the frame, the same flat green background.

Change only the face: the polite smile is gone. He has been caught in a lie and is deciding how much to admit. Jaw set, eyes narrowed and fixed on the viewer, one eyebrow slightly lowered. Not frightened. Do not exaggerate.
```

### 배경 (2장)

#### `bg_sec` 비서실

`bg_office`를 첨부한다.

```
Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly.

Background illustration for a visual novel. The chairman's secretarial office on the top floor of a Korean conglomerate's headquarters, daytime. Quieter and more expensive than an ordinary office: dark wood panelling, thick carpet, soft light. No people.

Four things must be clearly visible, large, and well separated from each other, from left to right:
1. Far left, in the lower half: a secretary's desk with a computer monitor facing the viewer. The screen shows only a soft pale glow with a few grey bars, no readable text.
2. Centre left: a tall wooden filing cabinet with rows of labelled drawers. The labels are blank.
3. Centre right: a tall, heavy, closed double door of dark wood leading to the chairman's own office. No nameplate text.
4. Far right, in the lower half: a larger, older desk, the chief secretary's, with a rubber stamp and a red ink pad lying on it.

Wide shot at eye level. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip.

[공통 화풍]
```

#### `bg_grave` 묘지

`bg_office`(화풍)를 첨부한다. `father_normal`을 확정한 뒤에 뽑고, 그 그림도 함께 첨부한다. 묘비의 글자는 비워서 뽑는다. "도해원 1989 – 1998"은 나중에 얹는다.

```
Use the first attached image as the art style reference. Match its line weight, shading and colour palette exactly. The man in this scene is the person in the second attached image, with the same hair and the same padded jacket.

Background illustration for a visual novel. A family burial plot in a large cemetery on a hillside outside Seoul, on a clear, cold Sunday morning. Low stone walls, clipped grass, bare trees, pale sky. Quiet and well kept. This is a wealthy family's plot.

Three things must be clearly visible, large, and well separated from each other:
1. Left: the old man from the second image, standing, seen at medium distance from the side, looking down at the grave. His hands are empty.
2. Centre: one upright granite headstone in the Korean style, taller than it is wide, with a completely blank polished face. No carved or written characters of any kind.
3. Centre, on the ground directly in front of the headstone: a small fresh bunch of white chrysanthemums.

No other people. No other headstones close to these three things.

Wide shot at eye level. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip.

[공통 화풍]
```

### 증거 (7장)

1장, 2장과 같은 틀을 쓴다. `ev_note`를 첨부하고, 아래 틀의 `OBJECT` 자리에 표의 설명을 넣는다.

```
Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly.

Item icon for a visual-novel evidence notebook. One single object, large, centred, seen from a slight angle, with a thin dark outline. Background: a single flat pure green (#00FF00) with no shadows and no gradient. No green on the object. Aspect ratio 1:1.

OBJECT: [아래 표의 설명]

Very important: there must be no readable writing of any kind. No Korean characters, no English words, no numbers. Any writing is an abstract scribble that cannot be read.

[공통 화풍]
```

| 파일 이름 | 증거 | `OBJECT`에 넣을 설명 |
|---|---|---|
| `ev_former` | 전임자의 행방 | A single page from a personnel list: a printed table grid of illegible scribbles, with one row circled in red pen. |
| `ev_former_talk` | 전임자의 말 | An open laptop whose screen shows a messenger window: a few rounded speech bubbles on the left and one on the right, all of them empty of text. |
| `ev_driver` | 경비실장의 말 | A dark navy security guard's cap with a plain badge, and an old car key on a worn leather key fob resting on its brim. |
| `ev_caretaker` | 여사님의 고백 | A neatly folded light-blue cleaning cloth with one small, faded child's hairpin lying on top of it. |
| `ev_father` | 본사 앞의 노인 | A hand-made protest placard: a plain white board nailed to a wooden stick, the board weathered and rain-stained, completely blank. |
| `ev_transfer` | 갑작스러운 발령 | Two cardboard moving boxes stacked one on the other, packed with office things, with a blank desk nameplate lying on top. |
| `ev_files` | 아버지의 자료 | A thick, old ring binder, worn at the corners and overstuffed with yellowed newspaper clippings and paper tabs sticking out of its edges. |

### 받은 그림 점검 (3장)

- [ ] 아버지가 `bg_street`의 피켓 든 노인과 같은 사람으로 보인다(회색 머리, 어두운 패딩).
- [ ] 아버지가 미친 사람이나 불쌍한 사람으로 보이지 않는다.
- [ ] `father_normal`과 `father_soft`, `guard_normal`과 `guard_troubled`를 겹쳐 봤을 때 얼굴 말고는 움직이지 않는다.
- [ ] `bg_grave`의 묘비 면이 완전히 비어 있다. 글자는 나중에 얹는다.
- [ ] `bg_grave`에서 아버지, 묘비, 꽃이 서로 떨어져 있다.
- [ ] `bg_sec`의 컴퓨터, 캐비닛, 회장실 문, 비서실장 자리가 모두 보이고 서로 겹치지 않는다.
- [ ] `ev_father`의 피켓이 비어 있다.
- [ ] 어느 그림에도 읽히는 글자가 없다.

### 3장에서 만들지 않는 그림

- **사수가 떠난 뒤의 12층**: 따로 만들지 않는다. `bg_common`을 사람 없이 다시 뽑고(아래 "사람 없는 배경"), 사수는 조사 지점의 인물 그림으로 세운다. 발령 뒤에는 인물 그림만 치운다.

## 사람 없는 배경 (4장)

말을 걸 수 있는 사람은 배경에서 뺀다. 조사 화면에서는 인물 그림이 그 자리에 서기 때문이다. 새로 그리지 않고 **지금 쓰는 배경을 첨부해서 사람만 지워 달라고** 요청한다. 그래야 물건의 자리가 그대로 남아 조사 지점을 다시 맞추지 않아도 된다.

- 첨부할 그림은 `Assets/Game/Art/Final/`에 있는 지금의 배경이다. 처음에 받은 원본(`Downloads\1713-assets`)이 남아 있으면 그쪽이 더 좋다. 묘비 글자 같은 덧칠이 없기 때문이다.
- 한 번에 한 장만 요청한다. 화풍 기준 그림은 붙이지 않아도 된다. 고치는 요청은 원래 그림의 화풍을 따른다.
- 받은 그림은 같은 파일 이름으로 `Downloads\1713-assets`에 저장한다.

### `bg_common` 12층 공용 공간 (사수 지우기)

```
Edit the attached image. Remove the man in the white shirt who is standing in the middle of the office, and remove the second person partly visible behind him. Fill the area where they stood with what would be behind them: the office floor, the desks and partitions, the office chairs and the windows with the city view, continuing the existing lines and perspective.

Keep everything else exactly as it is: the notice board on the left wall, the water dispenser and the bin, the copier on the right, the ceiling, the lighting, the camera angle, the art style, the line weight and the colours. Do not add any people. Do not add any text. Same aspect ratio and framing as the attached image.
```

### `bg_guard` 지하 1층 경비실 (경비실장 지우기)

```
Edit the attached image. Remove the grey-haired security guard in the dark uniform who is standing on the left, and remove any other person visible behind him. Fill the area where he stood with what would be behind him: the desk with the two monitors on the left, the office chair, the wall and the floor, continuing the existing lines and perspective.

Keep everything else exactly as it is: the wall of CCTV screens, the logbook on the end of the desk, the empty chair, the cardboard lost-and-found box with umbrellas on the right, the lighting, the camera angle, the art style, the line weight and the colours. Do not add any people. Do not add any text. Same aspect ratio and framing as the attached image.
```

### `bg_corr_cart` 17층 복도, 카트 (청소 여사님 지우기)

```
Edit the attached image. Remove the elderly cleaning woman holding a mop on the right side of the corridor, together with her mop and her shadow. Fill the area where she stood with the plain corridor wall, the skirting board and the floor, continuing the existing lines and perspective.

Keep everything else exactly as it is: the double door and the nameplate on the left, the ceiling camera, the fire hose cabinet, the cleaning cart with the cardboard box in the middle, the blank white wall at the end of the corridor, the lighting, the camera angle, the art style, the line weight and the colours. Do not add any people. Do not add any text. Same aspect ratio and framing as the attached image.
```

### `bg_grave` 묘지 (아버지 지우기)

```
Edit the attached image. Remove the grey-haired man in the dark green padded jacket who is standing on the left. Fill the area where he stood with what would be behind him: the low stone wall with roof tiles, the bare trees, the distant hills, the dry grass and the stone path, continuing the existing lines and perspective.

Keep everything else exactly as it is: the headstone and the grave mound, the white chrysanthemums in front of the headstone, the terraced graves on the hillside, the sky, the camera angle, the art style, the line weight and the colours. Keep the face of the headstone as it is in the attached image. Do not add any people. Do not add any new text. Same aspect ratio and framing as the attached image.
```

### 받은 그림 점검

- [ ] 사람이 완전히 사라졌다. 그림자나 발, 손에 든 물건이 남지 않았다.
- [ ] 사람이 서 있던 자리가 얼룩이나 빈 면이 아니라 뒤의 물건으로 자연스럽게 이어진다.
- [ ] 나머지 물건의 자리가 원래 그림과 같다. 조사 지점(게시판, 복사기, 점검 일지, 카트, 묘비 등)이 움직이지 않았다.
- [ ] 새로 생긴 글자나 사람이 없다.
- [ ] `bg_grave`의 묘비 글자가 깨졌으면 알려 준다. 빈 면으로 다시 받아 글자를 얹으면 된다.

### 지우지 않는 그림

- `bg_street`: 출근하는 사람들과 멀리 피켓을 든 아버지는 그대로 둔다. 멀리 작게 보이는 풍경이고, 허리 위 인물 그림을 세울 자리가 아니다.

## 4장 그림 (16장)

4장에 새로 필요한 그림이다. 쓰는 순서와 주의할 점은 이 문서 맨 위와 같고, 기준 그림을 첨부하는 방식은 2장, 3장과 같다. 장면 설명은 `chapter-4.md`에 있다.

| 종류 | 장수 | 첨부할 기준 그림 | 비율 |
|---|---|---|---|
| 인물 | 4 | `senior_normal`, 또는 고칠 그림 그 자체 | 4:5 |
| 배경 | 4 | `bg_sec` (새 장소), 또는 고칠 그림 그 자체 | 21:9 |
| 퍼즐 | 1 | `bg_corr_cart` | 21:9 |
| 증거 | 7 | `ev_note` | 1:1 |

- 새로 그리는 요청은 맨 끝에 "공통 화풍" 문단을 붙인다. 그림을 고치는 요청(`haewon_down`, `advisor_troubled`, `bg_corr_night`)에는 붙이지 않는다.
- **배경에는 사람을 그리지 않는다.** 해원과 고문은 인물 그림으로 조사 지점에 선다. 그래서 `bg_room`과 `bg_advisor`는 화면 가운데를 비워 둔다.
- **뽑는 순서**: 해원(`haewon_normal`)을 가장 먼저 뽑는다. 4장의 얼굴이 되는 그림이라 여기서 여러 번 다시 뽑게 된다. 그다음 고문, 배경 넷, 퍼즐, 증거 순이다.

### 인물 (4장)

#### `haewon_normal` 도해원, 평소

37세. 서류로는 아홉 살에 죽은 사람이다. 열두 살부터 창 없는 방에서 살았고, 15년째 아버지의 글씨로 회사를 움직여 왔다. `senior_normal`(화풍)을 첨부한다. `chairman_normal`도 함께 첨부하면 아버지와 닮은 데가 생긴다.

유령이나 갇힌 피해자처럼 그리지 않는다. 여사님의 말대로 "무서운 사람이 아니다". 차분하고 똑똑하고, 오래 혼자 있었던 사람이다.

```
Use the first attached image as the art style reference. Match its line weight, shading and colour palette exactly. Draw a different person. If a second image of an elderly man in glasses is attached, this woman is his daughter: give her a faint family resemblance around the eyes, nothing more.

Character sprite for a visual novel. A Korean woman aged 37 who has lived indoors, in one windowless room, since she was twelve. She has not been in sunlight for decades: pale skin, slight build, very upright and still. Intelligent, composed, quietly spoken, used to being alone. She is not a ghost and not a prisoner; she looks like someone who works at a desk all night. Long straight black hair tied loosely at the nape, a few strands loose, clearly cut by herself. No make-up. Plain, clean, comfortable indoor clothes that are a little out of date: a soft grey-blue knitted cardigan over a simple white collared blouse. No jewellery, no employee ID card, no lanyard. A faint ink stain on the fingers of her right hand.

Pose: standing, facing the viewer, hands loosely clasped in front of her at the waist. Framed from the waist up, centred, with a little empty space above the head.

Expression: calm and attentive, looking straight at the viewer, the very slight beginning of a smile. She has been waiting for this visitor for a long time.

Background: a single flat pure green (#00FF00) with no shadows and no gradient. No green anywhere on the character.

Aspect ratio 4:5, portrait.

[공통 화풍]
```

#### `haewon_down` 도해원, 고개를 숙인 얼굴

`haewon_normal`로 확정한 그림을 첨부하고 요청한다. 비상구 이야기, 피아노를 대신 배운 이야기, 고백을 할 때 쓴다.

```
Edit the attached character image. Keep everything exactly the same: the same person, the same hair, the same clothes, the same pose, the same framing, the same size and position in the frame, the same flat green background.

Change only the face and the tilt of the head: her head is lowered slightly and her eyes look down and to one side, away from the viewer. The faint smile is gone. Eyebrows very slightly drawn together. She is saying something she has carried alone for twenty-eight years. She does not cry. Do not exaggerate.
```

#### `advisor_normal` 고문, 평소

60대 후반. 1998년 화재의 담당 경찰이었고, 퇴직한 이듬해에 그룹의 고문이 됐다. `senior_normal`을 첨부한다.

```
Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly. Draw a different person.

Character sprite for a visual novel. A Korean man in his late 60s, a retired police detective who has spent the last two decades as a well-paid adviser to a large conglomerate. Heavy-set, broad shoulders gone soft, thinning grey hair combed back, heavy eyelids, deep lines beside the mouth. He still stands like a policeman. An expensive dark brown three-piece suit that is slightly too tight, a plain tie, no glasses, no employee ID card. A man who is used to being the one asking the questions.

Pose: standing, facing the viewer, one hand in his trouser pocket, the other hanging at his side. Framed from the waist up, centred, with a little empty space above the head.

Expression: dismissive and unhurried, chin slightly raised, a thin patient smile, eyes half closed as if the visitor is not worth much of his time.

Background: a single flat pure green (#00FF00) with no shadows and no gradient. No green anywhere on the character.

Aspect ratio 4:5, portrait.

[공통 화풍]
```

#### `advisor_troubled` 고문, 곤란함

`advisor_normal`로 확정한 그림을 첨부하고 요청한다.

```
Edit the attached character image. Keep everything exactly the same: the same person, the same suit, the same pose, the same framing, the same size and position in the frame, the same flat green background.

Change only the face: the thin smile is gone and the chin has come down. His eyes are fully open now and fixed on the viewer, then tired. He looks like a man who has slept badly for twenty-eight years and has just been told why. Jaw slack rather than set. Not frightened, not angry. Do not exaggerate.
```

### 배경 (4장)

#### `bg_lobby` 1층 로비, 목요일 밤

`bg_sec`(화풍)를 첨부한다. 조사 지점은 왼쪽부터 엘리베이터, 정문, 안내 데스크다.

```
Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly.

Background illustration for a visual novel. The ground-floor lobby of a Korean conglomerate's headquarters tower at ten past eleven at night. A large stone-and-glass lobby from the early 2000s with a polished floor. Only half of the ceiling lights are on, so the space is dim, with long reflections on the floor. Completely empty. No people.

Three things must be clearly visible, large, and well separated from each other, from left to right:
1. Left: a pair of brushed-steel elevator doors set in a stone wall. One of them stands open, with warm light spilling out of the empty elevator car onto the floor.
2. Centre, further away: the main entrance, a glass wall with a revolving door in the middle. Beyond the glass, an empty plaza at night under street lamps.
3. Right, in the lower half: a long reception desk with nobody behind it, its small desk lamp switched off.

Mood: quiet, a moment of decision. Not horror. No blood, no ghosts.

Wide shot at eye level. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip. Leave the lower centre of the image uncluttered.

[공통 화풍]
```

#### `bg_corr_night` 17층 복도, 밤

새로 그리지 않는다. 게임에 넣은 `bg_corr_cart`를 첨부하고 고쳐 달라고 한다. 그래야 낮의 복도와 같은 복도로 보이고, 조사 지점(문, 카메라, 복도 끝)을 다시 맞추지 않아도 된다. 화풍 문단은 붙이지 않는다.

```
Edit the attached image, a corridor in an office tower. Keep the corridor exactly as it is: the same walls, the double door and nameplate on the left, the ceiling camera, the fire hose cabinet, the blank white wall at the end, the carpet, the perspective, the framing and the drawing style. Do not move or redraw any of them.

Make two changes:
1. Remove the cleaning cart in the middle of the corridor completely, with its buckets, bottles and cardboard boxes and its shadow. Fill the space with the plain carpet and the end wall behind it.
2. Change the time to after eleven at night with all ceiling lights switched off. The only light is the green glow of the emergency exit sign above the corridor, which reaches along the carpet to the blank end wall. Everything else is in deep blue-grey shadow, but the door, the camera and the end wall must still be clearly readable.

Do not add any people. Do not add any light on the ceiling camera. Do not add or change any text. Mood: quiet, not horror. Same aspect ratio and framing as the attached image.
```

#### `bg_room` 1713호

`bg_sec`(화풍)를 첨부한다. 조사 지점은 왼쪽부터 책상, 벽의 사진, (가운데에 해원이 선다), 피아노, 문이다.

초라한 감방처럼 그리지 않는다. 25년 동안 한 사람이 정돈하며 산 방이다. 창이 없다는 것만 이상하다.

```
Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly.

Background illustration for a visual novel. A hidden one-room living space inside an office tower, where one woman has lived for twenty-five years. It has NO windows at all: every wall is solid. It is tidy, warm and well kept, like a careful person's studio flat, lit only by one desk lamp and a small standing lamp, so the corners fall into soft shadow. No people.

Four things must be clearly visible, large, and well separated from each other, from left to right:
1. Far left, in the lower half: a wooden writing desk with a lit desk lamp, a neat stack of paper, a fountain pen and an ink bottle.
2. Centre left, in the upper half: a wall densely covered with dozens of small pinned photographs, all of them portraits of young people in graduation gowns or school uniforms. The photographs are too small for any face to be drawn in detail. No readable writing.
3. Centre right: an old upright piano against the wall with its keyboard cover open and a sheet-music booklet on the stand.
4. Far right: a plain flush door with no window, and a heavy sliding bolt on the inside of it.

Behind these, against the back wall, a narrow single bed, neatly made, kept simple so it does not compete with the four things. The middle of the room, between the photograph wall and the piano, is empty floor.

Wide shot at eye level. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip. Leave the centre of the image uncluttered, because a character sprite will stand there.

[공통 화풍]
```

#### `bg_advisor` 고문의 사무실

`bg_sec`(화풍)를 첨부한다. 조사 지점은 왼쪽부터 표창장, (가운데에 고문이 선다), 금고다. 사옥 이전을 앞두고 짐을 싸는 중이다.

```
Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly.

Background illustration for a visual novel. A senior adviser's private office on the 20th floor of a Korean conglomerate's headquarters, on a grey afternoon. Dark wood, leather, a large window with a view of the Seoul skyline. The office is half packed for a move: open cardboard moving boxes, some shelves already emptied. No people.

Three things must be clearly visible, large, and well separated from each other, from left to right:
1. Left, in the upper half, on the wall: one framed commendation certificate with a gold seal and a ribbon. The certificate shows only a few lines of illegible scribble, no readable text.
2. Centre, further back: a heavy executive desk with a leather chair pushed in behind it. The floor in front of the desk is empty.
3. Far right, in the lower half, in the corner: an old-fashioned steel safe with a combination dial, scratched and decades older than everything else in the room. It stands apart from the moving boxes. Its door is closed.

Wide shot at eye level. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip. Leave the lower centre of the image uncluttered, because a character sprite will stand there.

[공통 화풍]
```

### 퍼즐 그림 (1장)

#### 퍼즐 09 벽의 어디를 두드릴까: `p09_wall`

복도 끝의 벽을 정면에서 본 그림이다. 벽은 다섯 칸으로 나뉘어 있고, **넷째 칸 앞의 카펫만 닳아 있다.** 이것이 퍼즐의 유일한 단서다. 게임에 넣은 `bg_corr_cart`를 첨부해서 같은 벽과 같은 카펫으로 보이게 한다.

- 비율 21:9로 뽑는다. 게임의 칸(1400 × 600)과 같은 비율이라 자르지 않는다.
- 누르는 영역의 위치는 그림이 나온 뒤 그림에 맞춰 데이터에서 옮긴다.
- 닳은 자리가 너무 뚜렷하면 퍼즐이 되지 않고, 안 보이면 풀 수 없다. "가만히 보면 보이는" 정도가 맞다.

```
Use the attached image as the reference for the art style, the wall colour and the carpet. This new picture shows the blank white wall at the far end of that corridor, seen straight on from close up.

A flat, frontal, symmetrical view with no perspective: the end wall fills the upper two thirds of the image from edge to edge, and the grey office carpet fills the lower third. A dark skirting board runs along the bottom of the wall. It is night and the lights are off; the scene is lit by a soft pool of torchlight and a faint green glow from the left, but everything is clearly visible.

The wall is divided into exactly FIVE identical tall vertical panels of equal width, side by side, separated only by very thin, faint vertical seams. All five panels are completely identical and completely blank: no door, no handle, no hinge, no keyhole, no card reader, no sign, no mark, no stain.

The carpet is where the difference is. In front of the FOURTH panel, counting from the left, there is one small patch of carpet, about the width of a person standing, directly against the skirting board, where the pile has been worn flat and slightly paler by someone standing in exactly that spot every day for many years. The carpet in front of the other four panels is even and untouched. The worn patch is subtle: noticeable when looked for, not highlighted or outlined.

No people, no furniture, no objects on the floor. No text, no letters, no numbers. Aspect ratio 21:9.

[공통 화풍]
```

##### 꼭 확인할 것

- [ ] 벽의 칸이 정확히 다섯이고 폭이 같다.
- [ ] 다섯 칸이 모두 똑같다. 문틀, 손잡이, 얼룩 같은 것이 어느 칸에도 없다.
- [ ] 카펫이 닳은 자리가 왼쪽에서 넷째 칸 앞에만 있다.
- [ ] 닳은 자리가 한눈에 튀지는 않지만, 바닥을 보라는 힌트를 듣고 보면 찾을 수 있다.
- [ ] 글자와 숫자가 없다.

### 증거 (7장)

1~3장과 같은 틀을 쓴다. `ev_note`를 첨부하고, 아래 틀의 `OBJECT` 자리에 표의 설명을 넣는다.

```
Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly.

Item icon for a visual-novel evidence notebook. One single object, large, centred, seen from a slight angle, with a thin dark outline. Background: a single flat pure green (#00FF00) with no shadows and no gradient. No green on the object. Aspect ratio 1:1.

OBJECT: [아래 표의 설명]

Very important: there must be no readable writing of any kind. No Korean characters, no English words, no numbers. Any writing is an abstract scribble that cannot be read.

[공통 화풍]
```

| 파일 이름 | 증거 | `OBJECT`에 넣을 설명 |
|---|---|---|
| `ev_thursday` | 목요일 밤의 시간 | A round analogue office wall clock with a plain white face, simple tick marks instead of numerals, and its hands pointing to eleven o'clock. |
| `ev_door` | 벽 안의 문 | A section of plain white wall in which a tall flush door, with no handle and no frame, stands open by a hand's width, with a thin line of warm lamplight showing through the gap. |
| `ev_drafts` | 지시서의 초안 | A small neat stack of formal company paper, the top sheet covered with a few lines of illegible handwriting in wet black ink, with a fountain pen lying across it and an open ink bottle beside it. |
| `ev_haewon` | 도해원 | An old brass door key lying on top of a small passport-style booklet with a completely blank dark cover. Both are clean and have clearly never been used. |
| `ev_sister` | 무덤의 아이 | Two small rectangular children's name badges with safety pins, lying side by side and overlapping slightly, as if they have been swapped. Both badge faces are completely blank. |
| `ev_confession` | 해원의 고백 | A short white candle stub, burned most of the way down and not lit, standing on a small plain saucer. |
| `ev_report` | 감식 보고서 원본 | An old yellowed paper document folder tied shut with string, with a faded round red ink stamp on the cover whose marks cannot be read, and the corner of a sheet with a line drawing of an electrical fuse panel sticking out of it. |

### 4장에서 만들지 않는 그림

- **`p10_a`, `p10_b`, `p10_c` (지시서 넉 장)**: 만들지 않는다. 퍼즐 10은 종이, 날짜, 글씨를 적은 표로 보여 준다. 넉 장의 글씨가 같고 잉크로만 가를 수 있다는 것이 문제라서, 그림보다 표가 정확하다.
- **비서실, 낮의 17층 복도**: `bg_sec`와 `bg_corr_cart`를 그대로 쓴다.

### `bg_sec` 비서실 (가방과 외투 걸이 더하기, 선택)

4장의 비서실에는 "내 가방"과 "퇴근" 조사 지점이 있는데, 지금의 `bg_sec`에는 가방도 나가는 곳도 그려져 있지 않다. 그림을 고치기로 하면 게임에 넣은 `bg_sec`를 첨부하고 아래처럼 요청한다. 화풍 문단은 붙이지 않는다. 이 그림은 3장에서도 쓰인다. 고치지 않기로 하면 이 요청은 건너뛴다.

```
Edit the attached image, a secretarial office. Keep everything exactly as it is: the secretary's desk and monitor on the left, the wooden filing cabinet, the heavy double door, the older desk with the stamp and ink pad on the right, the panelling, the carpet, the lighting, the perspective and the drawing style. Do not move or redraw any of them.

Add two things:
1. On the floor at the left end of the secretary's desk, leaning against the desk: a woman's plain dark leather shoulder bag, large enough to hold a thick binder, with its flap closed.
2. Against the wall between the filing cabinet and the double door: a slim wooden coat stand with one plain beige trench coat hanging on it.

The new things must not cover or touch the monitor, the filing cabinet drawers, the double door or the older desk. Do not add any people. Do not add any text.
```

### 받은 그림 점검 (4장)

- [ ] 해원이 유령이나 환자처럼 보이지 않는다. 차분하고 똑똑한 사람으로 보인다. 무섭게 보이면 다시 뽑는다.
- [ ] 해원에게 사원증이 없다.
- [ ] `haewon_normal`과 `haewon_down`, `advisor_normal`과 `advisor_troubled`를 겹쳐 봤을 때 얼굴(해원은 고개 기울기까지) 말고는 움직이지 않는다.
- [ ] `bg_lobby`, `bg_room`, `bg_advisor`에 사람이 없다.
- [ ] `bg_room`에 창이 하나도 없다. 책상, 사진 벽, 피아노, 문이 모두 보이고 가운데가 비어 있다.
- [ ] `bg_room`의 문 안쪽에 잠금쇠가 보인다.
- [ ] `bg_corr_night`가 낮의 복도와 같은 복도다. 카트가 사라졌고, 문, 카메라, 끝 벽이 그대로 있다. 명패 글자가 깨졌으면 알려 준다.
- [ ] `bg_corr_night`의 카메라에 빨간 불이 없다(대사에서 꺼져 있다고 한다).
- [ ] `bg_advisor`의 금고가 이삿짐 상자와 떨어져 있고 닫혀 있다.
- [ ] `p09_wall`은 위 "꼭 확인할 것"을 따로 본다.
- [ ] `ev_sister`의 이름표 두 개가 비어 있다.
- [ ] 어느 그림에도 읽히는 글자가 없다.

## 5장 그림 (9장)

5장에 새로 필요한 그림이다. 쓰는 순서와 주의할 점은 이 문서 맨 위와 같고, 기준 그림을 첨부하는 방식은 4장과 같다. 장면 설명은 `chapter-5.md`에 있다.

| 종류 | 장수 | 첨부할 기준 그림 | 비율 |
|---|---|---|---|
| 인물 | 2 | 고칠 그림 그 자체 (`chairman_normal`, `haewon_normal`) | 원본 그대로 |
| 배경 | 3 | `bg_sec` (화풍) | 21:9 |
| 증거 | 4 | `ev_note` | 1:1 |

- 새로 그리는 요청은 맨 끝에 "공통 화풍" 문단을 붙인다. 그림을 고치는 요청(`chairman_troubled`, `haewon_soft`)에는 붙이지 않는다.
- **배경은 꼭 21:9로 뽑는다.** 4장의 `bg_corr_night`가 16:9로 나와서 위아래가 많이 잘렸다. 비율이 다르게 나오면 다시 뽑는다.
- **배경에는 사람을 그리지 않는다.** 회장은 인물 그림으로 회장실 가운데에 선다.
- **뽑는 순서**: 표정 두 장(`chairman_troubled`, `haewon_soft`)을 먼저 뽑는다. 결말 장면에 나오는 얼굴이라 가장 중요하다. 그다음 `bg_chairman`, 결말 배경 둘, 증거 순이다.
- `bg_grave_blank`(글이 없는 묘비)는 만들지 않는다. 이미 넣었다.

### 인물 (2장)

두 요청 모두 **그림을 첨부해야 한다.** 프롬프트의 "the attached character image"가 그 그림이다. 영어 프롬프트에 파일 이름을 적어도 Gemini는 그 파일을 모른다. 글만 넣으면 사람을 새로 지어내서 다른 얼굴이 나온다.

- 첨부할 그림은 초록 배경이 남아 있는 원본이다. `Assets/Game/Art/Final/`의 PNG는 배경을 투명하게 뺀 그림이라 프롬프트의 "same flat green background"와 맞지 않는다.
- 새 대화에서 뽑는다. 다른 그림을 뽑던 대화에 이어서 하면 그쪽 그림이 섞인다.
- 첨부했는데도 사람이 달라지면 프롬프트 맨 앞에 `This is an edit, not a new drawing. Do not redraw the character.`를 더한다.

#### `chairman_troubled` 회장, 웃음이 사라진 얼굴

`C:\Users\Hojun\Downloads\1713-assets\chairman_normal.webp`(원본)를 첨부하고 요청한다. 회장은 석 달 동안 한 번도 웃음을 거두지 않은 사람이다. 이 그림은 추궁에서 사실이 하나씩 드러날 때와, 진엔딩에서 방 밖의 딸을 볼 때 쓴다.

```
Edit the attached character image. Keep everything exactly the same: the same person, the same hair, the same suit, the same pose, the same framing, the same size and position in the frame, the same flat green background.

Change only the face: the warm, fatherly smile is completely gone. His mouth is closed and level. His eyes, which were crinkled with kindness, are now fully open and still, looking straight at the viewer. He suddenly looks his age. Not angry, not frightened, not villainous: a man who has just heard out loud the thing he has not said for twenty-eight years. Do not exaggerate.
```

#### `haewon_soft` 해원, 옅게 웃는 얼굴

`C:\Users\Hojun\Downloads\1713-assets\haewon_normal.webp`(원본)를 첨부하고 요청한다. 진엔딩의 마지막 장면, 묘지에서 한 번 쓴다. 28년 만에 밖에 선 사람이다.

```
Edit the attached character image. Keep everything exactly the same: the same person, the same hair, the same clothes, the same pose, the same framing, the same size and position in the frame, the same flat green background.

Change only the face: a small, real, unguarded smile, the first one she has allowed herself in a very long time. Her eyes are slightly narrowed by the smile and a little wet, but she is not crying. Her eyebrows are relaxed. It is a quiet smile of relief, not a happy grin. Do not exaggerate.
```

### 배경 (3장)

#### `bg_chairman` 회장실

`bg_sec`(화풍)를 첨부한다. 비서실의 큰 문 안쪽 방이다. 조사 지점은 왼쪽부터 벽의 사진, (가운데에 회장이 선다), 책상 위의 액자다. 사옥 이전을 이틀 앞두고도 이 방에만 이삿짐 상자가 없다.

```
Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly. The attached image shows the secretarial office outside this room; this room has the same dark wood panelling.

Background illustration for a visual novel. The private office of the elderly founder and chairman of a Korean conglomerate, on the top executive floor of the headquarters tower, on a grey afternoon. Dark wood panelling, a thick carpet, a large window with a view of the Seoul skyline on the far right. The room is orderly and completely unpacked: there are NO moving boxes anywhere. No people.

Three things must be clearly visible, large, and well separated from each other, from left to right:
1. Left, in the upper half, on the wall: one large framed black-and-white photograph of a low 1970s factory building with a row of small windows and one open side door. No readable signs or writing on the building.
2. Centre, further back: a wide, heavy executive desk with a high-backed leather chair pushed in behind it. The desk top is almost empty. The floor in front of the desk is empty.
3. Right of centre, on the right end of the desk: one small standing photo frame, turned so that the viewer sees it at an angle. The picture inside is too small to make out: only the suggestion of a child's portrait.

Wide shot at eye level. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip. Leave the lower centre of the image uncluttered, because a character sprite will stand there.

[공통 화풍]
```

#### `bg_newcorr` 신사옥 13층 복도

`bg_sec`(화풍)를 첨부한다. 침묵 결말의 장면이다. 일 년 뒤, 새 건물에도 복도 끝에 흰 벽이 있다. 조사 지점은 없다.

```
Use the attached image as the art style reference. Match its line weight, shading and colour palette exactly.

Background illustration for a visual novel. A corridor on the 13th floor of a brand-new corporate headquarters tower in Seoul, on a bright weekday morning. Everything is new and expensive: pale stone floor, glass office fronts with frosted bands along both sides, slim recessed ceiling lights, a few potted plants. Daylight spills in from the glass offices. No people.

The corridor runs straight away from the viewer and ends, in the centre of the image, at a completely blank white wall: no door, no sign, no window, no handle. The glass office fronts stop a little before it, so the last stretch of corridor has only plain walls. Nothing marks the end wall as unusual except that the corridor leads to it and stops.

Mood: clean, calm, slightly cold. Not horror.

Wide shot at eye level, one-point perspective. Aspect ratio 21:9. Keep the end wall away from the top and bottom edges, because the image will be cropped to a wider strip. No text, no numbers, no logos.

[공통 화풍]
```

#### `bg_newroom` 신사옥의 새 방

`bg_sec`(화풍)와 게임에 넣은 `bg_room`을 함께 첨부한다. 계승 결말의 장면이다. 해원이 떠난 뒤 서진이 쓰는 방이다. 조사 지점은 없다.

```
Use the first attached image as the art style reference. Match its line weight, shading and colour palette exactly. The second attached image shows an older hidden room; this picture shows its replacement in a new building. Do not copy its furniture.

Background illustration for a visual novel. A newly built hidden one-room living space inside a brand-new office tower. It has NO windows at all: every wall is solid. It is larger and newer than the old room: smooth pale walls, a new built-in wardrobe, a neatly made single bed against the back wall, recessed ceiling lights that are switched off. The only light is one desk lamp. Almost nothing personal has been unpacked yet. No people.

Two things must be clearly visible and large:
1. Left of centre: a plain new writing desk with a lit desk lamp, a tall neat stack of formal company paper, a fountain pen and an ink bottle. The top sheet shows a few lines of illegible handwriting.
2. Far right: a plain flush door with no window, with a heavy sliding bolt on the inside of it. The bolt is drawn back, unlocked.

On the otherwise bare wall above the desk, one single picture postcard is pinned: a tiny image of the sea. There is no piano and there are no other photographs.

Mood: quiet and a little lonely, not frightening.

Wide shot at eye level. Aspect ratio 21:9. Keep all important objects away from the top and bottom edges, because the image will be cropped to a wider strip. No readable text.

[공통 화풍]
```

### 증거 (4장)

1~4장과 같은 틀을 쓴다. `ev_note`를 첨부하고, 4장 "증거" 절의 틀에서 `OBJECT` 자리에 아래 표의 설명을 넣는다.

| 파일 이름 | 증거 | `OBJECT`에 넣을 설명 |
|---|---|---|
| `ev_newroom` | 신사옥의 남는 자리 | A folded architectural floor plan drawn in thin blue lines, showing a row of identical office rooms and, at one end, one solid dark rectangle where a room should be. No labels and no numbers. |
| `ev_move_night` | 이사의 13분 | A small CCTV monitor showing an empty office corridor at night in grey-green tones, with a red padlock-shaped pause symbol in one corner of the screen. No clock digits. |
| `ev_silence` | 모르기로 한 사람들 | Five plain employee ID cards on lanyards lying in a loose fan, all turned face down so that only their blank backs show. |
| `ev_offer` | 회장의 제안 | A heavy cream-coloured envelope, unsealed, with a single blank business card half pulled out of it and an expensive black fountain pen lying across it. |

### 5장에서 만들지 않는 그림

- **퍼즐 그림**: 퍼즐 12는 도면 두 장(`p12_floor12`, `p12_floor13`)을 쓴다. `PlaceholderArtBuilder`가 그리는 그림이고 Gemini로 만들지 않는다. 퍼즐 13과 14는 카드다.
- **`bg_grave_blank`**: 받은 `bg_grave` 원본(묘비가 빈 그림)을 글 없이 다시 변환해서 넣었다. 언니의 이름이 정해지면 그 위에 얹는다.
- **비서실, 17층 복도, 경비실, 1713호, 로비, 본사 앞**: 앞 장의 그림을 그대로 쓴다.

### 받은 그림 점검 (5장)

- [ ] `chairman_normal`과 `chairman_troubled`, `haewon_normal`과 `haewon_soft`를 겹쳐 봤을 때 얼굴 말고는 움직이지 않는다.
- [ ] `chairman_troubled`가 악당처럼 보이지 않는다. 화난 얼굴이 아니라 웃음이 사라진 얼굴이다.
- [ ] `haewon_soft`가 활짝 웃지 않는다. 옅은 웃음이다.
- [ ] 배경 세 장이 21:9다. 사람이 없다.
- [ ] `bg_chairman`에 이삿짐 상자가 없다. 벽의 사진, 책상, 책상 위의 액자가 서로 떨어져 있고 가운데 아래가 비어 있다.
- [ ] `bg_newcorr`의 복도 끝이 아무것도 없는 흰 벽이다. 문이나 표지가 없다.
- [ ] `bg_newroom`에 창이 없다. 피아노가 없다. 문의 잠금쇠가 풀려 있다.
- [ ] `ev_silence`의 사원증이 모두 뒤집혀 있다.
- [ ] 어느 그림에도 읽히는 글자가 없다.

## 다시 만든 퍼즐의 그림 (5장, 2026-12-17)

퍼즐을 다시 만들면서 생긴 그림이다. 지금은 `Art/Placeholder/`에 코드로 그린 임시 그림이 있다. 세 번의 요청으로 다섯 장을 받는다.

- **짝을 이루는 두 장은 한 그림으로 뽑는다.** 따로 뽑으면 선과 방의 크기가 장마다 달라져서 틀린 그림 찾기가 되지 않는다. 받은 뒤 Claude가 둘로 자른다.
- **글자와 숫자는 넣지 않고 뽑는다.** 호실 번호, 시각, 이름은 Claude가 얹는다.
- **임시 그림을 배치의 기준으로 첨부한다.** 화풍의 기준으로는 게임에 넣은 `p03_plan`을 함께 첨부한다(CCTV 그림은 `bg_guard`).
- 누르는 자리는 그림이 나온 뒤 그림에 맞춰 데이터에서 옮긴다. 그래도 "꼭 확인할 것"이 틀리면 다시 뽑는다.
- 화풍 문단은 붙이지 않는다.

### 1장 퍼즐 03: `p03_floor16`, `p03_floor17`

- 첨부: `Art/Final/p03_plan.png`(화풍), `Art/Placeholder/p03_floor16.png`, `Art/Placeholder/p03_floor17.png`(배치)
- 비율 1:1. 저장할 이름: `p03_floors`

```
Use the first attached image as the drawing style reference: thin dark navy lines on off-white paper, flat top-down architectural floor plan, no perspective. Use the second and third attached images as the exact layout reference: keep every room, door, window and object in the same place as in those two images. Redraw them in the style of the first image.

One square image containing TWO separate floor plans of the same office tower, stacked one above the other with a clear band of blank paper between them. Each plan is one long horizontal rectangle of the same size. Aspect ratio 1:1.

Both plans have the same parts: a narrow block at one end split into two stacked rooms (an elevator hall with two shaft squares on top, a stairwell with stair steps below); a long straight corridor through the middle; exactly SIX identical rooms in a row above the corridor and exactly SIX identical rooms below it; each room has one door onto the corridor near its side closest to the elevator block, and one window in its outer wall, drawn as a short blue bar.

TOP plan (the lower floor). It is MIRRORED left to right: the elevator block is at the far RIGHT, and the corridor runs to the LEFT. At the far left end of the corridor there is one small narrow room, half as wide as the other rooms, with a door onto the end of the corridor. A small ceiling camera, drawn as a small solid dark square, sits in the corridor at the far LEFT end, next to that small room. There is no pillar in the corridor.

BOTTOM plan (the upper floor). It is NOT mirrored: the elevator block is at the far LEFT. It differs from the top plan in exactly these five ways and in no other way:
1. At the far right end of the corridor there is no small room. Instead there is a solid dark filled wall band, as wide as the small room was, with no door.
2. The camera is at the LEFT end of the corridor, next to the elevator block, not at the far end.
3. The third room from the elevator in the row BELOW the corridor has its door at the far side of the room, away from the elevator, instead of the near side.
4. The fourth room from the elevator in the row ABOVE the corridor has NO window.
5. There is one small solid dark pillar standing in the corridor, about one third of the way along from the elevator.

Above each plan, one long thin dimension line with end ticks spanning the full length of the building.

Absolutely no text: no letters, no numbers, no room labels, no title, no compass, no furniture.
```

#### 꼭 확인할 것

- [ ] 두 도면 모두 복도 위에 방 6개, 아래에 방 6개다.
- [ ] 위 도면은 엘리베이터가 오른쪽, 아래 도면은 왼쪽이다.
- [ ] 위 도면의 복도 끝에는 작은 방, 아래 도면의 복도 끝에는 문 없는 두꺼운 벽이 있다.
- [ ] 카메라가 위 도면은 복도 끝에, 아래 도면은 엘리베이터 옆에 있다.
- [ ] 아래 도면만: 문 하나가 방의 반대쪽에 있고, 창 하나가 없고, 복도에 기둥이 하나 있다.
- [ ] 위의 다섯 가지 말고는 두 도면이 (뒤집힌 것을 빼면) 같다.
- [ ] 글자와 숫자가 하나도 없다.

### 2장 퍼즐 05: `p05_screens`

- 첨부: `Art/Final/bg_guard.png`(화풍), `Art/Placeholder/p05_screens.png`(배치)
- 비율 21:9. 저장할 이름: `p05_screens`

```
Use the first attached image as the art style reference. Use the second attached image as the exact layout reference: eight screens in two rows of four, in the same positions.

A page of a security logbook with eight printed CCTV stills pasted on it in two rows of four, on a dark background. Flat, straight-on view, no perspective on the page. Aspect ratio 21:9. Leave a blank column on the far left of each row for a handwritten label to be added later.

Each still is a dim, greenish-grey night-time security camera frame of an empty office building, slightly grainy, seen from a high corner. The stills in the bottom row show the SAME four camera views as the stills directly above them, taken nine minutes later.

Column 1 (ground-floor lobby with a reception desk): in the TOP still a night guard stands near the middle; in the BOTTOM still the same guard stands at the far right. Nothing else differs.
Column 2 (an office corridor with two doors): in the TOP still light shines out of the first door; in the BOTTOM still that door is dark like the other. Nothing else differs.
Column 3 (an empty office corridor with two doors, both dark): the TOP and BOTTOM stills are identical.
Column 4 (an empty office corridor with two doors, both dark, looking the same as column 3): the TOP and BOTTOM stills are identical.

In every still, leave the bottom strip plain and dark with nothing in it, so that a camera name and a timestamp can be added later.

Absolutely no text: no letters, no numbers, no timestamps, no logos.
```

#### 꼭 확인할 것

- [ ] 화면이 두 줄에 네 개씩, 여덟 개다.
- [ ] 첫째 칸: 경비원의 자리만 위아래가 다르다.
- [ ] 둘째 칸: 문 하나의 불만 위아래가 다르다.
- [ ] 셋째 칸과 넷째 칸은 위아래가 **똑같다.** (시각은 Claude가 얹는다. 셋째 칸은 02:14와 02:23, 넷째 칸은 둘 다 02:13.)
- [ ] 화면마다 아래쪽에 글자를 얹을 빈 띠가 있다.
- [ ] 글자와 숫자가 하나도 없다.

### 5장 퍼즐 12: `p12_floor12`, `p12_floor13`

- 첨부: `Art/Final/p03_plan.png`(화풍), `Art/Placeholder/p12_floor12.png`, `Art/Placeholder/p12_floor13.png`(배치)
- 비율 1:1. 저장할 이름: `p12_floors`

```
Use the first attached image as the drawing style reference: thin dark navy lines on off-white paper, flat top-down architectural floor plan, no perspective. Use the second and third attached images as the exact layout reference: keep every room, door, window and object in the same place as in those two images. Redraw them in the style of the first image.

One square image containing TWO separate floor plans of the same new office tower, stacked one above the other with a clear band of blank paper between them. Each plan is one long horizontal rectangle of the same size. Neither plan is mirrored. Aspect ratio 1:1.

Both plans have the same parts: at the far LEFT, a narrow block split into two stacked rooms (an elevator hall with two shaft squares on top, a stairwell with stair steps below); a long straight corridor through the middle; a row of rooms above the corridor and a row of exactly SIX identical rooms below it; each room has one door onto the corridor near its left side and one window in its outer wall, drawn as a short blue bar; at the far RIGHT, a tall narrow freight elevator shaft running the full height of the building, with one door opening onto the right end of the corridor.

TOP plan (12th floor). Exactly SIX identical rooms above the corridor. A small ceiling camera, drawn as a small solid dark square, sits in the corridor at the far RIGHT end, next to the freight elevator. A small red fire-hydrant box is mounted on the upper wall of the corridor near its middle.

BOTTOM plan (13th floor). It differs from the top plan in exactly these four ways and in no other way:
1. In the row ABOVE the corridor, the sixth room (the one next to the freight elevator) is only a little over half as wide as the others, and the space left over between it and the freight elevator is a solid dark filled block with no door and no window.
2. The freight elevator has a SECOND door, on its left side, opening into that solid dark block.
3. The camera is at the far LEFT end of the corridor, next to the elevator hall, not at the right end.
4. There is NO red fire-hydrant box.

Above each plan, one long thin dimension line with end ticks spanning the full length of the building.

Absolutely no text: no letters, no numbers, no room labels, no title, no compass, no furniture.
```

#### 꼭 확인할 것

- [ ] 두 도면 모두 엘리베이터가 왼쪽, 화물 엘리베이터가 오른쪽이다(뒤집히지 않았다).
- [ ] 위 도면은 복도 위에 같은 방 6개다. 아래 도면은 여섯째 방이 좁고 그 옆이 문도 창도 없는 짙은 덩어리다.
- [ ] 아래 도면만 화물 엘리베이터에 문이 하나 더 있고, 그 문이 짙은 덩어리 쪽으로 나 있다.
- [ ] 카메라가 위 도면은 오른쪽 끝, 아래 도면은 왼쪽 끝에 있다.
- [ ] 빨간 소화전은 위 도면에만 있다.
- [ ] 위의 네 가지 말고는 두 도면이 같다.
- [ ] 글자와 숫자가 하나도 없다.

### (선택) `bg_newcorr` 다시 뽑기

침묵 결말의 대사가 "13층 복도 끝, 1306호 옆에는 흰 벽이 있다"로 바뀌었다. 지금 그림(복도 끝이 흰 벽으로 막힌 모습)도 크게 어긋나지 않아서 그대로 써도 된다. 맞추려면 "5장 그림"의 `bg_newcorr` 프롬프트에서 둘째 문단만 아래로 바꿔 뽑는다.

```
The corridor runs straight away from the viewer. At its far end, on the left-hand side, the row of glass office fronts stops and the last stretch of that wall is completely blank and white: no door, no sign, no window, no handle. Straight ahead, at the very end of the corridor, are the plain steel doors of a freight elevator. Nothing marks the blank stretch of wall as unusual except that every other part of that side is glass.
```
