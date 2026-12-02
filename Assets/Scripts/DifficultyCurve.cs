using UnityEngine;

/// <summary>
/// 생존 시간에 따른 적 체력 배율. (CLAUDE.md "난이도 곡선")
/// 페이즈 배율에, rampStartTime 이후로는 지난 분마다 rampPerMinute씩 더 곱한다.
/// </summary>
[CreateAssetMenu(menuName = "Last Blade/Difficulty Curve")]
public class DifficultyCurve : ScriptableObject
{
    [System.Serializable]
    public struct Phase
    {
        [Tooltip("이 생존 시간(초)부터 적용.")]
        public float startTime;
        public float healthMultiplier;
    }

    [Tooltip("startTime 오름차순.")]
    [SerializeField] Phase[] phases;
    [Tooltip("이 시간(초)부터 매분 배율이 오른다.")]
    [SerializeField] float rampStartTime = 360f;
    [Tooltip("1분마다 페이즈 배율에 더하는 비율. 0.15 = 매분 +15%(×2.0 → 2.3 → 2.6 ...).")]
    [SerializeField] float rampPerMinute = 0.15f;

    public float HealthMultiplier(float time)
    {
        float m = 1f;
        foreach (Phase p in phases)
            if (time >= p.startTime) m = p.healthMultiplier;

        if (time >= rampStartTime)
            m *= 1f + rampPerMinute * Mathf.Floor((time - rampStartTime) / 60f);
        return m;
    }
}
