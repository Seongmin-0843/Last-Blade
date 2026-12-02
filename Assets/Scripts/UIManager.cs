using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD 갱신과 일시정지·게임 오버 화면. 타이틀은 TitleScene의 TitleUI가 맡는다. GameManager의 상태를 읽어 패널을 켜고 끈다.
/// 레벨업 카드는 LevelUpUI가 따로 맡는다.
/// </summary>
public class UIManager : MonoBehaviour
{
    [Serializable]
    class Slot
    {
        public Image background;
        public Text label;
        public Image[] pips;
    }

    [Header("참조")]
    [SerializeField] PlayerHealth player;
    [SerializeField] ExperienceManager experience;
    [SerializeField] PlayerSkills skills;
    [SerializeField] DashSkill dash;

    [Header("HUD")]
    [SerializeField] GameObject hud;
    [SerializeField] Image xpFill;
    [Tooltip("체력 칸 4개(Filled Horizontal). 체력을 칸 수로 나눠 앞에서부터 채운다.")]
    [SerializeField] Image[] hpSegments;
    [SerializeField] Text hpText;
    [SerializeField] Text levelText;
    [SerializeField] Text timeText;
    [SerializeField] Text killText;
    [Tooltip("플레이 중 생존 시간이 최고 기록을 넘는 순간 잠깐 띄운다.")]
    [SerializeField] GameObject newRecordNotice;
    [SerializeField] float newRecordNoticeDuration = 2f;
    [Tooltip("화면 스틱·대쉬 버튼의 부모. 터치 조작이고 플레이 중일 때만 켠다.")]
    [SerializeField] GameObject touchControls;
    [Tooltip("대쉬 버튼 안의 쿨타임 원(Filled Radial 360).")]
    [SerializeField] Image dashDisc;
    [SerializeField] Button pauseButton;

    [Header("능력 칸 (AbilityData와 같은 순서)")]
    [SerializeField] AbilityData[] abilities;
    [SerializeField] Slot[] slots;
    [SerializeField] Sprite slotOn;
    [SerializeField] Sprite slotOff;
    [SerializeField] Sprite slotMax;
    [SerializeField] Sprite pipOn;
    [SerializeField] Sprite pipOff;
    [SerializeField] Color labelOn = Color.black;
    [SerializeField] Color labelOff = new(0.43f, 0.53f, 0.59f);

    [Header("일시정지")]
    [SerializeField] GameObject pausePanel;
    [SerializeField] Button resumeButton;
    [SerializeField] Button pauseTitleButton;

    [Header("게임 오버")]
    [SerializeField] GameObject gameOverPanel;
    [SerializeField] Text overTimeText;
    [SerializeField] Text overKillText;
    [SerializeField] Text overLevelText;
    [SerializeField] GameObject overNewRecord;
    [Tooltip("\"R 키로도 다시 시작\". 터치 조작에서는 숨긴다.")]
    [SerializeField] GameObject retryHint;
    [SerializeField] Button retryButton;
    [SerializeField] Button overTitleButton;

    // 값이 바뀔 때만 글자를 다시 만든다(매 프레임 문자열 가비지 방지)
    int shownHp = -1, shownMaxHp = -1, shownLevel = -1, shownExp = -1, shownTime = -1, shownKills = -1;
    bool gameOverShown;
    bool recordNoticeShown;
    float recordNoticeLeft;
    float bestTimeAtStart;

