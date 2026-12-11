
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
    public float magicCooldown = 5f;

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

    public EquipmentStatBonus GetBonus() =>
        slotType == EquipmentSlotType.MagicCircle
            ? EquipmentUpgradeManager.GetMagicCircleBonus(element, enhanceLevel)
            : EquipmentUpgradeManager.GetEquipmentBonus(equipmentType, element, enhanceLevel);

    public float GetMagicDamage() => baseDamage * (1f + GetBonus().attackDamage);

    // 강화가 반영된 구체 지름
    public float GetProjectileSize()
    {
        return projectileSize *
            (1f + sizeGrowth * enhanceLevel);
    }

    // 강화가 반영된 광역 공격 반경
    public float GetAreaRadius()
    {
        return areaRadius *
            (1f + sizeGrowth * enhanceLevel);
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
        Debug.Log("EquipmentCardManager Awake 실행");

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // 장비 이미지 불러오기
        LoadEquipmentSprites();

        Debug.Log("매니저 Instance 등록 결과: " + (Instance != null));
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

            Debug.Log(
                $"{equipmentName} 이미지 로드 완료: {sprites.Length}개"
            );
        }
    }

    private Sprite GetEquipmentSprite(EquipmentCard card)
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

        Debug.Log($"장비 카드 획득: {card.itemName}");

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

        Debug.Log($"장비 장착 및 교체: {card.itemName}");

        return true;
    }

    // 장비 해제

    public bool UnequipCard(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= 3) return false;
        if (EquippedCards[slotIndex] == null) return false;

        Debug.Log($"장비 해제: {EquippedCards[slotIndex].itemName}");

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

        Debug.Log(
            $"장비 카드 강화 완료: {card.itemName} +{card.enhanceLevel}"
        );

        return true;
    }

    // 테스트 장비 카드 지급

    // 테스트 장비 카드 지급
    [ContextMenu("테스트 장비 카드 지급")]
    public void GiveTestEquipmentCards()
    {
        // 기존 테스트 장비 4장
        AddEquipmentCard(new EquipmentCard(
            "불꽃 검",
            EquipmentSlotType.Weapon,
            ElementType.Fire,
            subType: EquipmentType.Sword
        ));

        AddEquipmentCard(new EquipmentCard(
            "물결 갑옷",
            EquipmentSlotType.Armor,
            ElementType.Water,
            subType: EquipmentType.Armor
        ));

        // 불 속성 - 전방 구체 발사형
        AddEquipmentCard(new EquipmentCard(
            "화염 마법진",
            EquipmentSlotType.MagicCircle,
            ElementType.Fire,
            attackType: MagicAttackType.Projectile
        ));

        // 물 속성 - 자기 중심 광역형
        AddEquipmentCard(new EquipmentCard(
            "물결 마법진",
            EquipmentSlotType.MagicCircle,
            ElementType.Water,
            attackType: MagicAttackType.Area
        ));

        // 바람 속성 - 전방 구체 발사형
        AddEquipmentCard(new EquipmentCard(
            "바람 마법진",
            EquipmentSlotType.MagicCircle,
            ElementType.Wind,
            attackType: MagicAttackType.Projectile
        ));

        // 흙 속성 - 자기 중심 광역형
        AddEquipmentCard(new EquipmentCard(
            "대지 마법진",
            EquipmentSlotType.MagicCircle,
            ElementType.Earth,
            attackType: MagicAttackType.Area
        ));

        AddEquipmentCard(new EquipmentCard(
            "대지의 도끼",
            EquipmentSlotType.Weapon,
            ElementType.Earth,
            subType: EquipmentType.Axe
        ));

        // 추가 테스트 장비 5장
        AddEquipmentCard(new EquipmentCard(
            "화염 지팡이",
            EquipmentSlotType.Weapon,
            ElementType.Fire,
            subType: EquipmentType.Staff
        ));

        AddEquipmentCard(new EquipmentCard(
            "바람깃 활",
            EquipmentSlotType.Weapon,
            ElementType.Wind,
            subType: EquipmentType.Bow
        ));

        AddEquipmentCard(new EquipmentCard(
            "파도 방패",
            EquipmentSlotType.Armor,
            ElementType.Water,
            subType: EquipmentType.Shield
        ));

        AddEquipmentCard(new EquipmentCard(
            "대지 펜던트",
            EquipmentSlotType.Armor,
            ElementType.Earth,
            subType: EquipmentType.Pendant
        ));

        AddEquipmentCard(new EquipmentCard(
            "질풍의 신발",
            EquipmentSlotType.Armor,
            ElementType.Wind,
            subType: EquipmentType.Boots
        ));

        // 기존 카드 이름을 유지하면서 각 장비의 나머지 속성도 지급한다.
        var variants = new (EquipmentType type, string name, EquipmentSlotType slot)[]
        {
            (EquipmentType.Sword, "검", EquipmentSlotType.Weapon),
            (EquipmentType.Axe, "도끼", EquipmentSlotType.Weapon),
            (EquipmentType.Staff, "지팡이", EquipmentSlotType.Weapon),
            (EquipmentType.Bow, "활", EquipmentSlotType.Weapon),
            (EquipmentType.Shield, "방패", EquipmentSlotType.Armor),
            (EquipmentType.Armor, "갑옷", EquipmentSlotType.Armor),
            (EquipmentType.Pendant, "펜던트", EquipmentSlotType.Armor),
            (EquipmentType.Boots, "부츠", EquipmentSlotType.Armor)
        };

        foreach (var (type, name, slot) in variants)
        {
            for (int i = (int)SpiritRewardManager.FirstElement; i <= (int)SpiritRewardManager.LastElement; i++)
            {
                var element = (ElementType)i;
                if (OwnedEquipmentCards.Exists(card => card.equipmentType == type && card.element == element))
                    continue;

                AddEquipmentCard(new EquipmentCard(
                    $"{SpiritRewardManager.GetName(element)} {name}", slot, element, subType: type
                ));
            }
        }

        Debug.Log("4속성 테스트 장비 지급 완료");
    }

}
