
using System.Collections.Generic;
using UnityEngine;

// 장비가 캐릭터에게 제공하는 능력치 보너스
[System.Serializable]
public class EquipmentStatBonus
{
    public float meleeDamage;
    public float meleeCooldownReduction;
    public float meleeKnockback;

    public float rangedDamage;
    public float rangedCooldownReduction;

    public float magicDamage;
    public float magicProjectileSpeed;

    public float damageReduction;
    public float maxHpBonus;
    public float hpRegenPerSecond;

    public float walkSpeedBonus;
    public float maxSprintSpeedBonus;
}

// 장착 아이템 데이터
[System.Serializable]
public class EquippedItem
{
    public string itemName;
    public EquipmentType equipmentType;
    public ElementType element;
    public int enhanceLevel; // 0 ~ 3

    public float GetStatBonus()
    {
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

    [Header("테스트용 장착 아이템")]
    public EquippedItem weapon = new EquippedItem
    {
        itemName = "불꽃 검",
        equipmentType = EquipmentType.Sword,
        element = ElementType.Fire,
        enhanceLevel = 0
    };

    public EquippedItem armor = new EquippedItem
    {
        itemName = "물결 갑옷",
        equipmentType = EquipmentType.Armor,
        element = ElementType.Water,
        enhanceLevel = 0
    };

    public EquippedItem magicCircle = new EquippedItem
    {
        itemName = "불꽃 마법진",
        equipmentType = EquipmentType.None,
        element = ElementType.Fire,
        enhanceLevel = 0
    };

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

    // 장비 종류와 강화 단계에 따른 능력치 계산
    public EquipmentStatBonus GetEquipmentBonus(EquippedItem item)
    {
        EquipmentStatBonus bonus = new EquipmentStatBonus();

        if (item == null) return bonus;

        int level = Mathf.Clamp(item.enhanceLevel, 0, 3);

        switch (item.equipmentType)
        {
            case EquipmentType.Sword:
                bonus.meleeDamage = 4f * level;
                bonus.meleeCooldownReduction = 0.03f * level;
                break;

            case EquipmentType.Axe:
                bonus.meleeDamage = 6f * level;
                bonus.meleeKnockback = 2f * level;
                break;

            case EquipmentType.Staff:
                bonus.magicDamage = 3f * level;
                bonus.magicProjectileSpeed = 0.75f * level;
                break;

            case EquipmentType.Bow:
                bonus.rangedDamage = 4f * level;
                bonus.rangedCooldownReduction = 0.15f * level;
                break;

            case EquipmentType.Armor:
                bonus.damageReduction = 0.05f * level;
                break;

            case EquipmentType.Shield:
                bonus.maxHpBonus = 10f * level;
                bonus.damageReduction = 0.03f * level;
                break;

            case EquipmentType.Pendant:
                bonus.hpRegenPerSecond = 0.5f * level;
                break;

            case EquipmentType.Boots:
                bonus.walkSpeedBonus = 0.3f * level;
                bonus.maxSprintSpeedBonus = 0.5f * level;
                break;
        }

        return bonus;
    }

    // 마법진은 공통 장비이므로 추가 능력치를 제공하지 않는다.
    public EquipmentStatBonus GetMagicCircleBonus(EquippedItem item)
    {
        return new EquipmentStatBonus();
    }

    // 테스트용 정령 카드 지급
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

    // 정령 카드 2장 합성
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

    // 장비 강화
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

        int requiredGrade = item.enhanceLevel;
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

    [ContextMenu("테스트 정령 카드 12장 지급")]
    public void GiveTestSpiritCards()
    {
        GiveTestCards(ElementType.Fire, 0, 3);
        GiveTestCards(ElementType.Water, 0, 3);
        GiveTestCards(ElementType.Earth, 0, 3);
        GiveTestCards(ElementType.Wind, 0, 3);

        Debug.Log("테스트 정령 카드 총 12장 지급 완료");
    }
}
