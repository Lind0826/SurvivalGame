using UnityEngine;

public struct EquipmentStatBonus
{
    public float attackTime;
    public float attackDamage;
    public float attackKnockback;
    public float manaCost;
    public float projectileSpeed;
    public float defenseTime;
    public float defenseRecovery;
    public float damageReduction;
    public float hitRecovery;
    public float receivedKnockback;
    public float hpRegen;
    public float mpRegen;
    public float bpRegen;
    public float maxSpeed;
    public float acceleration;
    public float bpCost;
}

[System.Serializable]
public class EquippedItem
{
    public string itemName;
    public EquipmentType equipmentType;
    public ElementType element;
    public int enhanceLevel;
}

public class EquipmentUpgradeManager : MonoBehaviour
{
    public const int MaxEnhanceLevel = 9;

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

    public static EquipmentStatBonus GetEquipmentBonus(EquipmentType type, ElementType element, int level)
    {
        float scale = Mathf.Clamp(level, 0, MaxEnhanceLevel) / (100f * MaxEnhanceLevel);
        const ElementType Fire = ElementType.Fire, Water = ElementType.Water;
        const ElementType Wind = ElementType.Wind, Earth = ElementType.Earth;

        return (type, element) switch
        {
            (EquipmentType.Sword, Fire) => Attack(-18, 27, 18, -18),
            (EquipmentType.Sword, Water) => Attack(-36, 0, -18, -45),
            (EquipmentType.Sword, Wind) => Attack(-54, -9, -9, 63),
            (EquipmentType.Sword, Earth) => Attack(-27, 18, 27, 0),

            (EquipmentType.Axe, Fire) => Attack(36, 117, 72, -27),
            (EquipmentType.Axe, Water) => Attack(9, 81, 54, -45),
            (EquipmentType.Axe, Wind) => Attack(-9, 63, 63, 54),
            (EquipmentType.Axe, Earth) => Attack(18, 99, 81, 9),

            (EquipmentType.Staff, Fire) => Attack(-27, 99, 72, 36, -18),
            (EquipmentType.Staff, Water) => Attack(-18, 54, 45, -27, 9),
            (EquipmentType.Staff, Wind) => Attack(-36, 45, 54, 72, 18),
            (EquipmentType.Staff, Earth) => Attack(-18, 72, 81, 18, -9),

            (EquipmentType.Bow, Fire) => Attack(-27, 27, 18, -9, 36),
            (EquipmentType.Bow, Water) => Attack(-36, -9, 0, -18, 45),
            (EquipmentType.Bow, Wind) => Attack(-45, -18, -9, -63, 54),
            (EquipmentType.Bow, Earth) => Attack(-36, 9, 27, 0, 45),

            (EquipmentType.Shield, Fire) => Shield(18, -36, 162, -90),
            (EquipmentType.Shield, Water) => Shield(27, -27, 180, -63),
            (EquipmentType.Shield, Wind) => Shield(45, -9, 126, -153),
            (EquipmentType.Shield, Earth) => Shield(36, -18, 90, -180),

            (EquipmentType.Armor, Fire) => Armor(-63, 36, 63),
            (EquipmentType.Armor, Water) => Armor(72, 45, 0),
            (EquipmentType.Armor, Wind) => Armor(-54, 18, -63),
            (EquipmentType.Armor, Earth) => Armor(0, 27, -90),

            (EquipmentType.Pendant, Fire) => Pendant(27, 108, 36),
            (EquipmentType.Pendant, Water) => Pendant(99, 27, 27),
            (EquipmentType.Pendant, Wind) => Pendant(45, 63, 63),
            (EquipmentType.Pendant, Earth) => Pendant(63, 72, 45),

            (EquipmentType.Boots, Fire) => Boots(27, 90, -9),
            (EquipmentType.Boots, Water) => Boots(54, 9, -36),
            (EquipmentType.Boots, Wind) => Boots(90, -9, 18),
            (EquipmentType.Boots, Earth) => Boots(45, 54, -18),

            _ => default
        };

        EquipmentStatBonus Attack(int time, int damage, int knockback, int mp, int speed = 0) => new()
        {
            attackTime = time * scale, attackDamage = damage * scale, attackKnockback = knockback * scale,
            manaCost = mp * scale, projectileSpeed = speed * scale
        };

        EquipmentStatBonus Shield(int time, int recovery, int reduction, int sway) => new()
        {
            defenseTime = time * scale, defenseRecovery = recovery * scale,
            damageReduction = reduction * scale, receivedKnockback = sway * scale
        };

        EquipmentStatBonus Armor(int recovery, int reduction, int sway) => new()
        {
            hitRecovery = recovery * scale, damageReduction = reduction * scale, receivedKnockback = sway * scale
        };

        EquipmentStatBonus Pendant(int hp, int mp, int bp) => new()
        {
            hpRegen = hp * scale, mpRegen = mp * scale, bpRegen = bp * scale
        };

        EquipmentStatBonus Boots(int speed, int acceleration, int bp) => new()
        {
            maxSpeed = speed * scale, acceleration = acceleration * scale, bpCost = bp * scale
        };
    }

    public static EquipmentStatBonus GetMagicCircleBonus(ElementType element, int level)
    {
        float scale = Mathf.Clamp(level, 0, MaxEnhanceLevel) / (100f * MaxEnhanceLevel);
        var (time, damage, knockback, mana, speed) = element switch
        {
            ElementType.Fire => (9, 117, 27, 0, 0),
            ElementType.Water => (-9, 18, 27, 36, 0),
            ElementType.Wind => (-18, 36, 27, 18, 99),
            ElementType.Earth => (0, 36, 72, 54, 0),
            _ => (0, 0, 0, 0, 0)
        };

        return new EquipmentStatBonus
        {
            attackTime = time * scale, attackDamage = damage * scale, attackKnockback = knockback * scale,
            manaCost = mana * scale, projectileSpeed = speed * scale
        };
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

    [ContextMenu("테스트 정령 800개 지급")]
    public void GiveTestSpiritCards()
    {
        var spirits = SpiritRewardManager.Instance;
        if (spirits == null) return;

        for (int i = (int)SpiritRewardManager.FirstElement; i <= (int)SpiritRewardManager.LastElement; i++)
            spirits.GrantSpirits((ElementType)i, 200);
    }
}
