using UnityEngine;

/// <summary>
/// 최고 기록(생존 시간·처치 수·레벨)을 PlayerPrefs에 저장한다. 게임 오버 때 한 번 제출한다.
/// </summary>
public static class SaveManager
{
    const string TimeKey = "BestTime";
    const string KillsKey = "BestKills";
    const string LevelKey = "BestLevel";

    public static float BestTime => PlayerPrefs.GetFloat(TimeKey);
    public static int BestKills => PlayerPrefs.GetInt(KillsKey);
    public static int BestLevel => PlayerPrefs.GetInt(LevelKey);
    public static bool HasRecord => BestTime > 0f;

    /// <summary>이전 기록보다 큰 항목만 저장한다. 하나라도 갱신했으면 true.</summary>
    public static bool Submit(float time, int kills, int level)
    {
        bool updated = false;
        if (time > BestTime) { PlayerPrefs.SetFloat(TimeKey, time); updated = true; }
        if (kills > BestKills) { PlayerPrefs.SetInt(KillsKey, kills); updated = true; }
        if (level > BestLevel) { PlayerPrefs.SetInt(LevelKey, level); updated = true; }
        if (updated) PlayerPrefs.Save();
        return updated;
    }

    public static string FormatTime(float seconds)
    {
        int t = (int)seconds;
        return $"{t / 60:00}:{t % 60:00}";
    }
}
