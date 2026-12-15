using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// 저녁 장면: 베란다 빨래 걷기 (진짜 보리가 베란다에 남겨지는 장면)
// 1. 낮 숨바꼭질이 끝나면 → "역시 보리는 숨바꼭질 천재야." → 퀘스트: 빨래 걷기
// 2. 보리가 플레이어를 졸졸 따라다님 (베란다까지)
// 3. 건조대 앞에서 [빨래 걷기] → 빨래가 건조대에서 사라지고 내 손에 빨래 뭉치
// 4. 바구니 앞에서 [바구니에 담기] → 손의 빨래가 바구니에 수북이 담김
// 5. '보리'가 먼저 방 안으로 들어감 (플레이어는 보리가 들어간 줄 앎)
//    → 사실 진짜 보리는 바구니 속에 잠들어 있음 (반전의 원인)
// 6. 방으로 들어와 문을 닫으면 → "...추워. 이제 자야지." → 바구니 쪽에서 아주 작은 야옹 → 잘 수 있음
public class EveningSequence : MonoBehaviour
{
    enum Phase { Waiting, Collect, Collecting, ToBasket, Basketing, GoInside, Done }

    [Header("References")]
    public CatHideAndSeek catHideAndSeek;
    public CatMovement cat;
    public PlayerController playerController;
    public Transform player;
    public Camera playerCamera;
    public EyeCloseController eyes;
    public QuestManager questManager;
    public SleepSequence sleepSequence;
    public Balcony_Door door;

    [Header("Laundry")]
    [Tooltip("건조대 위치 (가까이 가서 바라보면 '빨래 걷기' 버튼)")]
    public Transform laundryPoint;
    [Tooltip("걷으면 사라질 빨랫감들")]
    public GameObject[] laundryItems;
    public float laundryDistance = 1.6f;
    [Tooltip("건조대를 이 각도 안으로 바라봐야 버튼이 뜸")]
    public float laundryLookAngle = 50f;
    [Tooltip("선택: 빨래 걷는 소리 (부스럭)")]
    public AudioSource laundrySound;

    [Header("Basket")]
    [Tooltip("빨래 바구니 위치 (가까이 가서 바라보면 '바구니에 담기' 버튼)")]
    public Transform basketPoint;
    public float basketDistance = 1.4f;
    [Tooltip("손에 든 빨래 뭉치 (Main Camera의 자식, 처음엔 꺼 두기)")]
    public GameObject heldLaundry;
    [Tooltip("바구니 안에 담긴 빨래 더미 (처음엔 꺼 두기)")]
    public GameObject[] basketPile;

    [Header("Veranda")]
    [Tooltip("베란다 영역 (Box Collider, Is Trigger). 플레이어가 이 안에 있으면 '아직 밖'")]
    public Collider verandaArea;
    [Tooltip("빨래를 담은 뒤 '보리'가 먼저 들어가 앉을 방 안 자리 (문 안쪽 근처 바닥)")]
    public Transform catGoInsideSpot;
    [Tooltip("문을 닫은 뒤 바구니 속 진짜 보리의 아주 작은 울음 (바구니 근처 3D AudioSource)")]
    public AudioSource basketMeowSound;

    [Header("Cat Follow")]
    [Tooltip("이 거리보다 멀어지면 따라옴 (가까우면 멈춤)")]
    public float followDistance = 1.8f;
    [Tooltip("플레이어 뒤 몇 m를 목표로 따라올지")]
    public float followBehind = 1.2f;

    [Header("Texts")]
    public string dayEndLine = "역시 보리는 숨바꼭질 천재야.";
    [Tooltip("빨래 퀘스트 직전 혼잣말")]
    public string rememberLine = "아 맞다, 빨래 걷어야지.";
    public string laundryQuest = "해가 졌다... 베란다 빨래 걷기";
    public string collectedLine = "다 걷었다. 바구니에 담자.";
    public string basketQuest = "걷은 빨래를 바구니에 담기";
    public string basketDoneLine = "됐다.";
    public string catGoInsideLine = "보리도 춥나 보네.";
    public string collectButtonText = "빨래 걷기";
    public string basketButtonText = "바구니에 담기";
    public string goInsideQuest = "방으로 들어가서 문 닫기";
    public string coldLine = "...추워. 이제 자야지.";
    [Tooltip("문 닫은 뒤 보리를 불러 봄 (대답 없음)")]
    public string callCatLine = "보리야?";
    [Tooltip("대답이 없을 때 혼잣말")]
    public string quietCatLine = "...오늘은 조용하네.";
    [Tooltip("불렀는데 대답 없는 침묵 시간")]
    public float callSilenceTime = 2.0f;
    [Tooltip("문을 닫은 뒤 다시 열려고 하면")]
    public string doorLockedLine = "...추우니까 오늘은 그만 열자.";

