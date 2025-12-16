﻿using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;
using System.Collections;

/// <summary>
/// ML-Agents implementation for learning game direction.
/// 3 learning modes: Observe Teacher, Learn from Teacher, Independent Agent.
/// Uses PPO with 17 observations and 3 continuous actions.
/// </summary>
public class GameAgent : Agent
{
    private Player player;
    private Scanner scanner;
    private ScreenOverlay screenOverlay;
    private AudioManager audioManager;

    [Header("# Agent Activation")]
    private bool isAgentActive = false; // Agent 활성화 상태 (게임 모드용)

    [Header("# Objective Performance Metrics")]
    public float baselineScore = 0f;
    public float currentPerformanceScore = 0f;

    [HideInInspector] public float playerEfficiencyScore = 0f;
    [HideInInspector] public float survivalOptimizationScore = 0f;
    [HideInInspector] public float engagementMaintenanceScore = 0f;

    [Header("# Learning Control")]
    public GameManager.LearningMode learningMode = GameManager.LearningMode.ObserveTeacher;
    public bool isLearningActive = true;
    public bool shouldApplyActions = true;

    [Header("# Balanced Reward Settings")]
    [Range(0.1f, 2.0f)] public float performanceRewardScale = 0.5f;
    [Range(0.1f, 2.0f)] public float directionRewardScale = 0.3f;
    [Range(0.1f, 2.0f)] public float stabilityRewardScale = 0.2f;
    [Range(0.1f, 1.0f)] public float teacherImitationScale = 0.4f;

    [Header("# Teacher Connection (Manual Override)")]
    [SerializeField] private GameDirectorFSM manualTeacherFSM;  // Inspector에서 수동 연결용
    [SerializeField] private bool useManualTeacherConnection = false;  // 수동 연결 사용 여부

    // Teacher 참조
    private GameDirectorFSM teacherFSM;

    // 성능 추적 변수들
    private Vector3 lastPlayerPosition;
    private float totalDistanceMoved = 0f;
    private float totalTimeInDanger = 0f;
    private float totalTimeAlive = 0f;
    private int killsPerMinute = 0;
    private float lastKillTime = 0f;
    private float averageReactionTime = 0f;

    // 연출 효과 추적
    private float lastOverlayAlpha = 0f;
    private float lastBGMPitch = 1f;
    private float lastShakePower = 0f;

    public float lastReward = 0f;
    public float lastShakePowerPublic = 0f;

    [Header("# Episode Management")]
    public bool enableAutoEpisodeEnd = true;
    public float episodeEndDelay = 0.5f;

    // 에피소드 추적 변수들
    private float episodeStartTime = 0f;
    private bool episodeEnded = false;
    private string episodeEndReason = "";
    private bool isMonitoringGameResult = false;

    [Header("# Manual Decision Control")]
    public bool useManualDecisions = false;
    public float manualDecisionInterval = 0.1f;
    private float lastDecisionTime = 0f;

    [Header("# Component Status")]
    public bool componentsReady = false;
    public int componentCheckAttempts = 0;
    public int maxComponentCheckAttempts = 100;

    // ========== Agent 활성화 관리 (게임 모드용) ==========
    public void ActivateAgent()
    {
        isAgentActive = true;
        Debug.Log("[Agent] 🚀 Agent 활성화 - 학습 시작");

        // Decision Requester 확인
        var decisionRequester = GetComponent<Unity.MLAgents.DecisionRequester>();
        if (decisionRequester != null)
        {
            Debug.Log($"[Agent] 🎯 Decision Requester 발견: Period={decisionRequester.DecisionPeriod}, TakeActions={decisionRequester.TakeActionsBetweenDecisions}");
            useManualDecisions = false;
        }
        else
        {
            Debug.LogWarning("[Agent] ⚠️ Decision Requester가 없음 - Manual로 RequestDecision() 호출 필요");
            useManualDecisions = true;
            lastDecisionTime = Time.time;
        }

        // Academy 상태 확인
        Debug.Log($"[Agent] 🏫 Academy 연결: {Academy.Instance.IsCommunicatorOn}");
        Debug.Log($"[Agent] 📈 현재 Step: {StepCount}, Episode: {CompletedEpisodes}");

        // 성능 메트릭 리셋
        ResetPerformanceMetrics();

        // 에피소드 모니터링 시작
        isMonitoringGameResult = true;
        episodeEnded = false;
        episodeStartTime = Time.time;

        Debug.Log($"[Agent] 📊 모니터링 활성화: 시작시간={episodeStartTime:F2}");
        Debug.Log("[Agent] ✅ Agent 활성화 완료!");

        // 컴포넌트 초기화
        StartCoroutine(WaitForComponents());

        // 즉시 Decision 요청 (테스트용)
        if (!useManualDecisions)
        {
            Debug.Log("[Agent] 🔧 Manual RequestDecision 호출");
            RequestDecision();
        }
    }

