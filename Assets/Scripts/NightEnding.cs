using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// 밤의 결말: "그건 우리 고양이가 아니었다"
// NightAnomaly가 끝나면(Done) 자동으로 시작
// ① 불이 다 꺼지고 '고양이'가 발밑에서 나를 봄 → 울음소리가 점점 낮아짐
// ② 멀리서 진짜 고양이 소리 + 문 긁는 소리
// ③ 가는 길에 거울을 보면 '고양이'는 거울에 없고, 긴 머리 여자만 서 있음
// ④ 소리 나는 곳에 도착하면 정적 → 바로 뒤에서 낮은 "야옹..."
// ⑤ 돌아보면 점프스케어 → 암전
// ⑥ 검은 화면에 글자 → END
public class NightEnding : MonoBehaviour
{
    [Header("References")]
    public NightAnomaly nightAnomaly;
    public CatMovement cat;
    public CatHeadLook catHeadLook;
    public PlayerController playerController;
    public Transform player;
    public Camera playerCamera;
    public EyeCloseController eyes;
    public QuestManager questManager;
    [Tooltip("선택: 화면 전체 점프스케어")]
    public JumpscareOverlay jumpscare;

    [Header("① 발밑의 '고양이'")]
    public float startDelay = 2.5f;
    [Tooltip("첫 울음 음 높이 (1 = 원래)")]
    public float firstPitch = 0.85f;
    [Tooltip("마지막(뒤에서) 울음 음 높이")]
    public float lastPitch = 0.6f;

    [Header("② 진짜 고양이 소리")]
    [Tooltip("진짜 고양이가 갇혀 있는 곳 (창문/베란다 쪽 바닥)")]
    public Transform realCatPoint;
    [Tooltip("그곳에서 나는 고양이 울음 (3D AudioSource, Loop 끔)")]
    public AudioSource realCatMeow;
    [Tooltip("선택: 진짜 고양이 울음 여러 개 (비우면 Real Cat Meow의 소리)")]
    public AudioClip[] realCatMeowClips;
    [Tooltip("선택: 문/창문 긁는 소리 (3D AudioSource, Loop 켬)")]
    public AudioSource scratchSound;
    public float realMeowIntervalMin = 2.5f;
    public float realMeowIntervalMax = 4.5f;
    [Tooltip("이 거리까지 다가가면 ④로")]
    public float reachDistance = 1.5f;
    [Tooltip("창문으로 가는 동안 돌아보면 '고양이'가 사라져 있음")]
    public bool vanishWhenAway = true;
    [Tooltip("'고양이'에게서 이만큼 멀어지고, 안 보고 있을 때 사라짐")]
    public float vanishDistance = 2f;

    [Header("② 창밖의 진짜 고양이 (선택)")]
    [Tooltip("창밖에 앉아 있는 고양이 모델 (스크립트 없는 복제본). 처음엔 꺼 두기")]
    public GameObject realCatVisual;
    [Tooltip("다가가면 저절로 살짝 벌어질 커튼")]
    public CurtainMesh[] curtainsToPart;
    [Range(0f, 0.85f)] public float curtainPartAmount = 0.3f;
    public float curtainPartTime = 2f;
    [Tooltip("선택: 창밖 고양이를 비출 약한 빛 (처음엔 꺼 두기)")]
    public Light outsideLight;
    public string realCatSeenText = "...우리 고양이가 밖에 있다";
    public float realCatSeenHold = 3f;

    [Header("④ 뒤에서")]
    [Tooltip("플레이어 뒤 몇 m에 나타날지")]
    public float behindDistance = 1.2f;
    [Tooltip("돌아보지 않으면 이 간격으로 다시 울음")]
    public float behindMeowInterval = 4f;
    [Tooltip("몸을 이 각도 안으로 돌리면 '돌아봤다'로 인정 (위아래 상관없이)")]
    public float turnAroundAngle = 50f;

    [Header("BGM")]
    [Tooltip("밤 이변에서 시작된 긴장 BGM (NightAnomaly의 Tension Bgm과 같은 것). 창가에 도착한 정적 순간에 꺼짐")]
    public AudioSource tensionBgm;
    public float bgmFadeOutTime = 1.2f;

    [Header("⑤ 점프스케어")]
    public float jumpscareTime = 0.6f;
    [Tooltip("선택: 암전 순간 모든 소리를 멈출 AudioSource들 (환경음, 배경음 등)")]
    public AudioSource[] stopOnBlackout;

