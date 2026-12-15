using UnityEngine;

// 빨래 바구니 속 빨래가 숨 쉬듯 아주 살짝 들썩이게 함
// (진짜 보리가 그 안에서 자고 있다는 힌트)
// 바구니 위에 켜지는 빨래 오브젝트(Basket Pile)에 붙이면,
// 그 오브젝트가 켜지는 순간부터 자동으로 숨을 쉼
public class BasketBreathing : MonoBehaviour
{
    [Header("Breathing")]
    [Tooltip("한 번 숨 쉬는 데 걸리는 시간(초). 고양이 잠자는 숨: 2.5~4")]
    public float breathTime = 3.2f;

    [Tooltip("위아래로 부풀어 오르는 정도. 0.02~0.05 (너무 크면 티 남)")]
    public float riseAmount = 0.035f;

    [Tooltip("옆으로 부푸는 정도 (위아래의 절반 정도 추천)")]
    public float sideAmount = 0.015f;

    [Tooltip("여러 개 붙였을 때 박자가 똑같지 않게 랜덤 시작")]
    public bool randomStart = true;

    private Vector3 baseScale;
    private float timer;

    void Awake()
    {
        baseScale = transform.localScale;
    }

    void OnEnable()
    {
        timer = randomStart ? Random.Range(0f, breathTime) : 0f;
    }

    void OnDisable()
    {
        transform.localScale = baseScale;
    }

    void Update()
    {
        if (breathTime <= 0.01f)
            return;

        timer += Time.deltaTime;

        // 0 → 1 → 0 부드럽게 (들숨 / 날숨)
        float t = (Mathf.Sin(timer / breathTime * Mathf.PI * 2f) + 1f) * 0.5f;

        transform.localScale = new Vector3(
            baseScale.x * (1f + sideAmount * t),
            baseScale.y * (1f + riseAmount * t),
            baseScale.z * (1f + sideAmount * t)
        );
    }

    [ContextMenu("Test Big Breath (잘 보이게)")]
    void TestBig()
    {
        riseAmount = 0.15f;
        sideAmount = 0.07f;
    }

    [ContextMenu("Reset Small Breath")]
    void ResetSmall()
    {
        riseAmount = 0.035f;
        sideAmount = 0.015f;
    }
}