using UnityEngine;

// 테스트용 단축키: 정령 카드 합성 → +3 강화 → 궤도 글로우를 빠르게 확인한다.
//
//  F1 : 테스트 속성 정령 카드(0등급) 8장 지급   (+3까지 올리는 데 7장 필요)
//  F2 : 0등급 카드 2장 → 1등급 1장 합성
//  F4 : 1등급 카드 2장 → 2등급 1장 합성
//  F3 : 무기 강화   F5 : 방어구 강화   F6 : 마법진 강화
//  F7 : 장착 아이템 강화 단계를 모두 +0으로 초기화 (다시 테스트할 때)
//  F8 : 테스트 속성 전환 (불 ↔ 물). 무기·마법진은 불, 방어구는 물이라 속성이 맞는 카드로 테스트
//
// +3까지 순서(불 무기 기준): F1 → F3 → F2 → F3 → F2 → F2 → F4 → F3
public class UpgradeTestHotkey : MonoBehaviour
{
    [SerializeField] private int giveCount = 8;

    private ElementType testElement = ElementType.Fire;

    private void Update()
    {
        var upg = EquipmentUpgradeManager.Instance;
        if (upg == null) return;

        if (Input.GetKeyDown(KeyCode.F1))
        {
            upg.GiveTestCards(testElement, 0, giveCount);
        }
        else if (Input.GetKeyDown(KeyCode.F2))
        {
            upg.FuseSpiritCards(testElement, 0);
        }
        else if (Input.GetKeyDown(KeyCode.F4))
        {
            upg.FuseSpiritCards(testElement, 1);
        }
        else if (Input.GetKeyDown(KeyCode.F3))
        {
            upg.EnhanceItem(upg.weapon);
        }
        else if (Input.GetKeyDown(KeyCode.F5))
        {
            upg.EnhanceItem(upg.armor);
        }
        else if (Input.GetKeyDown(KeyCode.F6))
        {
            upg.EnhanceItem(upg.magicCircle);
        }
        else if (Input.GetKeyDown(KeyCode.F7))
        {
            upg.weapon.enhanceLevel = 0;
            upg.armor.enhanceLevel = 0;
            upg.magicCircle.enhanceLevel = 0;
            Debug.Log("테스트: 장착 아이템 강화 단계를 모두 +0으로 초기화");
        }
        else if (Input.GetKeyDown(KeyCode.F8))
        {
            testElement = (testElement == ElementType.Fire) ? ElementType.Water : ElementType.Fire;
            Debug.Log($"테스트 속성 전환: {testElement}");
        }
    }
}
