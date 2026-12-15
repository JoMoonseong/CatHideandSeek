using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 실시간 거울 (평면 반사)
// - 거울 뒤쪽 대칭 위치에 카메라를 하나 만들어서 방을 찍고, 그 화면을 거울 면에 붙임
// - 거울이 화면에 보이고 가까울 때만 카메라가 켜짐 (안 보이면 부담 0)
// - 거울 면은 Unity 기본 Quad를 사용 (앞면이 방 쪽)
[DefaultExecutionOrder(1000)] // 플레이어 카메라가 움직인 뒤에 따라가도록
public class MirrorReflection : MonoBehaviour
{
    [Header("References")]
    [Tooltip("플레이어 카메라 (비우면 Main Camera)")]
    public Camera playerCamera;
    [Tooltip("거울 면 Quad의 Mesh Renderer (비우면 이 오브젝트)")]
    public Renderer mirrorRenderer;

    [Header("Quality")]
    [Tooltip("반사 해상도 (가로). 256~512 추천")]
    public int textureSize = 512;
    [Tooltip("거울과 이 거리 안에 있을 때만 반사를 그림")]
    public float maxDistance = 6f;
    [Tooltip("반사에 비칠 최대 거리")]
    public float farDistance = 15f;
    [Tooltip("거울 면에서 이만큼 떨어진 것부터 비침 (거울 틀, 벽, 귀신 스프라이트 제외)")]
    public float clipOffset = 0.03f;
    [Tooltip("반사에 그릴 레이어")]
    public LayerMask reflectLayers = ~0;
    [Tooltip("반사에도 그림자를 그릴지 (켜면 더 무거움)")]
    public bool renderShadows = false;

    [Header("Look")]
    [Tooltip("거울 색. 흰색보다 어두울수록 어두운 거울")]
    public Color tint = new Color(0.55f, 0.55f, 0.6f, 1f);

    private Camera reflectionCamera;
    private RenderTexture renderTexture;
    private Material mirrorMaterial;
    private Transform mirror;
    private readonly Plane[] frustumPlanes = new Plane[6];
    private readonly List<Renderer> hiddenInReflection = new List<Renderer>();
    private readonly List<Renderer> hiddenThisFrame = new List<Renderer>();

    public bool IsRendering => reflectionCamera != null && reflectionCamera.enabled;

    void Start()
    {
        if (mirrorRenderer == null)
            mirrorRenderer = GetComponent<Renderer>();

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (mirrorRenderer == null || playerCamera == null)
        {
            Debug.LogError("MirrorReflection: Mirror Renderer / Player Camera를 연결해 줘!");
            enabled = false;
            return;
        }

        mirror = mirrorRenderer.transform;

        // 거울 비율에 맞춘 텍스처
        Vector3 scale = mirror.lossyScale;
        float aspect = Mathf.Abs(scale.y) / Mathf.Max(0.01f, Mathf.Abs(scale.x));
        int width = Mathf.Max(64, textureSize);
        int height = Mathf.Clamp(Mathf.RoundToInt(width * aspect), 64, 2048);

        renderTexture = new RenderTexture(width, height, 24);
        renderTexture.name = "MirrorRT";
        renderTexture.antiAliasing = 1;
        renderTexture.Create();

        // 반사 카메라 만들기
        GameObject cameraObject = new GameObject("MirrorReflectionCamera");
        cameraObject.hideFlags = HideFlags.DontSave;

        reflectionCamera = cameraObject.AddComponent<Camera>();
        reflectionCamera.enabled = false;
        reflectionCamera.targetTexture = renderTexture;
        reflectionCamera.cullingMask = reflectLayers;
        reflectionCamera.clearFlags = playerCamera.clearFlags;
        reflectionCamera.backgroundColor = playerCamera.backgroundColor;
        reflectionCamera.allowHDR = false;
        reflectionCamera.allowMSAA = false;
        reflectionCamera.useOcclusionCulling = false;

        UniversalAdditionalCameraData data = reflectionCamera.GetUniversalAdditionalCameraData();
        data.renderShadows = renderShadows;
        data.renderPostProcessing = false;
        data.requiresDepthTexture = false;
        data.requiresColorTexture = false;
        data.antialiasing = AntialiasingMode.None;

        // 거울 머티리얼에 반사 화면 붙이기 (좌우 뒤집기)
        mirrorMaterial = mirrorRenderer.material;

        if (mirrorMaterial.HasProperty("_BaseMap"))
        {
            mirrorMaterial.SetTexture("_BaseMap", renderTexture);
            mirrorMaterial.SetTextureScale("_BaseMap", new Vector2(-1f, 1f));
            mirrorMaterial.SetTextureOffset("_BaseMap", new Vector2(1f, 0f));
        }
        else
        {
            mirrorMaterial.mainTexture = renderTexture;
            mirrorMaterial.mainTextureScale = new Vector2(-1f, 1f);
            mirrorMaterial.mainTextureOffset = new Vector2(1f, 0f);
        }

        if (mirrorMaterial.HasProperty("_BaseColor"))
            mirrorMaterial.SetColor("_BaseColor", tint);
        else if (mirrorMaterial.HasProperty("_Color"))
            mirrorMaterial.SetColor("_Color", tint);

        UpdateReflectionCamera();
    }

