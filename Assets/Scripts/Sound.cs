using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 씬의 BGM과 효과음. 씬마다 하나씩 둔다(UIBuilder가 만들고 클립을 넣는다).
/// BGM은 bgm AudioSource가 Play On Awake + Loop로 튼다. 효과음은 정적 메서드로 어디서든 부른다.
/// 씬에 있는 모든 Button(꺼진 것 포함)에 클릭 소리를 붙인다.
/// </summary>
public class Sound : MonoBehaviour
{
    [SerializeField] AudioSource bgm;
    [SerializeField] AudioSource sfx;
    [Tooltip("칼을 휘두를 때 이 중 하나를 무작위로.")]
    [SerializeField] AudioClip[] attack;
    [SerializeField] AudioClip click;
    [SerializeField] AudioClip dash;
    [SerializeField] AudioClip death;
    [SerializeField] AudioClip expPickUp;
    [SerializeField] AudioClip playerHit;
    [SerializeField] AudioClip levelUp;
    [Tooltip("플레이어가 죽을 때 BGM이 꺼지는 데 걸리는 시간(초).")]
    [SerializeField] float deathBgmFade = 1.5f;

    static Sound instance;
    float bgmBaseVolume;

    const string BgmKey = "BgmVolume", SfxKey = "SfxVolume";

    /// <summary>설정 창의 배경음악 크기(0~1). bgm AudioSource의 원래 Volume에 곱한다. PlayerPrefs에 저장.</summary>
    public static float BgmVolume
    {
        get => PlayerPrefs.GetFloat(BgmKey, 1f);
        set
        {
            PlayerPrefs.SetFloat(BgmKey, value);
            if (instance != null) instance.bgm.volume = instance.bgmBaseVolume * value;
        }
    }

    /// <summary>설정 창의 효과음 크기(0~1). PlayerPrefs에 저장.</summary>
    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(SfxKey, 1f);
        set
        {
            PlayerPrefs.SetFloat(SfxKey, value);
            if (instance != null) instance.sfx.volume = value;
        }
    }

    void Awake()
    {
        instance = this;
        bgmBaseVolume = bgm.volume;
        bgm.volume = bgmBaseVolume * BgmVolume;
        sfx.volume = SfxVolume;
    }

    void Start()
    {
        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            button.onClick.AddListener(Click);
    }

    public static void Attack()
    {
        if (instance != null && instance.attack.Length > 0) Play(instance.attack[Random.Range(0, instance.attack.Length)]);
    }

    public static void Click() => Play(instance != null ? instance.click : null);
    public static void Dash() => Play(instance != null ? instance.dash : null);
    public static void Death() => Play(instance != null ? instance.death : null);
    public static void ExpPickUp() => Play(instance != null ? instance.expPickUp : null);
    public static void PlayerHit() => Play(instance != null ? instance.playerHit : null);
    public static void LevelUp() => Play(instance != null ? instance.levelUp : null);

    /// <summary>BGM을 서서히 줄여 멈춘다(플레이어 사망). 게임 오버로 멈춘 화면에서도 돈다.</summary>
    public static void FadeOutBgm()
    {
        if (instance != null) instance.StartCoroutine(instance.FadeOutBgmRoutine());
    }

    IEnumerator FadeOutBgmRoutine()
    {
        float start = bgm.volume;
        for (float t = 0f; t < deathBgmFade; t += Time.unscaledDeltaTime)
        {
            bgm.volume = Mathf.Lerp(start, 0f, t / deathBgmFade);
            yield return null;
        }
        bgm.Stop();
    }

    static void Play(AudioClip clip)
    {
        if (clip != null) instance.sfx.PlayOneShot(clip);
    }
}
