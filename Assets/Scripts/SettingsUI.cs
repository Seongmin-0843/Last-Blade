using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 설정 창(SettingsPanel에 붙는다). 켜고 끄는 건 버튼이 SetActive로 한다(UIBuilder가 연결).
/// 화면 모드·해상도는 PC 빌드에서만 보인다(모바일·웹은 화면을 앱이 못 정한다. 웹은 전체 화면만).
/// 화면 설정은 Unity가 스스로 기억하고, 소리 크기는 Sound가 PlayerPrefs에 저장한다.
/// </summary>
public class SettingsUI : MonoBehaviour
{
    [Serializable]
    class Row
    {
        public GameObject root;
        public Text value;
        public Button prev;
        public Button next;
    }

    [SerializeField] Row screenMode;
    [SerializeField] Row resolution;
    [SerializeField] Row bgm;
    [SerializeField] Row sfx;
    [SerializeField] Button closeButton;
    [Tooltip("소리 크기를 몇 단계로 나눌지(10이면 10% 단위).")]
    [SerializeField] int volumeSteps = 10;

    Vector2Int[] resolutions;

    void Awake()
    {
        bool pc = !Application.isMobilePlatform;
        bool web = Application.platform == RuntimePlatform.WebGLPlayer;
        screenMode.root.SetActive(pc);
        resolution.root.SetActive(pc && !web);

        resolutions = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Distinct().ToArray();

        Bind(screenMode, _ => Screen.fullScreenMode = Screen.fullScreen ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
        Bind(resolution, step =>
        {
            if (resolutions.Length == 0) return;
            Vector2Int r = resolutions[(int)Mathf.Repeat(ResolutionIndex() + step, resolutions.Length)];
            Screen.SetResolution(r.x, r.y, Screen.fullScreenMode);
        });
        Bind(bgm, step => Sound.BgmVolume = StepVolume(Sound.BgmVolume, step));
        Bind(sfx, step => Sound.SfxVolume = StepVolume(Sound.SfxVolume, step));
        closeButton.onClick.AddListener(() => gameObject.SetActive(false));
    }

    void OnEnable() => Refresh();
    void OnDisable() => PlayerPrefs.Save();

    void Update()
    {
        Refresh();
        // 인게임에서 Esc로 일시정지가 풀리면 설정 창도 닫는다
        if (GameManager.Instance != null && !GameManager.Instance.Paused) gameObject.SetActive(false);
    }

    void Bind(Row row, Action<int> change)
    {
        row.prev.onClick.AddListener(() => change(-1));
        row.next.onClick.AddListener(() => change(1));
    }

    float StepVolume(float volume, int step) =>
        Mathf.Clamp(Mathf.Round(volume * volumeSteps) + step, 0, volumeSteps) / volumeSteps;

    // 창 모드에서는 Screen.width가 창 크기다. 목록에 없으면 가장 큰 해상도로 친다.
    int ResolutionIndex()
    {
        int i = Array.IndexOf(resolutions, new Vector2Int(Screen.width, Screen.height));
        return i >= 0 ? i : resolutions.Length - 1;
    }

    // 화면 모드·해상도는 바꾼 다음 프레임에 반영돼서 매 프레임 다시 읽는다(글자가 같으면 Text는 다시 그리지 않는다)
    void Refresh()
    {
        screenMode.value.text = Screen.fullScreenMode == FullScreenMode.Windowed ? "창 모드" : "전체 화면";
        if (resolutions.Length > 0)
        {
            Vector2Int r = resolutions[ResolutionIndex()];
            resolution.value.text = $"{r.x} × {r.y}";
        }
        bgm.value.text = $"{Mathf.RoundToInt(Sound.BgmVolume * 100)}%";
        sfx.value.text = $"{Mathf.RoundToInt(Sound.SfxVolume * 100)}%";
    }
}
