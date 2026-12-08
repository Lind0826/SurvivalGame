
using UnityEngine;

public class LobbyEquipmentDisplay : MonoBehaviour
{
    [Header("로비 장착 슬롯")]
    [SerializeField] private EquipmentSlotUI weaponSlot;
    [SerializeField] private EquipmentSlotUI armorSlot;
    [SerializeField] private EquipmentSlotUI magicCircleSlot;

    private void Start()
    {
        RefreshDisplay();
    }

    public void RefreshDisplay()
    {
        EquipmentCardManager manager = EquipmentCardManager.Instance;

        if (manager == null)
        {
            Debug.LogWarning("EquipmentCardManager를 찾을 수 없습니다.");
            return;
        }

        if (weaponSlot != null)
            weaponSlot.UpdateSlot(manager.EquippedCards[0]);

        if (armorSlot != null)
            armorSlot.UpdateSlot(manager.EquippedCards[1]);

        if (magicCircleSlot != null)
            magicCircleSlot.UpdateSlot(manager.EquippedCards[2]);
    }
}
