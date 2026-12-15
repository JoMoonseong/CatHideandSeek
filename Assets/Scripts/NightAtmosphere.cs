using System.Collections;
using UnityEngine;

// 밤이 되면 분위기를 바꾸는 스크립트
// - 스탠드/책상 조명이 하나씩 켜짐 (딸깍 소리)
// - 낮 환경음 → 밤 환경음으로 서서히 교체
// - 밤에는 가끔 조명 하나가 깜빡임 (은근한 불안감)
// DayNightManager는 수정하지 않고 currentTime만 지켜본다.
public class NightAtmosphere : MonoBehaviour
{
    [System.Serializable]
    public class LampLight
    {
        [Tooltip("켜질 조명 (Point Light / Spot Light)")]
        public Light light;
        [Tooltip("밤에 켜졌을 때의 밝기")]
        public float nightIntensity = 1.5f;
        [Tooltip("밤이 시작되고 이 시간 뒤에 켜짐 (조명마다 다르게 하면 자연스러움)")]
        public float turnOnDelay = 1f;

        [Header("Glow (선택) - 켜질 때 전등갓/전구를 빛나게")]
        [Tooltip("빛나게 할 모델 (전등갓 또는 전구의 Mesh Renderer)")]
        public Renderer glowRenderer;
        [Tooltip("그 Mesh Renderer의 Materials 목록 중 바꿀 칸 번호 (Element 0 → 0)")]
        public int glowMaterialIndex = 0;
        [Tooltip("켜졌을 때 쓸 빛나는 머티리얼 (Emission 켠 머티리얼)")]
        public Material glowMaterial;
        [Tooltip("꺼져 있을 때(낮) 이 모델을 아예 숨기기. 갓 덮개(LampShadeShell)는 켜기")]
        public bool hideWhenOff = false;

        [System.NonSerialized] public Material originalMaterial;
    }

    [Header("References")]
    public DayNightManager dayNightManager;

    [Header("Lamps")]
    public LampLight[] lamps;
    [Tooltip("밤이 되면 조명을 자동으로 하나씩 켤지. 잠들기 연출(SleepSequence)이 직접 조명을 정할 때는 코드가 끔")]
    public bool autoLampsOnNight = true;
    [Tooltip("조명이 켜지고 꺼지는 데 걸리는 시간")]
    public float lampFadeTime = 0.4f;
    [Tooltip("선택: 조명이 켜질 때 '딸깍' 소리 (AudioSource, Play On Awake 끄기)")]
    public AudioSource lampClickSound;

    [Header("Flicker (밤에만)")]
    [Tooltip("가끔 깜빡일 조명 (Lamps 중 하나를 넣으면 됨). 비우면 깜빡임 없음")]
    public Light flickerLight;
    public float flickerIntervalMin = 15f;
    public float flickerIntervalMax = 30f;
    [Tooltip("한 번 깜빡일 때 걸리는 시간")]
    public float flickerDuration = 0.5f;

    [Header("Ambience Sound (선택)")]
    [Tooltip("낮 환경음 (새소리, 바깥 소리 등). Loop 켜기")]
    public AudioSource dayAmbience;
    [Tooltip("밤 환경음 (시계 소리, 냉장고 웅웅거림, 바람 등). Loop 켜기")]
    public AudioSource nightAmbience;
    public float dayVolume = 0.4f;
    public float nightVolume = 0.5f;
    public float ambienceFadeTime = 4f;

    private bool isNight;
    private bool initialized;
    private Coroutine transitionRoutine;
    private Coroutine flickerRoutine;
    private float flickerBaseIntensity;

    void Start()
    {
        if (dayNightManager == null)
        {
            Debug.LogError("NightAtmosphere: Day Night Manager를 연결해 줘!");
            enabled = false;
            return;
        }

        CacheOriginalMaterials();

        // 시작 상태를 바로 적용 (페이드 없이)
        isNight = dayNightManager.currentTime == DayNightManager.TimeOfDay.Night;
        ApplyImmediate(isNight);
        initialized = true;
    }

    void Update()
    {
        if (!initialized)
            return;

        bool nightNow = dayNightManager.currentTime == DayNightManager.TimeOfDay.Night;

        if (nightNow == isNight)
            return;

        isNight = nightNow;

        if (transitionRoutine != null)
            StopCoroutine(transitionRoutine);

        transitionRoutine = StartCoroutine(isNight ? BecomeNight() : BecomeDay());
    }

    // ── 전환 ──────────────────────────────

