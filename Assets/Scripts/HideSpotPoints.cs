using UnityEngine;

// 각 HideSpot 오브젝트에 붙이는 "숨는 방법" 설정
// 이 컴포넌트가 없는 HideSpot은 예전처럼 HideSpot으로 바로 이동해서 숨는다.
public class HideSpotPoints : MonoBehaviour
{
    [Header("Points (HideSpot의 자식 빈 오브젝트)")]
    [Tooltip("가구 앞에서 잠깐 멈출 위치 (바닥, NavMesh 위)")]
    public Transform approachPoint;

    [Tooltip("선택: 가구 안쪽/뒤쪽 공간의 입구. 비워 두면 ApproachPoint에서 HideSpot으로 바로 들어감")]
    public Transform entryPoint;

    [Tooltip("선택: 발견됐을 때 가구 밖으로 빠져나갈 지점. 비워 두면 EntryPoint로 빠져나감 (둘 다 없으면 EscapeTarget으로 바로)")]
    public Transform escapePoint;

    [Header("Pause At Approach")]
    [Tooltip("멈춰 있는 최소 시간 (초)")]
    public float pauseMin = 0.3f;
    [Tooltip("멈춰 있는 최대 시간 (초). 매번 이 사이에서 랜덤")]
    public float pauseMax = 0.8f;
    [Tooltip("멈춰 있는 동안 입구 쪽으로 몸을 돌릴지")]
    public bool faceEntryDuringPause = true;
    [Tooltip("멈춰서 몸을 돌리는 속도 (도/초). 너무 빠르면 발이 미끄러져 보임")]
    public float pauseTurnSpeed = 150f;

    [Header("Entry (살금살금 들어가기)")]
    [Tooltip("진입할 때 Crouch Walk 애니메이션 사용 (Animator에 Crouch 파라미터가 있어야 함)")]
    public bool useCrouchWalk = true;
    [Tooltip("진입할 때 이동 속도 (m/s). 평소 걷기는 CatMovement의 Normal Speed")]
    public float entrySpeed = 0.6f;
    [Tooltip("진입할 때 애니메이션 재생 속도 (1 = 보통). Crouch Walk 사용 시 1부터 시작해서 조절")]
    [Range(0.2f, 1f)] public float entryAnimationSpeed = 0.45f;

    // Scene 창에서 HideSpot을 선택하면 경로를 선으로 보여 준다
    void OnDrawGizmosSelected()
    {
        Vector3 hidePosition = transform.position;

        if (approachPoint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(approachPoint.position, 0.12f);
        }

        if (entryPoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(entryPoint.position, 0.1f);
        }

        if (escapePoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(escapePoint.position, 0.1f);
            Gizmos.DrawLine(hidePosition, escapePoint.position);
        }

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(hidePosition, 0.1f);
        Gizmos.DrawLine(hidePosition, hidePosition + transform.forward * 0.4f);

        Gizmos.color = Color.white;

        if (approachPoint != null && entryPoint != null)
        {
            Gizmos.DrawLine(approachPoint.position, entryPoint.position);
            Gizmos.DrawLine(entryPoint.position, hidePosition);
        }
        else if (approachPoint != null)
        {
            Gizmos.DrawLine(approachPoint.position, hidePosition);
        }
    }

    void OnValidate()
    {
        if (pauseMax < pauseMin)
            pauseMax = pauseMin;

        if (entrySpeed < 0.1f)
            entrySpeed = 0.1f;
    }
}