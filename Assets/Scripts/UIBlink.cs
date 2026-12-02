using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 멈춘 화면(timeScale 0)에서도 도는 깜빡임. move가 0이면 숨겼다 보였다, 아니면 그만큼 왔다 갔다 한다.
/// </summary>
public class UIBlink : MonoBehaviour
{
    [SerializeField] float period = 1f;
    [Tooltip("0이면 깜빡임. 값이 있으면 반 주기마다 이만큼 옮겼다 돌아온다.")]
    [SerializeField] Vector2 move;

    RectTransform rect;
    Graphic graphic;
    Vector2 origin;

    void Awake()
    {
        rect = (RectTransform)transform;
        graphic = GetComponent<Graphic>();
        origin = rect.anchoredPosition;
    }

    void Update()
    {
        bool on = Time.unscaledTime % period < period * 0.5f;
        if (move == Vector2.zero) graphic.enabled = on;
        else rect.anchoredPosition = on ? origin : origin + move;
    }
}