    [Header("Texts")]
    public string realCatText = "...저쪽에서도 고양이 소리가?";
    [Tooltip("퀘스트 칸에 띄울 목표 (비우면 안 띄움)")]
    public string realCatQuest = "소리가 나는 곳으로 가 보자";
    public string behindText = "뒤를 돌아보면 안 될 것 같다";
    [TextArea]
    public string[] endingLines =
    {
        "그날 밤, 우리 고양이는 베란다에 갇혀 있었다.",
        "...그럼 나와 숨바꼭질을 한 건 누구였을까."
    };
    public float lineDuration = 3.5f;
    public string endText = "END";

    [Header("Debug")]
    public bool logSteps = true;

    private bool started;
    private Renderer[] catRenderers;
    private Transform behindPoint;

    public bool IsFinished { get; private set; }

    void Start()
    {
        if (nightAnomaly == null || cat == null || playerController == null ||
            player == null || playerCamera == null || eyes == null)
        {
            Debug.LogError("NightEnding: References를 연결해 줘!");
            enabled = false;
            return;
        }

        if (catHeadLook == null)
            catHeadLook = cat.GetComponentInChildren<CatHeadLook>();

        catRenderers = cat.GetComponentsInChildren<Renderer>(true);

        if (realCatVisual != null)
            realCatVisual.SetActive(false);

        if (outsideLight != null)
            outsideLight.enabled = false;
    }

    void Update()
    {
        if (!started && nightAnomaly.CurrentPhase == NightAnomaly.Phase.Done)
        {
            started = true;
            StartCoroutine(EndingFlow());
        }
    }

    IEnumerator EndingFlow()
    {
        Log("결말 시작");

        // ── ① 발밑의 '고양이' ──
        yield return new WaitForSeconds(startDelay);

        cat.BeginScripted();
        SetCatVisible(true);
        cat.ScriptedLookAt(playerCamera.transform);

        SetPitch(firstPitch);
        cat.ScriptedMeow();
        yield return new WaitForSeconds(3f);

        SetPitch(Mathf.Lerp(firstPitch, lastPitch, 0.5f));
        cat.ScriptedMeow();
        yield return new WaitForSeconds(2.5f);

        // ── ② 진짜 고양이 소리 ──
        Log("멀리서 진짜 고양이 소리");

        // 커튼 너머(창밖)에 진짜 고양이를 미리 둠 (커튼에 가려 아직 안 보임)
        if (realCatVisual != null)
            realCatVisual.SetActive(true);

        if (outsideLight != null)
            outsideLight.enabled = true;

        if (scratchSound != null)
            scratchSound.Play();

        PlayRealMeow();
        yield return new WaitForSeconds(1.5f);
        Say(realCatText);
        ShowObjective(realCatQuest);

        float nextRealMeow = Time.time + Random.Range(realMeowIntervalMin, realMeowIntervalMax);
        bool vanished = false;
        float unseenTime = 0f;

        while (!ReachedRealCat())
        {
            if (!vanished)
            {
                // '고양이'는 앉은 채로 계속 나를 봄
                cat.ScriptedFace(player.position);

                // 멀어지고 안 보고 있으면 조용히 사라짐 → 돌아보면 없음
                if (vanishWhenAway)
                {
                    Vector3 a = player.position;
                    Vector3 b = cat.transform.position;
                    a.y = 0f;
                    b.y = 0f;

                    bool seen = IsInView(cat.transform.position + Vector3.up * 0.2f, cat.transform);
                    unseenTime = (!seen && Vector3.Distance(a, b) >= vanishDistance)
                        ? unseenTime + Time.deltaTime
                        : 0f;

                    if (unseenTime >= 1f)
                    {
                        vanished = true;
                        SetCatVisible(false);
                        Log("'고양이'가 사라짐 (돌아보면 없음)");
                    }
                }
            }

            if (Time.time >= nextRealMeow)
            {
                PlayRealMeow();
                nextRealMeow = Time.time + Random.Range(realMeowIntervalMin, realMeowIntervalMax);
            }

            yield return null;
        }

        ShowObjective("");

        // 커튼이 저절로 살짝 벌어지고, 창밖의 진짜 고양이가 보임
        if (curtainsToPart != null && curtainsToPart.Length > 0)
        {
            Log("커튼이 벌어짐 → 창밖의 진짜 고양이");
            yield return PartCurtains();

            if (realCatVisual != null)
            {
                Say(realCatSeenText);
                yield return new WaitForSeconds(realCatSeenHold);
            }
        }

        // ── ④ 정적 → 뒤에서 ──
        Log("도착 → 정적");

        if (scratchSound != null)
            scratchSound.Stop();

        if (realCatMeow != null)
            realCatMeow.Stop();

        // 정적: BGM도 사라짐
        if (tensionBgm != null && tensionBgm.isPlaying)
            StartCoroutine(FadeOutBgm());

        ShowObjective("");
        yield return new WaitForSeconds(2f);

        PlaceCatBehindPlayer();
        SetPitch(lastPitch);
        cat.ScriptedMeow();

        yield return new WaitForSeconds(1f);
        Say(behindText);

        float meowTimer = 0f;
        float lookTime = 0f;

        // 돌아볼 때까지 (고양이가 발밑이라 화면 아래로 벗어나도, 몸을 돌리면 인정)
        while (lookTime < 0.25f)
        {
            bool seen =
                IsFacing(cat.transform.position, turnAroundAngle) ||
                IsInView(cat.transform.position + Vector3.up * 0.2f, cat.transform);
            lookTime = seen ? lookTime + Time.deltaTime : 0f;

            meowTimer += Time.deltaTime;

            if (meowTimer >= behindMeowInterval)
            {
                meowTimer = 0f;
                cat.ScriptedMeow();
            }

            yield return null;
        }

        // ── ⑤ 점프스케어 → 암전 ──
        Log("돌아봄 → 점프스케어");

        playerController.enabled = false;
        ShowObjective("");

        if (jumpscare != null)
            yield return jumpscare.Play(jumpscareTime);

        yield return eyes.MoveEyes(1f, 0.05f);

        SetCatVisible(false);
        StopAllEndingSounds();

        yield return new WaitForSeconds(2f);

        // ── ⑥ 엔딩 글자 ──
        if (endingLines != null)
        {
            foreach (string line in endingLines)
            {
                if (string.IsNullOrEmpty(line))
                    continue;

                eyes.ShowCenterText(line);
                yield return new WaitForSeconds(lineDuration);
                eyes.HideCenterText();
                yield return new WaitForSeconds(0.8f);
            }
        }

        if (!string.IsNullOrEmpty(endText))
            eyes.ShowCenterText(endText);

        IsFinished = true;
        Log("END");
    }

