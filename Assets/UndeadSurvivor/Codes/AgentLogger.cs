using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using System;

/// <summary>
/// Data logging system for ML-Agents experiments.
/// Records CSV files per game session for analysis.
/// </summary>
public class AgentLogger : MonoBehaviour
{
    [Header("# Result  α ")]
    public bool enableLogging = true;

    private List<string> logData = new List<string>();
    private string filePath;
    private int step = 0;

    private Player player;
    private Scanner scanner;
    private ScreenOverlay screenOverlay;
    private AudioManager audioManager;
    public GameAgent agent;
    private GameDirectorFSM fsmDirector;

    private bool isLoggingStarted = false;
    private bool isGameActive = false;        //    
    private bool hasLoggedThisGame = false;
    private bool wasResultActive = false;     //   result 

    void Start()
    {
        if (enableLogging)
        {
            StartCoroutine(InitializeLogger());
        }
    }

    IEnumerator InitializeLogger()
    {
        Debug.Log("[AgentLogger] Result  ΰ ʱȭ ");

        while (player == null || (GameManager.instance.isRLMode && agent == null))
        {
            player = FindObjectOfType<Player>();
            if (GameManager.instance.isRLMode)
                agent = FindObjectOfType<GameAgent>();
            yield return null;
        }

        while (player.scanner == null)
        {
            yield return null;
        }
        scanner = player.scanner;

        while (screenOverlay == null || audioManager == null)
        {
            screenOverlay = FindObjectOfType<ScreenOverlay>();
            audioManager = FindObjectOfType<AudioManager>();
            yield return null;
        }

        fsmDirector = FindObjectOfType<GameDirectorFSM>();
        if (fsmDirector != null)
        {
            Debug.Log("[AgentLogger] FSM Director ߰ - FSM ͵ ");
        }

        isLoggingStarted = true;
        Debug.Log("[AgentLogger] Result  ΰ ʱȭ Ϸ");
    }

    void Update()
    {
        if (!isLoggingStarted || !enableLogging || GameManager.instance == null)
            return;

        bool isResultCurrentlyActive = GameManager.instance.uiResult != null &&
                                      GameManager.instance.uiResult.gameObject.activeSelf;

        if (isResultCurrentlyActive && !wasResultActive && isGameActive && !hasLoggedThisGame)
        {
            SaveGameLog();
            hasLoggedThisGame = true;
            isGameActive = false;
            Debug.Log("[AgentLogger] Result UI Ȱȭ  - α  Ϸ");
        }

        if (!isResultCurrentlyActive && wasResultActive && hasLoggedThisGame)
        {
            PrepareForNewGame();
        }

        bool gameStarted = GameManager.instance.isLive &&
                          GameManager.instance.player != null &&
                          GameManager.instance.player.gameObject.activeSelf;

        if (gameStarted && !isGameActive && !hasLoggedThisGame)
        {
            StartNewGameLog();
        }

        wasResultActive = isResultCurrentlyActive;

        if (isGameActive && gameStarted)
        {
            CollectLogData();
        }
    }

    void StartNewGameLog()
    {
        isGameActive = true;
        hasLoggedThisGame = false;
        step = 0;

        InitNewLogFile();
        Debug.Log("[AgentLogger]   α ");
    }

    void PrepareForNewGame()
    {
        hasLoggedThisGame = false;
        Debug.Log("[AgentLogger]   غ Ϸ");
    }

