# 소리 목록

게임에 필요한 소리와 넣는 방법이다. 재생 규칙은 `game-spec.md`의 "6. 그림과 소리"에 있다.

## 넣는 방법

- 파일을 `Assets/Game/Audio/`에 넣는다. 폴더가 없으면 만든다.
- **파일 이름이 곧 소리의 이름이다.** 예: `bgm_office.ogg`, `sfx_evidence.wav`. 확장자는 Unity가 읽는 것이면 된다(ogg, wav, mp3).
- 넣으면 콘텐츠 목록이 저절로 다시 만들어지고, 코드나 데이터를 고치지 않아도 그 자리에 나온다.
- 파일이 없는 소리는 조용하다. 한 개씩 넣어도 된다.
- 음악은 처음과 끝이 이어지게(loop) 만든다. 게임이 계속 되풀이해서 튼다.
- 음악은 1~2분, 효과음은 1초 안팎이면 충분하다.
- 저작권이 분명한 것만 쓴다. 직접 만들었거나, 상업적 이용이 허락된 것(CC0, 구입한 에셋, 생성 도구의 상업 이용 요금제)만 넣는다. 출처는 이 문서 끝의 표에 적어 둔다.

## 방향

사용자가 정한 방향이다(2026-12-10): **미스터리 애니메이션의 음악 같은 느낌에, 회사의 느낌이 잘 들어간 것.**

- **미스터리**: 단조, 반음으로 미끄러지는 선율, 살금살금 걷는 듯한 피치카토와 걷는 베이스. 수상하지만 무겁지 않고, 궁금하게 만든다. 추궁에서는 박이 빨라지고 조여 온다.
- **회사**: 시계 초침 소리가 박자를 센다. 규칙적이고 단정한 반복, 마림바와 비브라폰, 전자 피아노처럼 깔끔한 악기. 사무실의 낮은 조용하고 정돈되어 있고, 그 안에 뭔가 조금 어긋나 있다.
- **피아노는 해원의 것이다.** 해원이 방에서 피아노를 쳤기 때문에, 피아노가 주인공인 곡은 1713호(`bgm_room`)와 진엔딩(`bgm_truth`)뿐이다. 다른 곡에서는 피아노를 앞에 세우지 않는다.
- 악기는 적게 쓴다. 큰 오케스트라가 아니라 작은 편성이다.
- 가사와 목소리는 없다.
- 특정 작품의 음악이나 효과음을 닮게 만들지 않는다. 장르의 분위기만 빌린다.

## 음악 (10곡)

| 이름 | 나오는 곳 | 느낌 |
|---|---|---|
| `bgm_title` | 제목 화면 | 첼레스타(오르골 같은 음색)가 묻는 듯한 짧은 선율을 치고, 현악이 길게 받친다. 시계 초침이 들린다. 선율이 답을 내리지 않고 멈춘다 |
| `bgm_office` | 사무실, 비서실, 우편실, 경비실. 각 장의 기본 음악 | 낮의 사무실. 피치카토 반복과 걷는 베이스 위에 비브라폰 선율. 가볍고 단정한데 어딘가 수상하다. 초침과 가벼운 드럼 |
| `bgm_corridor` | 17층 복도 (낮) | 거의 비어 있다. 낮게 깔린 화음, 멀리서 떨리는 현, 가끔 울리는 비브라폰 한 음. 초침만 또렷하다 |
| `bgm_night` | 목요일 밤의 로비와 17층 복도 | 낮은 피치카토가 되풀이되고 심장 박동 같은 북이 친다. 높은 현이 가늘게 떤다. 조여 오지만 터지지 않는다 |
| `bgm_room` | 1713호 | 피아노 독주 왈츠. 서툴지 않지만 혼자 오래 친 사람의 연주다. 따뜻하고 쓸쓸하다. 뒤쪽 절반에서만 현이 조용히 받친다 |
| `bgm_chairman` | 회장실, 고문의 사무실 | 묵직하고 느린 저음 현악과 팀파니, 호른 같은 선율. 위엄이 있고 서두르지 않는다. 위협적이지는 않다 |
| `bgm_confront` | 추궁 (다섯 장 모두) | 빠르고 박이 분명하다. 짧게 끊는 현의 반복, 8분음표 베이스, 드럼. 비브라폰이 반음으로 조여 가는 선율을 친다. 통쾌하게 만들지 않는다 |
| `bgm_grave` | 묘지, 본사 정문 앞 (아버지) | 바깥 공기. 기타 분산화음과 드문 비브라폰. 여백이 많다 |
| `bgm_ending` | 5장의 폭로, 침묵, 계승 결말과 4장의 탈락 결말 | 결론을 내리지 않는 곡. 풀리지 않는 화음(sus)의 전자 피아노와 현, 느린 비브라폰. 세 결말 어느 쪽에 놓여도 맞아야 한다 |
| `bgm_truth` | 5장의 진엔딩과 마지막 마무리 화면 | `bgm_room`의 왈츠가 장조로, 현악과 첼레스타와 함께 다시 나온다. 방 밖으로 나온 피아노. 조용히 밝아진다 |

