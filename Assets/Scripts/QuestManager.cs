using System.Collections;
using UnityEngine;
using TMPro;

// 화면 왼쪽 위에 "목표"를 보여 주는 간단한 퀘스트 진행
// 기존 스크립트는 수정하지 않고, 공개된 상태(MilkConsumed, IsOpen 등)를 지켜보며 진행한다.
public class QuestManager : MonoBehaviour
{
    [Header("References (게임 상태)")]
    public PlayerController playerController;
    public DrinkInteraction drinkInteraction;
    public FridgeDoor fridgeDoor;
    public CatHideAndSeek catHideAndSeek;

    [Header("References (UI)")]
    [Tooltip("Canvas > QuestPanel (CanvasGroup이 없으면 자동 추가)")]
    public RectTransform questPanel;
    public TMP_Text titleText;
    public TMP_Text objectiveText;

    [Header("Texts")]
    public string titleLabel = "목표";
    public string drinkMilkText = "냉장고에서 우유를 꺼내 마시기";
    public string closeFridgeText = "냉장고 문 닫기";
    [Tooltip("{0} = 찾은 횟수, {1} = 목표 횟수")]
    public string findCatText = "숨은 고양이 찾기 ({0}/{1})";
    [Tooltip("낮 숨바꼭질을 다 끝낸 뒤 표시할 문구 (비우면 패널 숨김)")]
    public string afterDayText = "어느새 밖이 어두워지고 있다...";

    [Header("Timing")]
    [Tooltip("조작이 가능해진 뒤 이 시간만큼 지나야 첫 목표 표시 (오프닝 직후 깜빡임 방지)")]
    public float firstShowDelay = 0.5f;
    [Tooltip("완료된 목표에 취소선을 보여 주는 시간")]
    public float completeHoldTime = 1.0f;
    public float fadeSpeed = 4f;
    public Color completedColor = new Color(0.7f, 0.7f, 0.7f, 1f);

    private CanvasGroup panelGroup;
    private Color normalColor = Color.white;
    private bool hasObjective;
    private Vector3 panelBaseScale = Vector3.one;
    private float punchTime = -10f;

    void Awake()
    {
        if (questPanel == null || objectiveText == null)
        {
            Debug.LogError(
                "QuestManager: Quest Panel과 Objective Text를 연결해 줘!"
            );
            enabled = false;
            return;
        }

        panelGroup = questPanel.GetComponent<CanvasGroup>();
        if (panelGroup == null)
            panelGroup = questPanel.gameObject.AddComponent<CanvasGroup>();

        panelGroup.alpha = 0f;
        panelGroup.blocksRaycasts = false;   // 터치를 막지 않게
        panelGroup.interactable = false;

        normalColor = objectiveText.color;
        panelBaseScale = questPanel.localScale;

        if (titleText != null)
            titleText.text = titleLabel;
    }

    void Start()
    {
        StartCoroutine(QuestFlow());
    }

    void Update()
    {
        // 조작 가능할 때만 보이고, 컷신/살펴보기/우유 마시기 중에는 숨김
        bool controlActive = playerController == null || playerController.enabled;
        float targetAlpha = hasObjective && controlActive ? 1f : 0f;

        panelGroup.alpha = Mathf.MoveTowards(
            panelGroup.alpha,
            targetAlpha,
            fadeSpeed * Time.deltaTime
        );

        // 목표가 바뀔 때 살짝 커졌다 돌아오는 효과
        float t = (Time.time - punchTime) / 0.3f;
        float punch = t < 1f ? Mathf.Sin(t * Mathf.PI) * 0.06f : 0f;
        questPanel.localScale = panelBaseScale * (1f + punch);
    }

    IEnumerator QuestFlow()
    {
        // 0. 오프닝이 끝나고 조작이 가능해질 때까지 대기
        yield return WaitForControl(firstShowDelay);

        // 1. 우유 마시기
        if (drinkInteraction != null && !drinkInteraction.MilkConsumed)
        {
            SetObjective(drinkMilkText);
            yield return new WaitUntil(() => drinkInteraction.MilkConsumed);
            yield return WaitForControl(0.2f);
            yield return CompleteObjective();
        }

        // 2. 냉장고 문 닫기
        if (fridgeDoor != null)
        {
            SetObjective(closeFridgeText);
            yield return new WaitUntil(() => !fridgeDoor.IsOpen && !fridgeDoor.IsMoving);
            yield return CompleteObjective();
        }

        // 3. 고양이 찾기 (야옹 → 점프 컷신 동안은 자동으로 숨겨짐)
        if (catHideAndSeek != null)
        {
            int goal = Mathf.Max(1, catHideAndSeek.roundsBeforeNight);
            int shownCount = -1;

            while (catHideAndSeek.FoundCount < goal)
            {
                if (shownCount != catHideAndSeek.FoundCount)
                {
                    shownCount = catHideAndSeek.FoundCount;
                    SetObjective(string.Format(findCatText, shownCount, goal));
                }

                yield return null;
            }

            SetObjective(string.Format(findCatText, goal, goal));
            yield return WaitForControl(0.2f);
            yield return CompleteObjective();
        }

        // 4. 낮 끝
        if (!string.IsNullOrEmpty(afterDayText))
            SetObjective(afterDayText);
        else
            hasObjective = false;
    }

    // 조작 가능 상태가 delay초 동안 이어질 때까지 대기
    IEnumerator WaitForControl(float delay)
    {
        float activeTime = 0f;

        while (activeTime < delay)
        {
            bool controlActive = playerController == null || playerController.enabled;
            activeTime = controlActive ? activeTime + Time.deltaTime : 0f;
            yield return null;
        }
    }

    // 다른 스크립트(NightSequence 등)에서 목표 문구 바꾸기
    public void ShowObjective(string text)
    {
        if (string.IsNullOrEmpty(text))
            hasObjective = false;
        else
            SetObjective(text);
    }

    void SetObjective(string text)
    {
        objectiveText.color = normalColor;
        objectiveText.text = text;
        hasObjective = true;
        punchTime = Time.time;
    }

    IEnumerator CompleteObjective()
    {
        // 취소선 + 회색으로 잠깐 보여 준 뒤 다음 목표로
        objectiveText.color = completedColor;
        objectiveText.text = "<s>" + objectiveText.text + "</s>";

        yield return new WaitForSeconds(completeHoldTime);
    }
}