    void CollectLogData()
    {
        float healthRatio = GameManager.instance.maxHealth > 0 ?
            GameManager.instance.health / GameManager.instance.maxHealth : 0f;
        int enemyCount = GameManager.instance.enemyCount;
        Vector2 moveVec = player.inputVec.normalized;
        int isHurt = player.isHurt ? 1 : 0;
        int isRegeneration = GameManager.instance.isRegenerating ? 1 : 0;

        float nearestEnemyDist = 15f;
        if (scanner.nearestTarget != null)
            nearestEnemyDist = Vector3.Distance(player.transform.position, scanner.nearestTarget.position);

        //  
        float overlayAlpha = screenOverlay.overlayImage != null ? screenOverlay.overlayImage.color.a : 0f;
        float bgmPitch = audioManager != null ? audioManager.GetBGMPitch() : 1f;
        float shakePower = agent != null ? agent.lastShakePowerPublic : 0f;
        float reward = agent != null ? agent.lastReward : 0f;

        float playerEfficiency = agent != null ? agent.playerEfficiencyScore : 0f;
        float survivalOptimization = agent != null ? agent.survivalOptimizationScore : 0f;
        float engagementMaintenance = agent != null ? agent.engagementMaintenanceScore : 0f;
        float currentPerformance = agent != null ? agent.currentPerformanceScore : 0f;

        int mode = GameManager.instance.isRLMode ? 1 : 0;
        float timeSinceLastDamage = Time.time - GameManager.instance.lastDamageTime;

        // FSM 
        string fsmData = "";
        if (fsmDirector != null)
        {
            int fsmState = (int)fsmDirector.GetCurrentState();
            float stateTimer = fsmDirector.GetStateTimer();
            float combatIntensity = fsmDirector.GetCombatIntensity();
            float playerStressLevel = fsmDirector.GetPlayerStressLevel();
            fsmData = $",{fsmState},{stateTimer:F3},{combatIntensity:F3},{playerStressLevel:F3}";
        }
        else
        {
            fsmData = ",0,0.000,0.000,0.000";
        }

        string line = $"{step},{mode},{healthRatio:F3},{enemyCount},{moveVec.x:F3},{moveVec.y:F3}," +
                     $"{isHurt},{isRegeneration},{nearestEnemyDist:F3},{overlayAlpha:F3},{bgmPitch:F3}," +
                     $"{shakePower:F3},{reward:F3},{timeSinceLastDamage:F3},{playerEfficiency:F3}," +
                     $"{survivalOptimization:F3},{engagementMaintenance:F3},{currentPerformance:F3}{fsmData}";

        logData.Add(line);
        step++;
    }

    void InitNewLogFile()
    {
        string folderPath = Application.dataPath + "/Logs";
        if (!Directory.Exists(folderPath))
            Directory.CreateDirectory(folderPath);

        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

        string modePrefix = "";
        if (GameManager.instance.isRLMode)
            modePrefix = "RL_";
        else if (fsmDirector != null)
            modePrefix = "FSM_";
        else
            modePrefix = "Normal_";

        filePath = Path.Combine(folderPath, $"{modePrefix}Result_{timestamp}.csv");
        logData.Clear();

        string header = "Step,Mode,HealthRatio,EnemyCount,MoveX,MoveY,IsHurt,IsRegenerating," +
                       "NearestEnemyDistance,OverlayAlpha,BGMPitch,ShakePower,Reward," +
                       "TimeSinceLastDamage,PlayerEfficiency,SurvivalOptimization," +
                       "EngagementMaintenance,CurrentPerformance,FSMState,StateTimer," +
                       "CombatIntensity,PlayerStressLevel";
        logData.Add(header);

        Debug.Log($"[AgentLogger]  α  غ: {filePath}");
    }

