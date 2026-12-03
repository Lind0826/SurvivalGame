using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class EquippedItem
{
    public string itemName;
    public ElementType element;
    public int enhanceLevel; // 0 ~ 3

    public float GetStatBonus()
    {
        // 강화 단계별 능력치 보너스(원하는 수치로 조절 가능)
        return enhanceLevel switch
        {
            1 => 10f,
            2 => 22f,
            3 => 38f,
            _ => 0f
        };
    }
}

public class EquipmentUpgradeManager : MonoBehaviour
{
    public static EquipmentUpgradeManager Instance { get; private set; }

    [Header("테스트용 장착 아이템(무기/방어구/마법진)")]
    public EquippedItem weapon = new EquippedItem { itemName = "불꽃 검", element = ElementType.Fire, enhanceLevel = 0 };
    public EquippedItem armor = new EquippedItem { itemName = "물결 갑옷", element = ElementType.Water, enhanceLevel = 0 };
    public EquippedItem magicCircle = new EquippedItem { itemName = "불꽃 마법진", element = ElementType.Fire, enhanceLevel = 0 };

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // 테스트 편의용: 정령 카드 N장 지급
    public void GiveTestCards(ElementType element, int grade, int count)
    {
        var mgr = SpiritRewardManager.Instance;
        if (mgr == null) return;

        for (int i = 0; i < count; i++)
        {
            mgr.OwnedCards.Add(new SpiritCard(element, grade));
        }
        Debug.Log($"테스트 카드 지급: {element} {grade}등급 {count}장 (총 보유: {mgr.OwnedCards.Count}장)");
    }

    // 정령 카드 합성: 같은 속성 + 같은 등급 2장 -> 등급+1 카드 1장
    public bool FuseSpiritCards(ElementType element, int grade)
    {
        var mgr = SpiritRewardManager.Instance;
        if (mgr == null) return false;

        List<SpiritCard> matching = new List<SpiritCard>();
        foreach (var card in mgr.OwnedCards)
        {
            if (card.element == element && card.grade == grade)
            {
                matching.Add(card);
                if (matching.Count == 2) break;
            }
        }

        if (matching.Count < 2)
        {
            Debug.LogWarning($"합성 실패: [{element} / {grade}등급] 카드가 2장 미만입니다.");
            return false;
        }

        mgr.OwnedCards.Remove(matching[0]);
        mgr.OwnedCards.Remove(matching[1]);

        SpiritCard upgradedCard = new SpiritCard(element, grade + 1);
        mgr.OwnedCards.Add(upgradedCard);
        Debug.Log($"합성 성공! {upgradedCard} 획득 (총 보유: {mgr.OwnedCards.Count}장)");
        return true;
    }

    // 아이템 강화(+0 -> +3): 현재 강화 단계와 같은 등급 + 같은 속성 카드 1장 소모
    public bool EnhanceItem(EquippedItem item)
    {
        if (item == null) return false;
        if (item.enhanceLevel >= 3)
        {
            Debug.LogWarning($"{item.itemName}은 이미 최대 강화(+3)입니다.");
            return false;
        }

        var mgr = SpiritRewardManager.Instance;
        if (mgr == null) return false;

        int requiredGrade = item.enhanceLevel; // +0 강화엔 0등급, +1엔 1등급, +2엔 2등급
        SpiritCard targetCard = null;

        foreach (var card in mgr.OwnedCards)
        {
            if (card.element == item.element && card.grade == requiredGrade)
            {
                targetCard = card;
                break;
            }
        }

        if (targetCard == null)
        {
            Debug.LogWarning($"강화 실패: {item.itemName}(+{item.enhanceLevel})에 필요한 [{item.element} / {requiredGrade}등급] 카드가 없습니다.");
            return false;
        }

        mgr.OwnedCards.Remove(targetCard);
        item.enhanceLevel++;
        Debug.Log($"강화 성공! {item.itemName} → +{item.enhanceLevel} (능력치 보너스: +{item.GetStatBonus()})");
        return true;
    }
}