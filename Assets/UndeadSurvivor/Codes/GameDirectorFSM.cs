using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public enum GameState
{
    Normal,
    Danger,
    Critical
}

[System.Serializable]
public class DirectionPreset
{
    public GameState gameState;

    [Header("Visual Effects")]
    [Range(0f, 1f)] public float overlayAlpha = 0f;
    public Color overlayColor = Color.red;

    [Header("Audio Effects")]
    [Range(0.5f, 2f)] public float bgmPitch = 1f;

    [Header("Camera Effects")]
    [Range(0f, 1f)] public float shakePower = 0f;
}

[System.Serializable]
public struct StateHistoryEntry
{
    public GameState state;
    public float timestamp;
    public float healthRatio;
    public float enemyCount;
    public float combatIntensity;
}

/// <summary>
/// FSM-based game director controlling visual and audio effects.
/// 3-state system: Normal, Danger, Critical based on player health.
/// Optimized with 30Hz update rate for performance.
/// </summary>
public class GameDirectorFSM : MonoBehaviour
{
    [Header("# Current State Info")]
    public GameState currentState = GameState.Normal;
    public GameState previousState = GameState.Normal;
    public float stateTimer = 0f;

    [Header("# State Transition Settings - Vampire-like Optimized")]
    public float stateTransitionCooldown = 0.2f;
    public bool useHysteresis = true;
    public float hysteresisOffset = 0.08f;

    [Header("# Direction Presets")]
    public DirectionPreset[] statePresets = new DirectionPreset[3]; // 3 

    [Header("# Debug Info")]
    public float combatIntensity = 0f;
    public float playerStressLevel = 0f;
    public float averageHealthRatio = 1f;
    public float averageEnemyCount = 0f;

    [Header("# Vampire-like Health Thresholds")]
    public float dangerHealthThreshold = 0.5f;
    public float criticalHealthThreshold = 0.3f;

    [Header("# Recovery Visual Effect")]
    public bool enableRecoveryEffect = true;
    public float recoveryEffectAlpha = 0.27f;
    public Color recoveryEffectColor = new Color(0f, 1f, 0.3f, 0.27f);
    public float recoveryEffectDuration = 1.0f;

    [Header("# BGM System")]
    public AudioClip[] bgmTracks = new AudioClip[3];
    public bool useBGMTracks = false;

    [Header("# Performance Settings")]
    public float updateInterval = 0.06f;
    public bool enableDebugLogs = false;

    [Header("# Performance Optimization")]
    public float metricsUpdateInterval = 0.033f;
    public bool enableMetricsOptimization = true;
    public float emergencyUpdateThreshold = 0.15f;

    //  
    private float lastTransitionTime = 0f;
    private float nextUpdateTime = 0f;
    private Queue<StateHistoryEntry> stateHistory = new Queue<StateHistoryEntry>();
    private const int maxHistorySize = 10;

    private float lastMetricsUpdate = 0f;

    private bool wasRegenerating = false;
    private float recoveryEffectStartTime = 0f;

    private ScreenOverlay screenOverlay;
    private AudioManager audioManager;
    private EffectManager effectManager;

    void Awake()
    {
        screenOverlay = FindObjectOfType<ScreenOverlay>(true);
        audioManager = FindObjectOfType<AudioManager>();
        effectManager = FindObjectOfType<EffectManager>();

        if (enableDebugLogs)
        {
            Debug.Log("========== FSM Ʈ   Ȯ ==========");
            Debug.Log($"[FSM] ScreenOverlay: {screenOverlay != null}");
            Debug.Log($"[FSM] AudioManager: {audioManager != null}");
            Debug.Log($"[FSM] EffectManager: {effectManager != null}");
            Debug.Log("================================================");
        }

        InitializeSimplifiedPresets();

        if (screenOverlay?.overlayImage != null)
        {
            screenOverlay.overlayImage.gameObject.SetActive(true);
            screenOverlay.SetOverlayAlpha(0f);
        }
    }

    void Start()
    {
        if (enableDebugLogs)
            Debug.Log("[FSM] GameDirectorFSM  - ʱ : " + currentState);
    }

    void Update()
    {
        if (!GameManager.instance.isLive || Time.time < nextUpdateTime) return;
        nextUpdateTime = Time.time + updateInterval;

        stateTimer += Time.deltaTime;

        bool shouldUpdateMetrics = false;

        if (enableMetricsOptimization)
        {
            bool isTimeForUpdate = (Time.time - lastMetricsUpdate >= metricsUpdateInterval);

            bool isEmergencyUpdate = CheckEmergencyUpdate();

            shouldUpdateMetrics = isTimeForUpdate || isEmergencyUpdate;

            if (shouldUpdateMetrics)
            {
                UpdateSimplifiedMetrics();
                lastMetricsUpdate = Time.time;

                if (isEmergencyUpdate && enableDebugLogs)
                {
                    Debug.Log("[FSM]  Ȳ  -  Ʈ Ʈ");
                }
            }
        }
        else
        {
            //   ( )
            UpdateSimplifiedMetrics();
        }

        EvaluateStateTransition();
        ApplyStateDirection();
        ManageStateHistory();
    }

