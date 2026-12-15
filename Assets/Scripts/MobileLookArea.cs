using UnityEngine;
using UnityEngine.EventSystems;

// 화면 오른쪽 시점 회전용 터치 영역
// 버튼(PeekButton 등) 위에서 시작한 터치는 버튼이 먼저 받으므로 카메라가 돌지 않는다.
public class MobileLookArea : MonoBehaviour,
    IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private int activePointerId = -1;
    private Vector2 accumulatedDelta;

    public bool IsTouching => activePointerId != -1;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointerId != -1)
            return;

        activePointerId = eventData.pointerId;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId)
            return;

        accumulatedDelta += eventData.delta;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId)
            return;

        activePointerId = -1;
    }

    void OnDisable()
    {
        activePointerId = -1;
        accumulatedDelta = Vector2.zero;
    }

    // 지난 프레임 이후 드래그한 양(픽셀)을 가져오고 초기화
    public Vector2 ConsumeDelta()
    {
        Vector2 delta = accumulatedDelta;
        accumulatedDelta = Vector2.zero;
        return delta;
    }
}