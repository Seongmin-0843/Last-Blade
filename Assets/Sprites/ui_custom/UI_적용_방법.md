# Last Blade — UI 적용 방법

시안: https://claude.ai/artifact/HGFNdGmF2svjg5skEVXhnQ (이 문서의 좌표·크기는 시안 기준)

이 폴더(`Assets/Sprites/ui_custom/`)에는 **에셋 팩(o_lobster)에 없어서 새로 만든 UI 이미지**만 들어 있다. 팩에 있는 UI는 그대로 쓴다.

| 팩의 것을 그대로 사용 | 용도 |
| --- | --- |
| `ui (new)/health_ui.png` | 체력 바 틀 (4칸) |
| `ui (new)/menu_button.png`, `menu_button_press.png` | 버튼, 레벨업 카드, 게임 오버 버튼 |
| `ui (new)/pause_button.png`, `pause_button_press.png` | 일시정지 버튼 |
| `props_itens/torch_anim_f0~f5.png` | 타이틀 횃불 |
| `tiles/floor`, `tiles/wall` | 타이틀·배경 타일 |

---

## 1. 이 폴더의 이미지

| 파일 | 크기(px) | 용도 | Sprite Border |
| --- | --- | --- | --- |
| `xp_bar_bg.png` | 8×9 | 상단 경험치 바 바탕 | L1 R1 T1 B1 (Sliced) |
| `xp_bar_fill.png` | 4×8 | 경험치 채움 | 없음 (Filled) |
| `hp_fill.png` | 13×7 | 체력 한 칸 채움 (4개 사용) | 없음 (Filled) |
| `ability_slot.png` | 24×19 | 하단 능력 칸 (보유) | 없음 |
| `ability_slot_off.png` | 24×19 | 능력 칸 (미보유) | 없음 |
| `ability_slot_max.png` | 24×19 | 능력 칸 (3단계 최대) | 없음 |
| `pip_on.png` / `pip_off.png` | 5×4 | 능력 단계 표시 칸 (채움/빈 칸) | 없음 |
| `tag_bg.png` | 6×6 | `NEW`·`2단계 → 3단계` 태그 바탕 (흰색, Image.color로 색 입힘) | L1 R1 T1 B1 (Sliced) |
| `key_chip.png` | 17×11 | 레벨업 카드 아래 `1`·`2` 번호 칩 | 없음 |
| `stick_base.png` | 48×48 | 모바일 가상 스틱 바깥 원 | 없음 |
| `stick_knob.png` | 21×21 | 가상 스틱 손잡이 | 없음 |
| `dash_ring.png` | 28×28 | 대쉬 버튼 테두리 | 없음 |
| `dash_disc.png` | 24×24 | 대쉬 쿨타임 채움 (Radial 360) | 없음 |
| `title_logo.png` | 1114×214 | 타이틀 로고 (글자 그림) | 없음 |
| `vignette.png` | 256×144 | 화면 가장자리 어둡게 | 없음 |

**팩 파일의 Sprite Border도 설정해야 한다**(Sprite Editor): `menu_button`, `menu_button_press`는 L4 R4 T4 B4. 시안의 카드·패널이 이 값으로 늘린 것이다.

### 임포트 설정 (전부 선택 → Inspector)

- 픽셀 이미지(`title_logo`, `vignette` 제외): Texture Type **Sprite (2D and UI)**, Pixels Per Unit **16**, Filter Mode **Point (no filter)**, Compression **None**, Generate Mip Maps **끔**, Mesh Type **Full Rect**.
- `title_logo.png`, `vignette.png`: Filter Mode **Bilinear**, Pixels Per Unit **100**, Compression **None**.
- 위 Border는 Sprite Editor에서 입력한다(Border 없음은 건드리지 않는다).

---

## 2. Canvas 설정 (한 번만)

