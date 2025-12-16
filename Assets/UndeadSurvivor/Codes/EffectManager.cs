using UnityEngine;
using Cinemachine;
using System.Collections;

public class EffectManager : MonoBehaviour
{
    public static EffectManager instance;

    [Header("Camera Shake")]
    public CinemachineImpulseSource camShake;
    public float camShakePower = 0f;

    [Header("Continuous Shake Settings")]
    public bool enableContinuousShake = false;
    public float continuousShakeInterval = 0.1f;
    private Coroutine continuousShakeCoroutine;

    [Header("Particle Effect")]
    public ParticleSystem dangerEffect;

    [Header("Zoom")]
    public CinemachineVirtualCamera vcam;

    void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);
    }

    public void TriggerCameraShake(float intensity = 1f)
    {
        if (camShake != null)
        {
            camShake.GenerateImpulse(intensity);
            Debug.Log($"[EffectManager] ܹ ũ : {intensity}");
        }
    }

    public void TriggerSlowMotion(float slowTimeScale, float duration)
    {
        StartCoroutine(SlowMotionRoutine(slowTimeScale, duration));
    }

    IEnumerator SlowMotionRoutine(float slowTimeScale, float duration)
    {
        Time.timeScale = slowTimeScale;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        yield return new WaitForSecondsRealtime(duration);

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
    }

    public void TriggerShakeWithSlowMotion(float intensity = 1f, float duration = 0.3f, float slowTimeScale = 0.3f)
    {
        StartCoroutine(CameraShakeAndSlowMotionRoutine(intensity, duration, slowTimeScale));
    }

    IEnumerator CameraShakeAndSlowMotionRoutine(float intensity, float duration, float slowTimeScale)
    {
        Time.timeScale = slowTimeScale;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        if (camShake != null)
            camShake.GenerateImpulse(intensity);

        yield return new WaitForSecondsRealtime(duration);

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
    }

    public void SetCameraZoom(float size)
    {
        if (vcam != null)
            vcam.m_Lens.OrthographicSize = size;
    }

    public void TriggerHitShake()
    {
        if (camShake != null && camShakePower > 0f)
        {
            camShake.GenerateImpulse(camShakePower);
            Debug.Log($"[EffectManager] ǰ ũ : {camShakePower}");
        }
    }

    // 
    [ContextMenu("Test Shake Effects")]
    public void TestShakeEffects()
    {
        Debug.Log("=== Shake Effect ׽Ʈ ===");
        Debug.Log($"camShake Ʈ: {camShake != null}");
        Debug.Log($" camShakePower: {camShakePower}");
        Debug.Log($" ũ  : {continuousShakeCoroutine != null}");

        TriggerCameraShake(0.5f);
    }
}