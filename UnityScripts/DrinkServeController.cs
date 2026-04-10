using System.Collections.Generic;
using UnityEngine;

public class DrinkServeController : MonoBehaviour
{
    [SerializeField] private SimpleStoryController storyController;

    // Unity Button OnClick 연결 함수
    public void ServeCurrentDrink()
    {
        if (storyController == null || !storyController.IsWaitingForServe)
            return;

        StoryStep step = storyController.CurrentStep;
        if (step == null)
            return;

        // TODO: 실제 제조 결과에서 키워드 코드값을 읽어오도록 연결
        List<string> cupKeywordCodes = GetCurrentCupKeywordCodes();

        ServeResult result = KeywordJudge.Evaluate(
            cupKeywordCodes,
            step.GoodKeywords,
            step.NormalKeywords);

        Debug.Log("[Serve] Result=" + result + ", Cup=[" + string.Join(",", cupKeywordCodes.ToArray()) + "]");

        // 진행 분기는 StoryController가 담당
        storyController.ApplyServeResult(result);
    }

    private List<string> GetCurrentCupKeywordCodes()
    {
        // 예시 기본값. 실제 프로젝트 데이터로 교체
        return new List<string> { "calm", "comfort" };
    }
}