1. Hierarchy 우클릭 → UI → Canvas. 이름 `UICanvas`.
2. Canvas: Render Mode **Screen Space - Overlay**.
3. Canvas Scaler: UI Scale Mode **Scale With Screen Size**, Reference Resolution **1280 × 720**, Screen Match Mode **Match Width Or Height**, Match **1** (높이 기준), **Reference Pixels Per Unit = 64**.
   - 16px 스프라이트는 PPU 16 ÷ 기준 64 → 화면에서 **정확히 4배**로 그려진다(시안과 같은 크기). `Set Native Size`를 누르면 이 크기가 된다.
4. 모든 Image: 픽셀 이미지는 **Preserve Aspect 끔**, Raycast Target은 **버튼만 켜기**(나머지는 끄면 성능에 좋다).
5. 글자: 프로젝트의 `NanumGothic`(`Assets/Font`)을 쓰는 UI Text. 외곽선은 **Outline 컴포넌트**(Effect Color 검정, Effect Distance **3, -3**, 큰 글자는 4)를 붙인다. 현재 `LevelUpUI`가 UI Text를 쓰므로 TMP로 바꾸지 말고 같은 방식으로 맞춘다.
6. Safe Area(노치)는 아직 안 했으니, 나중에 `UICanvas` 아래에 `SafeArea` 빈 오브젝트를 두고 HUD를 그 안에 넣으면 된다.

---

## 3. 화면별 구성 (좌표는 1280×720, **왼쪽 위가 (0,0)**)

Unity에서는 앵커를 왼쪽 위로 두고 `Pos X = x`, `Pos Y = -y`로 넣으면 시안과 같다. 색은 아래 팔레트.

| 이름 | 값 | 용도 |
| --- | --- | --- |
| 흰색 | `#FFFFFF` | 글자 |
| 연한 회색 | `#9BADB7` | 보조 글자 |
| 금색 | `#F0B232` | LEVEL UP, 단계 칸, NEW |
| 하늘색 | `#8FD0F5` | 단계 태그, 레벨 글자 |
| 빨강 | `#AC3232` | GAME OVER |

### 3-1. 인게임 HUD (`HudPanel`)

| 요소 | 위치 / 크기 | 구성 |
| --- | --- | --- |
| 경험치 바 | (0,0) · 1280×36, 가로로 꽉 차게(Stretch) | 바탕 `xp_bar_bg`(Sliced) 안에 자식 `Fill`: 위치 (0,0), 높이 32, `xp_bar_fill`, Image Type **Filled → Horizontal** |
| 체력 틀 | (20,52) · **240×48** | `ui (new)/health_ui`. 틀만 3배 크기 |
| 체력 칸 4개 | 틀 안쪽 x = 57, 102, 147, 192 / y = 12 / 크기 **39×21** | 자식 Image 4개, `hp_fill`, Image Type **Filled → Horizontal** |
| 체력 숫자 | (272,58) | `94 / 100`. 24pt, `/ 100`은 18pt 연한 회색. 외곽선 |
| 레벨 | (20,108) | `Lv 4  13 / 21`. 26pt 하늘색, 경험치 부분은 18pt. 최대 레벨이면 `Lv MAX` |
| 생존 시간 | 가운데, y=48, 폭 400 | `02:37`. 64pt 흰색, 글자 간격 넓게, 외곽선 4. **배경 없음** |
| 킬 수 | 오른쪽 위, 오른쪽 끝 x=1220, y=60 | `KILL 128`. `KILL` 20pt 회색 + 숫자 34pt 흰색. **배경 없음** |
| 일시정지 | (1208,52) · **48×48** | `ui (new)/pause_button`(눌림 `pause_button_press`), Button |
| 능력 패널 | 아래 3-1-1 | 하단 가운데 |
| 모바일 조작 | 아래 3-1-2 | 투명도 0.38 |

#### 3-1-1. 능력 상태 패널 (현재 보유 능력과 단계)

