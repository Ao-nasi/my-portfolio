using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SimpleStoryController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private TMP_Text keywordText;
    [SerializeField] private Button serveButton;

    [Header("Data")]
    [SerializeField] private List<StoryStep> steps = new List<StoryStep>();

    private int _currentIndex;
    private StoryState _state = StoryState.Reading;

    public StoryState State { get { return _state; } }
    public bool IsWaitingForServe { get { return _state == StoryState.WaitingForServe; } }

    public StoryStep CurrentStep
    {
        get
        {
            if (_currentIndex < 0 || _currentIndex >= steps.Count)
                return null;
            return steps[_currentIndex];
        }
    }

    private void Start()
    {
        _currentIndex = 0;
        _state = StoryState.Reading;

        if (serveButton != null)
            serveButton.gameObject.SetActive(false);

        ShowCurrentStep();
    }

    public void OnBackgroundClicked()
    {
        if (_state == StoryState.WaitingForServe || _state == StoryState.End)
            return;

        MoveNextLinear();
    }

    public void ApplyServeResult(ServeResult result)
    {
        if (_state != StoryState.WaitingForServe)
            return;

        StoryStep step = CurrentStep;
        if (step == null)
        {
            ForceEnd();
            return;
        }

        int next = -1;
        switch (result)
        {
            case ServeResult.Good:
                next = step.NextOnGood;
                break;
            case ServeResult.Normal:
                next = step.NextOnNormal;
                break;
            default:
                next = step.NextOnBad;
                break;
        }

        if (!IsValidIndex(next))
        {
            Debug.LogWarning("[Story] Invalid branch index: " + next);
            ForceEnd();
            return;
        }

        if (serveButton != null)
            serveButton.gameObject.SetActive(false);

        _currentIndex = next;
        _state = StoryState.ResultDialogue;
        ShowCurrentStep();
    }

    private void MoveNextLinear()
    {
        StoryStep step = CurrentStep;
        if (step == null)
        {
            ForceEnd();
            return;
        }

        int next = step.NextIndex >= 0 ? step.NextIndex : _currentIndex + 1;

        if (!IsValidIndex(next))
        {
            ForceEnd();
            return;
        }

        _currentIndex = next;

        if (_state == StoryState.ResultDialogue && !CurrentStep.WaitForMix)
            _state = StoryState.Reading;

        ShowCurrentStep();
    }

    private void ShowCurrentStep()
    {
        StoryStep step = CurrentStep;
        if (step == null)
        {
            ForceEnd();
            return;
        }

        // 네 프로젝트 LocalizationManager 연결 포인트
        // 예) dayText.text = LocalizationManager.Instance.Get(step.DayKey);
        if (dayText != null) dayText.text = step.DayKey;
        if (nameText != null) nameText.text = step.SpeakerKey;
        if (dialogueText != null) dialogueText.text = step.DialogueKey;
        if (keywordText != null) keywordText.text = step.KeywordKey;

        if (step.WaitForMix)
        {
            _state = StoryState.WaitingForServe;
            if (serveButton != null)
                serveButton.gameObject.SetActive(true);
        }
        else
        {
            if (_state != StoryState.ResultDialogue)
                _state = StoryState.Reading;

            if (serveButton != null)
                serveButton.gameObject.SetActive(false);
        }
    }

    private bool IsValidIndex(int idx)
    {
        return idx >= 0 && idx < steps.Count;
    }

    private void ForceEnd()
    {
        _state = StoryState.End;
        if (serveButton != null)
            serveButton.gameObject.SetActive(false);

        Debug.Log("[Story] End");
    }
}
