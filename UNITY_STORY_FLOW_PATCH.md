# Unity 스토리/술 판정 분리 패치 가이드

아래 코드는 현재 `SimpleStoryController + DrinkServeController` 구조를 유지하면서,
다음 문제를 해결하기 위한 최소 패치입니다.

- `Wait For Mix` 구간에서 배경 클릭 무시
- 술 건네기 버튼 클릭에서만 판정
- 판정 후 결과 대사는 자동 스킵되지 않고 클릭으로 진행
- 로컬라이즈 파일(`Lang_kr/en.json`)과 스토리 진행 데이터 분리

---

## 1) StoryStep 구조 변경 (serve 분기 정보 추가)

```csharp
[System.Serializable]
public class StoryStep
{
    public string DayKey;
    public string SpeakerKey;
    public string DialogueKey;
    public string KeywordKey;

    [Header("Flow")]
    public bool WaitForMix; // true면 이 스텝에서 술 건네기 대기

    [Header("Serve Branch (WaitForMix=true 일 때 사용)")]
    public int NextOnGood = -1;
    public int NextOnNormal = -1;
    public int NextOnBad = -1;

    [Header("Optional explicit next for normal lines")]
    public int NextIndex = -1; // -1이면 index+1
}
```

---

## 2) SimpleStoryController 핵심 상태머신 추가

```csharp
public enum StoryState
{
    Reading,          // 일반 대사: 배경 클릭으로 다음
    WaitingForServe,  // 술 대기: 배경 클릭 무시, 건네기만 허용
    ResultDialogue,   // 판정 이후 대사 구간: 다시 배경 클릭 진행
    End
}
```

```csharp
public class SimpleStoryController : MonoBehaviour
{
    [SerializeField] private List<StoryStep> steps;
    [SerializeField] private Button serveButton;

    private int currentIndex;
    private StoryState state;

    public StoryState State => state;
    public bool IsWaitingForServe => state == StoryState.WaitingForServe;

    private void Start()
    {
        currentIndex = 0;
        state = StoryState.Reading;
        if (serveButton != null) serveButton.gameObject.SetActive(false);
        ShowCurrentStep();
    }

    public void OnBackgroundClicked()
    {
        // 술 대기 중이면 배경 클릭 무시
        if (state == StoryState.WaitingForServe || state == StoryState.End) return;

        MoveNextLinear();
    }

    private void MoveNextLinear()
    {
        if (currentIndex < 0 || currentIndex >= steps.Count)
        {
            state = StoryState.End;
            return;
        }

        int explicitNext = steps[currentIndex].NextIndex;
        currentIndex = explicitNext >= 0 ? explicitNext : currentIndex + 1;

        if (currentIndex >= steps.Count)
        {
            state = StoryState.End;
            if (serveButton != null) serveButton.gameObject.SetActive(false);
            return;
        }

        ShowCurrentStep();
    }

    private void ShowCurrentStep()
    {
        StoryStep step = steps[currentIndex];

        // LocalizationManager로 key -> text 표시
        // dayText.text = LocalizationManager.Instance.Get(step.DayKey);
        // ... 생략

        if (step.WaitForMix)
        {
            state = StoryState.WaitingForServe;
            if (serveButton != null) serveButton.gameObject.SetActive(true);
        }
        else
        {
            if (state != StoryState.ResultDialogue)
                state = StoryState.Reading;

            if (serveButton != null) serveButton.gameObject.SetActive(false);
        }
    }

    public void ApplyServeResult(ServeResult result)
    {
        if (state != StoryState.WaitingForServe) return;

        StoryStep step = steps[currentIndex];

        int next = result switch
        {
            ServeResult.Good => step.NextOnGood,
            ServeResult.Normal => step.NextOnNormal,
            _ => step.NextOnBad
        };

        if (next < 0 || next >= steps.Count)
        {
            Debug.LogWarning($"Invalid branch index: {next}");
            state = StoryState.End;
            if (serveButton != null) serveButton.gameObject.SetActive(false);
            return;
        }

        if (serveButton != null) serveButton.gameObject.SetActive(false);

        currentIndex = next;
        state = StoryState.ResultDialogue; // 결과 대사는 자동으로 끝까지 넘기지 않음
        ShowCurrentStep();
    }
}
```

