using UnityEngine;

public class BattleManager : MonoBehaviour, IResettable
{
    public static BattleManager Instance { get; private set; }
    private bool isMatchOver = false;

    private void Awake()
    {
        Instance = this;
    }

    // 새 판 시작 시 GameFlowManager가 호출
    public void ResetState()
    {
        isMatchOver = false;
    }

    public void OnCharacterKO(bool isPlayer)
    {
        if (isMatchOver) return;
        isMatchOver = true;

        bool isField = GameFlowManager.Instance != null
            && GameFlowManager.Instance.selectedMode == GameFlowManager.GameMode.Field;

        if (isPlayer)
        {
            // 필드에서 죽어도 모은 정령 카드는 결과창에서 지급된다 (GameFlowManager.ShowResult)
            string title = isField ? "필드 실패 (사망)" : "대전 패배";
            Debug.Log($"=== {title}! ===");
            GameFlowManager.Instance?.ShowResult(title);
        }
        else
        {
            Debug.Log("=== 대전 승리! ===");
            GameFlowManager.Instance?.ShowResult("대전 승리");
        }
    }
}
