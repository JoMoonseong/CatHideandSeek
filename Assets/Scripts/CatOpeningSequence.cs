using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class CatOpeningSequence : MonoBehaviour
{
    [Header("References")]
    public Transform cat;
    public Transform player;
    public Transform jumpStart;
    public Transform jumpEnd;

    public Animator catAnimator;
    public CatMovement catMovement;
    public NavMeshAgent catAgent;
    public CatHeadLook headLook;

    [Header("Opening")]
    public bool playOnStart = true;
    public float startDelay = 1f;

    [Header("Jump")]
    public float jumpDuration = 1f;
    public float jumpHeight = 0.5f;

    [Header("Jump Sound (선택)")]
    [Tooltip("고양이 효과음용 Audio Source (Cat 아래 CatSFX, 3D)")]
    public AudioSource sfxSource;
    [Tooltip("뛰어오를 때 소리")]
    public AudioClip jumpClip;
    [Tooltip("착지할 때 소리")]
    public AudioClip landClip;
    [Range(0f, 1f)] public float jumpVolume = 0.8f;
    [Range(0f, 1f)] public float landVolume = 1f;

    [Header("After Landing")]
    public float landingPause = 0.3f;
    public float headLeadDuration = 0.8f;
    public float turnDuration = 1.2f;

    [Header("After Sitting")]
    public float lookDelay = 0.5f;

    [Header("Animator State Names")]
    public string jumpStateName = "Jump";
    public string sittingStateName = "OpeningSitting";

    private bool openingFinished;

    public bool OpeningFinished => openingFinished;

    void Start()
    {
        if (playOnStart)
        {
            StartCoroutine(PlayOpening());
        }
    }

    public IEnumerator PlayOpening()
    {
        openingFinished = false;

        if (cat == null || player == null ||
            jumpStart == null || jumpEnd == null ||
            catAnimator == null)
        {
            Debug.LogError(
                "CatOpeningSequence: Inspector 연결 확인!"
            );
            yield break;
        }

        // 머리 회전 스크립트 자동 찾기
        if (headLook == null)
        {
            headLook = cat.GetComponent<CatHeadLook>();
        }

        if (headLook != null)
        {
            headLook.SetLooking(false);
        }

        // 오프닝 동안 기존 이동 기능 중지
        if (catMovement != null)
            catMovement.enabled = false;

        if (catAgent != null)
            catAgent.enabled = false;

        catAnimator.applyRootMotion = false;

        // 시작 위치
        cat.position = jumpStart.position;

        Vector3 jumpDirection =
            jumpEnd.position - jumpStart.position;

        jumpDirection.y = 0f;

        if (jumpDirection.sqrMagnitude > 0.001f)
        {
            cat.rotation =
                Quaternion.LookRotation(jumpDirection);
        }

        // 기존 애니메이션 상태 정리
        catAnimator.ResetTrigger("LieDown");
        catAnimator.ResetTrigger("Escape");
        catAnimator.ResetTrigger("Jump");

        catAnimator.SetFloat("Speed", 0f);
        catAnimator.Play("Idle", 0, 0f);

        Debug.Log("오프닝: 고양이 대기");

        yield return new WaitForSeconds(startDelay);

        // 1. 점프
        Debug.Log("오프닝: 점프");

        catAnimator.CrossFade(
            jumpStateName, 0.05f, 0, 0f
        );

        yield return StartCoroutine(JumpToTarget());

        // 2. 착지 후 서 있는 상태
        catAnimator.CrossFade("Idle", 0.1f, 0);

        yield return new WaitForSeconds(
            Mathf.Max(0f, landingPause)
        );

        // 3. 머리 먼저 돌리기
        Debug.Log("오프닝: 고개 돌리기");

        if (headLook != null)
        {
            headLook.SetLooking(true);
        }

        yield return new WaitForSeconds(
            Mathf.Max(0f, headLeadDuration)
        );

        // 4. 몸이 천천히 따라 회전
        Debug.Log("오프닝: 몸 회전");

        yield return StartCoroutine(TurnBody());

        // 5. 회전이 끝난 뒤 앉기
        Debug.Log("오프닝: 앉기");

        yield return StartCoroutine(WaitForSitting());

        yield return new WaitForSeconds(
            Mathf.Max(0f, lookDelay)
        );

        openingFinished = true;

        Debug.Log("오프닝 완료!");
    }

    IEnumerator JumpToTarget()
    {
        PlaySfx(jumpClip, jumpVolume);

        Vector3 startPosition = jumpStart.position;
        Vector3 endPosition = jumpEnd.position;

        float duration = Mathf.Max(
            0.01f, jumpDuration
        );

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            Vector3 position = Vector3.Lerp(
                startPosition, endPosition, t
            );

            position.y +=
                4f * jumpHeight * t * (1f - t);

            cat.position = position;

            // 점프 중에는 몸을 회전시키지 않음
            yield return null;
        }

        cat.position = endPosition;
        PlaySfx(landClip, landVolume);
    }

    void PlaySfx(AudioClip clip, float volume)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip, volume);
    }

    IEnumerator TurnBody()
    {
        Quaternion startRotation = cat.rotation;

        // JumpEnd가 바라보는 방향으로 회전
        Vector3 targetDirection = jumpEnd.forward;
        targetDirection.y = 0f;

        if (targetDirection.sqrMagnitude < 0.001f)
            yield break;

        Quaternion targetRotation =
            Quaternion.LookRotation(targetDirection);

        float duration = Mathf.Max(
            0.01f, turnDuration
        );

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            // 천천히 시작해서 천천히 멈춤
            float smoothT =
                t * t * (3f - 2f * t);

            cat.rotation = Quaternion.Slerp(
                startRotation,
                targetRotation,
                smoothT
            );

            // 머리는 CatHeadLook이 계속 제어
            yield return null;
        }

        cat.rotation = targetRotation;
    }

    IEnumerator WaitForSitting()
    {
        // 코드에서 직접 앉는 상태로 전환
        catAnimator.CrossFade(
            sittingStateName, 0.1f, 0, 0f
        );

        float elapsed = 0f;
        float timeout = 4f;

        while (elapsed < timeout)
        {
            AnimatorStateInfo state =
                catAnimator.GetCurrentAnimatorStateInfo(0);

            // 앉는 애니메이션이 거의 끝날 때까지 대기
            if (state.IsName(sittingStateName) &&
                !catAnimator.IsInTransition(0) &&
                state.normalizedTime >= 0.95f)
            {
                yield break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        Debug.LogWarning(
            "OpeningSitting 완료 대기 시간 초과"
        );
    }
}