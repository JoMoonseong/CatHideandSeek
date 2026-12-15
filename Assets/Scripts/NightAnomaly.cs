using System.Collections;
using UnityEngine;

// 밤 숨바꼭질(1판)의 이변 흐름
// 1. 눈 감고 숫자 세기 → 고양이가 진짜 장소(B)에 숨음
// 2. 살펴보기 버튼은 엉뚱한 장소(A)에만 뜸 → 살펴보면 비어 있음
// 3. 돌아오면 B 쪽에서 야옹 → 이제 B를 살펴볼 수 있음
//    (가는 길에 거울 귀신, 책상 불이 몰래 꺼짐)
// 4. B를 살펴보면 고양이 대신 창백한 얼굴 → 불이 깜빡이며 사라지고 고양이가 튀어나와 도망
// 5. 돌아오면 불이 하나씩 꺼지고 고양이가 겁먹고 달려옴 → 끝 (결말 연결 대기)
public class NightAnomaly : MonoBehaviour
{
    // 장소마다 다른 귀신 모습 (예: 틈이 좁은 소파 밑은 눈만)
    [System.Serializable]
    public class GhostSpotSetting
    {
        [Tooltip("CatHideAndSeek의 Hide Spots에 넣은 그 장소")]
        public Transform hideSpot;
        [Tooltip("이 장소에서 쓸 이미지 (비우면 기본 얼굴)")]
        public Sprite sprite;
        [Tooltip("바닥에서 높이")]
        public float height = 0.06f;
        [Tooltip("기본 크기에 곱할 배율")]
        public float scale = 1f;
    }

    public enum Phase
    {
        Waiting,     // 아직 밤 숨바꼭질 전
        Hiding,      // 눈 감고 숫자 세는 중
        DecoyPeek,   // 엉뚱한 곳(A)만 살펴볼 수 있음
        AfterEmpty,  // 빈 곳을 본 직후
        RealPeek,    // 진짜 장소(B)를 살펴볼 수 있음
        GhostReveal, // 귀신 등장
        Aftermath,   // 불이 꺼짐
        Done
    }

    [Header("References")]
    public CatHideAndSeek hideAndSeek;
    public CatMovement cat;
    public PlayerController playerController;
    public Transform player;
    public Camera playerCamera;
    public EyeCloseController eyes;
    public NightAtmosphere atmosphere;
    public QuestManager questManager;
    [Tooltip("선택: 창밖을 스쳐 지나가는 형체")]
    public WindowPasser windowPasser;
    [Tooltip("귀신을 보면 놀라서 자동으로 '돌아가기' (살펴보기에서 빠져나옴)")]
    public FurniturePeek furniturePeek;
    public bool autoReturnOnGhost = true;

    [Header("Ghost Under Furniture")]
    [Tooltip("창백한 얼굴 (SpriteRenderer). 처음엔 꺼 두기")]
    public SpriteRenderer peekGhost;
    [Tooltip("숨는 자리 바닥에서 얼굴 높이")]
    public float ghostHeight = 0.18f;
    [Tooltip("얼굴이 보이는 시간")]
    public float ghostShowTime = 0.6f;
    [Tooltip("선택: 얼굴을 본 직후 화면 전체에 튀어나오는 점프스케어")]
    public JumpscareOverlay jumpscare;
    [Tooltip("점프스케어가 보이는 시간")]
    public float jumpscareTime = 0.45f;
    [Tooltip("얼굴이 보이는 동안 카메라 쪽으로 다가오는 거리 (0 = 가만히)")]
    public float ghostApproach = 0.15f;
    [Tooltip("깜빡일 때 눈을 감고 있는 시간 (아주 짧게)")]
    public float flinchTime = 0.08f;
    [Tooltip("얼굴이 보이는 동안 불도 깜빡일지")]
    public bool flickerOnGhost = false;
    [Tooltip("얼굴이 뜨는 순간 모든 불이 꺼지고, 깜빡인 뒤 다시 켜짐")]
    public bool blackoutOnGhost = true;
    [Tooltip("선택: 불이 한꺼번에 나갈 때 소리 (전기 '팟')")]
    public AudioSource blackoutSound;
    [Tooltip("선택: 얼굴이 보일 때 소리")]
    public AudioSource ghostSound;
    [Tooltip("장소마다 다른 귀신 (없으면 모든 곳에서 기본 얼굴)")]
    public GhostSpotSetting[] spotSettings;