    bool CheckEmergencyUpdate()
    {
        float currentHealthRatio = GameManager.instance.health / GameManager.instance.maxHealth;

        float healthDifference = Mathf.Abs(currentHealthRatio - averageHealthRatio);

        bool rapidHealthChange = healthDifference > 0.15f;
        bool enteringDangerZone = currentHealthRatio <= dangerHealthThreshold && averageHealthRatio > dangerHealthThreshold;
        bool enteringCriticalZone = currentHealthRatio <= criticalHealthThreshold && averageHealthRatio > criticalHealthThreshold;

        return rapidHealthChange || enteringDangerZone || enteringCriticalZone;
    }

    void InitializeSimplifiedPresets()
    {
        if (statePresets == null || statePresets.Length != 3)
        {
            statePresets = new DirectionPreset[3];
        }

        for (int i = 0; i < statePresets.Length; i++)
        {
            statePresets[i] = new DirectionPreset();
            statePresets[i].gameState = (GameState)i;

            switch ((GameState)i)
            {
                case GameState.Normal:
                    statePresets[i].overlayAlpha = 0f;          //   ()
                    statePresets[i].overlayColor = new Color(0f, 0f, 0f, 0f);
                    statePresets[i].bgmPitch = 1f;
                    statePresets[i].shakePower = 0f;
                    break;

                case GameState.Danger:
                    statePresets[i].overlayAlpha = 0.25f;
                    statePresets[i].overlayColor = new Color(1f, 0.7f, 0f, 0.25f);
                    statePresets[i].bgmPitch = 1.1f;
                    statePresets[i].shakePower = 0.4f;
                    break;

                case GameState.Critical:
                    statePresets[i].overlayAlpha = 0.5f;
                    statePresets[i].overlayColor = new Color(1f, 0f, 0f, 0.5f); //  ( )
                    statePresets[i].bgmPitch = 1.3f;
                    statePresets[i].shakePower = 0.7f;
                    break;
            }
        }

        if (enableDebugLogs)
            Debug.Log("[FSM] 켭ũ ȭ 3ܰ  ʱȭ Ϸ");
    }

    void UpdateSimplifiedMetrics()
    {
        float deltaTime = Time.deltaTime;

        float currentHealthRatio = GameManager.instance.health / GameManager.instance.maxHealth;
        averageHealthRatio = Mathf.Lerp(averageHealthRatio, currentHealthRatio, deltaTime * 0.5f);

        averageEnemyCount = Mathf.Lerp(averageEnemyCount, GameManager.instance.enemyCount, deltaTime * 0.3f);

        //    
        RecalculateSimplifiedCombatIntensity();
    }

    void RecalculateSimplifiedCombatIntensity()
    {
        float healthThreat = Mathf.Clamp01((1f - averageHealthRatio) * 1.5f);

        //  
        float proximityThreat = CalculateProximityThreat();

        float regenerationBonus = GameManager.instance.isRegenerating ? -0.3f : 0f;

        combatIntensity = (healthThreat * 0.7f) + (proximityThreat * 0.3f) + regenerationBonus;
        combatIntensity = Mathf.Clamp01(combatIntensity);
    }

    float CalculateProximityThreat()
    {
        Player player = GameManager.instance.player;
        if (player?.scanner?.nearestTarget == null) return 0f;

        float nearestDistance = Vector3.Distance(player.transform.position, player.scanner.nearestTarget.position);
        return Mathf.Clamp01(1f - (nearestDistance / 8f));
    }

    void EvaluateStateTransition()
    {
        if (Time.time - lastTransitionTime < stateTransitionCooldown)
            return;

        GameState newState = DetermineSimplifiedState();

        if (useHysteresis && !IsValidTransitionWithHysteresis(currentState, newState))
            return;

        if (newState != currentState)
        {
            TransitionToState(newState);
        }
    }

    GameState DetermineSimplifiedState()
    {
        float realHealthRatio = GameManager.instance.health / GameManager.instance.maxHealth;
        float smoothHealthRatio = averageHealthRatio;

        float healthRatio;

        if (realHealthRatio <= 0.6f)
        {
            healthRatio = realHealthRatio;
        }
        else
        {
            healthRatio = smoothHealthRatio;
        }


        if (healthRatio <= criticalHealthThreshold)
            return GameState.Critical;

        if (healthRatio <= dangerHealthThreshold)
            return GameState.Danger;

        return GameState.Normal;
    }

