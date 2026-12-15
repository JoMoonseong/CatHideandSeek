using System.Collections;
using UnityEngine;

// 밤 이벤트를 순서대로 진행
// 1. 고양이가 어두운 구석을 바라보며 울음 → 플레이어가 다가가면 스탠드가 짧게 깜빡
// 2. 플레이어가 안 볼 때 책상 조명이 꺼짐 → 플레이어가 발견
// 3. 먼 곳부터 불이 하나씩 꺼짐 → 고양이가 플레이어 쪽으로 도망 → 천장 조명만 깜빡이며 남음
public class NightSequence : MonoBehaviour
{
    [Header("References")]
    public DayNightManager dayNightManager;
    public NightAtmosphere atmosphere;
    public CatMovement cat;
    public Transform player;
    public Camera playerCamera;
    public QuestManager questManager;

    [Header("Start")]
    [Tooltip("밤이 되고 이 시간 뒤에 이벤트 시작 (조명이 다 켜질 때까지 기다림)")]
    public float startDelay = 6f;

    [Header("1. 구석을 바라보는 고양이")]
    [Tooltip("고양이가 걸어가서 멈출 위치 (바닥, NavMesh 위). 파란 화살표 방향을 바라봄")]
    public Transform stareSpot;
    [Tooltip("고양이가 고개를 돌려 바라볼 '아무것도 없는' 지점 (어두운 구석)")]
    public Transform stareTarget;
    [Tooltip("플레이어가 다가오면 깜빡일 조명 번호 (NightAtmosphere Lamps의 Element 번호)")]
    public int stareFlickerLamp = 2;
    public float meowInterval = 3f;
    [Tooltip("플레이어가 고양이에게 이 거리 안으로 오면 다음으로")]
    public float approachDistance = 2.5f;
    [Tooltip("플레이어가 안 와도 이 시간이 지나면 다음으로")]
    public float stareTimeout = 45f;
    public string stareObjective = "고양이가 이상하다... 가까이 가 보자";

    [Header("2. 안 볼 때 꺼지는 조명")]
    [Tooltip("몰래 꺼질 조명 번호")]
    public int sneakyOffLamp = 1;
    [Tooltip("1단계가 끝나고 최소 이 시간이 지나야 꺼짐")]
    public float sneakyMinDelay = 6f;
    [Tooltip("플레이어가 그 조명을 이 시간 동안 연속으로 안 보고 있어야 꺼짐")]
    public float notLookingTime = 1.5f;
    public string noticeObjective = "...방금 불을 끈 적이 없는데";
    [Tooltip("조명이 꺼진 직후 표시할 문구 (플레이어가 돌아보게 하는 힌트)")]
    public string afterOffHint = "...방금 무슨 소리가?";
    [Tooltip("선택: 조명이 꺼질 때 '딸깍' 소리. 책상 조명 근처에 둔 AudioSource (Spatial Blend 1 = 3D)")]
    public AudioSource sneakyOffSound;
    [Tooltip("꺼진 뒤 고양이가 그쪽을 돌아보며 울지")]
    public bool catLooksAtSneakyLamp = true;
    [Tooltip("플레이어가 발견하지 않아도 이 시간이 지나면 다음 단계로")]
    public float noticeTimeout = 15f;

    [Header("3. 다가오는 어둠")]
    [Tooltip("2단계 발견 후 이 시간 뒤 시작")]
    public float approachDelay = 5f;
    [Tooltip("꺼지는 순서 (먼 곳 → 가까운 곳). 천장 조명은 넣지 말기")]
    public int[] lightsOutOrder = { 2 };
    public float lightsOutInterval = 2.5f;
    [Tooltip("마지막까지 남아 깜빡일 조명 번호 (천장)")]
    public int lastLamp = 0;
    [Tooltip("고양이가 겁먹고 달려갈 위치 (플레이어 근처나 침대 밑 등)")]
    public Transform catFleeSpot;
    public string darknessObjective = "무언가가... 다가오고 있다";

    [Header("Visibility")]
    [Tooltip("벽/가구에 가려지면 '안 보고 있음'으로 판단할 레이어")]
    public LayerMask occlusionMask = ~0;

    [Header("Debug")]
    public bool logSteps = true;
    [Tooltip("무엇에 가려졌는지 Console에 표시 (확인 후 끄기)")]
    public bool logVisibility = false;

    private bool started;

    public int CurrentStep { get; private set; }
    public bool IsFinished { get; private set; }

