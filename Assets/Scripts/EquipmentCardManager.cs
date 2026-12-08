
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
public class EquipmentCard
{
    public string itemName;
    public EquipmentSlotType slotType;
    public EquipmentType equipmentType;
    public ElementType element;
    public int enhanceLevel;
    public Sprite icon;

    public EquipmentCard(
        string name,
        EquipmentSlotType type,
        ElementType elementType,
        int level = 0,
        Sprite image = null,
        EquipmentType subType = EquipmentType.None)
    {
        itemName = name;
        slotType = type;
        equipmentType = subType;
        element = elementType;
        enhanceLevel = level;
        icon = image;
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

        Debug.Log("매니저 Instance 등록 결과: " + (Instance != null));
    }

    // 장비 카드 지급
    public void AddEquipmentCard(EquipmentCard card)
    {
        if (card == null) return;

        OwnedEquipmentCards.Add(card);

        Debug.Log($"장비 카드 획득: {card.itemName}");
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
        EquippedCards[slotIndex] = card;

        // 기존 장비 시스템에도 변경사항 적용
        ApplyToExistingEquipmentSystem(slotIndex, card);
        // 로비 장비 표시 갱신
        LobbyEquipmentDisplay lobbyDisplay =
            FindFirstObjectByType<LobbyEquipmentDisplay>(FindObjectsInactive.Include);

        if (lobbyDisplay != null)
        {
            lobbyDisplay.RefreshDisplay();
        }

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

        // 로비 장비 표시 갱신
        LobbyEquipmentDisplay lobbyDisplay =
            FindFirstObjectByType<LobbyEquipmentDisplay>(FindObjectsInactive.Include);

        if (lobbyDisplay != null)
        {
            lobbyDisplay.RefreshDisplay();
        }

        return true;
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

        // 이미 장착된 카드라면 장착 정보도 갱신
        if (IsEquipped(card))
        {
            int slotIndex = (int)card.slotType;
            ApplyToExistingEquipmentSystem(slotIndex, card);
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

        AddEquipmentCard(new EquipmentCard(
            "바람 마법진",
            EquipmentSlotType.MagicCircle,
            ElementType.Wind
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

        Debug.Log("테스트 장비 카드 9장 지급 완료");
    }

}