- 칸 8개: **96×76**(= `ability_slot` 24×19를 4배), y = 628. 스킬 4칸 + 능력치 4칸.
- x: 스킬 218, 322, 426, 530 / 능력치 654, 758, 862, 966.
- 그룹 이름 `스킬`·`능력치`: y = 596, 폭 408, 가운데 정렬, 20pt 연한 회색, 각각 x = 218, 654.
- 칸 순서와 이름: 대쉬, 검기, 회전, 냉기 / 이속, 체력, 공속, 공격. 이름은 26pt 검정(Outline 없이, 칸 위에 얹는다), 칸 위쪽 y = 6.
- 단계 칸 3개: 각 20×16(= `pip_on` 5×4), 칸 사이 4, 이름 아래 y = 40에 가운데 정렬.
- 상태별 칸 이미지: 미보유 → `ability_slot_off`(이름 색 `#6E8896`), 1~2단계 → `ability_slot`, **3단계 → `ability_slot_max`**. 단계 칸은 단계 수만큼 `pip_on`, 나머지 `pip_off`.
- 칸 순서는 `AbilityData` 배열 순서(대쉬, 검기, 회전 베기, 냉기, 이동 속도, 체력, 공격 속도, 공격력)와 맞춘다.

#### 3-1-2. 모바일 조작 (이미 있는 `touchControls`의 그림만 교체)

새로 만들지 말고 기존 OnScreenStick·OnScreenButton 오브젝트의 Image만 바꾼다.

| 요소 | 위치 / 크기 | 이미지 |
| --- | --- | --- |
| 왼쪽 스틱 바깥 | (24,470) · 192×192 | `stick_base` |
| 오른쪽 스틱 바깥 | (1066,490) · 192×192 | `stick_base` |
| 스틱 손잡이 | 84×84, 바깥 원 중심 | `stick_knob` |
| 대쉬 버튼 | (1098,342) · 112×112 | `dash_ring`, 위에 자식 `dash_disc` 96×96(Image Type Filled → **Radial 360**), `DASH` 글자 22pt |

대쉬 쿨타임 표시: `DashSkill.CooldownProgress`(0~1)로 `dash_disc.fillAmount`를 맞춘다.
모바일 조작 오브젝트 전체에 `CanvasGroup`(Alpha 0.38, Blocks Raycasts는 그대로)을 붙인다.

### 3-2. 레벨업 (`LevelUpPanel`) — 기존 `LevelUpUI`에 그대로 연결

- 배경: 화면 전체 Image, 색 `#060A10`, Alpha 0.78.
- 제목 `LEVEL UP!`: 가운데, y = 44, 84pt 금색, 외곽선 4.
- 부제 `Lv 3 → Lv 4 · 능력을 하나 고르세요`: 가운데, y = 140, 30pt 연한 회색.
- 카드 2장: 각 **420×420**, 이미지 `menu_button`(Sliced), 위치 (178,236), (682,236). 마우스를 올리면 Y를 14만큼 위로.
  - 이름(`title`): 카드 위에서 약 y = 86 가운데, 54pt 검정.
  - 태그: 이름 아래 y = 155 가운데. `tag_bg`(Sliced) + 글자 24pt 검정. 새 능력 `NEW`는 Image.color 금색, 강화 `2단계 → 3단계`는 `#8FD0F5`. (현재 `LevelUpUI.level` Text의 위치에 이 태그를 둔다.)
  - 설명(`description`): y = 217부터, 27pt `#10171D`, 가운데 정렬. 마지막 줄(수치)만 `#7E2626`.
  - 번호 칩: 카드 아래에서 20 위, 가운데, `key_chip` 68×44, 글자 26pt 흰색.
- **아이콘 자리는 없다**(능력 아이콘이 아직 없음). 나중에 이름 위에 추가하면 된다.
- 스크립트 변경: 없음. `LevelUpUI`의 `Card.button/title/level/description`에 위 오브젝트를 연결하면 된다. `level` Text는 태그 안 글자로 쓴다. 태그 색은 NEW일 때만 금색으로 바꾸고 싶으면 `Fill()`에서 `Image.color`를 바꾸는 한 줄을 넣는다.

### 3-3. 게임 오버 (`GameOverPanel`)

