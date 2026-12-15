using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 3f;

    [Header("Camera")]
    public float mouseSensitivity = 0.15f;
    public Camera playerCamera;

    [Header("Mobile")]
    [Tooltip("에디터에서 모바일 조작을 테스트할 때 켜기 (실제 Android에서는 자동으로 모바일 조작)")]
    public bool forceMobileControls = false;
    [Tooltip("Canvas > MobileControls (조이스틱 + 시점 영역을 묶은 부모)")]
    public GameObject mobileControlsRoot;
    public MobileJoystick moveJoystick;
    public MobileLookArea lookArea;
    [Tooltip("화면 세로 길이만큼 드래그했을 때 회전하는 각도 (해상도와 무관)")]
    public float touchLookSensitivity = 150f;
    [Tooltip("위아래 드래그 방향 반전")]
    public bool invertTouchY = false;

    private CharacterController controller;
    private float verticalVelocity;
    private float cameraPitch;

    private bool UseMobileControls =>
        Application.isMobilePlatform || forceMobileControls;

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        // 시작할 때 모바일 UI 표시 여부 결정
        // (이 컴포넌트가 꺼진 채로 시작해도 Awake는 실행됨)
        if (mobileControlsRoot != null)
            mobileControlsRoot.SetActive(UseMobileControls && enabled);
    }

    // 컷신/살펴보기/우유 마시기가 끝나 조작이 돌아오면 모바일 UI도 다시 표시
    void OnEnable()
    {
        if (mobileControlsRoot != null && UseMobileControls)
            mobileControlsRoot.SetActive(true);

        // 꺼져 있는 동안 쌓인 드래그 값 버리기
        if (lookArea != null)
            lookArea.ConsumeDelta();
    }

    // 조작이 막히면 모바일 UI 숨기기 (조이스틱 입력도 자동 초기화됨)
    void OnDisable()
    {
        if (mobileControlsRoot != null)
            mobileControlsRoot.SetActive(false);
    }

    void Start()
    {
        if (playerCamera != null)
        {
            cameraPitch =
                playerCamera.transform.localEulerAngles.x;

            if (cameraPitch > 180f)
                cameraPitch -= 360f;
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        SetCursorLocked(!UseMobileControls);
#endif

        if (UseMobileControls && (moveJoystick == null || lookArea == null))
        {
            Debug.LogWarning(
                "PlayerController: 모바일 조작인데 Move Joystick 또는 Look Area가 비어 있어!"
            );
        }
    }

    void Update()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        if (UseMobileControls)
            SetCursorLocked(false);   // 에디터 모바일 테스트: 커서는 항상 풀어 둠
        else
            UpdateCursor();
#endif

        Move();
        Look();
    }

    void UpdateCursor()
    {
        // Alt를 누르는 동안 커서 사용
        bool altHeld =
            Keyboard.current != null &&
            (Keyboard.current.leftAltKey.isPressed ||
             Keyboard.current.rightAltKey.isPressed);

        SetCursorLocked(!altHeld);
    }

    void SetCursorLocked(bool locked)
    {
        CursorLockMode newState = locked
            ? CursorLockMode.Locked
            : CursorLockMode.None;

        if (Cursor.lockState != newState)
            Cursor.lockState = newState;

        Cursor.visible = !locked;
    }

    void Move()
    {
        Vector2 input = Vector2.zero;

        // 키보드 (PC / 에디터)
        // 모바일에는 키보드가 없으므로 없을 때는 건너뛰기만 하고
        // 중력 처리는 계속 실행한다
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed)
                input.y += 1f;

            if (Keyboard.current.sKey.isPressed)
                input.y -= 1f;

            if (Keyboard.current.aKey.isPressed)
                input.x -= 1f;

            if (Keyboard.current.dKey.isPressed)
                input.x += 1f;
        }

        // 가상 조이스틱 (모바일)
        if (UseMobileControls && moveJoystick != null)
            input += moveJoystick.Value;

        input = Vector2.ClampMagnitude(input, 1f);

        Vector3 direction =
            transform.right * input.x +
            transform.forward * input.y;

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity -= 9.81f * Time.deltaTime;

        Vector3 velocity = direction * moveSpeed;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);
    }

    void Look()
    {
        if (playerCamera == null)
            return;

        if (UseMobileControls)
        {
            LookTouch();
            return;
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        if (Mouse.current == null ||
            Cursor.lockState != CursorLockMode.Locked)
            return;

        Vector2 delta = Mouse.current.delta.ReadValue();

        ApplyLook(
            delta.x * mouseSensitivity,
            delta.y * mouseSensitivity
        );
#endif
    }

    void LookTouch()
    {
        if (lookArea == null)
            return;

        Vector2 delta = lookArea.ConsumeDelta();

        if (delta == Vector2.zero)
            return;

        // 화면 세로 크기 기준으로 바꿔서 해상도가 달라도 같은 느낌
        float scale = touchLookSensitivity / Mathf.Max(1f, Screen.height);
        float pitchSign = invertTouchY ? -1f : 1f;

        ApplyLook(
            delta.x * scale,
            delta.y * scale * pitchSign
        );
    }

    void ApplyLook(float yawDegrees, float pitchDegrees)
    {
        transform.Rotate(Vector3.up * yawDegrees);

        cameraPitch -= pitchDegrees;
        cameraPitch = Mathf.Clamp(cameraPitch, -80f, 80f);

        playerCamera.transform.localRotation =
            Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    // 다른 스크립트에서 카메라 방향을 복원할 때 사용
    public void SyncCameraPitch()
    {
        if (playerCamera == null)
            return;

        cameraPitch = playerCamera.transform.localEulerAngles.x;

        if (cameraPitch > 180f)
            cameraPitch -= 360f;

        cameraPitch = Mathf.Clamp(cameraPitch, -80f, 80f);
    }
}