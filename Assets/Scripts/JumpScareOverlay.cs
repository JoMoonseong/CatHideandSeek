using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 화면 전체에 귀신 얼굴이 '확' 튀어나오는 연출 (옛날 플래시 공포게임 스타일)
// - 화면을 꽉 채운 이미지가 덜덜 떨리고 깜빡이다가 사라짐
// - Canvas 맨 위(가장 마지막 자식)에 있는 Image에 붙이기. 처음엔 꺼 둬도 됨
public class JumpscareOverlay : MonoBehaviour
{
    [Header("References")]
    [Tooltip("화면 전체를 덮는 Image (비우면 이 오브젝트의 Image)")]
    public Image image;
    [Tooltip("선택: 비명/충격음 (Spatial Blend 0 = 2D)")]
    public AudioSource screamSound;
    [Tooltip("소리를 몇 초 지점부터 재생할지 (앞부분 조용한 구간 건너뛰기)")]
    public float soundStartAt = 0f;
    [Tooltip("소리를 최대 몇 초만 재생할지 (0 = 끝까지)")]
    public float soundMaxLength = 1.5f;
    [Tooltip("잘라낼 때 자연스럽게 줄어드는 시간")]
    public float soundFadeOut = 0.3f;

    [Header("Effect")]
    [Tooltip("처음 튀어나올 때 크기 (1.25 = 25% 크게 시작해서 1로 줄어듦)")]
    public float popScale = 1.25f;
    [Tooltip("떨림 크기 (픽셀)")]
    public float shakePixels = 25f;
    [Tooltip("밝기 깜빡임 정도 (0 = 없음)")]
    [Range(0f, 1f)] public float flicker = 0.35f;
    [Tooltip("핸드폰 진동 (무음으로 해도 놀라게)")]
    public bool vibrate = true;

    private RectTransform rect;
    private Vector2 basePosition;

    public bool IsPlaying { get; private set; }

    void Awake()
    {
        if (image == null)
            image = GetComponent<Image>();

        if (image != null)
        {
            rect = image.rectTransform;
            basePosition = rect.anchoredPosition;
            image.raycastTarget = false;
            image.enabled = false;
        }
    }

    // 다른 스크립트에서: yield return jumpscare.Play(0.5f);
    public IEnumerator Play(float duration)
    {
        if (image == null)
            yield break;

        IsPlaying = true;

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        image.enabled = true;

        if (screamSound != null)
            StartCoroutine(PlayTrimmed(screamSound));

#if UNITY_ANDROID || UNITY_IOS
        if (vibrate)
            Handheld.Vibrate();
#endif

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));

            // 확 튀어나왔다가 빠르게 제 크기로
            float pop = Mathf.Lerp(popScale, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 4f), 3f));
            rect.localScale = Vector3.one * pop;

            // 덜덜 떨림
            rect.anchoredPosition = basePosition + Random.insideUnitCircle * shakePixels;

            // 밝기 깜빡임
            float b = 1f - Random.value * flicker;
            image.color = new Color(b, b, b, 1f);

            yield return null;
        }

        image.enabled = false;
        rect.localScale = Vector3.one;
        rect.anchoredPosition = basePosition;
        image.color = Color.white;

        IsPlaying = false;
    }

    // 긴 소리도 원하는 부분만 짧게 재생
    IEnumerator PlayTrimmed(AudioSource source)
    {
        float baseVolume = source.volume;

        source.Stop();

        if (source.clip != null)
            source.time = Mathf.Clamp(soundStartAt, 0f, Mathf.Max(0f, source.clip.length - 0.05f));

        source.Play();

        if (soundMaxLength <= 0f)
            yield break;

        float holdTime = Mathf.Max(0f, soundMaxLength - soundFadeOut);
        yield return new WaitForSecondsRealtime(holdTime);

        float elapsed = 0f;

        while (elapsed < soundFadeOut && source.isPlaying)
        {
            elapsed += Time.unscaledDeltaTime;
            source.volume = Mathf.Lerp(baseVolume, 0f, elapsed / Mathf.Max(0.01f, soundFadeOut));
            yield return null;
        }

        source.Stop();
        source.volume = baseVolume;
    }

    // 테스트용: 플레이 중 Inspector ⋮ 메뉴에서 실행
    [ContextMenu("Test Play")]
    void TestPlay()
    {
        if (Application.isPlaying)
            StartCoroutine(Play(0.6f));
    }
}