
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class EquipmentSlotUI : MonoBehaviour
{
    [Header("슬롯 정보")]
    public EquipmentSlotType slotType;

    [Header("카드 이름 표시")]
    public TMP_Text cardText;

    [Header("장비 이미지 표시")]
    public Image itemImage;
    public Sprite emptySlotSprite;
    [SerializeField] private Color emptySlotColor = Color.white;
    [SerializeField] private TMP_Text slotStateText;
    [SerializeField] private bool fitCardToParent;

    [Header("인벤토리 연결")]
    public EquipmentCardInventoryUI inventoryUI;

    [Header("슬롯 기능")]
    [SerializeField] private bool canUnequip = true;

    private Button slotButton;

    private void OnEnable() => FitCard();

    private void LateUpdate() => FitCard();

    private void FitCard()
    {
        if (!fitCardToParent || transform is not RectTransform card ||
            card.parent is not RectTransform area || card.rect.width <= 0f ||
            card.rect.height <= 0f || area.rect.width <= 0f || area.rect.height <= 0f)
            return;

        float scale = Mathf.Min(1f, Mathf.Min(
            area.rect.width / card.rect.width, area.rect.height / card.rect.height));
        if (!Mathf.Approximately(card.localScale.x, scale))
            card.localScale = new Vector3(scale, scale, 1f);
    }

    private Material goldFrame;

    private void OnDestroy()
    {
        if (goldFrame) Destroy(goldFrame);
    }

    private void Awake()
    {
        if (TryGetComponent<Image>(out var frame) && frame != itemImage)
        {
            var shader = Resources.Load<Shader>("EquipmentSlotGold");
            if (shader && shader.isSupported)
            {
                goldFrame = new Material(shader);
                frame.material = goldFrame;
            }
        }
        slotButton = GetComponent<Button>();

        if (slotButton != null && canUnequip)
        {
            slotButton.onClick.AddListener(UnequipSlot);
        }
    }

    // 장착된 카드 표시

    public void UpdateSlot(EquipmentCard card)
    {
        if (cardText != null)
        {
            cardText.text = "";
        }

        // 인벤토리 장착 슬롯에 툴팁 기능 연결
        if (inventoryUI != null)
        {
            EquipmentCardTooltip tooltip =
                GetComponent<EquipmentCardTooltip>();

            if (tooltip == null)
            {
                tooltip =
                    gameObject.AddComponent<EquipmentCardTooltip>();
            }

            tooltip.Initialize(card, inventoryUI);

            if (card == null)
            {
                inventoryUI.HideTooltip();
            }
        }

        // 기존 장비 이미지 표시
        if (itemImage == null) return;

        Sprite cardSprite = card?.icon;
        if (slotStateText != null)
        {
            slotStateText.gameObject.SetActive(cardSprite == null);
            if (cardSprite == null)
            {
                string slotName = slotType switch
                {
                    EquipmentSlotType.Weapon => "무기",
                    EquipmentSlotType.Armor => "방어구",
                    _ => "마법진"
                };
                slotStateText.text = card == null
                    ? $"{slotName}\n<size=75%>미장착</size>"
                    : $"{card.itemName}\n<size=75%>장착 중</size>";
            }
        }
        itemImage.sprite = cardSprite != null ? cardSprite : emptySlotSprite;
        itemImage.color = cardSprite != null ? Color.white : emptySlotColor;
        itemImage.enabled = itemImage.sprite != null;
        CardBorderLight.Bind(itemImage, cardSprite ? card : null);
    }

    // 슬롯 클릭 시 장비 해제
    private void UnequipSlot()
    {
        EquipmentCardManager manager = EquipmentCardManager.Instance;

        if (manager == null) return;

        int slotIndex = (int)slotType;

        bool success = manager.UnequipCard(slotIndex);

        if (success)
        {
            if (inventoryUI != null)
            {
                inventoryUI.RefreshAfterUnequip();
            }
            else
            {
                UpdateSlot(null);
                Debug.LogWarning("인벤토리 UI가 연결되지 않았습니다.");
            }
        }
    }
}
