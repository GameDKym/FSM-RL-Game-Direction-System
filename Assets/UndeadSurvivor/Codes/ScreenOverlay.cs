using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Screen overlay controller with priority system.
/// Controlled by FSM or ML-Agent based on game mode.
/// </summary>
public class ScreenOverlay : MonoBehaviour
{
    public Image overlayImage;
    private float lowHealthThreshold = 0.5f;

    public enum OverlayControlMode
    {
        Automatic,
        FSM,          // FSM 
        Agent         // RL Agent 
    }

    [Header("# Control Settings")]
    public OverlayControlMode controlMode = OverlayControlMode.Automatic;

    public enum OverlayPriority
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Critical = 3
    }

    [Header("# Priority System")]
    public OverlayPriority currentPriority = OverlayPriority.Low;
    public bool enablePrioritySystem = true;

    //  켱 
    private struct OverlaySettings
    {
        public float alpha;
        public Color color;
        public OverlayPriority priority;
        public float timestamp;
        public string source; // 
    }

    private OverlaySettings currentSettings;
    private OverlaySettings pendingSettings;

    private float manualAlpha = 0f;
    private Color manualColor = Color.red;
    private float modeChangeTime = 0f;
    private const float MODE_CHANGE_COOLDOWN = 0.1f;

    private bool fsmOverrideActive = false;
    private float fsmOverrideAlpha = 0f;
    private Color fsmOverrideColor = Color.white;

    private void Awake()
    {
        if (overlayImage != null)
        {
            overlayImage.gameObject.SetActive(true);
            overlayImage.color = new Color(1f, 0f, 0f, 0f);
        }

        currentSettings = new OverlaySettings
        {
            alpha = 0f,
            color = new Color(1f, 0f, 0f, 0f),
            priority = OverlayPriority.Low,
            timestamp = Time.time,
            source = "Default"
        };
    }

    void Update()
    {
        if (GameManager.instance == null || !GameManager.instance.isLive || overlayImage == null)
        {
            ApplyOverlaySetting(0f, new Color(1f, 0f, 0f, 0f), OverlayPriority.Low, "GameNotLive");
            return;
        }

        UpdateControlMode();

        if (enablePrioritySystem)
        {
            HandlePrioritySystem();
        }
        else
        {
            HandleLegacySystem();
        }
    }

    void UpdateControlMode()
    {
        if (Time.time - modeChangeTime < MODE_CHANGE_COOLDOWN) return;

        OverlayControlMode newMode = OverlayControlMode.Automatic;

        if (GameManager.instance.isRLMode)
        {
            newMode = OverlayControlMode.Agent;
        }
        else if (GameManager.instance.useFSMDirector)
        {
            newMode = OverlayControlMode.FSM;
        }

        if (newMode != controlMode)
        {
            controlMode = newMode;
            modeChangeTime = Time.time;
        }
    }

    void HandlePrioritySystem()
    {
        if (fsmOverrideActive)
        {
            ApplyOverlaySetting(fsmOverrideAlpha, fsmOverrideColor, OverlayPriority.High, "FSM_Override");
            return;
        }

        switch (controlMode)
        {
            case OverlayControlMode.Automatic:
                ApplyHealthBasedOverlay();
                break;
            case OverlayControlMode.FSM:
            case OverlayControlMode.Agent:
                ApplyManualOverlay();
                break;
        }
    }

    void HandleLegacySystem()
    {
        if (fsmOverrideActive)
        {
            ApplyFSMOverride();
            return;
        }

        switch (controlMode)
        {
            case OverlayControlMode.Automatic:
                ApplyHealthBasedOverlay();
                break;
            case OverlayControlMode.FSM:
            case OverlayControlMode.Agent:
                ApplyManualOverlay();
                break;
        }
    }

    // ========== 켱    ==========
    void ApplyOverlaySetting(float alpha, Color color, OverlayPriority priority, string source)
    {
        if (!enablePrioritySystem)
        {
            overlayImage.color = new Color(color.r, color.g, color.b, alpha);
            return;
        }

        bool shouldApply = false;

        if (priority > currentPriority)
        {
            shouldApply = true;
        }
        else if (priority == currentPriority)
        {
            shouldApply = true;
        }
        else if (Time.time - currentSettings.timestamp > 2f)
        {
            shouldApply = true;
        }

        if (shouldApply)
        {
            currentSettings = new OverlaySettings
            {
                alpha = alpha,
                color = color,
                priority = priority,
                timestamp = Time.time,
                source = source
            };

            currentPriority = priority;
            overlayImage.color = new Color(color.r, color.g, color.b, alpha);

            // if (enablePrioritySystem && Application.isEditor)
            // {
            //     Debug.Log($"[ScreenOverlay] 켱 : {priority} ({source}) - Alpha: {alpha:F2}");
            // }
        }
    }

    void ApplyHealthBasedOverlay()
    {
        float healthRatio = GameManager.instance.health / GameManager.instance.maxHealth;
        float alpha = (healthRatio < lowHealthThreshold) ?
                      Mathf.Lerp(0, 0.5f, 1 - (healthRatio / lowHealthThreshold)) : 0;

        ApplyOverlaySetting(alpha, new Color(1f, 0f, 0f, alpha), OverlayPriority.Low, "HealthBased");
    }

    void ApplyManualOverlay()
    {
        ApplyOverlaySetting(manualAlpha, manualColor, OverlayPriority.Medium, $"Manual_{controlMode}");
    }

    void ApplyFSMOverride()
    {
        overlayImage.color = new Color(fsmOverrideColor.r, fsmOverrideColor.g, fsmOverrideColor.b, fsmOverrideAlpha);
    }

    public void SetOverlayAlpha(float alpha)
    {
        manualAlpha = Mathf.Clamp01(alpha);
        modeChangeTime = Time.time;

        if (enablePrioritySystem)
        {
            if (fsmOverrideActive && currentPriority >= OverlayPriority.High)
            {
                return;
            }
        }
        else
        {
            //  : FSM Override  
            fsmOverrideActive = false;
        }

    }

    public void SetOverlayColor(Color color)
    {
        manualColor = color;
        modeChangeTime = Time.time;

        if (enablePrioritySystem)
        {
            if (fsmOverrideActive && currentPriority >= OverlayPriority.High)
            {
                return;
            }
        }
        else
        {
            fsmOverrideActive = false;
        }

    }

    public void SetOverlay(float alpha, Color color)
    {
        manualAlpha = Mathf.Clamp01(alpha);
        manualColor = color;
        modeChangeTime = Time.time;

        if (enablePrioritySystem)
        {
            if (fsmOverrideActive && currentPriority >= OverlayPriority.High)
            {
                return;
            }
        }
        else
        {
            fsmOverrideActive = false;
        }

    }

    public void SetFSMOverride(float alpha, Color color)
    {
        fsmOverrideActive = true;
        fsmOverrideAlpha = Mathf.Clamp01(alpha);
        fsmOverrideColor = color;

        if (enablePrioritySystem)
        {
            ApplyOverlaySetting(fsmOverrideAlpha, fsmOverrideColor, OverlayPriority.High, "FSM_Override");
        }

    }

    public void ClearFSMOverride()
    {
        fsmOverrideActive = false;

        if (enablePrioritySystem)
        {
            currentPriority = OverlayPriority.Medium;
        }
        else
        {
        }
    }

    public void SetCriticalOverlay(float alpha, Color color, string reason = "Critical")
    {
        ApplyOverlaySetting(alpha, color, OverlayPriority.Critical, $"Critical_{reason}");
    }

    public void ClearCriticalOverlay()
    {
        if (currentPriority == OverlayPriority.Critical)
        {
            currentPriority = OverlayPriority.Low;
            ApplyOverlaySetting(0f, new Color(1f, 0f, 0f, 0f), OverlayPriority.Low, "CriticalCleared");
        }
    }

    public string GetDebugInfo()
    {
        if (enablePrioritySystem)
        {
            return $"Mode: {controlMode}, Priority: {currentPriority}, Alpha: {overlayImage.color.a:F2}, " +
                   $"Color: {overlayImage.color}, Source: {currentSettings.source}, FSM Override: {fsmOverrideActive}";
        }
        else
        {
            return $"Mode: {controlMode}, Alpha: {overlayImage.color.a:F2}, Color: {overlayImage.color}, FSM Override: {fsmOverrideActive}";
        }
    }

    [ContextMenu("Show Priority System Status")]
    public void ShowPrioritySystemStatus()
    {
        Debug.Log("=== ScreenOverlay 켱 ý  ===");
        Debug.Log($"켱 ý Ȱȭ: {enablePrioritySystem}");
        Debug.Log($"  : {controlMode}");
        Debug.Log($" 켱: {currentPriority}");
        Debug.Log($"  ó: {currentSettings.source}");
        Debug.Log($"FSM Override Ȱ: {fsmOverrideActive}");
        Debug.Log($" Alpha: {overlayImage.color.a:F2}");
        Debug.Log($" Color: {overlayImage.color}");
        Debug.Log($" Ʈ: {Time.time - currentSettings.timestamp:F1} ");
    }

    [ContextMenu("Test Priority System")]
    public void TestPrioritySystem()
    {
        Debug.Log("=== 켱 ý ׽Ʈ ===");
        StartCoroutine(PriorityTestSequence());
    }

    System.Collections.IEnumerator PriorityTestSequence()
    {
        Debug.Log("1. Low 켱  (Ķ)");
        ApplyOverlaySetting(0.3f, new Color(0f, 0f, 1f, 0.3f), OverlayPriority.Low, "Test_Low");
        yield return new WaitForSeconds(1f);

        Debug.Log("2. Medium 켱  () - Low ");
        ApplyOverlaySetting(0.4f, new Color(1f, 1f, 0f, 0.4f), OverlayPriority.Medium, "Test_Medium");
        yield return new WaitForSeconds(1f);

        Debug.Log("3. High 켱  () - Medium ");
        ApplyOverlaySetting(0.5f, new Color(1f, 0f, 0f, 0.5f), OverlayPriority.High, "Test_High");
        yield return new WaitForSeconds(1f);

        Debug.Log("4. Low 켱 õ - High  õ");
        ApplyOverlaySetting(0.6f, new Color(0f, 1f, 0f, 0.6f), OverlayPriority.Low, "Test_Low_Ignored");
        yield return new WaitForSeconds(1f);

        Debug.Log("5. Critical 켱  () -   ");
        SetCriticalOverlay(0.7f, new Color(1f, 0f, 1f, 0.7f), "Test_Critical");
        yield return new WaitForSeconds(1f);

        Debug.Log("6. Critical  - ⺻ · ");
        ClearCriticalOverlay();

        Debug.Log("켱 ý ׽Ʈ Ϸ");
    }

    [ContextMenu("Toggle Priority System")]
    public void TogglePrioritySystem()
    {
        enablePrioritySystem = !enablePrioritySystem;
        Debug.Log($"[ScreenOverlay] 켱 ý: {(enablePrioritySystem ? "Ȱȭ" : "Ȱȭ")}");

        if (!enablePrioritySystem)
        {
            Debug.Log("[ScreenOverlay]  Ž  ȯ");
        }
    }
}