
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
    public EnemyBotController.Difficulty botDifficulty = EnemyBotController.Difficulty.Normal;
    private TMP_Text difficultyLabel;

    private RectTransform characterRow, plusRow;

    // The bot group has a plain Transform, while the character button is bottom anchored.
    private void AlignBotRow()
    {
        var group = plusRow.parent;
        var position = group.localPosition;
        float y = characterRow.localPosition.y - plusRow.localPosition.y;
        if (!Mathf.Approximately(position.y, y))
            group.localPosition = new Vector3(position.x, y, position.z);
    }

    private void LateUpdate()
    {
        if (currentState == FlowState.Room && plusRow != null && characterRow != null && plusRow.gameObject.activeInHierarchy)
            AlignBotRow();
    }

    private void BuildDifficultyButton()
    {
        if (botCountControls == null) return;
        var template = botCountControls.transform.Find("BotPlusButton");
        if (template == null) return;
        var button = Instantiate(template.GetComponent<Button>(), template.parent);
        button.name = "BotDifficulty";
        var plus = (RectTransform)template;
        var minus = template.parent.Find("BotMinusButton") as RectTransform;
        characterRow = roomPanel.transform.Find("ToggleCharacter") as RectTransform;
        var mode = roomPanel.transform.Find("ToggleGameMode") as RectTransform;
        if (characterRow != null && mode != null && minus != null)
        {
            float step = plus.rect.height + 3f;
            mode.anchoredPosition = new Vector2(mode.anchoredPosition.x, characterRow.anchoredPosition.y - step);
            minus.anchoredPosition = plus.anchoredPosition + Vector2.up * step;
            ((RectTransform)button.transform).anchoredPosition = plus.anchoredPosition + Vector2.up * (2f * step);
            plusRow = plus;
            AlignBotRow();
        }
        else
            ((RectTransform)button.transform).anchoredPosition += Vector2.up * 136f;
        button.onClick = new Button.ButtonClickedEvent();
        difficultyLabel = button.GetComponentInChildren<TMP_Text>(true);
        difficultyLabel.enableAutoSizing = true;
        difficultyLabel.fontSizeMin = 16;
        difficultyLabel.fontSizeMax = 30;
        button.onClick.AddListener(() =>
        {
            botDifficulty = (EnemyBotController.Difficulty)(((int)botDifficulty + 1) % 3);
            RefreshRoomText();
        });
    }
    [SerializeField] private GameObject swordsmanBotPrefab;
    [SerializeField] private GameObject fireCasterBotPrefab;
    [SerializeField] private GameObject botCountControls;

    [Header("PvP 시작 위치 랜덤 (플레이어와 봇)")]
    [SerializeField] private bool randomizeSpawnInPvP = true;
    [SerializeField] private Vector2 spawnAreaCenter = Vector2.zero;
    [SerializeField] private Vector2 spawnAreaSize = new Vector2(10f, 6f);
    [SerializeField] private float minSpawnDistance = 3f;

    [Header("화면 패널")]
    [Header("필드 모드 전투 대상")]
    [SerializeField] private FieldDropObject[] firstStageEnemies;
    [SerializeField] private GameObject fieldBoss;
    [SerializeField] private Vector2 fieldBossEntry = new Vector2(1f, -1.5f);
    private FieldDungeonMap firstDungeon, bossDungeon;
    private FieldStageGate fieldGate;
    public SpriteRenderer FieldMapSurface => (IsFieldBossStage ? bossDungeon : firstDungeon)?.Surface;
    private PlayerController fieldPlayer;
    public bool IsFieldBossStage { get; private set; }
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
        BuildDifficultyButton();
        EnterRoom();
        gameObject.AddComponent<GearMarketUI>().Initialize(roomPanel);
    }

    private void Update()
    {
        if (currentState == FlowState.Playing &&
            Input.GetKeyDown(KeyCode.Escape))
        {
            EnterRoom();
            return;
        }

        UpdateFieldStage();
    }

    private void UpdateFieldStage()
    {
        if (currentState != FlowState.Playing || selectedMode != GameMode.Field || IsFieldBossStage ||
            fieldBoss == null || firstDungeon == null || bossDungeon == null || firstStageEnemies == null || firstStageEnemies.Length == 0)
            return;

        foreach (var enemy in firstStageEnemies)
            if (enemy == null || !enemy.IsDefeated) return;

        if (fieldPlayer == null) fieldPlayer = FindFirstObjectByType<PlayerController>();
        if (fieldPlayer == null || fieldPlayer.HealthRatio <= 0f) return;

        if (fieldGate == null)
        {
            var gate = new GameObject("Field Stage Gate");
            gate.transform.SetParent(transform, false);
            gate.transform.position = firstDungeon.GatePosition;
            fieldGate = gate.AddComponent<FieldStageGate>();
            fieldGate.Initialize();
        }

        fieldGate.gameObject.SetActive(true);
        if (!fieldGate.Tick(fieldPlayer.transform.position)) return;

        IsFieldBossStage = true;
        ClearProjectiles();
        RefreshBattleMaps();
        Teleport(fieldPlayer.gameObject, fieldBossEntry);
        fieldBoss.SetActive(true);
        foreach (var resettable in fieldBoss.GetComponents<IResettable>())
            resettable.ResetState();
    }

    private static void ClearProjectiles()
    {
        foreach (var shot in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
        {
            shot.gameObject.SetActive(false);
            Destroy(shot.gameObject);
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

        bool showBossMap = isField && IsFieldBossStage;
        if (fieldMap != null) fieldMap.SetActive(false);
        if (pvpBotMap != null) pvpBotMap.SetActive(isPvpBot);
        if (firstDungeon != null) firstDungeon.gameObject.SetActive(isField && !showBossMap);
        if (bossDungeon != null) bossDungeon.gameObject.SetActive(showBossMap);
        if (fieldGate != null && (!isField || showBossMap)) fieldGate.gameObject.SetActive(false);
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
            SpiritRewardManager.Instance?.DiscardPendingSpirits();
        }

        if (currentState != FlowState.Room) ClearProjectiles();
        IsFieldBossStage = false;
        currentState = FlowState.Room;
        Time.timeScale = 1f;

        ApplyStateUI();
        RefreshRoomText();
        ApplyModeTargets();
    }

    private bool PrepareFieldDungeons()
    {
        if (firstDungeon != null && bossDungeon != null) return true;
        Sprite first = Resources.Load<Sprite>("FieldDungeon1");
        Sprite boss = Resources.Load<Sprite>("FieldDungeon2");
        if (first == null || boss == null)
        {
            Debug.LogError("필드 던전 바닥 리소스를 불러올 수 없습니다.");
            return false;
        }

        firstDungeon = FieldDungeonMap.Create(transform, "Field Dungeon 1", first);
        bossDungeon = FieldDungeonMap.Create(transform, "Field Dungeon 2", boss);
        return true;
    }

    public void StartGame()
    {
        if (selectedMode == GameMode.Field && !PrepareFieldDungeons()) return;
        botCount = Mathf.Clamp(botCount, 1, MaxBotCount);

        if (selectedMode == GameMode.PvPBot &&
            (swordsmanBotPrefab == null || (botCount >= 2 && fireCasterBotPrefab == null)))
        {
            Debug.LogWarning("PvP 봇 프리팹 연결을 확인해 주세요.");
            return;
        }

        IsFieldBossStage = false;
        if (fieldGate != null) fieldGate.gameObject.SetActive(false);
        currentState = FlowState.Playing;
        SpiritRewardManager.Instance?.BeginRewards();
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
        rewardMgr?.ClaimPendingSpirits();

        ApplyStateUI();

        if (resultSummaryText != null)
        {
            int totalOwned = rewardMgr != null
                ? rewardMgr.TotalOwned
                : 0;

            resultSummaryText.text =
                $"{resultTitle}\n획득 골드 +{rewardMgr?.MatchGold:N0}   /   보유 골드 {rewardMgr?.Gold:N0}\n총 보유 정령: {totalOwned}개";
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

        if (difficultyLabel != null)
        {
            difficultyLabel.text = botDifficulty switch
            {
                EnemyBotController.Difficulty.Easy => "쉬움 (+1~3)",
                EnemyBotController.Difficulty.Hard => "어려움 (+7)",
                _ => "보통 (+4~5)"
            };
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

        if (fieldBoss != null) fieldBoss.SetActive(false);
        if (firstStageEnemies != null)
            foreach (var enemy in firstStageEnemies)
                if (enemy != null) enemy.gameObject.SetActive(isField);
    }

    // ---------- PvP 봇 생성 및 제거 ----------

    private void SpawnBots()
    {
        ClearSpawnedBots();

        var player = FindFirstObjectByType<PlayerController>();
        var attackSpacing = new EnemyBotController.AttackSpacing();
        for (int i = 0; i < botCount; i++)
        {
            bool isSwordsman = i % 2 == 0;
            GameObject prefab = isSwordsman ? swordsmanBotPrefab : fireCasterBotPrefab;
            GameObject bot = Instantiate(prefab);
            bot.name = $"EnemyBot_{i + 1}";
            bot.SetActive(true);
            bot.GetComponent<EnemyBotController>().Initialize(player, botDifficulty, i, attackSpacing);
            spawnedBots.Add(bot);
        }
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
