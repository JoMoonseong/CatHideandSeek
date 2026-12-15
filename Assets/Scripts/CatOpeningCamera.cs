
using System.Collections;
using UnityEngine;

public class CatOpeningCamera : MonoBehaviour
{
    [Header("References")]
    public Transform playerCamera;
    public Transform cameraShotPoint;
    public Transform cat;

    public PlayerController playerController;
    public CatOpeningSequence openingSequence;

    [Header("Camera Settings")]
    public float moveSpeed = 3f;
    public float rotateSpeed = 5f;
    public float returnDuration = 1f;
    public float catLookHeight = 0.3f;

    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;

    private bool followingCat;

    void Start()
    {
        StartCoroutine(PlayCameraOpening());
    }

    IEnumerator PlayCameraOpening()
    {
        if (playerCamera == null ||
            cameraShotPoint == null ||
            cat == null ||
            openingSequence == null)
        {
            Debug.LogError(
                "CatOpeningCamera: Inspector 연결 확인!"
            );
            yield break;
        }

        // 기존 1인칭 카메라 위치 저장
        originalLocalPosition =
            playerCamera.localPosition;

        originalLocalRotation =
            playerCamera.localRotation;

        // 오프닝 동안 플레이어 이동 제한
        if (playerController != null)
        {
            playerController.enabled = false;
        }

        // 고양이 추적 시작
        followingCat = true;

        // 기존 고양이 오프닝 실행
        // 고양이 연출이 완료될 때까지 대기
        yield return StartCoroutine(
            openingSequence.PlayOpening()
        );

        // 고양이 촬영 종료
        followingCat = false;

        // 플레이어 시점으로 부드럽게 복귀
        yield return StartCoroutine(
            ReturnToPlayerCamera()
        );

        // 플레이어 조작 재개
        if (playerController != null)
        {
            playerController.enabled = true;
        }

        Debug.Log("카메라 오프닝 완료!");
    }

    void LateUpdate()
    {
        if (!followingCat ||
            playerCamera == null ||
            cameraShotPoint == null ||
            cat == null)
        {
            return;
        }

        // 촬영 위치로 부드럽게 이동
        playerCamera.position = Vector3.Lerp(
            playerCamera.position,
            cameraShotPoint.position,
            Time.deltaTime * moveSpeed
        );

        // 고양이의 현재 위치를 바라봄
        Vector3 lookTarget =
            cat.position + Vector3.up * catLookHeight;

        Vector3 direction =
            lookTarget - playerCamera.position;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            playerCamera.rotation = Quaternion.Slerp(
                playerCamera.rotation,
                targetRotation,
                Time.deltaTime * rotateSpeed
            );
        }
    }

    IEnumerator ReturnToPlayerCamera()
    {
        Vector3 startPosition =
            playerCamera.localPosition;

        Quaternion startRotation =
            playerCamera.localRotation;

        float duration = Mathf.Max(
            0.01f, returnDuration
        );

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            t = t * t * (3f - 2f * t);

            playerCamera.localPosition =
                Vector3.Lerp(
                    startPosition,
                    originalLocalPosition,
                    t
                );

            playerCamera.localRotation =
                Quaternion.Slerp(
                    startRotation,
                    originalLocalRotation,
                    t
                );

            yield return null;
        }

        playerCamera.localPosition =
            originalLocalPosition;

        playerCamera.localRotation =
            originalLocalRotation;
    }
}
