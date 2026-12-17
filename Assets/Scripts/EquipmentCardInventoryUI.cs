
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
    private Image[] spiritIcons;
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
        spiritIcons = new Image[4];
        for (int i = 0; i < spiritIcons.Length; i++)
        {
            var cell = new GameObject($"MaterialCell{i}", typeof(RectTransform)).GetComponent<RectTransform>();
            cell.SetParent(equippedPanel, false);
            var icon = new GameObject($"Spirit {SpiritRewardManager.DisplayOrder[i]}", typeof(RectTransform), typeof(Image))
                .GetComponent<Image>();
            icon.rectTransform.SetParent(cell, false);
            SetLabelBounds(cell, i * .25f, (i + 1) * .25f, 1f,
                new Vector2(5, -170), new Vector2(-5, -86));
            var fit = icon.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1;
            icon.raycastTarget = false;
            spiritIcons[i] = icon;

            var label = CreateMaterialLabel(icon.transform, fontSource, $"SpiritCount{i}", 22);
            SetLabelBounds(label.rectTransform, 0, 1, 0, new Vector2(1, 1), new Vector2(-3, 31));
            label.alignment = TextAlignmentOptions.BottomRight;
            label.enableAutoSizing = true;
            label.fontSizeMin = 8;
            label.fontSizeMax = 22;
            label.fontStyle = FontStyles.Bold;
            label.outlineColor = Color.black;
            label.outlineWidth = .28f;
            spiritCountLabels[i] = label;
        }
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
                var element = SpiritRewardManager.DisplayOrder[i];
                int owned = spirits?.GetCount(element) ?? 0;
                spiritCountLabels[i].text = spiritIcons[i].enabled
                    ? $"×{owned:N0}" : $"{SpiritRewardManager.GetName(element)} ×{owned:N0}";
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
                : $"{spirits?.Gold:N0} G";
            return;
        }

        enhancementCostLabel.text = $"{selectedCard.itemName} +{selectedCard.enhanceLevel}   /   {spirits?.Gold:N0} G";
    }

    private void OnDisable()
    {
        hoveredActionButton = null;
        if (spirits != null)
            spirits.InventoryChanged -= RefreshSpiritMaterials;
    }

    private void BindSpiritMaterials()
    {
        spirits = SpiritRewardManager.Instance;
        if (spirits != null)
            spirits.InventoryChanged += RefreshSpiritMaterials;

        if (spiritIcons != null)
        {
            for (int i = 0; i < spiritIcons.Length; i++)
            {
                var icon = spiritIcons[i];
                icon.sprite = spirits != null ? spirits.GetArt(SpiritRewardManager.DisplayOrder[i], true) : null;
                icon.enabled = icon.sprite != null;
            }
        }
    }

    private void OnEnable()
    {
        BindSpiritMaterials();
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
            enhanceButton.onClick.AddListener(() => {
                if (selectedCard == null) { enhancementCostLabel.text = "강화할 카드를 먼저 선택하세요"; return; }
                HideTooltip();
                GearMarketUI.Instance.OpenForge(this, selectedCard);
            });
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
                CardBorderLight.Bind(cardImage, card);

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
        if (equipmentDetailText == null || tooltipPanel == null || hoverCard == null)
            return;

        string detail = DescribeCard(hoverCard);
        if (hoverCard.slotType != EquipmentSlotType.MagicCircle)
            detail += "\n<color=#FFD77E><b>합성 특수 스킬</b></color>\n" + hoverCard.option.Describe(hoverCard.enhanceLevel);
        equipmentDetailText.text = detail;
        tooltipPanel.gameObject.SetActive(true);
        tooltipPanel.SetAsLastSibling();
        float width = tooltipPanel.rect.width - 40f;
        tooltipPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            equipmentDetailText.GetPreferredValues(detail,width,0f).y + 40f);
    }

    public static string DescribeCard(EquipmentCard hoverCard)
    {
        EquipmentStatBonus bonus = hoverCard.BaseBonus();
        bool isMagic = hoverCard.slotType == EquipmentSlotType.MagicCircle;
        string detail =
            $"<b>{hoverCard.itemName}</b>\n" +
            $"속성: {SpiritRewardManager.GetName(hoverCard.element)}\n" +
            $"강화 단계: +{hoverCard.enhanceLevel} / +{EquipmentUpgradeManager.MaxEnhanceLevel}\n\n";

        string Stat(string label, float value) => $"{label}: {value:+0.##%;-0.##%;0%}\n";

        if (isMagic)
        {
            bool projectile = hoverCard.magicAttackType == MagicAttackType.Projectile;
            string attackType = projectile ? "직선 투사체형" : "자신 중심 범위형";
            float chargeTime = hoverCard.chargeTime * (1f + bonus.attackTime);
            detail += $"공격 유형: {attackType}\n" +
                $"시전 시간: {chargeTime:0.##}초 ({bonus.attackTime:+0.##%;-0.##%;0%})\n" +
                $"재사용 대기시간: {hoverCard.magicCooldown:0.##}초\n" +
                $"스킬 공격력: {hoverCard.GetMagicDamage():0.##} ({bonus.attackDamage:+0.##%;-0.##%;0%})\n" +
                Stat("공격 밀림", bonus.attackKnockback) + Stat("MP 소모", bonus.manaCost);
            detail += projectile
                ? $"투사체 크기: {hoverCard.GetProjectileSize():0.##}\n" + Stat("투사체 속도", bonus.projectileSpeed)
                : $"공격 반경: {hoverCard.GetAreaRadius():0.##}\n";
        }
        else
        {
            detail += hoverCard.equipmentType switch
            {
                EquipmentType.Sword or EquipmentType.Axe or EquipmentType.Bow or EquipmentType.Staff =>
                    Stat("공격 시간", bonus.attackTime) + Stat("공격력", bonus.attackDamage) +
                    Stat("공격 밀림", bonus.attackKnockback) + Stat("MP 소모", bonus.manaCost) +
                    (hoverCard.equipmentType is EquipmentType.Staff or EquipmentType.Bow
                        ? Stat("투사체 속도", bonus.projectileSpeed) : ""),
                EquipmentType.Shield => Stat("방어 시간", bonus.defenseTime) +
                    Stat("방어 후 지연", bonus.defenseRecovery) + Stat("피해 감소", bonus.damageReduction) +
                    Stat("받는 밀림", bonus.receivedKnockback),
                EquipmentType.Armor => Stat("피격 후 지연", bonus.hitRecovery) +
                    Stat("피해 감소", bonus.damageReduction) + Stat("받는 밀림", bonus.receivedKnockback),
                EquipmentType.Pendant => Stat("HP 회복", bonus.hpRegen) +
                    Stat("MP 회복", bonus.mpRegen) + Stat("BP 회복", bonus.bpRegen),
                EquipmentType.Boots => Stat("달리기 최대 속도", bonus.maxSpeed) +
                    Stat("달리기 가속도", bonus.acceleration) + Stat("BP 소모", bonus.bpCost),
                _ => "추가 능력치 없음"
            };
        }

        return detail;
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
            if (enhancementCostLabel != null) enhancementCostLabel.text = "먼저 장착할 카드를 선택하세요";
            return;
        }

        EquipmentCardManager manager = EquipmentCardManager.Instance;

        if (manager == null) return;

        bool success = manager.EquipCard(selectedCard);

        if (success)
        {
            selectedCard = null;

            RefreshEquippedSlots();
            RefreshCardList();
            UpdateSelectedCardDetails();
        }
        else
        {
            if (enhancementCostLabel != null) enhancementCostLabel.text = "이미 장착했거나 장착할 수 없는 카드입니다";
        }
    }

    public void RefreshAfterForge()
    {
        RefreshAfterUnequip();
        UpdateSelectedCardDetails();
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
