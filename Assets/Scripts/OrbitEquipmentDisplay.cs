using System;
using System.Collections.Generic;
using UnityEngine;

// 캐릭터 주위를 도는 장착 장비 아이콘.
// 장착 정보는 EquipmentCardManager.EquippedCards(0 무기, 1 방어구, 2 마법진)를 직접 읽는다.
// 비어 있는 슬롯은 숨기고 강화 단계로 아이콘의 투명도를 조절한다.
public class OrbitEquipmentDisplay : MonoBehaviour
{
    [Header("회전 설정")]
    [SerializeField] private Transform orbitPivot;
    [SerializeField] private float orbitRadius = .82f;
    [SerializeField] private float orbitSpeed = 120f; // 초당 회전 각도

    [Header("궤도 아이템 3개(무기/방어구/마법진)")]
    [SerializeField] private SpriteRenderer weaponRenderer;
    [SerializeField] private SpriteRenderer armorRenderer;
    [SerializeField] private SpriteRenderer magicRenderer;

    // 이전 씬에 저장된 원형 효과를 시작 시 비활성화한다.
    [SerializeField, HideInInspector] private SpriteRenderer weaponGlow;
    [SerializeField, HideInInspector] private SpriteRenderer armorGlow;
    [SerializeField, HideInInspector] private SpriteRenderer magicGlow;

    [Header("플레이어 기준 정렬 순서")]
    [SerializeField] private int playerSortingOrder = 10;

    private readonly Dictionary<(EquipmentType, ElementType), Sprite> icons = new();

    private float weaponAngle;
    private float armorAngle = 120f;
    private float magicAngle = 240f;

    public bool TryGetSlotVisual(EquipmentSlotType slot, out SpriteRenderer item, out Vector2 direction)
    {
        item = slot switch
        {
            EquipmentSlotType.Weapon => weaponRenderer,
            EquipmentSlotType.Armor => armorRenderer,
            _ => magicRenderer
        };
        direction = Vector2.zero;
        if (item == null || item.sprite == null || !item.gameObject.activeInHierarchy || orbitRadius <= 0f)
            return false;

        direction = (Vector2)item.transform.localPosition / orbitRadius;
        return true;
    }

    private void Awake()
    {
        HideRenderer(weaponRenderer);
        HideRenderer(armorRenderer);
        HideRenderer(magicRenderer);
        HideRenderer(weaponGlow);
        HideRenderer(armorGlow);
        HideRenderer(magicGlow);

        foreach (Sprite sprite in Resources.LoadAll<Sprite>("OrbitEquipmentIcons"))
        {
            string[] parts = sprite.name.Split('_');
            if (parts.Length == 2 &&
                Enum.TryParse(parts[0], out EquipmentType type) &&
                Enum.TryParse(parts[1], out ElementType element))
            {
                icons[(type, element)] = sprite;
            }
        }
    }

    private void Update()
    {
        if (orbitPivot == null) return;

        var cardMgr = EquipmentCardManager.Instance;

        float deltaTime = Time.deltaTime;
        UpdateSlot(GetCard(cardMgr, (int)EquipmentSlotType.Weapon), weaponRenderer, ref weaponAngle, deltaTime);
        UpdateSlot(GetCard(cardMgr, (int)EquipmentSlotType.Armor), armorRenderer, ref armorAngle, deltaTime);
        UpdateSlot(GetCard(cardMgr, (int)EquipmentSlotType.MagicCircle), magicRenderer, ref magicAngle, deltaTime);
    }

    private static EquipmentCard GetCard(EquipmentCardManager mgr, int slotIndex)
    {
        if (mgr == null || mgr.EquippedCards == null) return null;
        if (slotIndex < 0 || slotIndex >= mgr.EquippedCards.Length) return null;
        return mgr.EquippedCards[slotIndex];
    }

    private void UpdateSlot(EquipmentCard card, SpriteRenderer itemSr, ref float angle, float deltaTime)
    {
        int level = Mathf.Clamp(card?.enhanceLevel ?? 0, 0, EquipmentUpgradeManager.MaxEnhanceLevel);
        angle = Mathf.Repeat(angle + orbitSpeed * (1f + level * 0.1f) * deltaTime, 360f);

        if (itemSr == null) return;

        if (card == null)
        {
            HideRenderer(itemSr);
            return;
        }

        Sprite icon = GetIcon(card);
        if (icon == null)
        {
            HideRenderer(itemSr);
            return;
        }

        if (itemSr.sprite != icon) itemSr.sprite = icon;
        float strength = level / (float)EquipmentUpgradeManager.MaxEnhanceLevel;
        itemSr.color = new Color(1f, 1f, 1f, Mathf.Lerp(.38f, 1f, strength));

        float rad = angle * Mathf.Deg2Rad;
        Vector3 localPos = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * orbitRadius;
        itemSr.transform.localPosition = localPos;

        // y좌표가 플레이어보다 아래(앞쪽)면 sortingOrder 높게, 위(뒤쪽)면 낮게
        bool inFront = localPos.y < 0f;
        int targetOrder = inFront ? playerSortingOrder + 2 : playerSortingOrder - 2;
        itemSr.sortingOrder = targetOrder;
        SetActiveIfChanged(itemSr.gameObject, true);

    }

    private Sprite GetIcon(EquipmentCard card)
    {
        EquipmentType type = card.slotType == EquipmentSlotType.MagicCircle
            ? EquipmentType.None
            : card.equipmentType;
        if (type == EquipmentType.None && card.slotType != EquipmentSlotType.MagicCircle)
        {
            if (card.icon != null) return card.icon;
            type = card.slotType == EquipmentSlotType.Armor ? EquipmentType.Armor : EquipmentType.Sword;
        }

        if (icons.TryGetValue((type, card.element), out Sprite icon)) return icon;
        if (card.icon != null) return card.icon;
        return icons.TryGetValue((type, ElementType.None), out icon) ? icon : null;
    }

    private static void HideRenderer(SpriteRenderer renderer)
    {
        if (renderer != null) SetActiveIfChanged(renderer.gameObject, false);
    }

    private static void SetActiveIfChanged(GameObject obj, bool active)
    {
        if (obj.activeSelf != active) obj.SetActive(active);
    }

}
