using UnityEngine;
using UnityEngine.Events;

public class CatHideAndSeek : MonoBehaviour
{
    [Header("Cat")]
    public CatMovement catMovement;

    [Header("Hide Spots")]
    public Transform[] hideSpots;

    private Transform previousSpot;


    [Header("Game Start")]
    [Tooltip("켜면 게임 시작 즉시 숨바꼭질 시작 (테스트용). " +
             "정식 흐름에서는 꺼 두고 CatJumpDownSequence가 시작시킨다.")]
    public bool autoStartHideAndSeek = false;

    [Header("Day Rounds (낮 숨바꼭질 횟수)")]
    [Tooltip("이 횟수만큼 찾으면 낮 숨바꼭질 끝 (밤으로 넘어가는 신호)")]
    public int roundsBeforeNight = 3;
    [Tooltip("켜면 정해진 횟수를 다 찾은 뒤 고양이가 더 이상 숨지 않음")]
    public bool stopAfterDayRounds = true;

    [Header("Night Rounds (밤 숨바꼭질)")]
    [Tooltip("밤에 찾아야 하는 횟수")]
    public int nightRounds = 3;
    [Tooltip("밤 숨바꼭질을 모두 끝냈을 때 한 번 호출")]
    public UnityEvent onNightRoundsComplete = new UnityEvent();

    [Header("Night Anomaly (선택)")]
    [Tooltip("연결하면 밤 숨바꼭질에서 살펴보기 결과를 NightAnomaly가 정함 (빈 곳, 귀신 등)")]
    public NightAnomaly nightAnomaly;

    [Header("Eye Close (선택)")]
    [Tooltip("연결하면 매 라운드마다 플레이어가 눈을 감고 숫자를 세는 동안 고양이가 숨음")]
    public EyeCloseController eyeClose;

    [Header("Events")]
    [Tooltip("고양이를 찾을 때마다 호출 (찾은 횟수 전달)")]
    public UnityEvent<int> onCatFound = new UnityEvent<int>();
    [Tooltip("낮 숨바꼭질을 모두 끝냈을 때 한 번 호출 (밤 전환 연결용)")]
    public UnityEvent onDayRoundsComplete = new UnityEvent();

    // 현재 고양이가 선택한 숨는 장소
    public Transform CurrentHideSpot { get; private set; }

    // 지금까지 찾은 횟수
    public int FoundCount { get; private set; }

    // 숨바꼭질이 한 번이라도 시작됐는지 (퀘스트 UI 등에서 사용)
    public bool HasStarted { get; private set; }

    public bool DayRoundsComplete => FoundCount >= roundsBeforeNight;

    // 밤 숨바꼭질 상태
    public bool IsNightPhase { get; private set; }
    public int NightFoundCount { get; private set; }
    public bool NightRoundsComplete => NightFoundCount >= nightRounds;

    // 밤 숨바꼭질 시작 (SleepSequence가 호출)
    public void BeginNightRounds()
    {
        IsNightPhase = true;
        NightFoundCount = 0;
        previousSpot = null;

        Debug.Log("CatHideAndSeek: 밤 숨바꼭질 시작");
        StartHideAndSeek();
    }

    void Start()
    {
        if (catMovement == null)
        {
            Debug.LogError(
                "CatHideAndSeek: CatMovement가 연결되지 않았어!"
            );
            return;
        }

        if (catMovement.hideAndSeek != this)
            catMovement.hideAndSeek = this;

        // 정식 흐름: 오프닝 → 야옹 → 점프 → CatJumpDownSequence.BeginHideAndSeek()
        // 여기서는 테스트용으로 켰을 때만 바로 시작한다
        if (autoStartHideAndSeek && !catMovement.testMode)
            StartHideAndSeek();
    }

    public void StartHideAndSeek()
    {
        if (catMovement == null ||
            hideSpots == null ||
            hideSpots.Length == 0)
        {
            Debug.LogWarning(
                "CatHideAndSeek: 숨는 장소 설정을 확인해 줘."
            );
            return;
        }

        if (IsNightPhase)
        {
            // 밤 숨바꼭질을 모두 끝냈으면 더 숨지 않음
            if (NightRoundsComplete)
            {
                Debug.Log("CatHideAndSeek: 밤 숨바꼭질 완료 - 더 이상 숨지 않아.");
                return;
            }
        }
        else if (stopAfterDayRounds && DayRoundsComplete)
        {
            // 낮 숨바꼭질을 모두 끝냈으면 더 숨지 않음 (잠들기 대기)
            Debug.Log("CatHideAndSeek: 낮 숨바꼭질 완료 - 더 이상 숨지 않아.");
            return;
        }

        // 눈 감기 연출이 있으면: 플레이어가 눈을 감은 뒤에 실제로 숨기 시작
        if (eyeClose != null && eyeClose.isActiveAndEnabled)
        {
            eyeClose.RequestHideRound(this);
            return;
        }

        StartRoundNow();
    }

