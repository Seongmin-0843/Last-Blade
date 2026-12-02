using UnityEngine;
using UnityEngine.UI;

/// <summary>UI Image 프레임 애니메이션(타이틀 횃불). 멈춘 화면에서도 돈다.</summary>
public class UIFrameAnim : MonoBehaviour
{
    [SerializeField] Sprite[] frames;
    [SerializeField] float fps = 10f;

    Image image;

    void Awake() => image = GetComponent<Image>();

    void Update() => image.sprite = frames[(int)(Time.unscaledTime * fps) % frames.Length];
}
