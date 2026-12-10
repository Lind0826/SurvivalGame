
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EquipmentCardInventoryUI : MonoBehaviour
{
    [Header("카드 목록")]
    public Transform cardListPanel;
    public GameObject cardItemPrefab;
    [SerializeField] private Sprite fallbackCardFrame;
    private Sprite[] orbitIcons;

    [Header("장착 슬롯")]
    public EquipmentSlotUI weaponSlot;
    public EquipmentSlotUI armorSlot;
    public EquipmentSlotUI magicCircleSlot;

    [Header("버튼")]
    public Button equipButton;
    public Button enhanceButton;

    [Header("장비 상세 정보")]
    public TMP_Text equipmentDetailText;
    [Header("마우스 오버 툴팁")]
    public RectTransform tooltipPanel;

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


    private void LateUpdate()
    {
        if (tooltipPanel == null ||
            !tooltipPanel.gameObject.activeInHierarchy)
            return;

        RectTransform parentRect =
            tooltipPanel.parent as RectTransform;

        Canvas canvas =
            tooltipPanel.GetComponentInParent<Canvas>();

        if (parentRect == null || canvas == null)
            return;

        canvas = canvas.rootCanvas;

        Camera uiCamera =
            canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : canvas.worldCamera;

        RectTransform canvasRect =
            canvas.transform as RectTransform;

        if (canvasRect == null) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            Input.mousePosition,
            uiCamera,
            out Vector2 localPoint))
        {
            float width = tooltipPanel.rect.width;
            float height = tooltipPanel.rect.height;

            float x = localPoint.x + 20f;
            float y = localPoint.y - 20f;

            Rect bounds = canvasRect.rect;

            // 오른쪽 경계를 넘으면 마우스 왼쪽에 표시
            if (x + width > bounds.xMax)
                x = localPoint.x - width - 20f;

            // 아래쪽 경계를 넘으면 마우스 위쪽에 표시
            if (y - height < bounds.yMin)
                y = localPoint.y + height + 20f;

            // 화면 경계 제한
            x = Mathf.Clamp(
                x, bounds.xMin, bounds.xMax - width);

            y = Mathf.Clamp(
                y, bounds.yMin + height, bounds.yMax);

            Vector3 worldPosition =
                canvasRect.TransformPoint(new Vector3(x, y, 0f));

            tooltipPanel.position = worldPosition;
        }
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
            // 마우스 오버 툴팁 기능 연결
            EquipmentCardTooltip tooltip =
                cardObject.GetComponent<EquipmentCardTooltip>();

            if (tooltip == null)
            {
                tooltip = cardObject.AddComponent<EquipmentCardTooltip>();
            }

            tooltip.Initialize(card, this);

            TMP_Text cardText =
                cardObject.GetComponentInChildren<TMP_Text>(true);

            if (cardText != null)
            {
                string status = selectedCard == card ? "선택됨" :
                    manager.IsEquipped(card) ? "장착 중" : "";
                cardText.text = card.icon != null ? status :
                    $"{card.itemName}\n+{card.enhanceLevel}\n{status}";
                cardText.color = new Color32(255, 235, 191, 255);
                cardText.fontSize = 14f;
                cardText.enableAutoSizing = false;
                cardText.alignment = TextAlignmentOptions.Center;
                cardText.raycastTarget = false;
                if (card.icon != null || fallbackCardFrame != null)
                {
                    cardText.rectTransform.anchorMin = new Vector2(0f, card.icon != null ? .80f : .67f);
                    cardText.rectTransform.anchorMax = Vector2.one;
                    cardText.rectTransform.offsetMin = new Vector2(4, 0);
                    cardText.rectTransform.offsetMax = new Vector2(-4, 0);
                    if (card.icon == null)
                    {
                        cardText.enableAutoSizing = true;
                        cardText.fontSizeMin = 9;
                        cardText.fontSizeMax = 12;
                    }
                }
            }

            Image cardImage = cardObject.GetComponent<Image>();

            if (cardImage != null)
            {
                cardImage.preserveAspect = false;
                if (card.icon != null) cardImage.sprite = card.icon;
                else if (fallbackCardFrame != null)
                {
                    cardImage.sprite = fallbackCardFrame;
                    cardImage.color = Color.white;
                    AddFallbackGlyph(cardObject.transform, card);
                }
                else cardImage.color = new Color32(73, 52, 42, 255);

                if (selectedCard == card)
                {
                    var outline = cardObject.AddComponent<Outline>();
                    outline.effectColor = new Color32(245, 198, 119, 255);
                    outline.effectDistance = new Vector2(2f, -2f);
                }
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

    private void AddFallbackGlyph(Transform cardTransform, EquipmentCard card)
    {
        orbitIcons ??= Resources.LoadAll<Sprite>("OrbitEquipmentIcons");
        string key = $"{card.equipmentType}_{card.element}";
        Sprite sprite = System.Array.Find(orbitIcons, icon => icon.name == key);
        if (sprite == null) return;

        var glyph = new GameObject("CardGlyph", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        glyph.layer = cardTransform.gameObject.layer;
        glyph.transform.SetParent(cardTransform, false);
        var image = glyph.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.rectTransform.anchorMin = new Vector2(.15f, .09f);
        image.rectTransform.anchorMax = new Vector2(.85f, .67f);
        image.rectTransform.offsetMin = Vector2.zero;
        image.rectTransform.offsetMax = Vector2.zero;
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
        HideTooltip();
    }


    public void ShowTooltip(EquipmentCard hoverCard)
    {
        if (equipmentDetailText == null ||
            tooltipPanel == null ||
            hoverCard == null)
            return;

        EquipmentUpgradeManager manager =
            EquipmentUpgradeManager.Instance;

        if (manager == null) return;

        EquippedItem previewItem = new EquippedItem
        {
            itemName = hoverCard.itemName,
            equipmentType = hoverCard.equipmentType,
            element = hoverCard.element,
            enhanceLevel = hoverCard.enhanceLevel
        };

        EquipmentStatBonus bonus =
            hoverCard.slotType == EquipmentSlotType.MagicCircle
            ? manager.GetMagicCircleBonus(previewItem)
            : manager.GetEquipmentBonus(previewItem);

        string detail =
            $"<b>{hoverCard.itemName}</b>\n" +
            $"속성: {hoverCard.element}\n" +
            $"강화 단계: +{hoverCard.enhanceLevel} / +{EquipmentUpgradeManager.MaxEnhanceLevel}\n\n" +
            "<b>[강화 능력치]</b>\n";

        switch (hoverCard.equipmentType)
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

        if (hoverCard.slotType == EquipmentSlotType.MagicCircle)
        {
            string attackType =
                hoverCard.magicAttackType == MagicAttackType.Projectile
                ? "직선 투사체형"
                : "자신 중심 범위형";

            detail =
                $"<b>{hoverCard.itemName}</b>\n" +
                $"속성: {hoverCard.element}\n" +
                $"강화 단계: +{hoverCard.enhanceLevel} / +{EquipmentUpgradeManager.MaxEnhanceLevel}\n\n" +
                "<b>[마법진 능력치]</b>\n" +
                $"공격 유형: {attackType}\n" +
                $"시전 시간: {hoverCard.chargeTime:F1}초\n" +
                $"재사용 대기시간: {hoverCard.magicCooldown:F1}초\n" +
                $"공격력: {hoverCard.GetMagicDamage():F0}\n";

            if (hoverCard.magicAttackType == MagicAttackType.Projectile)
            {
                detail +=
                    $"투사체 크기: {hoverCard.GetProjectileSize():F2}\n" +
                    $"투사체 속도: {hoverCard.projectileSpeed:F1}";
            }
            else
            {
                detail +=
                    $"공격 반경: {hoverCard.GetAreaRadius():F2}";
            }
        }
        equipmentDetailText.text = detail;

        tooltipPanel.gameObject.SetActive(true);
        tooltipPanel.SetAsLastSibling();

        // 텍스트 길이에 따른 툴팁 높이 계산
        float textWidth = tooltipPanel.rect.width - 40f;

        Vector2 preferredSize =
            equipmentDetailText.GetPreferredValues(
                detail,
                textWidth,
                0f
            );

        // 위아래 여백 20씩 추가
        float tooltipHeight = preferredSize.y + 40f;

        // 툴팁 높이 자동 조절
        tooltipPanel.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            tooltipHeight
        );
    }

    // 툴팁 숨기기
    public void HideTooltip()
    {
        if (tooltipPanel != null)
        {
            tooltipPanel.gameObject.SetActive(false);
        }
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
