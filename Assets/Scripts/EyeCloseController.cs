using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

// 숨바꼭질 라운드마다 플레이어가 "눈을 감고 숫자를 세는" 연출
// 눈을 감음 → 고양이가 숨으러 감 → 숨으면 "다 숨었니?" → 눈을 뜸
public class EyeCloseController : MonoBehaviour
{
    [Header("References")]
    public PlayerController playerController;
    [Tooltip("위 눈꺼풀 (화면 위쪽을 덮는 검은 Image)")]
    public RectTransform topLid;
    [Tooltip("아래 눈꺼풀 (화면 아래쪽을 덮는 검은 Image)")]
    public RectTransform bottomLid;
    [Tooltip("선택: 화면 전체를 덮는 검은 Image. 눈을 거의 다 감았을 때 서서히 어두워짐 (곡선 눈꺼풀 사이 틈을 가림)")]
    public Image blackout;
    [Tooltip("가운데 숫자 세기 글자")]
    public TMP_Text countText;
    [Tooltip("선택: 숨은 뒤 야옹 소리용")]
    public CatHeadLook catHeadLook;

    [Header("Timing")]
    public float closeDuration = 0.6f;
    public float openDuration = 0.5f;
    [Tooltip("최소한 이 시간은 눈을 감고 있음 (숫자를 몇 개는 세도록)")]
    public float minClosedTime = 3f;
    [Tooltip("안전장치: 고양이가 못 숨어도 이 시간이 지나면 눈을 뜸")]
    public float maxClosedTime = 20f;
    [Tooltip("숫자 하나를 세는 간격 (길게 늘여 세기: 1.2~1.5)")]
    public float countInterval = 1.3f;
    [Tooltip("조작이 가능해진 뒤(살펴보기에서 돌아온 뒤) 눈을 감기까지의 여유")]
    public float waitForControlDelay = 0.4f;

    [Header("Texts")]
    public string[] countWords =
    {
        "하나~", "둘~", "셋~"
    };
    public string countSuffix = "";
    [Tooltip("다 셌는데 아직 덜 숨었을 때")]
    public string waitingText = "...아직이야?";
    public string hiddenText = "다 숨었니?";
    public float hiddenTextTime = 0.9f;

    [Header("Cat")]
    [Tooltip("고양이가 다 숨었을 때 야옹(\"다 숨었어!\")할 확률 - 소리로 위치 힌트")]
    [Range(0f, 1f)] public float meowOnHiddenChance = 0.5f;

    [Header("Eyelid Shape")]
    [Tooltip("완전히 감았을 때 눈꺼풀 하나가 덮는 화면 비율. 곡선 눈꺼풀은 0.95 추천 (0.5 = 정확히 반)")]
    public float closedOverlap = 0.95f;
    [Tooltip("눈을 이만큼 감았을 때부터 화면 전체가 어두워지기 시작 (0~1)")]
    [Range(0f, 1f)] public float blackoutStart = 0.6f;

    public bool IsBusy { get; private set; }

    // 현재 눈 감은 정도 (0 = 뜸, 1 = 감음)
    public float CurrentClosed { get; private set; }

    void Awake()
    {
        if (topLid == null || bottomLid == null)
        {
            Debug.LogError(
                "EyeCloseController: Top Lid와 Bottom Lid를 연결해 줘!"
            );
            enabled = false;
            return;
        }

        SetLids(0f);

        if (countText != null)
            countText.gameObject.SetActive(false);
    }

    // CatHideAndSeek가 새 라운드를 시작할 때 호출
    public void RequestHideRound(CatHideAndSeek hideAndSeek)
    {
        if (IsBusy || hideAndSeek == null)
            return;

        StartCoroutine(HideRoundFlow(hideAndSeek));
    }