    [Header("Sneaky Lamp")]
    [Tooltip("몰래 꺼질 조명 번호 (NightAtmosphere Lamps)")]
    public int sneakyOffLamp = 1;
    [Tooltip("야옹 소리를 들은 뒤 최소 이 시간이 지나야 꺼짐")]
    public float sneakyDelay = 8f;
    public float notLookingTime = 1.5f;
    [Tooltip("선택: '딸깍' 소리 (책상 조명 근처 3D AudioSource)")]
    public AudioSource sneakyOffSound;
    [Tooltip("벽/가구에 가려지면 '안 보고 있음'으로 판단할 레이어")]
    public LayerMask occlusionMask = ~0;

    [Header("Aftermath")]
    [Tooltip("귀신을 본 뒤 꺼질 조명 순서 (먼 곳 → 가까운 곳)")]
    public int[] lightsOutOrder = { 2, 1 };
    public float lightsOutInterval = 2.2f;
    [Tooltip("고양이가 겁먹고 달려올 자리 (NightPoints의 CatFleeSpot)")]
    public Transform catFleeSpot;

    [Header("Tension BGM")]
    [Tooltip("불이 꺼지기 시작할 때 나오는 긴장 BGM (2D, Play On Awake 끔). Loop는 Audio Source 설정 그대로 따름")]
    public AudioSource tensionBgm;
    [Tooltip("BGM이 서서히 커지는 시간. 곡 자체가 조용히 시작해서 고조되면 0")]
    public float bgmFadeInTime = 0f;
    [Range(0f, 1f)] public float bgmVolume = 0.7f;

    [Header("Approach (다가오는 무언가)")]
    [Tooltip("발소리가 시작되는 방 구석 어두운 곳")]
    public Transform approachStart;
    [Tooltip("발소리 AudioSource (3D, Loop 끔). 스크립트가 위치를 옮김")]
    public AudioSource footstepSource;
    [Tooltip("선택: 발소리 여러 개 (비우면 Footstep Source의 소리)")]
    public AudioClip[] footstepClips;
    [Tooltip("불 하나 꺼질 때마다 몇 걸음")]
    public int stepsPerLamp = 2;
    public float stepInterval = 1.1f;
    [Tooltip("마지막 걸음이 플레이어에게서 얼마나 떨어진 곳인지 (m)")]
    public float finalStepDistance = 0.8f;
    [Tooltip("고양이 하악질 소리 (Cat 근처 3D AudioSource)")]
    public AudioSource catHissSound;
    [Tooltip("심장 소리 (2D, Loop). 점점 크고 빨라짐")]
    public AudioSource heartbeatSource;
    public float heartbeatStartVolume = 0.25f;
    public float heartbeatEndVolume = 1f;
    public float heartbeatStartPitch = 1f;
    public float heartbeatEndPitch = 1.5f;

    [Header("Texts")]
    public string emptyText = "...없다? 분명 여기 숨었는데";
    public string meowHintText = "다른 곳에서 소리가 났다";
    public string sneakyText = "...방금 무슨 소리가?";
    public string ghostSeenText = "뭐지?!";
    public string darknessText = "무언가가... 다가오고 있다";
    public string endText = "";

    [Header("Debug")]
    public bool logSteps = true;

    private Phase phase = Phase.Waiting;
    private Transform decoySpot;
    private Renderer[] catRenderers;
    private bool catRelocated;
    private Transform lookPoint;
    private Sprite defaultGhostSprite;
    private Vector3 defaultGhostScale = Vector3.one;

    public Phase CurrentPhase => phase;

