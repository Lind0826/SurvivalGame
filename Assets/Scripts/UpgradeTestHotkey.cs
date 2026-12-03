using UnityEngine;

public class UpgradeTestHotkey : MonoBehaviour
{
    private void Update()
    {
        var upg = EquipmentUpgradeManager.Instance;
        if (upg == null) return;

        if (Input.GetKeyDown(KeyCode.F1))
        {
            upg.GiveTestCards(ElementType.Fire, 0, 2);
        }
        else if (Input.GetKeyDown(KeyCode.F2))
        {
            upg.FuseSpiritCards(ElementType.Fire, 0);
        }
        else if (Input.GetKeyDown(KeyCode.F3))
        {
            upg.EnhanceItem(upg.weapon);
        }
    }
}