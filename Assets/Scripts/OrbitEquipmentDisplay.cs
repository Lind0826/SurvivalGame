using UnityEngine;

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

    private float currentAngle;

    private void Update()
    {
        if (orbitPivot == null) return;

        currentAngle += orbitSpeed * Time.deltaTime;
        if (currentAngle >= 360f) currentAngle -= 360f;

        var upg = EquipmentUpgradeManager.Instance;
        if (upg == null) return;

        UpdateSlot(upg.weapon, weaponRenderer, weaponGlow, 0f);
        UpdateSlot(upg.armor, armorRenderer, armorGlow, 120f);
        UpdateSlot(upg.magicCircle, magicRenderer, magicGlow, 240f);
    }

    private void UpdateSlot(EquippedItem item, SpriteRenderer itemSr, SpriteRenderer glowSr, float angleOffset)
    {
        if (item == null || itemSr == null) return;

        float rad = (currentAngle + angleOffset) * Mathf.Deg2Rad;
        Vector3 localPos = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * orbitRadius;
        itemSr.transform.localPosition = localPos;

        // 속성 색 적용(가이드 2-1/2-4: 불 빨강, 물 파랑, 기본/기타 회색)
        Color baseColor = GetElementColor(item.element);
        itemSr.color = baseColor;

        // y좌표가 플레이어보다 아래(앞쪽)면 sortingOrder 높게, 위(뒤쪽)면 낮게
        bool inFront = localPos.y < 0f;
        int targetOrder = inFront ? playerSortingOrder + 2 : playerSortingOrder - 2;
        itemSr.sortingOrder = targetOrder;

        // +1 ~ +3 강화 글로우 연출
        if (glowSr != null)
        {
            if (item.enhanceLevel <= 0)
            {
                glowSr.gameObject.SetActive(false);
            }
            else
            {
                glowSr.gameObject.SetActive(true);
                glowSr.transform.localPosition = localPos;
                glowSr.sortingOrder = targetOrder - 1;

                int lv = Mathf.Clamp(item.enhanceLevel, 1, 3);
                float scale = 1.15f + lv * 0.15f;   // +1: 1.3, +2: 1.45, +3: 1.6
                float alpha = 0.25f + lv * 0.22f;   // +1: 0.47, +2: 0.69, +3: 0.91

                glowSr.transform.localScale = Vector3.one * scale;
                Color glowColor = baseColor;
                glowColor.a = Mathf.Clamp01(alpha);
                glowSr.color = glowColor;
            }
        }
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