- 배경: 전체 Image, 색 `#12080A`, Alpha 0.88 (시안의 붉은 어둠). 가능하면 `vignette`를 위에 한 장 더.
- `GAME OVER`: 가운데, y = 42, 110pt 빨강 `#AC3232`, 외곽선 8.
- 기록 3줄(배경 없음): 항목 이름은 x = 364 왼쪽 정렬, 값은 오른쪽 끝 x = 916 오른쪽 정렬. 줄 가운데 y = 255, 340, 428. 이름 42pt 연한 회색, 값 50pt 흰색, 외곽선 3. 항목은 `생존 시간`, `처치 수`, `도달 레벨`.
- `★ NEW RECORD ★`: 가운데, y = 490, 44pt 금색, 1초 주기로 깜빡임. 신기록일 때만 켠다.
- 버튼 2개: `다시 하기`(262,576)·`타이틀로`(682,576). 이미지 `menu_button`/`menu_button_press`(Button의 Sprite Swap), 글자 38pt 검정. 시안은 336×112(3.5배)지만 **Unity에서는 288×96(3배)이나 384×128(4배)**을 쓰면 픽셀이 깨끗하다.
- 하단 안내 `R 키 · 화면 탭으로도 다시 시작`: y = 690, 18pt.

### 3-4. 타이틀 (`TitlePanel`) — 기존 임시 `startPanel`을 대체

- 배경: 바닥·벽 타일을 깐 별도 카메라/Tilemap 또는 큰 Image 한 장으로 만든다. 그 위에 검정 Alpha 0.28 + `vignette`. 위쪽 벽 두 줄 y 0~128에 횃불 2개(x = 250, 934 · y = 30 · 96×96, `torch_anim` 6프레임 애니메이션).
- `title_logo`: 가운데, 위쪽 y ≈ 110, 크기 1040×200 정도.
- 부제 `칼 한 자루로 끝까지 살아남아라`: y = 300, 26pt 연한 회색, 글자 간격 넓게.
- 버튼: `START`(가운데 x = 496, y = 396), `RECORD`(496, 516). `menu_button` **288×96**, 글자 38pt 검정 굵게. START 양옆에 금색 삼각형 화살표(작은 Image 2개)를 두고 좌우로 8px 깜빡.
- 최고 기록 `BEST 03:42 · KILLS 187 · Lv 8`: y = 652 가운데, 24pt.
- 오른쪽 아래 `Art · o_lobster`: 16pt `#6E8896` (에셋 제작자 표기).
- 기사·슬라임·고블린·박쥐: 기존 `*_idle`/`*_run` 스프라이트 애니메이션을 배치해서 4~6배로 키운다(시안은 6배). 선택 사항.
- 연결: `GameManager`가 `startPanel.GetComponentInChildren<Button>()`로 첫 번째 버튼을 시작 버튼으로 쓰므로 **START 버튼을 패널의 첫 번째 Button 자식**으로 둬야 한다. `RECORD`·`BEST` 줄은 `SaveManager`(최고 기록 저장)가 생기기 전에는 **비활성화**해 둔다.

---

## 4. 스크립트 연결

### HUD 스크립트 (새로 만들기, 예시)

`Update`에서 값을 읽어 화면에 반영하는 방식이다. 이미 있는 프로퍼티(`PlayerHealth.Health/MaxHealth`, `ExperienceManager.Level/Exp/RequiredExp/IsMaxLevel`, `GameManager.SurvivalTime/Kills`, `PlayerSkills.GetLevel`)만 쓴다. **Unity에서 아직 컴파일해 보지 않은 예시**이니 필드 이름은 상황에 맞게 고친다.