    IEnumerator HideRoundFlow(CatHideAndSeek hideAndSeek)
    {
        IsBusy = true;

        // 1. 플레이어가 조작할 수 있을 때까지 대기 (살펴보기 / 컷신 끝날 때까지)
        //    고양이는 그동안 도망간 자리에서 기다림
        float activeTime = 0f;

        while (activeTime < waitForControlDelay)
        {
            bool controlActive = playerController == null || playerController.enabled;
            activeTime = controlActive ? activeTime + Time.deltaTime : 0f;
            yield return null;
        }

        // 2. 눈 감기
        if (playerController != null)
            playerController.enabled = false;

        yield return AnimateLids(0f, 1f, closeDuration);

        // 3. 고양이 출발 (못 하면 바로 눈 뜨기)
        bool started = hideAndSeek.StartRoundNow();

        if (!started)
        {
            yield return AnimateLids(1f, 0f, openDuration);
            FinishRound();
            yield break;
        }

        // 4. 숫자 세기: 하나~ 둘~ 셋~ (천천히)
        if (countText != null)
            countText.gameObject.SetActive(true);

        float elapsed = 0f;

        if (countWords != null)
        {
            foreach (string word in countWords)
            {
                if (countText != null)
                    countText.text = word + countSuffix;

                float wordTime = 0f;

                while (wordTime < countInterval)
                {
                    wordTime += Time.deltaTime;
                    elapsed += Time.deltaTime;
                    yield return null;
                }
            }
        }

        // 4-2. 다 셌는데 아직 덜 숨었으면 "...아직이야?" 하고 기다림
        bool waitingShown = false;

        while (true)
        {
            bool hidden = hideAndSeek.IsCatHiddenAt(hideAndSeek.CurrentHideSpot);

            if (hidden && elapsed >= minClosedTime)
                break;

            if (elapsed >= maxClosedTime)
            {
                Debug.LogWarning(
                    "EyeCloseController: 고양이가 시간 안에 숨지 못해서 눈을 떠."
                );
                break;
            }

            if (!waitingShown && !hidden && countText != null && !string.IsNullOrEmpty(waitingText))
            {
                countText.text = waitingText;
                waitingShown = true;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        // 5. "다 숨었니?" (+ 가끔 야옹으로 대답)
        if (countText != null)
            countText.text = hiddenText;

        if (catHeadLook != null && Random.value < meowOnHiddenChance)
            catHeadLook.PlayMeow();

        yield return new WaitForSeconds(hiddenTextTime);

        if (countText != null)
            countText.gameObject.SetActive(false);

        // 6. 눈 뜨기 - 살짝 떴다가 한 번 깜빡이고 완전히 뜸
        yield return AnimateLids(1f, 0.45f, openDuration * 0.5f);
        yield return AnimateLids(0.45f, 0.75f, 0.12f);
        yield return AnimateLids(0.75f, 0f, openDuration);

        FinishRound();
    }

    void FinishRound()
    {
        if (playerController != null)
            playerController.enabled = true;

        IsBusy = false;
    }

    IEnumerator AnimateLids(float from, float to, float duration)
    {
        duration = Mathf.Max(0.01f, duration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            SetLids(Mathf.Lerp(from, to, t));
            yield return null;
        }

        SetLids(to);
    }

    // ── 다른 연출(잠들기/깨어나기)에서 쓰는 명령 ──────────────

    // 지금 상태에서 closed 값까지 눈꺼풀 움직이기 (0 = 뜸, 1 = 감음)
    public IEnumerator MoveEyes(float closed, float duration)
    {
        yield return AnimateLids(CurrentClosed, Mathf.Clamp01(closed), duration);
    }

    public void ShowCenterText(string text)
    {
        if (countText == null)
            return;

        countText.text = text;
        countText.gameObject.SetActive(true);
    }

    public void HideCenterText()
    {
        if (countText != null)
            countText.gameObject.SetActive(false);
    }

    // closed: 0 = 완전히 뜸, 1 = 완전히 감음
    void SetLids(float closed)
    {
        CurrentClosed = closed;

        if (topLid == null || bottomLid == null)
            return;

        float cover = Mathf.Lerp(0f, closedOverlap, closed);

        // 위 눈꺼풀: 화면 위에서 아래로 내려옴
        topLid.anchorMin = new Vector2(0f, 1f - cover);
        topLid.anchorMax = new Vector2(1f, 1f);
        topLid.offsetMin = Vector2.zero;
        topLid.offsetMax = Vector2.zero;

        // 아래 눈꺼풀: 화면 아래에서 위로 올라옴
        bottomLid.anchorMin = new Vector2(0f, 0f);
        bottomLid.anchorMax = new Vector2(1f, cover);
        bottomLid.offsetMin = Vector2.zero;
        bottomLid.offsetMax = Vector2.zero;

        bool visible = closed > 0.001f;

        if (blackout != null)
        {
            float darkness = Mathf.InverseLerp(blackoutStart, 1f, closed);
            Color c = blackout.color;
            c.a = darkness;
            blackout.color = c;

            bool blackoutVisible = darkness > 0.001f;
            if (blackout.gameObject.activeSelf != blackoutVisible)
                blackout.gameObject.SetActive(blackoutVisible);
        }

        if (topLid.gameObject.activeSelf != visible)
            topLid.gameObject.SetActive(visible);

        if (bottomLid.gameObject.activeSelf != visible)
            bottomLid.gameObject.SetActive(visible);
    }
}