    void Update()
    {
        // Manual Decision 모드일 때 지속적으로 RequestDecision 호출
        if (useManualDecisions && isAgentActive)
        {
            if (Time.time - lastDecisionTime >= manualDecisionInterval)
            {
                RequestDecision();
                lastDecisionTime = Time.time;

                // 디버깅용 로그 (가끔씩만)
                if (StepCount % 50 == 0)
                {
                    Debug.Log($"[Agent] Manual Decision 요청 - Step: {StepCount}");
                }
            }
        }
    }

    public void DeactivateAgent()
    {
        isAgentActive = false;
        isMonitoringGameResult = false;
        Debug.Log("[Agent] Agent 비활성화");
    }

    public bool IsAgentActive()
    {
        return isAgentActive;
    }

    public void SetLearningMode(GameManager.LearningMode mode)
    {
        learningMode = mode;

        switch (mode)
        {
            case GameManager.LearningMode.ObserveTeacher:
                isLearningActive = true;
                shouldApplyActions = false;
                Debug.Log("[Agent] Teacher 관찰 모드: 학습만, 연출 안함");
                break;

            case GameManager.LearningMode.LearnFromTeacher:
                isLearningActive = true;
                shouldApplyActions = true;
                Debug.Log("[Agent] Teacher-Student 모드: 학습 + 연출");
                break;

            case GameManager.LearningMode.IndependentAgent:
                isLearningActive = true;
                shouldApplyActions = true;
                Debug.Log("[Agent] 독립 Agent 모드: 완전 자율");
                break;
        }
    }

    public override void OnEpisodeBegin()
    {
        Debug.Log($"[Agent] 🎬 에피소드 시작 - Episode #{CompletedEpisodes + 1}");

        // 에피소드 상태 초기화
        episodeStartTime = Time.time;
        episodeEnded = false;
        episodeEndReason = "";

        Debug.Log($"[Agent] 📊 현재 상태: Step={StepCount}, Episode={CompletedEpisodes}");

        // 컴포넌트 초기화
        StartCoroutine(WaitForComponents());

        Debug.Log($"[Agent] ✅ Episode 시작 완료 - 모드: {learningMode}");
    }

    IEnumerator WaitForComponents()
    {
        Debug.Log("[Agent] 컴포넌트 초기화 대기 시작");

        while (!componentsReady && componentCheckAttempts < maxComponentCheckAttempts)
        {
            // Player 찾기
            if (player == null)
            {
                player = FindObjectOfType<Player>();
            }

            // Scanner 찾기
            if (player != null && scanner == null)
            {
                scanner = player.scanner;
            }

            // 기타 컴포넌트 찾기
            if (screenOverlay == null)
                screenOverlay = FindObjectOfType<ScreenOverlay>();
            if (audioManager == null)
                audioManager = FindObjectOfType<AudioManager>();

            if (teacherFSM == null)
            {
                if (useManualTeacherConnection && manualTeacherFSM != null)
                {
                    teacherFSM = manualTeacherFSM;
                    Debug.Log("[Agent] ✅ Manual Teacher FSM 연결 성공!");
                }
                else
                {
                    teacherFSM = FindObjectOfType<GameDirectorFSM>();
                    if (teacherFSM != null)
                    {
                        Debug.Log("[Agent] ✅ Auto Teacher FSM 검색 성공!");
                    }
                    else
                    {
                        Debug.LogWarning($"[Agent] ❌ Teacher FSM 검색 실패 (시도 {componentCheckAttempts})");
                    }
                }
            }

            // GameManager 확인
            bool gameManagerReady = GameManager.instance != null;

            // 필수 컴포넌트 체크
            componentsReady = (player != null && scanner != null && gameManagerReady);

            if (componentsReady)
            {
                Debug.Log("[Agent] ✅ 모든 컴포넌트 준비 완료!");
                Debug.Log($"[Agent] Teacher FSM 상태: {teacherFSM != null}");
                break;
            }

            componentCheckAttempts++;
            yield return null;
        }

        if (!componentsReady)
        {
            Debug.LogError($"[Agent] ❌ 컴포넌트 초기화 실패 ({componentCheckAttempts}번 시도)");
        }

        // Teacher FSM 연결 최종 확인
        if (teacherFSM == null)
        {
            Debug.LogError("[Agent] ❌ Teacher FSM 연결 실패 - Phase 1 학습 불가능");
        }
        else
        {
            Debug.Log($"[Agent] ✅ Teacher FSM 최종 연결: {teacherFSM.name}");
        }
    }