    [Header("Debug")]
    public bool logSteps = true;

    private Phase phase = Phase.Waiting;
    private bool following;
    private Transform followPoint;

    public bool IsActive => phase != Phase.Waiting && phase != Phase.Done;

    void Start()
    {
        if (catHideAndSeek == null || cat == null || playerController == null ||
            player == null || playerCamera == null || sleepSequence == null)
        {
            Debug.LogError("EveningSequence: References를 연결해 줘!");
            enabled = false;
            return;
        }

        catHideAndSeek.onDayRoundsComplete.AddListener(OnDayRoundsComplete);

        if (heldLaundry != null)
            heldLaundry.SetActive(false);

        if (basketPile != null)
        {
            foreach (GameObject pile in basketPile)
            {
                if (pile != null)
                    pile.SetActive(false);
            }
        }
    }

    void OnDestroy()
    {
        if (catHideAndSeek != null)
            catHideAndSeek.onDayRoundsComplete.RemoveListener(OnDayRoundsComplete);
    }

    void OnDayRoundsComplete()
    {
        if (phase == Phase.Waiting)
            StartCoroutine(BeginEvening());
    }

    IEnumerator BeginEvening()
    {
        // 살펴보기에서 돌아와 조작이 가능해진 뒤
        yield return WaitForControl(1.5f);

        Say(dayEndLine);
        yield return new WaitForSeconds(3f);

        Say(rememberLine);
        yield return new WaitForSeconds(1.5f);

        // 이제 베란다 문을 열 수 있음
        if (door != null)
            door.SetLocked(false);

        ShowObjective(laundryQuest);
        phase = Phase.Collect;
        Log("빨래 걷기 시작");

        // 보리가 졸졸 따라다님
        cat.BeginScripted();
        following = true;
        StartCoroutine(FollowPlayer());
    }

    // ── InteractionManager가 물어봄 ──────────────────

    // 버튼에 보여 줄 글자 (빨래 걷기 / 바구니에 담기)
    public string ButtonText => phase == Phase.ToBasket ? basketButtonText : collectButtonText;

    public bool CanCollectLaundry()
    {
        if (!playerController.enabled)
            return false;

        if (phase == Phase.Collect)
            return IsNearAndLooking(laundryPoint, laundryDistance);

        if (phase == Phase.ToBasket)
            return IsNearAndLooking(basketPoint, basketDistance);

        return false;
    }

    public void CollectLaundry()
    {
        if (!CanCollectLaundry())
            return;

        if (phase == Phase.Collect)
            StartCoroutine(CollectFlow());
        else if (phase == Phase.ToBasket)
            StartCoroutine(BasketFlow());
    }

    bool IsNearAndLooking(Transform target, float maxDistance)
    {
        if (target == null)
            return false;

        Vector3 a = player.position;
        Vector3 b = target.position;
        a.y = 0f;
        b.y = 0f;

        float flatDistance = Vector3.Distance(a, b);

        if (flatDistance > maxDistance)
            return false;

        // 바로 앞(바로 위)에서 내려다볼 때는 방향 계산이 흔들리니 그냥 인정
        if (flatDistance < 0.7f)
            return true;

        Vector3 toTarget = target.position - playerCamera.transform.position;
        Vector3 forward = playerCamera.transform.forward;
        toTarget.y = 0f;
        forward.y = 0f;

        return Vector3.Angle(forward, toTarget) <= laundryLookAngle;
    }

    // ── 흐름 ──────────────────

    IEnumerator CollectFlow()
    {
        phase = Phase.Collecting;
        playerController.enabled = false;
        Log("빨래 걷는 중");

        if (laundrySound != null)
            laundrySound.Play();

        if (eyes != null)
            yield return eyes.MoveEyes(1f, 0.35f);

        // 눈을 감은 사이: 빨래가 건조대에서 사라지고 손에 듦, 보리는 베란다 구석에 앉음
        if (laundryItems != null)
        {
            foreach (GameObject item in laundryItems)
            {
                if (item != null)
                    item.SetActive(false);
            }
        }

        if (heldLaundry != null)
            heldLaundry.SetActive(true);

        yield return new WaitForSeconds(0.8f);

        if (eyes != null)
            yield return eyes.MoveEyes(0f, 0.35f);

        playerController.enabled = true;

        Say(collectedLine);
        ShowObjective(basketQuest);
        phase = Phase.ToBasket;
        Log("바구니에 담기");
    }

