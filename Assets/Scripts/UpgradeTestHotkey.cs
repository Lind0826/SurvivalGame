using UnityEngine;

// F1: 선택 속성 정령 지급. F3/F5/F6: 장착 장비 강화. F7: 강화 초기화. F8: 속성 변경.
public class UpgradeTestHotkey : MonoBehaviour
{
    [SerializeField] private int giveCount = 8;

    private ElementType testElement = ElementType.Fire;

    private void Update()
    {
        var upg = EquipmentUpgradeManager.Instance;
        if (upg == null) return;

        if (Input.GetKeyDown(KeyCode.F1))
        {
            SpiritRewardManager.Instance?.GrantSpirits(testElement, giveCount);
        }
        else if (Input.GetKeyDown(KeyCode.F3))
        {
            EnhanceEquippedSlot(0);
        }
        else if (Input.GetKeyDown(KeyCode.F5))
        {
            EnhanceEquippedSlot(1);
        }
        else if (Input.GetKeyDown(KeyCode.F6))
        {
            EnhanceEquippedSlot(2);
        }
        else if (Input.GetKeyDown(KeyCode.F7))
        {
            ResetEquippedEnhance();
        }
        else if (Input.GetKeyDown(KeyCode.F8))
        {
            testElement = NextElement(testElement);
            Debug.Log($"테스트 속성 전환: {testElement}");
        }
    }

    private void EnhanceEquippedSlot(int slotIndex)
    {
        var cardMgr = EquipmentCardManager.Instance;
        if (cardMgr == null) return;

        EquipmentCard card = cardMgr.EquippedCards[slotIndex];
        if (card == null)
        {
            Debug.LogWarning("테스트: 해당 슬롯에 장착한 장비가 없습니다. 먼저 장비를 장착하세요.");
            return;
        }

        cardMgr.EnhanceCard(card);
    }

    private void ResetEquippedEnhance()
    {
        var cardMgr = EquipmentCardManager.Instance;
        if (cardMgr == null) return;

        for (int i = 0; i < cardMgr.EquippedCards.Length; i++)
        {
            EquipmentCard card = cardMgr.EquippedCards[i];
            if (card == null) continue;

            card.enhanceLevel = 0;
            // 해제 후 다시 장착해서 장비 시스템·플레이어 능력치·궤도 표시에 반영
            cardMgr.UnequipCard(i);
            cardMgr.EquipCard(card);
        }

        Debug.Log("테스트: 장착한 장비의 강화 단계를 모두 +0으로 초기화");
    }

    private static ElementType NextElement(ElementType current)
    {
        return current switch
        {
            ElementType.Fire => ElementType.Water,
            ElementType.Water => ElementType.Wind,
            ElementType.Wind => ElementType.Earth,
            _ => ElementType.Fire
        };
    }
}
