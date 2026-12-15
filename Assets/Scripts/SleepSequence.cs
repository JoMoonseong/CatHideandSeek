using System.Collections;
using UnityEngine;

// 낮 숨바꼭질이 끝난 뒤의 흐름
// 1. 목표 "침대에서 쉬자" → 침대 근처에서 버튼 "눕기"
// 2. 누운 시점으로 카메라 이동 → 눈이 천천히 감김 → 깜깜할 때 몰래 밤으로 → "새벽 3시 12분"
// 3. 고양이 울음 + 숨소리 + 화면이 눌리듯 흔들림 → 눈을 깜빡이며 뜸 → 고양이를 바라봄 (컷신, 조작 불가)
// 4. 일어남 → 목표 표시 → 밤 숨바꼭질 시작
public class SleepSequence : MonoBehaviour
{
    [Header("References")]
    public CatHideAndSeek catHideAndSeek;
    public CatMovement cat;
    public PlayerController playerController;
    [Tooltip("Player 오브젝트 (CharacterController가 붙은 것)")]
    public Transform player;
    public Camera playerCamera;
    public EyeCloseController eyes;
    public DayNightManager dayNightManager;
    public NightAtmosphere atmosphere;
    public QuestManager questManager;

    [Header("Disable (새 흐름과 겹치는 예전 스크립트)")]
    [Tooltip("DayToNightTrigger, NightSequence 등을 넣으면 시작할 때 자동으로 꺼짐")]
    public Behaviour[] disableOnStart;

    [Header("Bed")]
    [Tooltip("침대 옆 바닥. 이 근처에 오면 '눕기' 버튼이 뜸")]
    public Transform bedPoint;
    public float sleepDistance = 1.8f;
    [Tooltip("누웠을 때 카메라 위치/방향 (베개 위, 천장이나 옆을 보게)")]
    public Transform lieDownView;
    [Tooltip("일어났을 때 플레이어가 설 자리 (침대 옆 바닥, 파란 화살표 = 바라볼 방향)")]
    public Transform standUpPoint;

    [Header("Sleep")]
    public float lieDownMoveTime = 1.5f;
    public float closeEyesTime = 2.5f;
    [Tooltip("눈을 감고 깜깜한 채로 있는 시간 (이동안 밤으로 바뀜)")]
    public float blackHold = 5f;
    public string timeText = "새벽 3시 12분";
    public float timeTextDuration = 2.5f;
    [Tooltip("깨어났을 때 켜져 있을 조명 번호 (NightAtmosphere Lamps). 나머지는 꺼짐")]
    public int[] lampsOnAtWake = { 2 };

    [Header("Wake")]
    [Tooltip("깨어났을 때 고양이가 앉아 있을 자리 (침대 옆 바닥, 파란 화살표가 침대 쪽)")]
    public Transform catWakeSpot;
    [Tooltip("선택: 무거운 숨소리 (2D 소리, Loop)")]
    public AudioSource breathingSound;
    [Tooltip("선택: 심장 소리 (2D 소리, Loop)")]
    public AudioSource heartbeatSound;
    [Tooltip("선택: 침대에 누울 때 소리 (이불 부스럭, 매트리스 삐걱)")]
    public AudioSource lieDownSound;
    [Tooltip("선택: 새벽 시간 자막이 뜰 때 소리 (시계 째깍째깍)")]
    public AudioSource clockSound;
    [Tooltip("시계 소리를 자막이 사라질 때 같이 멈출지 (긴 소리일 때)")]
    public bool stopClockWithText = true;
    [Tooltip("화면이 눌리듯 흔들리는 세기 (도)")]
    public float shakeAmount = 0.8f;
    public float lookAtCatTime = 2.2f;
    public float stareHold = 2.5f;
    public float standUpTime = 1.2f;

    [Header("Texts")]
    public string bedObjective = "피곤하다... 침대에서 좀 쉬자";
    public string wakeObjective = "...고양이가 놀자고 깨운 건가?";
    [Tooltip("{0} = 찾은 횟수, {1} = 목표 횟수")]
    public string nightFindText = "고양이 찾기 ({0}/{1})";
    public float nightStartDelay = 3f;
    [Tooltip("깨어난 뒤 고양이에게 이 거리까지 다가가면 밤 숨바꼭질 시작")]
    public float nightStartDistance = 1.6f;
    [Tooltip("다가오기를 기다리는 동안 고양이가 우는 간격 (초)")]
    public float waitMeowInterval = 5f;
    public string approachObjective = "고양이가 놀자고 조른다... 다가가 보자";

