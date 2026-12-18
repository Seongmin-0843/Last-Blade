using UnityEngine;

/// <summary>시작할 때 현재 애니메이션을 무작위 지점부터 재생해, 같은 애니메이션끼리 박자가 겹치지 않게 한다.</summary>
[RequireComponent(typeof(Animator))]
public class RandomAnimOffset : MonoBehaviour
{
    void Start()
    {
        var anim = GetComponent<Animator>();
        anim.Play(anim.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, Random.value);
    }
}
