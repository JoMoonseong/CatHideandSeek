using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class InteractionManager : MonoBehaviour
{
    [Header("Interaction Scripts")]
    public FurniturePeek furniturePeek;
    public FridgeDoor fridgeDoor;
    public DrinkInteraction drinkInteraction;
    [Tooltip("선택: 침대에서 '눕기' (낮 숨바꼭질이 끝난 뒤에만 표시)")]
    public SleepSequence sleepSequence;
    [Tooltip("선택: 베란다 미닫이 문")]
    public Balcony_Door verandaDoor;
    [Tooltip("선택: 저녁 빨래 걷기")]
    public EveningSequence eveningSequence;

    [Header("Player")]
    public PlayerController playerController;

    [Header("UI - Existing PeekButton")]
    public Button interactButton;
    public TMP_Text buttonText;

    private enum ActionType
    {
        None,
        Peek,
        Return,
        Open,
        Close,
        Drink,
        Sleep,
        DoorOpen,
        DoorClose,
        Laundry
    }

    private ActionType currentAction = ActionType.None;

    void Start()
    {
        if (interactButton == null)
        {
            Debug.LogError(
                "InteractionManager: PeekButton을 연결해 주세요."
            );
            return;
        }

        interactButton.onClick.AddListener(OnButtonClick);
        interactButton.gameObject.SetActive(false);
    }

    void Update()
    {
        RefreshAction();

#if UNITY_EDITOR || UNITY_STANDALONE
        if (Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            ExecuteAction();
        }
#endif
    }

    void RefreshAction()
    {
        ActionType next = ActionType.None;

        // 살펴보기 중에는 돌아가기만 허용
        if (furniturePeek != null &&
            furniturePeek.IsPeeking)
        {
            if (!furniturePeek.IsMoving)
                next = ActionType.Return;
        }
        else if (furniturePeek != null &&
                 furniturePeek.IsMoving)
        {
            next = ActionType.None;
        }
        else if (CanInteractNormally())
        {
            // 우유병을 바라보고 있다면 마시기 우선
            if (drinkInteraction != null &&
                drinkInteraction.CanInteract())
            {
                next = ActionType.Drink;
            }
            else if (fridgeDoor != null &&
                     fridgeDoor.CanInteract())
            {
                next = fridgeDoor.IsOpen
                    ? ActionType.Close
                    : ActionType.Open;
            }
            else if (eveningSequence != null &&
                     eveningSequence.CanCollectLaundry())
            {
                next = ActionType.Laundry;
            }
            else if (verandaDoor != null &&
                     verandaDoor.CanInteract())
            {
                next = verandaDoor.IsOpen
                    ? ActionType.DoorClose
                    : ActionType.DoorOpen;
            }
            else if (furniturePeek != null &&
                     furniturePeek.CanInteract())
            {
                next = ActionType.Peek;
            }
            else if (sleepSequence != null &&
                     sleepSequence.CanSleep())
            {
                next = ActionType.Sleep;
            }
        }

        currentAction = next;
        UpdateButton();
    }

    bool CanInteractNormally()
    {
        if (playerController != null &&
            !playerController.enabled)
            return false;

        if (drinkInteraction != null &&
            drinkInteraction.IsDrinking)
            return false;

        if (fridgeDoor != null &&
            fridgeDoor.IsMoving)
            return false;

        if (verandaDoor != null &&
            verandaDoor.IsMoving)
            return false;

        return true;
    }

    void UpdateButton()
    {
        if (interactButton == null)
            return;

        bool visible = currentAction != ActionType.None;

        if (interactButton.gameObject.activeSelf != visible)
            interactButton.gameObject.SetActive(visible);

        if (!visible)
            return;

        interactButton.interactable = true;

        if (buttonText == null)
            return;

        switch (currentAction)
        {
            case ActionType.Peek:
                buttonText.text = "살펴보기";
                break;

            case ActionType.Return:
                buttonText.text = "돌아가기";
                break;

            case ActionType.Open:
                buttonText.text = "열기";
                break;

            case ActionType.Close:
                buttonText.text = "닫기";
                break;

            case ActionType.Drink:
                buttonText.text = "마시기";
                break;

            case ActionType.Sleep:
                buttonText.text = "눕기";
                break;

            case ActionType.DoorOpen:
                buttonText.text = "문 열기";
                break;

            case ActionType.DoorClose:
                buttonText.text = "문 닫기";
                break;

            case ActionType.Laundry:
                buttonText.text = eveningSequence != null
                    ? eveningSequence.ButtonText
                    : "빨래 걷기";
                break;
        }
    }

    void OnButtonClick()
    {
        ExecuteAction();
    }

    void ExecuteAction()
    {
        RefreshAction();

        switch (currentAction)
        {
            case ActionType.Peek:
            case ActionType.Return:
                furniturePeek?.Interact();
                break;

            case ActionType.Open:
            case ActionType.Close:
                fridgeDoor?.Interact();
                break;

            case ActionType.Drink:
                drinkInteraction?.Interact();
                break;

            case ActionType.Sleep:
                sleepSequence?.StartSleep();
                break;

            case ActionType.DoorOpen:
            case ActionType.DoorClose:
                verandaDoor?.Interact();
                break;

            case ActionType.Laundry:
                eveningSequence?.CollectLaundry();
                break;
        }
    }

    void OnDestroy()
    {
        if (interactButton != null)
        {
            interactButton.onClick.RemoveListener(
                OnButtonClick
            );
        }
    }
}