    void Start()
    {
        GameManager gm = GameManager.Instance;
        pauseButton.onClick.AddListener(() => gm.SetPaused(true));
        resumeButton.onClick.AddListener(() => gm.SetPaused(false));
        pauseTitleButton.onClick.AddListener(gm.GoToTitle);
        retryButton.onClick.AddListener(gm.Restart);
        overTitleButton.onClick.AddListener(gm.GoToTitle);

        bestTimeAtStart = SaveManager.BestTime;
        newRecordNotice.SetActive(false);
        retryHint.SetActive(!GameManager.TouchControls);
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;

        // 팝업이 뜨면 HUD를 숨긴다(반투명 바탕 너머로 시간·능력 칸이 겹쳐 보여서)
        hud.SetActive(!gm.Paused && !gm.IsGameOver && !gm.LevelUpOpen);
        touchControls.SetActive(GameManager.TouchControls && !gm.IsGameOver);
        pausePanel.SetActive(gm.Paused);

        if (gm.IsGameOver && !gameOverShown) ShowGameOver(gm);
        if (!hud.activeSelf) return;

        UpdateHealth();
        UpdateLevel();
        UpdateTimeAndKills(gm);
        UpdateSlots();
        if (dashDisc.isActiveAndEnabled) dashDisc.fillAmount = dash.CooldownProgress;
    }

    void UpdateHealth()
    {
        float ratio = player.MaxHealth > 0f ? player.Health / player.MaxHealth : 0f;
        for (int i = 0; i < hpSegments.Length; i++)
            hpSegments[i].fillAmount = Mathf.Clamp01(ratio * hpSegments.Length - i);

        int hp = Mathf.CeilToInt(player.Health), max = Mathf.RoundToInt(player.MaxHealth);
        if (hp == shownHp && max == shownMaxHp) return;
        shownHp = hp;
        shownMaxHp = max;
        hpText.text = $"{hp}<size=18><color=#9BADB7> / {max}</color></size>";
    }

    void UpdateLevel()
    {
        xpFill.fillAmount = experience.IsMaxLevel ? 1f : (float)experience.Exp / experience.RequiredExp;

        if (experience.Level == shownLevel && experience.Exp == shownExp) return;
        shownLevel = experience.Level;
        shownExp = experience.Exp;
        levelText.text = experience.IsMaxLevel
            ? "Lv MAX"
            : $"Lv {experience.Level}  <size=18><color=#9BADB7>{experience.Exp} / {experience.RequiredExp}</color></size>";
    }

    void UpdateTimeAndKills(GameManager gm)
    {
        int time = (int)gm.SurvivalTime;
        if (time != shownTime)
        {
            shownTime = time;
            timeText.text = SaveManager.FormatTime(time);
        }

        if (gm.Kills != shownKills)
        {
            shownKills = gm.Kills;
            killText.text = $"<size=20><color=#9BADB7>KILL</color></size> {gm.Kills}";
        }

        // 이전 최고 생존 시간을 넘는 순간 한 번만
        if (!recordNoticeShown && bestTimeAtStart > 0f && gm.SurvivalTime > bestTimeAtStart)
        {
            recordNoticeShown = true;
            recordNoticeLeft = newRecordNoticeDuration;
            newRecordNotice.SetActive(true);
        }
        if (recordNoticeLeft > 0f)
        {
            recordNoticeLeft -= Time.deltaTime;
            if (recordNoticeLeft <= 0f) newRecordNotice.SetActive(false);
        }
    }

    void UpdateSlots()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            int level = skills.GetLevel(abilities[i]);
            Slot slot = slots[i];
            slot.background.sprite = level == 0 ? slotOff : level >= abilities[i].MaxLevel ? slotMax : slotOn;
            slot.label.color = level == 0 ? labelOff : labelOn;
            for (int p = 0; p < slot.pips.Length; p++)
                slot.pips[p].sprite = p < level ? pipOn : pipOff;
        }
    }

    void ShowGameOver(GameManager gm)
    {
        gameOverShown = true;
        overTimeText.text = SaveManager.FormatTime(gm.SurvivalTime);
        overKillText.text = gm.Kills.ToString();
        overLevelText.text = experience.IsMaxLevel ? "Lv MAX" : $"Lv {experience.Level}";
        overNewRecord.SetActive(gm.IsNewRecord);
        gameOverPanel.SetActive(true);
    }
}
