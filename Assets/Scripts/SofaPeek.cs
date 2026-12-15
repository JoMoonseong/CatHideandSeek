
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class SofaPeek : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;
    public Transform sofaPeekPoint;
    public Transform player;

    [Header("Player Control")]
    public MonoBehaviour playerController;

    [Header("Settings")]
    public float interactionDistance = 2f;
    public float moveDuration = 0.8f;

    private bool isPeeking;
    private bool isMoving;

    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;

    void Update()
    {
        if (playerCamera == null ||
            sofaPeekPoint == null ||
            player == null ||
            Keyboard.current == null ||
            isMoving)
            return;

        if (!Keyboard.current.eKey.wasPressedThisFrame)
            return;

        // 이미 살펴보는 중이면 원래 시점으로 복귀
        if (isPeeking)
        {
            StartCoroutine(MoveCamera(false));
            return;
        }

        float distance = Vector3.Distance(
            player.position,
            sofaPeekPoint.position
        );

        if (distance <= interactionDistance)
        {
            StartCoroutine(MoveCamera(true));
        }
    }

    IEnumerator MoveCamera(bool peek)
    {
        isMoving = true;

        // 살펴보기 시작할 때 플레이어 조작 중지
        if (peek)
        {
            originalLocalPosition =
                playerCamera.transform.localPosition;

            originalLocalRotation =
                playerCamera.transform.localRotation;

            if (playerController != null)
                playerController.enabled = false;
        }

        Vector3 startPosition =
            playerCamera.transform.position;

        Quaternion startRotation =
            playerCamera.transform.rotation;

        Vector3 endPosition;
        Quaternion endRotation;

        if (peek)
        {
            endPosition = sofaPeekPoint.position;
            endRotation = sofaPeekPoint.rotation;
        }
        else
        {
            Transform cameraParent =
                playerCamera.transform.parent;

            endPosition = cameraParent.TransformPoint(
                originalLocalPosition
            );

            endRotation =
                cameraParent.rotation *
                originalLocalRotation;
        }

        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / moveDuration
            );

            // 자연스럽게 시작하고 멈추는 움직임
            t = t * t * (3f - 2f * t);

            playerCamera.transform.position =
                Vector3.Lerp(
                    startPosition,
                    endPosition,
                    t
                );

            playerCamera.transform.rotation =
                Quaternion.Slerp(
                    startRotation,
                    endRotation,
                    t
                );

            yield return null;
        }

        // 정확한 최종 위치와 방향 설정
        playerCamera.transform.position = endPosition;
        playerCamera.transform.rotation = endRotation;

        isPeeking = peek;
        isMoving = false;

        // 원래 시점으로 복귀했을 때 조작 재활성화
        if (!peek && playerController != null)
        {
            playerController.enabled = true;
        }

        Debug.Log(
            isPeeking
                ? "소파 밑 시점 고정 완료!"
                : "원래 시점으로 복귀 완료!"
        );
    }

    void LateUpdate()
    {
        // 살펴보기 상태에서는 카메라 위치와 회전을 고정
        if (!isPeeking || isMoving ||
            playerCamera == null ||
            sofaPeekPoint == null)
            return;

        playerCamera.transform.SetPositionAndRotation(
            sofaPeekPoint.position,
            sofaPeekPoint.rotation
        );
    }
}