    void ResetPerformanceMetrics()
    {
        Debug.Log("[Agent] 📈 성능 메트릭 리셋 시작");

        baselineScore = 0f;
        currentPerformanceScore = 0f;
        playerEfficiencyScore = 0f;
        survivalOptimizationScore = 0f;
        engagementMaintenanceScore = 0f;

        if (player != null)
        {
            lastPlayerPosition = player.transform.position;
            Debug.Log($"[Agent] 📍 플레이어 위치 저장: {lastPlayerPosition}");
        }
        else
        {
            Debug.LogWarning("[Agent] ⚠️ Player가 null - 위치 저장 불가");
        }

        totalDistanceMoved = 0f;
        totalTimeInDanger = 0f;
        totalTimeAlive = 0f;
        killsPerMinute = 0;
        lastKillTime = 0f;
        averageReactionTime = 0f;

        Debug.Log("[Agent] ✅ 성능 메트릭 리셋 완료");
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        // 컴포넌트가 준비되지 않았으면 작은 페널티와 함께 기본값
        if (!componentsReady)
        {
            for (int i = 0; i < 17; i++)
            {
                sensor.AddObservation(0f);
            }

            // 준비되지 않은 상태에 대한 작은 페널티
            if (isLearningActive)
            {
                AddReward(-0.001f);
            }
            return;
        }

        // 기본 게임 상태
        sensor.AddObservation(GameManager.instance.health / GameManager.instance.maxHealth);
        sensor.AddObservation(Mathf.Clamp01(GameManager.instance.enemyCount / 30f));
        sensor.AddObservation(player.inputVec.normalized.x);
        sensor.AddObservation(player.inputVec.normalized.y);
        sensor.AddObservation(player.isHurt ? 1.0f : 0.0f);

        float nearestDistance = 15f;
        if (scanner.nearestTarget != null)
        {
            nearestDistance = Vector3.Distance(player.transform.position, scanner.nearestTarget.position);
        }
        sensor.AddObservation(Mathf.Clamp01(nearestDistance / 15f));

        // 성능 지표들
        sensor.AddObservation(Mathf.Clamp01(playerEfficiencyScore / 100f));
        sensor.AddObservation(Mathf.Clamp01(survivalOptimizationScore / 100f));
        sensor.AddObservation(Mathf.Clamp01(engagementMaintenanceScore / 100f));

        // 게임 진행도
        sensor.AddObservation(GameManager.instance.gameTime / GameManager.instance.maxGameTime);
        sensor.AddObservation(Mathf.Clamp01(GameManager.instance.kill / 50f));

        // Teacher 행동 관찰
        if (teacherFSM != null)
        {
            sensor.AddObservation((int)teacherFSM.GetCurrentState() / 10f);
            sensor.AddObservation(teacherFSM.GetCombatIntensity());
            sensor.AddObservation(teacherFSM.GetPlayerStressLevel());

            var teacherPreset = teacherFSM.GetCurrentStatePreset();
            if (teacherPreset != null)
            {
                sensor.AddObservation(teacherPreset.overlayAlpha);
                sensor.AddObservation((teacherPreset.bgmPitch - 0.5f) / 1f);
                sensor.AddObservation(teacherPreset.shakePower);
            }
            else
            {
                sensor.AddObservation(0f);
                sensor.AddObservation(0f);
                sensor.AddObservation(0f);
            }
        }
        else
        {
            // Teacher 없을 때 기본값
            for (int i = 0; i < 6; i++) sensor.AddObservation(0f);
        }

        // 자신의 이전 행동
        sensor.AddObservation(lastOverlayAlpha);
        sensor.AddObservation((lastBGMPitch - 0.5f) / 1f);
        sensor.AddObservation(lastShakePower);
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        // 컴포넌트가 준비되지 않아도 액션은 처리
        if (!componentsReady)
        {
            if (isLearningActive)
            {
                AddReward(-0.001f);
            }
            return;
        }

        // 게임 모드에서만 에피소드 종료 조건 체크
        if (isAgentActive && enableAutoEpisodeEnd && !episodeEnded && isMonitoringGameResult)
        {
            CheckGameResultScreen();
            if (episodeEnded)
            {
                return;
            }
        }

        float overlayAlpha = Mathf.Clamp(actions.ContinuousActions[0], 0f, 1f);
        float bgmPitch = Mathf.Clamp(actions.ContinuousActions[1], 0.5f, 1.5f);
        float shakePower = Mathf.Clamp(actions.ContinuousActions[2], 0f, 1f);

        // 학습 모드에 따라 액션 적용 여부 결정
        if (shouldApplyActions)
        {
            ApplyDirectionEffects(overlayAlpha, bgmPitch, shakePower);
        }

        // 성능 지표는 항상 업데이트
        UpdateObjectiveMetrics();

        // 균형잡힌 보상 계산
        float reward = CalculateBalancedReward(overlayAlpha, bgmPitch, shakePower);

        lastReward = reward;

        // 학습이 활성화된 경우에만 보상 적용
        if (isLearningActive)
        {
            AddReward(reward);
        }

        // 스탭 카운트 로깅 (100스탭마다)
        if (StepCount % 100 == 0)
        {
            Debug.Log($"[Agent] 📊 Step: {StepCount}, Episode: {CompletedEpisodes}, Reward: {reward:F4}");
            Debug.Log($"[Agent] 🎮 Action: Overlay={overlayAlpha:F2}, Pitch={bgmPitch:F2}, Shake={shakePower:F2}");
        }
    }

