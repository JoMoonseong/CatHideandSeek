using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class CatJumpDownSequence : MonoBehaviour
{
    [Header("References")]
    public Transform cat;
    public Transform jumpDownStart;   // 서랍장 위 가장자리 (도약 지점)
    public Transform jumpDownEnd;     // 서랍장 앞 바닥 (착지 지점)

    public Animator catAnimator;
    public NavMeshAgent catAgent;
    public CatMovement catMovement;
    public CatHideAndSeek catHideAndSeek;
    public CatHeadLook catHeadLook;

    [Header("Before Jump")]
    public float standUpDuration = 0.4f;     // 앉은 자세 → 일어서기
    public float turnDuration = 0.5f;        // 몸 돌리기 시간
    public float jumpPreparation = 0.25f;    // 가장자리에서 아래를 확인하는 시간

    [Header("Walk To Edge")]
    public bool walkToEdge = true;           // 가장자리까지 걸어갈지
    public float edgeWalkSpeed = 0.5f;       // 서랍장 위 걷는 속도 (m/s)
    [Tooltip("걷는 동안 Animator의 Speed 파라미터에 넣을 값. CatMovement와 같이 1을 사용")]
    public float walkAnimatorSpeedValue = 1f;
    public string walkStateName = "Walk";

    [Header("Jump Settings")]
    [Tooltip("도약 지점보다 얼마나 높이 떠오를지 (m)")]
    public float jumpHeight = 0.12f;
    [Tooltip("중력 가속도. 클수록 빠르고 묵직하게 떨어짐")]
    public float gravity = 9.81f;
    [Tooltip("Jump 애니메이션 시작 후 실제로 발이 떨어지기까지의 시간 (웅크리는 구간)")]
    public float takeoffDelay = 0.1f;
    [Tooltip("점프 중 Animator 재생 속도 (클립이 공중 시간보다 길면 올리기)")]
    public float jumpAnimSpeed = 1f;
    public string jumpStateName = "Jump";

    [Header("Body Tilt In Air")]
    [Tooltip("이동 방향을 따라 몸을 기울이는 정도 (0 = 기울이지 않음)")]
    [Range(0f, 1f)] public float bodyPitchAmount = 0.5f;
    [Tooltip("최대 기울기 각도")]
    public float maxBodyPitch = 25f;

    [Header("Landing")]
    public float landingBlend = 0.15f;       // 착지 시 Idle로 넘어가는 블렌드 시간
    public float landingDip = 0.03f;         // 착지 충격으로 몸이 살짝 내려가는 깊이 (m)
    public float landingRecover = 0.2f;      // 몸이 수평으로 돌아오는 시간
    public float landingPause = 0.3f;        // 착지 후 숨바꼭질 전 대기

    [Header("Jump Sound (선택)")]
    [Tooltip("고양이 효과음용 Audio Source (Cat 아래 CatSFX, 3D)")]
    public AudioSource sfxSource;
    [Tooltip("뛰어오를 때 소리")]
    public AudioClip jumpClip;
    [Tooltip("착지할 때 소리")]
    public AudioClip landClip;
    [Range(0f, 1f)] public float jumpVolume = 0.8f;
    [Range(0f, 1f)] public float landVolume = 1f;

    [Header("After Landing Line")]
    [Tooltip("착지 후 플레이어 대사 (비우면 대사 없이 바로 시작)")]
    public string playLine = "뭐야, 놀아 달라고?";
    [Tooltip("대사가 나온 뒤 고양이가 울기까지")]
    public float meowAfterLine = 1.6f;
    [Tooltip("고양이가 운 뒤 숨바꼭질 시작까지")]
    public float startAfterMeow = 1.2f;

    private bool isJumping;
    private bool hasLanded;
    private bool hideAndSeekStarted;

    public bool IsJumping => isJumping;
    public bool HasLanded => hasLanded;

    public IEnumerator PlayJumpDown()
    {
        if (isJumping || hasLanded)
            yield break;

        if (cat == null ||
            jumpDownStart == null ||
            jumpDownEnd == null ||
            catAnimator == null ||
            catAgent == null ||
            catMovement == null ||
            catHideAndSeek == null)
        {
            Debug.LogError(
                "CatJumpDownSequence: Inspector 연결 확인! " +
                "(cat / jumpDownStart / jumpDownEnd / catAnimator / " +
                "catAgent / catMovement / catHideAndSeek)"
            );
            yield break;
        }

        isJumping = true;

        // 기존 고양이 AI 정지
        catMovement.enabled = false;
        catAgent.enabled = false;

        // 머리 시선 추적 중지
        if (catHeadLook != null)
        {
            catHeadLook.SetLooking(false);
        }

        // 스크립트가 직접 위치를 움직이므로 애니메이션의 이동은 끈다
        catAnimator.applyRootMotion = false;
        catAnimator.SetFloat("Speed", 0f);

        // 1. 앉은 자세에서 일어나기
        catAnimator.CrossFade("Idle", 0.2f, 0);

        yield return new WaitForSeconds(Mathf.Max(0f, standUpDuration));

        // 2. 서랍장 가장자리로 걸어가기
        // 높이는 지금 서 있는 서랍장 윗면 높이를 그대로 유지한다
        Vector3 edgePosition = jumpDownStart.position;
        edgePosition.y = cat.position.y;

        Vector3 toEdge = edgePosition - cat.position;
        toEdge.y = 0f;

        if (walkToEdge && toEdge.magnitude > 0.05f)
        {
            yield return RotateToward(toEdge, turnDuration * 0.6f);
            yield return WalkTo(edgePosition);
        }

        // 3. 가장자리에서 착지 지점 쪽으로 몸 돌리기
        Vector3 takeoffPosition = cat.position;
        Vector3 landPosition = jumpDownEnd.position;

        Vector3 jumpDirection = landPosition - takeoffPosition;
        jumpDirection.y = 0f;

        if (jumpDirection.sqrMagnitude < 0.0001f)
        {
            jumpDirection = cat.forward;
            jumpDirection.y = 0f;
        }

        yield return RotateToward(jumpDirection, turnDuration);

        Quaternion facing = Quaternion.LookRotation(jumpDirection.normalized);

        // 4. 아래를 내려다보며 잠시 준비
        yield return new WaitForSeconds(Mathf.Max(0f, jumpPreparation));

        // 5. 점프 애니메이션 시작 → 웅크리는 구간 동안 제자리
        float originalAnimSpeed = catAnimator.speed;
        catAnimator.speed = Mathf.Max(0.01f, jumpAnimSpeed);
        catAnimator.CrossFade(jumpStateName, 0.05f, 0, 0f);

        Debug.Log("고양이 점프 시작!");

        yield return new WaitForSeconds(Mathf.Max(0f, takeoffDelay));

        PlaySfx(jumpClip, jumpVolume);

        // 6. 포물선 비행
        // 실제 물체처럼: 수평 속도는 일정, 수직은 중력으로 점점 빨라짐
        float g = Mathf.Max(0.1f, gravity);
        float h = Mathf.Max(0f, jumpHeight);
        float drop = takeoffPosition.y - landPosition.y; // 떨어지는 높이 (양수)

        float upVelocity = Mathf.Sqrt(2f * g * h);
        float flightTime =
            (upVelocity + Mathf.Sqrt(upVelocity * upVelocity + 2f * g * drop)) / g;
        flightTime = Mathf.Max(0.05f, flightTime);

        Vector3 flatStart = new Vector3(takeoffPosition.x, 0f, takeoffPosition.z);
        Vector3 flatEnd = new Vector3(landPosition.x, 0f, landPosition.z);
        float horizontalSpeed = Vector3.Distance(flatStart, flatEnd) / flightTime;

        float elapsed = 0f;

        while (elapsed < flightTime)
        {
            elapsed += Time.deltaTime;
            float time = Mathf.Min(elapsed, flightTime);
            float t = time / flightTime;

            Vector3 flat = Vector3.Lerp(flatStart, flatEnd, t);
            float y = takeoffPosition.y + upVelocity * time - 0.5f * g * time * time;

            cat.position = new Vector3(flat.x, y, flat.z);

            // 올라갈 때는 고개가 살짝 들리고, 떨어질 때는 앞으로 숙여짐
            float verticalVelocity = upVelocity - g * time;
            float pitch =
                Mathf.Atan2(-verticalVelocity, Mathf.Max(0.01f, horizontalSpeed))
                * Mathf.Rad2Deg * bodyPitchAmount;
            pitch = Mathf.Clamp(pitch, -maxBodyPitch, maxBodyPitch);

            cat.rotation = facing * Quaternion.Euler(pitch, 0f, 0f);

            yield return null;
        }

        // 7. 착지
        cat.position = landPosition;
        PlaySfx(landClip, landVolume);
        catAnimator.speed = originalAnimSpeed;
        catAnimator.CrossFade("Idle", landingBlend, 0);

        Debug.Log("고양이 착지!");

        // 착지 충격: 몸이 살짝 내려갔다 올라오며 수평으로 돌아옴
        Quaternion landedRotation = cat.rotation;
        float recover = Mathf.Max(0.01f, landingRecover);
        float recoverElapsed = 0f;

        while (recoverElapsed < recover)
        {
            recoverElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(recoverElapsed / recover);
            float smoothT = t * t * (3f - 2f * t);

            float dip = Mathf.Sin(t * Mathf.PI) * landingDip;
            cat.position = landPosition + Vector3.down * dip;
            cat.rotation = Quaternion.Slerp(landedRotation, facing, smoothT);

            yield return null;
        }

        cat.position = landPosition;
        cat.rotation = facing;

        yield return new WaitForSeconds(Mathf.Max(0f, landingPause));

        // "뭐야, 놀아 달라고?" → 고양이가 나를 보며 야옹 → 숨바꼭질 시작
        if (!string.IsNullOrEmpty(playLine))
        {
            if (catHeadLook != null)
                catHeadLook.SetLooking(true);

            DialogueUI.Say(playLine);
            yield return new WaitForSeconds(Mathf.Max(0f, meowAfterLine));

            if (catHeadLook != null)
                catHeadLook.PlayMeow();

            yield return new WaitForSeconds(Mathf.Max(0f, startAfterMeow));
        }

        hasLanded = true;
        isJumping = false;

        Debug.Log("고양이 바닥 착지 완료!");
    }

    // 지정한 방향으로 몸을 부드럽게 돌린다
    void PlaySfx(AudioClip clip, float volume)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip, volume);
    }

    IEnumerator RotateToward(Vector3 direction, float duration)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
            yield break;

        Quaternion startRotation = cat.rotation;
        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);

        float d = Mathf.Max(0.01f, duration);
        float elapsed = 0f;

        while (elapsed < d)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / d);
            float smoothT = t * t * (3f - 2f * t);

            cat.rotation = Quaternion.Slerp(startRotation, targetRotation, smoothT);
            yield return null;
        }

        cat.rotation = targetRotation;
    }

    // NavMeshAgent 없이 서랍장 위를 천천히 걸어간다
    IEnumerator WalkTo(Vector3 target)
    {
        // Speed 값을 먼저 넣어야 Walk → Idle 전환이 바로 일어나지 않는다
        // (CatMovement는 걷는 동안 Speed = 1을 사용한다)
        catAnimator.SetFloat("Speed", walkAnimatorSpeedValue);
        catAnimator.CrossFade(walkStateName, 0.15f, 0);

        float speed = Mathf.Max(0.05f, edgeWalkSpeed);

        while (true)
        {
            Vector3 position = cat.position;
            Vector3 next = Vector3.MoveTowards(position, target, speed * Time.deltaTime);
            cat.position = next;

            if ((next - target).sqrMagnitude < 0.0001f)
                break;

            yield return null;
        }

        cat.position = target;

        catAnimator.SetFloat("Speed", 0f);
        catAnimator.CrossFade("Idle", 0.15f, 0);

        yield return new WaitForSeconds(0.15f);
    }

    // 착지 후 숨바꼭질 시작
    public void BeginHideAndSeek()
    {
        if (!hasLanded || hideAndSeekStarted)
            return;

        if (cat == null ||
            catAgent == null ||
            catMovement == null ||
            catHideAndSeek == null)
        {
            Debug.LogError(
                "숨바꼭질 참조 연결 확인!"
            );
            return;
        }

        // 바닥 NavMesh 검사
        if (!NavMesh.SamplePosition(
            cat.position,
            out NavMeshHit hit,
            0.6f,
            NavMesh.AllAreas))
        {
            Debug.LogError(
                "착지 위치에 NavMesh가 없습니다!"
            );
            return;
        }

        // NavMesh 위로 정확히 정렬
        cat.position = hit.position;

        catAgent.enabled = true;

        if (!catAgent.isOnNavMesh ||
            !catAgent.Warp(hit.position))
        {
            Debug.LogError(
                "NavMeshAgent 활성화 실패!"
            );

            catAgent.enabled = false;
            return;
        }

        catMovement.enabled = true;

        hideAndSeekStarted = true;

        catHideAndSeek.StartHideAndSeek();

        Debug.Log("숨바꼭질 시작!");
    }

    // 수동 테스트용
    [ContextMenu("Test Jump Down And Hide")]
    void TestJumpDownAndHide()
    {
        if (Application.isPlaying)
        {
            StartCoroutine(TestSequence());
        }
    }

    IEnumerator TestSequence()
    {
        yield return StartCoroutine(PlayJumpDown());

        if (hasLanded)
        {
            BeginHideAndSeek();
        }
    }
}