표에는 열 줄이 있다. 꼭 필요한 것은 `bgm_office`, `bgm_corridor`, `bgm_room`, `bgm_confront`, `bgm_ending` 다섯 곡이다. 나머지가 없으면 그 자리는 조용하다. 조용한 것이 어색하면 데이터의 `music`을 있는 곡 이름으로 바꾸면 된다.

## 효과음 (5개)

| 이름 | 나는 때 | 느낌 |
|---|---|---|
| `sfx_evidence` | 수첩에 증거를 적을 때 | 연필로 종이에 짧게 긋는 소리, 또는 수첩을 덮는 소리 |
| `sfx_solved` | 퍼즐을 풀었을 때 | 피아노 두세 음이 위로 올라간다. 짧고 작다 |
| `sfx_find` | 퍼즐에서 여럿 가운데 하나를 찾았을 때 (2026-12-17 더함. 지금 것은 코드로 합성한 임시 소리다) | 펜이 종이를 긋는 소리에 낮은 음 하나. 아주 짧다. 여러 번 들어도 거슬리지 않게 |
| `sfx_knock` | 벽을 두드릴 때 (1장 복도 끝. 2026-12-17 더함. 지금 것은 코드로 합성한 임시 소리다) | 속이 빈 벽을 손마디로 두 번. 둔하고, 끝에 조금 울린다 |
| `sfx_beep` | 사원증이 인식될 때 (1장 복도 끝. 2026-12-17 더함. 임시 소리) | 카드 리더의 짧고 깨끗한 한 음. 조용한 복도에서 유난히 크게 들린다 |
| `sfx_question` | 수첩에 물음이 생길 때 (2026-12-17 더함. 임시 소리) | 펜 긋는 소리 뒤에 두 음이 올라가다가 풀리지 않고 멈춘다 |
| `sfx_answer` | 물음에 답했을 때 (임시 소리) | 밑줄을 힘주어 긋는 소리, 낮은 울림, 그리고 `sfx_question`의 두 음이 끝까지 올라가 풀린다. 이 게임에서 가장 기분 좋은 소리여야 한다 |
| `sfx_message` | 채팅에서 상대의 메시지가 올 때 (임시 소리) | 부드러운 두 음. 사내 메신저 알림 |
| `sfx_send` | 채팅에서 내가 보낼 때 (임시 소리) | 짧게 스치는 소리와 한 음 |
| `sfx_chapter` | 장이 끝날 때 (임시 소리) | 낮은 북 한 번과 그 아래의 긴 화음. 끝났다는 느낌은 주되 해결됐다는 느낌은 주지 않는다 |
| `sfx_wrong` | 퍼즐을 틀렸을 때, 추궁에서 맞지 않는 증거를 냈을 때 | 낮은 한 음. 벌주는 소리가 아니라 "아니다" 정도 |
| `sfx_contradiction` | 추궁에서 모순을 짚었을 때 | 도장을 찍는 소리처럼 짧고 단단한 한 번. 길게 끌지 않는다 |
| `sfx_move` | 장소를 옮길 때 | 엘리베이터 도착음 한 번, 또는 문 여닫는 소리 |

## 어디에 무엇을 지정했나

| 장 | 기본 | 장소별 | 추궁 |
|---|---|---|---|
| 1장 | `bgm_office` | 17층 복도 `bgm_corridor` | `bgm_confront` |
| 2장 | `bgm_office` | 17층 복도 `bgm_corridor` | `bgm_confront` |
| 3장 | `bgm_office` | 17층 복도 `bgm_corridor`, 정문 앞과 묘지 `bgm_grave` | `bgm_confront` |
| 4장 | `bgm_office` | 17층 복도 `bgm_corridor`, 로비와 밤의 복도 `bgm_night`, 1713호 `bgm_room`, 고문의 사무실 `bgm_chairman` | `bgm_confront` |
| 5장 | `bgm_office` | 17층 복도 `bgm_corridor`, 회장실 `bgm_chairman`, 밤의 복도 `bgm_night`, 1713호 `bgm_room` | `bgm_confront` |

