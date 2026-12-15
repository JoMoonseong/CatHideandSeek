using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// 화면 왼쪽 이동용 가상 조이스틱
// 터치한 위치에 조이스틱이 나타나는 방식 (dynamicPosition)
// [추가] 에디터에서는 키보드(WASD / 방향키)로도 조작되고, 조이스틱 핸들이 같이 움직인다 (녹화용)
public class MobileJoystick : MonoBehaviour,
    IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("References")]
    [Tooltip("조이스틱 바깥 원 (이 오브젝트의 자식)")]
    public RectTransform background;
    [Tooltip("손가락을 따라 움직이는 안쪽 원 (Background의 자식)")]
    public RectTransform handle;

    [Header("Settings")]
    [Tooltip("핸들이 움직일 수 있는 최대 거리 (UI 단위). 보통 Background 크기의 절반")]
    public float radius = 100f;
    [Tooltip("켜면 터치한 위치로 조이스틱이 이동")]
    public bool dynamicPosition = true;
    [Tooltip("이 값보다 작게 밀면 입력 없음으로 처리")]
    [Range(0f, 0.5f)] public float deadZone = 0.1f;
    [Tooltip("손을 떼고 있을 때의 투명도")]
    [Range(0f, 1f)] public float idleAlpha = 0.4f;

    [Header("Editor Keyboard (녹화용, 빌드에는 영향 없음)")]
    [Tooltip("에디터에서 WASD / 방향키로 조이스틱을 움직일지")]
    public bool keyboardInEditor = true;
    [Tooltip("키보드 입력 시 핸들이 따라가는 속도. 클수록 빠르게 붙음")]
    public float keyboardSmooth = 8f;

    // -1 ~ 1 범위의 이동 입력 (PlayerController가 읽음)
    public Vector2 Value { get; private set; }

    private RectTransform area;
    private Vector2 defaultBackgroundPosition;
    private CanvasGroup backgroundGroup;
    private int activePointerId = -1;

    // [추가] 마우스 왼쪽 버튼의 pointerId가 -1이라서, 눌림 여부를 따로 기억
    private bool pointerHeld;
    // [추가] 키보드로 움직이는 중인 값 (부드럽게 따라가기용)
    private Vector2 keyboardValue;
    private bool usingKeyboard;

    void Awake()
    {
        area = transform as RectTransform;

        if (background == null || handle == null)
        {
            Debug.LogError(
                "MobileJoystick: Background와 Handle을 연결해 줘!"
            );
            enabled = false;
            return;
        }

        defaultBackgroundPosition = background.anchoredPosition;

        backgroundGroup = background.GetComponent<CanvasGroup>();
        if (backgroundGroup == null)
            backgroundGroup = background.gameObject.AddComponent<CanvasGroup>();

        backgroundGroup.blocksRaycasts = false;
        ResetStick();
    }

    // [추가] 에디터 전용 키보드 조작
    void Update()
    {
#if UNITY_EDITOR
        if (pointerHeld)
            return;

        // 키보드 조작을 끄면, 키보드로 밀려 있던 핸들과 입력값을 바로 초기화
        if (!keyboardInEditor)
        {
            if (usingKeyboard)
                ResetStick();
            return;
        }

        Vector2 target = ReadKeyboard();
        keyboardValue = Vector2.MoveTowards(
            keyboardValue, target, keyboardSmooth * Time.deltaTime);

        if (keyboardValue.sqrMagnitude > 0.0001f)
        {
            usingKeyboard = true;
            handle.anchoredPosition = keyboardValue * radius;
            Value = keyboardValue.magnitude < deadZone ? Vector2.zero : keyboardValue;
            backgroundGroup.alpha = 1f;
        }
        else if (usingKeyboard)
        {
            usingKeyboard = false;
            ResetStick();
        }
#endif
    }

    Vector2 ReadKeyboard()
    {
        Vector2 v = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb == null)
            return Vector2.zero;

        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1f;
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) v.x += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) v.x -= 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v.y += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v.y -= 1f;
#endif

        return Vector2.ClampMagnitude(v, 1f);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (pointerHeld)
            return;

        pointerHeld = true;
        activePointerId = eventData.pointerId;

        // 키보드로 움직이던 중이었다면 터치가 우선
        keyboardValue = Vector2.zero;
        usingKeyboard = false;

        if (dynamicPosition &&
            RectTransformUtility.ScreenPointToWorldPointInRectangle(
                area,
                eventData.position,
                eventData.pressEventCamera,
                out Vector3 worldPoint))
        {
            background.position = worldPoint;
        }

        backgroundGroup.alpha = 1f;
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!pointerHeld || eventData.pointerId != activePointerId)
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 local))
            return;

        Vector2 clamped = Vector2.ClampMagnitude(local, radius);
        handle.anchoredPosition = clamped;

        Vector2 value = radius > 0.01f ? clamped / radius : Vector2.zero;
        Value = value.magnitude < deadZone ? Vector2.zero : value;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!pointerHeld || eventData.pointerId != activePointerId)
            return;

        ResetStick();
    }

    // 화면에서 숨겨지면(컷신 등) 입력이 남아 있지 않게 초기화
    void OnDisable()
    {
        ResetStick();
    }

    void ResetStick()
    {
        activePointerId = -1;
        pointerHeld = false;
        keyboardValue = Vector2.zero;
        usingKeyboard = false;
        Value = Vector2.zero;

        if (handle != null)
            handle.anchoredPosition = Vector2.zero;

        if (background != null && dynamicPosition)
            background.anchoredPosition = defaultBackgroundPosition;

        if (backgroundGroup != null)
            backgroundGroup.alpha = idleAlpha;
    }
}