using System.Collections;
using UnityEngine;

// 어두운 거울에 귀신이 잠깐 비치는 연출
// - NightAnomaly가 Arm()을 부른 뒤부터 동작 (한 번만)
// - 플레이어가 거울을 바라보면 잠깐 뒤 귀신이 '딱' 비치고, 짧게 보였다가 사라짐
public class MirrorGhost : MonoBehaviour
{
    [Header("References")]
    [Tooltip("거울 면 (Quad). 화면에 보이는지 판정하는 기준")]
    public Transform mirrorSurface;
    [Tooltip("거울 면에 붙어 있는 귀신 실루엣 (SpriteRenderer). 처음엔 꺼 두기")]
    public SpriteRenderer ghostSprite;
    public Camera playerCamera;
    public Transform player;
    [Tooltip("선택: 거울 반사용 Reflection Probe (안 쓰면 비워 두기)")]
    public ReflectionProbe reflectionProbe;
    [Tooltip("선택: 귀신이 보일 때 나는 소리")]
    public AudioSource glimpseSound;
    [Tooltip("선택: 귀신이 사라진 뒤 울 고양이")]
    public CatMovement cat;

    [Header("Trigger")]
    [Tooltip("거울과 이 거리 안에 있을 때만")]
    public float triggerDistance = 4f;
    [Tooltip("거울이 화면 가운데 이 범위 안에 있으면 '거울을 보고 있음' (0.25 = 가운데 50%)")]
    [Range(0.1f, 0.45f)] public float lookBand = 0.25f;
    [Tooltip("거울을 이 시간 동안 바라보면 귀신이 나타남")]
    public float lookDelay = 0.4f;
    [Tooltip("귀신이 보이는 시간 (짧을수록 '방금 뭐였지?')")]
    public float showTime = 0.45f;
    [Range(0f, 1f)] public float ghostAlpha = 1f;

    private bool armed;
    private bool done;
    private float lookTimer;

    public bool HasAppeared => done;

    void Start()
    {
        if (ghostSprite != null)
            ghostSprite.gameObject.SetActive(false);

        RefreshReflection();
    }

    // 거울 반사를 지금 조명 상태로 다시 찍음 (Reflection Probe를 쓸 때만)
    public void RefreshReflection()
    {
        if (reflectionProbe != null)
            reflectionProbe.RenderProbe();
    }

    // 이때부터 귀신이 나타날 수 있음
    public void Arm()
    {
        if (!done)
        {
            armed = true;
            lookTimer = 0f;
        }
    }

    void Update()
    {
        if (!armed || done || mirrorSurface == null || playerCamera == null || ghostSprite == null)
            return;

        lookTimer = IsLookingAtMirror() ? lookTimer + Time.deltaTime : 0f;

        if (lookTimer >= lookDelay)
        {
            armed = false;
            done = true;
            StartCoroutine(Glimpse());
        }
    }

    bool IsLookingAtMirror()
    {
        if (player != null)
        {
            Vector3 a = player.position;
            Vector3 b = mirrorSurface.position;
            a.y = 0f;
            b.y = 0f;

            if (Vector3.Distance(a, b) > triggerDistance)
                return false;
        }

        // 거울 앞쪽에 있어야 함 (Quad 앞면 = -forward)
        Vector3 toCamera = playerCamera.transform.position - mirrorSurface.position;
        if (Vector3.Dot(toCamera, -mirrorSurface.forward) <= 0f)
            return false;

        Vector3 viewport = playerCamera.WorldToViewportPoint(mirrorSurface.position);

        return
            viewport.z > 0f &&
            Mathf.Abs(viewport.x - 0.5f) < lookBand &&
            viewport.y > 0.1f && viewport.y < 0.9f;
    }

    IEnumerator Glimpse()
    {
        // 딱 나타남
        Color c = ghostSprite.color;
        c.a = ghostAlpha;
        ghostSprite.color = c;
        ghostSprite.gameObject.SetActive(true);

        if (glimpseSound != null)
            glimpseSound.Play();

        Debug.Log("[MirrorGhost] 거울에 무언가가 비침");

        yield return new WaitForSeconds(showTime);

        // 순간적으로 사라짐
        ghostSprite.gameObject.SetActive(false);
        Debug.Log("[MirrorGhost] 사라짐");

        // 잠시 뒤 고양이가 낮게 울음
        if (cat != null)
        {
            yield return new WaitForSeconds(0.8f);
            cat.ScriptedMeow();
        }
    }

    // 테스트용: 플레이 중 Inspector ⋮ 메뉴에서 실행 → 거울을 바라보면 나타남
    [ContextMenu("Test Arm")]
    void TestArm()
    {
        if (Application.isPlaying)
        {
            done = false;
            Arm();
        }
    }
}