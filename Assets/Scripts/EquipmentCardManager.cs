
using System.Collections.Generic;
using UnityEngine;

// 장비 카드 장착 슬롯
public enum EquipmentSlotType
{
    Weapon,
    Armor,
    MagicCircle
}

// 장비 카드의 세부 종류
public enum EquipmentType
{
    None,

    // 무기
    Sword,
    Axe,
    Staff,
    Bow,

    // 방어구
    Armor,
    Shield,
    Pendant,
    Boots
}

// 장비 카드 데이터
[System.Serializable]
// 마법진 필살기 공격 유형
public enum MagicAttackType
{
    Projectile,    // 전방 구체 발사형
    Area           // 자기 중심 광역형
}

// 장비 카드 데이터
[System.Serializable]
public class EquipmentCard
{
    public string itemName;
    public EquipmentSlotType slotType;
    public EquipmentType equipmentType;
    public ElementType element;
    public int enhanceLevel;
    public Sprite icon;

    // 마법진 필살기 설정
    [Header("마법진 필살기")]
    public MagicAttackType magicAttackType =
        MagicAttackType.Projectile;

    public float chargeTime = 1.5f;
    public float magicCooldown => 0f;

    [Header("필살기 기본 능력치")]
    public float baseDamage = 40f;
    public float projectileSize = 1f;
    public float areaRadius = 2.5f;
    public float projectileSpeed = 12f;

    [Header("강화 단계별 증가량")]

    public float sizeGrowth = 0.25f;

    public EquipmentCard(
        string name,
        EquipmentSlotType type,
        ElementType elementType,
        int level = 0,
        Sprite image = null,
        EquipmentType subType = EquipmentType.None,
        MagicAttackType attackType =
            MagicAttackType.Projectile)
    {
        itemName = name;
        slotType = type;
        equipmentType = subType;
        element = elementType;
        enhanceLevel = level;
        icon = image;

        magicAttackType = attackType;
    }

    public GearOption option;
    public EquipmentStatBonus GetBonus() => option.Apply(BaseBonus(), enhanceLevel);
    public EquipmentStatBonus BaseBonus() =>
        slotType == EquipmentSlotType.MagicCircle
            ? EquipmentUpgradeManager.GetMagicCircleBonus(element, enhanceLevel)
            : EquipmentUpgradeManager.GetEquipmentBonus(equipmentType, element, enhanceLevel);

    public float GetMagicDamage() => baseDamage * (1f + GetBonus().attackDamage);

    // 강화가 반영된 구체 지름
    public float GetProjectileSize()
    {
        if (enhanceLevel <= 0) return projectileSize;
        float maxDiameter = projectileSize * (1f + sizeGrowth * 9f) * .8f;
        return maxDiameter * Mathf.Lerp(.5f, 1f, Mathf.InverseLerp(1, 9, enhanceLevel));
    }

    // 강화가 반영된 광역 공격 반경
    public float GetAreaRadius()
    {
        if (enhanceLevel <= 0) return areaRadius;
        return areaRadius * (1f + sizeGrowth * enhanceLevel) * .5f;
    }
}

public class EquipmentCardManager : MonoBehaviour
{
    public static EquipmentCardManager Instance { get; private set; }

    // 보유 장비 카드
    public List<EquipmentCard> OwnedEquipmentCards { get; private set; }
        = new List<EquipmentCard>();

