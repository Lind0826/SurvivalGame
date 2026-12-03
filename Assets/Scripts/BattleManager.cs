using UnityEngine;

public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance { get; private set; }
    private bool isMatchOver = false;

    private void Awake()
    {
        Instance = this;
    }

    public void OnCharacterKO(bool isPlayer)
    {
        if (isMatchOver) return;
        isMatchOver = true;

        if (isPlayer)
        {
            Debug.Log("=== 대전 패배! (패자 보상 지급 예정) ===");
        }
        else
        {
            Debug.Log("=== 대전 승리! (승자 +1등급 보상 지급 예정) ===");
        }
    }
}