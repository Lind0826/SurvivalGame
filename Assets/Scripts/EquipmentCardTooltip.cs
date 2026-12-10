
using UnityEngine;
using UnityEngine.EventSystems;

public class EquipmentCardTooltip : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    private EquipmentCard card;
    private EquipmentCardInventoryUI inventoryUI;

    // 카드 데이터 및 인벤토리 연결
    public void Initialize(
        EquipmentCard equipmentCard,
        EquipmentCardInventoryUI inventory)
    {
        card = equipmentCard;
        inventoryUI = inventory;
    }

    // 마우스가 카드 위에 올라왔을 때
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (card == null || inventoryUI == null)
            return;

        inventoryUI.ShowTooltip(card);
    }

    // 마우스가 카드에서 벗어났을 때
    public void OnPointerExit(PointerEventData eventData)
    {
        if (inventoryUI == null)
            return;

        inventoryUI.HideTooltip();
    }
}
