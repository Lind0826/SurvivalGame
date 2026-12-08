using UnityEngine;
using TMPro; // Legacy Text를 쓰신다면 using UnityEngine.UI; 로 변경

public class GameFlowManager : MonoBehaviour
{
    public enum FlowState { Room, Playing, ClearPrompt, Result }
    public enum GameMode { Field, PvPBot }

    public static GameFlowManager Instance { get; private set; }

    [Header("현재 흐름 상태")]
    public FlowState currentState = FlowState.Room;

    [Header("방 화면 선택 값")]
    public string selectedCharacter = "기본 검사";
    public GameMode selectedMode = GameMode.Field;

    [Header("모드별 전투 대상")]
    [SerializeField] private GameObject enemyBotObject;
    [SerializeField] private GameObject[] fieldObjects; // Monster_01, Boss_01 등 연결

    [Header("화면 패널")]
    [SerializeField] private GameObject roomPanel;
    [SerializeField] private GameObject playingHudPanel;
    [SerializeField] private GameObject clearPromptPanel; // "CLEAR! 아무 키나 누르세요" 패널 (없으면 resultPanel 재사용 가능)
    [SerializeField] private GameObject resultPanel;      // 보상 확인 + 클리어(로비 복귀) 버튼 패널

    [Header("UI 텍스트(선택 연결)")]
    [SerializeField] private TMP_Text roomSelectionText;
    [SerializeField] private TMP_Text clearPromptText;
    [SerializeField] private TMP_Text resultSummaryText;

    [Header("클리어 알림 입력 대기")]
    [SerializeField] private float clearAdvanceDelay = 0.25f;

    private float clearEnteredTime;
    private string pendingResultTitle;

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
    public void OnClickReturnToRoom() => EnterRoom(); // 보상 결과창의 클리어 버튼에 연결

    public void EnterRoom()
    {
        if (currentState == FlowState.Playing)
        {
            SpiritRewardManager.Instance?.DiscardPendingCards();
        }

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
        ResetAllResettables();
    }

    // 1단계: 전투 종료 시 먼저 호출됨 -> "CLEAR! 아무 키나 클릭" 표시
    public void ShowResult(string resultTitle)
    {
        if (currentState == FlowState.ClearPrompt || currentState == FlowState.Result) return;

        currentState = FlowState.ClearPrompt;
        clearEnteredTime = Time.unscaledTime;
        pendingResultTitle = resultTitle;

        ApplyStateUI();

        if (clearPromptText != null)
        {
            clearPromptText.text = $"{resultTitle}\n아무 키나 마우스를 눌러 보상 확인";
        }
    }

    // 2단계: 아무 키/마우스 입력 시 호출 -> 보상 지급 + 보상 결과창 열기
    private void OpenRewardResult()
    {
        currentState = FlowState.Result;

        var rewardMgr = SpiritRewardManager.Instance;
        rewardMgr?.ClaimPendingCardsToInventory();

        ApplyStateUI();

        if (resultSummaryText != null)
        {
            int totalOwned = rewardMgr != null ? rewardMgr.OwnedCards.Count : 0;
            resultSummaryText.text = $"{pendingResultTitle} 보상 획득!\n총 보유 정령 카드: {totalOwned}장";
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
        if (clearPromptPanel != null) clearPromptPanel.SetActive(currentState == FlowState.ClearPrompt);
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

    private void ResetAllResettables()
    {
        var behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var b in behaviours)
        {
            if (b is IResettable resettable)
            {
                resettable.ResetState();
            }
        }
    }

    private void Update()
    {
        if (currentState == FlowState.Playing && Input.GetKeyDown(KeyCode.Escape))
        {
            EnterRoom();
            return;
        }

        // 1단계(ClearPrompt)에서만 아무 키/마우스 입력을 받아 2단계(보상 결과창)로 이동
        if (currentState == FlowState.ClearPrompt)
        {
            if (Time.unscaledTime - clearEnteredTime >= clearAdvanceDelay)
            {
                if (Input.GetMouseButtonDown(0) || Input.anyKeyDown)
                {
                    OpenRewardResult();
                }
            }
        }
    }
}