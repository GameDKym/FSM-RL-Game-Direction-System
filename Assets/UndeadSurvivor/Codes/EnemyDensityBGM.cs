using UnityEngine;

public class EnemyDensityBGM : MonoBehaviour
{
    private float basePitch = 1.0f;
    private float battlePitch = 1.2f;
    private float dangerPitch = 1.4f;

    private int lowThreshold = 15;
    private int highThreshold = 30;

    void Update()
    {
        if (GameManager.instance.isRLMode ||
            GameManager.instance.useFSMDirector ||
            AudioManager.instance == null)
        {
            return;
        }

        float targetPitch = basePitch;

        if (GameManager.instance.enemyCount >= highThreshold)
        {
            targetPitch = dangerPitch;
        }
        else if (GameManager.instance.enemyCount >= lowThreshold)
        {
            targetPitch = battlePitch;
        }

        AudioManager.instance.SetBGMPitch(targetPitch);
    }
}