    void Start()
    {
        if (dayNightManager == null || atmosphere == null || cat == null ||
            player == null || playerCamera == null)
        {
            Debug.LogError(
                "NightSequence: Day Night Manager / Atmosphere / Cat / Player / Player Camera를 연결해 줘!"
            );
            enabled = false;
        }
    }

    void Update()
    {
        if (started)
            return;

        if (dayNightManager.currentTime == DayNightManager.TimeOfDay.Night)
        {
            started = true;
            StartCoroutine(RunSequence());
        }
    }

    IEnumerator RunSequence()
    {
        yield return new WaitForSeconds(startDelay);

        // 무작위 깜빡임은 끄고, 이벤트로만 깜빡이게
        atmosphere.StopRandomFlicker();

        yield return StepStare();
        yield return StepSneakyLightOff();
        yield return StepDarknessApproaches();

        IsFinished = true;
        Log("밤 이벤트 끝 (다음 연출 연결 대기)");
    }

    // ── 1. 구석을 바라보는 고양이 ──────────────────

    IEnumerator StepStare()
    {
        CurrentStep = 1;
        Log("1단계: 고양이가 구석을 바라봄");

        cat.BeginScripted();

        if (stareSpot != null)
        {
            cat.ScriptedMoveTo(stareSpot, false);
            yield return new WaitUntil(() => cat.IsScriptedArrived);
        }

        if (stareTarget != null)
            cat.ScriptedLookAt(stareTarget);

        ShowObjective(stareObjective);

        float elapsed = 0f;
        float nextMeow = 1f;

        while (elapsed < stareTimeout)
        {
            elapsed += Time.deltaTime;

            if (elapsed >= nextMeow)
            {
                cat.ScriptedMeow();
                nextMeow += meowInterval * Random.Range(0.8f, 1.3f);
            }

            if (DistanceToCat() <= approachDistance)
                break;

            yield return null;
        }

        bool approached = DistanceToCat() <= approachDistance;
        Log(approached ? "플레이어가 고양이에게 다가옴" : "시간 초과로 다음 진행");

        // 플레이어가 고양이를 보고 있을 때 → 구석 근처 조명이 짧게 깜빡
        // (최대 4초 동안 고양이를 쳐다보기를 기다림)
        float lookWait = 0f;

        while (lookWait < 4f && !IsInView(cat.transform.position + Vector3.up * 0.25f, cat.transform))
        {
            lookWait += Time.deltaTime;
            yield return null;
        }

        yield return new WaitForSeconds(0.4f);
        atmosphere.FlickerLamp(stareFlickerLamp, 2, 0.35f);
        Log("구석 조명 깜빡");

        // 고양이는 계속 그 구석을 바라봄 (울음은 멈춤)
        yield return new WaitForSeconds(3f);
    }

    // ── 2. 안 볼 때 꺼지는 조명 ──────────────────

    IEnumerator StepSneakyLightOff()
    {
        CurrentStep = 2;
        Log("2단계: 안 볼 때 조명이 꺼짐");

        ShowObjective("");

        yield return new WaitForSeconds(sneakyMinDelay);

        Transform lampPoint = atmosphere.GetLampTransform(sneakyOffLamp);

        if (lampPoint == null || !atmosphere.IsLampOn(sneakyOffLamp))
            yield break;

        // 플레이어가 그 조명을 일정 시간 연속으로 안 보고 있을 때만 끔
        Log("책상 조명을 안 보고 있으면 꺼짐 (등지거나 벽에 가려지면 됨)");
        float notLooking = 0f;

        Transform lampRoot = lampPoint.parent != null ? lampPoint.parent : lampPoint;
        bool lastSeen = true;

        while (notLooking < notLookingTime)
        {
            bool seen = IsInView(lampPoint.position, lampRoot);

            if (seen != lastSeen)
            {
                Log(seen ? "책상 조명이 보임 → 대기" : "책상 조명이 안 보임 → 카운트 시작");
                lastSeen = seen;
            }

            notLooking = seen ? 0f : notLooking + Time.deltaTime;
            yield return null;
        }

        atmosphere.SetLamp(sneakyOffLamp, false, true, false);
        Log("조명이 몰래 꺼짐");

        // ① 등 뒤에서 "딸깍"
        if (sneakyOffSound != null)
            sneakyOffSound.Play();

        yield return new WaitForSeconds(0.6f);

        // ② 고양이가 몸을 돌려 그쪽을 바라보며 울음
        if (catLooksAtSneakyLamp)
        {
            cat.ScriptedFace(lampPoint.position);
            cat.ScriptedLookAt(lampPoint);
            yield return new WaitForSeconds(0.5f);
            cat.ScriptedMeow();
        }

        // ③ 힌트 문구
        ShowObjective(afterOffHint);

        // 플레이어가 꺼진 조명을 발견할 때까지
        float waited = 0f;
        bool noticed = false;

        while (waited < noticeTimeout)
        {
            if (IsInView(lampPoint.position, lampRoot))
            {
                noticed = true;
                break;
            }

            waited += Time.deltaTime;
            yield return null;
        }

        Log(noticed ? "플레이어가 꺼진 조명을 발견" : "발견하지 않아서 시간 초과로 진행");

        yield return new WaitForSeconds(noticed ? 1.2f : 0f);
        ShowObjective(noticeObjective);
    }