    void CheckGameResultScreen()
    {
        if (GameManager.instance == null) return;

        // 게임 결과창 활성화 체크
        if (GameManager.instance.uiResult != null && GameManager.instance.uiResult.gameObject.activeSelf)
        {
            if (!episodeEnded)
            {
                StartCoroutine(EndEpisodeAfterDelay());
            }
            return;
        }

        // 안전장치: 게임이 비활성화되었는데 결과창이 없는 경우
        if (!GameManager.instance.isLive)
        {
            StartCoroutine(EndEpisodeAfterDelay("게임 비활성화"));
            return;
        }

        // 안전장치: 비정상적인 보상값 체크
        if (float.IsNaN(lastReward) || float.IsInfinity(lastReward))
        {
            EndEpisodeWithReason($"비정상적인 보상값: {lastReward}");
            return;
        }
    }

    System.Collections.IEnumerator EndEpisodeAfterDelay(string reason = "")
    {
        if (episodeEnded) yield break;

        yield return new WaitForSeconds(episodeEndDelay);

        string endReason = DetermineGameResult();
        if (!string.IsNullOrEmpty(reason))
        {
            endReason = reason;
        }

        EndEpisodeWithReason(endReason);
    }

    string DetermineGameResult()
    {
        if (GameManager.instance == null) return "GameManager 없음";

        if (GameManager.instance.health <= 0)
        {
            return "플레이어 사망";
        }
        else if (GameManager.instance.gameTime >= GameManager.instance.maxGameTime)
        {
            return "게임 승리 (시간 완료)";
        }
        else if (GameManager.instance.uiResult != null && GameManager.instance.uiResult.gameObject.activeSelf)
        {
            if (GameManager.instance.health > 0)
            {
                return "게임 승리";
            }
            else
            {
                return "게임 오버";
            }
        }
        else
        {
            return "기타 이유로 게임 종료";
        }
    }

