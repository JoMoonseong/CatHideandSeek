using System.Collections;
using UnityEngine;

public class CatHeadLook : MonoBehaviour
{
    [Header("References")]
    public Transform headBone;
    public Transform player;
    public Transform catRoot;
    public CatOpeningSequence openingSequence;
    public Animator animator;

    [Header("Head Look")]
    public float maxLookAngle = 45f;
    public float turnSpeed = 60f;
    public Vector3 localRotationAxis = Vector3.up;
    public bool reverseDirection = false;

    [Header("Meow Animation")]
    public float headLiftAngle = 12f;
    public float headLiftDuration = 0.35f;
    public float meowDuration = 0.6f;
    public float headLowerDuration = 0.4f;

    // 머리를 위아래로 움직일 로컬 회전축
    public Vector3 headLiftAxis = Vector3.right;

    [Header("Meow Sound")]
    public AudioSource meowAudioSource;
    [Tooltip("낮 울음소리 여러 개 (무작위 재생). 비우면 Audio Source에 넣은 소리")]
    public AudioClip[] dayMeowClips;
    [Tooltip("밤 울음소리 여러 개 (겁먹은 소리 등). 비우면 낮 소리 사용")]
    public AudioClip[] nightMeowClips;
    [Tooltip("밤인지 확인용 (비우면 항상 낮 소리)")]
    public DayNightManager dayNightManager;
    [Tooltip("재생할 때마다 음 높이를 이 범위에서 무작위로")]
    public float minPitch = 0.92f;
    public float maxPitch = 1.08f;
    [Tooltip("모든 울음소리 음 높이에 곱함 (결말에서 낮고 늘어지게 바꿀 때 사용)")]
    public float pitchScale = 1f;

    private AudioClip lastClip;

    private bool lookEnabled;
    private bool isMeowing;

    private float currentLookAngle;
    private float currentLiftAngle;

    private Coroutine meowCoroutine;

    public void SetLooking(bool enabled)
    {
        lookEnabled = enabled;

        if (!enabled)
            currentLookAngle = 0f;
    }

    void LateUpdate()
    {
        if (headBone == null)
            return;

        // Animator가 적용한 머리 자세
        Quaternion animatedRotation =
            headBone.localRotation;

        // 좌우 고개 회전
        if (lookEnabled &&
            player != null &&
            catRoot != null)
        {
            Vector3 direction =
                player.position - headBone.position;

            direction.y = 0f;

            if (direction.sqrMagnitude > 0.001f)
            {
                float targetAngle =
                    Vector3.SignedAngle(
                        catRoot.forward,
                        direction.normalized,
                        Vector3.up
                    );

                if (reverseDirection)
                    targetAngle = -targetAngle;

                targetAngle = Mathf.Clamp(
                    targetAngle,
                    -maxLookAngle,
                    maxLookAngle
                );

                currentLookAngle = Mathf.MoveTowards(
                    currentLookAngle,
                    targetAngle,
                    turnSpeed * Time.deltaTime
                );
            }
        }

        Vector3 lookAxis =
            localRotationAxis.sqrMagnitude > 0.001f
            ? localRotationAxis.normalized
            : Vector3.up;

        Vector3 liftAxis =
            headLiftAxis.sqrMagnitude > 0.001f
            ? headLiftAxis.normalized
            : Vector3.right;

        // 기존 좌우 시선 + 새 고개 들기 적용
        Quaternion lookRotation =
            Quaternion.AngleAxis(
                currentLookAngle, lookAxis
            );

        Quaternion liftRotation =
            Quaternion.AngleAxis(
                currentLiftAngle, liftAxis
            );

        headBone.localRotation =
            animatedRotation *
            lookRotation *
            liftRotation;
    }

    public void PlayMeow()
    {
        if (headBone == null)
        {
            Debug.LogWarning(
                "CatHeadLook: Head Bone을 연결해 줘!"
            );
            return;
        }

        if (isMeowing)
            return;

        meowCoroutine = StartCoroutine(MeowAnimation());
    }

    IEnumerator MeowAnimation()
    {
        isMeowing = true;

        // 1. 고개 살짝 들기
        yield return StartCoroutine(
            AnimateHeadLift(
                0f,
                headLiftAngle,
                headLiftDuration
            )
        );

        // 2. 야옹 소리
        PlayMeowSound();

        Debug.Log("고양이: 야옹!");

        yield return new WaitForSeconds(
            Mathf.Max(0f, meowDuration)
        );

        // 3. 고개 원래 자세로 내리기
        yield return StartCoroutine(
            AnimateHeadLift(
                headLiftAngle,
                0f,
                headLowerDuration
            )
        );

        currentLiftAngle = 0f;
        isMeowing = false;
        meowCoroutine = null;

        Debug.Log("고양이 야옹 연출 완료!");
    }

    // 낮/밤에 맞는 소리 중 하나를 골라 재생 (같은 소리 연속 방지 + 음 높이 변화)
    void PlayMeowSound()
    {
        if (meowAudioSource == null)
            return;

        bool isNight =
            dayNightManager != null &&
            dayNightManager.currentTime == DayNightManager.TimeOfDay.Night;

        AudioClip[] clips =
            isNight && HasClips(nightMeowClips)
            ? nightMeowClips
            : dayMeowClips;

        if (HasClips(clips))
        {
            AudioClip clip = PickClip(clips);

            if (clip != null)
                meowAudioSource.clip = clip;
        }

        float low = Mathf.Min(minPitch, maxPitch);
        float high = Mathf.Max(minPitch, maxPitch);
        meowAudioSource.pitch = Random.Range(low, high) * pitchScale;

        meowAudioSource.Play();
    }

    bool HasClips(AudioClip[] clips)
    {
        if (clips == null)
            return false;

        foreach (AudioClip clip in clips)
        {
            if (clip != null)
                return true;
        }

        return false;
    }

    AudioClip PickClip(AudioClip[] clips)
    {
        int validCount = 0;

        foreach (AudioClip clip in clips)
        {
            if (clip != null)
                validCount++;
        }

        // 2개 이상이면 방금 낸 소리는 빼고 고름
        for (int attempt = 0; attempt < 8; attempt++)
        {
            AudioClip clip = clips[Random.Range(0, clips.Length)];

            if (clip == null)
                continue;

            if (validCount > 1 && clip == lastClip)
                continue;

            lastClip = clip;
            return clip;
        }

        foreach (AudioClip clip in clips)
        {
            if (clip != null)
            {
                lastClip = clip;
                return clip;
            }
        }

        return null;
    }

    IEnumerator AnimateHeadLift(
        float startAngle,
        float endAngle,
        float duration)
    {
        duration = Mathf.Max(0.01f, duration);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            t = t * t * (3f - 2f * t);

            currentLiftAngle = Mathf.Lerp(
                startAngle,
                endAngle,
                t
            );

            yield return null;
        }

        currentLiftAngle = endAngle;
    }

    // Play 상태에서 Inspector 메뉴로 시험 실행
    [ContextMenu("Test Meow")]
    void TestMeow()
    {
        PlayMeow();
    }
}