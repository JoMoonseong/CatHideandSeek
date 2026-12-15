using UnityEngine;
using UnityEngine.Rendering;

public class DayNightManager : MonoBehaviour
{
    public enum TimeOfDay
    {
        Day,
        Night
    }

    [Header("Outside Background")]
    public GameObject nightOutsideBackground;

    [Header("Current State")]
    public TimeOfDay currentTime = TimeOfDay.Day;

    [Header("Main Light")]
    public Light sunLight;

    [Header("Day Settings")]
    public Color dayColor = new Color(1f, 0.95f, 0.8f);
    public float dayIntensity = 1.5f;

    [Header("Night Settings")]
    public Color nightColor = new Color(0.35f, 0.45f, 0.8f);
    public float nightIntensity = 0.15f;

    [Header("Ambient Light - Day")]
    public Color dayAmbientColor =
        new Color(0.65f, 0.65f, 0.65f);

    [Header("Ambient Light - Night")]
    public Color nightAmbientColor =
        new Color(0.063f, 0.094f, 0.153f);

    [Header("Transition")]
    public float transitionSpeed = 1f;

    void Start()
    {
        // 환경광을 단색 모드로 설정
        RenderSettings.ambientMode = AmbientMode.Flat;
    }

    void Update()
    {

        if (nightOutsideBackground != null)
{
    bool isNight = currentTime == TimeOfDay.Night;

    if (nightOutsideBackground.activeSelf != isNight)
    {
        nightOutsideBackground.SetActive(isNight);
    }
}



        float t = 1f - Mathf.Exp(
            -transitionSpeed * Time.deltaTime
        );

        // 낮 / 밤 목표값
        Color targetColor =
            currentTime == TimeOfDay.Day
                ? dayColor
                : nightColor;

        float targetIntensity =
            currentTime == TimeOfDay.Day
                ? dayIntensity
                : nightIntensity;

        Color targetAmbient =
            currentTime == TimeOfDay.Day
                ? dayAmbientColor
                : nightAmbientColor;

        // Directional Light 조절
        if (sunLight != null)
        {
            sunLight.color = Color.Lerp(
                sunLight.color,
                targetColor,
                t
            );

            sunLight.intensity = Mathf.Lerp(
                sunLight.intensity,
                targetIntensity,
                t
            );
        }

        // 주변 환경광 조절
        RenderSettings.ambientLight = Color.Lerp(
            RenderSettings.ambientLight,
            targetAmbient,
            t
        );
    }

    public void SetDay()
    {
        currentTime = TimeOfDay.Day;
    }

    public void SetNight()
    {
        currentTime = TimeOfDay.Night;
    }
}