    void EndEpisodeWithReason(string reason)
    {
        if (episodeEnded) return;

        episodeEnded = true;
        episodeEndReason = reason;
        isMonitoringGameResult = false;

        float episodeTime = Time.time - episodeStartTime;

        float finalReward = CalculateFinalEpisodeReward(reason);
        if (isLearningActive && !float.IsNaN(finalReward) && !float.IsInfinity(finalReward))
        {
            AddReward(finalReward);
        }

        Debug.Log($"[Agent] 🏁 에피소드 종료: {reason}");
        Debug.Log($"[Agent] 📊 에피소드 정보: 시간={episodeTime:F1}초, 스텝={StepCount}, 최종보상={finalReward:F3}");
        Debug.Log($"[Agent] 📈 성능 점수: 효율성={playerEfficiencyScore:F1}, 생존={survivalOptimizationScore:F1}, 참여도={engagementMaintenanceScore:F1}");
        Debug.Log($"[Agent] 🎯 총 완료 에피소드: {CompletedEpisodes + 1}");

        EndEpisode();

        Debug.Log("[Agent] ✅ EndEpisode() 호출 완료");
    }

    float CalculateFinalEpisodeReward(string endReason)
    {
        float finalReward = 0f;
        float episodeTime = Time.time - episodeStartTime;
        float performanceRatio = currentPerformanceScore / 100f;

        switch (endReason)
        {
            case var reason when reason.Contains("승리"):
                finalReward = 2.0f;
                Debug.Log("[Agent] 승리 보너스: +2.0");
                break;

            case var reason when reason.Contains("시간 완료"):
                finalReward = 3.0f;
                Debug.Log("[Agent] 완벽한 승리 보너스: +3.0");
                break;

            case var reason when reason.Contains("사망") || reason.Contains("게임 오버"):
                finalReward = Mathf.Lerp(-1.0f, -0.3f, performanceRatio);
                Debug.Log($"[Agent] 사망 패널티: {finalReward:F1} (성능 기반 조절)");
                break;

            case var reason when reason.Contains("비정상"):
                finalReward = -2.0f;
                Debug.Log("[Agent] 비정상 종료 패널티: -2.0");
                break;

            default:
                finalReward = Mathf.Lerp(-0.5f, 0.5f, performanceRatio);
                Debug.Log($"[Agent] 성능 기반 보상: {finalReward:F3} (성능: {currentPerformanceScore:F1})");
                break;
        }

        // 생존 시간에 따른 보너스
        if (episodeTime > 30f && !endReason.Contains("비정상"))
        {
            float survivalBonus = Mathf.Min((episodeTime - 30f) / 270f, 0.5f);
            finalReward += survivalBonus;
            Debug.Log($"[Agent] 생존 보너스: +{survivalBonus:F3} ({episodeTime:F1}초 생존)");
        }

        return Mathf.Clamp(finalReward, -3f, 3f);
    }

    float CalculateBalancedReward(float overlayAlpha, float bgmPitch, float shakePower)
    {
        float totalReward = 0f;

        switch (learningMode)
        {
            case GameManager.LearningMode.ObserveTeacher:
                totalReward = CalculateTeacherImitationReward(overlayAlpha, bgmPitch, shakePower) * teacherImitationScale;
                break;

            case GameManager.LearningMode.LearnFromTeacher:
                float imitationReward = CalculateTeacherImitationReward(overlayAlpha, bgmPitch, shakePower);
                float performanceReward = CalculateObjectiveReward(overlayAlpha, bgmPitch, shakePower);
                totalReward = (imitationReward * teacherImitationScale * 0.6f) + (performanceReward * 0.4f);
                break;

            case GameManager.LearningMode.IndependentAgent:
                totalReward = CalculateObjectiveReward(overlayAlpha, bgmPitch, shakePower);
                break;
        }

        return Mathf.Clamp(totalReward, -0.5f, 0.5f);
    }

