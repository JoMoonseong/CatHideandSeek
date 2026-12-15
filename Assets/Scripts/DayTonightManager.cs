using System.Collections;
using UnityEngine;

// 낮 숨바꼭질(고양이 3번 찾기)이 끝나면 밤으로 전환
// DayNightManager / CatHideAndSeek 코드는 수정하지 않고 이벤트에만 연결한다.
public class DayToNightTrigger : MonoBehaviour
{
    [Header("References")]
    public CatHideAndSeek catHideAndSeek;
    public DayNightManager dayNightManager;
    public PlayerController playerController;

    [Header("Timing")]
    [Tooltip("마지막으로 고양이를 찾은 뒤, 플레이어가 조작을 되찾고 나서 밤이 시작될 때까지의 시간")]
    public float delayAfterControl = 2f;

    [Tooltip("밤으로 바뀌는 속도 (DayNightManager의 Transition Speed를 이 값으로 바꿈). " +
             "작을수록 천천히 어두워짐. 0 이하면 기존 값 유지")]
    public float nightTransitionSpeed = 0.4f;

    private bool triggered;

    void OnEnable()
    {
        if (catHideAndSeek != null)
            catHideAndSeek.onDayRoundsComplete.AddListener(OnDayRoundsComplete);
    }

    void OnDisable()
    {
        if (catHideAndSeek != null)
            catHideAndSeek.onDayRoundsComplete.RemoveListener(OnDayRoundsComplete);
    }

    void Start()
    {
        if (catHideAndSeek == null || dayNightManager == null)
        {
            Debug.LogError(
                "DayToNightTrigger: Cat Hide And Seek과 Day Night Manager를 연결해 줘!"
            );
        }
    }

    void OnDayRoundsComplete()
    {
        if (triggered)
            return;

        triggered = true;
        StartCoroutine(BeginNight());
    }

    IEnumerator BeginNight()
    {
        // 살펴보기 카메라에서 돌아와 조작이 가능해질 때까지 대기
        float activeTime = 0f;

        while (activeTime < delayAfterControl)
        {
            bool controlActive = playerController == null || playerController.enabled;
            activeTime = controlActive ? activeTime + Time.deltaTime : 0f;
            yield return null;
        }

        if (dayNightManager == null)
            yield break;

        if (nightTransitionSpeed > 0f)
            dayNightManager.transitionSpeed = nightTransitionSpeed;

        dayNightManager.SetNight();

        Debug.Log("밤이 시작됐어.");
    }

    // 테스트용: Play 중 컴포넌트 ⋮ 메뉴에서 바로 밤으로
    [ContextMenu("Test Begin Night")]
    void TestBeginNight()
    {
        if (Application.isPlaying)
            OnDayRoundsComplete();
    }
}