    // 거울에만 안 비치게 할 렌더러 (예: 결말에서 '고양이'가 거울에 안 보이게)
    public void SetHiddenInReflection(Renderer[] renderers)
    {
        hiddenInReflection.Clear();

        if (renderers == null)
            return;

        foreach (Renderer r in renderers)
        {
            if (r != null)
                hiddenInReflection.Add(r);
        }
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
        RestoreHidden();
    }

    void OnBeginCameraRendering(ScriptableRenderContext context, Camera cam)
    {
        if (cam != reflectionCamera || hiddenInReflection.Count == 0)
            return;

        foreach (Renderer r in hiddenInReflection)
        {
            if (r != null && r.enabled)
            {
                r.enabled = false;
                hiddenThisFrame.Add(r);
            }
        }
    }

    void OnEndCameraRendering(ScriptableRenderContext context, Camera cam)
    {
        if (cam != reflectionCamera)
            return;

        RestoreHidden();
    }

    void RestoreHidden()
    {
        foreach (Renderer r in hiddenThisFrame)
        {
            if (r != null)
                r.enabled = true;
        }

        hiddenThisFrame.Clear();
    }

    void LateUpdate()
    {
        if (reflectionCamera == null)
            return;

        bool shouldRender = ShouldRender();

        if (reflectionCamera.enabled != shouldRender)
            reflectionCamera.enabled = shouldRender;

        if (shouldRender)
            UpdateReflectionCamera();
    }

    // 거울이 가깝고, 앞쪽에 있고, 화면에 보일 때만
    bool ShouldRender()
    {
        if (!playerCamera.isActiveAndEnabled)
            return false;

        Vector3 eye = playerCamera.transform.position;
        Vector3 normal = -mirror.forward; // Quad 앞면 방향 (방 쪽)

        if (Vector3.Dot(eye - mirror.position, normal) < 0.02f)
            return false;

        Bounds bounds = mirrorRenderer.bounds;

        if (Vector3.Distance(eye, bounds.ClosestPoint(eye)) > maxDistance)
            return false;

        GeometryUtility.CalculateFrustumPlanes(playerCamera, frustumPlanes);
        return GeometryUtility.TestPlanesAABB(frustumPlanes, bounds);
    }

    // 플레이어 눈을 거울 면 기준으로 대칭시킨 위치에서, 거울 테두리에 딱 맞는 화면을 찍음
    void UpdateReflectionCamera()
    {
        Vector3 normal = -mirror.forward;
        Vector3 eye = playerCamera.transform.position;

        float distance = Vector3.Dot(eye - mirror.position, normal);
        distance = Mathf.Max(distance, 0.02f);

        Vector3 reflectedEye = eye - 2f * distance * normal;
        Quaternion rotation = Quaternion.LookRotation(normal, mirror.up);

        reflectionCamera.transform.SetPositionAndRotation(reflectedEye, rotation);

        // 거울 네 모서리를 반사 카메라 기준으로 계산
        Quaternion inverse = Quaternion.Inverse(rotation);
        float near = distance + clipOffset;
        float far = near + farDistance;

        float left = float.MaxValue;
        float right = float.MinValue;
        float bottom = float.MaxValue;
        float top = float.MinValue;

        for (int ix = 0; ix < 2; ix++)
        {
            for (int iy = 0; iy < 2; iy++)
            {
                Vector3 corner = mirror.TransformPoint(ix - 0.5f, iy - 0.5f, 0f);
                Vector3 local = inverse * (corner - reflectedEye);

                float depth = Mathf.Max(local.z, 0.001f);
                float x = local.x * near / depth;
                float y = local.y * near / depth;

                left = Mathf.Min(left, x);
                right = Mathf.Max(right, x);
                bottom = Mathf.Min(bottom, y);
                top = Mathf.Max(top, y);
            }
        }

        reflectionCamera.nearClipPlane = near;
        reflectionCamera.farClipPlane = far;
        reflectionCamera.projectionMatrix = Matrix4x4.Frustum(left, right, bottom, top, near, far);
    }

    void OnDestroy()
    {
        if (reflectionCamera != null)
            Destroy(reflectionCamera.gameObject);

        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
        }

        if (mirrorMaterial != null)
            Destroy(mirrorMaterial);
    }
}