
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class EquipmentSlotUI : MonoBehaviour
{
    [Header("슬롯 정보")]
    public EquipmentSlotType slotType;

    [Header("카드 이름 표시")]
    public TMP_Text cardText;

    [Header("인벤토리 연결")]
    public EquipmentCardInventoryUI inventoryUI;

    [Header("슬롯 기능")]
    [SerializeField] private bool canUnequip = true;

    private Button slotButton;

    private void Awake()
    {
        slotButton = GetComponent<Button>();

        if (slotButton != null && canUnequip)
        {
            slotButton.onClick.AddListener(UnequipSlot);
        }
    }

    // 장착된 카드 표시
    public void UpdateSlot(EquipmentCard card)
    {
        if (cardText == null) return;

        if (card == null)
        {
            cardText.text = "비어 있음";
            return;
        }

        cardText.text =
            card.itemName + "\n" +
            card.element + "\n" +
            card.enhanceLevel + "강";
    }

    // 슬롯 클릭 시 장비 해제
    private void UnequipSlot()
    {
        EquipmentCardManager manager = EquipmentCardManager.Instance;

        if (manager == null) return;

        int slotIndex = (int)slotType;

        bool success = manager.UnequipCard(slotIndex);

        if (success)
        {
            Debug.Log("장비 해제 완료: " + slotType);

            if (inventoryUI != null)
            {
                inventoryUI.RefreshAfterUnequip();
            }
            else
            {
                UpdateSlot(null);
                Debug.LogWarning("인벤토리 UI가 연결되지 않았습니다.");
            }
        }
    }
}
