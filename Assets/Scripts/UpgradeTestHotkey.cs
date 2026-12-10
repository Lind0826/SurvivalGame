using UnityEngine;

// 테스트용 단축키: 정령 카드 합성 및 장비 강화 연출을 확인한다.
// 강화는 "장착 중인 장비 카드"를 대상으로 하므로, 먼저 인벤토리에서 장비를 장착해야 한다.
//
//  F1 : 테스트 속성 정령 카드(0등급) 8장 지급   (+3까지 올리는 데 7장 필요)
//  F2 : 0등급 카드 2장 → 1등급 1장 합성
//  F4 : 합성 가능한 1~7등급 중 가장 낮은 정령 카드 2장 합성
//  F3 : 장착한 무기 강화   F5 : 장착한 방어구 강화   F6 : 장착한 마법진 강화
//  F7 : 장착한 장비의 강화 단계를 모두 +0으로 초기화 (다시 테스트할 때)
//  F8 : 테스트 속성 전환 (불 → 물 → 바람 → 흙). 강화할 장비의 속성과 같은 카드로 테스트해야 한다.
//
// +3까지 순서: F1 → F3 → F2 → F3 → F2 → F2 → F4 → F3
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
            upg.GiveTestCards(testElement, 0, giveCount);
        }
        else if (Input.GetKeyDown(KeyCode.F2))
        {
            upg.FuseSpiritCards(testElement, 0);
        }
        else if (Input.GetKeyDown(KeyCode.F4))
        {
            FuseHigherGrade(upg);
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

    private void FuseHigherGrade(EquipmentUpgradeManager upg)
    {
        var rewards = SpiritRewardManager.Instance;
        if (rewards == null) return;

        int[] counts = new int[EquipmentUpgradeManager.MaxEnhanceLevel - 1];
        foreach (SpiritCard card in rewards.OwnedCards)
        {
            if (card.element == testElement && card.grade > 0 && card.grade < counts.Length)
                counts[card.grade]++;
        }

        for (int grade = 1; grade < counts.Length; grade++)
        {
            if (counts[grade] < 2) continue;
            upg.FuseSpiritCards(testElement, grade);
            return;
        }

        Debug.LogWarning("테스트: 합성 가능한 1~7등급 정령 카드가 없습니다.");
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