    float CalculateTeacherImitationReward(float myOverlay, float myPitch, float myShake)
    {
        if (teacherFSM == null)
        {
            Debug.LogWarning("[Agent] Teacher FSM이 null - 모방 보상 0");
            return 0f;
        }

        var teacherPreset = teacherFSM.GetCurrentStatePreset();
        if (teacherPreset == null)
        {
            Debug.LogWarning("[Agent] Teacher Preset이 null - 모방 보상 0");
            return 0f;
        }

        float overlayDiff = Mathf.Abs(myOverlay - teacherPreset.overlayAlpha);
        float pitchDiff = Mathf.Abs(myPitch - teacherPreset.bgmPitch);
        float shakeDiff = Mathf.Abs(myShake - teacherPreset.shakePower);

        float avgDiff = (overlayDiff + pitchDiff + shakeDiff) / 3f;
        float reward = Mathf.Exp(-avgDiff * 4f) - 0.5f;

        // 디버깅 로그 (가끔씩만)
        if (StepCount % 200 == 0)
        {
            Debug.Log($"[Agent] Teacher 모방: Diff={avgDiff:F3}, Reward={reward:F3}");
            Debug.Log($"[Agent] Teacher: O={teacherPreset.overlayAlpha:F2}, P={teacherPreset.bgmPitch:F2}, S={teacherPreset.shakePower:F2}");
            Debug.Log($"[Agent] Agent: O={myOverlay:F2}, P={myPitch:F2}, S={myShake:F2}");
        }

        return reward;
    }

    float CalculateObjectiveReward(float overlayAlpha, float bgmPitch, float shakePower)
    {
        float reward = 0f;

        // 성능 개선 보상
        currentPerformanceScore = (playerEfficiencyScore + survivalOptimizationScore + engagementMaintenanceScore) / 3f;
        float performanceImprovement = currentPerformanceScore - baselineScore;
        baselineScore = Mathf.Lerp(baselineScore, currentPerformanceScore, Time.deltaTime * 0.1f);

        if (performanceImprovement > 0)
        {
            reward += performanceImprovement * performanceRewardScale;
        }
        else if (performanceImprovement < -5f)
        {
            reward -= 0.1f * performanceRewardScale;
        }

        // 연출 적합성 보상
        float healthRatio = GameManager.instance.health / GameManager.instance.maxHealth;
        bool isRealDanger = healthRatio < 0.3f &&
                           GameManager.instance.enemyCount > 15 &&
                           scanner.nearestTarget != null &&
                           Vector3.Distance(player.transform.position, scanner.nearestTarget.position) < 3f;

        if (isRealDanger)
        {
            float directionIntensity = (overlayAlpha + Mathf.Abs(bgmPitch - 1f) + shakePower) / 3f;
            float optimalIntensity = 0.6f;

            float intensityScore = 1f - Mathf.Abs(directionIntensity - optimalIntensity);
            reward += intensityScore * directionRewardScale;

            if (playerEfficiencyScore > 60f)
            {
                reward += 0.05f * directionRewardScale;
            }
        }
        else
        {
            if (overlayAlpha > 0.3f || shakePower > 0.3f)
            {
                reward -= 0.05f * directionRewardScale;
            }
            else
            {
                reward += 0.02f * directionRewardScale;
            }
        }

        // 안정성 보상
        float survivalBonus = GameManager.instance.gameTime / GameManager.instance.maxGameTime;
        reward += survivalBonus * 0.02f * stabilityRewardScale;

        float directionChangeRate = Mathf.Abs(overlayAlpha - lastOverlayAlpha) +
                                   Mathf.Abs(bgmPitch - lastBGMPitch) +
                                   Mathf.Abs(shakePower - lastShakePower);

        if (directionChangeRate > 1.5f)
        {
            reward -= 0.03f * stabilityRewardScale;
        }
        else if (directionChangeRate < 0.1f && isRealDanger)
        {
            reward -= 0.01f * stabilityRewardScale;
        }

        return reward;
    }

