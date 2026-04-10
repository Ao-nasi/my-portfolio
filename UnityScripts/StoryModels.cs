using System;
using System.Collections.Generic;

[Serializable]
public class StoryStep
{
    public string DayKey;
    public string SpeakerKey;
    public string DialogueKey;
    public string KeywordKey;

    [Header("Flow")]
    public bool WaitForMix;

    [Header("Branch Index (WaitForMix일 때 사용)")]
    public int NextOnGood = -1;
    public int NextOnNormal = -1;
    public int NextOnBad = -1;

    [Header("Optional Explicit Next (-1이면 현재+1)")]
    public int NextIndex = -1;

    [Header("Judge Keywords (영문 코드값)")]
    public List<string> GoodKeywords = new List<string>();
    public List<string> NormalKeywords = new List<string>();
}

public enum StoryState
{
    Reading,
    WaitingForServe,
    ResultDialogue,
    End
}

public enum ServeResult
{
    Good,
    Normal,
    Bad
}
