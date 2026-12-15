using System.Collections;
using UnityEngine;

// 창밖(베란다)을 검은 형체가 쓱 스쳐 지나가는 연출
// - NightAnomaly가 Arm()을 부른 뒤부터 동작 (한 번만)
// - 플레이어가 창문 쪽을 바라보면 잠깐 뒤 형체가 Start → End로 미끄러지듯 지나감
// - 커튼 틈의 달빛을 잠깐 가리고 지나가는 느낌
public class WindowPasser : MonoBehaviour
{
    [Header("References")]
    [Tooltip("지나갈 형체 (SpriteRenderer). 처음엔 꺼 두기")]
    public SpriteRenderer passer;
    [Tooltip("형체가 출발하는 곳 (베란다 한쪽 끝)")]
    public Transform startPoint;
    [Tooltip("형체가 도착하는 곳 (베란다 반대쪽 끝)")]
    public Transform endPoint;
    [Tooltip("창문 가운데 (바라보는지 판정 기준)")]
    public Transform windowCenter;
    public Camera playerCamera;
    public Transform player;
    [Tooltip("선택: 지나갈 때 아주 작은 발소리 (3D AudioSource, 창밖)")]
    public AudioSource passSound;

    [Header("Lure (시선 끌기)")]
    [Tooltip("선택: 창밖에서 나는 소리 (유리 톡톡, 긁는 소리 등, 3D). 플레이어가 그쪽을 보게 유도")]
    public AudioSource lureSound;
    [Tooltip("준비된 뒤 처음 소리가 나기까지")]
    public float lureDelay = 4f;
    [Tooltip("플레이어가 안 보면 이 간격으로 다시 소리")]
    public float lureInterval = 7f;
    [Tooltip("첫 소리와 함께 나오는 혼잣말 (비우면 없음)")]
    public string lureLine = "...베란다 쪽에서 무슨 소리가?";

    [Header("Trigger")]
    [Tooltip("창문과 이 거리 안에 있을 때만")]
    public float triggerDistance = 6f;
    [Tooltip("창문이 화면 가운데 이 범위 안에 있으면 '창문을 보고 있음'")]
    [Range(0.1f, 0.45f)] public float lookBand = 0.4f;
    [Tooltip("창문을 이 시간 동안 바라보면 지나감")]
    public float lookDelay = 0.4f;

    [Header("Blocking")]
    [Tooltip("살펴보기(가구 밑 보기) 중에는 안 지나가게. Player의 FurniturePeek 연결")]
    public FurniturePeek furniturePeek;
    [Tooltip("책상, 벽, 가구에 가려서 유리문이 안 보이면 안 지나가게")]
    public bool checkLineOfSight = true;
    [Tooltip("유리문 바로 앞 이 거리 안에서 맞는 것(문 자체)은 가린 걸로 안 침")]
    public float windowClearance = 0.6f;

    [Header("Pass")]
    [Tooltip("지나가는 데 걸리는 시간 (짧을수록 '방금 뭐였지?')")]
    public float passTime = 1.0f;
    [Tooltip("지나가는 동안 항상 카메라 쪽을 봄 (비스듬히 봐도 납작해 보이지 않게)")]
    public bool faceCamera = true;
    [Tooltip("지나간 뒤 혼잣말 (비우면 없음)")]
    public string afterLine = "...방금 창밖에 뭐가 지나갔어?";
    public float lineDelay = 0.8f;

    private bool armed;
    private bool done;
    private float lookTimer;
    private float nextLureTime;
    private bool lureLineShown;

    public bool HasPassed => done;

    void Start()
    {
        if (passer != null)
            passer.gameObject.SetActive(false);
    }

    // 이때부터 지나갈 수 있음
    public void Arm()
    {
        if (!done)
        {
            armed = true;
            lookTimer = 0f;
            nextLureTime = Time.time + lureDelay;
        }
    }

    void Update()
    {
        if (!armed || done || passer == null || startPoint == null ||
            endPoint == null || windowCenter == null || playerCamera == null)
            return;

        bool looking = IsLookingAtWindow();
        lookTimer = looking ? lookTimer + Time.deltaTime : 0f;

        // 안 보고 있으면 창밖에서 소리를 내서 그쪽을 보게 유도
        if (!looking && lureSound != null && Time.time >= nextLureTime)
        {
            lureSound.Play();
            nextLureTime = Time.time + lureInterval;

            if (!lureLineShown && !string.IsNullOrEmpty(lureLine))
            {
                lureLineShown = true;
                DialogueUI.Say(lureLine);
            }
        }

        if (lookTimer >= lookDelay)
        {
            armed = false;
            done = true;
            StartCoroutine(Pass());
        }
    }

    bool IsLookingAtWindow()
    {
        // 가구 밑을 살펴보는 중이면 창문을 볼 수 없음
        if (furniturePeek != null && (furniturePeek.IsPeeking || furniturePeek.IsMoving))
            return false;

        if (player != null)
        {
            Vector3 a = player.position;
            Vector3 b = windowCenter.position;
            a.y = 0f;
            b.y = 0f;

            if (Vector3.Distance(a, b) > triggerDistance)
                return false;
        }

        Vector3 viewport = playerCamera.WorldToViewportPoint(windowCenter.position);

        bool onScreen =
            viewport.z > 0f &&
            Mathf.Abs(viewport.x - 0.5f) < lookBand &&
            viewport.y > 0.1f && viewport.y < 0.9f;

        if (!onScreen)
            return false;

        if (checkLineOfSight && IsBlocked())
            return false;

        return true;
    }

