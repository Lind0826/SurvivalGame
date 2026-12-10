using UnityEngine;

// 캐릭터 주위를 도는 장착 아이템 구체.
// 장착 정보는 EquipmentCardManager.EquippedCards(0 무기, 1 방어구, 2 마법진)를 직접 읽는다.
// 비어 있는 슬롯의 구체와 글로우는 숨긴다. 슬롯 자리는 고정(무기 0°, 방어구 120°, 마법진 240°)이다.
public class OrbitEquipmentDisplay : MonoBehaviour
{
    [Header("회전 설정")]
    [SerializeField] private Transform orbitPivot;
    [SerializeField] private float orbitRadius = 1.15f;
    [SerializeField] private float orbitSpeed = 120f; // 초당 회전 각도

    [Header("궤도 아이템 3개(무기/방어구/마법진)")]
    [SerializeField] private SpriteRenderer weaponRenderer;
    [SerializeField] private SpriteRenderer armorRenderer;
    [SerializeField] private SpriteRenderer magicRenderer;

    [Header("강화 글로우(선택: 각 아이템 뒤쪽 빛 스프라이트)")]
    [SerializeField] private SpriteRenderer weaponGlow;
    [SerializeField] private SpriteRenderer armorGlow;
    [SerializeField] private SpriteRenderer magicGlow;

    [Header("플레이어 기준 정렬 순서")]
    [SerializeField] private int playerSortingOrder = 10;

    private static readonly string[] SlotNames = { "무기", "방어구", "마법진" };

    private float currentAngle;
    private readonly int[] lastVisible = { -1, -1, -1 };   // -1 = 아직 판정 전, 0 = 숨김, 1 = 표시

    private void Awake()
    {
        // 첫 프레임에 구체가 잠깐 보이지 않도록 시작할 때 먼저 모두 숨긴다.
        HideSlot(weaponRenderer, weaponGlow);
        HideSlot(armorRenderer, armorGlow);
        HideSlot(magicRenderer, magicGlow);
    }

    private void Update()
    {
        if (orbitPivot == null) return;

        currentAngle += orbitSpeed * Time.deltaTime;
        if (currentAngle >= 360f) currentAngle -= 360f;

        var cardMgr = EquipmentCardManager.Instance;

        UpdateSlot(0, GetCard(cardMgr, 0), weaponRenderer, weaponGlow, 0f);
        UpdateSlot(1, GetCard(cardMgr, 1), armorRenderer, armorGlow, 120f);
        UpdateSlot(2, GetCard(cardMgr, 2), magicRenderer, magicGlow, 240f);
    }

    private static EquipmentCard GetCard(EquipmentCardManager mgr, int slotIndex)
    {
        if (mgr == null || mgr.EquippedCards == null) return null;
        if (slotIndex < 0 || slotIndex >= mgr.EquippedCards.Length) return null;
        return mgr.EquippedCards[slotIndex];
    }

    private void UpdateSlot(int slotIndex, EquipmentCard card, SpriteRenderer itemSr, SpriteRenderer glowSr, float angleOffset)
    {
        if (itemSr == null) return;

        // 장착하지 않았으면 구체와 글로우를 모두 숨기고 끝
        if (card == null)
        {
            LogVisibilityChange(slotIndex, false);
            HideSlot(itemSr, glowSr);
            return;
        }

        LogVisibilityChange(slotIndex, true);
        SetActiveIfChanged(itemSr.gameObject, true);

        float rad = (currentAngle + angleOffset) * Mathf.Deg2Rad;
        Vector3 localPos = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * orbitRadius;
        itemSr.transform.localPosition = localPos;

        // 속성 색 적용(가이드 2-1/2-4: 불 빨강, 물 파랑, 바람 초록, 흙 노랑)
        Color baseColor = GetElementColor(card.element);
        itemSr.color = baseColor;

        // y좌표가 플레이어보다 아래(앞쪽)면 sortingOrder 높게, 위(뒤쪽)면 낮게
        bool inFront = localPos.y < 0f;
        int targetOrder = inFront ? playerSortingOrder + 2 : playerSortingOrder - 2;
        itemSr.sortingOrder = targetOrder;

        // +1 ~ +3 강화 글로우 연출
        if (glowSr != null)
        {
            if (card.enhanceLevel <= 0)
            {
                SetActiveIfChanged(glowSr.gameObject, false);
            }
            else
            {
                SetActiveIfChanged(glowSr.gameObject, true);
                glowSr.transform.localPosition = localPos;
                glowSr.sortingOrder = targetOrder - 1;

                int lv = Mathf.Clamp(card.enhanceLevel, 1, 3);
                float scale = 1.15f + lv * 0.15f;   // +1: 1.3, +2: 1.45, +3: 1.6
                float alpha = 0.25f + lv * 0.22f;   // +1: 0.47, +2: 0.69, +3: 0.91

                glowSr.transform.localScale = Vector3.one * scale;
                Color glowColor = baseColor;
                glowColor.a = Mathf.Clamp01(alpha);
                glowSr.color = glowColor;
            }
        }
    }

    private static void HideSlot(SpriteRenderer itemSr, SpriteRenderer glowSr)
    {
        if (itemSr != null) SetActiveIfChanged(itemSr.gameObject, false);
        if (glowSr != null) SetActiveIfChanged(glowSr.gameObject, false);
    }

    private static void SetActiveIfChanged(GameObject obj, bool active)
    {
        if (obj.activeSelf != active) obj.SetActive(active);
    }

    // 표시/숨김이 바뀔 때만 한 줄 로그 (스크립트가 제대로 적용됐는지 Console에서 확인하는 용도)
    private void LogVisibilityChange(int slotIndex, bool visible)
    {
        int v = visible ? 1 : 0;
        if (lastVisible[slotIndex] == v) return;
        lastVisible[slotIndex] = v;
        Debug.Log($"[Orbit] {SlotNames[slotIndex]} 구체 {(visible ? "표시" : "숨김")}");
    }

    private Color GetElementColor(ElementType element)
    {
        return element switch
        {
            ElementType.Fire => new Color(1f, 0.25f, 0.2f, 1f),   // 불: 빨강
            ElementType.Water => new Color(0.25f, 0.6f, 1f, 1f),  // 물: 파랑
            ElementType.Wind => new Color(0.3f, 1f, 0.3f, 1f),    // 바람: 초록
            ElementType.Earth => new Color(1f, 0.85f, 0.2f, 1f),  // 흙: 노랑
            _ => Color.white
        };
    }
}