    // 실제로 숨는 장소를 고르고 고양이를 출발시킴
    // (EyeCloseController가 눈을 다 감은 뒤 호출. 시작 못 하면 false)
    public bool StartRoundNow()
    {
        if (catMovement == null ||
            hideSpots == null ||
            hideSpots.Length == 0)
            return false;

        // 고양이가 아직 움직일 수 없는 상태(서랍장 위, Agent 꺼짐 등)라면
        // 숨는 장소를 고르지 않는다
        if (!catMovement.IsReadyToMove)
        {
            Debug.LogWarning(
                "CatHideAndSeek: 고양이가 아직 NavMesh 위에서 움직일 수 없어서 " +
                "숨바꼭질을 시작하지 않았어."
            );
            return false;
        }

        int selectedIndex = -1;

        // 이전과 다른 장소가 몇 개 있는지 확인
        int availableCount = 0;

        for (int i = 0; i < hideSpots.Length; i++)
        {
            if (hideSpots[i] != null &&
                hideSpots[i] != previousSpot)
            {
                availableCount++;
            }
        }

        // 이전 장소 외에 선택 가능한 장소가 없다면
        // 같은 장소도 허용
        bool allowPrevious = availableCount == 0;

        int targetNumber = Random.Range(
            0,
            allowPrevious ? CountValidSpots() : availableCount
        );

        for (int i = 0; i < hideSpots.Length; i++)
        {
            if (hideSpots[i] == null)
                continue;

            if (!allowPrevious &&
                hideSpots[i] == previousSpot)
                continue;

            if (targetNumber == 0)
            {
                selectedIndex = i;
                break;
            }

            targetNumber--;
        }

        if (selectedIndex == -1)
        {
            Debug.LogWarning(
                "CatHideAndSeek: 유효한 HideSpot이 없어."
            );
            return false;
        }

        CurrentHideSpot = hideSpots[selectedIndex];
        previousSpot = CurrentHideSpot;

        Debug.Log(
            "고양이의 다음 숨는 장소: " +
            CurrentHideSpot.name
        );

        HasStarted = true;

        catMovement.SetHideTarget(CurrentHideSpot);
        return true;
    }

    private int CountValidSpots()
    {
        int count = 0;

        foreach (Transform spot in hideSpots)
        {
            if (spot != null)
                count++;
        }

        return count;
    }

    bool AnomalyActive =>
        IsNightPhase &&
        nightAnomaly != null &&
        nightAnomaly.isActiveAndEnabled;

    // 이 장소를 살펴볼 수 있는지 (FurniturePeek 버튼 표시용)
    // 밤 이변 중에는 NightAnomaly가 정함 (고양이가 없는 곳도 살펴보게 할 수 있음)
    public bool IsCatHiddenAt(Transform hideSpot)
    {
        if (AnomalyActive)
            return nightAnomaly.IsPeekableAt(hideSpot);

        return RealIsCatHiddenAt(hideSpot);
    }

    // 고양이가 정말로 그 장소에 숨어 있는지
    public bool RealIsCatHiddenAt(Transform hideSpot)
    {
        return
            hideSpot != null &&
            CurrentHideSpot == hideSpot &&
            catMovement != null &&
            catMovement.IsHiddenAtSpot;
    }

    // 플레이어가 해당 장소를 살펴봤을 때 호출
    public bool TryFindCat(Transform hideSpot)
    {
        if (AnomalyActive)
            return nightAnomaly.HandlePeek(hideSpot);

        if (!RealIsCatHiddenAt(hideSpot))
            return false;

        Debug.Log("고양이 발견 성공!");

        bool found = catMovement.FoundByPlayer();
        RegisterFound(found);
        return found;
    }

    // NightAnomaly가 연출을 마친 뒤 고양이를 '발견된' 상태로 만들 때 사용
    public bool ForceFindCat()
    {
        if (catMovement == null || !catMovement.IsHiddenAtSpot)
            return false;

        bool found = catMovement.FoundByPlayer();
        RegisterFound(found);
        return found;
    }

    // 고양이 반응(놀라서 도망) 없이 '찾음'으로만 셈 (NightAnomaly 연출용)
    public void CountFoundSilently()
    {
        RegisterFound(true);
    }

    void RegisterFound(bool found)
    {
        if (found && IsNightPhase)
        {
            NightFoundCount++;
            Debug.Log("밤에 고양이를 찾은 횟수: " + NightFoundCount + " / " + nightRounds);

            onCatFound?.Invoke(NightFoundCount);

            if (NightFoundCount == nightRounds)
                onNightRoundsComplete?.Invoke();
        }
        else if (found)
        {
            FoundCount++;
            Debug.Log("고양이를 찾은 횟수: " + FoundCount + " / " + roundsBeforeNight);

            onCatFound?.Invoke(FoundCount);

            if (FoundCount == roundsBeforeNight)
                onDayRoundsComplete?.Invoke();
        }
    }
}