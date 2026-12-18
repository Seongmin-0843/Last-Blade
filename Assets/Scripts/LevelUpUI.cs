using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 레벨업 카드 2장. 탭·클릭 또는 1/2 키로 고른다.
/// 패널은 아래에서 올라오고, 고르면 다시 내려간다. 움직이는 동안은 고를 수 없고,
/// 다 내려간 뒤에 선택이 반영돼 게임이 다시 흐른다(UpgradeManager가 그때 SetLevelUpOpen(false)).
/// </summary>
public class LevelUpUI : MonoBehaviour
{
    [Serializable]
    class Card
    {
        public Button button;
        public Text title;
        public Text level;
        public Text description;
        [Tooltip("NEW / 단계 태그 바탕. 신규·강화에 따라 색을 바꾼다.")]
        public Image tag;
    }

    [SerializeField] GameObject panel;
    [SerializeField] Card[] cards;
    [Tooltip("\"Lv 3 → Lv 4 · 능력을 하나 고르세요\"")]
    [SerializeField] Text subtitle;
    [Tooltip("카드 아래 1·2 키 표시. 터치 조작에서는 숨긴다.")]
    [SerializeField] GameObject[] keyChips;
    [SerializeField] Color newTagColor = new(0.94f, 0.70f, 0.20f);
    [SerializeField] Color upgradeTagColor = new(0.56f, 0.82f, 0.96f);
    [Tooltip("올라오는·내려가는 데 걸리는 시간(초). 게임이 멈춘 상태라 실제 시간으로 잰다.")]
    [SerializeField] float slideDuration = 0.35f;

    readonly AbilityData[] shown = new AbilityData[2];

    Action<AbilityData> chosen;
    RectTransform panelRect;
    CanvasGroup group;

    void Awake()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            cards[i].button.onClick.AddListener(() => Choose(index));
        }

        foreach (GameObject chip in keyChips) chip.SetActive(!GameManager.TouchControls);

        panelRect = (RectTransform)panel.transform;
        // interactable만 끄고 blocksRaycasts는 두어서, 움직이는 동안 뒤쪽(스틱 등)도 눌리지 않는다
        group = panel.GetComponent<CanvasGroup>();
        if (group == null) group = panel.AddComponent<CanvasGroup>();
        panel.SetActive(false);
    }

    /// <param name="newLevel">이 선택으로 도달하는 플레이어 레벨.</param>
    public void Show(int newLevel, AbilityData first, int firstLevel, AbilityData second, int secondLevel, Action<AbilityData> onChosen)
    {
        chosen = onChosen;
        subtitle.text = $"Lv {newLevel - 1} → <color=#FFFFFF>Lv {newLevel}</color> · 능력을 하나 고르세요";
        Fill(0, first, firstLevel);
        Fill(1, second, secondLevel);

        group.interactable = false;
        panel.SetActive(true);
        Sound.LevelUp();
        StartCoroutine(Slide(true, () => group.interactable = true));
    }

    void Fill(int index, AbilityData ability, int level)
    {
        shown[index] = ability;
        cards[index].title.text = ability.displayName;
        cards[index].level.text = level == 0 ? "NEW" : $"{level}단계 → {level + 1}단계";
        cards[index].tag.color = level == 0 ? newTagColor : upgradeTagColor;
        cards[index].description.text = ability.descriptions[level];
    }

    void Update()
    {
        if (!panel.activeSelf || !group.interactable || Keyboard.current == null) return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame) Choose(0);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame) Choose(1);
    }

    void Choose(int index)
    {
        if (!group.interactable) return; // 움직이는 중이거나 이미 골랐다
        group.interactable = false;

        AbilityData ability = shown[index];
        StartCoroutine(Slide(false, () =>
        {
            panel.SetActive(false);
            chosen(ability);
        }));
    }

    /// <summary>화면 아래(패널 높이만큼)와 제자리 사이를 움직인다. 올라올 때는 감속, 내려갈 때는 가속.</summary>
    IEnumerator Slide(bool up, Action done)
    {
        float hidden = -panelRect.rect.height;
        for (float t = 0f; t < slideDuration; t += Time.unscaledDeltaTime)
        {
            float k = t / slideDuration;
            float eased = up ? 1f - (1f - k) * (1f - k) * (1f - k) : k * k * k;
            panelRect.anchoredPosition = new Vector2(0f, up ? Mathf.Lerp(hidden, 0f, eased) : Mathf.Lerp(0f, hidden, eased));
            yield return null;
        }

        panelRect.anchoredPosition = new Vector2(0f, up ? 0f : hidden);
        done();
    }
}
