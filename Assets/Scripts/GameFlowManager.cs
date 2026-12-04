using UnityEngine;
using TMPro; // Legacy Text를 쓰신다면 using UnityEngine.UI; 로 변경

public class GameFlowManager : MonoBehaviour
{
    public enum FlowState { Room, Playing, Result }
    public enum GameMode { Field, PvPBot }

    public static GameFlowManager Instance { get; private set; }

    [Header("현재 흐름 상태")]
    public FlowState currentState = FlowState.Room;

    [Header("방 화면 선택 값")]
    public string selectedCharacter = "기본 검사";
    public GameMode selectedMode = GameMode.Field;

    [Header("화면 패널")]
    [Header("모드별 전투 대상")]
    [SerializeField] private GameObject enemyBotObject;
    [SerializeField] private GameObject[] fieldObjects; // Monster_01, Boss_01 등 연결
    [SerializeField] private GameObject roomPanel;
    [SerializeField] private GameObject playingHudPanel;
    [SerializeField] private GameObject resultPanel;

    [Header("UI 텍스트(선택 연결)")]
    [SerializeField] private TMP_Text roomSelectionText; // Legacy면 Text
    [SerializeField] private TMP_Text resultSummaryText; // Legacy면 Text

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        EnterRoom();
    }

    // --- 방 화면 선택용 버튼 메서드 ---
    public void ToggleCharacter()
    {
        selectedCharacter = (selectedCharacter == "기본 검사") ? "화염 술사" : "기본 검사";
        RefreshRoomText();
    }

    public void ToggleGameMode()
    {
        selectedMode = (selectedMode == GameMode.Field) ? GameMode.PvPBot : GameMode.Field;
        RefreshRoomText();
    }

    public void OnClickStartGame() => StartGame();
    public void OnClickReturnToRoom() => EnterRoom();

    public void EnterRoom()
    {

        currentState = FlowState.Room;
        Time.timeScale = 1f;
        ApplyStateUI();
        RefreshRoomText();
        ApplyModeTargets();
    }

    public void StartGame()
    {
        currentState = FlowState.Playing;
        Time.timeScale = 1f;
        ApplyStateUI();
        ApplyModeTargets();
    }

    public void ShowResult(string resultTitle)
    {
        if (currentState == FlowState.Result) return;
        currentState = FlowState.Result;

        var rewardMgr = SpiritRewardManager.Instance;
        rewardMgr?.ClaimPendingCardsToInventory();

        ApplyStateUI();

        if (resultSummaryText != null)
        {
            int totalOwned = rewardMgr != null ? rewardMgr.OwnedCards.Count : 0;
            resultSummaryText.text = $"{resultTitle}\n총 보유 정령 카드: {totalOwned}장";
        }
    }

    private void RefreshRoomText()
    {
        if (roomSelectionText != null)
        {
            roomSelectionText.text =
                $"캐릭터: {selectedCharacter}\n" +
                $"게임 모드: {selectedMode}";
        }
    }

    private void ApplyStateUI()
    {
        if (roomPanel != null) roomPanel.SetActive(currentState == FlowState.Room);
        if (playingHudPanel != null) playingHudPanel.SetActive(currentState == FlowState.Playing);
        if (resultPanel != null) resultPanel.SetActive(currentState == FlowState.Result);
    }
    private void ApplyModeTargets()
    {
        bool isPlaying = (currentState == FlowState.Playing);
        bool isField = isPlaying && (selectedMode == GameMode.Field);
        bool isPvpBot = isPlaying && (selectedMode == GameMode.PvPBot);

        if (enemyBotObject != null)
        {
            enemyBotObject.SetActive(isPvpBot);
        }

        if (fieldObjects != null)
        {
            foreach (var obj in fieldObjects)
            {
                if (obj != null)
                {
                    obj.SetActive(isField);
                }
            }
        }
    }
}