    void UpdateObjectiveMetrics()
    {
        if (player == null) return;

        float deltaTime = Time.deltaTime;
        totalTimeAlive += deltaTime;

        // 플레이어 효율성 계산
        float currentDistance = Vector3.Distance(player.transform.position, lastPlayerPosition);
        totalDistanceMoved += currentDistance;
        lastPlayerPosition = player.transform.position;

        float movementEfficiency = totalTimeAlive > 0 ? Mathf.Clamp01(totalDistanceMoved / (totalTimeAlive * 3f)) : 0f;
        float killEfficiency = totalTimeAlive > 0 ? (GameManager.instance.kill / (totalTimeAlive / 60f)) : 0f;
        playerEfficiencyScore = (movementEfficiency * 50f) + (Mathf.Clamp01(killEfficiency / 10f) * 50f);

        // 생존 최적화 점수
        float healthRatio = GameManager.instance.health / GameManager.instance.maxHealth;
        bool isInDanger = healthRatio < 0.3f && GameManager.instance.enemyCount > 10;

        if (isInDanger)
        {
            totalTimeInDanger += deltaTime;
        }

        float dangerRatio = totalTimeAlive > 0 ? (totalTimeInDanger / totalTimeAlive) : 0f;
        float optimalDangerRatio = 0.2f;
        float dangerScore = Mathf.Max(0f, 100f - (Mathf.Abs(dangerRatio - optimalDangerRatio) * 200f));

        float healthScore = healthRatio > 0.8f ? 100f :
                           healthRatio > 0.6f ? 100f :
                           healthRatio > 0.3f ? 70f : 30f;

        survivalOptimizationScore = (dangerScore + healthScore) / 2f;

        // 참여도 유지 점수
        float inputMagnitude = player.inputVec.magnitude;
        if (inputMagnitude > 0.1f)
        {
            engagementMaintenanceScore = Mathf.Min(engagementMaintenanceScore + (deltaTime * 10f), 100f);
        }
        else
        {
            engagementMaintenanceScore = Mathf.Max(engagementMaintenanceScore - (deltaTime * 20f), 0f);
        }
    }

    void ApplyDirectionEffects(float overlayAlpha, float bgmPitch, float shakePower)
    {
        bool effectsApplied = false;

        if (screenOverlay != null)
        {
            screenOverlay.SetOverlayAlpha(overlayAlpha);
            effectsApplied = true;
        }

        if (audioManager != null)
        {
            audioManager.SetBGMPitch(bgmPitch);
            effectsApplied = true;
        }

        if (EffectManager.instance != null)
        {
            EffectManager.instance.camShakePower = shakePower;
            effectsApplied = true;
        }

        // 이전 값 저장
        lastOverlayAlpha = overlayAlpha;
        lastBGMPitch = bgmPitch;
        lastShakePower = shakePower;
        lastShakePowerPublic = shakePower;

        // 가끔씩 연출 효과 적용 상태 로그
        if (StepCount % 200 == 0 && effectsApplied)
        {
            Debug.Log($"[Agent] 🎨 연출 적용: Overlay={overlayAlpha:F2}, Pitch={bgmPitch:F2}, Shake={shakePower:F2}");
        }
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var continuous = actionsOut.ContinuousActions;

        // 기본값
        continuous[0] = 0f;  // overlay
        continuous[1] = 1f;  // bgm pitch  
        continuous[2] = 0f;  // shake
    }

    // 외부에서 게임 시작을 알릴 수 있는 공개 메서드 (하위 호환성)
    public void OnGameStarted()
    {
        Debug.Log("[Agent] 게임 시작 신호 받음");
        ActivateAgent();
    }

    // 게임 재시작시 초기화
    public void ResetForNewGame()
    {
        DeactivateAgent();
        episodeEnded = false;
        isMonitoringGameResult = false;
        Debug.Log("[Agent] 새 게임을 위한 Agent 리셋");
    }

    // ========== 디버깅용 함수들 ==========
    [ContextMenu("Show Agent Status")]
    public void ShowAgentStatus()
    {
        Debug.Log("=== GameAgent 상태 ===");
        Debug.Log($"Agent 활성화: {isAgentActive}");
        Debug.Log($"에피소드 종료됨: {episodeEnded}");
        Debug.Log($"현재 스텝: {StepCount}");
        Debug.Log($"현재 에피소드: {CompletedEpisodes}");

        if (GameManager.instance != null)
        {
            Debug.Log($"GameManager.isLive: {GameManager.instance.isLive}");
            Debug.Log($"Player 존재: {GameManager.instance.player != null}");
            if (GameManager.instance.player != null)
            {
                Debug.Log($"Player 활성화: {GameManager.instance.player.gameObject.activeSelf}");
            }
        }
        else
        {
            Debug.Log("GameManager.instance가 null");
        }
    }