```csharp
using UnityEngine;
using UnityEngine.UI;

public class HudUI : MonoBehaviour
{
    [System.Serializable]
    class Slot { public Image bg; public Text label; public Image[] pips; }

    [SerializeField] PlayerHealth player;
    [SerializeField] ExperienceManager experience;
    [SerializeField] PlayerSkills skills;
    [SerializeField] AbilityData[] abilities;      // 슬롯과 같은 순서 8개
    [SerializeField] Slot[] slots;                 // 8개
    [SerializeField] Image xpFill;
    [SerializeField] Image[] hpSegments;           // 4개 (hp_fill, Filled Horizontal)
    [SerializeField] Text hpText, levelText, timeText, killText;
    [SerializeField] Sprite slotOn, slotOff, slotMax, pipOn, pipOff;
    [SerializeField] Color labelOn = Color.black, labelOff = new(0.43f, 0.53f, 0.59f);

    void Update()
    {
        // 체력: 4칸에 나눠 채운다
        float hp = player.MaxHealth > 0f ? player.Health / player.MaxHealth : 0f;
        for (int i = 0; i < hpSegments.Length; i++)
            hpSegments[i].fillAmount = Mathf.Clamp01(hp * hpSegments.Length - i);
        hpText.text = $"{player.Health:0}<size=18> / {player.MaxHealth:0}</size>";

        // 경험치와 레벨
        xpFill.fillAmount = experience.IsMaxLevel ? 1f : (float)experience.Exp / experience.RequiredExp;
        levelText.text = experience.IsMaxLevel ? "Lv MAX" : $"Lv {experience.Level} <size=18>{experience.Exp} / {experience.RequiredExp}</size>";

        // 시간과 킬 수
        int t = (int)GameManager.Instance.SurvivalTime;
        timeText.text = $"{t / 60:00}:{t % 60:00}";
        killText.text = $"KILL <size=34>{GameManager.Instance.Kills}</size>";

        // 능력 상태
        for (int i = 0; i < slots.Length; i++)
        {
            int lv = skills.GetLevel(abilities[i]);
            bool max = lv >= abilities[i].MaxLevel;
            slots[i].bg.sprite = lv == 0 ? slotOff : max ? slotMax : slotOn;
            slots[i].label.color = lv == 0 ? labelOff : labelOn;
            for (int p = 0; p < slots[i].pips.Length; p++)
                slots[i].pips[p].sprite = p < lv ? pipOn : pipOff;
        }
    }
}
```

- 글자의 `<size=…>`는 UI Text의 **Rich Text** 옵션이 켜져 있어야 한다(기본값 켜짐).
- 매 프레임 문자열을 만들면 가비지가 생긴다. 모바일에서 신경 쓰이면 값이 바뀔 때만 갱신하도록 바꾼다.

### GameManager 정리

1. HUD가 동작하면 `GameManager`의 **`OnGUI`와 `font` 필드를 지운다**(임시 화면이므로).
2. 게임 오버: `IsGameOver`가 되면 `GameOverPanel`을 켜고 값(생존 시간·킬 수·레벨)을 채운다. 지금은 "탭하면 재시작"이므로, 버튼으로 바꿀 때 `다시 하기` = `SceneManager.LoadScene`, `타이틀로` = 타이틀 패널 다시 켜기(타이틀을 별도 씬으로 만들면 그 씬 로드).
3. 신기록(`NEW RECORD`)과 `BEST` 줄은 최고 기록 저장(`PlayerPrefs`)을 만들 때 연결한다. 그 전에는 숨긴다.

### 만드는 순서 (추천)

1. 이미지 임포트 설정 + Canvas 설정 (위 1·2)
2. HUD(체력·경험치·시간·킬·일시정지) → `OnGUI` 제거 → 능력 패널 → 모바일 조작 그림 교체
3. 레벨업 패널의 모양만 교체(스크립트 그대로)
4. 게임 오버 패널과 버튼
5. 타이틀 (기록 기능은 나중에)

---

## 5. 알아둘 점

- 글자는 NanumGothic이라 시안(시스템 글꼴)과 모양이 조금 다를 수 있다. 큰 글자(`LEVEL UP!`, `GAME OVER`)는 굵은 글꼴이 필요하면 NanumGothic Bold를 따로 넣는다.
- 능력 아이콘은 아직 없어서 칸·카드 모두 글자만 쓴다.
- `title_logo.png`는 시안과 같은 모양의 그림이고, 글자는 시스템 글꼴로 만든 것이다. 글꼴·색을 바꾸고 싶으면 이미지를 다시 만들어야 한다.
- 에셋 제작자(o_lobster) 표기는 타이틀 오른쪽 아래에 있다. 최종 제출 전에 팩의 라이선스 조건을 한 번 확인한다.
