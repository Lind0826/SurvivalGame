using UnityEngine;

public class BattleManager : MonoBehaviour, IResettable
{
    public static BattleManager Instance { get; private set; }

    private bool isMatchOver = false;
    private int botsRemaining;   // PvP 대전에서 아직 쓰러지지 않은 봇 수

    public int BotsRemaining => botsRemaining;

    private void Awake()
    {
        Instance = this;
    }

    // 새 판 시작 시 GameFlowManager가 호출
    public void ResetState()
    {
        isMatchOver = false;
        botsRemaining = 0;
    }

    // PvP 대전 시작 시 GameFlowManager가 호출: 이번 판에 등장하는 봇 수를 알려준다.
    public void BeginMatch(int botCount)
    {
        isMatchOver = false;
        botsRemaining = Mathf.Max(0, botCount);
    }

    public void OnCharacterKO(bool isPlayer)
    {
        if (isMatchOver) return;

        bool isField = GameFlowManager.Instance != null
            && GameFlowManager.Instance.selectedMode == GameFlowManager.GameMode.Field;

        if (isPlayer)
        {
            isMatchOver = true;

            // 필드에서 죽어도 모은 정령 카드는 결과창에서 지급된다 (GameFlowManager.ShowResult)
            string title = isField ? "필드 실패 (사망)" : "대전 패배";
            Debug.Log($"=== {title}! ===");
            GameFlowManager.Instance?.ShowResult(title);
            return;
        }

        // 봇이 쓰러짐: 남은 봇이 있으면 계속, 모두 쓰러졌을 때만 승리
        botsRemaining = Mathf.Max(0, botsRemaining - 1);
        if (botsRemaining > 0)
        {
            Debug.Log($"봇 KO! 남은 봇: {botsRemaining}명");
            return;
        }

        isMatchOver = true;
        Debug.Log("=== 대전 승리! ===");
        GameFlowManager.Instance?.ShowResult("대전 승리");
    }
}