    private bool sleepAvailable;

    [Header("Evening (선택)")]
    [Tooltip("체크하면 낮 숨바꼭질 후 바로 잘 수 없고, EveningSequence가 끝나야 잘 수 있음")]
    public bool waitForEvening = false;
    private bool sleeping;

    // 연출 중 카메라 제어 (흔들림을 위에 얹기 위해 기준값을 따로 둠)
    private bool controllingCamera;
    private Vector3 cameraBasePosition;
    private Quaternion cameraBaseRotation;
    private float currentShake;

    public bool IsSleeping => sleeping;

    void Start()
    {
        if (disableOnStart != null)
        {
            foreach (Behaviour behaviour in disableOnStart)
            {
                if (behaviour != null)
                    behaviour.enabled = false;
            }
        }

        if (catHideAndSeek == null || cat == null || playerController == null ||
            player == null || playerCamera == null || eyes == null ||
            dayNightManager == null || bedPoint == null || lieDownView == null)
        {
            Debug.LogError(
                "SleepSequence: References와 Bed 항목(Bed Point, Lie Down View)을 연결해 줘!"
            );
            enabled = false;
            return;
        }

        catHideAndSeek.onDayRoundsComplete.AddListener(OnDayRoundsComplete);
        catHideAndSeek.onCatFound.AddListener(OnCatFound);
    }

    void OnDestroy()
    {
        if (catHideAndSeek != null)
        {
            catHideAndSeek.onDayRoundsComplete.RemoveListener(OnDayRoundsComplete);
            catHideAndSeek.onCatFound.RemoveListener(OnCatFound);
        }
    }

    void LateUpdate()
    {
        if (!controllingCamera)
            return;

        // 기준 위치/방향 + 미세한 흔들림
        Quaternion shake = Quaternion.identity;

        if (currentShake > 0.001f)
        {
            float t = Time.time;
            shake = Quaternion.Euler(
                (Mathf.PerlinNoise(t * 1.3f, 0f) - 0.5f) * 2f * currentShake,
                (Mathf.PerlinNoise(0f, t * 1.1f) - 0.5f) * 2f * currentShake,
                (Mathf.PerlinNoise(t * 0.7f, t * 0.7f) - 0.5f) * 2f * currentShake * 0.5f
            );
        }

        playerCamera.transform.SetPositionAndRotation(
            cameraBasePosition,
            cameraBaseRotation * shake
        );
    }

    // ── 1. 침대로 가기 ──────────────────

    void OnDayRoundsComplete()
    {
        if (waitForEvening)
            return;

        StartCoroutine(EnableSleepWhenReady());
    }

    // 저녁 장면(EveningSequence)이 끝나면 호출
    public void EnableSleep()
    {
        sleepAvailable = true;
        ShowObjective(bedObjective);
        Debug.Log("[SleepSequence] 침대에서 잘 수 있음");
    }

    IEnumerator EnableSleepWhenReady()
    {
        // 살펴보기에서 돌아와 조작이 가능해진 뒤
        float active = 0f;

        while (active < 1.5f)
        {
            active = playerController.enabled ? active + Time.deltaTime : 0f;
            yield return null;
        }

        sleepAvailable = true;
        ShowObjective(bedObjective);
        Debug.Log("[SleepSequence] 침대에서 잘 수 있음");
    }

    // InteractionManager가 '눕기' 버튼 표시 여부를 물어봄
    public bool CanSleep()
    {
        if (!sleepAvailable || sleeping)
            return false;

        // 숨바꼭질 눈 감기 연출 중이면 안 됨 (눈꺼풀이 겹침)
        if (eyes != null && eyes.IsBusy)
            return false;

        Vector3 a = player.position;
        Vector3 b = bedPoint.position;
        a.y = 0f;
        b.y = 0f;

        return Vector3.Distance(a, b) <= sleepDistance;
    }

    public void StartSleep()
    {
        if (!CanSleep())
            return;

        StartCoroutine(SleepFlow());
    }

    // ── 2~4. 잠들기 → 깨어나기 → 밤 숨바꼭질 ──────────────────

