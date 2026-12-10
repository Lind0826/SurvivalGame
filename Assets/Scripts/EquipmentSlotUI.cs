
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class EquipmentSlotUI : MonoBehaviour
{
    [Header("슬롯 정보")]
    public EquipmentSlotType slotType;

    [Header("카드 이름 표시")]
    public TMP_Text cardText;

    [Header("장비 이미지 표시")]
    public Image itemImage;
    public Sprite emptySlotSprite;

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
        if (cardText != null)
        {
            cardText.text = "";
        }

        // 인벤토리 장착 슬롯에 툴팁 기능 연결
        if (inventoryUI != null)
        {
            EquipmentCardTooltip tooltip =
                GetComponent<EquipmentCardTooltip>();

            if (tooltip == null)
            {
                tooltip =
                    gameObject.AddComponent<EquipmentCardTooltip>();
            }

            tooltip.Initialize(card, inventoryUI);

            if (card == null)
            {
                inventoryUI.HideTooltip();
            }
        }

        // 기존 장비 이미지 표시
        if (itemImage == null) return;

        if (card == null)
        {
            itemImage.sprite = emptySlotSprite;
            itemImage.enabled = (emptySlotSprite != null);
            return;
        }

        itemImage.sprite = card.icon;
        itemImage.enabled = (card.icon != null);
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