    void Start()
    {
        if (hideAndSeek == null || cat == null || playerController == null ||
            player == null || playerCamera == null)
        {
            Debug.LogError("NightAnomaly: References를 연결해 줘!");
            enabled = false;
            return;
        }

        catRenderers = cat.GetComponentsInChildren<Renderer>(true);

        if (peekGhost != null)
        {
            defaultGhostSprite = peekGhost.sprite;
            defaultGhostScale = peekGhost.transform.localScale;
            peekGhost.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        switch (phase)
        {
            case Phase.Waiting:
                if (hideAndSeek.IsNightPhase)
                {
                    phase = Phase.Hiding;
                    Log("밤 숨바꼭질 시작 → 고양이가 숨는 중");
                }
                break;

            case Phase.Hiding:
                // 고양이가 숨으면 바로 안 보이게 (밤에 가구 밑에 있는 건 고양이가 아님)
                if (hideAndSeek.RealIsCatHiddenAt(hideAndSeek.CurrentHideSpot))
                    SetCatVisible(false);

                // 고양이가 진짜로 숨었고 눈을 다 떴으면 → 엉뚱한 곳만 살펴볼 수 있게
                if (!IsEyesBusy() &&
                    hideAndSeek.RealIsCatHiddenAt(hideAndSeek.CurrentHideSpot))
                {
                    decoySpot = PickDecoySpot();

                    if (decoySpot == null)
                    {
                        // 다른 장소가 없으면 바로 진짜 장소로
                        phase = Phase.RealPeek;
                        Log("가짜 장소가 없어서 바로 진짜 장소로");
                    }
                    else
                    {
                        phase = Phase.DecoyPeek;
                        Log("살펴보기 가능: 가짜 장소 " + decoySpot.name +
                            " (고양이는 " + hideAndSeek.CurrentHideSpot.name + ")");
                    }
                }
                break;

            case Phase.GhostReveal:
                FaceGhostToCamera();
                break;
        }
    }

    // ── CatHideAndSeek가 물어봄 ──────────────────

    // 이 장소를 살펴볼 수 있는지
    public bool IsPeekableAt(Transform spot)
    {
        switch (phase)
        {
            case Phase.Hiding:
                return hideAndSeek.RealIsCatHiddenAt(spot);

            case Phase.DecoyPeek:
                return spot != null && spot == decoySpot;

            case Phase.RealPeek:
                return hideAndSeek.RealIsCatHiddenAt(spot);

            default:
                return false;
        }
    }

    // 플레이어가 살펴보기를 마쳤을 때 (카메라가 가구 아래에 도착)
    public bool HandlePeek(Transform spot)
    {
        if (phase == Phase.DecoyPeek && spot == decoySpot)
        {
            phase = Phase.AfterEmpty;
            StartCoroutine(AfterEmptyPeek());
            return false;
        }

        if (phase == Phase.RealPeek && hideAndSeek.RealIsCatHiddenAt(spot))
        {
            phase = Phase.GhostReveal;
            StartCoroutine(GhostRevealFlow(spot));
            return true;
        }

        return false;
    }

    // ── 흐름 ──────────────────

    IEnumerator AfterEmptyPeek()
    {
        Log("빈 곳을 살펴봄");
        Say(emptyText);

        // 플레이어가 '돌아가기'로 돌아온 뒤
        yield return WaitForControl(1.2f);

        // 진짜 장소에서 야옹 (두 번)
        cat.ScriptedMeow();
        yield return new WaitForSeconds(2.2f);
        cat.ScriptedMeow();

        Say(meowHintText);
        phase = Phase.RealPeek;
        Log("이제 진짜 장소를 살펴볼 수 있음");

        if (windowPasser != null)
            windowPasser.Arm();

        StartCoroutine(SneakyLampFlow());
    }

    IEnumerator SneakyLampFlow()
    {
        if (atmosphere == null)
            yield break;

        yield return new WaitForSeconds(sneakyDelay);

        Transform lampPoint = atmosphere.GetLampTransform(sneakyOffLamp);

        if (lampPoint == null || !atmosphere.IsLampOn(sneakyOffLamp))
            yield break;

        Transform lampRoot = lampPoint.parent != null ? lampPoint.parent : lampPoint;
        float notLooking = 0f;

        // 플레이어가 그 조명을 안 보고 있고, 조작 중일 때만
        while (phase == Phase.RealPeek && notLooking < notLookingTime)
        {
            bool canSneak = playerController.enabled && !IsInView(lampPoint.position, lampRoot);
            notLooking = canSneak ? notLooking + Time.deltaTime : 0f;
            yield return null;
        }

        if (phase != Phase.RealPeek)
            yield break;

        atmosphere.SetLamp(sneakyOffLamp, false, true, false);

        if (sneakyOffSound != null)
            sneakyOffSound.Play();

        Log("책상 조명이 몰래 꺼짐");

        yield return new WaitForSeconds(0.8f);

        if (phase == Phase.RealPeek)
            Say(sneakyText);
    }

    IEnumerator GhostRevealFlow(Transform spot)
    {
        Log("귀신 등장");

        // 고양이를 숨기고 그 자리에 얼굴
        SetCatVisible(false);

        if (peekGhost != null)
        {
            GhostSpotSetting setting = FindSpotSetting(spot);

            float height = ghostHeight;
            float scale = 1f;
            Sprite sprite = defaultGhostSprite;

            if (setting != null)
            {
                height = setting.height;
                scale = setting.scale;

                if (setting.sprite != null)
                    sprite = setting.sprite;
            }

            peekGhost.sprite = sprite;
            peekGhost.transform.localScale = defaultGhostScale * scale;
            peekGhost.transform.position = spot.position + Vector3.up * height;
            FaceGhostToCamera();
            peekGhost.gameObject.SetActive(true);
        }

        // 얼굴이 뜨는 순간 불이 전부 나감
        bool[] lampsWereOn = null;

        if (blackoutOnGhost && atmosphere != null)
        {
            lampsWereOn = new bool[atmosphere.LampCount];

            for (int i = 0; i < atmosphere.LampCount; i++)
            {
                lampsWereOn[i] = atmosphere.IsLampOn(i);

                if (lampsWereOn[i])
                    atmosphere.SetLamp(i, false, true, false);
            }

            if (blackoutSound != null)
                blackoutSound.Play();
        }

        if (ghostSound != null)
            ghostSound.Play();

        if (flickerOnGhost && !blackoutOnGhost)
            FlickerAllLamps();

        // 보이는 동안 카메라 쪽으로 천천히 다가옴 (마지막에 살짝 빨라짐)
        Vector3 ghostStart = peekGhost != null ? peekGhost.transform.position : Vector3.zero;
        float shown = 0f;

        while (shown < ghostShowTime)
        {
            shown += Time.deltaTime;

            if (peekGhost != null && ghostApproach > 0f)
            {
                float t = Mathf.Clamp01(shown / Mathf.Max(0.01f, ghostShowTime));
                Vector3 toCamera = playerCamera.transform.position - ghostStart;
                float maxMove = Mathf.Max(0f, toCamera.magnitude - 0.25f);
                float move = Mathf.Min(ghostApproach, maxMove) * t * t;

                peekGhost.transform.position = ghostStart + toCamera.normalized * move;
            }

            yield return null;
        }

        // 화면 전체로 확 튀어나옴
        if (jumpscare != null)
        {
            if (peekGhost != null)
                peekGhost.gameObject.SetActive(false);

            yield return jumpscare.Play(jumpscareTime);
        }

        // 놀라서 몸을 확 빼듯 자동으로 '돌아가기'
        StartCoroutine(AutoReturnFromPeek());

        if (catFleeSpot != null)
        {
            // 아주 짧게 깜빡 → 그 사이 귀신은 사라지고,
            // 고양이는 처음부터 다른 곳(CatFleeSpot)에 있었던 것처럼 보이게
            if (eyes != null)
                yield return eyes.MoveEyes(1f, 0.05f);

            if (peekGhost != null)
                peekGhost.gameObject.SetActive(false);

            cat.BeginScripted();
            cat.ScriptedWarpTo(catFleeSpot);
            SetCatVisible(true);
            cat.ScriptedSit(true);
            catRelocated = true;

            hideAndSeek.CountFoundSilently();

            yield return new WaitForSeconds(flinchTime);

            RestoreLamps(lampsWereOn);

            if (eyes != null)
                yield return eyes.MoveEyes(0f, 0.08f);

            // 눈을 떠 보면 불이 다시 켜져 있고, 그 자리는 비어 있음 → "뭐지?!"
            Say(ghostSeenText);

            yield return new WaitForSeconds(1.2f);

            cat.ScriptedLookAt(playerCamera.transform);
            cat.ScriptedMeow();
        }
        else
        {
            // CatFleeSpot이 없으면: 불이 깜빡이는 순간 사라지고 고양이가 튀어나감
            if (peekGhost != null)
                peekGhost.gameObject.SetActive(false);

            RestoreLamps(lampsWereOn);
            yield return new WaitForSeconds(0.35f);

            SetCatVisible(true);
            hideAndSeek.ForceFindCat();
            Say(ghostSeenText);
        }

        // 플레이어가 돌아온 뒤 어둠
        yield return WaitForControl(1.5f);
        yield return AftermathFlow();
    }

    IEnumerator AftermathFlow()
    {
        phase = Phase.Aftermath;
        Log("불이 하나씩 꺼짐 + 무언가가 다가옴");

        if (tensionBgm != null)
            StartCoroutine(FadeInBgm());

        yield return new WaitForSeconds(1.5f);
        Say(darknessText);

        if (catRelocated)
        {
            // 고양이는 어둠 속 '그것'이 오는 쪽을 봄
            if (approachStart != null)
            {
                cat.ScriptedLookAt(approachStart);
                cat.ScriptedFace(approachStart.position);
            }
            else
            {
                cat.ScriptedLookAt(playerCamera.transform);
                cat.ScriptedMeow();
            }
        }
        else if (catFleeSpot != null)
        {
            // 고양이가 겁먹고 플레이어 쪽으로 달려옴
            cat.BeginScripted();
            cat.ScriptedMoveTo(catFleeSpot, true);
        }

        // 꺼질 조명 목록 (지금 켜져 있는 것만)
        System.Collections.Generic.List<int> lamps = new System.Collections.Generic.List<int>();

        if (atmosphere != null && lightsOutOrder != null)
        {
            foreach (int index in lightsOutOrder)
            {
                if (atmosphere.IsLampOn(index))
                    lamps.Add(index);
            }
        }

        int totalSteps = Mathf.Max(1, lamps.Count * Mathf.Max(1, stepsPerLamp));
        int stepCount = 0;
        Vector3 stepPosition = approachStart != null ? approachStart.position : Vector3.zero;

        // 심장 소리 시작 (작게)
        if (heartbeatSource != null)
        {
            heartbeatSource.loop = true;
            heartbeatSource.volume = heartbeatStartVolume;
            heartbeatSource.pitch = heartbeatStartPitch;
            heartbeatSource.Play();
        }

        for (int i = 0; i < lamps.Count; i++)
        {
            atmosphere.SetLamp(lamps[i], false, true, true);

            // 첫 번째와 마지막에 고양이가 하악질
            if ((i == 0 || i == lamps.Count - 1) && catHissSound != null)
                catHissSound.Play();

            yield return new WaitForSeconds(0.7f);

            // 한 걸음씩 다가옴
            for (int step = 0; step < Mathf.Max(1, stepsPerLamp); step++)
            {
                stepCount++;
                float progress = (float)stepCount / totalSteps;

                if (approachStart != null)
                {
                    stepPosition = StepToward(progress);
                    PlayFootstep(stepPosition);

                    if (catRelocated)
                    {
                        cat.ScriptedFace(stepPosition);
                        UpdateLookPoint(stepPosition);
                    }
                }

                UpdateHeartbeat(progress);
                yield return new WaitForSeconds(stepInterval * Mathf.Lerp(1f, 0.75f, progress));
            }

            yield return new WaitForSeconds(Mathf.Max(0f, lightsOutInterval - 0.7f));
        }

        // 마지막: 바로 옆에서 '쿵' → 정적
        if (approachStart != null)
        {
            yield return new WaitForSeconds(0.6f);
            PlayFootstep(StepToward(1f, true));
        }

        UpdateHeartbeat(1f);
        yield return new WaitForSeconds(1.2f);

        if (heartbeatSource != null)
            heartbeatSource.Stop();

        phase = Phase.Done;
        ShowObjective(endText);
        Log("밤 이변 끝 → 결말");
    }

    // 다가오는 위치 계산 (시작점 → 플레이어 근처)
    Vector3 StepToward(float progress, bool final = false)
    {
        Vector3 from = approachStart.position;
        Vector3 to = player.position;
        from.y = player.position.y;

        Vector3 direction = to - from;
        float distance = direction.magnitude;

        if (distance < 0.01f)
            return to;

        float stopDistance = final ? finalStepDistance : finalStepDistance + 0.6f;
        float travel = Mathf.Max(0f, distance - stopDistance) * Mathf.Clamp01(progress);

        return from + direction.normalized * travel;
    }

    void PlayFootstep(Vector3 position)
    {
        if (footstepSource == null)
            return;

        footstepSource.transform.position = position;

        AudioClip clip = footstepSource.clip;

        if (footstepClips != null && footstepClips.Length > 0)
        {
            AudioClip picked = footstepClips[Random.Range(0, footstepClips.Length)];

            if (picked != null)
                clip = picked;
        }

        if (clip == null)
            return;

        footstepSource.pitch = Random.Range(0.9f, 1.02f);
        footstepSource.PlayOneShot(clip);
    }

    void UpdateHeartbeat(float progress)
    {
        if (heartbeatSource == null)
            return;

        heartbeatSource.volume = Mathf.Lerp(heartbeatStartVolume, heartbeatEndVolume, progress);
        heartbeatSource.pitch = Mathf.Lerp(heartbeatStartPitch, heartbeatEndPitch, progress);
    }

    // 고양이가 바라볼 지점 (다가오는 발소리 위치)
    void UpdateLookPoint(Vector3 position)
    {
        if (lookPoint == null)
            lookPoint = new GameObject("ApproachLookPoint").transform;

        lookPoint.position = position + Vector3.up * 0.8f;
        cat.ScriptedLookAt(lookPoint);
    }

    // ── 도우미 ──────────────────

    Transform PickDecoySpot()
    {
        Transform[] spots = hideAndSeek.hideSpots;
        if (spots == null)
            return null;

        int count = 0;
        foreach (Transform s in spots)
        {
            if (s != null && s != hideAndSeek.CurrentHideSpot)
                count++;
        }

        if (count == 0)
            return null;

        int pick = Random.Range(0, count);

        foreach (Transform s in spots)
        {
            if (s == null || s == hideAndSeek.CurrentHideSpot)
                continue;

            if (pick == 0)
                return s;

            pick--;
        }

        return null;
    }

    IEnumerator FadeInBgm()
    {
        if (bgmFadeInTime <= 0f)
        {
            tensionBgm.volume = bgmVolume;
            tensionBgm.Play();
            yield break;
        }

        tensionBgm.volume = 0f;
        tensionBgm.Play();

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, bgmFadeInTime);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            tensionBgm.volume = Mathf.Lerp(0f, bgmVolume, elapsed / duration);
            yield return null;
        }

