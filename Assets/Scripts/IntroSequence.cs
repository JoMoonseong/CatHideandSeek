using System.Collections;
using TMPro;
using UnityEngine;

// 게임 시작 인트로: 검은 화면에 글이 한 줄씩 나타났다 사라지고 → 화면이 밝아지며 오프닝 시작
// - 기존 오프닝 스크립트(CatOpeningCamera, CatOpeningSequence)는 고치지 않고,
//   인트로가 끝날 때까지 잠시 꺼 두었다가 다시 켬
public class IntroSequence : MonoBehaviour
{
    [Header("UI")]
    [Tooltip("화면 전체를 덮는 검은 패널 (CanvasGroup 자동 추가)")]
    public CanvasGroup overlay;
    [Tooltip("가운데 글자")]
    public TMP_Text lineText;

    [Header("Earphone Notice")]
    [Tooltip("인트로 맨 처음에 이어폰 안내를 보여 줄지")]
    public bool showEarphoneNotice = true;
    [TextArea]
    public string earphoneNotice = "이어폰을 끼고 플레이해 주세요\n소리가 중요한 게임이에요";
    public float earphoneHoldTime = 2.5f;

    [Header("Lines")]
    [TextArea]
    public string[] lines =
    {
        "이사 온 지 일주일.",
        "낯선 집에서 나를 반겨 주는 건 보리뿐이다."
    };
    public float startDelay = 0.8f;
    public float lineFadeTime = 0.8f;
    public float lineHoldTime = 2.2f;
    public float betweenLines = 0.4f;
    [Tooltip("검은 화면이 걷히는 시간")]
    public float revealTime = 1.5f;

    [Header("Opening (인트로 동안 잠시 멈춤)")]
    public CatOpeningCamera openingCamera;
    public CatOpeningSequence openingSequence;
    public PlayerController playerController;

    [Header("Debug")]
    [Tooltip("끄면 인트로 없이 바로 오프닝 (테스트할 때 편함)")]
    public bool playIntro = true;

    void Awake()
    {
        if (!playIntro || overlay == null)
        {
            if (overlay != null)
                overlay.gameObject.SetActive(false);
            return;
        }

        // 오프닝이 먼저 시작되지 않게 잠시 꺼 둠 (Start가 아직 안 불린 상태)
        if (openingCamera != null)
            openingCamera.enabled = false;

        if (openingSequence != null)
            openingSequence.enabled = false;

        overlay.gameObject.SetActive(true);
        overlay.alpha = 1f;
        overlay.blocksRaycasts = true;

        if (lineText != null)
        {
            lineText.text = "";
            lineText.alpha = 0f;
        }
    }

    void Start()
    {
        if (playIntro && overlay != null)
            StartCoroutine(PlayIntro());
    }

    IEnumerator PlayIntro()
    {
        if (playerController != null)
            playerController.enabled = false;

        yield return new WaitForSeconds(startDelay);

        // 이어폰 안내
        if (showEarphoneNotice && lineText != null && !string.IsNullOrEmpty(earphoneNotice))
        {
            lineText.text = earphoneNotice;
            yield return FadeText(0f, 1f);
            yield return new WaitForSeconds(earphoneHoldTime);
            yield return FadeText(1f, 0f);
            yield return new WaitForSeconds(betweenLines + 0.4f);
        }

        if (lineText != null && lines != null)
        {
            foreach (string line in lines)
            {
                if (string.IsNullOrEmpty(line))
                    continue;

                lineText.text = line;
                yield return FadeText(0f, 1f);
                yield return new WaitForSeconds(lineHoldTime);
                yield return FadeText(1f, 0f);
                yield return new WaitForSeconds(betweenLines);
            }
        }

        // 오프닝 다시 켜기 → 각자 Start가 실행되며 원래대로 시작
        if (openingSequence != null)
            openingSequence.enabled = true;

        if (openingCamera != null)
            openingCamera.enabled = true;

        // 검은 화면 걷기
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, revealTime);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            overlay.alpha = 1f - Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        overlay.alpha = 0f;
        overlay.blocksRaycasts = false;
        overlay.gameObject.SetActive(false);

        // 오프닝 카메라가 없으면 여기서 조작을 돌려줌
        if (openingCamera == null && playerController != null)
            playerController.enabled = true;
    }

    IEnumerator FadeText(float from, float to)
    {
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, lineFadeTime);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            lineText.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }

        lineText.alpha = to;
    }
}