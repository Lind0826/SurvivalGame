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
            Debug.Log("=== 대전 패배! ===");
            GameFlowManager.Instance?.ShowResult("대전 패배");
        }
        else
        {
            Debug.Log("=== 대전 승리! ===");
            GameFlowManager.Instance?.ShowResult("대전 승리");
        }
    }
}