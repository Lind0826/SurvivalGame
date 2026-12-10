
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameFlowManager : MonoBehaviour
{
    public enum FlowState { Room, Playing, Result }
    public enum GameMode { Field, PvPBot }

    public static GameFlowManager Instance { get; private set; }

    public const int MaxBotCount = 4;
    public const string FireCasterName = "화염술사";
    public const string SwordsmanName = "검사";

    [Header("현재 흐름 상태")]
    public FlowState currentState = FlowState.Room;

    [Header("방 화면 선택 값")]
    public string selectedCharacter = FireCasterName;
    public GameMode selectedMode = GameMode.Field;

    [Header("모드별 로비 배경")]
    [SerializeField] private Image lobbyBackground;
    [SerializeField] private Sprite fieldBackground;
    [SerializeField] private Sprite pvpBotBackground;

    // 전투 맵 관리 추가
    [Header("모드별 전투 맵")]
    [SerializeField] private GameObject fieldMap;
    [SerializeField] private GameObject pvpBotMap;

    [Header("PvP 봇 (방 화면에서 1~4명 설정)")]
    public int botCount = 1;
    [SerializeField] private GameObject botPrefab;
    [SerializeField] private GameObject botCountControls;

    [Header("PvP 시작 위치 랜덤 (플레이어와 봇)")]
    [SerializeField] private bool randomizeSpawnInPvP = true;
    [SerializeField] private Vector2 spawnAreaCenter = Vector2.zero;
    [SerializeField] private Vector2 spawnAreaSize = new Vector2(10f, 6f);
    [SerializeField] private float minSpawnDistance = 3f;

    [Header("화면 패널")]
    [Header("필드 모드 전투 대상")]
    [SerializeField] private GameObject[] fieldObjects;
    [SerializeField] private GameObject roomPanel;
    [SerializeField] private GameObject playingHudPanel;
    [SerializeField] private GameObject resultPanel;

    [Header("UI 텍스트(선택 연결)")]
    [SerializeField] private TMP_Text roomSelectionText;
    [SerializeField] private TMP_Text resultSummaryText;
    [SerializeField] private Image characterPreview;
    [SerializeField] private Image characterSilhouette;
    [SerializeField] private Sprite fireCasterProfile;
    [SerializeField] private Sprite swordsmanProfile;

    private readonly List<GameObject> spawnedBots = new List<GameObject>();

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

    private void Update()
    {
        if (currentState == FlowState.Playing &&
            Input.GetKeyDown(KeyCode.Escape))
        {
            EnterRoom();
        }
    }

    // 방 화면 선택용 버튼 메서드
    public void ToggleCharacter()
    {
        selectedCharacter = selectedCharacter == SwordsmanName ? FireCasterName : SwordsmanName;

        RefreshRoomText();
    }

    public void ToggleGameMode()
    {
        selectedMode = (selectedMode == GameMode.Field)
            ? GameMode.PvPBot
            : GameMode.Field;

        RefreshRoomText();
    }

    // 로비 배경 변경
    private void RefreshLobbyBackground()
    {
        if (lobbyBackground == null) return;

        Sprite selectedBackground = (selectedMode == GameMode.Field)
            ? fieldBackground
            : pvpBotBackground;

        if (selectedBackground != null)
        {
            lobbyBackground.sprite = selectedBackground;
        }
    }

    // 전투 맵 관리 추가
    private void RefreshBattleMaps()
    {
        bool isPlaying = currentState == FlowState.Playing;

        bool isField = isPlaying &&
                       selectedMode == GameMode.Field;

        bool isPvpBot = isPlaying &&
                        selectedMode == GameMode.PvPBot;

        if (fieldMap != null)
        {
            fieldMap.SetActive(isField);
        }

        if (pvpBotMap != null)
        {
            pvpBotMap.SetActive(isPvpBot);
        }
    }

    public void IncreaseBotCount() => SetBotCount(botCount + 1);
    public void DecreaseBotCount() => SetBotCount(botCount - 1);

    private void SetBotCount(int value)
    {
        botCount = Mathf.Clamp(value, 1, MaxBotCount);
        RefreshRoomText();
    }

    public void OnClickStartGame() => StartGame();
    public void OnClickReturnToRoom() => EnterRoom();

    public void EnterRoom()
    {
        // 판 도중에 방으로 나가면 임시 정령 카드 폐기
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
        botCount = Mathf.Clamp(botCount, 1, MaxBotCount);

        currentState = FlowState.Playing;
        Time.timeScale = 1f;

        ApplyStateUI();
        ApplyModeTargets();

        bool isPvpBot = selectedMode == GameMode.PvPBot;

        if (isPvpBot)
        {
            SpawnBots();
        }

        ResetAllResettables();

        BattleManager.Instance?.BeginMatch(
            isPvpBot ? spawnedBots.Count : 0
        );

        if (isPvpBot)
        {
            PlacePvPStartPositions();
        }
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
            int totalOwned = rewardMgr != null
                ? rewardMgr.OwnedCards.Count
                : 0;

            resultSummaryText.text =
                $"{resultTitle}\n총 보유 정령 카드: {totalOwned}장";
        }
    }

    private void RefreshRoomText()
    {
        Sprite profile = selectedCharacter == SwordsmanName ? swordsmanProfile : fireCasterProfile;
        if (profile != null)
        {
            if (characterPreview != null) characterPreview.sprite = profile;
            if (characterSilhouette != null) characterSilhouette.sprite = profile;
        }

        if (roomSelectionText != null)
        {
            string text =
                $"캐릭터: {selectedCharacter}\n" +
                $"게임 모드: {selectedMode}";

            if (selectedMode == GameMode.PvPBot)
            {
                text += $"\n적 수: {botCount}명";
            }

            roomSelectionText.text = text;
        }

        RefreshBotCountControls();
        RefreshLobbyBackground();
    }

    private void RefreshBotCountControls()
    {
        if (botCountControls == null) return;

        botCountControls.SetActive(
            currentState == FlowState.Room &&
            selectedMode == GameMode.PvPBot
        );
    }

    private void ApplyStateUI()
    {
        if (roomPanel != null)
            roomPanel.SetActive(currentState == FlowState.Room);

        if (playingHudPanel != null)
            playingHudPanel.SetActive(currentState == FlowState.Playing);

        if (resultPanel != null)
            resultPanel.SetActive(currentState == FlowState.Result);

        RefreshBotCountControls();

        // 로비 배경 표시 및 숨김
        if (lobbyBackground != null)
        {
            lobbyBackground.gameObject.SetActive(
                currentState == FlowState.Room
            );
        }

        // 전투 맵 관리 추가
        RefreshBattleMaps();
    }

    private void ApplyModeTargets()
    {
        bool isPlaying = currentState == FlowState.Playing;
        bool isField = isPlaying && selectedMode == GameMode.Field;
        bool isPvpBot = isPlaying && selectedMode == GameMode.PvPBot;

        if (!isPvpBot)
        {
            ClearSpawnedBots();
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

    // ---------- PvP 봇 생성 및 제거 ----------

    private void SpawnBots()
    {
        ClearSpawnedBots();

        if (botPrefab == null)
        {
            Debug.LogWarning("GameFlowManager에 Bot Prefab이 연결되지 않았습니다. 봇을 생성할 수 없습니다.");
            return;
        }

        for (int i = 0; i < botCount; i++)
        {
            GameObject bot = Instantiate(botPrefab);
            bot.name = $"EnemyBot_{i + 1}";
            bot.SetActive(true);
            spawnedBots.Add(bot);
        }

        Debug.Log($"PvP 봇 {spawnedBots.Count}명 생성");
    }

    private void ClearSpawnedBots()
    {
        foreach (var bot in spawnedBots)
        {
            if (bot != null) Destroy(bot);
        }

        spawnedBots.Clear();
    }

    // ---------- PvP 시작 위치 ----------

    private void PlacePvPStartPositions()
    {
        if (randomizeSpawnInPvP)
        {
            RandomizePvPSpawns();
        }
        else
        {
            for (int i = 0; i < spawnedBots.Count; i++)
            {
                float x = spawnAreaCenter.x
                    + (i - (spawnedBots.Count - 1) * 0.5f) * 2.5f;

                Teleport(
                    spawnedBots[i],
                    new Vector2(x, spawnAreaCenter.y + 2f)
                );
            }
        }
    }

    private void RandomizePvPSpawns()
    {
        var taken = new List<Vector2>();

        var player = FindFirstObjectByType<PlayerController>();

        if (player != null)
        {
            Vector2 p = PickSpawnPoint(taken);
            Teleport(player.gameObject, p);
            taken.Add(p);
        }

        foreach (var bot in spawnedBots)
        {
            if (bot == null) continue;

            Vector2 p = PickSpawnPoint(taken);
            Teleport(bot, p);
            taken.Add(p);
        }
    }

    private Vector2 PickSpawnPoint(List<Vector2> taken)
    {
        Vector2 best = spawnAreaCenter;
        float bestMinDist = -1f;

        for (int attempt = 0; attempt < 30; attempt++)
        {
            Vector2 candidate = spawnAreaCenter + new Vector2(
                Random.Range(
                    -spawnAreaSize.x * 0.5f,
                    spawnAreaSize.x * 0.5f
                ),
                Random.Range(
                    -spawnAreaSize.y * 0.5f,
                    spawnAreaSize.y * 0.5f
                )
            );

            float minDist = float.MaxValue;

            foreach (var t in taken)
            {
                minDist = Mathf.Min(
                    minDist,
                    Vector2.Distance(candidate, t)
                );
            }

            if (taken.Count == 0 || minDist >= minSpawnDistance)
                return candidate;

            if (minDist > bestMinDist)
            {
                bestMinDist = minDist;
                best = candidate;
            }
        }

        return best;
    }

    private static void Teleport(GameObject obj, Vector2 pos)
    {
        obj.transform.position = new Vector3(
            pos.x,
            pos.y,
            obj.transform.position.z
        );

        if (obj.TryGetComponent<Rigidbody2D>(out var rb))
        {
            rb.position = pos;
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(spawnAreaCenter, spawnAreaSize);
    }

    private void ResetAllResettables()
    {
        var behaviours = FindObjectsByType<MonoBehaviour>(
            FindObjectsInactive.Exclude,
            FindObjectsSortMode.None
        );

        foreach (var b in behaviours)
        {
            if (b is IResettable resettable)
            {
                resettable.ResetState();
            }
        }
    }
}
