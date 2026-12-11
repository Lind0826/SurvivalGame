
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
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

    private SpiritRewardManager spirits;
    private TMP_Text[] spiritCountLabels;
    private TMP_Text enhancementCostLabel;
    private Button hoveredActionButton;

    private void Awake()
    {
        var frame = transform.Find("InventoryFrame");
        if (frame == null) return;

        ResizeFooterButton(equipButton, 108f, 40f, 176f);
        ResizeFooterButton(enhanceButton, 300f, 40f, 176f);
        var close = frame.Find("CloseButton");
        if (close != null)
            ResizeFooterButton(close.GetComponent<Button>(), -95f, 8f, 144f);

        foreach (string panelName in new[] { "OwnedEquipment", "EquippedCardPanel" })
        {
            if (frame.Find(panelName) is RectTransform panel)
                panel.offsetMin = new Vector2(panel.offsetMin.x, Mathf.Max(82f, panel.offsetMin.y));
        }

        TMP_Text fontSource = equipButton != null ? equipButton.GetComponentInChildren<TMP_Text>(true) : equipmentDetailText;
        enhancementCostLabel = CreateMaterialLabel(frame, fontSource, "EnhancementCost", 25f);
        SetLabelBounds(enhancementCostLabel.rectTransform, 0f, 1f, 0f, new Vector2(412f, 8f), new Vector2(-176f, 72f));
        enhancementCostLabel.alignment = TextAlignmentOptions.MidlineLeft;
        RegisterActionHover(equipButton);
        RegisterActionHover(enhanceButton);

        var equippedPanel = frame.Find("EquippedCardPanel");
        if (equippedPanel == null) return;

        var hint = equippedPanel.Find("UnequipHint")?.GetComponent<TMP_Text>();
        if (hint != null)
        {
            hint.fontSize = 27f;
            hint.enableAutoSizing = false;
            hint.rectTransform.sizeDelta = new Vector2(-20f, 46f);
            hint.rectTransform.anchoredPosition = new Vector2(0f, 34f);
            hint.text = "슬롯을 눌러 장착 해제";
        }

        var heading = CreateMaterialLabel(equippedPanel, fontSource, "SpiritMaterialsTitle", 28f);
        heading.text = "강화 재료";
        heading.color = new Color32(255, 230, 178, 255);
        SetLabelBounds(heading.rectTransform, 0f, 1f, 1f, new Vector2(16f, -83f), new Vector2(-16f, -44f));

        spiritCountLabels = new TMP_Text[4];
        for (int i = 0; i < spiritCountLabels.Length; i++)
        {
            var label = CreateMaterialLabel(equippedPanel, fontSource, $"SpiritCount{i}", 27f);
            float left = (i % 2) * 0.5f;
            float top = -88f - (i / 2) * 43f;
            SetLabelBounds(label.rectTransform, left, left + 0.5f, 1f, new Vector2(16f, top - 39f), new Vector2(-10f, top));
            spiritCountLabels[i] = label;
        }

        spiritCountLabels[0].color = new Color32(255, 150, 109, 255);
        spiritCountLabels[1].color = new Color32(151, 207, 255, 255);
        spiritCountLabels[2].color = new Color32(159, 225, 166, 255);
        spiritCountLabels[3].color = new Color32(239, 204, 128, 255);
    }

    private void RegisterActionHover(Button button)
    {
        if (button == null) return;

        var trigger = button.GetComponent<EventTrigger>() ?? button.gameObject.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            hoveredActionButton = button;
            RefreshActionHint();
        });

        var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ =>
        {
            if (hoveredActionButton != button) return;

            hoveredActionButton = null;
            RefreshActionHint();
        });

        trigger.triggers.Add(enter);
        trigger.triggers.Add(exit);
    }

    private static void ResizeFooterButton(Button button, float x, float y, float width)
    {
        if (button == null) return;

        var rect = (RectTransform)button.transform;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, 64f);

        var label = button.GetComponentInChildren<TMP_Text>(true);
        if (label == null) return;

        label.enableAutoSizing = false;
        label.fontSize = 32f;
    }

    private static TMP_Text CreateMaterialLabel(Transform parent, TMP_Text fontSource, string name, float size)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(parent, false);
        if (fontSource != null)
            label.font = fontSource.font;

        label.fontSize = size;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    private static void SetLabelBounds(RectTransform label, float left, float right, float vertical, Vector2 min, Vector2 max)
    {
        label.anchorMin = new Vector2(left, vertical);
        label.anchorMax = new Vector2(right, vertical);
        label.offsetMin = min;
        label.offsetMax = max;
    }

    private void RefreshSpiritMaterials()
    {
        if (spiritCountLabels != null)
        {
            for (int i = 0; i < spiritCountLabels.Length; i++)
            {
                var element = (ElementType)((int)SpiritRewardManager.FirstElement + i);
                int owned = spirits?.GetCount(element) ?? 0;
                spiritCountLabels[i].text = $"{SpiritRewardManager.GetName(element)} 정령  {owned:N0}";
            }
        }

        RefreshActionHint();
    }

    private void RefreshActionHint()
    {
        if (enhancementCostLabel == null) return;

        enhancementCostLabel.color = new Color32(255, 232, 195, 255);
        if (hoveredActionButton != null && hoveredActionButton == equipButton)
        {
            enhancementCostLabel.text = "장착할 장비를 선택하세요";
            return;
        }

        if (selectedCard == null)
        {
            enhancementCostLabel.text = hoveredActionButton != null && hoveredActionButton == enhanceButton
                ? "강화할 장비를 선택하세요"
                : string.Empty;
            return;
        }

        int required = EquipmentUpgradeManager.GetRequiredSpiritCount(selectedCard.enhanceLevel);
        int available = spirits?.GetCount(selectedCard.element) ?? 0;
        string elementName = SpiritRewardManager.GetName(selectedCard.element);
        enhancementCostLabel.text = required == 0
            ? "최대 강화 단계"
            : $"+{selectedCard.enhanceLevel + 1} 강화 · {elementName} 정령 {required}개 필요 / {available:N0}개 보유";
        if (required > available)
            enhancementCostLabel.color = new Color32(255, 162, 130, 255);
    }

    private void OnDisable()
    {
        hoveredActionButton = null;
        if (spirits != null)
            spirits.InventoryChanged -= RefreshSpiritMaterials;
    }


    private void OnEnable()
    {
        spirits = SpiritRewardManager.Instance;
        if (spirits != null)
            spirits.InventoryChanged += RefreshSpiritMaterials;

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
        RefreshSpiritMaterials();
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
                "강화 실패: 같은 속성의 정령 수량이 부족하거나 최대 강화 상태입니다."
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