결말: 4장의 탈락 카드와 5장의 폭로, 침묵, 계승은 `bgm_ending`, 5장의 진엔딩과 마지막 마무리 화면은 `bgm_truth`다. 5장의 결말 장면 대화(`end_expose` 등)에도 같은 음악을 적어 두어서, 장면이 시작될 때 음악이 바뀐다.

바꾸고 싶으면 각 장의 `chapter.json`, `locations.json`, `confronts.json`, `dialogues.json`에서 `music` 값을 고친다.

## 생성 도구용 프롬프트

음악 생성 도구(글로 설명하면 곡을 만들어 주는 것)에 붙여 넣는 영어 프롬프트다. 그림 프롬프트(`gemini-prompts.md`)와 같은 방식으로 쓴다.

### 쓰는 순서

1. **`bgm_office`를 먼저 뽑는다.** 가장 오래 듣는 곡이라 이 곡이 게임의 소리를 정한다. 마음에 드는 것이 나올 때까지 여러 번 뽑는다.
2. 그다음 `bgm_room`을 뽑는다. `bgm_truth`는 이 곡의 선율을 다시 쓰므로 `bgm_room`이 정해진 뒤에 만든다.
3. 나머지를 뽑는다. 곡마다 "공통 문단"을 프롬프트 맨 끝에 붙인다.
4. 받은 파일의 이름을 표의 이름으로 바꿔 `Assets/Game/Audio/`에 넣고, 같은 이름의 임시 `.wav`를 지운다.

### 주의할 점

- **가사 없는 연주곡**으로 뽑는다. 도구에 "Instrumental" 설정이 있으면 켠다.
- **이어 붙여도 어색하지 않아야 한다.** 게임이 곡을 되풀이해서 튼다. 끝이 크게 고조되거나 뚝 끊기는 것은 버린다. 도구에 "loop" 설정이 있으면 켠다. 없으면 편집 프로그램에서 끝과 처음을 겹쳐 잇는다.
- 길이는 1분에서 2분이면 충분하다. 길게 나오면 잘라 쓴다.
- 특정 작품이나 작곡가의 이름을 프롬프트에 넣지 않는다. 분위기만 말로 적는다.
- **이용 조건을 확인한다.** 무료 요금제로 만든 곡은 상업적으로 쓸 수 없는 도구가 많다. 게임을 팔거나 공개할 생각이면, 상업 이용이 되는 요금제로 만들었는지 확인하고 이 문서 끝의 표에 적는다.
- 효과음은 음악 도구보다 효과음 전용 도구나 CC0 음원 사이트가 낫다. 아래 프롬프트는 효과음 생성 도구용이다.

### 공통 문단

모든 음악 프롬프트의 끝에 붙인다.

```
Instrumental only, no vocals, no choir, no spoken words. Small chamber ensemble, not a full orchestra. Clean, dry, close recording with a little room reverb. Restrained and understated: background music for a quiet mystery adventure game set in a Korean corporate headquarters. Steady tempo from start to finish, no big intro, no dramatic ending, no fade-out, so the track can loop seamlessly. 60 to 120 seconds.
```

### 음악 (10곡)

#### `bgm_title` 제목 화면

```
A slow, lonely mystery theme. A celesta or music box plays a short questioning melody in A minor that never resolves, with a raised seventh that makes it sound slightly wrong. Sustained low strings underneath. A soft clock ticking keeps the pulse. About 70 BPM. Empty office building at night, a hallway with one light on. Curious, cold, a little sad.
```

#### `bgm_office` 사무실, 비서실, 우편실, 경비실

```
A light, sneaky investigation theme for a daytime office. Pizzicato strings play a tidy repeating pattern, an upright bass walks underneath, and a vibraphone carries a neat, slightly chromatic melody in D minor. Soft brushed drums and a quiet clock tick. About 104 BPM. Orderly, polite, businesslike on the surface, with the feeling that something small is out of place. Playful curiosity, not danger. Detective mystery with a corporate, nine-to-five feel.
```

#### `bgm_corridor` 17층 복도 (낮)