    IEnumerator SleepFlow()
    {
        sleeping = true;
        sleepAvailable = false;

        Transform cameraTransform = playerCamera.transform;
        Vector3 originalLocalPosition = cameraTransform.localPosition;
        Quaternion originalLocalRotation = cameraTransform.localRotation;

        playerController.enabled = false;
        ShowObjective("");

        cameraBasePosition = cameraTransform.position;
        cameraBaseRotation = cameraTransform.rotation;
        currentShake = 0f;
        controllingCamera = true;

        // 2-1. 누운 시점으로
        if (lieDownSound != null)
            lieDownSound.Play();

        yield return MoveCamera(lieDownView.position, lieDownView.rotation, lieDownMoveTime);

        // 2-2. 천천히 눈 감기
        yield return eyes.MoveEyes(1f, closeEyesTime);

        // 2-3. 깜깜할 때 몰래 밤으로 + 고양이 배치
        float originalSpeed = dayNightManager.transitionSpeed;
        dayNightManager.transitionSpeed = 20f;

        // 잠든 사이에는 조명이 '딸깍딸깍' 켜지지 않게 하고, 깨어날 때 직접 정함
        if (atmosphere != null)
            atmosphere.autoLampsOnNight = false;

        dayNightManager.SetNight();

        cat.BeginScripted();

        if (catWakeSpot != null)
            cat.ScriptedWarpTo(catWakeSpot);

        cat.ScriptedSit(true);

        // 깜깜할 때 고양이 몸을 침대(내 얼굴) 쪽으로 돌려 두고, 처음부터 나를 바라보게
        Vector3 toBed = lieDownView.position - cat.transform.position;
        toBed.y = 0f;

        if (toBed.sqrMagnitude > 0.001f)
            cat.transform.rotation = Quaternion.LookRotation(toBed);

        cat.ScriptedLookAt(cameraTransform);

        yield return new WaitForSeconds(0.8f);
        eyes.ShowCenterText(timeText);

        if (clockSound != null)
            clockSound.Play();

        yield return new WaitForSeconds(timeTextDuration);
        eyes.HideCenterText();

        if (clockSound != null && stopClockWithText)
            clockSound.Stop();

        // 조명이 다 켜질 때까지 기다린 뒤, 깨어날 때 켜져 있을 조명만 남김
        yield return new WaitForSeconds(Mathf.Max(0f, blackHold - timeTextDuration - 0.8f));
        dayNightManager.transitionSpeed = originalSpeed;
        ApplyWakeLamps();

        // 3-1. 어둠 속: 숨소리, 심장 소리, 고양이 울음
        PlayLoop(breathingSound);
        PlayLoop(heartbeatSound);
        currentShake = shakeAmount;

        yield return new WaitForSeconds(1.2f);
        cat.ScriptedMeow();
        yield return new WaitForSeconds(1.5f);

        // 3-2. 힘겹게 눈 뜨기 (실눈 → 다시 감김 → 반쯤 → 깜빡 → 뜸)
        yield return eyes.MoveEyes(0.75f, 0.9f);
        yield return new WaitForSeconds(0.6f);
        yield return eyes.MoveEyes(1f, 0.35f);
        cat.ScriptedMeow();
        yield return new WaitForSeconds(0.8f);
        yield return eyes.MoveEyes(0.45f, 0.7f);
        yield return eyes.MoveEyes(0.8f, 0.15f);
        yield return eyes.MoveEyes(0f, 1.0f);

        // 3-3. 천천히 고개를 돌려 고양이를 봄
        Vector3 catHead = cat.transform.position + Vector3.up * 0.25f;
        Quaternion lookAtCat = Quaternion.LookRotation(catHead - cameraBasePosition);

        StartCoroutine(FadeShake(lookAtCatTime + stareHold));
        yield return RotateCamera(lookAtCat, lookAtCatTime);

        // 고양이가 빤히 쳐다봄
        cat.ScriptedLookAt(cameraTransform);
        yield return new WaitForSeconds(0.6f);
        cat.ScriptedMeow();
        yield return new WaitForSeconds(stareHold);

        StopLoop(breathingSound);
        StopLoop(heartbeatSound);

        // 4-1. 일어나기 (고양이는 앉은 채로 계속 바라봄)

        if (standUpPoint != null)
            TeleportPlayer(standUpPoint);

        Vector3 standPosition = player.TransformPoint(originalLocalPosition);
        Quaternion standRotation = player.rotation * originalLocalRotation;
        yield return MoveCamera(standPosition, standRotation, standUpTime);

        controllingCamera = false;
        currentShake = 0f;
        cameraTransform.localPosition = originalLocalPosition;
        cameraTransform.localRotation = originalLocalRotation;

        playerController.SyncCameraPitch();
        playerController.enabled = true;
        sleeping = false;

        cat.ScriptedLookAt(playerCamera.transform);
        Say(wakeObjective);

        yield return new WaitForSeconds(nightStartDelay);
        ShowObjective(approachObjective);

        // 4-2. 플레이어가 고양이에게 다가갈 때까지 기다림 (가끔 야옹)
        float meowTimer = 0f;

        while (true)
        {
            Vector3 a = player.position;
            Vector3 b = cat.transform.position;
            a.y = 0f;
            b.y = 0f;

            if (Vector3.Distance(a, b) <= nightStartDistance && playerController.enabled)
                break;

            // 내가 움직이면 고양이가 앉은 채로 천천히 몸을 돌려 계속 나를 봄
            cat.ScriptedFace(player.position);

            meowTimer += Time.deltaTime;

            if (meowTimer >= waitMeowInterval)
            {
                meowTimer = 0f;
                cat.ScriptedMeow();
            }

            yield return null;
        }

        // 다가가면 고양이가 반갑게 울고 → 숨바꼭질 시작
        cat.ScriptedMeow();
        yield return new WaitForSeconds(1.2f);

        cat.ScriptedSit(false);
        cat.ScriptedLookRelease();
        cat.EndScripted();

        // 4-3. 밤 숨바꼭질 시작 (낮과 똑같이 눈 감고 숫자 세기)
        ShowObjective(string.Format(nightFindText, 0, catHideAndSeek.nightRounds));
        catHideAndSeek.BeginNightRounds();
    }

