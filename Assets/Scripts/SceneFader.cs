using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 씬 전환 페이드. 씬이 시작하면 검은 화면에서 밝아지고, Load로 어두워진 뒤 다음 씬을 불러온다.
/// 소리(AudioListener.volume)도 화면과 같이 줄었다 커진다. 멈춘 화면(timeScale 0)에서도 돈다.
/// 씬마다 하나씩 둔다(UIBuilder가 만든다). 덮개 Canvas는 Awake에서 스스로 만든다.
/// </summary>
public class SceneFader : MonoBehaviour
{
    [Tooltip("어두워지거나 밝아지는 데 걸리는 시간(초).")]
    [SerializeField] float duration = 0.4f;
    [Tooltip("다른 Canvas보다 위에 그려지게 하는 정렬 순서.")]
    [SerializeField] int sortingOrder = 1000;

    static SceneFader instance;
    Image cover;
    bool loading;

    void Awake()
    {
        instance = this;
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        gameObject.AddComponent<GraphicRaycaster>(); // 페이드 중 터치를 막는다

        cover = new GameObject("Cover", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        cover.transform.SetParent(transform, false);
        var rect = cover.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        SetAlpha(1f);
    }

    void Start() => StartCoroutine(Fade(1f, 0f));

    /// <summary>화면을 어둡게 한 뒤 씬을 불러온다. 이미 전환 중이면 무시한다.</summary>
    public static void Load(string scene)
    {
        if (instance == null) { SceneManager.LoadScene(scene); return; }
        if (instance.loading) return;
        instance.loading = true;
        instance.StopAllCoroutines();
        instance.StartCoroutine(instance.FadeOutAndLoad(scene));
    }

    IEnumerator FadeOutAndLoad(string scene)
    {
        yield return Fade(cover.color.a, 1f);
        SceneManager.LoadScene(scene);
    }

    IEnumerator Fade(float from, float to)
    {
        cover.raycastTarget = true;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            SetAlpha(Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        SetAlpha(to);
        cover.raycastTarget = to > 0f;
    }

    void SetAlpha(float alpha)
    {
        cover.color = new Color(0f, 0f, 0f, alpha);
        AudioListener.volume = 1f - alpha;
    }
}