    // ── 도우미 ──────────────────

    bool ReachedRealCat()
    {
        if (realCatPoint == null)
            return true;

        Vector3 a = player.position;
        Vector3 b = realCatPoint.position;
        a.y = 0f;
        b.y = 0f;

        return Vector3.Distance(a, b) <= reachDistance;
    }

    IEnumerator PartCurtains()
    {
        float[] from = new float[curtainsToPart.Length];

        for (int i = 0; i < curtainsToPart.Length; i++)
            from[i] = curtainsToPart[i] != null ? curtainsToPart[i].openAmount : 0f;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, curtainPartTime);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            for (int i = 0; i < curtainsToPart.Length; i++)
            {
                if (curtainsToPart[i] != null)
                    curtainsToPart[i].SetOpen(Mathf.Lerp(from[i], curtainPartAmount, t));
            }

            yield return null;
        }
    }

    void PlayRealMeow()
    {
        if (realCatMeow == null)
            return;

        if (realCatMeowClips != null && realCatMeowClips.Length > 0)
        {
            AudioClip clip = realCatMeowClips[Random.Range(0, realCatMeowClips.Length)];

            if (clip != null)
                realCatMeow.clip = clip;
        }

        realCatMeow.pitch = Random.Range(0.95f, 1.08f);
        realCatMeow.Play();
    }

    // 플레이어 바로 뒤(안 보이는 곳)에 '고양이'를 옮김
    void PlaceCatBehindPlayer()
    {
        Vector3 back = -playerCamera.transform.forward;
        back.y = 0f;

        if (back.sqrMagnitude < 0.001f)
            back = -player.forward;

        back.y = 0f;
        back.Normalize();

        // 바로 뒤 → 조금 가까이 → 비스듬히 뒤 순서로, NavMesh 위에 놓을 수 있는 자리를 찾음
        Vector3 right = Vector3.Cross(Vector3.up, back);
        Vector3[] candidates =
        {
            back * behindDistance,
            back * behindDistance * 0.7f,
            (back + right * 0.5f).normalized * behindDistance,
            (back - right * 0.5f).normalized * behindDistance,
            back * behindDistance * 1.5f,
            back * 0.6f
        };

        Vector3 target = player.position + candidates[0];
        bool found = false;

        foreach (Vector3 offset in candidates)
        {
            Vector3 p = player.position + offset;

            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 0.6f, NavMesh.AllAreas))
            {
                target = hit.position;
                found = true;
                break;
            }
        }

        if (!found)
            Debug.LogWarning("[NightEnding] 플레이어 뒤에서 NavMesh 자리를 못 찾음 → 그냥 그 위치에 둠");

        if (behindPoint == null)
            behindPoint = new GameObject("FakeCatBehindPoint").transform;

        behindPoint.position = target;

        Vector3 toPlayer = player.position - target;
        toPlayer.y = 0f;

        if (toPlayer.sqrMagnitude > 0.001f)
            behindPoint.rotation = Quaternion.LookRotation(toPlayer);

        cat.ScriptedWarpTo(behindPoint);

        // ScriptedWarpTo가 못 옮겼으면 (에이전트가 NavMesh 밖 등) 직접 옮김
        Vector3 flatCat = cat.transform.position;
        Vector3 flatTarget = target;
        flatCat.y = 0f;
        flatTarget.y = 0f;

        if (Vector3.Distance(flatCat, flatTarget) > 0.2f)
        {
            NavMeshAgent agent = cat.GetComponent<NavMeshAgent>();

            if (agent != null && agent.enabled)
            {
                agent.enabled = false;
                cat.transform.SetPositionAndRotation(target, behindPoint.rotation);
                agent.enabled = true;
            }
            else
            {
                cat.transform.SetPositionAndRotation(target, behindPoint.rotation);
            }

            Debug.LogWarning("[NightEnding] 순간이동이 안 돼서 직접 옮김");
        }

        SetCatVisible(true);
        cat.ScriptedSit(true);
        cat.ScriptedLookAt(playerCamera.transform);

        Log("'고양이'가 바로 뒤에 " + cat.transform.position +
            " (플레이어 " + player.position + ")");
    }

    IEnumerator FadeOutBgm()
    {
        float start = tensionBgm.volume;
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, bgmFadeOutTime);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            tensionBgm.volume = Mathf.Lerp(start, 0f, elapsed / duration);
            yield return null;
        }

        tensionBgm.Stop();
        tensionBgm.volume = start;
    }

    void SetPitch(float pitch)
    {
        if (catHeadLook != null)
            catHeadLook.pitchScale = pitch;
    }

    void SetCatVisible(bool visible)
    {
        if (catRenderers == null)
            return;

        foreach (Renderer r in catRenderers)
        {
            if (r != null)
                r.enabled = visible;
        }
    }

    void StopAllEndingSounds()
    {
        if (realCatMeow != null)
            realCatMeow.Stop();

        if (scratchSound != null)
            scratchSound.Stop();

        if (stopOnBlackout == null)
            return;

        foreach (AudioSource source in stopOnBlackout)
        {
            if (source != null)
                source.Stop();
        }
    }

    // 위아래는 무시하고, 몸(카메라)이 그쪽을 향하고 있는지
    bool IsFacing(Vector3 worldPoint, float maxAngle)
    {
        Vector3 forward = playerCamera.transform.forward;
        Vector3 toTarget = worldPoint - playerCamera.transform.position;
        forward.y = 0f;
        toTarget.y = 0f;

        if (forward.sqrMagnitude < 0.001f || toTarget.sqrMagnitude < 0.001f)
            return false;

        return Vector3.Angle(forward, toTarget) <= maxAngle;
    }

    bool IsInView(Vector3 worldPoint, Transform ignoreRoot)
    {
        Vector3 viewport = playerCamera.WorldToViewportPoint(worldPoint);

        bool onScreen =
            viewport.z > 0f &&
            viewport.x > 0.15f && viewport.x < 0.85f &&
            viewport.y > 0.05f && viewport.y < 0.95f;

        if (!onScreen)
            return false;

        Vector3 from = playerCamera.transform.position;
        Vector3 toTarget = worldPoint - from;
        float distance = toTarget.magnitude;

        if (distance <= 0.35f)
            return true;

        RaycastHit[] hits = Physics.RaycastAll(
            from, toTarget.normalized, distance - 0.3f,
            ~0, QueryTriggerInteraction.Ignore);

        foreach (RaycastHit h in hits)
        {
            if (ignoreRoot != null && h.transform.IsChildOf(ignoreRoot))
                continue;

            if (h.transform.IsChildOf(player))
                continue;

            return false;
        }

        return true;
    }

    // 혼잣말/대사는 화면 가운데에 (퀘스트 칸이 아니라)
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
            Debug.Log("[NightEnding] " + message);
    }

    // 테스트용: 플레이 중 ⋮ 메뉴에서 바로 결말 시작 (밤 이변을 건너뜀)
    [ContextMenu("Test Start Ending")]
    void TestStartEnding()
    {
        if (Application.isPlaying && !started)
        {
            started = true;
            StartCoroutine(EndingFlow());
        }
    }
}