```
Sparse, uneasy ambient mystery cue. A low sustained pad, very quiet tremolo strings high above, and a single vibraphone note every few seconds, each one a little unexpected. A clock ticks clearly in the silence. About 60 BPM, almost no rhythm. A long, bright, empty office corridor where you are told not to stop walking. Still, watchful, air-conditioned quiet.
```

#### `bgm_night` 목요일 밤의 로비와 17층 복도

```
Tense, quiet night infiltration cue. Low pizzicato cellos repeat a dark ostinato in D minor, a soft heartbeat-like drum pulses underneath, and thin high strings hold a trembling dissonant note. A few celesta notes appear and vanish. About 66 BPM. Holding your breath in a dark office building after everyone has left. The tension tightens but never breaks; no loud hits, no jump scares.
```

#### `bgm_room` 1713호

```
Solo piano waltz in D minor, 3/4 time, about 84 BPM. Gentle, intimate, a little old-fashioned. Played carefully by someone who has practiced alone in one room for many years: not virtuosic, not clumsy, just private. Warm and lonely at once. Very soft sustained strings may enter in the second half, barely audible. A windowless room with a lamp and an upright piano.
```

#### `bgm_chairman` 회장실, 고문의 사무실

```
Slow, heavy, dignified theme for a powerful old man who believes he is a good father. Low strings in C minor move in long chords, a soft timpani marks the first beat of each bar, and a French horn plays a calm, unhurried melody. About 56 BPM. Wood-panelled executive office, quiet authority, patience. Grave and weighty but never villainous or threatening.
```

#### `bgm_confront` 추궁

```
Driving interrogation theme in A minor, about 138 BPM. Short staccato strings repeat a tight pattern, the bass plays steady eighth notes, crisp light drums keep it moving, and a vibraphone plays a chromatic melody that keeps closing in. Piano stabs on the accents. Focused, pressing, clever: catching someone in a contradiction one statement at a time. Tense and insistent, not triumphant, not heroic.
```

#### `bgm_grave` 묘지, 본사 정문 앞

```
Quiet outdoor theme. A fingerpicked nylon-string guitar plays slow broken chords in E minor, with a soft pad far behind and an occasional single vibraphone note. About 70 BPM, lots of empty space. A hillside cemetery in late autumn, cold clear air. An old father who has stood in the same place for twenty-eight years. Tender and worn, not sentimental.
```

#### `bgm_ending` 폭로, 침묵, 계승 결말과 탈락 결말

```
A slow, unresolved ending theme. An electric piano plays suspended chords that never settle into major or minor, soft strings hold underneath, and a vibraphone plays a sparse, drifting melody. About 64 BPM. The feeling after a decision that cannot be undone, when it is not yet clear whether it was right. Neither happy nor tragic. Reflective, open, still.
```

#### `bgm_truth` 진엔딩과 마지막 마무리 화면

`bgm_room`을 확정한 뒤에 만든다. 도구에 곡을 올려 변주를 만드는 기능이 있으면 `bgm_room`을 올리고 이 프롬프트를 쓴다. 없으면 이대로 뽑는다.

```
The same gentle piano waltz as a lonely solo piano piece, now in D major and no longer alone. 3/4 time, about 84 BPM. The piano carries the melody, warm strings join from the start, a celesta doubles the tune an octave higher, and a soft horn holds the long notes. Pizzicato bass and brushed percussion keep a light waltz pulse. Someone stepping outside after twenty-eight years: quiet daylight, relief, a small smile. It brightens gently; it does not swell into a grand finale.
```

### 효과음 (5개)

효과음 생성 도구용이다. 모두 1초 안팎, 잔향이 짧고, 앞뒤에 빈 소리가 없어야 한다.

| 이름 | 프롬프트 |
|---|---|
| `sfx_evidence` | `A quick pencil stroke on notebook paper followed by a tiny soft bell ting. Dry, close, 0.5 seconds. UI sound for writing a clue into a notebook.` |
| `sfx_solved` | `Three soft vibraphone notes rising quickly, gentle and satisfying, short tail. 1 second. UI sound for solving a puzzle. Not a fanfare.` |
| `sfx_find` | `A felt-tip pen drawing one quick stroke on paper, with a single low soft vibraphone note under it. 0.5 seconds. UI sound for finding one of several things. Quiet, pleasant when heard five times in a row.` |
| `sfx_wrong` | `One low plucked double bass note, slightly flat, soft. 0.5 seconds. UI sound for a wrong answer: a quiet "no", not a buzzer, not punishing.` |
| `sfx_contradiction` | `A single hard rubber stamp hitting a wooden desk, with a short sharp string stab on top. Dry, punchy, 0.6 seconds. The moment a lie is caught.` |
| `sfx_move` | `A soft two-tone office elevator arrival chime, clean and polite. 1 second.` |

