using System.Collections;
using System.Collections.Generic;
using Unity.MLAgents;
using Unity.MLAgents.Policies;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Core game manager handling player state, enemies, and game flow.
/// Integrates with both FSM and ML-Agents systems.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager instance;
    [Header("# Game Control")]
    public bool isLive;
    public float gameTime;
    public float maxGameTime = 2 * 10f;
    [Header("# Player Info")]
    public int playerID;
    public float health;
    public float maxHealth = 100;
    public int level;
    public int kill;
    public int exp;
    public int[] nextExp = { 3, 5, 10, 100, 150, 210, 280, 360, 450, 600 };
    public bool isRLMode = false;
    [Header("# Game Object")]
    public PoolManager pool;
    public Player player;
    public LevelUp uiLevelUp;
    public Result uiResult;
    public GameObject uiSubMenu;
    public GameObject enemyCleaner;
    public int enemyCount;

    [Header("# Health Regeneration")]
    public float healthRegenAmount = 2f;
    public float healthRegenDelay = 3f;
    public bool enableHealthRegen = true;
    [HideInInspector] public float lastDamageTime = 0f;
    [HideInInspector] public bool isRegenerating = false;

    [Header("# Learning System")]
    public LearningMode currentLearningMode = LearningMode.ObserveTeacher;
    public bool useFSMDirector = false;
    public GameDirectorFSM fsmDirector;              // FSM 

    public enum LearningMode
    {
        ObserveTeacher,    // FSM , Agent 
        LearnFromTeacher,
        IndependentAgent   // Agent 
    }

    void Awake()
    {
        instance = this;

        fsmDirector = FindObjectOfType<GameDirectorFSM>();

        if (!isRLMode)
        {
            var agent = FindObjectOfType<GameAgent>();
            if (agent != null)
            {
                agent.gameObject.SetActive(true);
                agent.SetLearningMode(currentLearningMode);
                Debug.Log("[GameManager] Agent Ʈ غ Ϸ -    ");
            }

            if (fsmDirector != null)
            {
                fsmDirector.gameObject.SetActive(useFSMDirector);
            }

            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;

            string modeText = GetCurrentModeDescription();
            Debug.Log($"[GameManager] {modeText}  ");
        }
    }

    string GetCurrentModeDescription()
    {
        if (isRLMode)
            return "RL Agent";

        switch (currentLearningMode)
        {
            case LearningMode.ObserveTeacher:
                return "Teacher  ";
            case LearningMode.LearnFromTeacher:
                return "Teacher-Student ";
            case LearningMode.IndependentAgent:
                return " Agent";
            default:
                return "Ϲ";
        }
    }

    [ContextMenu("Switch to Observe Teacher")]
    public void SwitchToObserveTeacher()
    {
        Debug.Log("[GameManager]  ȯ : Observe Teacher");
        CleanupCurrentModeState();

        currentLearningMode = LearningMode.ObserveTeacher;
        useFSMDirector = true;

        UpdateLearningMode();
        InitializeModeState();

        Debug.Log("[GameManager]  ȯ Ϸ: Teacher  ");
    }

    [ContextMenu("Switch to Learn From Teacher")]
    public void SwitchToLearnFromTeacher()
    {
        Debug.Log("[GameManager]  ȯ : Learn From Teacher");
        CleanupCurrentModeState();

        currentLearningMode = LearningMode.LearnFromTeacher;
        useFSMDirector = true;

        UpdateLearningMode();
        InitializeModeState();

        Debug.Log("[GameManager]  ȯ Ϸ: Teacher-Student ");
    }

    [ContextMenu("Switch to Independent Agent")]
    public void SwitchToIndependentAgent()
    {
        Debug.Log("[GameManager]  ȯ : Independent Agent");
        CleanupCurrentModeState();

        currentLearningMode = LearningMode.IndependentAgent;
        useFSMDirector = false;

        UpdateLearningMode();
        InitializeModeState();

        Debug.Log("[GameManager]  ȯ Ϸ:  Agent");
    }

    void CleanupCurrentModeState()
    {
        Debug.Log($"[GameManager]    : {GetCurrentModeDescription()}");

        // 1. ScreenOverlay  
        var screenOverlay = FindObjectOfType<ScreenOverlay>();
        if (screenOverlay != null)
        {
            screenOverlay.ClearFSMOverride();
            screenOverlay.SetOverlayAlpha(0f);
            Debug.Log("[GameManager] ScreenOverlay  ʱȭ");
        }

        // 2. AudioManager  
        if (AudioManager.instance != null)
        {
            AudioManager.instance.SetBGMPitch(1f);
            Debug.Log("[GameManager] BGM ġ 1.0 ʱȭ");
        }

        // 3. EffectManager  
        if (EffectManager.instance != null)
        {
            EffectManager.instance.camShakePower = 0f;
            Debug.Log("[GameManager] ī޶ ũ 0 ʱȭ");
        }

        if (player != null)
        {
            var playerScript = player.GetComponent<Player>();
            if (playerScript != null)
            {
                System.Reflection.FieldInfo field = typeof(Player).GetField("lowHealthEffectTriggered",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null)
                {
                    field.SetValue(playerScript, false);
                    Debug.Log("[GameManager] Player ü ȿ  ʱȭ");
                }
            }
        }

        Debug.Log("[GameManager]     Ϸ");
    }

    void InitializeModeState()
    {
        Debug.Log($"[GameManager]    ʱȭ: {GetCurrentModeDescription()}");

        var screenOverlay = FindObjectOfType<ScreenOverlay>();
        if (screenOverlay != null)
        {
            screenOverlay.SetOverlayAlpha(0f);
        }

        if (AudioManager.instance != null)
        {
            AudioManager.instance.SetBGMPitch(1f);
        }

        if (EffectManager.instance != null)
        {
            EffectManager.instance.camShakePower = 0f;
        }

        switch (currentLearningMode)
        {
            case LearningMode.ObserveTeacher:
                Debug.Log("[GameManager] Teacher   ʱȭ - FSM  ");
                break;
            case LearningMode.LearnFromTeacher:
                Debug.Log("[GameManager] Teacher-Student  ʱȭ - FSM + Agent ");
                break;
            case LearningMode.IndependentAgent:
                Debug.Log("[GameManager]  Agent  ʱȭ - Agent  ");
                break;
        }

        Debug.Log("[GameManager]    ʱȭ Ϸ");
    }

    void UpdateLearningMode()
    {
        var agent = FindObjectOfType<GameAgent>();
        if (agent != null)
        {
            agent.SetLearningMode(currentLearningMode);

            if (agent.enabled && agent.gameObject.activeInHierarchy)
            {
                Debug.Log("[GameManager]  ȯ  Agent Ǽҵ ");
                agent.EndEpisode();
            }
        }

        if (fsmDirector != null)
        {
            fsmDirector.gameObject.SetActive(useFSMDirector);

            if (useFSMDirector)
            {
                Debug.Log("[GameManager] FSM Director Ȱȭ   ʱȭ");
            }
        }

        Debug.Log($"[GameManager] н  : {GetCurrentModeDescription()}");
    }

    [ContextMenu("Validate Mode Configuration")]
    public void ValidateModeConfiguration()
    {
        Debug.Log("===    ===");

        Debug.Log($" : {GetCurrentModeDescription()}");
        Debug.Log($"FSM Director Ȱȭ: {useFSMDirector}");

        var agent = FindObjectOfType<GameAgent>();
        var fsm = FindObjectOfType<GameDirectorFSM>();
        var screenOverlay = FindObjectOfType<ScreenOverlay>();

        Debug.Log($"GameAgent : {agent != null}");
        Debug.Log($"GameDirectorFSM : {fsm != null}");
        Debug.Log($"ScreenOverlay : {screenOverlay != null}");

        switch (currentLearningMode)
        {
            case LearningMode.ObserveTeacher:
                if (!useFSMDirector || fsm == null)
                {
                    Debug.LogError("ObserveTeacher ε FSM Director ų Ȱȭ!");
                }
                else
                {
                    Debug.Log("ObserveTeacher   ");
                }
                break;

            case LearningMode.LearnFromTeacher:
                if (!useFSMDirector || fsm == null)
                {
                    Debug.LogError("LearnFromTeacher ε FSM Director ų Ȱȭ!");
                }
                else if (agent == null)
                {
                    Debug.LogError("LearnFromTeacher ε GameAgent !");
                }
                else
                {
                    Debug.Log("LearnFromTeacher   ");
                }
                break;

            case LearningMode.IndependentAgent:
                if (agent == null)
                {
                    Debug.LogError("IndependentAgent ε GameAgent !");
                }
                else
                {
                    Debug.Log("IndependentAgent   ");
                    if (useFSMDirector)
                    {
                        Debug.LogWarning("IndependentAgent ε FSM Director Ȱȭ (ǵ ΰ?)");
                    }
                }
                break;
        }

        if (agent != null)
        {
            Debug.Log($"Agent  : {agent.learningMode}");
            Debug.Log($"Agent н Ȱȭ: {agent.isLearningActive}");
            Debug.Log($"Agent ׼ : {agent.shouldApplyActions}");
            Debug.Log($"Agent Ȱȭ : {agent.IsAgentActive()}");

            if (agent.learningMode != currentLearningMode)
            {
                Debug.LogWarning("GameManager Agent  尡 ġ !");
            }
        }

        Debug.Log("===    Ϸ ===");
    }

    // ==========  /   ==========
    public void GameStart(int id)
    {
        playerID = id;
        health = maxHealth;

        player.gameObject.SetActive(true);
        uiLevelUp.Select(playerID % 2);
        Resume();

        AudioManager.instance.PlayBgm(true);
        AudioManager.instance.PlayerSfx(AudioManager.Sfx.Select);

        var agent = FindObjectOfType<GameAgent>();
        if (agent != null)
        {
            agent.ActivateAgent();
            Debug.Log("[GameManager] Agent Ȱȭ - н ");
        }
        else
        {
            Debug.LogWarning("[GameManager] GameAgent ã  ");
        }
    }

    public void GameOver()
    {
        StartCoroutine(GameOverRoutine());
    }

    IEnumerator GameOverRoutine()
    {
        isLive = false;
        yield return new WaitForSeconds(0.3f);
        uiResult.gameObject.SetActive(true);
        uiResult.Lose();
        Stop();

        AudioManager.instance.PlayBgm(false);
        AudioManager.instance.PlayerSfx(AudioManager.Sfx.Lose);

        var agent = FindObjectOfType<GameAgent>();
        if (agent != null && agent.IsAgentActive())
        {
            Debug.Log("[GameManager]   - Agent ڵ Ǽҵ  ó");
        }
    }

    public void GameVictory()
    {
        StartCoroutine(GameVictoryRoutine());
    }

    IEnumerator GameVictoryRoutine()
    {
        isLive = false;

        enemyCleaner.SetActive(true);

        yield return new WaitForSeconds(0.5f);
        uiResult.gameObject.SetActive(true);
        uiResult.Win();
        Stop();

        AudioManager.instance.PlayBgm(false);
        AudioManager.instance.PlayerSfx(AudioManager.Sfx.Win);

        var agent = FindObjectOfType<GameAgent>();
        if (agent != null && agent.IsAgentActive())
        {
            Debug.Log("[GameManager]  ¸ - Agent ڵ Ǽҵ  ó");
        }
    }

    public void GameRetry()
    {
        //    Agent 
        var agent = FindObjectOfType<GameAgent>();
        if (agent != null)
        {
            agent.ResetForNewGame();
            Debug.Log("[GameManager] Agent  ");
        }

        SceneManager.LoadScene(0);
    }

    void Update()
    {
        enemyCount = GameObject.FindGameObjectsWithTag("Enemy").Length;

        if (!isLive)
        {
            return;
        }

        if (Input.GetButtonDown("Cancel"))
        {
            if (uiSubMenu.activeSelf)
            {
                uiSubMenu.SetActive(false);
                GameManager.instance.Resume();
                AudioManager.instance.PlayerSfx(AudioManager.Sfx.Select);
                AudioManager.instance.EfectBgm(false);
            }
            else
            {
                uiSubMenu.SetActive(true);
                GameManager.instance.Stop();
                isLive = true;
                AudioManager.instance.PlayerSfx(AudioManager.Sfx.Select);
                AudioManager.instance.EfectBgm(true);
            }
        }

        gameTime += Time.deltaTime;

        if (gameTime > maxGameTime)
        {
            gameTime = maxGameTime;
            GameVictory();
        }

        if (enableHealthRegen && isLive && health > 0 && health < maxHealth)
        {
            HandleHealthRegeneration();
        }
    }

    public void GetExp()
    {
        if (!isLive)
            return;

        exp++;

        if (exp == nextExp[Mathf.Min(level, nextExp.Length - 1)])
        {
            level++;
            exp = 0;
            uiLevelUp.Show();
        }
    }

    public void Stop()
    {
        isLive = false;
        Time.timeScale = 0;
    }

    public void Resume()
    {
        isLive = true;
        Time.timeScale = 1;
    }

    void HandleHealthRegeneration()
    {
        if (Time.time - lastDamageTime >= healthRegenDelay)
        {
            if (!isRegenerating)
            {
                isRegenerating = true;
                Debug.Log("[GameManager] ü ڵȸ ");
            }

            float regenThisFrame = healthRegenAmount * Time.deltaTime;
            health = Mathf.Min(health + regenThisFrame, maxHealth);

            if (health >= maxHealth)
            {
                health = maxHealth;
                isRegenerating = false;
                Debug.Log("[GameManager] ü ڵȸ Ϸ");
            }
        }
        else
        {
            if (isRegenerating)
            {
                isRegenerating = false;
                Debug.Log("[GameManager] ü ڵȸ ߴ");
            }
        }
    }

    public void OnPlayerDamaged()
    {
        lastDamageTime = Time.time;
        if (isRegenerating)
        {
            isRegenerating = false;
        }
    }

    [ContextMenu("Show Agent Activation Status")]
    public void ShowAgentActivationStatus()
    {
        Debug.Log("=== Agent Ȱȭ  ===");

        var agent = FindObjectOfType<GameAgent>();
        if (agent != null)
        {
            Debug.Log($"Agent ߰: {agent.name}");
            Debug.Log($"Agent Ȱȭ: {agent.IsAgentActive()}");
            Debug.Log($" : {agent.StepCount}");
            Debug.Log($"Ϸ Ǽҵ: {agent.CompletedEpisodes}");
            Debug.Log($"н : {agent.learningMode}");
        }
        else
        {
            Debug.LogError("GameAgent ã  !");
        }

        Debug.Log($"GameManager.isLive: {isLive}");
        Debug.Log($"Player Ȱȭ: {player?.gameObject.activeSelf}");
        Debug.Log($" н : {GetCurrentModeDescription()}");
    }

    [ContextMenu("Force Activate Agent")]
    public void ForceActivateAgent()
    {
        var agent = FindObjectOfType<GameAgent>();
        if (agent != null)
        {
            agent.ActivateAgent();
            Debug.Log("[GameManager] Agent  Ȱȭ");
        }
        else
        {
            Debug.LogError("[GameManager] GameAgent ã   Ȱȭ ");
        }
    }

    [ContextMenu("Force Deactivate Agent")]
    public void ForceDeactivateAgent()
    {
        var agent = FindObjectOfType<GameAgent>();
        if (agent != null)
        {
            agent.DeactivateAgent();
            Debug.Log("[GameManager] Agent  Ȱȭ");
        }
        else
        {
            Debug.LogError("[GameManager] GameAgent ã   Ȱȭ ");
        }
    }

    [ContextMenu("Show Current TimeScale Info")]
    public void ShowTimeScaleInfo()
    {
        Debug.Log("=== TimeScale  ===");
        Debug.Log($" Time.timeScale: {Time.timeScale}");
        Debug.Log($"Time.fixedDeltaTime: {Time.fixedDeltaTime}");
        Debug.Log($" FPS: {1f / Time.unscaledDeltaTime:F1}");
        Debug.Log($"isRLMode: {isRLMode}");
        Debug.Log($" : {GetCurrentModeDescription()}");

        if (isRLMode)
        {
            Debug.Log(" RL 忡 ML-Agents/Config TimeScale ");
        }
        else
        {
            Debug.Log(" Ϲ 忡  ȿ TimeScale Ӱ  ");
        }
    }
}