        tensionBgm.volume = bgmVolume;
    }

    IEnumerator AutoReturnFromPeek()
    {
        if (!autoReturnOnGhost || furniturePeek == null)
            yield break;

        // 살펴보기 카메라가 멈춘 상태가 될 때까지 잠깐 기다렸다가
        float wait = 0f;

        while (furniturePeek.IsMoving && wait < 1f)
        {
            wait += Time.deltaTime;
            yield return null;
        }

        if (furniturePeek.IsPeeking && !furniturePeek.IsMoving)
        {
            furniturePeek.Interact();
            Log("놀라서 자동으로 돌아가기");
        }
    }

    // 귀신 등장 때 꺼졌던 불을 다시 켬 (살짝 깜빡이며)
    void RestoreLamps(bool[] lampsWereOn)
    {
        if (lampsWereOn == null || atmosphere == null)
            return;

        for (int i = 0; i < lampsWereOn.Length; i++)
        {
            if (!lampsWereOn[i])
                continue;

            atmosphere.SetLamp(i, true, true, false);
            atmosphere.FlickerLamp(i, 2, 0.3f);
        }
    }

    GhostSpotSetting FindSpotSetting(Transform spot)
    {
        if (spotSettings == null)
            return null;

        foreach (GhostSpotSetting setting in spotSettings)
        {
            if (setting != null && setting.hideSpot == spot)
                return setting;
        }

        return null;
    }

    bool IsEyesBusy()
    {
        return eyes != null && eyes.IsBusy;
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

    void FaceGhostToCamera()
    {
        if (peekGhost == null || !peekGhost.gameObject.activeSelf)
            return;

        Vector3 toCamera = playerCamera.transform.position - peekGhost.transform.position;

        if (toCamera.sqrMagnitude > 0.0001f)
            peekGhost.transform.rotation = Quaternion.LookRotation(-toCamera);
    }

    void FlickerAllLamps()
    {
        if (atmosphere == null)
            return;

        for (int i = 0; i < atmosphere.LampCount; i++)
        {
            if (atmosphere.IsLampOn(i))
                atmosphere.FlickerLamp(i, 3, 0.6f);
        }
    }

    bool IsInView(Vector3 worldPoint, Transform ignoreRoot)
    {
        Vector3 viewport = playerCamera.WorldToViewportPoint(worldPoint);

        bool onScreen =
            viewport.z > 0f &&
            viewport.x > 0.05f && viewport.x < 0.95f &&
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
            occlusionMask, QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            if (ignoreRoot != null && hit.transform.IsChildOf(ignoreRoot))
                continue;

            if (hit.transform.IsChildOf(player))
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
            Debug.Log("[NightAnomaly] " + message);
    }
}