    IEnumerator BasketFlow()
    {
        phase = Phase.Basketing;
        playerController.enabled = false;

        if (laundrySound != null)
            laundrySound.Play();

        // 손의 빨래를 내려놓고 바구니에 수북이
        yield return new WaitForSeconds(0.3f);

        if (heldLaundry != null)
            heldLaundry.SetActive(false);

        if (basketPile != null)
        {
            foreach (GameObject pile in basketPile)
            {
                if (pile != null)
                    pile.SetActive(true);
            }
        }

        yield return new WaitForSeconds(0.6f);
        playerController.enabled = true;

        Say(basketDoneLine);
        yield return new WaitForSeconds(1.0f);

        // '보리'가 먼저 방 안으로 들어감 (플레이어 눈앞에서)
        following = false;

        if (catGoInsideSpot != null)
        {
            cat.ScriptedMoveTo(catGoInsideSpot, false);
            yield return new WaitForSeconds(1.2f);
            Say(catGoInsideLine);
        }

        yield return new WaitForSeconds(1.2f);

        ShowObjective(goInsideQuest);
        phase = Phase.GoInside;
        Log("방으로 들어가서 문 닫기");

        // 문이 닫히고, 플레이어가 방 안에 있을 때까지
        while (!(door == null || (!door.IsOpen && !door.IsMoving)) || IsPlayerOnVeranda())
            yield return null;

        phase = Phase.Done;
        Log("문 닫힘 → 보리는 밖에 남음");

        if (door != null)
            door.SetLocked(true, doorLockedLine);

        ShowObjective("");
        Say(coldLine);

        // 방 안의 '보리'는 앉아서 나를 봄
        if (catGoInsideSpot != null)
        {
            cat.ScriptedSit(true);
            cat.ScriptedLookAt(playerCamera.transform);
        }

        // 힌트 B: 불러도 대답이 없는 '보리'
        yield return new WaitForSeconds(2.5f);

        if (!string.IsNullOrEmpty(callCatLine))
        {
            Say(callCatLine);
            yield return new WaitForSeconds(callSilenceTime);
        }

        if (!string.IsNullOrEmpty(quietCatLine))
        {
            Say(quietCatLine);
            yield return new WaitForSeconds(2.0f);
        }

        // 바구니 쪽에서 아주 작은 야옹 (진짜 보리, 거의 못 알아챔)

        if (basketMeowSound != null)
            basketMeowSound.Play();

        yield return new WaitForSeconds(1.5f);
        sleepSequence.EnableSleep();
    }

    IEnumerator FollowPlayer()
    {
        if (followPoint == null)
            followPoint = new GameObject("CatFollowPoint").transform;

        bool stopped = false;

        while (following)
        {
            Vector3 a = player.position;
            Vector3 b = cat.transform.position;
            a.y = 0f;
            b.y = 0f;

            float distance = Vector3.Distance(a, b);

            if (distance > followDistance)
            {
                // 플레이어 뒤쪽 조금 떨어진 곳을 목표로 (너무 붙어서 밀지 않게)
                Vector3 behind = player.position - player.forward * followBehind;

                if (NavMesh.SamplePosition(behind, out NavMeshHit hit, 1f, NavMesh.AllAreas))
                    behind = hit.position;

                followPoint.position = behind;
                cat.ScriptedMoveTo(followPoint, distance > 3.5f);
                stopped = false;
            }
            else if (!stopped)
            {
                // 충분히 가까우면 그 자리에 멈춤 (계속 다가와 밀지 않게)
                followPoint.position = cat.transform.position;
                cat.ScriptedMoveTo(followPoint, false);
                stopped = true;
            }
            else
            {
                cat.ScriptedFace(player.position);
            }

            yield return new WaitForSeconds(0.4f);
        }
    }

    // ── 도우미 ──────────────────

    bool IsPlayerOnVeranda()
    {
        return verandaArea != null && verandaArea.bounds.Contains(player.position);
    }

    IEnumerator WaitForControl(float holdTime)
    {
        float active = 0f;

        while (active < holdTime)
        {
            active = playerController.enabled ? active + Time.deltaTime : 0f;
            yield return null;
        }
    }

    void Say(string text)
    {
        DialogueUI.Say(text);
    }

    void ShowObjective(string text)
    {
        if (questManager != null)
            questManager.ShowObjective(text);
    }

    void Log(string message)
    {
        if (logSteps)
            Debug.Log("[EveningSequence] " + message);
    }