    IEnumerator BecomeNight()
    {
        StartCoroutine(FadeAmbience(true));

        // 다른 연출이 조명을 직접 정하는 경우 (잠든 사이 밤이 될 때)
        if (!autoLampsOnNight)
        {
            transitionRoutine = null;
            yield break;
        }

        // 조명을 각자의 지연 시간에 맞춰 하나씩 켜기
        float elapsed = 0f;
        bool[] turnedOn = new bool[lamps != null ? lamps.Length : 0];
        int remaining = turnedOn.Length;

        while (remaining > 0)
        {
            elapsed += Time.deltaTime;

            for (int i = 0; i < turnedOn.Length; i++)
            {
                if (turnedOn[i] || lamps[i] == null || lamps[i].light == null)
                {
                    if (!turnedOn[i]) { turnedOn[i] = true; remaining--; }
                    continue;
                }

                if (elapsed >= lamps[i].turnOnDelay)
                {
                    turnedOn[i] = true;
                    remaining--;

                    if (lampClickSound != null)
                        lampClickSound.Play();

                    StartCoroutine(FadeLight(lamps[i].light, lamps[i].nightIntensity));
                    SetGlow(lamps[i], true);
                }
            }

            yield return null;
        }

        // 모든 조명이 켜진 뒤 깜빡임 시작
        yield return new WaitForSeconds(lampFadeTime);

        if (flickerLight != null)
        {
            flickerBaseIntensity = flickerLight.intensity;

            if (flickerRoutine != null)
                StopCoroutine(flickerRoutine);

            flickerRoutine = StartCoroutine(FlickerLoop());
        }

        transitionRoutine = null;
    }

    IEnumerator BecomeDay()
    {
        if (flickerRoutine != null)
        {
            StopCoroutine(flickerRoutine);
            flickerRoutine = null;
        }

        StartCoroutine(FadeAmbience(false));

        if (lamps != null)
        {
            foreach (LampLight lamp in lamps)
            {
                if (lamp != null && lamp.light != null)
                {
                    StartCoroutine(FadeLight(lamp.light, 0f));
                    SetGlow(lamp, false);
                }
            }
        }

        yield return null;
        transitionRoutine = null;
    }

    void ApplyImmediate(bool night)
    {
        if (lamps != null)
        {
            foreach (LampLight lamp in lamps)
            {
                if (lamp == null)
                    continue;

                SetGlow(lamp, night);

                if (lamp.light == null)
                    continue;

                lamp.light.intensity = night ? lamp.nightIntensity : 0f;
                lamp.light.enabled = night;
            }
        }

        SetupAmbience(dayAmbience, night ? 0f : dayVolume);
        SetupAmbience(nightAmbience, night ? nightVolume : 0f);
    }

    // ── 조명 ──────────────────────────────

    IEnumerator FadeLight(Light target, float toIntensity)
    {
        if (toIntensity > 0f)
            target.enabled = true;

        float from = target.enabled ? target.intensity : 0f;
        float duration = Mathf.Max(0.01f, lampFadeTime);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            target.intensity = Mathf.Lerp(from, toIntensity, t);
            yield return null;
        }

        target.intensity = toIntensity;