    [ContextMenu("Show Learning Mode Info")]
    public void ShowLearningModeInfo()
    {
        Debug.Log("=== 학습 모드 정보 ===");
        Debug.Log($"현재 학습 모드: {learningMode}");
        Debug.Log($"학습 활성화: {isLearningActive}");
        Debug.Log($"액션 적용: {shouldApplyActions}");
        Debug.Log($"Teacher FSM 존재: {teacherFSM != null}");
        if (teacherFSM != null)
        {
            Debug.Log($"Teacher FSM 이름: {teacherFSM.name}");
            Debug.Log($"Teacher 현재 상태: {teacherFSM.GetCurrentState()}");
            var preset = teacherFSM.GetCurrentStatePreset();
            if (preset != null)
            {
                Debug.Log($"Teacher 연출값: O={preset.overlayAlpha}, P={preset.bgmPitch}, S={preset.shakePower}");
            }
        }
        Debug.Log($"수동 Teacher 연결: {useManualTeacherConnection}");
        Debug.Log($"마지막 보상: {lastReward:F4}");
        Debug.Log($"현재 성능 점수: {currentPerformanceScore:F2}");
    }

    [ContextMenu("Show Reward Balance Info")]
    public void ShowRewardBalanceInfo()
    {
        Debug.Log("=== 보상 균형 정보 ===");
        Debug.Log($"Performance Reward Scale: {performanceRewardScale}");
        Debug.Log($"Direction Reward Scale: {directionRewardScale}");
        Debug.Log($"Stability Reward Scale: {stabilityRewardScale}");
        Debug.Log($"Teacher Imitation Scale: {teacherImitationScale}");
        Debug.Log($"현재 성능 점수: {currentPerformanceScore:F2}");
        Debug.Log($"마지막 보상: {lastReward:F4}");
    }

    [ContextMenu("Diagnose Step Issue")]
    public void DiagnoseStepIssue()
    {
        Debug.Log("=== ML-Agents Step 문제 진단 ===");

        // 1. Academy 상태 확인
        Debug.Log($"Academy 연결: {Academy.Instance.IsCommunicatorOn}");
        Debug.Log($"총 Step Count: {Academy.Instance.StepCount}");
        Debug.Log($"총 Episode Count: {Academy.Instance.EpisodeCount}");

        // 2. Agent 상태 확인
        Debug.Log($"Agent 활성화: {isAgentActive}");
        Debug.Log($"Agent StepCount: {StepCount}");
        Debug.Log($"Agent Episodes: {CompletedEpisodes}");
        Debug.Log($"Episode 종료됨: {episodeEnded}");

        // 3. Decision Requester 확인
        var decisionRequester = GetComponent<Unity.MLAgents.DecisionRequester>();
        if (decisionRequester != null)
        {
            Debug.Log($"Decision Requester 존재: Period={decisionRequester.DecisionPeriod}, TakeActions={decisionRequester.TakeActionsBetweenDecisions}");
        }
        else
        {
            Debug.Log($"Decision Requester 없음 - Manual 모드: {useManualDecisions}");
            Debug.Log($"마지막 Manual Decision: {Time.time - lastDecisionTime:F2}초 전");
        }

        // 4. 컴포넌트 상태 확인
        Debug.Log($"컴포넌트 준비: {componentsReady}");
        Debug.Log($"컴포넌트 체크 시도: {componentCheckAttempts}");
        Debug.Log($"Player: {player != null}, Scanner: {scanner != null}");
        Debug.Log($"GameManager: {GameManager.instance != null}");

        // 5. 학습 상태 확인
        Debug.Log($"학습 활성화: {isLearningActive}");
        Debug.Log($"액션 적용: {shouldApplyActions}");
        Debug.Log($"학습 모드: {learningMode}");

        // 6. 게임 상태 확인
        if (GameManager.instance != null)
        {
            Debug.Log($"게임 활성화: {GameManager.instance.isLive}");
            Debug.Log($"RL 모드: {GameManager.instance.isRLMode}");
            if (GameManager.instance.player != null)
            {
                Debug.Log($"Player 활성화: {GameManager.instance.player.gameObject.activeSelf}");
            }
        }

        // 7. 마지막 보상 정보
        Debug.Log($"마지막 보상: {lastReward:F6}");
        Debug.Log($"현재 성능: {currentPerformanceScore:F2}");
    }
}