    bool IsValidTransitionWithHysteresis(GameState from, GameState to)
    {
        if (from == to) return true;

        float currentHealthRatio = GameManager.instance.health / GameManager.instance.maxHealth;

        if (from == GameState.Critical && to == GameState.Danger)
        {
            return currentHealthRatio > (criticalHealthThreshold + hysteresisOffset);
        }

        if (from == GameState.Danger && to == GameState.Normal)
        {
            return currentHealthRatio > (dangerHealthThreshold + hysteresisOffset);
        }

        return true;
    }

    void TransitionToState(GameState newState)
    {
        previousState = currentState;
        currentState = newState;
        stateTimer = 0f;
        lastTransitionTime = Time.time;

        if (enableDebugLogs)
            Debug.Log($"[FSM]  ȯ: {previousState}  {currentState} (ü: {averageHealthRatio:F2})");

        ApplyTransitionEffects(previousState, currentState);
    }

    void ApplyTransitionEffects(GameState from, GameState to)
    {
        if (to == GameState.Danger && from == GameState.Normal)
        {
            effectManager?.TriggerCameraShake(0.3f);
        }

        if (to == GameState.Critical)
        {
            effectManager?.TriggerShakeWithSlowMotion(0.6f, 0.3f, 0.5f);
        }
    }

    void ApplyStateDirection()
    {
        DirectionPreset preset = GetCurrentStatePreset();
        if (preset == null) return;

        bool isCurrentlyRegenerating = GameManager.instance.isRegenerating && currentState == GameState.Normal;

        if (isCurrentlyRegenerating && !wasRegenerating)
        {
            recoveryEffectStartTime = Time.time;
            if (enableDebugLogs)
                Debug.Log("[FSM] ȸ  - λ ȿ ");
        }

        wasRegenerating = isCurrentlyRegenerating;

        bool showRecoveryEffect = enableRecoveryEffect &&
                                 isCurrentlyRegenerating &&
                                 (Time.time - recoveryEffectStartTime) <= recoveryEffectDuration;

        if (enableDebugLogs)
        {
            Debug.Log($"[FSM]  : {currentState} - Overlay:{preset.overlayAlpha}, BGM:{preset.bgmPitch}, ȸȿǥ:{showRecoveryEffect}");
        }

        if (screenOverlay != null)
        {
            if (showRecoveryEffect)
            {
                Color recoveryColor = new Color(0f, 1f, 0.3f, recoveryEffectAlpha);
                screenOverlay.SetFSMOverride(recoveryEffectAlpha, recoveryColor);
                if (enableDebugLogs)
                    Debug.Log($"[FSM] ȸ ȿ  - λ Alpha={recoveryEffectAlpha} (ð: {recoveryEffectDuration - (Time.time - recoveryEffectStartTime):F1})");
            }
            else
            {
                screenOverlay.ClearFSMOverride();
                screenOverlay.SetOverlay(preset.overlayAlpha, preset.overlayColor);
            }
        }

        if (audioManager != null)
        {
            audioManager.SetBGMPitch(preset.bgmPitch);
        }

        if (effectManager != null)
        {
            if (currentState == GameState.Normal)
            {
                effectManager.camShakePower = 0f;
            }
            else
            {
                effectManager.camShakePower = preset.shakePower;
            }
        }
    }

    void ApplyBGMTrack(int stateIndex)
    {
        if (bgmTracks[stateIndex] != null)
        {
            Debug.Log($"[FSM] BGM Ʈ ü: {currentState} ¿ Ʈ");
        }
    }

    void ManageStateHistory()
    {
        if (Time.time % 1f < Time.deltaTime)
        {
            stateHistory.Enqueue(new StateHistoryEntry
            {
                state = currentState,
                timestamp = Time.time,
                healthRatio = averageHealthRatio,
                enemyCount = averageEnemyCount,
                combatIntensity = combatIntensity
            });

            if (stateHistory.Count > maxHistorySize)
                stateHistory.Dequeue();
        }
    }

    public GameState GetCurrentState() => currentState;
    public float GetStateTimer() => stateTimer;
    public float GetCombatIntensity() => combatIntensity;
    public float GetPlayerStressLevel() => playerStressLevel;

    public DirectionPreset GetCurrentStatePreset()
    {
        int stateIndex = (int)currentState;
        if (stateIndex >= 0 && stateIndex < statePresets.Length)
            return statePresets[stateIndex];
        return statePresets[0]; // fallback to Normal
    }

    public StateHistoryEntry[] GetRecentHistory() => stateHistory.ToArray();

