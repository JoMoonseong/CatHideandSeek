using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// 대본의 자막/퀘스트 글자를 한 번에 바꿔 주는 도우미
// - 아무 오브젝트에 붙이고 칸만 연결해 두면, 게임이 시작될 때마다 자동으로 글자를 바꿈
// - (선택) Play를 끈 상태에서 ⋮ → Apply Story Texts 를 누르면 Inspector 값 자체도 바뀜
[DefaultExecutionOrder(-100)]
public class StoryTexts : MonoBehaviour
{
    [Tooltip("게임이 시작될 때 자동으로 글자 적용")]
    public bool applyOnPlay = true;

    [Header("글자를 바꿀 스크립트들 (있는 것만 연결)")]
    public QuestManager questManager;
    public EyeCloseController eyes;
    public CatJumpDownSequence jumpDown;
    public EveningSequence evening;
    public SleepSequence sleep;
    public NightAnomaly nightAnomaly;
    public NightEnding nightEnding;
    public WindowPasser windowPasser;

    void Awake()
    {
        if (applyOnPlay)
            ApplyStoryTexts();
    }

    [ContextMenu("Apply Story Texts")]
    void ApplyStoryTexts()
    {
        int count = 0;

        if (questManager != null)
        {
            Record(questManager);
            questManager.findCatText = "숨은 보리 찾기 ({0}/{1})";
            count++;
        }

        if (eyes != null)
        {
            Record(eyes);
            eyes.hiddenText = "보리야, 다 숨었니?";
            eyes.countWords = new[] { "하나~", "둘~", "셋~" };
            eyes.countSuffix = "";
            eyes.countInterval = 1.3f;
            eyes.waitingText = "...아직이야?";
            count++;
        }

        if (jumpDown != null)
        {
            Record(jumpDown);
            jumpDown.playLine = "뭐야, 보리야. 놀아 달라고?";
            count++;
        }

        if (evening != null)
        {
            Record(evening);
            evening.dayEndLine = "역시 보리는 숨바꼭질 천재야.";
            evening.rememberLine = "아 맞다, 빨래 걷어야지.";
            evening.laundryQuest = "해가 졌다... 베란다 빨래 걷기";
            evening.collectedLine = "다 걷었다. 바구니에 담자.";
            evening.basketQuest = "걷은 빨래를 바구니에 담기";
            evening.basketDoneLine = "됐다.";
            evening.catGoInsideLine = "보리도 춥나 보네.";
            evening.goInsideQuest = "방으로 들어가서 문 닫기";
            evening.coldLine = "...추워. 이제 자야지.";
            evening.callCatLine = "보리야?";
            evening.quietCatLine = "...오늘은 조용하네.";
            count++;
        }

        if (sleep != null)
        {
            Record(sleep);
            sleep.bedObjective = "피곤하다... 침대에서 좀 쉬자";
            sleep.timeText = "새벽 3시 12분";
            sleep.wakeObjective = "...보리? 이 시간에 왜... 놀아 달라고?";
            sleep.approachObjective = "보리가 놀자고 조른다... 다가가 보자";
            sleep.nightFindText = "보리 찾기 ({0}/{1})";
            count++;
        }

        if (nightAnomaly != null)
        {
            Record(nightAnomaly);
            nightAnomaly.emptyText = "...없다? 분명 여기 숨었는데";
            nightAnomaly.meowHintText = "저쪽에서 보리 소리가 났다";
            nightAnomaly.sneakyText = "...방금 무슨 소리가?";
            nightAnomaly.ghostSeenText = "뭐지?!";
            nightAnomaly.darknessText = "무언가가... 다가오고 있다";
            count++;
        }

        if (windowPasser != null)
        {
            Record(windowPasser);
            windowPasser.afterLine = "...방금 창밖에 뭐가 지나갔어?";
            count++;
        }

        if (nightEnding != null)
        {
            Record(nightEnding);
            nightEnding.realCatText = "...저쪽에서도 보리 소리가?";
            nightEnding.realCatQuest = "소리가 나는 곳으로 가 보자";
            nightEnding.realCatSeenText = "...보리? 네가 왜 밖에 있어?";
            nightEnding.behindText = "그럼... 지금까지 나랑 있던 건...";
            nightEnding.endingLines = new[]
            {
                "그날 저녁, 보리는 빨래 바구니 속에서 잠든 채\n베란다에 남겨졌다.",
                "...그럼 그때 방으로 들어온 건 누구였을까."
            };
            nightEnding.endText = "END";
            count++;
        }

        Debug.Log("[StoryTexts] 자막 적용 완료 (" + count + "개 스크립트)");
    }

    void Record(Object target)
    {
#if UNITY_EDITOR
        Undo.RecordObject(target, "Apply Story Texts");
        EditorUtility.SetDirty(target);
#endif
    }
}