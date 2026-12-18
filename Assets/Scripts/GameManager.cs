using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 게임 상태(진행/일시정지/오버), 생존 시간, 처치 수. Time.timeScale은 여기서만 바꾼다.
/// 화면 표시는 UIManager가 이 상태를 읽어서 한다.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    /// <summary>
    /// 터치(트윈스틱) 조작인지. 폰과 에디터의 Device Simulator에서는 true,
    /// Game 뷰와 PC 빌드에서는 false라 원래 PC 조작(WASD·커서·클릭·Space)으로 동작한다.
    /// </summary>
    public static bool TouchControls => Application.isMobilePlatform;

    [SerializeField] ExperienceManager experience;
    [Tooltip("화면이 세로일 때 덮는 \"가로로 돌려주세요\" 안내. 웹에서는 방향을 고정할 수 없어서 필요하다.")]
    [SerializeField] GameObject portraitNotice;
    [Tooltip("타이틀로 버튼이 불러올 씬 이름(Build Settings에 들어 있어야 한다).")]
    [SerializeField] string titleScene = "TitleScene";
    [Tooltip("모바일 앱 기본값은 30fps라 직접 올린다. 웹 빌드에서는 무시하고 브라우저에 맡긴다.")]
    [SerializeField] int targetFrameRate = 60;

    public float SurvivalTime { get; private set; }
    public int Kills { get; private set; }
    public bool Paused { get; private set; }
    public bool IsGameOver { get; private set; }
    /// <summary>게임 오버 때 최고 기록을 하나라도 갱신했는지.</summary>
    public bool IsNewRecord { get; private set; }
    public bool LevelUpOpen => levelUpOpen;

    /// <summary>일시정지, 게임 오버, 레벨업 팝업, 세로 화면 안내 중에는 플레이어 입력을 받지 않는다. 히트스톱 중에는 받는다.</summary>
    public bool InputBlocked => Paused || IsGameOver || levelUpOpen || portrait;

    bool levelUpOpen;
    bool portrait;
    float hitStopLeft;

    void Awake()
    {
        Instance = this;
        RefreshTimeScale();
        // 웹은 브라우저 화면 갱신(requestAnimationFrame)에 맡겨야 부드럽다. 숫자를 지정하면 타이머로 돌아서 끊긴다.
        Application.targetFrameRate = Application.platform == RuntimePlatform.WebGLPlayer ? -1 : targetFrameRate;
        Screen.sleepTimeout = SleepTimeout.NeverSleep; // 플레이 중 화면이 꺼지지 않게
    }

    void Update()
    {
        // 세로면 안내를 덮고 멈춘다. 세로 화면은 맵(18 units)보다 위아래가 더 보여서 맵 밖이 드러난다.
        bool isPortrait = Screen.height > Screen.width;
        if (isPortrait != portrait)
        {
            portrait = isPortrait;
            portraitNotice.SetActive(portrait);
            RefreshTimeScale();
        }

        Keyboard keyboard = Keyboard.current;
        if (IsGameOver)
        {
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame) Restart();
            return;
        }

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) SetPaused(!Paused);

        SurvivalTime += Time.deltaTime;

        if (hitStopLeft > 0f)
        {
            hitStopLeft -= Time.unscaledDeltaTime;
            RefreshTimeScale();
        }
    }

    // 폰에서 홈으로 나가거나 전화가 오면 일시정지해 둔다.
    void OnApplicationPause(bool pause)
    {
        if (pause) SetPaused(true);
    }

    void RefreshTimeScale() => Time.timeScale = InputBlocked || hitStopLeft > 0f ? 0f : 1f;

    public void SetPaused(bool paused)
    {
        if (paused && IsGameOver) return;
        Paused = paused;
        RefreshTimeScale();
    }

    public void Restart() => SceneFader.Load(SceneManager.GetActiveScene().name);

    public void GoToTitle() => SceneFader.Load(titleScene);

    // 일시정지·게임 오버(timeScale 0)에서 타이틀로 나가도 타이틀 애니메이션이 멈춰 있지 않게 되돌린다.
    void OnDestroy() => Time.timeScale = 1f;

    public void AddKill() => Kills++;

    public void HitStop(float duration)
    {
        hitStopLeft = duration;
        RefreshTimeScale();
    }

    public void SetLevelUpOpen(bool open)
    {
        levelUpOpen = open;
        RefreshTimeScale();
    }

    public void GameOver()
    {
        if (IsGameOver) return;
        IsGameOver = true;
        Paused = false;
        IsNewRecord = SaveManager.Submit(SurvivalTime, Kills, experience.Level);
        RefreshTimeScale();
    }
}