## 넣은 소리와 출처

**지금 들어 있는 15개는 모두 임시 소리다**(2026-12-10). 기능이 동작하는지 보려고 코드로 합성했다. 위의 방향에 맞춰 작은 편성(피치카토, 현, 비브라폰, 첼레스타, 전자 피아노, 베이스, 가벼운 드럼, 초침)으로 편곡했지만, 악기 소리는 모두 수식으로 만든 것이라 진짜 연주나 음원과는 거리가 있다. 같은 이름의 파일로 바꿔 넣으면 그대로 교체된다. 확장자가 달라도(예: `.ogg`) 이름만 같으면 되지만, 그때는 임시 `.wav`를 지운다. 같은 이름이 둘 있으면 어느 쪽이 나올지 알 수 없다.

- 만든 방법: `tools/make_placeholder_sounds.py` (파이썬, numpy, scipy). `python tools/make_placeholder_sounds.py Assets/Game/Audio`로 다시 만든다.
- 형식: wav, 모노, 22050Hz. 음악은 14~34초이고, 잔향까지 끝과 처음이 이어지게 만들었다.

| 이름 | 출처 | 이용 조건 |
|---|---|---|
| 15개 전부 | 이 저장소의 `tools/make_placeholder_sounds.py`로 합성 | 직접 만든 것. 제한 없음 |

## 인터페이스의 소리와 환경음 (2026-12-17 더함)

지금 들어 있는 것은 모두 `tools/make_extra_sounds.py`가 합성한 임시 소리다. 진짜 소리로 바꿀 때 같은 이름의 파일을 `Assets/Game/Audio/`에 넣으면 된다.

**인터페이스.** 수백 번 듣는 소리다. 짧고, 마르고, 작아야 한다. 밝은 음이나 가락이 있으면 금방 거슬린다.

| 파일 이름 | 쓰이는 곳 | 어떤 소리 |
|---|---|---|
| `ui_hover` | 버튼에 포인터를 올릴 때 | 거의 들리지 않는 숨. 0.03초 |
| `ui_click` | 버튼을 누를 때 | 나무를 가볍게 치는 소리. 0.05초 |
| `ui_next` | 대사를 넘길 때 | 종이를 손끝으로 치는 소리. `ui_click`보다 낮고 무르다 |
| `ui_notebook_open` | 수첩을 열 때 | 표지를 넘기는 소리 |
| `ui_notebook_close` | 수첩을 닫을 때 | 종이 스치는 소리 뒤에 덮는 소리 |
| `ui_tab` | 수첩의 쪽을 바꿀 때 | 한 장 넘기는 소리 |
| `ui_place` | 물음에 증거를 꽂을 때 | 핀을 꽂는 소리 |
| `ui_unplace` | 꽂은 증거를 뺄 때 | 핀을 뽑는 소리. `ui_place`보다 작다 |
| `ui_hint` | 힌트를 볼 때 | 작은 종 두 음 |
| `ui_start` | 제목 화면에서 게임을 시작할 때 | 낮고 따뜻한 한 음 |

**환경음.** 20초쯤 되는, 이음매 없이 되풀이되는 소리다. 음악보다 작게 깔린다. 뒤 장으로 갈수록 환경음이 음악을 대신하게 된다(`story-bible.md`의 "연출 방향").

| 파일 이름 | 쓰이는 곳 | 어떤 소리 |
|---|---|---|
| `amb_office` | 내 자리, 12층 공용 공간, 비서실, 우편실, 회장실, 고문의 사무실 | 환풍기, 멀리서 가끔 들리는 자판 소리 |
| `amb_corridor` | 17층 복도(낮과 밤), 1층 로비 | 형광등의 낮은 울림, 건물이 가끔 내는 소리. 아무도 없다는 것이 들려야 한다 |
| `amb_machine` | 지하 1층 경비실 | 쉬지 않는 기계들. 팬, 하드디스크, 릴레이 |
| `amb_outside` | 본사 정문 앞, 묘지 | 오다 말다 하는 바람, 아주 먼 도시 |

1713호에는 환경음이 없다. 그 방에서는 피아노만 들려야 한다.
