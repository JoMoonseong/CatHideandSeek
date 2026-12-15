using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// 베란다 미닫이 유리문
// - 바라보고 버튼(또는 E)을 누르면 옆으로 드르륵 열리고 닫힘
// - 밤에는 잠겨서 안 열림 ("...문이 꿈쩍도 안 한다")
// - 다른 스크립트(저녁 장면 등)에서 열림/닫힘을 알 수 있게 이벤트 제공
public class Balcony_Door : MonoBehaviour
{
    [Header("References")]
    [Tooltip("움직일 유리문 (Collider 필요)")]
    public Transform doorPanel;
    public Camera playerCamera;
    [Tooltip("선택: 이 오브젝트(예: 문틀)를 바라봐도 문으로 인정")]
    public Transform extraInteractArea;

    [Header("Slide")]
    [Tooltip("열렸을 때 문이 움직일 거리와 방향 (문의 Local 기준)")]
    public Vector3 openOffset = new Vector3(-0.8f, 0f, 0f);
    public float moveTime = 0.8f;
    public bool startOpen = false;

    [Header("Interaction")]
    public float interactionDistance = 2.2f;

    [Header("Lock")]
    [Tooltip("밤에는 잠김")]
    public bool lockAtNight = true;
    public DayNightManager dayNightManager;
    public string lockedLine = "...문이 꿈쩍도 안 한다";
    [Tooltip("처음(낮)에는 잠가 두고, 저녁 빨래 걷기 때 열리게")]
    public bool startLocked = true;
    public string startLockedLine = "...지금은 베란다에 나갈 일 없지.";
    [Tooltip("낮/저녁에 잠겨 있을 때는 버튼을 아예 숨김 (밤에는 버튼이 뜨고 '꿈쩍도 안 한다')")]
    public bool hideButtonWhenLocked = true;

    [Header("Sound (선택)")]
    public AudioSource audioSource;
    public AudioClip openClip;
    public AudioClip closeClip;
    [Tooltip("잠겼을 때 덜컹거리는 소리")]
    public AudioClip lockedClip;
    [Range(0f, 1f)] public float volume = 1f;

    [Header("Events")]
    public UnityEvent onOpened = new UnityEvent();
    public UnityEvent onClosed = new UnityEvent();

    private Vector3 closedLocalPosition;
    private bool isOpen;
    private bool isMoving;
    private bool forceLocked;
    private string forcedLockedLine;
    private float lastLockedTime = -10f;

    public bool IsOpen => isOpen;
    public bool IsMoving => isMoving;

    public bool IsLocked =>
        forceLocked ||
        (lockAtNight &&
         dayNightManager != null &&
         dayNightManager.currentTime == DayNightManager.TimeOfDay.Night);

    void Start()
    {
        if (doorPanel == null)
        {
            Debug.LogError("Balcony_Door: Door Panel을 연결해 줘!");
            enabled = false;
            return;
        }

        if (playerCamera == null)
            playerCamera = Camera.main;

        closedLocalPosition = doorPanel.localPosition;

        if (startLocked)
            SetLocked(true, startLockedLine);

        if (startOpen)
        {
            doorPanel.localPosition = closedLocalPosition + openOffset;
            isOpen = true;
        }
    }

    bool IsNight =>
        dayNightManager != null &&
        dayNightManager.currentTime == DayNightManager.TimeOfDay.Night;

    // 다른 스크립트에서 강제로 잠그거나 풀기 (line: 그때 보여 줄 대사, 밤에는 밤 대사 우선)
    public void SetLocked(bool locked, string line = null)
    {
        forceLocked = locked;
        forcedLockedLine = line;
    }

    // 공통 버튼에서 문을 조작할 수 있는지
    public bool CanInteract()
    {
        if (!isActiveAndEnabled || isMoving || playerCamera == null)
            return false;

        if (hideButtonWhenLocked && forceLocked && !IsNight)
            return false;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        RaycastHit[] hits = Physics.RaycastAll(ray, interactionDistance,
            ~0, QueryTriggerInteraction.Collide);

        // 가까운 것부터 확인
        System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));

        foreach (RaycastHit hit in hits)
        {
            if (IsDoorPart(hit.transform))
                return true;

            // 다른 Trigger(베란다 영역 등)는 무시하고 계속
            if (hit.collider.isTrigger)
                continue;

            // 벽이나 다른 물건에 먼저 막힘
            return false;
        }

        return false;
    }

    bool IsDoorPart(Transform t)
    {
        if (t == doorPanel || t.IsChildOf(doorPanel))
            return true;

        return extraInteractArea != null &&
               (t == extraInteractArea || t.IsChildOf(extraInteractArea));
    }

    // InteractionManager에서 호출
    public void Interact()
    {
        if (!CanInteract())
            return;

        if (IsLocked)
        {
            // 너무 자주 반복되지 않게
            if (Time.time - lastLockedTime > 1f)
            {
                lastLockedTime = Time.time;
                PlayClip(lockedClip);

                bool useForcedLine =
                    forceLocked && !IsNight && !string.IsNullOrEmpty(forcedLockedLine);

                DialogueUI.Say(useForcedLine ? forcedLockedLine : lockedLine);
            }

            return;
        }

        StartCoroutine(Slide(!isOpen));
    }

    // 다른 스크립트에서 열기/닫기 (잠금 무시)
    public void Open()
    {
        if (!isOpen && !isMoving)
            StartCoroutine(Slide(true));
    }

    public void Close()
    {
        if (isOpen && !isMoving)
            StartCoroutine(Slide(false));
    }

    IEnumerator Slide(bool open)
    {
        isMoving = true;
        PlayClip(open ? openClip : closeClip);

        Vector3 from = doorPanel.localPosition;
        Vector3 to = open ? closedLocalPosition + openOffset : closedLocalPosition;

        float elapsed = 0f;
        float duration = Mathf.Max(0.05f, moveTime);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            doorPanel.localPosition = Vector3.Lerp(from, to, t);
            yield return null;
        }

        doorPanel.localPosition = to;
        isOpen = open;
        isMoving = false;

        Debug.Log(open ? "베란다 문 열림" : "베란다 문 닫힘");

        if (open)
            onOpened.Invoke();
        else
            onClosed.Invoke();
    }

    void PlayClip(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip, volume);
    }

    [ContextMenu("Test Toggle")]
    void TestToggle()
    {
        if (!Application.isPlaying)
            return;

        if (isOpen)
            Close();
        else
            Open();
    }
}