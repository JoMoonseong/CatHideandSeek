
using System.Collections;
using UnityEngine;

public class FurniturePeek : MonoBehaviour
{
    [System.Serializable]
    public class PeekLocation
    {
        public string name;
        public Transform peekPoint;
        public Transform hideSpot;
    }

    [Header("References")]
    public Camera playerCamera;
    public Transform player;
    public PlayerController playerController;

    [Header("Cat Hide And Seek")]
    public CatHideAndSeek catHideAndSeek;

    [Header("Furniture Peek Points")]
    public PeekLocation[] peekLocations;

    [Header("Settings")]
    public float interactionDistance = 2f;
    public float moveDuration = 0.8f;

    private bool isPeeking;
    private bool isMoving;
    private PeekLocation currentLocation;

    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;

    public bool IsPeeking => isPeeking;
    public bool IsMoving => isMoving;

    // 기존 PlayerController와 호환
    public bool IsFurnitureNearby
    {
        get
        {
            return FindNearestPeekLocation() != null;
        }
    }

    // 공통 상호작용 시스템에서 사용
    public bool CanInteract()
    {
        if (isMoving || playerCamera == null || player == null)
            return false;

        if (isPeeking)
            return true;

        return FindNearestPeekLocation() != null;
    }

    public void Interact()
    {
        if (!CanInteract())
            return;

        if (isPeeking)
        {
            StartCoroutine(MoveCamera(false));
            return;
        }

        currentLocation = FindNearestPeekLocation();

        if (currentLocation == null)
            return;

        Debug.Log("살펴볼 가구: " + currentLocation.name);
        StartCoroutine(MoveCamera(true));
    }

    PeekLocation FindNearestPeekLocation()
    {
        if (peekLocations == null ||
            player == null ||
            catHideAndSeek == null)
            return null;

        PeekLocation nearest = null;
        float nearestDistance = interactionDistance;

        foreach (PeekLocation location in peekLocations)
        {
            if (location == null ||
                location.peekPoint == null ||
                location.hideSpot == null)
                continue;

            if (!catHideAndSeek.IsCatHiddenAt(location.hideSpot))
                continue;

            float distance = Vector3.Distance(
                player.position,
                location.peekPoint.position
            );

            if (distance <= nearestDistance)
            {
                nearestDistance = distance;
                nearest = location;
            }
        }

        return nearest;
    }

    IEnumerator MoveCamera(bool peek)
    {
        isMoving = true;

        if (peek)
        {
            originalLocalPosition =
                playerCamera.transform.localPosition;

            originalLocalRotation =
                playerCamera.transform.localRotation;

            if (playerController != null)
                playerController.enabled = false;

#if UNITY_EDITOR || UNITY_STANDALONE
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
#endif
        }

        Vector3 startPosition =
            playerCamera.transform.position;

        Quaternion startRotation =
            playerCamera.transform.rotation;

        Vector3 endPosition;
        Quaternion endRotation;

        if (peek)
        {
            endPosition = currentLocation.peekPoint.position;
            endRotation = currentLocation.peekPoint.rotation;
        }
        else
        {
            Transform parent = playerCamera.transform.parent;

            endPosition = parent != null
                ? parent.TransformPoint(originalLocalPosition)
                : originalLocalPosition;

            endRotation = parent != null
                ? parent.rotation * originalLocalRotation
                : originalLocalRotation;
        }

        float duration = Mathf.Max(0.01f, moveDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = t * t * (3f - 2f * t);

            playerCamera.transform.position = Vector3.Lerp(
                startPosition,
                endPosition,
                smoothT
            );

            playerCamera.transform.rotation = Quaternion.Slerp(
                startRotation,
                endRotation,
                smoothT
            );

            yield return null;
        }

        playerCamera.transform.SetPositionAndRotation(
            endPosition,
            endRotation
        );

        isPeeking = peek;
        isMoving = false;

        if (peek)
        {
            if (catHideAndSeek != null &&
                currentLocation != null)
            {
                catHideAndSeek.TryFindCat(
                    currentLocation.hideSpot
                );
            }
        }
        else
        {
            currentLocation = null;

            if (playerController != null)
            {
                playerController.SyncCameraPitch();
                playerController.enabled = true;
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
#endif
        }
    }

    void LateUpdate()
    {
        if (!isPeeking ||
            isMoving ||
            currentLocation == null ||
            currentLocation.peekPoint == null ||
            playerCamera == null)
            return;

        playerCamera.transform.SetPositionAndRotation(
            currentLocation.peekPoint.position,
            currentLocation.peekPoint.rotation
        );
    }
}