    // 확인용: 플레이 중 건조대/바구니 앞에서 ⋮ → Debug Laundry → Console에 이유가 찍힘
    [ContextMenu("Debug Laundry")]
    void DebugLaundry()
    {
        if (!Application.isPlaying)
            return;

        Transform target = phase == Phase.ToBasket ? basketPoint : laundryPoint;
        string targetName = phase == Phase.ToBasket ? "Basket Point" : "Laundry Point";

        Debug.Log("[EveningSequence] 단계: " + phase +
                  " (빨래 걷기는 Collect, 바구니는 ToBasket이어야 버튼이 뜸)");
        Debug.Log("[EveningSequence] 조작 가능: " + playerController.enabled);

        if (target == null)
        {
            Debug.Log("[EveningSequence] " + targetName + " 칸이 비어 있음!");
            return;
        }

        Vector3 a = player.position;
        Vector3 b = target.position;
        a.y = 0f;
        b.y = 0f;

        Vector3 toTarget = target.position - playerCamera.transform.position;
        Vector3 forward = playerCamera.transform.forward;
        toTarget.y = 0f;
        forward.y = 0f;

        float maxDistance = phase == Phase.ToBasket ? basketDistance : laundryDistance;

        Debug.Log("[EveningSequence] " + targetName + "까지 거리: " +
                  Vector3.Distance(a, b).ToString("0.00") + "m (최대 " + maxDistance + "m)");
        Debug.Log("[EveningSequence] 바라보는 각도: " +
                  Vector3.Angle(forward, toTarget).ToString("0") + "도 (최대 " + laundryLookAngle + "도)");
        Debug.Log("[EveningSequence] 지금 버튼이 떠야 하나: " + CanCollectLaundry());
    }

    // 확인용: 보리가 베란다로 못 오는 이유 찾기 (플레이 중, 문을 연 상태에서 ⋮ → Debug Cat Path)
    [ContextMenu("Debug Cat Path")]
    void DebugCatPath()
    {
        if (!Application.isPlaying)
            return;

        NavMeshAgent agent = cat.GetComponent<NavMeshAgent>();

        if (agent == null || !agent.enabled)
        {
            Debug.Log("[경로 진단] 고양이 NavMeshAgent가 꺼져 있음");
            return;
        }

        Debug.Log("[경로 진단] 고양이가 NavMesh 위에 있음: " + agent.isOnNavMesh);

        Transform target = laundryPoint != null ? laundryPoint : basketPoint;

        if (target == null)
        {
            Debug.Log("[경로 진단] Laundry Point가 비어 있어서 베란다 위치를 모름");
            return;
        }

        // 1. 베란다 바닥에 NavMesh가 있는지
        if (!NavMesh.SamplePosition(target.position, out NavMeshHit hit, 1.5f, agent.areaMask))
        {
            Debug.Log("[경로 진단] ❌ 베란다 바닥에 NavMesh가 없음 → 베란다 바닥이 Bake에 안 들어감 " +
                      "(NavMeshSurface Collect Objects / 바닥 Collider / Layer 확인 후 다시 Bake)");
            return;
        }

        Debug.Log("[경로 진단] ✅ 베란다 바닥에 NavMesh 있음");

        // 2. 고양이 → 베란다 길이 이어져 있는지
        NavMeshPath path = new NavMeshPath();
        agent.CalculatePath(hit.position, path);

        switch (path.status)
        {
            case NavMeshPathStatus.PathComplete:
                Debug.Log("[경로 진단] ✅ 길이 이어져 있음 (문이 닫혀 있었다면 열고 다시 확인)");
                break;

            case NavMeshPathStatus.PathPartial:
                Vector3 end = path.corners.Length > 0 ? path.corners[path.corners.Length - 1] : cat.transform.position;
                Debug.Log("[경로 진단] ❌ 길이 중간에 끊김. 끊긴 곳: " + end +
                          " → 문턱 또는 문짝(Nav Mesh Obstacle)이 막음. DoorLink의 두 점이 이 근처 양쪽 바닥에 있는지 확인");
                break;

            default:
                Debug.Log("[경로 진단] ❌ 길을 아예 못 찾음 → 방과 베란다 NavMesh가 따로 떨어져 있음");
                break;
        }
    }

    // 테스트용: 낮 숨바꼭질을 건너뛰고 바로 저녁 장면
    [ContextMenu("Test Start Evening")]
    void TestStartEvening()
    {
        if (Application.isPlaying && phase == Phase.Waiting)
            StartCoroutine(BeginEvening());
    }
}