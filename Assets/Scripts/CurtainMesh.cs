using UnityEngine;

// 주름진 커튼을 코드로 만들어 주는 스크립트 (모델링 필요 없음)
// - 빈 오브젝트에 붙이면 커튼 모양이 바로 생김 (에디터에서도 보임)
// - 오브젝트 위치 = 커튼 '윗부분 가운데' (커튼 봉 위치)
// - 낮에는 열리고 밤에는 닫히게 할 수 있음 (DayNightManager 연결 시)
// - 밤에 아주 살짝 흔들리게 할 수 있음
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class CurtainMesh : MonoBehaviour
{
    public enum GatherSide { Left, Right }

    [Header("Shape")]
    [Tooltip("다 펼쳤을 때 폭 (m)")]
    public float width = 0.9f;
    [Tooltip("길이 (m)")]
    public float height = 1.9f;
    [Tooltip("주름 개수")]
    public int folds = 7;
    [Tooltip("주름 깊이 (m)")]
    public float foldDepth = 0.06f;
    [Tooltip("아래로 갈수록 주름이 벌어지는 정도")]
    public float bottomFlare = 1.3f;
    [Range(4, 16)] public int segmentsPerFold = 8;
    [Range(4, 30)] public int heightSegments = 12;

    [Header("Open / Close")]
    [Tooltip("어느 쪽으로 걷히는지 (왼쪽 커튼 = Left, 오른쪽 커튼 = Right)")]
    public GatherSide gatherSide = GatherSide.Left;
    [Tooltip("0 = 닫힘, 1 = 다 걷힘")]
    [Range(0f, 0.85f)] public float openAmount = 0f;

    [Header("Day / Night (선택)")]
    [Tooltip("연결하면 낮/밤에 맞춰 자동으로 열고 닫음")]
    public DayNightManager dayNightManager;
    [Range(0f, 0.85f)] public float dayOpen = 0.7f;
    [Range(0f, 0.85f)] public float nightOpen = 0f;
    [Tooltip("열고 닫히는 속도")]
    public float openSpeed = 1.5f;

    [Header("Sway (흔들림)")]
    [Tooltip("평소 흔들림 (m). 0이면 가만히")]
    public float swayAmount = 0.005f;
    [Tooltip("밤 흔들림 (m). 바람도 없는데 살짝 움직이면 섬뜩함")]
    public float nightSwayAmount = 0.02f;
    public float swaySpeed = 0.8f;

    private Mesh mesh;
    private Vector3[] vertices;
    private int columns;
    private int rows;
    private float currentSway;

    void OnEnable()
    {
        Build();
    }

    void OnValidate()
    {
        folds = Mathf.Max(1, folds);
        width = Mathf.Max(0.05f, width);
        height = Mathf.Max(0.05f, height);
        Build();
    }

    void Update()
    {
        bool night =
            dayNightManager != null &&
            dayNightManager.currentTime == DayNightManager.TimeOfDay.Night;

        float targetSway = night ? nightSwayAmount : swayAmount;

        if (Application.isPlaying)
        {
            if (dayNightManager != null)
            {
                float target = night ? nightOpen : dayOpen;
                openAmount = Mathf.MoveTowards(openAmount, target, openSpeed * 0.5f * Time.deltaTime);
            }

            currentSway = Mathf.MoveTowards(currentSway, targetSway, 0.02f * Time.deltaTime);
        }
        else
        {
            currentSway = 0f;
        }

        UpdateVertices();
    }

    // 다른 스크립트에서 열고 닫기 (예: 결말에서 확 걷히게)
    public void SetOpen(float amount)
    {
        openAmount = Mathf.Clamp(amount, 0f, 0.85f);
        dayNightManager = null; // 수동으로 정했으면 자동 낮/밤 끔
    }

    void Build()
    {
        MeshFilter filter = GetComponent<MeshFilter>();

        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = "CurtainMesh";
            mesh.hideFlags = HideFlags.DontSave;
        }

        columns = folds * segmentsPerFold + 1;
        rows = heightSegments + 1;

        int frontCount = columns * rows;
        vertices = new Vector3[frontCount * 2];
        Vector2[] uvs = new Vector2[frontCount * 2];
        int[] triangles = new int[(columns - 1) * (rows - 1) * 12];

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                int i = y * columns + x;
                Vector2 uv = new Vector2((float)x / (columns - 1), 1f - (float)y / (rows - 1));
                uvs[i] = uv;
                uvs[i + frontCount] = uv;
            }
        }

        int t = 0;

        for (int y = 0; y < rows - 1; y++)
        {
            for (int x = 0; x < columns - 1; x++)
            {
                int a = y * columns + x;
                int b = a + 1;
                int c = a + columns;
                int d = c + 1;

                // 앞면
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
                triangles[t++] = b; triangles[t++] = d; triangles[t++] = c;

                // 뒷면 (반대 방향)
                int o = frontCount;
                triangles[t++] = a + o; triangles[t++] = c + o; triangles[t++] = b + o;
                triangles[t++] = b + o; triangles[t++] = c + o; triangles[t++] = d + o;
            }
        }

        mesh.Clear();
        UpdateVertices(false);
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        filter.sharedMesh = mesh;
    }

    void UpdateVertices(bool apply = true)
    {
        if (mesh == null || vertices == null || vertices.Length != columns * rows * 2)
            return;

        int frontCount = columns * rows;
        float open = Mathf.Clamp(openAmount, 0f, 0.85f);
        float spread = 1f - open;                    // 펼쳐진 비율
        float depth = foldDepth * (1f + open * 2.2f); // 걷히면 주름이 깊어짐
        float time = Application.isPlaying ? Time.time : 0f;
        float side = gatherSide == GatherSide.Left ? -1f : 1f;

        for (int y = 0; y < rows; y++)
        {
            float v = (float)y / (rows - 1);         // 0 = 위, 1 = 아래
            float flare = Mathf.Lerp(1f, bottomFlare, v);

            for (int x = 0; x < columns; x++)
            {
                float u = (float)x / (columns - 1);  // 0 ~ 1

                // 걷히는 쪽 끝을 기준으로 폭을 줄임
                float edge = side * width * 0.5f;
                float px = Mathf.Lerp(edge, -edge, u);
                px = edge + (px - edge) * spread * Mathf.Lerp(1f, 1.08f, v * open);

                float wave = Mathf.Sin(u * folds * Mathf.PI * 2f);
                float pz = wave * depth * 0.5f * flare;

                // 흔들림 (아래쪽일수록 많이)
                if (currentSway > 0f)
                {
                    float w = v * v;
                    pz += Mathf.Sin(time * swaySpeed + u * 3.1f) * currentSway * w;
                    px += Mathf.Sin(time * swaySpeed * 0.7f + v * 2f) * currentSway * 0.4f * w;
                }

                Vector3 p = new Vector3(px, -v * height, pz);
                int i = y * columns + x;
                vertices[i] = p;
                vertices[i + frontCount] = p;
            }
        }

        if (!apply)
            return;

        mesh.vertices = vertices;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}