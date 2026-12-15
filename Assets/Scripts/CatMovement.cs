using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class CatMovement : MonoBehaviour
{
    [Header("Test Mode")]
    public bool testMode = false;
    public Transform testTarget;

    [Header("References")]
    public Transform player;
    public Transform escapeTarget;
    public CatHideAndSeek hideAndSeek;

    [Header("Movement Settings")]
    public float normalSpeed = 1.5f;
    public float runSpeed = 4f;
    public float rotationSpeed = 360f;

    [Header("Arrival Settings")]
    public float arrivalDistance = 0.35f;

    [Header("Hide Approach (HideSpotPoints가 있는 장소에서만 사용)")]
    [Tooltip("ApproachPoint에 이 거리 안으로 들어오면 도착으로 판단")]
    public float approachArrivalDistance = 0.2f;
    [Tooltip("EntryPoint에 이 거리 안으로 들어오면 멈추지 않고 HideSpot으로 계속 이동")]
    public float entryPassDistance = 0.2f;
    [Tooltip("Approach/Entry 지점을 NavMesh 위로 보정할 때 찾는 반경")]
    public float pointSampleRadius = 0.5f;

    [Header("Walk / Run Blend (B-2)")]
    [Tooltip("도망이 끝난 뒤 다음 숨는 장소까지 달려서 출발할지")]
    public bool dashAfterEscape = true;
    [Tooltip("목적지(ApproachPoint 또는 HideSpot)까지 이 거리 안으로 오면 걷기 속도로 감속")]
    public float dashSlowDownDistance = 1.5f;
    [Tooltip("Animator의 Float 파라미터 이름 (Walk/Run 재생 속도 배율). 없으면 사용 안 함")]
    public string moveAnimSpeedParameterName = "MoveAnimSpeed";
    [Tooltip("Walk 애니메이션이 1배속일 때 자연스러운 이동 속도 (m/s)")]
    public float walkAnimReferenceSpeed = 1.5f;
    [Tooltip("Run 애니메이션이 1배속일 때 자연스러운 이동 속도 (m/s)")]
    public float runAnimReferenceSpeed = 4f;
    [Tooltip("다리 재생 속도 배율의 최소/최대")]
    public float minMoveAnimSpeed = 0.6f;
    public float maxMoveAnimSpeed = 1.4f;

    [Header("Cutscene")]
    [Tooltip("연출에서 앉아 있을 때 쓸 State (나가는 화살표가 없는 앉기 상태)")]
    public string scriptedSitStateName = "OpeningSitting";

    [Header("Crouch Walk")]
    [Tooltip("Animator의 Bool 파라미터 이름. 없으면 걷기를 느리게 재생하는 방식으로 대신함")]
    public string crouchParameterName = "Crouch";

    [Header("Animator State Names")]
    [Tooltip("숨어 있는 동안의 State 이름 (엎드리기 동작이 끝난 자세로 유지)")]
    public string lyingDownStateName = "Lying Down";
    [Tooltip("숨은 상태로 인정할 추가 State 이름")]
    public string lyingIdleStateName = "Lying Idle";
    public string runStateName = "Run";

    [Header("Found Reaction (C단계)")]
    [Tooltip("비워 두면 자동으로 같은 오브젝트의 CatHeadLook 사용")]
    public CatHeadLook catHeadLook;
    [Tooltip("발견됐을 때 고양이가 쳐다볼 대상. 비워 두면 Main Camera")]
    public Transform foundLookTarget;
    [Tooltip("놀라서 쳐다보는 시간 (초)")]
    public float surpriseDuration = 0.4f;
    [Tooltip("발견됐을 때 야옹할 확률 (0~1)")]
    [Range(0f, 1f)] public float meowOnFoundChance = 0.4f;
    [Tooltip("일어나는 시간 (초). StandUp 클립 길이 ÷ |StandUp Speed|에 맞추기")]
    public float standUpDuration = 0.45f;
    [Tooltip("일어나면서 도망 방향으로 몸을 돌리는 속도 (도/초)")]
    public float standUpTurnSpeed = 240f;
    [Tooltip("EscapePoint를 지날 때 이 거리 안으로 오면 다음 지점으로")]
    public float escapePassDistance = 0.3f;

    [Header("After Escape (도망 후 잠깐 쉬기)")]
    public float escapeRestMin = 0.6f;
    public float escapeRestMax = 1.2f;
    [Tooltip("쉬는 동안 플레이어 쪽을 흘끔 쳐다볼지")]
    public bool lookAtPlayerWhileResting = true;

    [Header("Personality (D단계) - 확률은 0~1")]
    [Tooltip("숨바꼭질을 시작할 때 플레이어를 잠깐 바라볼 확률 (도망 직후 제외)")]
    [Range(0f, 1f)] public float startLookChance = 0.3f;
    public float startLookDuration = 0.8f;
    [Tooltip("입구 앞에서 멈췄을 때 고개를 좌우로 둘러볼 확률")]
    [Range(0f, 1f)] public float lookAroundChance = 0.4f;
    public float lookAroundAngle = 35f;
    [Tooltip("한쪽을 바라보는 시간 (좌 → 우 → 정면, 각각)")]
    public float lookAroundTime = 0.5f;
    [Tooltip("들어가기 전에 망설여서 더 오래 멈출 확률")]
    [Range(0f, 1f)] public float hesitateChance = 0.25f;
    public float hesitateExtraMin = 0.4f;
    public float hesitateExtraMax = 0.8f;
    [Tooltip("입구 앞에서 멈췄을 때 야옹할 확률")]
    [Range(0f, 1f)] public float pauseMeowChance = 0.1f;
    [Tooltip("숨은 뒤 플레이어가 가까이 오면 고개를 돌려 쳐다볼 확률 (숨을 때마다 한 번 결정)")]
    [Range(0f, 1f)] public float hiddenNoticeChance = 0.5f;
    public float hiddenNoticeDistance = 2.5f;
    [Tooltip("숨어 있는 동안 가끔 야옹(플레이어에게 힌트)할 확률. 아래 간격마다 한 번 굴림")]
    [Range(0f, 1f)] public float hiddenMeowChance = 0.3f;
    public float hiddenMeowIntervalMin = 8f;
    public float hiddenMeowIntervalMax = 15f;
    [Tooltip("도망 후 쉬면서 야옹할 확률")]
    [Range(0f, 1f)] public float restMeowChance = 0.2f;
    [Tooltip("고개를 정면으로 천천히 되돌리는 시간 (툭 돌아가는 것 방지)")]
    public float headReturnTime = 0.7f;

    [Header("Escape Safety")]
    [Tooltip("Escape 후 이 시간 안에 Run State로 들어가지 않으면 강제로 달리기 시작")]
    public float escapeAnimationTimeout = 2f;

    [Header("Legacy Setting - Not Used")]
    public float detectDistance = 1.5f;

    // 숨으러 가는 단계
    enum HidePhase
    {
        None,       // 예전 방식: HideSpot으로 바로 이동 (HandleLookDirection)
        Approach,   // 가구 앞 ApproachPoint로 걸어가는 중
        Pause,      // ApproachPoint에서 잠깐 멈춤
        Entry,      // EntryPoint를 지나가는 중 (살금살금)
        Final       // HideSpot으로 들어가는 마지막 구간
    }

    private NavMeshAgent agent;
    private Animator animator;

    private Transform currentHideTarget;
    private HideSpotPoints currentPoints;
    private HidePhase hidePhase = HidePhase.None;

    private Vector3 approachPosition;
    private Vector3 entryPosition;
    private bool hasEntryPosition;
    private float pauseEndTime;

    private bool originalAutoBraking = true;
    private bool hasCrouchParameter;
    private bool hasMoveAnimSpeedParameter;
    private bool isDashing;

    private bool isHiding;
    private bool escapeTriggered;
    private bool isRunning;
    private bool escapeFinished;
    private bool testDestinationSet;

    private float escapeTriggeredTime;

    // 밤 연출용 스크립트 이동
    private bool scriptedActive;
    private Transform scriptedTarget;
    private bool scriptedArrived;
    private bool hasFacePoint;
    private Vector3 scriptedFacePoint;

    // 발견 반응 / 도망 경로
    private bool reactionDone;
    private Coroutine reactionCoroutine;
    private Transform originalHeadLookTarget;
    private readonly System.Collections.Generic.List<Vector3> escapeRoute =
        new System.Collections.Generic.List<Vector3>();
    private int escapeRouteIndex;
    private float restEndTime;
    private bool restDone;

    // 개성 행동 / 고개 제어
    private Transform lookHelper;
    private float lookHelperAngle;
    private bool headReturning;
    private float headReturnUntil;
    private bool startLookActive;
    private float startLookEndTime;
    private bool lookAroundActive;
    private float pauseStartTime;
    private bool hiddenNoticeEnabled;
    private bool hiddenNoticing;
    private float nextHiddenMeowTime;

    // 고양이가 실제로 숨어 있는지 확인
    // 엎드리는 동작(Lying Down) 또는 엎드린 자세(Lying Idle)일 때 숨은 것으로 인정
    public bool IsHiddenAtSpot
    {
        get
        {
            if (!isHiding || animator == null)
                return false;

            AnimatorStateInfo state =
                animator.GetCurrentAnimatorStateInfo(0);

            return state.IsName(lyingDownStateName) ||
                   state.IsName(lyingIdleStateName);
        }
    }

    // 다른 스크립트가 이동 명령을 내려도 되는 상태인지
    public bool IsReadyToMove =>
        isActiveAndEnabled &&
        agent != null &&
        agent.enabled &&
        agent.isOnNavMesh;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        if (agent != null)
        {
            agent.speed = normalSpeed;
            agent.updateRotation = true;
            originalAutoBraking = agent.autoBraking;
        }

        if (animator == null)
        {
            Debug.LogError(
                "CatMovement: Cat 오브젝트에 Animator가 없어! " +
                "(CatMovement와 같은 오브젝트에 있어야 해)"
            );
        }

        if (escapeTarget == null)
        {
            Debug.LogError(
                "CatMovement: Escape Target이 비어 있어! " +
                "Cat > CatMovement > Escape Target에 EscapeTarget을 연결해 줘."
            );
        }

        if (catHeadLook == null)
            catHeadLook = GetComponent<CatHeadLook>();

        if (catHeadLook != null)
            originalHeadLookTarget = catHeadLook.player;

        // 고개를 특정 각도로 돌릴 때 쓰는 보이지 않는 표적
        lookHelper = new GameObject("CatLookHelper").transform;
        lookHelper.hideFlags = HideFlags.HideInHierarchy;

        hasCrouchParameter = HasAnimatorParameter(
            crouchParameterName,
            AnimatorControllerParameterType.Bool
        );

        hasMoveAnimSpeedParameter = HasAnimatorParameter(
            moveAnimSpeedParameterName,
            AnimatorControllerParameterType.Float
        );

        if (!hasCrouchParameter)
        {
            Debug.LogWarning(
                "CatMovement: Animator에 Bool 파라미터 '" + crouchParameterName +
                "'가 없어서 살금살금 걷기는 Walk를 느리게 재생하는 방식으로 대신해."
            );
        }
    }

    void Update()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        UpdateHead();

        // 밤 연출 중에는 숨바꼭질 로직 대신 연출 명령을 따름
        if (scriptedActive)
        {
            UpdateScripted();
            return;
        }

        // 도망가는 중
        if (isRunning)
        {
            UpdateRunning();
            return;
        }

        // 도망 완료 → 잠깐 쉬었다가 다음 숨바꼭질
        if (escapeFinished)
        {
            SetAnimationSpeed(0f);
            UpdateRest();
            return;
        }

        // 발견 반응 중이거나 Run 애니메이션 대기
        if (escapeTriggered)
        {
            if (reactionDone)
                WaitForRunAnimation();

            return;
        }

        // 이미 숨은 상태
        if (isHiding)
        {
            // 발견 전까지 도망가지 않음
            SetAnimationSpeed(0f);
            UpdateHiddenPersonality();
            return;
        }

        // 숨바꼭질 시작 전에 플레이어를 잠깐 바라봄
        if (startLookActive)
        {
            SetAnimationSpeed(0f);

            if (Time.time < startLookEndTime)
                return;

            startLookActive = false;
            agent.isStopped = false;
            HeadRelease();
        }

        // 단독 이동 테스트
        if (testMode && currentHideTarget == null)
        {
            MoveToTestTarget();
        }

        switch (hidePhase)
        {
            case HidePhase.Approach:
                UpdateDashSlowdown();
                UpdateApproach();
                break;

            case HidePhase.Pause:
                UpdatePause();
                return; // 멈춰 있는 동안은 Speed = 0 유지

            case HidePhase.Entry:
                UpdateEntry();
                break;

            default:
                // None / Final: 예전과 같은 도착 처리
                if (hidePhase == HidePhase.None)
                    UpdateDashSlowdown();

                HandleLookDirection();
                break;
        }

        // 이동 애니메이션
        UpdateAnimation();
    }

    // 새로운 숨는 장소 지정
    public void SetHideTarget(Transform target)
    {
        if (target == null)
        {
            Debug.LogWarning(
                "CatMovement: HideTarget이 비어 있어!"
            );
            return;
        }

        if (agent == null || !agent.isOnNavMesh)
        {
            Debug.LogWarning(
                "CatMovement: 고양이가 NavMesh 위에 없어!"
            );
            return;
        }

        // 밤 연출 중에는 숨바꼭질 명령 무시
        if (scriptedActive)
        {
            Debug.Log("CatMovement: 밤 연출 중이라 숨바꼭질 명령을 무시해.");
            return;
        }

        // 방금 도망을 끝낸 상태라면 달려서 출발
        bool comingFromEscape = escapeFinished;

        StopReaction();

        currentHideTarget = target;
        currentPoints = target.GetComponent<HideSpotPoints>();

        isHiding = false;
        escapeTriggered = false;
        isRunning = false;
        escapeFinished = false;
        testDestinationSet = false;

        RestoreMovementSettings();
        SetCrouch(false);

        isDashing = dashAfterEscape && comingFromEscape && !testMode;

        agent.isStopped = false;
        agent.speed = isDashing ? runSpeed : normalSpeed;
        agent.updateRotation = true;

        agent.ResetPath();

        if (animator != null)
        {
            animator.ResetTrigger("LieDown");
            animator.ResetTrigger("Escape");
        }

        // HideSpotPoints가 있으면: 먼저 ApproachPoint로
        Vector3 destination = currentHideTarget.position;
        hidePhase = HidePhase.None;

        if (currentPoints != null &&
            TryGetNavMeshPoint(currentPoints.approachPoint, out approachPosition))
        {
            hasEntryPosition =
                TryGetNavMeshPoint(currentPoints.entryPoint, out entryPosition);

            destination = approachPosition;
            hidePhase = HidePhase.Approach;
        }
        else if (currentPoints != null)
        {
            Debug.LogWarning(
                "CatMovement: " + currentHideTarget.name +
                "의 ApproachPoint가 비어 있거나 NavMesh 위에 없어서 예전 방식으로 숨어."
            );
        }

        bool success = agent.SetDestination(destination);

        // 개성: 출발 전에 플레이어를 잠깐 바라보기 (도망 직후는 이미 쉬면서 봤으므로 제외)
        startLookActive = false;

        if (success && !comingFromEscape && !testMode &&
            player != null && Random.value < startLookChance)
        {
            startLookActive = true;
            startLookEndTime = Time.time + startLookDuration;
            agent.isStopped = true;
            HeadLookAt(player);
        }

        // ApproachPoint로 갈 수 없으면 예전 방식으로 되돌림
        if (!success && hidePhase == HidePhase.Approach)
        {
            Debug.LogWarning(
                "CatMovement: ApproachPoint로 갈 수 없어서 HideSpot으로 바로 이동해."
            );

            hidePhase = HidePhase.None;
            success = agent.SetDestination(currentHideTarget.position);
        }

        Debug.Log(
            "고양이 목적지 설정: " +
            currentHideTarget.name +
            " / 단계: " + hidePhase +
            " / SetDestination: " + success +
            " / IsOnNavMesh: " + agent.isOnNavMesh +
            " / Speed: " + agent.speed
        );

        if (!success)
        {
            Debug.LogWarning(
                "CatMovement: 숨는 장소로 이동할 수 없어!"
            );
        }
    }

    void MoveToTestTarget()
    {
        if (testDestinationSet || testTarget == null)
            return;

        currentHideTarget = testTarget;
        currentPoints = null;
        hidePhase = HidePhase.None;

        agent.isStopped = false;
        agent.speed = normalSpeed;
        agent.updateRotation = true;

        testDestinationSet = agent.SetDestination(
            testTarget.position
        );
    }

    // ── 숨으러 가는 단계들 ──────────────────────────

    // 1. ApproachPoint 도착 확인
    void UpdateApproach()
    {
        if (agent.pathPending)
            return;

        float arriveDistance =
            Mathf.Max(agent.stoppingDistance, approachArrivalDistance);

        if (agent.remainingDistance > arriveDistance)
            return;

        // 가구 앞에서 멈춤
        isDashing = false;
        agent.speed = normalSpeed;
        agent.isStopped = true;
        agent.ResetPath();
        agent.updateRotation = false;

        float min = currentPoints != null ? currentPoints.pauseMin : 0.3f;
        float max = currentPoints != null ? currentPoints.pauseMax : 0.8f;
        pauseStartTime = Time.time;
        pauseEndTime = pauseStartTime + Random.Range(min, max);

        // 개성: 망설이기
        if (Random.value < hesitateChance)
            pauseEndTime += Random.Range(hesitateExtraMin, hesitateExtraMax);

        // 개성: 두리번거리기 (좌 → 우 → 정면)
        lookAroundActive = catHeadLook != null && Random.value < lookAroundChance;

        if (lookAroundActive)
            pauseEndTime = Mathf.Max(pauseEndTime, pauseStartTime + lookAroundTime * 3f);

        // 개성: 가끔 야옹
        if (catHeadLook != null && Random.value < pauseMeowChance)
            catHeadLook.PlayMeow();

        hidePhase = HidePhase.Pause;

        Debug.Log("고양이: 숨을 곳 앞에서 잠깐 멈춤");
    }

    // 2. 잠깐 멈추고 입구 쪽으로 몸 돌리기
    void UpdatePause()
    {
        SetAnimationSpeed(0f);

        if (lookAroundActive)
        {
            float t = Time.time - pauseStartTime;

            if (t < lookAroundTime)
                HeadLookAngle(-lookAroundAngle);
            else if (t < lookAroundTime * 2f)
                HeadLookAngle(lookAroundAngle);
            else
            {
                lookAroundActive = false;
                HeadRelease();
            }
        }

        bool turnFinished = true;

        if (currentPoints != null && currentPoints.faceEntryDuringPause)
        {
            Vector3 lookTarget = hasEntryPosition
                ? entryPosition
                : currentHideTarget.position;

            Vector3 direction = lookTarget - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);

                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    targetRotation,
                    currentPoints.pauseTurnSpeed * Time.deltaTime
                );

                turnFinished =
                    Quaternion.Angle(transform.rotation, targetRotation) < 3f;
            }
        }

        if (Time.time < pauseEndTime || !turnFinished)
            return;

        if (lookAroundActive)
        {
            lookAroundActive = false;
            HeadRelease();
        }

        BeginEntry();
    }

    // 3. 살금살금 진입 시작
    void BeginEntry()
    {
        agent.isStopped = false;
        agent.updateRotation = true;
        agent.speed = currentPoints != null ? currentPoints.entrySpeed : normalSpeed;

        if (animator != null && currentPoints != null)
            animator.speed = currentPoints.entryAnimationSpeed;

        // Crouch Walk 사용: Idle → Crouch Walk 전환
        if (currentPoints != null && currentPoints.useCrouchWalk)
            SetCrouch(true);

        if (hasEntryPosition)
        {
            // 입구를 지나갈 때 멈칫하지 않도록 감속을 끈다
            agent.autoBraking = false;
            agent.SetDestination(entryPosition);
            hidePhase = HidePhase.Entry;

            Debug.Log("고양이: 입구로 살금살금 들어감");
        }
        else
        {
            agent.SetDestination(currentHideTarget.position);
            hidePhase = HidePhase.Final;

            Debug.Log("고양이: 숨는 자리로 살금살금 들어감");
        }
    }

    // 4. EntryPoint를 지나면 HideSpot으로 계속 이동
    void UpdateEntry()
    {
        if (agent.pathPending)
            return;

        Vector3 catFlat = transform.position;
        Vector3 entryFlat = entryPosition;
        catFlat.y = 0f;
        entryFlat.y = 0f;

        bool passed =
            Vector3.Distance(catFlat, entryFlat) <= entryPassDistance ||
            agent.remainingDistance <= entryPassDistance;

        if (!passed)
            return;

        agent.autoBraking = originalAutoBraking;
        agent.SetDestination(currentHideTarget.position);
        hidePhase = HidePhase.Final;
    }

    // ─────────────────────────────────────────────

    // 목적지 도착 확인 및 방향 회전
    void HandleLookDirection()
    {
        if (currentHideTarget == null)
            return;

        // 현재 위치와 목적지의 수평 거리
        Vector3 catPosition = transform.position;
        Vector3 targetPosition = currentHideTarget.position;

        catPosition.y = 0f;
        targetPosition.y = 0f;

        float actualDistance = Vector3.Distance(
            catPosition,
            targetPosition
        );

        // 실제로 목적지 근처에 도착하지 않았다면
        // 이동을 계속하도록 둠
        if (actualDistance > arrivalDistance)
            return;

        // 경로를 계산 중이라면 대기
        if (agent.pathPending)
            return;

        // 아직 이동 중이라면 대기
        if (agent.velocity.sqrMagnitude > 0.01f)
            return;

        // 목적지에 도착했으므로 이동 중단
        agent.isStopped = true;
        agent.ResetPath();
        agent.updateRotation = false;

        // 진입용으로 느리게 했던 애니메이션 속도 복구
        // (앉기/엎드리기는 보통 속도로 재생되어야 함)
        RestoreMovementSettings();

        // HideSpot의 방향으로 회전
        Quaternion targetRotation =
            currentHideTarget.rotation;

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );

        float angle = Quaternion.Angle(
            transform.rotation,
            targetRotation
        );

        SetAnimationSpeed(0f);

        if (angle > 2f)
            return;

        transform.rotation = targetRotation;

        isHiding = true;
        hidePhase = HidePhase.None;

        hiddenNoticeEnabled = Random.value < hiddenNoticeChance;
        hiddenNoticing = false;
        nextHiddenMeowTime = Time.time +
            Random.Range(hiddenMeowIntervalMin, Mathf.Max(hiddenMeowIntervalMin, hiddenMeowIntervalMax));

        if (animator != null)
        {
            animator.ResetTrigger("Escape");
            animator.SetTrigger("LieDown");
        }

        // 웅크린 자세에서 바로 앉기로 (Any State → Sitting이 먼저 실행됨)
        SetCrouch(false);

        Debug.Log(
            "고양이가 숨는 장소에 도착: " +
            currentHideTarget.name
        );
    }

    // 플레이어가 고양이를 발견했을 때
    public bool FoundByPlayer()
    {
        if (!IsHiddenAtSpot ||
            escapeTriggered ||
            isRunning ||
            escapeTarget == null ||
            agent == null ||
            !agent.isOnNavMesh)
        {
            return false;
        }

        // EscapeTarget까지 이동할 수 있는지 검사
        NavMeshPath path = new NavMeshPath();

        bool pathFound = agent.CalculatePath(
            escapeTarget.position,
            path
        );

        if (!pathFound ||
            path.status != NavMeshPathStatus.PathComplete)
        {
            Debug.LogWarning(
                "CatMovement: EscapeTarget까지 경로가 없어!"
            );
            return false;
        }

        BuildEscapeRoute();

        isHiding = false;
        escapeTriggered = true;
        reactionDone = false;
        escapeTriggeredTime = Time.time;

        RestoreMovementSettings();
        SetCrouch(false);

        if (animator != null)
        {
            // 놀람 → 일어나기 → 달리기 순서로 진행
            SetAnimationSpeed(0f);
            reactionCoroutine = StartCoroutine(FoundReaction());
        }
        else
        {
            reactionDone = true;
            StartRunning();
        }

        Debug.Log(
            "고양이가 발견되어 도망갈 준비를 해!"
        );

        return true;
    }

    // 발견 반응: 놀람 → 일어나기(+몸 돌리기) → 달리기 신호
    IEnumerator FoundReaction()
    {
        // 1. 놀람: 카메라 쪽으로 고개 돌리기 + 가끔 야옹
        if (catHeadLook != null)
        {
            Transform lookTarget = foundLookTarget;

            if (lookTarget == null && Camera.main != null)
                lookTarget = Camera.main.transform;

            if (lookTarget != null)
                HeadLookAt(lookTarget);

            if (Random.value < meowOnFoundChance)
                catHeadLook.PlayMeow();
        }

        yield return new WaitForSeconds(Mathf.Max(0f, surpriseDuration));

        // 2. 일어나기 (Animator: Lying Down → StandUp)
        animator.ResetTrigger("LieDown");
        animator.SetTrigger("Escape");

        // 일어나는 동안 도망갈 방향으로 몸 돌리기
        Vector3 runDirection = GetFirstEscapeDirection();
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, standUpDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            if (runDirection.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    Quaternion.LookRotation(runDirection),
                    standUpTurnSpeed * Time.deltaTime
                );
            }

            yield return null;
        }

        // 3. 고개를 천천히 정면으로 + 달리기 신호 (StandUp → Run: Speed > 2.5)
        HeadRelease();

        SetAnimationSpeed(runSpeed);
        escapeTriggeredTime = Time.time;
        reactionDone = true;
        reactionCoroutine = null;
    }

    void StopReaction()
    {
        if (reactionCoroutine != null)
        {
            StopCoroutine(reactionCoroutine);
            reactionCoroutine = null;
            HeadRelease();
        }
    }

    // ── 밤 연출용 명령 (NightSequence가 사용) ──────────────────

    public bool IsScripted => scriptedActive;
    public bool IsScriptedArrived => scriptedArrived;

    // 숨바꼭질 로직을 멈추고 연출 모드로
    public void BeginScripted()
    {
        StopReaction();

        isHiding = false;
        escapeTriggered = false;
        isRunning = false;
        escapeFinished = false;
        isDashing = false;
        hidePhase = HidePhase.None;
        startLookActive = false;
        currentHideTarget = null;

        RestoreMovementSettings();
        SetCrouch(false);

        if (animator != null)
        {
            animator.ResetTrigger("LieDown");
            animator.ResetTrigger("Escape");
        }

        scriptedActive = true;
        scriptedTarget = null;
        scriptedArrived = true;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
    }

    public void EndScripted()
    {
        scriptedActive = false;
        scriptedTarget = null;
        HeadRelease();
    }

    // 지정한 위치로 걸어가기 / 달려가기. 도착하면 그 Transform의 방향을 바라봄
    public void ScriptedMoveTo(Transform target, bool run)
    {
        if (!scriptedActive)
            BeginScripted();

        if (target == null || agent == null || !agent.isOnNavMesh)
            return;

        scriptedTarget = target;
        scriptedArrived = false;
        hasFacePoint = false;

        agent.isStopped = false;
        agent.updateRotation = true;
        agent.speed = run ? runSpeed : normalSpeed;
        agent.ResetPath();

        if (!agent.SetDestination(target.position))
        {
            Debug.LogWarning("CatMovement: " + target.name + "로 갈 수 없어!");
            scriptedArrived = true;
        }
    }

    public void ScriptedLookAt(Transform target)
    {
        HeadLookAt(target);
    }

    // 그 자리로 순간이동 (화면이 깜깜할 때 사용)
    public void ScriptedWarpTo(Transform spot)
    {
        if (!scriptedActive)
            BeginScripted();

        if (spot == null || agent == null || !agent.isOnNavMesh)
            return;

        agent.Warp(spot.position);
        agent.isStopped = true;
        agent.ResetPath();
        agent.updateRotation = false;

        transform.rotation = Quaternion.Euler(0f, spot.eulerAngles.y, 0f);

        scriptedTarget = null;
        scriptedArrived = true;
        hasFacePoint = false;
    }

    // 앉기 / 일어서기
    public void ScriptedSit(bool sit)
    {
        if (animator == null)
            return;

        animator.ResetTrigger("LieDown");
        animator.ResetTrigger("Escape");
        SetAnimationSpeed(0f);
        animator.CrossFade(sit ? scriptedSitStateName : "Idle", 0.3f, 0);
    }

    // 제자리에서 몸을 돌려 그 지점을 바라봄 (도착한 뒤에만)
    public void ScriptedFace(Vector3 worldPoint)
    {
        scriptedFacePoint = worldPoint;
        hasFacePoint = true;
    }

    public void ScriptedLookRelease()
    {
        HeadRelease();
    }

    public void ScriptedMeow()
    {
        if (catHeadLook != null)
            catHeadLook.PlayMeow();
    }

    void UpdateScripted()
    {
        if (scriptedArrived || scriptedTarget == null)
        {
            SetAnimationSpeed(0f);

            // 지정한 지점 쪽으로 천천히 몸 돌리기
            if (hasFacePoint)
            {
                Vector3 direction = scriptedFacePoint - transform.position;
                direction.y = 0f;

                if (direction.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation,
                        Quaternion.LookRotation(direction),
                        rotationSpeed * 0.35f * Time.deltaTime
                    );
                }
            }

            return;
        }

        if (!agent.pathPending &&
            agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, arrivalDistance))
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.updateRotation = false;
            agent.speed = normalSpeed;

            // 도착 지점의 방향으로 천천히 돌기
            Quaternion targetRotation = Quaternion.Euler(0f, scriptedTarget.eulerAngles.y, 0f);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotationSpeed * 0.5f * Time.deltaTime
            );

            SetAnimationSpeed(0f);

            if (Quaternion.Angle(transform.rotation, targetRotation) < 3f)
                scriptedArrived = true;

            return;
        }

        UpdateAnimation();
    }

    // ── 고개 제어 (CatHeadLook은 수정하지 않고 바라볼 대상만 바꿈) ──

    void HeadLookAt(Transform target)
    {
        if (catHeadLook == null || target == null)
            return;

        headReturning = false;
        catHeadLook.player = target;
        catHeadLook.SetLooking(true);
    }

    // 몸 기준 각도로 고개 돌리기 (0 = 정면, 음수 = 왼쪽)
    void HeadLookAngle(float angle)
    {
        if (catHeadLook == null)
            return;

        headReturning = false;
        lookHelperAngle = angle;
        UpdateLookHelper();
        catHeadLook.player = lookHelper;
        catHeadLook.SetLooking(true);
    }

    // 고개를 정면으로 천천히 돌린 뒤 끔 (툭 돌아가는 것 방지)
    void HeadRelease()
    {
        if (catHeadLook == null)
            return;

        HeadLookAngle(0f);
        headReturning = true;
        headReturnUntil = Time.time + headReturnTime;
    }

    void HeadOff()
    {
        if (catHeadLook == null)
            return;

        headReturning = false;
        catHeadLook.player = originalHeadLookTarget;
        catHeadLook.SetLooking(false);
    }

    void UpdateHead()
    {
        UpdateLookHelper();

        if (headReturning && Time.time >= headReturnUntil)
            HeadOff();
    }

    void UpdateLookHelper()
    {
        if (lookHelper == null)
            return;

        Quaternion yaw = Quaternion.Euler(0f, transform.eulerAngles.y + lookHelperAngle, 0f);
        lookHelper.position = transform.position + yaw * Vector3.forward * 1.5f + Vector3.up * 0.15f;
    }

    // 숨어 있는 동안: 플레이어가 오면 쳐다보기, 가끔 야옹
    void UpdateHiddenPersonality()
    {
        if (!IsHiddenAtSpot)
            return;

        if (hiddenNoticeEnabled && !hiddenNoticing && player != null)
        {
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;

            if (toPlayer.sqrMagnitude <= hiddenNoticeDistance * hiddenNoticeDistance)
            {
                hiddenNoticing = true;
                HeadLookAt(player);
            }
        }

        if (catHeadLook != null && Time.time >= nextHiddenMeowTime)
        {
            if (Random.value < hiddenMeowChance)
                catHeadLook.PlayMeow();

            nextHiddenMeowTime = Time.time +
                Random.Range(hiddenMeowIntervalMin, Mathf.Max(hiddenMeowIntervalMin, hiddenMeowIntervalMax));
        }
    }

    void OnDestroy()
    {
        if (lookHelper != null)
            Destroy(lookHelper.gameObject);
    }

    // 도망 경로: (장소의 EscapePoint 또는 EntryPoint) → EscapeTarget
    void BuildEscapeRoute()
    {
        escapeRoute.Clear();
        escapeRouteIndex = 0;

        if (currentPoints != null)
        {
            Transform exitPoint = currentPoints.escapePoint != null
                ? currentPoints.escapePoint
                : currentPoints.entryPoint;

            if (TryGetNavMeshPoint(exitPoint, out Vector3 exitPosition))
                escapeRoute.Add(exitPosition);
        }

        escapeRoute.Add(escapeTarget.position);
    }

    Vector3 GetFirstEscapeDirection()
    {
        if (escapeRoute.Count == 0 || agent == null || !agent.isOnNavMesh)
            return Vector3.zero;

        NavMeshPath path = new NavMeshPath();
        Vector3 target = escapeRoute[0];

        if (agent.CalculatePath(target, path) && path.corners.Length >= 2)
            target = path.corners[1];

        Vector3 direction = target - transform.position;
        direction.y = 0f;
        return direction.normalized;
    }

    // 일어나기 애니메이션 이후 달리기 시작
    void WaitForRunAnimation()
    {
        if (animator == null)
        {
            StartRunning();
            return;
        }

        SetAnimationSpeed(runSpeed);

        AnimatorStateInfo state =
            animator.GetCurrentAnimatorStateInfo(0);

        if (state.IsName(runStateName))
        {
            StartRunning();
            return;
        }

        // 안전장치: Animator 설정 문제로 Run에 못 들어가도
        // 고양이가 숨은 자리에 영원히 멈춰 있지 않게 한다
        if (Time.time - escapeTriggeredTime > escapeAnimationTimeout)
        {
            Debug.LogWarning(
                "CatMovement: Escape 후 Run State로 들어가지 않아서 " +
                "강제로 도망을 시작해. Animator의 StandUp → Run 연결을 확인해 줘."
            );
            StartRunning();
        }
    }

    void StartRunning()
    {
        if (escapeTarget == null)
            return;

        escapeTriggered = false;
        isRunning = true;
        hidePhase = HidePhase.None;

        RestoreMovementSettings();
        SetCrouch(false);

        agent.updateRotation = true;
        agent.isStopped = false;
        agent.speed = runSpeed;

        agent.ResetPath();

        if (escapeRoute.Count == 0)
            escapeRoute.Add(escapeTarget.position);

        escapeRouteIndex = 0;

        // 중간 지점(가구 출구)이 있으면 멈칫하지 않도록 감속 끔
        agent.autoBraking = escapeRoute.Count > 1 ? false : originalAutoBraking;

        bool success = agent.SetDestination(
            escapeRoute[escapeRouteIndex]
        );

        isDashing = false;
        SetAnimationSpeed(runSpeed);

        Debug.Log(
            "고양이 도망 시작! / SetDestination: " +
            success
        );
    }

    // 도망 완료 후 다음 숨는 장소 선택
    void UpdateRunning()
    {
        // 도망 중에는 가속/감속과 관계없이 Run 유지
        SetAnimationSpeed(runSpeed);
        UpdateMoveAnimSpeed(agent.velocity.magnitude, true);

        if (agent.pathPending)
            return;

        // 가구 출구를 지나면 EscapeTarget으로 계속
        if (escapeRouteIndex < escapeRoute.Count - 1)
        {
            if (agent.remainingDistance <= escapePassDistance)
            {
                escapeRouteIndex++;

                if (escapeRouteIndex == escapeRoute.Count - 1)
                    agent.autoBraking = originalAutoBraking;

                agent.SetDestination(escapeRoute[escapeRouteIndex]);
            }

            return;
        }

        bool arrived =
            agent.remainingDistance <=
                Mathf.Max(agent.stoppingDistance, 0.25f) &&
            agent.velocity.sqrMagnitude < 0.01f;

        if (!arrived)
            return;

        agent.isStopped = true;
        agent.ResetPath();
        agent.speed = normalSpeed;
        agent.autoBraking = originalAutoBraking;

        isRunning = false;
        escapeFinished = true;

        // Speed = 0 → Animator의 Run → Idle 전환
        SetAnimationSpeed(0f);

        // 잠깐 쉬면서 플레이어 쪽을 흘끔
        restEndTime = Time.time + Random.Range(escapeRestMin, Mathf.Max(escapeRestMin, escapeRestMax));
        restDone = false;

        if (lookAtPlayerWhileResting && player != null)
            HeadLookAt(player);

        if (catHeadLook != null && Random.value < restMeowChance)
            catHeadLook.PlayMeow();

        Debug.Log("고양이 도망 완료! 잠깐 쉬는 중");
    }

    // 도망 후 쉬기가 끝나면 다음 숨바꼭질 시작
    void UpdateRest()
    {
        if (restDone || Time.time < restEndTime)
            return;

        restDone = true;
        HeadRelease();

        if (!testMode && hideAndSeek != null)
        {
            hideAndSeek.StartHideAndSeek();
        }
    }

    void UpdateAnimation()
    {
        if (animator == null)
            return;

        // Speed = 실제 이동 속도 (m/s)
        // Idle ↔ Walk: 0.1 / Walk ↔ Run: 2.0~2.5 기준으로 Animator가 전환
        float speed = agent.velocity.magnitude;

        SetAnimationSpeed(
            speed > 0.05f ? speed : 0f
        );

        bool inRunState =
            animator.GetCurrentAnimatorStateInfo(0).IsName(runStateName);

        UpdateMoveAnimSpeed(speed, inRunState);
    }

    // 다리 움직임을 실제 이동 속도에 맞춘다 (발 미끄러짐 감소)
    void UpdateMoveAnimSpeed(float speed, bool running)
    {
        if (animator == null || !hasMoveAnimSpeedParameter)
            return;

        float reference = running ? runAnimReferenceSpeed : walkAnimReferenceSpeed;
        float multiplier = reference > 0.01f ? speed / reference : 1f;

        multiplier = Mathf.Clamp(multiplier, minMoveAnimSpeed, maxMoveAnimSpeed);

        animator.SetFloat(moveAnimSpeedParameterName, multiplier);
    }

    // 달려서 출발한 뒤 목적지 근처에서 걷기로 감속
    void UpdateDashSlowdown()
    {
        if (!isDashing || agent.pathPending)
            return;

        if (agent.remainingDistance > dashSlowDownDistance)
            return;

        isDashing = false;
        agent.speed = normalSpeed;

        Debug.Log("고양이: 목적지 근처라 걷기로 속도를 줄임");
    }

    void SetAnimationSpeed(float speed)
    {
        if (animator != null)
            animator.SetFloat("Speed", speed);
    }

    void SetCrouch(bool crouch)
    {
        if (animator != null && hasCrouchParameter)
            animator.SetBool(crouchParameterName, crouch);
    }

    bool HasAnimatorParameter(string parameterName, AnimatorControllerParameterType type)
    {
        if (animator == null || string.IsNullOrEmpty(parameterName))
            return false;

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == parameterName && parameter.type == type)
                return true;
        }

        return false;
    }

    // 진입 중에 바꿨던 설정을 원래대로
    void RestoreMovementSettings()
    {
        if (animator != null)
            animator.speed = 1f;

        if (agent != null)
            agent.autoBraking = originalAutoBraking;
    }

    // Transform 위치를 NavMesh 위 가장 가까운 점으로 보정
    bool TryGetNavMeshPoint(Transform point, out Vector3 result)
    {
        result = Vector3.zero;

        if (point == null)
            return false;

        if (NavMesh.SamplePosition(
                point.position,
                out NavMeshHit hit,
                pointSampleRadius,
                NavMesh.AllAreas))
        {
            result = hit.position;
            return true;
        }

        Debug.LogWarning(
            "CatMovement: " + point.name + " 근처에 NavMesh가 없어!"
        );
        return false;
    }
}