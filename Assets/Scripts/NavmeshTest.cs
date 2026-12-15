using UnityEngine;

public class NavmeshTest : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        UnityEngine.AI.NavMeshTriangulation mesh =
            UnityEngine.AI.NavMesh.CalculateTriangulation();

        Debug.Log("NavMesh 정점 수: " + mesh.vertices.Length);
        Debug.Log("NavMesh 삼각형 수: " + mesh.indices.Length / 3);

        bool found = UnityEngine.AI.NavMesh.SamplePosition(
            new Vector3(0, 0, 0),
            out UnityEngine.AI.NavMeshHit hit,
            5f,
            UnityEngine.AI.NavMesh.AllAreas
        );

        Debug.Log("NavMesh 탐색 성공: " + found);
    }
    

    // Update is called once per frame
    void Update()
    {
        
    }
}