    [ContextMenu("Show Vampire-like State Status")]
    public void ShowVampireLikeStateStatus()
    {
        float realHealthRatio = GameManager.instance.health / GameManager.instance.maxHealth;
        float smoothHealthRatio = averageHealthRatio;

        Debug.Log("=== 켭ũ ȭ FSM  ===");
        Debug.Log($" : {currentState}");
        Debug.Log($" ü : {realHealthRatio:F2} ({realHealthRatio * 100:F0}%)");
        Debug.Log($" ü : {smoothHealthRatio:F2} ({smoothHealthRatio * 100:F0}%)");
        Debug.Log($" ġ (Danger): {dangerHealthThreshold:F2} (50%)");
        Debug.Log($"ũƼ ġ: {criticalHealthThreshold:F2} (30%)");
        Debug.Log($"ȸ : {GameManager.instance.isRegenerating}");
        Debug.Log($" : {combatIntensity:F2}");
        Debug.Log($"Ʈ ̺긮 : {(realHealthRatio <= 0.6f ? "ù " : " ")}");

        float usedHealthRatio = realHealthRatio <= 0.6f ? realHealthRatio : smoothHealthRatio;
        Debug.Log($" Ǵ ü : {usedHealthRatio:F2} ({usedHealthRatio * 100:F0}%)");

        Debug.Log("===  ȭ  ===");
        Debug.Log($"Ʈ ȭ Ȱȭ: {enableMetricsOptimization}");
        Debug.Log($"Ʈ Ʈ : {metricsUpdateInterval}");
        Debug.Log($" Ʈ Ʈ: {Time.time - lastMetricsUpdate:F2} ");
        if (enableMetricsOptimization)
        {
            float reductionRate = (1f - metricsUpdateInterval / (1f / 60f)) * 100f;
            Debug.Log($" CPU 뷮 : {reductionRate:F1}%");
        }
    }

    [ContextMenu("Test Vampire-like State Direction")]
    public void TestVampireLikeStateDirection()
    {
        Debug.Log("=== 켭ũ ȭ FSM  ׽Ʈ ===");
        Debug.Log($" : {currentState}");
        ApplyStateDirection();
    }

    [ContextMenu("Force Recovery Effect Test")]
    public void ForceRecoveryEffectTest()
    {
        Debug.Log("=== ȸ ȿ  ׽Ʈ ===");
        if (screenOverlay != null)
        {
            recoveryEffectStartTime = Time.time;
            wasRegenerating = false;

            Color recoveryColor = new Color(0f, 1f, 0.3f, recoveryEffectAlpha);
            screenOverlay.SetFSMOverride(recoveryEffectAlpha, recoveryColor);
            Debug.Log($"ȸ ȿ ׽Ʈ: Alpha={recoveryEffectAlpha}, Color={recoveryColor}, ӽð={recoveryEffectDuration}");

            Invoke(nameof(ClearTestRecoveryEffect), recoveryEffectDuration);
        }
    }

    void ClearTestRecoveryEffect()
    {
        if (screenOverlay != null)
        {
            screenOverlay.ClearFSMOverride();
            Debug.Log("ȸ ȿ ׽Ʈ ");
        }
    }

    [ContextMenu("Toggle Metrics Optimization")]
    public void ToggleMetricsOptimization()
    {
        enableMetricsOptimization = !enableMetricsOptimization;
        Debug.Log($"[FSM] Ʈ ȭ: {(enableMetricsOptimization ? "Ȱȭ" : "Ȱȭ")}");

        if (enableMetricsOptimization)
        {
            float reductionRate = (1f - metricsUpdateInterval / (1f / 60f)) * 100f;
            Debug.Log($"[FSM]   : {reductionRate:F1}% CPU 뷮 ");
        }
        else
        {
            Debug.Log("[FSM]    (  )");
        }
    }

    [ContextMenu("Test Performance Impact")]
    public void TestPerformanceImpact()
    {
        Debug.Log("===  ȭ ⵵ ׽Ʈ ===");

        float fps = 1f / Time.unscaledDeltaTime;
        float originalCallsPerSecond = fps;
        float optimizedCallsPerSecond = 1f / metricsUpdateInterval;
        float reduction = ((originalCallsPerSecond - optimizedCallsPerSecond) / originalCallsPerSecond) * 100f;

        Debug.Log($" FPS: {fps:F1}");
        Debug.Log($" : ʴ {originalCallsPerSecond:F1}ȸ Ʈ ");
        Debug.Log($"ȭ : ʴ {optimizedCallsPerSecond:F1}ȸ Ʈ ");
        Debug.Log($" Ƚ : {reduction:F1}%");
        Debug.Log($"Ʈ Ʈ : {metricsUpdateInterval}");
    }
}