        if (toIntensity <= 0f)
            target.enabled = false;
    }

    // 밤에 가끔: 지지직 하고 두세 번 꺼졌다 켜짐
    IEnumerator FlickerLoop()
    {
        LampLight flickerLamp = FindLamp(flickerLight);

        while (true)
        {
            yield return new WaitForSeconds(
                Random.Range(flickerIntervalMin, Mathf.Max(flickerIntervalMin, flickerIntervalMax))
            );

            int flickers = Random.Range(2, 5);
            float step = flickerDuration / (flickers * 2);

            for (int i = 0; i < flickers; i++)
            {
                flickerLight.intensity = flickerBaseIntensity * Random.Range(0f, 0.25f);
                SetGlow(flickerLamp, false);
                yield return new WaitForSeconds(step * Random.Range(0.5f, 1.5f));

                flickerLight.intensity = flickerBaseIntensity;
                SetGlow(flickerLamp, true);
                yield return new WaitForSeconds(step * Random.Range(0.5f, 1.5f));
            }

            flickerLight.intensity = flickerBaseIntensity;
            SetGlow(flickerLamp, true);
        }
    }

    // ── 밤 연출용 명령 (NightSequence가 사용) ──────────────────────────────

    public int LampCount => lamps != null ? lamps.Length : 0;

    // 조명 하나 켜기/끄기 (instant = 페이드 없이 바로)
    public void SetLamp(int index, bool on, bool instant = false, bool playClick = false)
    {
        LampLight lamp = GetLamp(index);
        if (lamp == null || lamp.light == null)
            return;

        float target = on ? lamp.nightIntensity : 0f;

        if (instant)
        {
            lamp.light.intensity = target;
            lamp.light.enabled = on;
        }
        else
        {
            StartCoroutine(FadeLight(lamp.light, target));
        }

        SetGlow(lamp, on);

        if (playClick && lampClickSound != null)
            lampClickSound.Play();
    }

    public bool IsLampOn(int index)
    {
        LampLight lamp = GetLamp(index);
        return lamp != null && lamp.light != null && lamp.light.enabled && lamp.light.intensity > 0.01f;
    }

    public Transform GetLampTransform(int index)
    {
        LampLight lamp = GetLamp(index);
        return lamp != null && lamp.light != null ? lamp.light.transform : null;
    }

    // 조명 하나를 count번 짧게 깜빡임
    public void FlickerLamp(int index, int count = 2, float duration = 0.4f)
    {
        LampLight lamp = GetLamp(index);
        if (lamp == null || lamp.light == null || !lamp.light.enabled)
            return;

        StartCoroutine(FlickerOnce(lamp, count, duration));
    }

    // 무작위 깜빡임 멈추기 (이벤트로만 깜빡이게)
    public void StopRandomFlicker()
    {
        if (flickerRoutine != null)
        {
            StopCoroutine(flickerRoutine);
            flickerRoutine = null;
        }

        LampLight flickerLamp = FindLamp(flickerLight);
        if (flickerLamp != null && flickerLamp.light != null && flickerLamp.light.enabled)
        {
            flickerLamp.light.intensity = flickerLamp.nightIntensity;
            SetGlow(flickerLamp, true);
        }
    }

    IEnumerator FlickerOnce(LampLight lamp, int count, float duration)
    {
        float baseIntensity = lamp.nightIntensity;
        float step = duration / Mathf.Max(1, count * 2);

        for (int i = 0; i < count; i++)
        {
            lamp.light.intensity = baseIntensity * Random.Range(0f, 0.2f);
            SetGlow(lamp, false);
            yield return new WaitForSeconds(step * Random.Range(0.6f, 1.4f));

            lamp.light.intensity = baseIntensity;
            SetGlow(lamp, true);
            yield return new WaitForSeconds(step * Random.Range(0.6f, 1.4f));
        }

        lamp.light.intensity = baseIntensity;
        SetGlow(lamp, true);
    }

    LampLight GetLamp(int index)
    {
        if (lamps == null || index < 0 || index >= lamps.Length)
            return null;

        return lamps[index];
    }

    // ── 전등갓 빛남 ──────────────────────────────

    void CacheOriginalMaterials()
    {
        if (lamps == null)
            return;

        foreach (LampLight lamp in lamps)
        {
            if (lamp == null || lamp.glowRenderer == null)
                continue;

            Material[] mats = lamp.glowRenderer.sharedMaterials;

            if (lamp.glowMaterialIndex < 0 || lamp.glowMaterialIndex >= mats.Length)
            {
                Debug.LogWarning(
                    "NightAtmosphere: " + lamp.glowRenderer.name +
                    "의 Glow Material Index(" + lamp.glowMaterialIndex +
                    ")가 Materials 개수(" + mats.Length + ")를 벗어났어."
                );
                lamp.glowRenderer = null;
                continue;
            }

            lamp.originalMaterial = mats[lamp.glowMaterialIndex];
        }
    }

    void SetGlow(LampLight lamp, bool on)
    {
        if (lamp == null || lamp.glowRenderer == null)
            return;

        // 숨기기는 Glow Material이 비어 있어도 동작
        if (lamp.hideWhenOff)
            lamp.glowRenderer.enabled = on;

        // 머티리얼 교체는 Glow Material이 있을 때만
        if (lamp.glowMaterial == null)
            return;

        Material[] mats = lamp.glowRenderer.sharedMaterials;
        Material target = on ? lamp.glowMaterial : lamp.originalMaterial;

        if (mats[lamp.glowMaterialIndex] == target)
            return;

        mats[lamp.glowMaterialIndex] = target;
        lamp.glowRenderer.sharedMaterials = mats;
    }

    LampLight FindLamp(Light target)
    {
        if (lamps == null || target == null)
            return null;

        foreach (LampLight lamp in lamps)
        {
            if (lamp != null && lamp.light == target)
                return lamp;
        }

        return null;
    }

    // ── 소리 ──────────────────────────────

    void SetupAmbience(AudioSource source, float volume)
    {
        if (source == null)
            return;

        source.loop = true;
        source.volume = volume;

        if (volume > 0f && !source.isPlaying)
            source.Play();
        else if (volume <= 0f && source.isPlaying)
            source.Stop();
    }

    IEnumerator FadeAmbience(bool toNight)
    {
        AudioSource fadeOut = toNight ? dayAmbience : nightAmbience;
        AudioSource fadeIn = toNight ? nightAmbience : dayAmbience;
        float fadeInTarget = toNight ? nightVolume : dayVolume;

        if (fadeIn != null)
        {
            fadeIn.loop = true;
            if (!fadeIn.isPlaying)
            {
                fadeIn.volume = 0f;
                fadeIn.Play();
            }
        }

        float outStart = fadeOut != null ? fadeOut.volume : 0f;
        float inStart = fadeIn != null ? fadeIn.volume : 0f;
        float duration = Mathf.Max(0.01f, ambienceFadeTime);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            if (fadeOut != null) fadeOut.volume = Mathf.Lerp(outStart, 0f, t);
            if (fadeIn != null) fadeIn.volume = Mathf.Lerp(inStart, fadeInTarget, t);

            yield return null;
        }

        if (fadeOut != null)
        {
            fadeOut.volume = 0f;
            fadeOut.Stop();
        }
    }

    // 테스트용: Play 중 ⋮ 메뉴에서 바로 밤/낮
    [ContextMenu("Test Set Night")]
    void TestSetNight()
    {
        if (Application.isPlaying && dayNightManager != null)
            dayNightManager.SetNight();
    }

    [ContextMenu("Test Set Day")]
    void TestSetDay()
    {
        if (Application.isPlaying && dayNightManager != null)
            dayNightManager.SetDay();
    }
}