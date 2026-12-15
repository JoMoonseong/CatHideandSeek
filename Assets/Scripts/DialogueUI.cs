using System.Collections;
using TMPro;
using UnityEngine;

// 화면 가운데(조금 아래)에 혼잣말/대사를 띄우는 UI
// - 다른 스크립트에서: DialogueUI.Say("...뭐지?");
// - 글자가 한 글자씩 나타나고, 잠시 뒤 스르륵 사라짐
// - 새 대사가 오면 이전 대사를 바로 바꿈
public class DialogueUI : MonoBehaviour
{
    public static DialogueUI Instance { get; private set; }

    [Header("References")]
    [Tooltip("대사를 보여 줄 TextMeshPro 텍스트")]
    public TMP_Text text;
    [Tooltip("비우면 자동으로 추가 (페이드용)")]
    public CanvasGroup canvasGroup;

    [Header("Timing")]
    [Tooltip("한 글자씩 나타나는 속도 (0 = 한 번에)")]
    public float charsPerSecond = 22f;
    [Tooltip("글자 하나당 보여 주는 시간")]
    public float secondsPerChar = 0.09f;
    public float minDuration = 2.2f;
    public float maxDuration = 5f;
    public float fadeTime = 0.3f;

    private Coroutine routine;

    void Awake()
    {
        Instance = this;

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        if (text != null)
            text.text = "";
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // 어디서든 부를 수 있음. duration을 안 주면 글자 수에 맞춰 자동
    public static void Say(string message, float duration = -1f)
    {
        if (string.IsNullOrEmpty(message))
            return;

        if (Instance == null)
        {
            Debug.Log("[대사] " + message + "  (DialogueUI가 씬에 없음)");
            return;
        }

        Instance.Show(message, duration);
    }

    public static void Clear()
    {
        if (Instance != null)
            Instance.Hide();
    }

    public void Show(string message, float duration = -1f)
    {
        if (text == null)
            return;

        if (routine != null)
            StopCoroutine(routine);

        if (duration <= 0f)
            duration = Mathf.Clamp(message.Length * secondsPerChar, minDuration, maxDuration);

        routine = StartCoroutine(ShowRoutine(message, duration));
    }

    public void Hide()
    {
        if (routine != null)
            StopCoroutine(routine);

        routine = StartCoroutine(FadeTo(0f));
    }

    IEnumerator ShowRoutine(string message, float duration)
    {
        text.text = message;
        text.maxVisibleCharacters = 0;

        yield return FadeTo(1f);

        // 한 글자씩
        if (charsPerSecond > 0f)
        {
            float shown = 0f;
            int total = message.Length;

            while (shown < total)
            {
                shown += charsPerSecond * Time.deltaTime;
                text.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
                yield return null;
            }
        }

        text.maxVisibleCharacters = 99999;

        yield return new WaitForSeconds(duration);
        yield return FadeTo(0f);

        routine = null;
    }

    IEnumerator FadeTo(float target)
    {
        float start = canvasGroup.alpha;
        float elapsed = 0f;
        float time = Mathf.Max(0.01f, fadeTime);

        while (elapsed < time)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(start, target, elapsed / time);
            yield return null;
        }

        canvasGroup.alpha = target;
    }

    [ContextMenu("Test Say")]
    void TestSay()
    {
        if (Application.isPlaying)
            Say("...방금 무슨 소리가?");
    }
}