    void OnCatFound(int count)
    {
        if (catHideAndSeek != null && catHideAndSeek.IsNightPhase)
            ShowObjective(string.Format(nightFindText, count, catHideAndSeek.nightRounds));
    }

    // ── 도우미 ──────────────────

    IEnumerator MoveCamera(Vector3 toPosition, Quaternion toRotation, float duration)
    {
        Vector3 fromPosition = cameraBasePosition;
        Quaternion fromRotation = cameraBaseRotation;
        float elapsed = 0f;
        duration = Mathf.Max(0.01f, duration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            cameraBasePosition = Vector3.Lerp(fromPosition, toPosition, t);
            cameraBaseRotation = Quaternion.Slerp(fromRotation, toRotation, t);
            yield return null;
        }

        cameraBasePosition = toPosition;
        cameraBaseRotation = toRotation;
    }

    IEnumerator RotateCamera(Quaternion toRotation, float duration)
    {
        yield return MoveCamera(cameraBasePosition, toRotation, duration);
    }

    IEnumerator FadeShake(float duration)
    {
        float start = currentShake;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            currentShake = Mathf.Lerp(start, 0f, elapsed / duration);
            yield return null;
        }

        currentShake = 0f;
    }

    void ApplyWakeLamps()
    {
        if (atmosphere == null)
            return;

        atmosphere.StopRandomFlicker();

        for (int i = 0; i < atmosphere.LampCount; i++)
        {
            bool keepOn = false;

            if (lampsOnAtWake != null)
            {
                foreach (int index in lampsOnAtWake)
                {
                    if (index == i)
                        keepOn = true;
                }
            }

            atmosphere.SetLamp(i, keepOn, true, false);
        }
    }

    void TeleportPlayer(Transform target)
    {
        CharacterController controller = player.GetComponent<CharacterController>();

        if (controller != null)
            controller.enabled = false;

        player.SetPositionAndRotation(
            target.position,
            Quaternion.Euler(0f, target.eulerAngles.y, 0f)
        );

        if (controller != null)
            controller.enabled = true;
    }

    void PlayLoop(AudioSource source)
    {
        if (source == null)
            return;

        source.loop = true;
        source.Play();
    }

    void StopLoop(AudioSource source)
    {
        if (source != null)
            source.Stop();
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

    // 테스트용: Play 중 ⋮ 메뉴에서 바로 "잘 수 있음" 상태로
    [ContextMenu("Test Enable Sleep")]
    void TestEnableSleep()
    {
        if (Application.isPlaying)
        {
            sleepAvailable = true;
            ShowObjective(bedObjective);
        }
    }
}