    // 카메라 → 유리문 사이에 가구나 벽이 있으면 true
    bool IsBlocked()
    {
        Vector3 from = playerCamera.transform.position;
        Vector3 toWindow = windowCenter.position - from;
        float distance = toWindow.magnitude - windowClearance;

        if (distance <= 0.05f)
            return false;

        RaycastHit[] hits = Physics.RaycastAll(
            from, toWindow.normalized, distance, ~0, QueryTriggerInteraction.Ignore);

        foreach (RaycastHit h in hits)
        {
            if (player != null && h.transform.IsChildOf(player))
                continue;

            if (passer != null && h.transform.IsChildOf(passer.transform))
                continue;

            return true;
        }

        return false;
    }

    IEnumerator Pass()
    {
        Debug.Log("[WindowPasser] 창밖을 무언가가 지나감");

        passer.transform.SetPositionAndRotation(startPoint.position, startPoint.rotation);
        passer.gameObject.SetActive(true);

        if (passSound != null)
            passSound.Play();

        float elapsed = 0f;
        float duration = Mathf.Max(0.05f, passTime);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // 천천히 나와서 빠르게 지나가고 다시 느려짐
            float smoothT = t * t * (3f - 2f * t);

            passer.transform.position = Vector3.Lerp(startPoint.position, endPoint.position, smoothT);

            if (faceCamera)
            {
                Vector3 toCamera = playerCamera.transform.position - passer.transform.position;
                toCamera.y = 0f;

                if (toCamera.sqrMagnitude > 0.001f)
                    passer.transform.rotation = Quaternion.LookRotation(-toCamera);
            }

            yield return null;
        }

        passer.gameObject.SetActive(false);

        if (!string.IsNullOrEmpty(afterLine))
        {
            yield return new WaitForSeconds(lineDelay);
            DialogueUI.Say(afterLine);
        }
    }

    // 확인용: 플레이 중 유리문을 바라본 채 ⋮ → Debug Look → 왜 안 지나가는지 Console에
    [ContextMenu("Debug Look")]
    void DebugLook()
    {
        if (!Application.isPlaying || windowCenter == null || playerCamera == null)
            return;

        Debug.Log("[WindowPasser] 준비됨(Arm): " + armed + " / 이미 지나감: " + done +
                  "  (밤에 빈 곳을 살펴본 뒤 Arm 됨. 테스트는 Test Arm)");

        if (player != null)
        {
            Vector3 a = player.position;
            Vector3 b = windowCenter.position;
            a.y = 0f;
            b.y = 0f;
            Debug.Log("[WindowPasser] 유리문까지 거리: " + Vector3.Distance(a, b).ToString("0.0") +
                      "m (최대 " + triggerDistance + "m)");
        }

        Vector3 viewport = playerCamera.WorldToViewportPoint(windowCenter.position);
        Debug.Log("[WindowPasser] 화면 위치 X: " + viewport.x.ToString("0.00") +
                  " (0.5 ± " + lookBand + " 안이어야 함), 앞에 있음: " + (viewport.z > 0f));
        Debug.Log("[WindowPasser] 지금 유리문을 보고 있음: " + IsLookingAtWindow());

        if (playerCamera != null && windowCenter != null)
        {
            Vector3 from = playerCamera.transform.position;
            Vector3 toWindow = windowCenter.position - from;
            float distance = toWindow.magnitude - windowClearance;

            foreach (RaycastHit h in Physics.RaycastAll(
                         from, toWindow.normalized, Mathf.Max(0.05f, distance),
                         ~0, QueryTriggerInteraction.Ignore))
            {
                Debug.Log("[WindowPasser] 시야를 가리는 것: " + h.collider.name +
                          " (" + h.distance.ToString("0.00") + "m)");
            }
        }
    }

    // Scene 창에 지나갈 길과 유리문 가운데를 표시 (오브젝트를 선택하면 보임)
    void OnDrawGizmosSelected()
    {
        if (startPoint != null && endPoint != null)
        {
            Gizmos.color = new Color(1f, 0.3f, 0.3f);
            Gizmos.DrawLine(startPoint.position, endPoint.position);
            Gizmos.DrawWireSphere(startPoint.position, 0.12f);
            Gizmos.DrawWireSphere(endPoint.position, 0.12f);
        }

        if (windowCenter != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(windowCenter.position, 0.2f);
        }
    }

    // 테스트용: 플레이 중 ⋮ 메뉴 → 창문을 바라보면 지나감
    [ContextMenu("Test Arm")]
    void TestArm()
    {
        if (Application.isPlaying)
        {
            done = false;
            Arm();
        }
    }

    // 테스트용: 바로 지나가게
    [ContextMenu("Test Pass Now")]
    void TestPassNow()
    {
        if (Application.isPlaying && passer != null && startPoint != null && endPoint != null)
            StartCoroutine(Pass());
    }
}