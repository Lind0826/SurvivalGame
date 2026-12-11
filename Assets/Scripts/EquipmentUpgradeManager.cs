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
    public int enhanceLevel; // 0 ~ 9

    public float GetStatBonus()
    {
        return Mathf.Clamp(enhanceLevel, 0, EquipmentUpgradeManager.MaxStatBonusLevel) switch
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
    public const int MaxEnhanceLevel = 9;
    public const int MaxStatBonusLevel = 3;
    public static EquipmentUpgradeManager Instance { get; private set; }

    // 현재 장착 중인 아이템. null = 해당 슬롯에 아무것도 장착하지 않음.
    // 장착·해제·강화는 EquipmentCardManager가 이 값을 갱신한다.
    // NonSerialized: 씬에 저장된 예전 테스트 값(불꽃 검 등)이 남아 있지 않도록 항상 null로 시작한다.
    [System.NonSerialized] public EquippedItem weapon;
    [System.NonSerialized] public EquippedItem armor;
    [System.NonSerialized] public EquippedItem magicCircle;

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

        int level = Mathf.Clamp(item.enhanceLevel, 0, MaxStatBonusLevel);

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

    public static int GetRequiredSpiritCount(int currentLevel) =>
        currentLevel >= 0 && currentLevel < MaxEnhanceLevel ? currentLevel + 1 : 0;

    public bool EnhanceItem(EquippedItem item)
    {
        if (item == null) return false;

        int required = GetRequiredSpiritCount(item.enhanceLevel);
        var spirits = SpiritRewardManager.Instance;
        if (required == 0 || spirits == null || !spirits.TrySpendSpirits(item.element, required))
            return false;

        item.enhanceLevel++;
        Debug.Log($"강화 성공! {item.itemName} +{item.enhanceLevel} ({SpiritRewardManager.GetName(item.element)} 정령 {required}개 사용)");
        return true;
    }

    [ContextMenu("테스트 정령 12개 지급")]
    public void GiveTestSpiritCards()
    {
        var spirits = SpiritRewardManager.Instance;
        if (spirits == null) return;

        for (int i = (int)SpiritRewardManager.FirstElement; i <= (int)SpiritRewardManager.LastElement; i++)
            spirits.GrantSpirits((ElementType)i, 3);
    }
}