    void SaveGameLog()
    {
        if (string.IsNullOrEmpty(filePath) || logData.Count <= 1)
        {
            Debug.LogWarning("[AgentLogger]  α Ͱ ");
            return;
        }

        try
        {
            string gameResult = DetermineGameResult();
            int selectedCharacter = GameManager.instance.playerID;

            logData.Insert(1, $"# Result-Based Log");
            logData.Insert(2, $"# Game Result: {gameResult}");
            logData.Insert(3, $"# Selected Character: {selectedCharacter}");
            logData.Insert(4, $"# Total Steps: {step}");
            logData.Insert(5, $"# Final Health: {GameManager.instance.health:F1}/{GameManager.instance.maxHealth}");
            logData.Insert(6, $"# Game Time: {GameManager.instance.gameTime:F1}/{GameManager.instance.maxGameTime}");
            logData.Insert(7, $"# Kill Count: {GameManager.instance.kill}");
            logData.Insert(8, $"# Log Saved When: Result UI Activated");
            logData.Insert(9, "# ==========================================");

            File.WriteAllLines(filePath, logData.ToArray());

            Debug.Log($"[AgentLogger]  Result  α   ");
            Debug.Log($"[AgentLogger] : {filePath}");
            Debug.Log($"[AgentLogger] : {gameResult}, ĳ: {selectedCharacter}, : {step}");

            if (fsmDirector != null)
            {
                Debug.Log($"[AgentLogger] FSM  : {fsmDirector.GetCurrentState()}");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[AgentLogger] α  : {e.Message}");
        }
    }

    string DetermineGameResult()
    {
        if (GameManager.instance == null) return "Unknown";

        if (GameManager.instance.health <= 0)
        {
            return "Defeat - Player Death";
        }
        else if (GameManager.instance.gameTime >= GameManager.instance.maxGameTime)
        {
            return "Victory - Time Complete";
        }
        else if (GameManager.instance.health > 0)
        {
            return "Victory - Game Clear";
        }
        else
        {
            return "Game End - Unknown Reason";
        }
    }

    void OnApplicationQuit()
    {
        if (isGameActive && !hasLoggedThisGame)
        {
            SaveGameLog();
            Debug.Log("[AgentLogger]      α ");
        }
    }

    // ==========  API   ==========
    public bool IsLogging => isLoggingStarted;
    public bool IsGameActive => isGameActive;
    public int CurrentDataCount => logData.Count - 9;
    public bool HasLoggedThisGame => hasLoggedThisGame;
    public bool HasFSMData => fsmDirector != null;

    [ContextMenu("Show Result Logger Status")]
    public void ShowResultLoggerStatus()
    {
        Debug.Log("=== Result  AgentLogger  ===");
        Debug.Log($"α Ȱȭ: {enableLogging}");
        Debug.Log($"ΰ ʱȭ: {isLoggingStarted}");
        Debug.Log($"  : {isGameActive}");
        Debug.Log($"̹  : {hasLoggedThisGame}");
        Debug.Log($"  : {CurrentDataCount}");

        if (GameManager.instance != null)
        {
            Debug.Log($"GameManager.isLive: {GameManager.instance.isLive}");
            Debug.Log($"Player Ȱȭ: {GameManager.instance.player?.gameObject.activeSelf}");

            bool resultActive = GameManager.instance.uiResult != null &&
                               GameManager.instance.uiResult.gameObject.activeSelf;
            Debug.Log($" Result UI Ȱȭ: {resultActive} ");

            Debug.Log($" ð: {GameManager.instance.gameTime:F1}/{GameManager.instance.maxGameTime}");
            Debug.Log($"÷̾ ü: {GameManager.instance.health:F1}/{GameManager.instance.maxHealth}");
        }

        Debug.Log($"FSM  : {HasFSMData}");
    }

    [ContextMenu("Force Save Current Game")]
    public void ForceSaveCurrentGame()
    {
        if (isGameActive && !hasLoggedThisGame)
        {
            Debug.Log("[AgentLogger]  α  ");
            SaveGameLog();
            hasLoggedThisGame = true;
            isGameActive = false;
        }
        else if (hasLoggedThisGame)
        {
            Debug.Log("[AgentLogger] ̹ ̹  ");
        }
        else
        {
            Debug.Log("[AgentLogger]    ");
        }
    }

    [ContextMenu("Test Result Detection")]
    public void TestResultDetection()
    {
        Debug.Log("=== Result UI  ׽Ʈ ===");

        if (GameManager.instance?.uiResult != null)
        {
            bool isActive = GameManager.instance.uiResult.gameObject.activeSelf;
            Debug.Log($"Result UI : {(isActive ? "Ȱȭ" : "Ȱȭ")}");
            Debug.Log($"  : {wasResultActive}");
            Debug.Log($"ȭ : {(isActive != wasResultActive ? "ȭ" : "ȭ")}");

            if (isActive && !wasResultActive)
            {
                Debug.Log(" Result UI Ȱȭ  !");
            }
        }
        else
        {
            Debug.LogError("uiResult null - Result UI ã  ");
        }
    }

    [ContextMenu("Reset Logger State")]
    public void ResetLoggerState()
    {
        isGameActive = false;
        hasLoggedThisGame = false;
        wasResultActive = false;
        Debug.Log("[AgentLogger] ΰ   Ϸ");
    }
}