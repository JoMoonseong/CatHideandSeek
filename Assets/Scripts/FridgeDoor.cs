using System.Collections;
using UnityEngine;

public class FridgeDoor : MonoBehaviour
{
    [Header("References")]
    public Transform fridgeDoor;
    public Camera playerCamera;
    public CatOpeningSequence openingSequence;

    [Header("Milk & Cat Reaction")]
    public DrinkInteraction drinkInteraction;
    public CatMeowCamera catMeowCamera;

    [Header("Interaction")]
    public float interactionDistance = 2.5f;

    [Header("Door Rotation")]
    public float openAngle = 90f;
    public float openDuration = 1.5f;

    [Header("Optional Sound")]
    public AudioSource doorAudioSource;
    [Tooltip("열 때 소리 (비우면 Door Audio Source에 넣은 소리)")]
    public AudioClip openClip;
    [Range(0f, 1f)] public float openVolume = 1f;
    [Tooltip("닫을 때 소리. 문이 거의 닫히는 순간 '탁' 하고 재생")]
    public AudioClip closeClip;
    [Range(0f, 1f)] public float closeVolume = 1f;
    [Tooltip("닫는 소리를 문이 몇 % 닫혔을 때 낼지 (0.85 = 85%)")]
    [Range(0f, 1f)] public float closeSoundAt = 0.85f;

    private Quaternion closedRotation;
    private Quaternion openedRotation;

    private bool isOpen;
    private bool isMoving;
    private bool reactionTriggered;

    public bool IsOpen => isOpen;
    public bool IsMoving => isMoving;

    void Start()
    {
        if (fridgeDoor == null)
        {
            Debug.LogError(
                "FridgeDoor: DoorPivot 연결 확인!"
            );

            enabled = false;
            return;
        }

        closedRotation = fridgeDoor.localRotation;

        openedRotation = closedRotation *
            Quaternion.Euler(0f, openAngle, 0f);
    }

    // 공통 버튼에서 냉장고 조작 가능 여부 확인
    public bool CanInteract()
    {
        if (!isActiveAndEnabled ||
            isMoving ||
            playerCamera == null ||
            fridgeDoor == null)
        {
            return false;
        }

        // 오프닝 진행 중 조작 금지
        if (openingSequence != null &&
            !openingSequence.OpeningFinished)
        {
            return false;
        }

        // 고양이 카메라 연출 중 조작 금지
        if (catMeowCamera != null &&
            catMeowCamera.IsPlaying)
        {
            return false;
        }

        // 우유 마시는 중 조작 금지
        if (drinkInteraction != null &&
            drinkInteraction.IsDrinking)
        {
            return false;
        }

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (!Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionDistance))
        {
            return false;
        }

        // 기존 DoorPivot 또는 자식 Collider 확인
        return hit.transform == fridgeDoor ||
            hit.transform.IsChildOf(fridgeDoor);
    }

    // InteractionManager에서 호출
    public void Interact()
    {
        if (!CanInteract())
            return;

        StartCoroutine(AnimateDoor());
    }

    IEnumerator AnimateDoor()
    {
        isMoving = true;

        Quaternion from = fridgeDoor.localRotation;

        Quaternion to = isOpen
            ? closedRotation
            : openedRotation;

        bool closing = isOpen;
        bool closeSoundPlayed = false;

        if (doorAudioSource != null)
        {
            if (!closing && openClip != null)
            {
                doorAudioSource.PlayOneShot(openClip, openVolume);
            }
            else if (closing && closeClip != null)
            {
                // 닫는 소리는 문이 거의 닫힐 때 재생 (아래 반복문에서)
            }
            else
            {
                doorAudioSource.Play();
            }
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, openDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            float smoothT = t * t * (3f - 2f * t);

            if (closing && !closeSoundPlayed &&
                closeClip != null && doorAudioSource != null &&
                smoothT >= closeSoundAt)
            {
                doorAudioSource.PlayOneShot(closeClip, closeVolume);
                closeSoundPlayed = true;
            }

            fridgeDoor.localRotation = Quaternion.Slerp(
                from,
                to,
                smoothT
            );

            yield return null;
        }

        fridgeDoor.localRotation = to;

        if (closing && !closeSoundPlayed &&
            closeClip != null && doorAudioSource != null)
        {
            doorAudioSource.PlayOneShot(closeClip, closeVolume);
        }

        isOpen = !isOpen;
        isMoving = false;

        Debug.Log(
            isOpen
            ? "냉장고 문 열림"
            : "냉장고 문 닫힘"
        );

        // 우유를 마시고 문을 완전히 닫았을 때만
        // 고양이 야옹 카메라 연출 실행
        if (!isOpen &&
            !reactionTriggered &&
            drinkInteraction != null &&
            drinkInteraction.MilkConsumed)
        {
            reactionTriggered = true;

            Debug.Log(
                "우유 마시기 완료 + 냉장고 문 닫힘!"
            );

            if (catMeowCamera != null)
            {
                catMeowCamera.PlayReaction();
            }
            else
            {
                Debug.LogWarning(
                    "CatMeowCamera가 연결되지 않았습니다!"
                );
            }
        }
    }
}