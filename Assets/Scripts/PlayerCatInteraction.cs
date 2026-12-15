
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCatInteraction : MonoBehaviour
{
    [Header("Interaction")]
    public Camera playerCamera;
    public float interactionDistance = 2.5f;

    void Update()
    {
if (Keyboard.current == null ||
        !Keyboard.current.eKey.wasPressedThisFrame)
        return;

    Debug.Log("E키 입력 성공!");

    if (playerCamera == null)
    {
        Debug.LogWarning("Player Camera가 연결되지 않았어!");
        return;
    }

    Ray ray = new Ray(
        playerCamera.transform.position,
        playerCamera.transform.forward
    );

    if (Physics.Raycast(ray, out RaycastHit hit,
        interactionDistance))
    {
        Debug.Log("Raycast 감지: " + hit.collider.name);

        CatMovement cat =
            hit.collider.GetComponentInParent<CatMovement>();

        if (cat != null)
        {
            Debug.Log("고양이를 발견했어!");
        }
        else
        {
            Debug.Log("고양이가 아닌 물체를 바라보고 있어.");
        }
    }
    else
        {
        Debug.Log("Raycast가 아무것도 감지하지 못했어.");
        }
    }
}
