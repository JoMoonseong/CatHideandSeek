using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 전등갓 모양의 얇은 덮개를 자동으로 만든다.
// - Curve 0   : 원뿔대 (스탠드 갓처럼 옆면이 곧은 모양)
// - Curve 1   : 돔 (천장 조명처럼 둥근 그릇 모양)
// 갓보다 아주 살짝 크게 만들어 겉에 씌우고, 밤에 빛나는 머티리얼을 넣어 "갓이 빛나는" 효과를 낸다.
// 값을 바꾸면 Scene 창에서 바로 모양이 바뀐다.
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class LampShadeShell : MonoBehaviour
{
    [Header("Shape (갓 크기에 맞추기)")]
    [Tooltip("갓 윗부분 반지름 (m). 돔이면 꼭대기 목 부분 크기")]
    public float topRadius = 0.12f;
    [Tooltip("갓 아랫부분 반지름 (m)")]
    public float bottomRadius = 0.2f;
    [Tooltip("갓 높이 (m)")]
    public float height = 0.25f;
    [Tooltip("옆면의 둥근 정도. 0 = 곧은 원뿔대, 1 = 둥근 돔")]
    [Range(0f, 1f)] public float curve = 0f;
    [Tooltip("둘레 면 개수. 원래 갓이 각진 로우폴리면 비슷한 개수로 (예: 8~12)")]
    [Range(6, 64)] public int segments = 24;
    [Tooltip("세로 줄 개수. 둥글게(Curve) 할수록 늘리기")]
    [Range(1, 16)] public int rings = 6;

    [Header("Options")]
    [Tooltip("안쪽 면도 만들기 (아래에서 올려다봐도 갓 안쪽이 빛남)")]
    public bool doubleSided = true;
    [Tooltip("윗면 막기")]
    public bool capTop = false;
    [Tooltip("아랫면 막기 (갓 아래가 막힌 모델이면 켜기)")]
    public bool capBottom = false;

    private Mesh mesh;

    void OnEnable()
    {
        Build();

        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
    }

    void OnValidate()
    {
        topRadius = Mathf.Max(0.001f, topRadius);
        bottomRadius = Mathf.Max(0.001f, bottomRadius);
        height = Mathf.Max(0.001f, height);
        Build();
    }

    // t: 0 = 위, 1 = 아래
    float RadiusAt(float t)
    {
        float straight = t;
        float dome = Mathf.Sin(t * Mathf.PI * 0.5f);   // 위에서 빠르게 넓어지고 아래에서 완만해짐
        float shape = Mathf.Lerp(straight, dome, curve);
        return Mathf.Lerp(topRadius, bottomRadius, shape);
    }

    void Build()
    {
        if (mesh == null)
        {
            mesh = new Mesh { name = "LampShadeShell" };
            mesh.hideFlags = HideFlags.DontSave;
        }

        mesh.Clear();

        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();

        float halfHeight = height * 0.5f;
        int ringCount = Mathf.Max(1, curve > 0.001f ? rings : 1);

        AddSide(vertices, uvs, triangles, halfHeight, ringCount, false);

        if (doubleSided)
            AddSide(vertices, uvs, triangles, halfHeight, ringCount, true);

        if (capTop)
            AddCap(vertices, uvs, triangles, halfHeight, RadiusAt(0f), true);

        if (capBottom)
            AddCap(vertices, uvs, triangles, -halfHeight, RadiusAt(1f), false);

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void AddSide(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles,
                 float halfHeight, int ringCount, bool inside)
    {
        int start = vertices.Count;
        int columns = segments + 1;

        for (int r = 0; r <= ringCount; r++)
        {
            float t = (float)r / ringCount;
            float radius = RadiusAt(t);
            float y = Mathf.Lerp(halfHeight, -halfHeight, t);

            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments;
                float angle = u * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

                vertices.Add(dir * radius + Vector3.up * y);
                uvs.Add(new Vector2(u, 1f - t));
            }
        }

        for (int r = 0; r < ringCount; r++)
        {
            for (int i = 0; i < segments; i++)
            {
                int top0 = start + r * columns + i;
                int top1 = top0 + 1;
                int bottom0 = top0 + columns;
                int bottom1 = bottom0 + 1;

                if (!inside)
                {
                    triangles.Add(top0); triangles.Add(top1); triangles.Add(bottom0);
                    triangles.Add(bottom0); triangles.Add(top1); triangles.Add(bottom1);
                }
                else
                {
                    triangles.Add(top0); triangles.Add(bottom0); triangles.Add(top1);
                    triangles.Add(bottom0); triangles.Add(bottom1); triangles.Add(top1);
                }
            }
        }
    }

    void AddCap(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles,
                float y, float radius, bool facingUp)
    {
        int center = vertices.Count;

        vertices.Add(new Vector3(0f, y, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));

        for (int i = 0; i <= segments; i++)
        {
            float angle = (float)i / segments * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            vertices.Add(dir * radius + Vector3.up * y);
            uvs.Add(new Vector2(dir.x * 0.5f + 0.5f, dir.z * 0.5f + 0.5f));
        }

        for (int i = 0; i < segments; i++)
        {
            int a = center + 1 + i;
            int b = a + 1;

            if (facingUp)
            {
                triangles.Add(center); triangles.Add(b); triangles.Add(a);
            }
            else
            {
                triangles.Add(center); triangles.Add(a); triangles.Add(b);
            }
        }
    }
}