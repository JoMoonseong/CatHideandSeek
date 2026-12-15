
using System.Collections;
using UnityEngine;

public class CatMeowCamera : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;
    public Transform cameraShotPoint;
    public Transform cat;
    public CatHeadLook catHeadLook;
    public PlayerController playerController;

    [Header("Cat Jump Down")]
    public CatJumpDownSequence catJumpDownSequence;

    [Header("Camera Movement")]
    public float moveDuration = 1.2f;
    public float returnDuration = 1f;
    public float catLookHeight = 0.35f;
    public float extraHoldTime = 0.4f;

    private bool isPlaying;

    public bool IsPlaying => isPlaying;

    public void PlayReaction()
    {
        if (isPlaying)
            return;

        if (playerCamera == null ||
            cameraShotPoint == null ||
            cat == null ||
            catHeadLook == null ||
            catJumpDownSequence == null)
        {
            Debug.LogError(
                "CatMeowCamera: Inspector 연결 확인!"
            );
            return;
        }

        StartCoroutine(PlayReactionSequence());
    }

    IEnumerator PlayReactionSequence()
    {
        isPlaying = true;

        Transform cam = playerCamera.transform;

        // 기존 1인칭 시점 저장
        Vector3 originalLocalPosition =
            cam.localPosition;

        Quaternion originalLocalRotation =
            cam.localRotation;

        bool controllerWasEnabled =
            playerController != null &&
            playerController.enabled;

        if (playerController != null)
            playerController.enabled = false;

        // 1. 고양이 쪽으로 카메라 이동
        Vector3 startPosition = cam.position;
        Quaternion startRotation = cam.rotation;

        float duration =
            Mathf.Max(0.01f, moveDuration);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t =
                Mathf.Clamp01(elapsed / duration);

            float smoothT =
                t * t * (3f - 2f * t);

            cam.position = Vector3.Lerp(
                startPosition,
                cameraShotPoint.position,
                smoothT
            );

            Vector3 lookTarget =
                catHeadLook.headBone != null
                ? catHeadLook.headBone.position
                : cat.position + Vector3.up * catLookHeight;

            Vector3 direction =
                lookTarget - cam.position;

            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation =
                    Quaternion.LookRotation(direction);

                cam.rotation = Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    smoothT
                );
            }

            yield return null;
        }

        // 카메라 위치 고정
        cam.position = cameraShotPoint.position;

        // 고양이 머리를 바라보기
        Vector3 finalTarget =
            catHeadLook.headBone != null
            ? catHeadLook.headBone.position
            : cat.position + Vector3.up * catLookHeight;

        Vector3 finalDirection =
            finalTarget - cam.position;

        if (finalDirection.sqrMagnitude > 0.001f)
        {
            cam.rotation =
                Quaternion.LookRotation(finalDirection);
        }

        // 2. 고양이 야옹
        Debug.Log("고양이 야옹 시작!");

        catHeadLook.PlayMeow();

        float meowTime =
            catHeadLook.headLiftDuration +
            catHeadLook.meowDuration +
            catHeadLook.headLowerDuration +
            extraHoldTime;

        yield return new WaitForSeconds(
            Mathf.Max(0f, meowTime)
        );

        // 3. 야옹한 뒤 서랍장에서 뛰어내리기
        Debug.Log("고양이 점프 시작!");

        // 점프하는 동안 카메라가 고양이를 따라 바라봄
        Coroutine jumpCoroutine = StartCoroutine(
            catJumpDownSequence.PlayJumpDown()
        );

        while (catJumpDownSequence.IsJumping)
        {
            Vector3 lookTarget =
                cat.position + Vector3.up * catLookHeight;

            Vector3 direction =
                lookTarget - cam.position;

            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation =
                    Quaternion.LookRotation(direction);

                cam.rotation = Quaternion.Slerp(
                    cam.rotation,
                    targetRotation,
                    5f * Time.deltaTime
                );
            }

            yield return null;
        }

        // 코루틴 종료까지 확인
        yield return jumpCoroutine;

        if (catJumpDownSequence.HasLanded)
        {
            Debug.Log("고양이 착지 확인!");
        }
        else
        {
            Debug.LogWarning(
                "고양이 점프 또는 착지가 완료되지 않았습니다."
            );
        }

        // 4. 카메라를 원래 1인칭 시점으로 복귀
        Vector3 returnStartPosition =
            cam.localPosition;

        Quaternion returnStartRotation =
            cam.localRotation;

        elapsed = 0f;

        duration =
            Mathf.Max(0.01f, returnDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t =
                Mathf.Clamp01(elapsed / duration);

            float smoothT =
                t * t * (3f - 2f * t);

            cam.localPosition = Vector3.Lerp(
                returnStartPosition,
                originalLocalPosition,
                smoothT
            );

            cam.localRotation = Quaternion.Slerp(
                returnStartRotation,
                originalLocalRotation,
                smoothT
            );

            yield return null;
        }

        cam.localPosition = originalLocalPosition;
        cam.localRotation = originalLocalRotation;

        // 5. 플레이어 조작 복구
        if (playerController != null)
        {
            playerController.SyncCameraPitch();

            playerController.enabled =
                controllerWasEnabled;
        }

        // 6. 고양이가 착지했다면 숨바꼭질 시작
        if (catJumpDownSequence.HasLanded)
        {
            catJumpDownSequence.BeginHideAndSeek();

            Debug.Log("고양이 숨바꼭질 시작!");
        }

        isPlaying = false;

        Debug.Log("고양이 야옹 + 점프 카메라 연출 완료!");
    }
}