---

## 3) DrinkServeController는 판정 호출 + 결과 전달만

```csharp
public enum ServeResult
{
    Good,
    Normal,
    Bad
}

public class DrinkServeController : MonoBehaviour
{
    [SerializeField] private SimpleStoryController storyController;

    public void ServeCurrentDrink()
    {
        if (storyController == null || !storyController.IsWaitingForServe)
            return;

        // 현재 컵의 내부 키워드 (영어 코드값)
        // 예: organize, fresh, mysterious
        List<string> cupKeywords = GetCurrentCupKeywordCodes();

        // 현재 WaitForMix step의 목표 키워드와 비교
        ServeResult result = EvaluateServeResult(cupKeywords);

        // 핵심: 스토리 진행 결정은 StoryController가 함
        storyController.ApplyServeResult(result);
    }

    private List<string> GetCurrentCupKeywordCodes()
    {
        // 기존 레시피 결과에서 emotion/taste/mood 코드를 읽어서 반환
        return new List<string>();
    }

    private ServeResult EvaluateServeResult(List<string> cupKeywordCodes)
    {
        // 기존 판정 로직 연결
        return ServeResult.Normal;
    }
}
```

---

## 4) 판정 로직(항상 Good 방지)

```csharp
public static class KeywordJudge
{
    public static ServeResult Evaluate(
        IEnumerable<string> cup,
        IEnumerable<string> targetGood,
        IEnumerable<string> targetNormal)
    {
        HashSet<string> cupSet = new HashSet<string>(Normalize(cup));
        HashSet<string> goodSet = new HashSet<string>(Normalize(targetGood));
        HashSet<string> normalSet = new HashSet<string>(Normalize(targetNormal));

        if (cupSet.Overlaps(goodSet)) return ServeResult.Good;
        if (cupSet.Overlaps(normalSet)) return ServeResult.Normal;
        return ServeResult.Bad;
    }

    private static IEnumerable<string> Normalize(IEnumerable<string> src)
    {
        if (src == null) yield break;

        foreach (var s in src)
        {
            if (string.IsNullOrWhiteSpace(s)) continue;
            yield return s.Trim().ToLowerInvariant();
        }
    }
}
```

---

## 5) JSON 분리 권장

### `Localization/Lang_kr.json`, `Lang_en.json`
- 텍스트만 유지 (`text.*`, `name.*`, `ui.*`)
- 스토리 순서/분기 정보는 넣지 않음

### `Story/day1.story.json`
- 노드/분기/serve 필요 여부만 관리
- 문장은 `textKey`로만 참조

예시:

```json
{
  "dayId": "day1",
  "nodes": [
    { "id": "s_01", "textKey": "text.1", "next": "s_02" },
    {
      "id": "serve_01",
      "textKey": "text.narr.6",
      "requireServe": true,
      "goodKeywords": ["calm", "comfort"],
      "normalKeywords": ["calm"],
      "nextOnGood": "good_01",
      "nextOnNormal": "normal_01",
      "nextOnBad": "bad_01"
    }
  ]
}
```

---

## 6) Unity Inspector 설정 체크

- `Drink` 버튼 기본 비활성(시작 시)
- `Wait For Mix` 스텝에만 버튼 활성
- 배경 클릭 이벤트는 `SimpleStoryController.OnBackgroundClicked`로만 연결
- `Drink` 버튼 OnClick은 `DrinkServeController.ServeCurrentDrink` 1개만 연결

---

## 7) 디버깅 로그 추천

아래 로그를 잠깐 넣어두면 흐름 꼬임을 바로 확인할 수 있습니다.

- 현재 state
- currentIndex
- WaitForMix 진입/해제 시점
- Serve 클릭 시 판정값(Good/Normal/Bad)
- ApplyServeResult 이후 이동 index

