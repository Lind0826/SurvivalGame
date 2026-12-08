
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EquipmentCardInventoryUI : MonoBehaviour
{
    [Header("카드 목록")]
    public Transform cardListPanel;
    public GameObject cardItemPrefab;

    [Header("장착 슬롯")]
    public EquipmentSlotUI weaponSlot;
    public EquipmentSlotUI armorSlot;
    public EquipmentSlotUI magicCircleSlot;

    [Header("버튼")]
    public Button equipButton;
    public Button enhanceButton;

    [Header("장비 상세 정보")]
    public TMP_Text equipmentDetailText;

    // 현재 선택한 카드
    private EquipmentCard selectedCard;

    private void OnEnable()
    {
        Debug.Log("인벤토리 활성화 시 매니저 확인: " +
            (EquipmentCardManager.Instance != null));

        selectedCard = null;

        RefreshCardList();
        RefreshEquippedSlots();
        UpdateSelectedCardDetails();
    }

    private void Start()
    {
        if (equipButton != null)
            equipButton.onClick.AddListener(EquipSelectedCard);

        if (enhanceButton != null)
            enhanceButton.onClick.AddListener(EnhanceSelectedCard);
    }

    // 카드 목록 새로고침
    public void RefreshCardList()
    {
        if (cardListPanel == null || cardItemPrefab == null)
        {
            Debug.LogError("카드 목록 UI가 연결되지 않았습니다.");
            return;
        }

        EquipmentCardManager manager = EquipmentCardManager.Instance;

        if (manager == null)
        {
            Debug.LogError("EquipmentCardManager를 찾을 수 없습니다.");
            return;
        }

        foreach (Transform child in cardListPanel)
        {
            Destroy(child.gameObject);
        }

        foreach (EquipmentCard card in manager.OwnedEquipmentCards)
        {
            if (card == null) continue;

            GameObject cardObject = Instantiate(
                cardItemPrefab,
                cardListPanel
            );

            TMP_Text cardText =
                cardObject.GetComponentInChildren<TMP_Text>(true);

            if (cardText != null)
            {
                string equippedText = manager.IsEquipped(card)
                    ? "\n[장착 중]"
                    : "";

                string selectedText = selectedCard == card
                    ? "\n[선택됨]"
                    : "";

                cardText.text =
                    card.itemName + "\n" +
                    card.element + "\n" +
                    card.enhanceLevel + "강" +
                    equippedText +
                    selectedText;
            }

            Image cardImage = cardObject.GetComponent<Image>();

            if (cardImage != null && card.icon != null)
            {
                cardImage.sprite = card.icon;
            }

            Button cardButton = cardObject.GetComponent<Button>();

            if (cardButton != null)
            {
                cardButton.onClick.AddListener(
                    () => SelectCard(card)
                );
            }
        }

        Debug.Log("장비 카드 목록 갱신 완료");
    }

    // 카드 선택
    private void SelectCard(EquipmentCard card)
    {
        selectedCard = card;

        Debug.Log("카드 선택: " + card.itemName);

        RefreshCardList();
        UpdateSelectedCardDetails();
    }

    // 선택한 장비의 상세 능력치 표시
    private void UpdateSelectedCardDetails()
    {
        if (equipmentDetailText == null) return;

        if (selectedCard == null)
        {
            equipmentDetailText.text = "장비 카드를 선택하세요.";
            return;
        }

        EquipmentUpgradeManager manager =
            EquipmentUpgradeManager.Instance;

        if (manager == null) return;

        EquippedItem previewItem = new EquippedItem
        {
            itemName = selectedCard.itemName,
            equipmentType = selectedCard.equipmentType,
            element = selectedCard.element,
            enhanceLevel = selectedCard.enhanceLevel
        };

        EquipmentStatBonus bonus =
            selectedCard.slotType == EquipmentSlotType.MagicCircle
            ? manager.GetMagicCircleBonus(previewItem)
            : manager.GetEquipmentBonus(previewItem);

        string detail =
            $"<b>{selectedCard.itemName}</b>\n" +
            $"속성: {selectedCard.element}\n" +
            $"강화 단계: +{selectedCard.enhanceLevel} / +3\n\n" +
            "<b>[강화 능력치]</b>\n";

        switch (selectedCard.equipmentType)
        {
            case EquipmentType.Sword:
                detail +=
                    $"근접 공격력: +{bonus.meleeDamage}\n" +
                    $"공격 대기시간 감소: {bonus.meleeCooldownReduction:F2}초";
                break;

            case EquipmentType.Axe:
                detail +=
                    $"근접 공격력: +{bonus.meleeDamage}\n" +
                    $"넉백: +{bonus.meleeKnockback}";
                break;

            case EquipmentType.Staff:
                detail +=
                    $"마법 공격력: +{bonus.magicDamage}\n" +
                    $"투사체 속도: +{bonus.magicProjectileSpeed:F2}";
                break;

            case EquipmentType.Bow:
                detail +=
                    $"원거리 공격력: +{bonus.rangedDamage}\n" +
                    $"발사 대기시간 감소: {bonus.rangedCooldownReduction:F2}초";
                break;

            case EquipmentType.Armor:
                detail +=
                    $"피해 감소: +{bonus.damageReduction * 100:F0}%";
                break;

            case EquipmentType.Shield:
                detail +=
                    $"최대 체력: +{bonus.maxHpBonus}\n" +
                    $"피해 감소: +{bonus.damageReduction * 100:F0}%";
                break;

            case EquipmentType.Pendant:
                detail +=
                    $"초당 체력 회복: +{bonus.hpRegenPerSecond:F1}";
                break;

            case EquipmentType.Boots:
                detail +=
                    $"걷기 속도: +{bonus.walkSpeedBonus:F1}\n" +
                    $"최대 달리기 속도: +{bonus.maxSprintSpeedBonus:F1}";
                break;

            case EquipmentType.None:
                detail += "추가 능력치 없음";
                break;

            default:
                detail += "추가 능력치 없음";
                break;
        }

        if (selectedCard.slotType == EquipmentSlotType.MagicCircle)
        {
            detail += "\n속성 효과 전용 장비";
        }

        equipmentDetailText.text = detail;
    }

    // 선택한 카드 장착
    private void EquipSelectedCard()
    {
        if (selectedCard == null)
        {
            Debug.LogWarning("먼저 장착할 카드를 선택하세요.");
            return;
        }

        EquipmentCardManager manager = EquipmentCardManager.Instance;

        if (manager == null) return;

        bool success = manager.EquipCard(selectedCard);

        if (success)
        {
            Debug.Log("장착 성공: " + selectedCard.itemName);

            selectedCard = null;

            RefreshEquippedSlots();
            RefreshCardList();
            UpdateSelectedCardDetails();
        }
        else
        {
            Debug.LogWarning(
                "장착 실패: 이미 장착된 카드이거나 장착할 수 없습니다."
            );
        }
    }

    // 선택한 카드 강화
    private void EnhanceSelectedCard()
    {
        if (selectedCard == null)
        {
            Debug.LogWarning("먼저 강화할 카드를 선택하세요.");
            return;
        }

        EquipmentCardManager manager = EquipmentCardManager.Instance;

        if (manager == null) return;

        bool success = manager.EnhanceCard(selectedCard);

        if (success)
        {
            Debug.Log(
                "강화 성공: " +
                selectedCard.itemName +
                " +" +
                selectedCard.enhanceLevel
            );

            RefreshCardList();
            RefreshEquippedSlots();
            UpdateSelectedCardDetails();
        }
        else
        {
            Debug.LogWarning(
                "강화 실패: 필요한 정령 카드가 없거나 최대 강화 상태입니다."
            );
        }
    }

    // 장착 슬롯 화면 갱신
    public void RefreshEquippedSlots()
    {
        EquipmentCardManager manager = EquipmentCardManager.Instance;

        if (manager == null) return;

        if (weaponSlot != null)
            weaponSlot.UpdateSlot(manager.EquippedCards[0]);

        if (armorSlot != null)
            armorSlot.UpdateSlot(manager.EquippedCards[1]);

        if (magicCircleSlot != null)
            magicCircleSlot.UpdateSlot(manager.EquippedCards[2]);
    }

    // 장비 해제 후 전체 UI 갱신
    public void RefreshAfterUnequip()
    {
        RefreshEquippedSlots();
        RefreshCardList();
    }
}
