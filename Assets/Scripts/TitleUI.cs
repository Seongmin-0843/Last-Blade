using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 타이틀 씬. START로 게임 씬을 불러오고, RECORD로 최고 기록을 보여준다.
/// </summary>
public class TitleUI : MonoBehaviour
{
    [Tooltip("START가 불러올 씬 이름(Build Settings에 들어 있어야 한다).")]
    [SerializeField] string gameScene = "GameScene";
    [SerializeField] Button startButton;
    [SerializeField] Button recordButton;
    [Tooltip("\"BEST 03:42 · KILLS 187 · Lv 8\". 기록이 없으면 숨긴다.")]
    [SerializeField] Text bestText;
    [SerializeField] GameObject recordPanel;
    [SerializeField] Text recordText;
    [SerializeField] Button recordCloseButton;
    [Tooltip("세로 화면 안내. 세로면 맵 밖이 보여서 덮는다(웹은 방향을 고정할 수 없다).")]
    [SerializeField] GameObject portraitNotice;

    void Awake()
    {
        startButton.onClick.AddListener(() => SceneManager.LoadScene(gameScene));
        recordButton.onClick.AddListener(() => recordPanel.SetActive(true));
        recordCloseButton.onClick.AddListener(() => recordPanel.SetActive(false));

        string time = SaveManager.FormatTime(SaveManager.BestTime);
        bestText.gameObject.SetActive(SaveManager.HasRecord);
        bestText.text = $"BEST {time} · KILLS {SaveManager.BestKills} · Lv {SaveManager.BestLevel}";
        recordText.text = SaveManager.HasRecord
            ? $"생존 시간  {time}\n처치 수  {SaveManager.BestKills}\n최고 레벨  {SaveManager.BestLevel}"
            : "아직 기록이 없어요";
        recordPanel.SetActive(false);
    }

    void Update() => portraitNotice.SetActive(Screen.height > Screen.width);
}