    // 장착 중인 장비 카드 3개
    public EquipmentCard[] EquippedCards { get; private set; }
        = new EquipmentCard[3];

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // 장비 이미지 불러오기
        LoadEquipmentSprites();
    }

    // 장비 이미지 보관
    private Dictionary<string, Sprite[]> equipmentSprites =
        new Dictionary<string, Sprite[]>();

    // 이미지 자동 불러오기
    private void LoadEquipmentSprites()
    {
        equipmentSprites.Clear();

        string[] equipmentNames =
{
    "armor",
    "axe",
    "boots",
    "Magiccircle",
    "Staff",
    "Sword",
    "Bow",
    "Shield",
    "Pendant"
};

        foreach (string equipmentName in equipmentNames)
        {
            string folder = equipmentName is "Bow" or "Shield" or "Pendant"
                ? "EquipmentIcons/Sliced/"
                : "EquipmentIcons/";
            Sprite[] sprites = Resources.LoadAll<Sprite>(folder + equipmentName);

            equipmentSprites[equipmentName] = sprites;
        }
    }

    public Sprite GetEquipmentSprite(EquipmentCard card)
    {
        if (card == null) return null;

        string equipmentName = "";

        // 마법진 카드 이미지 연결
        if (card.slotType == EquipmentSlotType.MagicCircle)
        {
            equipmentName = "Magiccircle";
        }
        else
        {
            switch (card.equipmentType)
            {
                case EquipmentType.Bow:
                case EquipmentType.Shield:
                case EquipmentType.Pendant:
                    equipmentName = card.equipmentType.ToString();
                    break;
                case EquipmentType.Armor:
                    equipmentName = "armor";
                    break;

                case EquipmentType.Axe:
                    equipmentName = "axe";
                    break;

                case EquipmentType.Boots:
                    equipmentName = "boots";
                    break;

                case EquipmentType.Staff:
                    equipmentName = "Staff";
                    break;

                case EquipmentType.Sword:
                    equipmentName = "Sword";
                    break;

                default:
                    return null;
            }
        }

        if (!equipmentSprites.TryGetValue(
            equipmentName, out Sprite[] sprites))
            return null;

        int elementIndex = (int)card.element - 1;

        if (elementIndex < 0 || elementIndex > 3)
            return null;

        if (card.enhanceLevel < 0 || card.enhanceLevel > EquipmentUpgradeManager.MaxEnhanceLevel)
            return null;

        int spriteIndex = elementIndex * EquipmentUpgradeManager.MaxEnhanceLevel +
            Mathf.Max(0, card.enhanceLevel - 1);

        // 스프라이트 이름을 기준으로 정확한 이미지 검색
        string spriteName = equipmentName + "_" + spriteIndex;

        foreach (Sprite sprite in sprites)
        {
            if (sprite.name == spriteName)
                return sprite;
        }

        return null;
    }

    // 장비 카드 지급

    public void AddEquipmentCard(EquipmentCard card)
    {
        if (card == null) return;

        // 장비 종류와 속성, 강화 단계에 맞는 이미지 연결
        card.icon = GetEquipmentSprite(card);

        OwnedEquipmentCards.Add(card);

        if (card.icon == null)
        {
            Debug.LogWarning(
                $"장비 이미지 연결 실패: {card.itemName} / {card.equipmentType}"
            );
        }
    }

    // 장비 장착
    public bool EquipCard(EquipmentCard card)
    {
        if (card == null) return false;
        if (!OwnedEquipmentCards.Contains(card)) return false;

        int slotIndex = (int)card.slotType;

        if (slotIndex < 0 || slotIndex >= 3) return false;

        // 이미 다른 슬롯에 장착된 카드라면 거부
        if (IsEquipped(card)) return false;

        // 해당 슬롯의 기존 장비를 새 카드로 교체
        card.icon = GetEquipmentSprite(card) ?? card.icon;
        EquippedCards[slotIndex] = card;

        // 기존 장비 시스템에도 변경사항 적용
        ApplyToExistingEquipmentSystem(slotIndex, card);
        RefreshLobbyEquipment();

        return true;
    }

    // 장비 해제

    public bool UnequipCard(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= 3) return false;
        if (EquippedCards[slotIndex] == null) return false;

        EquippedCards[slotIndex] = null;

        ApplyToExistingEquipmentSystem(slotIndex, null);

        RefreshLobbyEquipment();

        return true;
    }

    private static void RefreshLobbyEquipment()
    {
        var lobbyDisplay = FindFirstObjectByType<LobbyEquipmentDisplay>(FindObjectsInactive.Include);
        if (lobbyDisplay != null)
            lobbyDisplay.RefreshDisplay();
    }

    // 장착 여부 확인
    public bool IsEquipped(EquipmentCard card)
    {
        if (card == null) return false;

        foreach (EquipmentCard equipped in EquippedCards)
        {
            if (equipped == card) return true;
        }

        return false;
    }

    // 기존 장비 시스템과 연결
    private void ApplyToExistingEquipmentSystem(
        int slotIndex,
        EquipmentCard card)
    {
        var manager = EquipmentUpgradeManager.Instance;

        if (manager == null)
        {
            Debug.LogWarning("EquipmentUpgradeManager를 찾을 수 없습니다.");
            return;
        }

        EquippedItem item = null;

        if (card != null)
        {
            item = new EquippedItem
            {
                itemName = card.itemName,
                equipmentType = card.equipmentType,
                element = card.element,
                enhanceLevel = card.enhanceLevel
            };
        }

        switch (slotIndex)
        {
            case 0:
                manager.weapon = item;
                break;

            case 1:
                manager.armor = item;
                break;

            case 2:
                manager.magicCircle = item;
                break;
        }
        // 장비 변경 즉시 플레이어 능력치 갱신
        PlayerController player = FindFirstObjectByType<PlayerController>();

        if (player != null)
        {
            player.RefreshEquipmentBonuses();
        }
    }

    // 장비 카드 강화
    public bool EnhanceCard(EquipmentCard card)
    {
        if (card == null) return false;

        if (!OwnedEquipmentCards.Contains(card))
        {
            Debug.LogWarning("보유하지 않은 장비 카드입니다.");
            return false;
        }

        EquipmentUpgradeManager upgradeManager =
            EquipmentUpgradeManager.Instance;

        if (upgradeManager == null)
        {
            Debug.LogWarning("EquipmentUpgradeManager를 찾을 수 없습니다.");
            return false;
        }

        // 장비 카드 정보를 강화 시스템에 전달
        EquippedItem item = new EquippedItem
        {
            itemName = card.itemName,
            equipmentType = card.equipmentType,
            element = card.element,
            enhanceLevel = card.enhanceLevel
        };

        // 기존 강화 시스템 실행
        bool success = upgradeManager.EnhanceItem(item);

        if (!success) return false;

        // 강화 결과를 장비 카드에 반영
        card.enhanceLevel = item.enhanceLevel;
        card.icon = GetEquipmentSprite(card) ?? card.icon;

        // 이미 장착된 카드라면 장착 정보도 갱신
        if (IsEquipped(card))
        {
            int slotIndex = (int)card.slotType;
            ApplyToExistingEquipmentSystem(slotIndex, card);
            RefreshLobbyEquipment();
        }

        return true;
    }

    public const int FusionSpirits = 10;
    public static int Price(EquipmentType type) => type == EquipmentType.None ? 10000 : 5000;

    public static EquipmentCard Product(EquipmentType type, ElementType element)
    {
        string name = type switch {
            EquipmentType.Sword => "검", EquipmentType.Axe => "도끼", EquipmentType.Staff => "지팡이",
            EquipmentType.Bow => "활", EquipmentType.Armor => "갑옷", EquipmentType.Shield => "방패",
            EquipmentType.Pendant => "펜던트", EquipmentType.Boots => "신발", _ => "마법진"
        };
        var slot = type == EquipmentType.None ? EquipmentSlotType.MagicCircle :
            (int)type <= (int)EquipmentType.Bow ? EquipmentSlotType.Weapon : EquipmentSlotType.Armor;
        var attack = element is ElementType.Water or ElementType.Earth ? MagicAttackType.Area : MagicAttackType.Projectile;
        return new EquipmentCard($"{SpiritRewardManager.GetName(element)} {name}", slot, element, 1,
            subType:type, attackType:attack);
    }

    public bool Buy(EquipmentType type, ElementType element)
    {
        if ((uint)type > (uint)EquipmentType.Boots || (int)element < 1 || (int)element > 4 ||
            GameFlowManager.Instance?.currentState != GameFlowManager.FlowState.Room ||
            !SpiritRewardManager.Instance.TryPay(Price(type))) return false;
        AddEquipmentCard(Product(type,element));
        return true;
    }

    public bool IsMaterial(EquipmentCard target, EquipmentCard material) =>
        target != null && material != null && target.slotType != EquipmentSlotType.MagicCircle &&
        target.equipmentType != EquipmentType.None && material.slotType == EquipmentSlotType.MagicCircle &&
        target.element == material.element && !IsEquipped(material);

    public bool Fuse(EquipmentCard target, EquipmentCard material)
    {
        if (!IsMaterial(target, material) || !OwnedEquipmentCards.Contains(target) ||
            !OwnedEquipmentCards.Contains(material) ||
            !SpiritRewardManager.Instance.TryPay(0,target.element,FusionSpirits)) return false;
        OwnedEquipmentCards.Remove(material);
        target.option = GearOption.Roll(target.equipmentType);
        if (IsEquipped(target)) ApplyToExistingEquipmentSystem((int)target.slotType,target);
        return true;
    }
}
