using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Player controller with movement, combat, and health systems.
/// </summary>
public class Player : MonoBehaviour
{
    public Vector2 inputVec;
    public float speed;
    public Scanner scanner;
    public Hand[] hands;
    public RuntimeAnimatorController[] animCon;

    public bool isHurt;
    bool lowHealthEffectTriggered = false;

    SpriteRenderer sr;
    Color halfA = new Color(1, 1, 1, 0.5f);
    Color fullA = new Color(1, 1, 1, 1);

    Rigidbody2D rigid;
    SpriteRenderer spriter;
    Animator anim;

    void Awake()
    {
        rigid = GetComponent<Rigidbody2D>();
        spriter = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        scanner = GetComponent<Scanner>();
        hands = GetComponentsInChildren<Hand>(true);
        sr = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        speed *= Character.Speed;
        anim.runtimeAnimatorController = animCon[GameManager.instance.playerID];
    }

    void FixedUpdate()
    {
        if (!GameManager.instance.isLive)
            return;

        Vector2 nextVec = inputVec * speed * Time.fixedDeltaTime;
        rigid.MovePosition(rigid.position + nextVec);
    }

    void OnMove(InputValue value)
    {
        inputVec = value.Get<Vector2>();
    }

    void LateUpdate()
    {
        if (!GameManager.instance.isLive)
            return;

        anim.SetFloat("Speed", inputVec.magnitude);

        if (inputVec.x != 0)
        {
            spriter.flipX = inputVec.x < 0;
        }
    }

    void Update()
    {
        if (GameManager.instance.isRLMode) return;
        if (lowHealthEffectTriggered && GameManager.instance.health > 30f)
        {
            lowHealthEffectTriggered = false;
        }
    }
    void OnCollisionStay2D(Collision2D collision)
    {
        if (!GameManager.instance.isLive)
            return;

        isHurt = true;

        GameManager.instance.health -= Time.deltaTime * 10;

        GameManager.instance.OnPlayerDamaged();

        if (GameManager.instance.health <= 0)
        {
            for (int index = 2; index < transform.childCount; index++)
            {
                transform.GetChild(index).gameObject.SetActive(false);
            }

            anim.SetTrigger("Dead");
            GameManager.instance.GameOver();
        }
        else
        {
            StartCoroutine(HurtRoutine());
            StartCoroutine(alphablink());

            ApplyHitShake();
        }
    }

    void ApplyHitShake()
    {
        float currentHealthRatio = GameManager.instance.health / GameManager.instance.maxHealth;
        bool isLowHealth = currentHealthRatio <= 0.3f; // 30% 

        if (GameManager.instance.isRLMode)
        {
            Debug.Log("[Player] RL  - Agent  ");
            return;
        }
        else if (GameManager.instance.useFSMDirector)
        {
            ApplyFSMMode(currentHealthRatio, isLowHealth);
        }
        else
        {
            ApplyNormalMode(currentHealthRatio, isLowHealth);
        }
    }

    void ApplyFSMMode(float healthRatio, bool isLowHealth)
    {
        Debug.Log($"[Player] FSM  -  ǵ  (ü: {healthRatio:F2})");

        if (isLowHealth && !lowHealthEffectTriggered)
        {
            lowHealthEffectTriggered = true;

            EffectManager.instance?.TriggerCameraShake(0.5f);

            EffectManager.instance?.TriggerSlowMotion(0.7f, 0.2f);

            Debug.Log("[Player] FSM  - ü  ǵ");
        }
        else
        {
            float shakeIntensity = isLowHealth ? 0.4f : 0.25f;
            EffectManager.instance?.TriggerCameraShake(shakeIntensity);

            Debug.Log($"[Player] FSM  - Ϲ  ǵ (: {shakeIntensity})");
        }

        // FSM    (, BGM )
    }

    void ApplyNormalMode(float healthRatio, bool isLowHealth)
    {
        Debug.Log($"[Player] Ϲ  - Ǯ   (ü: {healthRatio:F2})");

        if (isLowHealth && !lowHealthEffectTriggered)
        {
            lowHealthEffectTriggered = true;

            EffectManager.instance?.TriggerShakeWithSlowMotion(0.6f, 0.4f, 0.4f);

            Debug.Log("[Player] Ϲ  - ü ִ ");
        }
        else
        {
            float shakeIntensity = Mathf.Lerp(0.15f, 0.45f, 1f - healthRatio);

            if (healthRatio <= 0.5f)
            {
                EffectManager.instance?.TriggerShakeWithSlowMotion(shakeIntensity, 0.2f, 0.8f);
                Debug.Log($"[Player] Ϲ  - ߰   (: {shakeIntensity})");
            }
            else
            {
                EffectManager.instance?.TriggerCameraShake(shakeIntensity);
                Debug.Log($"[Player] Ϲ  - ⺻ 鸲 (: {shakeIntensity})");
            }
        }
    }

    IEnumerator HurtRoutine()
    {
        yield return new WaitForSeconds(0.3f);
        isHurt = false;
    }

    IEnumerator alphablink()
    {
        while (isHurt)
        {
            yield return new WaitForSeconds(0.3f);
            sr.color = halfA;
            yield return new WaitForSeconds(0.3f);
            sr.color = fullA;
        }
    }

    [ContextMenu("Test Low Health Shake")]
    public void TestLowHealthShake()
    {
        Debug.Log("=== ü 鸲 ׽Ʈ ===");
        lowHealthEffectTriggered = false; // 

        float originalHealth = GameManager.instance.health;
        GameManager.instance.health = GameManager.instance.maxHealth * 0.25f;

        ApplyHitShake();

        GameManager.instance.health = originalHealth;

        Debug.Log("ü 鸲 ׽Ʈ Ϸ");
    }

    [ContextMenu("Test Normal Shake")]
    public void TestNormalShake()
    {
        Debug.Log("=== Ϲ 鸲 ׽Ʈ ===");

        float originalHealth = GameManager.instance.health;
        GameManager.instance.health = GameManager.instance.maxHealth * 0.7f;

        ApplyHitShake();

        GameManager.instance.health = originalHealth;

        Debug.Log("Ϲ 鸲 ׽Ʈ Ϸ");
    }

    [ContextMenu("Show Current Mode Info")]
    public void ShowCurrentModeInfo()
    {
        Debug.Log("===  ÷̾   ===");
        Debug.Log($"isRLMode: {GameManager.instance.isRLMode}");
        Debug.Log($"useFSMDirector: {GameManager.instance.useFSMDirector}");
        Debug.Log($" ü: {GameManager.instance.health:F1}/{GameManager.instance.maxHealth}");
        Debug.Log($"ü : {(GameManager.instance.health / GameManager.instance.maxHealth * 100):F1}%");
        Debug.Log($"ü ȿ Ȱȭ: {lowHealthEffectTriggered}");

        string mode = "Ϲ ";
        if (GameManager.instance.isRLMode)
            mode = "RL ";
        else if (GameManager.instance.useFSMDirector)
            mode = "FSM ";

        Debug.Log($" {mode}  ");
    }
}