    // ── 3. 다가오는 어둠 ──────────────────

    IEnumerator StepDarknessApproaches()
    {
        CurrentStep = 3;
        Log("3단계: 불이 하나씩 꺼짐");

        yield return new WaitForSeconds(approachDelay);

        // 고양이가 겁먹고 도망
        if (catFleeSpot != null)
        {
            cat.ScriptedLookRelease();
            cat.ScriptedMoveTo(catFleeSpot, true);
        }

        ShowObjective(darknessObjective);

        // 먼 곳부터 하나씩 "툭" 꺼짐
        foreach (int index in lightsOutOrder)
        {
            if (index == lastLamp)
                continue;

            if (atmosphere.IsLampOn(index))
            {
                atmosphere.SetLamp(index, false, true, true);
                yield return new WaitForSeconds(lightsOutInterval);
            }
        }

        // 고양이는 어둠 쪽을 바라봄
        if (stareTarget != null)
            cat.ScriptedLookAt(stareTarget);

        // 천장 조명만 남아 불안하게 깜빡임
        for (int i = 0; i < 3; i++)
        {
            atmosphere.FlickerLamp(lastLamp, Random.Range(2, 4), 0.5f);
            yield return new WaitForSeconds(Random.Range(1.2f, 2.2f));
        }
    }

    // ── 도우미 ──────────────────

    // 카메라 화면 안에 보이고, 벽이나 가구에 가려지지 않았는지
    // ignoreRoot: 대상 자기 자신(고양이 몸, 램프 모델)에 선이 닿는 건 가림으로 치지 않음
    bool IsInView(Vector3 worldPoint, Transform ignoreRoot = null)
    {
        Vector3 viewport = playerCamera.WorldToViewportPoint(worldPoint);

        bool onScreen =
            viewport.z > 0f &&
            viewport.x > 0.05f && viewport.x < 0.95f &&
            viewport.y > 0.05f && viewport.y < 0.95f;

        if (!onScreen)
            return false;

        // 카메라 → 대상 사이에 무언가 있으면 가려진 것
        // (대상 바로 앞 0.3m는 제외: 조명 자기 모델이나 책상에 걸리지 않게)
        Vector3 from = playerCamera.transform.position;
        Vector3 toTarget = worldPoint - from;
        float distance = toTarget.magnitude;

        if (distance <= 0.35f)
            return true;

        Vector3 end = from + toTarget.normalized * (distance - 0.3f);

        RaycastHit[] hits = Physics.RaycastAll(
            from,
            toTarget.normalized,
            distance - 0.3f,
            occlusionMask,
            QueryTriggerInteraction.Ignore
        );

        foreach (RaycastHit hit in hits)
        {
            // 대상 자신 또는 플레이어 자신은 무시
            if (ignoreRoot != null && hit.transform.IsChildOf(ignoreRoot))
                continue;

            if (player != null && hit.transform.IsChildOf(player))
                continue;

            if (logVisibility)
                Debug.Log("[NightSequence] 가려짐: " + hit.collider.name);

            return false;
        }

        return true;
    }

    float DistanceToCat()
    {
        Vector3 a = player.position;
        Vector3 b = cat.transform.position;
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void ShowObjective(string text)
    {
        if (questManager != null)
            questManager.ShowObjective(text);
    }

    void Log(string message)
    {
        if (logSteps)
            Debug.Log("[NightSequence] " + message);
    }

    // 테스트용: Play 중 ⋮ 메뉴에서 바로 밤 + 이벤트 시작
    [ContextMenu("Test Start Night Sequence")]
    void TestStart()
    {
        if (!Application.isPlaying)
            return;

        startDelay = Mathf.Min(startDelay, 4f);
        dayNightManager.SetNight();
    }
}