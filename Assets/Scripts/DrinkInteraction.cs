using System.Collections;
using UnityEngine;

public class DrinkInteraction : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;
    public Transform milkInFridge;
    public Transform milkHoldPoint;
    public PlayerController playerController;
    public CatOpeningSequence openingSequence;

    [Header("Fridge")]
    public FridgeDoor fridgeDoor;

    [Header("Interaction")]
    public float interactionDistance = 2.5f;

    [Header("Debug")]
    public bool showInteractionDebug = true;

    [Header("Milk Model")]
    public float heldMilkScale = 1f;
    public Vector3 modelRotationOffset = Vector3.zero;
    public Vector3 modelPositionOffset = Vector3.zero;

    [Header("Holding Pose")]
    public Vector3 holdPosition =
        new Vector3(0.28f, -0.15f, 0.75f);

    [Header("Drinking Pose")]
    public Vector3 drinkPosition =
        new Vector3(0.05f, -0.22f, 0.43f);

    public Vector3 drinkRotation =
        new Vector3(-55f, 0f, -10f);

    [Header("Drinking Motion")]
    public float extraTiltAngle = 12f;
    public float sipMovement = 0.008f;
    public float sipSpeed = 7f;

    [Header("Camera")]
    public float cameraTurnDuration = 0.9f;
    public float cameraYawAway = 45f;
    public float cameraReturnDuration = 0.8f;

    [Header("Animation Timing")]
    public float pickupDuration = 0.6f;
    public float raiseDuration = 0.9f;
    public float drinkingDuration = 1.8f;
    public float lowerDuration = 0.8f;

    [Header("Optional Sound")]
    public AudioSource drinkAudioSource;
    [Tooltip("선택: 우유를 집어 들 때 소리 (뚜껑 여는 소리 등)")]
    public AudioClip pickupClip;
    [Tooltip("집어 드는 소리 크기 (마시는 소리와 따로)")]
    [Range(0f, 1f)] public float pickupVolume = 0.5f;
    [Tooltip("마시기가 끝나면 마시는 소리를 자연스럽게 멈춤 (소리가 길 때)")]
    public bool stopDrinkSoundAtEnd = true;
    public float drinkSoundFadeOut = 0.3f;

    private bool isDrinking;
    private bool milkConsumed;

    public bool MilkConsumed => milkConsumed;
    public bool IsDrinking => isDrinking;

    private float nextDebugTime;

    void Start()
    {
        if (milkHoldPoint != null)
        {
            milkHoldPoint.localPosition = holdPosition;
            milkHoldPoint.localRotation = Quaternion.identity;
        }
    }

    // 공통 버튼에서 우유 마시기 가능 여부 확인
    public bool CanInteract()
    {
        if (!isActiveAndEnabled ||
            isDrinking ||
            milkConsumed)
        {
            return false;
        }

        if (playerCamera == null ||
            milkInFridge == null ||
            milkHoldPoint == null)
        {
            LogDebug("Inspector 참조가 연결되지 않았습니다.");
            return false;
        }

        if (!milkInFridge.gameObject.activeInHierarchy)
        {
            LogDebug("우유병 GameObject가 비활성화되어 있습니다.");
            return false;
        }

        // 오프닝이 끝나기 전에는 마실 수 없음
        if (openingSequence != null &&
            !openingSequence.OpeningFinished)
        {
            LogDebug("고양이 오프닝이 아직 끝나지 않았습니다.");
            return false;
        }

        // 냉장고가 연결되어 있다면 문 상태 확인
        if (fridgeDoor != null)
        {
            if (!fridgeDoor.IsOpen)
            {
                LogDebug("냉장고 문이 닫힌 상태입니다.");
                return false;
            }

            if (fridgeDoor.IsMoving)
            {
                LogDebug("냉장고 문이 움직이는 중입니다.");
                return false;
            }
        }

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        Debug.DrawRay(
            ray.origin,
            ray.direction * interactionDistance,
            Color.green
        );

        // 카메라 중앙에서 가장 먼저 충돌한 대상 확인
        if (!Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionDistance))
        {
            LogDebug("Raycast가 아무 오브젝트도 감지하지 못했습니다.");
            return false;
        }

        // 우유병 또는 우유병의 자식 Collider인지 확인
        bool isMilk =
            hit.transform == milkInFridge ||
            hit.transform.IsChildOf(milkInFridge);

        if (!isMilk)
        {
            LogDebug(
                "우유병 대신 감지한 오브젝트: " +
                hit.collider.name
            );
        }

        return isMilk;
    }

    // 모바일 버튼 또는 PC E키에서 호출
    public void Interact()
    {
        if (!CanInteract())
            return;

        StartCoroutine(DrinkMilk());
    }

    // 로그가 너무 많이 출력되지 않도록 제한
    void LogDebug(string message)
    {
        if (!showInteractionDebug)
            return;

        if (Time.time < nextDebugTime)
            return;

        nextDebugTime = Time.time + 1f;

        Debug.Log("[DrinkInteraction] " + message);
    }

    IEnumerator DrinkMilk()
    {
        isDrinking = true;

        Transform cam = playerCamera.transform;

        Vector3 originalCameraPosition =
            cam.localPosition;

        Quaternion originalCameraRotation =
            cam.localRotation;

        bool controllerWasEnabled =
            playerController != null &&
            playerController.enabled;

        if (playerController != null)
        {
            playerController.enabled = false;
        }

        // 병 입구 회전 기준점 생성
        GameObject pivotObject =
            new GameObject("MilkNeckPivot");

        Transform neckPivot = pivotObject.transform;

        neckPivot.SetParent(milkHoldPoint, false);
        neckPivot.localPosition = Vector3.zero;
        neckPivot.localRotation = Quaternion.identity;
        neckPivot.localScale = Vector3.one;

        // 냉장고 우유병 복제
        GameObject heldMilk = Instantiate(
            milkInFridge.gameObject,
            neckPivot
        );

        heldMilk.name = "HeldMilkCarton";
        heldMilk.SetActive(true);

        // 복제한 우유병의 Collider 비활성화
        foreach (Collider col in
            heldMilk.GetComponentsInChildren<Collider>(true))
        {
            col.enabled = false;
        }

        // 복제한 우유병의 물리 효과 비활성화
        foreach (Rigidbody rb in
            heldMilk.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        Transform milkModel = heldMilk.transform;

        milkModel.localPosition = Vector3.zero;

        milkModel.localRotation =
            Quaternion.Euler(modelRotationOffset);

        milkModel.localScale =
            milkInFridge.localScale * heldMilkScale;

        // 병 입구를 회전 기준점에 정렬
        AlignBottleNeck(milkModel, neckPivot);

        milkModel.localPosition += modelPositionOffset;

        // 냉장고에 있던 원본 우유병 숨김
        milkInFridge.gameObject.SetActive(false);

        Quaternion holdRot = Quaternion.identity;

        Quaternion drinkRot =
            Quaternion.Euler(drinkRotation);

        Vector3 hiddenPosition =
            holdPosition + Vector3.down * 0.6f;

        milkHoldPoint.localPosition = hiddenPosition;
        milkHoldPoint.localRotation = holdRot;

        if (drinkAudioSource != null && pickupClip != null)
        {
            drinkAudioSource.PlayOneShot(pickupClip, pickupVolume);
        }

        // 1. 우유병 들어 올리기
        yield return StartCoroutine(AnimateMilk(
            hiddenPosition,
            holdPosition,
            holdRot,
            holdRot,
            pickupDuration
        ));

        // 2. 카메라 방향 전환
        Vector3 horizontalForward = cam.forward;
        horizontalForward.y = 0f;

        if (horizontalForward.sqrMagnitude < 0.001f)
        {
            horizontalForward =
                cam.parent != null
                ? cam.parent.forward
                : Vector3.forward;

            horizontalForward.y = 0f;
        }

        horizontalForward.Normalize();

        Quaternion horizontalRotation =
            Quaternion.LookRotation(
                horizontalForward,
                Vector3.up
            );

        Quaternion targetWorldRotation =
            Quaternion.AngleAxis(
                cameraYawAway,
                Vector3.up
            ) * horizontalRotation;

        Quaternion targetLocalRotation =
            cam.parent != null
            ? Quaternion.Inverse(cam.parent.rotation)
                * targetWorldRotation
            : targetWorldRotation;

        yield return StartCoroutine(AnimateCamera(
            originalCameraRotation,
            targetLocalRotation,
            cameraTurnDuration
        ));

        // 3. 우유병을 입 쪽으로 가져오기
        yield return StartCoroutine(AnimateMilk(
            holdPosition,
            drinkPosition,
            holdRot,
            drinkRot,
            raiseDuration
        ));

        // 4. 우유 마시기
        if (drinkAudioSource != null)
        {
            drinkAudioSource.Play();
        }

        yield return StartCoroutine(AnimateDrinking());

        if (stopDrinkSoundAtEnd && drinkAudioSource != null)
        {
            StartCoroutine(FadeOutDrinkSound());
        }

        // 5. 우유병 내리기
        yield return StartCoroutine(AnimateMilk(
            drinkPosition,
            holdPosition,
            drinkRot,
            holdRot,
            lowerDuration
        ));

        // 6. 우유병을 화면 아래로 내리기
        yield return StartCoroutine(AnimateMilk(
            holdPosition,
            hiddenPosition,
            holdRot,
            holdRot,
            pickupDuration
        ));

        Destroy(pivotObject);

        milkHoldPoint.localPosition = holdPosition;
        milkHoldPoint.localRotation = holdRot;

        // 7. 기존 카메라 방향으로 복귀
        yield return StartCoroutine(AnimateCamera(
            cam.localRotation,
            originalCameraRotation,
            cameraReturnDuration
        ));

        cam.localPosition = originalCameraPosition;
        cam.localRotation = originalCameraRotation;

        // 마시기 완료
        milkConsumed = true;
        isDrinking = false;

        // 플레이어 조작 복원
        if (playerController != null)
        {
            playerController.enabled = controllerWasEnabled;
        }

        Debug.Log(
            "우유 마시기 완료! 냉장고 문 닫기를 기다립니다."
        );

        // 고양이 야옹은 냉장고 문이 닫힐 때 실행
    }

    IEnumerator FadeOutDrinkSound()
    {
        float baseVolume = drinkAudioSource.volume;
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, drinkSoundFadeOut);

        while (elapsed < duration && drinkAudioSource.isPlaying)
        {
            elapsed += Time.deltaTime;
            drinkAudioSource.volume =
                Mathf.Lerp(baseVolume, 0f, elapsed / duration);
            yield return null;
        }

        drinkAudioSource.Stop();
        drinkAudioSource.volume = baseVolume;
    }

    void AlignBottleNeck(
        Transform model,
        Transform pivot)
    {
        MeshFilter[] filters =
            model.GetComponentsInChildren<MeshFilter>(true);

        bool hasBounds = false;
        Bounds bounds = new Bounds();

        foreach (MeshFilter filter in filters)
        {
            if (filter.sharedMesh == null)
                continue;

            Bounds meshBounds = filter.sharedMesh.bounds;

            Vector3 min = meshBounds.min;
            Vector3 max = meshBounds.max;

            for (int x = 0; x < 2; x++)
            {
                for (int y = 0; y < 2; y++)
                {
                    for (int z = 0; z < 2; z++)
                    {
                        Vector3 corner = new Vector3(
                            x == 0 ? min.x : max.x,
                            y == 0 ? min.y : max.y,
                            z == 0 ? min.z : max.z
                        );

                        Vector3 worldPoint =
                            filter.transform.TransformPoint(corner);

                        Vector3 localPoint =
                            pivot.InverseTransformPoint(worldPoint);

                        if (!hasBounds)
                        {
                            bounds = new Bounds(
                                localPoint,
                                Vector3.zero
                            );

                            hasBounds = true;
                        }
                        else
                        {
                            bounds.Encapsulate(localPoint);
                        }
                    }
                }
            }
        }

        if (!hasBounds)
        {
            Debug.LogWarning(
                "우유병 Mesh를 찾지 못했습니다."
            );

            return;
        }

        Vector3 neckCenter = new Vector3(
            bounds.center.x,
            bounds.max.y,
            bounds.center.z
        );

        model.localPosition -= neckCenter;
    }

    IEnumerator AnimateDrinking()
    {
        float elapsed = 0f;

        float duration =
            Mathf.Max(0.01f, drinkingDuration);

        Quaternion baseRotation =
            Quaternion.Euler(drinkRotation);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            float tiltWeight =
                Mathf.Sin(t * Mathf.PI);

            float additionalTilt =
                extraTiltAngle * tiltWeight;

            Quaternion extraRotation =
                Quaternion.Euler(
                    -additionalTilt,
                    0f,
                    0f
                );

            milkHoldPoint.localRotation =
                baseRotation * extraRotation;

            float bob =
                Mathf.Sin(elapsed * sipSpeed) *
                sipMovement *
                tiltWeight;

            milkHoldPoint.localPosition =
                drinkPosition +
                new Vector3(0f, bob, 0f);

            yield return null;
        }

        milkHoldPoint.localPosition = drinkPosition;
        milkHoldPoint.localRotation = baseRotation;
    }

    IEnumerator AnimateMilk(
        Vector3 fromPosition,
        Vector3 toPosition,
        Quaternion fromRotation,
        Quaternion toRotation,
        float duration)
    {
        duration = Mathf.Max(0.01f, duration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            float smoothT =
                t * t * (3f - 2f * t);

            milkHoldPoint.localPosition =
                Vector3.Lerp(
                    fromPosition,
                    toPosition,
                    smoothT
                );

            milkHoldPoint.localRotation =
                Quaternion.Slerp(
                    fromRotation,
                    toRotation,
                    smoothT
                );

            yield return null;
        }

        milkHoldPoint.localPosition = toPosition;
        milkHoldPoint.localRotation = toRotation;
    }

    IEnumerator AnimateCamera(
        Quaternion fromRotation,
        Quaternion toRotation,
        float duration)
    {
        duration = Mathf.Max(0.01f, duration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            float smoothT =
                t * t * (3f - 2f * t);

            playerCamera.transform.localRotation =
                Quaternion.Slerp(
                    fromRotation,
                    toRotation,
                    smoothT
                );

            yield return null;
        }

        playerCamera.transform.localRotation = toRotation;
    }
}